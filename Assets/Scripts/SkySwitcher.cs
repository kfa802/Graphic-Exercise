using UnityEngine;

/// <summary>
/// Switches the environment map at runtime. Space (or the number keys) swaps
/// the skybox material, which changes the background, the image-based lighting
/// and the reflections all at once. The reflection probe is re-rendered so the
/// chrome sphere follows along.
///
/// Set up:
///   - put this on an empty GameObject
///   - drag Sky_Snow and Sky_Sunset into Skyboxes
///   - drag the Reflection Probe into Probe
///   - the probe must be Type = Realtime, Refresh Mode = Via scripting
///   - Project Settings > Quality > Realtime Reflection Probes must be ticked
/// </summary>
public class SkySwitcher : MonoBehaviour
{
    public Material[] skyboxes;          // Sky_Snow, Sky_Sunset, ...
    public ReflectionProbe probe;        // the probe next to the gnome
    public Light sun;                    // optional: a directional light per sky
    public Color[] sunColours;           // optional: one colour per skybox
    public float[] sunIntensities;       // optional: one intensity per skybox
    public bool autoSwitch = false;      // tick to switch on a timer instead of a key
    public float secondsPerSky = 5f;

    int current = -1;
    float timer;

    void Start()
    {
        Apply(0);
    }

    void Update()
    {
        if (skyboxes == null || skyboxes.Length == 0) return;

        if (Input.GetKeyDown(KeyCode.Space))
            Apply((current + 1) % skyboxes.Length);

        for (int i = 0; i < skyboxes.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Apply(i);

        if (autoSwitch)
        {
            timer += Time.deltaTime;
            if (timer >= secondsPerSky)
            {
                timer = 0f;
                Apply((current + 1) % skyboxes.Length);
            }
        }
    }

    void Apply(int index)
    {
        if (index == current) return;
        current = index;

        RenderSettings.skybox = skyboxes[index];   // background
        DynamicGI.UpdateEnvironment();             // lighting from the new sky
        if (probe != null) probe.RenderProbe();    // reflections from the new sky

        // optional: give each sky its own sun colour / strength
        if (sun != null)
        {
            if (sunColours != null && index < sunColours.Length)
                sun.color = sunColours[index];
            if (sunIntensities != null && index < sunIntensities.Length)
                sun.intensity = sunIntensities[index];
        }

        Debug.Log("Skybox: " + skyboxes[index].name);
    }
}
