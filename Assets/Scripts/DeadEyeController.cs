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

    class Mark
    {
        public RectTransform ui;
        public Transform target;
        public Vector3 localPos;
    }

    readonly List<Mark> marks = new List<Mark>();
    bool active;
    float intensity;
    float timeLeft;
    int glowLayer;
    Font font;

    void Start()
    {
        glowLayer = LayerMask.NameToLayer(glowLayerName);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Cursor.visible = false;
    }

    void Update()
    {
        // E: start Dead Eye (or stop it early)
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (active) EndDeadEye();
            else { active = true; timeLeft = duration; }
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
        Vector3 hitPoint = Vector3.zero;
        if (active && Physics.Raycast(cam.ScreenPointToRay(aimPos), out RaycastHit hit))
        {
            aimed = FindTarget(hit.collider.transform);
            hitPoint = hit.point;
        }

        // Left click: place a red X on the target
        if (aimed != null && Input.GetMouseButtonDown(0) && marks.Count < maxMarks)
        {
            marks.Add(new Mark
            {
                ui = CreateX(),
                target = aimed,
                localPos = aimed.InverseTransformPoint(hitPoint)
            });
        }

        // A target glows red while aimed at, or while it has marks on it
        foreach (Transform t in targets)
        {
            bool glow = active && (t == aimed || marks.Exists(m => m.target == t));
            SetLayer(t, glow ? glowLayer : 0);
        }
    }

    void LateUpdate()
    {
        // Keep each X stuck to its spot on the target, even when the camera turns
        foreach (Mark m in marks)
            PlaceOnScreen(m.ui, cam.WorldToScreenPoint(m.target.TransformPoint(m.localPos)));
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

    // Converts a screen position into a position on the canvas
    void PlaceOnScreen(RectTransform ui, Vector3 screenPos)
    {
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)ui.parent, screenPos, uiCam, out Vector2 local);
        ui.localPosition = local;
    }

    void EndDeadEye()
    {
        active = false;
        ClearMarks();
    }

    Transform FindTarget(Transform hit)
    {
        foreach (Transform t in targets)
            if (hit == t || hit.IsChildOf(t)) return t;
        return null;
    }

    void ClearMarks()
    {
        foreach (Mark m in marks) Destroy(m.ui.gameObject);
        marks.Clear();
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