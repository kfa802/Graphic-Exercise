using UnityEngine;

public class Transformations : MonoBehaviour
{
    CreateGrid createGrid;

    Vector3[] startPos;

    Vector3 startScale;

    // Random starting positions for the distortion and colours
    float[] randomOffsets;

    // Cached renderers and one shared property block for the colours
    MeshRenderer[] renderers;
    MaterialPropertyBlock block;


    [Header("Movement Controls")]
    public float moveFrequency = 2f;
    public float moveAmplitude = 1f;
    public float moveOffset = 0f;


    [Header("Scale Controls")]
    public float scaleFrequency = 2f;
    public float scaleAmplitude = 0.5f;
    public float scaleOffset = 1f;


    [Header("Rotation Controls")]
    public float rotationSpeed = 50f;


    [Header("Color Controls")]
    public float colorSpeed = 2f;


    [Header("Distortion Controls")]
    public float distortionSpeed = 2f;
    public float distortionAmount = 1f;
    public float randomStartRange = 10f;


    void Start()
    {
        createGrid = GetComponent<CreateGrid>();

        startPos = createGrid.startPos;

        startScale = createGrid.grid[0].localScale;

        // Create a random offset for every cube
        randomOffsets = new float[createGrid.grid.Length];

        for (int i = 0; i < randomOffsets.Length; i++)
        {
            randomOffsets[i] = Random.Range(0f, randomStartRange);
        }

        // Look up each cube's renderer once, instead of every frame
        renderers = new MeshRenderer[createGrid.grid.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i] = createGrid.grid[i].GetComponent<MeshRenderer>();
        }

        block = new MaterialPropertyBlock();
    }


    void Update()
    {
        for (int i = 0, z = 0; z < createGrid.gridResolution; z++)
        {
            for (int y = 0; y < createGrid.gridResolution; y++)
            {
                for (int x = 0; x < createGrid.gridResolution; x++, i++)
                {
                    Transform cube = createGrid.grid[i];


                    // -----------------------------
                    // MOVEMENT
                    // -----------------------------

                    float movement = Mathf.Sin(
                        Time.time * moveFrequency
                        + moveOffset
                        + randomOffsets[i]
                    ) * moveAmplitude;

                    cube.localPosition =
                        startPos[i] + Vector3.up * movement;


                    // -----------------------------
                    // COS SCALING
                    // -----------------------------

                    // + scaleOffset keeps the scale above zero
                    float scale = Mathf.Cos(
                        Time.time * scaleFrequency
                        + randomOffsets[i]
                    ) * scaleAmplitude
                    + scaleOffset;

                    cube.localScale = startScale * scale;


                    // -----------------------------
                    // DIFFERENT ROTATION DIRECTIONS
                    // -----------------------------

                    // Every other cube spins the opposite way
                    float direction = (i % 2 == 0) ? 1f : -1f;

                    cube.Rotate(
                        Vector3.forward
                        * direction
                        * rotationSpeed
                        * Time.deltaTime
                    );


                    // -----------------------------
                    // SMOOTH SHIFTING COLOUR
                    // -----------------------------

                    // Each cube cycles through the rainbow,
                    // starting at its own random point
                    float hue = Mathf.Repeat(
                        Time.time * colorSpeed * 0.1f
                        + randomOffsets[i] / randomStartRange,
                        1f
                    );

                    // Sets the colour per cube without copying the material
                    block.SetColor("_BaseColor", Color.HSVToRGB(hue, 0.8f, 1f));
                    renderers[i].SetPropertyBlock(block);


                    // -----------------------------
                    // SIDEWAYS DISTORTION
                    // -----------------------------

                    // A Sin wave slides each cube on X and Z.
                    // The phase shifts with the row (y), so rows
                    // are out of step, and each cube also starts
                    // at its own random point
                    float wave = Mathf.Sin(
                        Time.time * distortionSpeed
                        - y * 0.7f
                        + randomOffsets[i]
                    );

                    float distortion = wave * distortionAmount;

                    // Move the cube on X and Z
                    cube.localPosition += new Vector3(
                        distortion,
                        0f,
                        distortion
                    );
                }
            }
        }
    }
}