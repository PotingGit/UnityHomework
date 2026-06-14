using UnityEngine;

public class PlayerLocomotionState : PlayerBaseState
{
    private readonly int TargetingBlendTreeHash = Animator.StringToHash("TargetingBlendTree");
    private readonly int TargetingForwardHash = Animator.StringToHash("TargetingForward");
    private readonly int TargetingRightHash = Animator.StringToHash("TargetingRight");

    private const float AnimatorDampTime = 0.1f;
    private const float CrossFadeDuration = 0.1f;

    private float notGroundedTime = 0f;

    public PlayerLocomotionState(PlayerStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.InputReader.TargetEvent += OnTarget;
        stateMachine.InputReader.DodgeEvent += OnDodge;
        stateMachine.InputReader.JumpEvent += OnJump;

        stateMachine.Animator.SetFloat(TargetingForwardHash, 0f);
        stateMachine.Animator.SetFloat(TargetingRightHash, 0f);
        stateMachine.Animator.CrossFadeInFixedTime(TargetingBlendTreeHash, CrossFadeDuration);

        UpdateCamera();
    }

    public override void Tick(float deltaTime)
    {
        if (!stateMachine.Controller.isGrounded)
        {
            notGroundedTime += deltaTime;
            if (notGroundedTime >= stateMachine.FallTimeThreshold)
            {
                stateMachine.SwitchState(new PlayerFallingState(stateMachine));
                return;
            }
        }
        else
        {
            notGroundedTime = 0f;
        }

        if (stateMachine.InputReader.IsAttacking)
        {
            stateMachine.SwitchState(new PlayerAttackingState(stateMachine, 0));
            return;
        }

        bool hasTarget = stateMachine.Targeter.CurrentTarget != null;

        if (hasTarget && stateMachine.InputReader.IsBlocking)
        {
            stateMachine.SwitchState(new PlayerBlockingState(stateMachine));
            return;
        }

        float speed = hasTarget ? stateMachine.TargetingMovementSpeed : stateMachine.FreeLookMovementSpeed;
        Vector3 movement = CalculateMovement(hasTarget);
        Move(movement * speed, deltaTime);

        UpdateAnimator(deltaTime);

        if (hasTarget)
            FaceTarget();
        else if (stateMachine.InputReader.MovementValue != Vector2.zero)
            FaceMovementDirection(movement, deltaTime);
    }

    public override void Exit()
    {
        stateMachine.InputReader.TargetEvent -= OnTarget;
        stateMachine.InputReader.DodgeEvent -= OnDodge;
        stateMachine.InputReader.JumpEvent -= OnJump;
    }

    private void OnTarget()
    {
        if (stateMachine.Targeter.CurrentTarget != null)
        {
            stateMachine.Targeter.Cancel();
            stateMachine.CameraManager?.SwitchToFreeLook();
        }
        else
        {
            if (stateMachine.Targeter.SelectTarget())
                stateMachine.CameraManager?.SwitchToTargeting(stateMachine.Targeter.CurrentTarget.transform);
        }
    }

    private void OnDodge()
    {
        if (stateMachine.Targeter.CurrentTarget == null) return;
        if (stateMachine.InputReader.MovementValue == Vector2.zero) return;
        stateMachine.SwitchState(new PlayerDodgingState(stateMachine, stateMachine.InputReader.MovementValue));
    }

    private void OnJump()
    {
        stateMachine.SwitchState(new PlayerJumpingState(stateMachine));
    }

    private void UpdateCamera()
    {
        if (stateMachine.Targeter.CurrentTarget != null)
            stateMachine.CameraManager?.SwitchToTargeting(stateMachine.Targeter.CurrentTarget.transform);
        else
            stateMachine.CameraManager?.SwitchToFreeLook();
    }

    private Vector3 CalculateMovement(bool hasTarget)
    {
        if (hasTarget)
        {
            return stateMachine.transform.right * stateMachine.InputReader.MovementValue.x
                 + stateMachine.transform.forward * stateMachine.InputReader.MovementValue.y;
        }

        if (stateMachine.CameraManager != null)
        {
            return stateMachine.CameraManager.CameraForward * stateMachine.InputReader.MovementValue.y
                 + stateMachine.CameraManager.CameraRight * stateMachine.InputReader.MovementValue.x;
        }

        Vector3 forward = stateMachine.MainCameraTransform.forward;
        Vector3 right = stateMachine.MainCameraTransform.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();
        return forward * stateMachine.InputReader.MovementValue.y
             + right * stateMachine.InputReader.MovementValue.x;
    }

    private void UpdateAnimator(float deltaTime)
    {
        float forward = stateMachine.InputReader.MovementValue.y;
        float right = stateMachine.InputReader.MovementValue.x;

        float forwardValue = forward == 0 ? 0 : (forward > 0 ? 1f : -1f);
        float rightValue = right == 0 ? 0 : (right > 0 ? 1f : -1f);

        if (forwardValue < 0) rightValue = 0f;

        stateMachine.Animator.SetFloat(TargetingForwardHash, forwardValue, AnimatorDampTime, deltaTime);
        stateMachine.Animator.SetFloat(TargetingRightHash, rightValue, AnimatorDampTime, deltaTime);
    }

    private void FaceMovementDirection(Vector3 movement, float deltaTime)
    {
        if (stateMachine.CameraManager != null && stateMachine.CameraManager.IsFirstPerson) return;

        Vector3 cameraForward = stateMachine.CameraManager != null
            ? stateMachine.CameraManager.CameraForward
            : stateMachine.MainCameraTransform.forward;

        float dot = Vector3.Dot(cameraForward, movement.normalized);
        Vector3 targetDir = dot >= 0f
            ? Vector3.Slerp(cameraForward, movement.normalized, 0.3f)
            : cameraForward;

        stateMachine.transform.rotation = Quaternion.Lerp(
            stateMachine.transform.rotation,
            Quaternion.LookRotation(targetDir),
            deltaTime * stateMachine.RotationDamping);
    }
}
