using UnityEngine;

public class GnomeSpawner : MonoBehaviour
{
    public GameObject gnomePrefab;
    public int countX = 30;
    public int countZ = 30;
    public float spacing = 2f;

    void Start()
    {
        for (int x = 0; x < countX; x++)
        {
            for (int z = 0; z < countZ; z++)
            {
                Vector3 pos = transform.position + new Vector3(x * spacing, 0, z * spacing);
                Instantiate(gnomePrefab, pos, gnomePrefab.transform.rotation, transform);
            }
        }
    }
}