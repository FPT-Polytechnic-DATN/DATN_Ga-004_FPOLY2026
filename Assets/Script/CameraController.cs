
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Camera Settings")]
    public float mouseSensitivity = 3f;
    public float distanceFromTarget = 4f;
    public Vector2 pitchLimits = new Vector2(-20f, 60f);

    private float yaw = 0f;
    private float pitch = 15f;

    [Header("Control")]
    public bool canControl = true;

    void Start()
    {
        SetControl(canControl);
    }

    void LateUpdate()
    {
        if (!canControl || target == null) return;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;

        pitch = Mathf.Clamp(pitch, pitchLimits.x, pitchLimits.y);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);

        Vector3 targetPosition =
            target.position + new Vector3(0, 1.5f, 0)
            - (rotation * Vector3.forward * distanceFromTarget);

        transform.rotation = rotation;
        transform.position = targetPosition;
    }

    public void SetControl(bool enabled)
    {
        canControl = enabled;

        Cursor.lockState = enabled
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !enabled;
    }
}
