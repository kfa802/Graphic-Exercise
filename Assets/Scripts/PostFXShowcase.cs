using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostFXShowcase : MonoBehaviour
{
    [Header("Scene references")]
    public Volume volume;
    public Light sun;

    [Tooltip("Drag the gnome here so the depth of field focuses on it. " +
             "Only works if Depth Of Field is set to Bokeh mode.")]
    public Transform focusTarget;

    [Header("Timing")]
    public float secondsPerStep = 4f;
    public bool loop = true;

    [Header("Bloom (used from the Bloom step onwards)")]
    public bool boostBloom = true;
    public float bloomIntensity = 4f;
    public float bloomThreshold = 0.7f;
    public float bloomScatter = 0.8f;

    [Header("Exposure compensation")]
    public float compensationStops = 2f;

    [Header("Label")]
    public bool showLabel = true;
    public int labelSize = 40;

    static readonly string[] Labels =
    {
        "No post-processing",
        "Depth of field",
        "+ Bloom",
        "+ Lens flare",
        "Sun off, exposure compensated"
    };

    VolumeProfile profile;
    DepthOfField dof;
    Bloom bloom;
    ColorAdjustments colour;
    LensFlareComponentSRP flare;

    float baseExposure, baseBloomIntensity, baseBloomThreshold, baseBloomScatter;
    int step;
    float timer;
    bool ready;
    Texture2D panel;

    void Start()
    {
        if (volume == null)
        {
            Debug.LogWarning("PostFXShowcase: no Volume assigned");
            enabled = false;
            return;
        }

        profile = Instantiate(volume.sharedProfile);
        volume.profile = profile;

        profile.TryGet(out dof);
        profile.TryGet(out bloom);
        profile.TryGet(out colour);

        if (sun != null) flare = sun.GetComponent<LensFlareComponentSRP>();
        if (colour != null) baseExposure = colour.postExposure.value;

        if (bloom != null)
        {
            baseBloomIntensity = bloom.intensity.value;
            baseBloomThreshold = bloom.threshold.value;
            baseBloomScatter   = bloom.scatter.value;
        }

        if (dof == null)    Debug.LogWarning("PostFXShowcase: no Depth Of Field override");
        if (bloom == null)  Debug.LogWarning("PostFXShowcase: no Bloom override");
        if (colour == null) Debug.LogWarning("PostFXShowcase: no Color Adjustments override");
        if (flare == null)  Debug.LogWarning("PostFXShowcase: no Lens Flare (SRP) on the sun");

        panel = new Texture2D(1, 1);
        panel.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.65f));
        panel.Apply();

        ready = true;
        step = 0;
        Apply();
    }

    void Update()
    {
        if (!ready) return;

        // keep the focus plane on the gnome, so depth of field blurs the
        // background and leaves the subject sharp
        if (dof != null && focusTarget != null && Camera.main != null)
        {
            dof.focusDistance.overrideState = true;
            dof.focusDistance.value = Vector3.Distance(
                Camera.main.transform.position, focusTarget.position);
        }

        timer += Time.deltaTime;
        if (timer < secondsPerStep) return;

        timer = 0f;
        step++;

        if (step >= Labels.Length)
        {
            if (!loop) { step = Labels.Length - 1; return; }
            step = 0;
        }

        Apply();
    }

    void Apply()
    {
        if (dof != null)   dof.active    = step >= 1;
        if (bloom != null) bloom.active  = step >= 2;
        // flare only in step 3 — in step 4 the sun is off, so the flare has to
        // go with it, otherwise the sun is still visibly shining
        if (flare != null) flare.enabled = step == 3;
        if (sun != null)   sun.enabled   = step != 4;

        if (bloom != null && boostBloom)
        {
            bool on = step >= 2;
            bloom.intensity.value = on ? bloomIntensity : baseBloomIntensity;
            bloom.threshold.value = on ? bloomThreshold : baseBloomThreshold;
            bloom.scatter.value   = on ? bloomScatter   : baseBloomScatter;
        }

        if (colour != null)
            colour.postExposure.value = (step == 4)
                ? baseExposure + compensationStops
                : baseExposure;
    }

    void OnGUI()
    {
        if (!showLabel || !ready) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = labelSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        GUIContent content = new GUIContent(Labels[step]);
        Vector2 size = style.CalcSize(content);

        Rect bg = new Rect(36, 28, size.x + 40, size.y + 24);
        GUI.DrawTexture(bg, panel);

        Rect text = new Rect(bg.x + 20, bg.y, size.x, bg.height);
        style.normal.textColor = Color.white;
        GUI.Label(text, content, style);
    }

    void OnDisable()
    {
        if (sun != null) sun.enabled = true;
        if (flare != null) flare.enabled = true;
        if (colour != null) colour.postExposure.value = baseExposure;

        if (bloom != null)
        {
            bloom.intensity.value = baseBloomIntensity;
            bloom.threshold.value = baseBloomThreshold;
            bloom.scatter.value   = baseBloomScatter;
        }

        if (panel != null) Destroy(panel);
        if (volume != null && profile != null) Destroy(profile);
    }
}