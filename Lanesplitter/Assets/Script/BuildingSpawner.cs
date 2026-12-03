using UnityEngine;

public class BuildingSpawner : MonoBehaviour
{
    public GameObject[] buildingPrefabs;
    public Transform[] leftAnchors;
    public Transform[] rightAnchors;

    public float leftYRotation = 90f;
    public float rightYRotation = -90f;

    void Start()
    {
        Populate(leftAnchors, leftYRotation);
        Populate(rightAnchors, rightYRotation);
    }

    void Populate(Transform[] anchors, float yRot)
    {
        foreach (Transform anchor in anchors)
        {
            // get building prefab 
            GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
            // create the buildings on both sides 
            Instantiate(prefab, anchor.position,
                        anchor.rotation * Quaternion.Euler(0f, yRot, 0f), transform);
        }
    }
}
