using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CreateGrid))]
public class ClickRipple : MonoBehaviour
{
    public Camera cam;                       // leave empty to use the Main Camera
    public float waveSpeed = 6f;             // how fast the wave travels outwards
    public float waveWidth = 1f;             // how thick the wave ring is
    public float waveHeight = 1.5f;          // how high the cubes jump
    public float lifetime = 3f;              // seconds before a wave has faded out
    public Color flashColor = Color.white;   // colour the cubes flash as the wave passes

    class Ripple
    {
        public Vector3 centre;
        public float startTime;
    }

    readonly List<Ripple> ripples = new List<Ripple>();
    CreateGrid createGrid;
    MeshRenderer[] renderers;
    MaterialPropertyBlock block;

    void Start()
    {
        createGrid = GetComponent<CreateGrid>();
        if (cam == null) cam = Camera.main;

        // Look up each cube's renderer once
        renderers = new MeshRenderer[createGrid.grid.Length];
        for (int i = 0; i < renderers.Length; i++)
            renderers[i] = createGrid.grid[i].GetComponent<MeshRenderer>();

        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        // Click a cube to start a new wave from it
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                int index = System.Array.IndexOf(createGrid.grid, hit.transform);
                if (index >= 0)
                    ripples.Add(new Ripple { centre = createGrid.startPos[index], startTime = Time.time });
            }
        }

        // Forget waves that have faded out
        ripples.RemoveAll(r => Time.time - r.startTime > lifetime);
    }

    // Runs after Transformations, so the wave is added on top of its movement
    void LateUpdate()
    {
        if (ripples.Count == 0) return;

        for (int i = 0; i < createGrid.grid.Length; i++)
        {
            // How strongly the waves hit this cube right now
            float wave = 0f;
            foreach (Ripple r in ripples)
            {
                float age = Time.time - r.startTime;
                float distance = Vector3.Distance(createGrid.startPos[i], r.centre);
                float behindFront = distance - age * waveSpeed;    // 0 = the wave front is exactly here
                float fade = 1f - age / lifetime;                  // the wave gets weaker over time
                wave += Mathf.Exp(-(behindFront * behindFront) / (waveWidth * waveWidth)) * fade;
            }
            if (wave < 0.001f) continue;

            // Lift the cube
            createGrid.grid[i].localPosition += Vector3.up * wave * waveHeight;

            // Blend its current colour towards the flash colour
            renderers[i].GetPropertyBlock(block);
            Color current = block.GetColor("_BaseColor");
            block.SetColor("_BaseColor", Color.Lerp(current, flashColor, Mathf.Clamp01(wave)));
            renderers[i].SetPropertyBlock(block);
        }
    }
}