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

    public float stopSpawningDistance = 200f; // cap to stop spawning roads, replacing the older method so that we can spawn more and it doesnt look weird. 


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
        // spawn until we hit the stop spawning distance 
        while(spawnLocationZ < playerMotorcycle.transform.position.z + stopSpawningDistance)
        {
            SpawnNewRoad();
        }

        // despawn the last roads 
        while (spawnedRoads.Count > 0)
        {
            GameObject oldestRoad = spawnedRoads.Peek();

            float roadDistanceToPlayer = oldestRoad.transform.position.z + individualRoadLength;
            if(roadDistanceToPlayer < playerMotorcycle.position.z - keepZoneBeforeDespawn)
            {
                spawnedRoads.Dequeue();
                DestroyRoad();
            }
            else
            {
                break;
            }
        }

        //// if player has gone past the safe zone, despawn the road 
        //if(playerMotorcycle.position.z - keepZoneBeforeDespawn > spawnLocationZ - (individualRoadLength * spawnedRoads.Count))
        //{
        //    SpawnNewRoad();
        //    SpawnNewRoad();
        //    SpawnNewRoad();
        //    SpawnNewRoad();
        //    SpawnNewRoad();
        //    DestroyRoad();
        //    DestroyRoad();
        //    DestroyRoad();
        //    DestroyRoad();
        //}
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
