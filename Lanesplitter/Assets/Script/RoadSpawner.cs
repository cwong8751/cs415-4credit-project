using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoadSpawner : MonoBehaviour
{

    public GameObject roadPrefab;
    public Transform playerMotorcycle;

    public float individualRoadLength = 0f;
    public int startingRoadCount = 50;
    public float keepZoneBeforeDespawn = 50f;
    private float spawnLocationZ = 0f;

    public Queue<GameObject> spawnedRoads = new Queue<GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // get road length 
        individualRoadLength = roadPrefab.GetComponentInChildren<MeshRenderer>().bounds.size.z;
        for (int i = 0; i < startingRoadCount; i++)
        {
            // spawn default roads on launch 
            SpawnNewRoad();
        }
    }

    // Update is called once per frame
    void Update()
    {
        // if player has gone past the safe zone, despawn the road 
        if(playerMotorcycle.position.z - keepZoneBeforeDespawn > spawnLocationZ - (individualRoadLength * spawnedRoads.Count))
        {
            SpawnNewRoad();
            SpawnNewRoad();
            SpawnNewRoad();
            SpawnNewRoad();
            SpawnNewRoad();
            DestroyRoad();
            DestroyRoad();
            DestroyRoad();
            DestroyRoad();
        }
    }

    void SpawnNewRoad()
    {
        GameObject newRoad = Instantiate(roadPrefab, Vector3.forward * spawnLocationZ, Quaternion.identity);
        spawnedRoads.Enqueue(newRoad);
        spawnLocationZ += individualRoadLength;
    }

    void DestroyRoad()
    {
        GameObject despawnRoad = spawnedRoads.Dequeue();
        Destroy(despawnRoad);
    }
}
