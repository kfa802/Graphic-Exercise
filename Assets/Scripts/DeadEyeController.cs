using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DeadEyeController : MonoBehaviour
{
    [Header("Dead Eye filter")]
    public Material deadEyeMaterial;             // DeadEyeMat
    public string intensityName = "_Intensity";  // Reference name from the Shader Graph
    public float fadeSpeed = 2f;
    public float slowMotion = 0.2f;              // how slow time gets (lower = slower)
    public float duration = 4f;                  // seconds Dead Eye lasts

    [Header("Aiming")]
    public Camera cam;                           // Main Camera
    public Canvas canvas;                        // your Canvas
    public RectTransform crosshair;              // the crosshair image
    public Transform[] targets;                  // the gnome (and others if you want)
    public string glowLayerName = "DeadEyeTarget";
    public int maxMarks = 6;

    [Header("X marks")]
    public Color xColor = Color.red;
    public int xSize = 40;

    [Header("Shooting")]
    public GameObject bulletHolePrefab;          // the BulletHole decal prefab
    public float timeBetweenShots = 0.15f;
    public float shakeStrength = 0.05f;

    [Header("Sounds (just drag in the clips)")]
    public AudioClip heartbeatSound;             // plays while Dead Eye is active
    public AudioClip markSound;                  // plays when a target is marked
    public AudioClip shotSound;                  // plays for each shot
    [Range(0f, 1f)] public float heartbeatVolume = 1f;
    [Range(0f, 1f)] public float effectsVolume = 1f;
    public float heartbeatFadeOut = 0.3f;        // seconds to fade the heartbeat out

    class Mark
    {
        public RectTransform ui;
        public Transform target;
        public Vector3 localPos;
        public Vector3 localNormal;
    }

    readonly List<Mark> marks = new List<Mark>();
    bool active;
    bool firing;
    float intensity;
    float timeLeft;
    int glowLayer;
    Font font;
    Image flash;

    AudioSource heartbeatSource;                 // created in Start, only for the heartbeat
    AudioSource effectsSource;                   // created in Start, for mark and shot sounds
    Coroutine heartbeatFade;

    void Start()
    {
        glowLayer = LayerMask.NameToLayer(glowLayerName);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Cursor.visible = false;
        flash = CreateFlash();

        // Two separate audio sources, made by the script
        heartbeatSource = gameObject.AddComponent<AudioSource>();
        heartbeatSource.playOnAwake = false;
        heartbeatSource.loop = true;
        heartbeatSource.spatialBlend = 0f;       // 2D sound, same volume everywhere

        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.spatialBlend = 0f;

        if (heartbeatSound == null) Debug.LogWarning("Dead Eye: no Heartbeat Sound assigned");
        if (FindAnyObjectByType<AudioListener>() == null) Debug.LogWarning("Dead Eye: no Audio Listener in the scene");
    }

    void Update()
    {
        // E: start Dead Eye (or end it early and fire)
        if (Input.GetKeyDown(KeyCode.E) && !firing)
        {
            if (active) EndDeadEye();
            else StartDeadEye();
        }

        // Space: fire early
        if (active && Input.GetKeyDown(KeyCode.Space)) EndDeadEye();

        // Timer runs in real seconds, not slowed time
        if (active)
        {
            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f) EndDeadEye();
        }

        // Fade the sepia filter in/out and slow down time
        intensity = Mathf.MoveTowards(intensity, active ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        deadEyeMaterial.SetFloat(intensityName, intensity);
        Time.timeScale = Mathf.Lerp(1f, slowMotion, intensity);

        // Crosshair stays in the centre of the screen
        Vector3 aimPos = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        PlaceOnScreen(crosshair, aimPos);

        // What is under the crosshair?
        Transform aimed = null;
        RaycastHit hit = default;
        if (active && Physics.Raycast(cam.ScreenPointToRay(aimPos), out hit))
            aimed = FindTarget(hit.collider.transform);

        // Left click: place a red X on the target
        if (aimed != null && Input.GetMouseButtonDown(0) && marks.Count < maxMarks)
        {
            marks.Add(new Mark
            {
                ui = CreateX(),
                target = aimed,
                localPos = aimed.InverseTransformPoint(hit.point),
                localNormal = aimed.InverseTransformDirection(hit.normal)
            });
            PlayEffect(markSound);
        }

        // A target glows red while aimed at, or while it has marks on it
        foreach (Transform t in targets)
        {
            bool glow = active && (t == aimed || marks.Exists(m => m.target == t));
            SetLayer(t, glow ? glowLayer : 0);
        }

        // Fade out the shot flash
        Color c = flash.color;
        c.a = Mathf.MoveTowards(c.a, 0f, 6f * Time.unscaledDeltaTime);
        flash.color = c;
    }

    void LateUpdate()
    {
        // Keep each X stuck to its spot on the target, even when the camera turns
        foreach (Mark m in marks)
            PlaceOnScreen(m.ui, cam.WorldToScreenPoint(m.target.TransformPoint(m.localPos)));
    }

    void StartDeadEye()
    {
        active = true;
        timeLeft = duration;

        // Start the heartbeat
        if (heartbeatSound != null)
        {
            if (heartbeatFade != null) StopCoroutine(heartbeatFade);
            heartbeatSource.clip = heartbeatSound;
            heartbeatSource.volume = heartbeatVolume;
            heartbeatSource.Play();
            Debug.Log("Dead Eye: heartbeat started");
        }
    }

    void EndDeadEye()
    {
        active = false;
        heartbeatFade = StartCoroutine(FadeOutHeartbeat());
        StartCoroutine(FireShots());
    }

    void PlayEffect(AudioClip clip)
    {
        if (clip != null) effectsSource.PlayOneShot(clip, effectsVolume);
    }

    // Fades the heartbeat out and stops it, even if the clip is longer
    IEnumerator FadeOutHeartbeat()
    {
        if (!heartbeatSource.isPlaying) yield break;
        float startVolume = heartbeatSource.volume;
        float t = 0f;
        while (t < heartbeatFadeOut)
        {
            heartbeatSource.volume = Mathf.Lerp(startVolume, 0f, t / heartbeatFadeOut);
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        heartbeatSource.Stop();
        heartbeatSource.volume = heartbeatVolume;
        Debug.Log("Dead Eye: heartbeat stopped");
    }

    // Shoots every marked spot, one after the other
    IEnumerator FireShots()
    {
        firing = true;
        List<Mark> toShoot = new List<Mark>(marks);

        foreach (Mark m in toShoot)
        {
            Vector3 point = m.target.TransformPoint(m.localPos);
            Vector3 normal = m.target.TransformDirection(m.localNormal).normalized;

            // Bullet hole, stuck to the target and facing into the surface
            if (bulletHolePrefab != null)
            {
                GameObject hole = Instantiate(bulletHolePrefab,
                    point + normal * 0.02f,
                    Quaternion.LookRotation(-normal));
                hole.transform.SetParent(m.target, true);
            }

            // Flash, sound and shake
            flash.color = new Color(1f, 1f, 1f, 0.6f);
            PlayEffect(shotSound);
            StartCoroutine(Shake());

            // Remove this X
            Destroy(m.ui.gameObject);
            marks.Remove(m);

            yield return new WaitForSecondsRealtime(timeBetweenShots);
        }

        firing = false;
    }

    IEnumerator Shake()
    {
        Vector3 start = cam.transform.localPosition;
        float t = 0f;
        while (t < 0.1f)
        {
            cam.transform.localPosition = start + Random.insideUnitSphere * shakeStrength;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        cam.transform.localPosition = start;
    }

    // Builds a red "X" as UI text on the canvas
    RectTransform CreateX()
    {
        GameObject go = new GameObject("XMark", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        Text text = go.AddComponent<Text>();
        text.text = "X";
        text.font = font;
        text.fontSize = xSize;
        text.fontStyle = FontStyle.Bold;
        text.color = xColor;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(xSize * 2, xSize * 2);
        return rt;
    }

    // A full-screen white image used as the muzzle flash
    Image CreateFlash()
    {
        GameObject go = new GameObject("ShotFlash", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        Image img = go.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = false;
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return img;
    }

    // Converts a screen position into a position on the canvas
    void PlaceOnScreen(RectTransform ui, Vector3 screenPos)
    {
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)ui.parent, screenPos, uiCam, out Vector2 local);
        ui.localPosition = local;
    }

    Transform FindTarget(Transform hit)
    {
        foreach (Transform t in targets)
            if (hit == t || hit.IsChildOf(t)) return t;
        return null;
    }

    static void SetLayer(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        foreach (Transform child in t) SetLayer(child, layer);
    }

    void OnDisable()
    {
        if (deadEyeMaterial != null) deadEyeMaterial.SetFloat(intensityName, 0f);
        Time.timeScale = 1f;
        Cursor.visible = true;
    }
}