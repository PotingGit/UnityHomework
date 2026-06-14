using UnityEngine;
using UnityEngine.InputSystem;

public class CameraManager : MonoBehaviour
{
    [SerializeField] private TPTarget tpTarget;
    [SerializeField] private TPFollowCamere tpFollowCamera;
    [SerializeField] private Transform playerBody;
    [SerializeField] private float eyeHeight = 0f;
    [SerializeField] private float eyeForwardOffset = 0.2f;

    public bool IsFirstPerson { get; private set; }

    public Vector3 CameraForward
    {
        get
        {
            Vector3 f = tpTarget.target.forward;
            f.y = 0f;
            return f.normalized;
        }
    }

    public Vector3 CameraRight
    {
        get
        {
            Vector3 r = tpTarget.target.right;
            r.y = 0f;
            return r.normalized;
        }
    }

    private void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
            ToggleFirstPerson();
    }

    private void LateUpdate()
    {
        if (!IsFirstPerson) return;

        Vector3 forward = tpTarget.target.forward;
        Vector3 eyePos = playerBody.position + Vector3.up * eyeHeight + forward * eyeForwardOffset;
        Camera.main.transform.position = eyePos;
        Camera.main.transform.rotation = tpTarget.target.rotation;

        Vector3 horizontalForward = forward;
        horizontalForward.y = 0f;
        if (horizontalForward.sqrMagnitude > 0.001f)
            playerBody.rotation = Quaternion.LookRotation(horizontalForward);
    }

    private void ToggleFirstPerson()
    {
        IsFirstPerson = !IsFirstPerson;
        tpFollowCamera.enabled = !IsFirstPerson;
    }

    public void SwitchToFreeLook()
    {
        tpTarget.lookTarget = null;
        tpFollowCamera.lookTarget = null;
    }

    public void SwitchToTargeting(Transform target)
    {
        tpTarget.lookTarget = target;
        tpFollowCamera.lookTarget = target;
    }
}
