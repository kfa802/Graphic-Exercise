using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float sensitivity = 2f;
    public float deadEyeSensitivity = 0.5f;  // how fast you can turn during Dead Eye (0-1)
    public float maxAngle = 30f;             // how far you can look away from the start view

    float yaw, pitch;
    Quaternion startRotation;

    void Start()
    {
        startRotation = transform.localRotation;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Slower turning while time is slowed down
        float slow = Mathf.Lerp(deadEyeSensitivity, 1f, Mathf.InverseLerp(0.2f, 1f, Time.timeScale));

        yaw   += Input.GetAxis("Mouse X") * sensitivity * slow;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity * slow;
        yaw   = Mathf.Clamp(yaw,   -maxAngle, maxAngle);
        pitch = Mathf.Clamp(pitch, -maxAngle, maxAngle);
        transform.localRotation = startRotation * Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
    }
}