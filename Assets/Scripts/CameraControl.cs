using UnityEngine;

public class CameraControl : MonoBehaviour
{
    CreateGrid createGrid;

    public float distance = 10.0f;
    public float orbitSpeed = 2.0f;

    float angle = 0.0f;

    Vector3 offset;


    void Start()
    {
        createGrid = GetComponent<CreateGrid>();

        offset = new Vector3(distance, 0, 0);
    }


    void Update()
    {
// The grid is built around (0,0,0) in GetCoordinates
Vector3 cubeCenter = Vector3.zero;


        Camera.main.transform.LookAt(cubeCenter);


        angle += orbitSpeed * Time.deltaTime;


        Vector3 newPosition =
            Quaternion.Euler(0, angle, 0)
            * offset
            + cubeCenter;


        Camera.main.transform.position =
            newPosition;
    }
}