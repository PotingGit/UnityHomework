using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerFreeLookState : PlayerBaseState
{
    private bool shouldFade;

    private readonly int TargetingBlendTreeHash = Animator.StringToHash("TargetingBlendTree");
    private readonly int TargetingForwardHash = Animator.StringToHash("TargetingForward");
    private readonly int TargetingRightHash = Animator.StringToHash("TargetingRight");

    private const float AnimatorDampTime = 0.1f;
    private const float CrossFadeDuration = 0.1f;

    public PlayerFreeLookState(PlayerStateMachine stateMachine, bool shouldFade = true) : base(stateMachine)
    {
        this.shouldFade = shouldFade;
    }

    public override void Enter()
    {
        stateMachine.InputReader.TargetEvent += OnTarget;
        stateMachine.InputReader.JumpEvent += OnJump;

        stateMachine.CameraManager?.SwitchToFreeLook();
        stateMachine.Animator.SetFloat(TargetingForwardHash, 0f);
        stateMachine.Animator.SetFloat(TargetingRightHash, 0f);

        if (shouldFade)
            stateMachine.Animator.CrossFadeInFixedTime(TargetingBlendTreeHash, CrossFadeDuration);
        else
            stateMachine.Animator.Play(TargetingBlendTreeHash);
    }

    public override void Tick(float deltaTime)
    {
        if (stateMachine.InputReader.IsAttacking)
        {
            stateMachine.SwitchState(new PlayerAttackingState(stateMachine, 0));
            return;
        }

        Vector3 movement = CalculateMovement();
        Move(movement * stateMachine.FreeLookMovementSpeed, deltaTime);

        UpdateAnimator(deltaTime);

        if (stateMachine.InputReader.MovementValue != Vector2.zero)
            FaceMovementDirection(movement, deltaTime);
    }

    public override void Exit()
    {
        stateMachine.InputReader.TargetEvent -= OnTarget;
        stateMachine.InputReader.JumpEvent -= OnJump;
    }

    private void OnTarget()
    {
        if (!stateMachine.Targeter.SelectTarget()) { return; }
        stateMachine.SwitchState(new PlayerTargetingState(stateMachine));
    }

    private void OnJump()
    {
        stateMachine.SwitchState(new PlayerJumpingState(stateMachine));
    }

    private Vector3 CalculateMovement()
    {
        if (stateMachine.CameraManager != null)
        {
            return stateMachine.CameraManager.CameraForward * stateMachine.InputReader.MovementValue.y +
                   stateMachine.CameraManager.CameraRight * stateMachine.InputReader.MovementValue.x;
        }

        Vector3 forward = stateMachine.MainCameraTransform.forward;
        Vector3 right = stateMachine.MainCameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        return forward * stateMachine.InputReader.MovementValue.y +
               right * stateMachine.InputReader.MovementValue.x;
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
