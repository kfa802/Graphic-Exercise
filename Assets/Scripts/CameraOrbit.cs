using UnityEngine;

/// <summary>
/// Slowly circles the camera around the gnome so the environment map, the
/// lighting on him and the reflection in the sphere are all seen from moving
/// angles. Meant for recording, not for playing.
///
/// Set up:
///   - put this on the Main Camera
///   - drag the gnome (or an empty object between him and the sphere) into Target
///   - press Play; the camera keeps its current distance and circles the target
/// </summary>
public class CameraOrbit : MonoBehaviour
{
    public Transform target;        // what to circle around
    public float speed = 8f;        // degrees per second
    public float bobHeight = 0.12f; // gentle up and down drift
    public float bobSpeed = 0.3f;

    float startY;

    void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("CameraOrbit: no target set");
            enabled = false;
            return;
        }
        startY = transform.position.y;
    }

    void Update()
    {
        transform.RotateAround(target.position, Vector3.up, speed * Time.deltaTime);

        Vector3 p = transform.position;
        p.y = startY + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = p;

        transform.LookAt(target);
    }
}
