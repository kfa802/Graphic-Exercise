using UnityEngine;

/// <summary>
/// Pulls the camera straight backwards at a steady speed, for recording the
/// LOD video. Press Play, let it run, stop recording when it reaches the end.
///
/// Set up:
///   - put this on the Main Camera
///   - press Play
///
/// With the project's LOD distances (LOD0 to 6.74 m, LOD1 to 13.47 m), a speed
/// of 4 m/s over 15 seconds travels 60 m, which passes through every LOD band
/// and ends with the far gnomes culled.
/// </summary>
public class CameraDolly : MonoBehaviour
{
    [Tooltip("Metres per second. 4 is a calm pace for recording.")]
    public float speed = 4f;

    [Tooltip("Seconds to hold still before moving, so the first frames are steady.")]
    public float startDelay = 2f;

    [Tooltip("Seconds of movement before it stops.")]
    public float duration = 15f;

    [Tooltip("Tick to rise slightly while pulling back, which shows the field better.")]
    public bool riseWhileMoving = true;

    [Tooltip("Metres of height gained over the whole move.")]
    public float riseAmount = 6f;

    float timer;

    void Update()
    {
        timer += Time.deltaTime;

        float elapsed = timer - startDelay;
        if (elapsed < 0f || elapsed > duration) return;

        // straight back along the camera's own forward axis
        transform.position -= transform.forward * speed * Time.deltaTime;

        if (riseWhileMoving)
        {
            float perSecond = riseAmount / Mathf.Max(0.01f, duration);
            transform.position += Vector3.up * perSecond * Time.deltaTime;
        }
    }
}
