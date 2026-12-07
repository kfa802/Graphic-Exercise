using UnityEngine;

/// <summary>
/// Lets you play with image-based lighting while the game runs.
/// Rotating the environment map moves the sun that is painted into the photo,
/// so the light direction on the gnome, the shadows and the reflection in the
/// sphere all move with it. Exposure and ambient intensity change how strong
/// the image lights the scene.
///
///   A / D or left-right arrows . turn the environment map
///   R ......................... auto-rotate on/off
///   W / S ..................... brighter / darker environment (exposure)
///   Q / E ..................... less / more image-based light (intensity)
///   0 ......................... back to the starting values
///
/// Set up:
///   - put this on an empty GameObject
///   - drag the Reflection Probe into Probe (Type = Realtime, Refresh = Via scripting)
///   - works alongside SkySwitcher; it always drives whatever sky is current
/// </summary>
public class SkyLightPlayground : MonoBehaviour
{
    public ReflectionProbe probe;
    public bool autoRotate = true;
    public float rotateSpeed = 12f;        // degrees per second
    public float exposureStep = 0.4f;      // per second while held
    public float intensityStep = 0.4f;
    public int updateEveryNFrames = 2;     // lighting refresh rate (1 = every frame)

    Material sky;      // runtime copy
    Material source;   // the asset it was copied from
    float startRotation, startExposure, startIntensity;
    int frame;

    void Start()
    {
        Capture();
        startIntensity = RenderSettings.ambientIntensity;
    }

    void Capture()
    {
        source = RenderSettings.skybox;
        if (source == null) { enabled = false; return; }

        // Work on a throwaway copy, so the skybox ASSET on disk is never changed
        // by play mode. Without this, Unity would save the rotation and exposure
        // you tried out into Sky_Snow.mat / Sky_Sunset.mat.
        sky = new Material(source);
        RenderSettings.skybox = sky;

        startRotation = sky.HasProperty("_Rotation") ? sky.GetFloat("_Rotation") : 0f;
        startExposure = sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f;
    }

    void Update()
    {
        // follow SkySwitcher if the sky changed
        if (RenderSettings.skybox != sky) Capture();   // SkySwitcher changed the sky
        if (sky == null) return;

        bool changed = false;

        if (Input.GetKeyDown(KeyCode.R)) autoRotate = !autoRotate;

        float turn = 0f;
        if (autoRotate) turn += rotateSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            turn -= rotateSpeed * 3f * Time.deltaTime;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            turn += rotateSpeed * 3f * Time.deltaTime;

        if (turn != 0f && sky.HasProperty("_Rotation"))
        {
            sky.SetFloat("_Rotation", Mathf.Repeat(sky.GetFloat("_Rotation") + turn, 360f));
            changed = true;
        }

        if (sky.HasProperty("_Exposure"))
        {
            float e = sky.GetFloat("_Exposure");
            if (Input.GetKey(KeyCode.W)) { e += exposureStep * Time.deltaTime; changed = true; }
            if (Input.GetKey(KeyCode.S)) { e -= exposureStep * Time.deltaTime; changed = true; }
            sky.SetFloat("_Exposure", Mathf.Clamp(e, 0.05f, 8f));
        }

        float a = RenderSettings.ambientIntensity;
        if (Input.GetKey(KeyCode.E)) { a += intensityStep * Time.deltaTime; changed = true; }
        if (Input.GetKey(KeyCode.Q)) { a -= intensityStep * Time.deltaTime; changed = true; }
        RenderSettings.ambientIntensity = Mathf.Clamp(a, 0f, 4f);

        if (Input.GetKeyDown(KeyCode.Alpha0)) { Reset(); changed = true; }

        // refreshing the environment is not free, so do it every few frames
        if (changed && ++frame % Mathf.Max(1, updateEveryNFrames) == 0)
        {
            DynamicGI.UpdateEnvironment();
            if (probe != null) probe.RenderProbe();
        }
    }

    void Reset()
    {
        if (sky == null) return;
        if (sky.HasProperty("_Rotation")) sky.SetFloat("_Rotation", startRotation);
        if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", startExposure);
        RenderSettings.ambientIntensity = startIntensity;
    }

    // Play mode edits a shared material, so put it back when leaving play mode.
    void OnDisable()
    {
        Reset();
        if (source != null) RenderSettings.skybox = source;   // put the asset back
        if (sky != null) Destroy(sky);
    }
}
