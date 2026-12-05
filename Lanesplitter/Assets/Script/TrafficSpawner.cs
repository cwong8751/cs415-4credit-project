using UnityEngine;

public class TrafficSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Lane
    {
        public float positionX;
        public bool isOncomingTraffic; // traffic drives on the left 
        public float speed;
    }

    public Transform playerMotorcycle;
    public GameObject[] carPrefabs;
    public Lane[] lanes;

    public float spawnDistance = 100f;
    public float despawnDistance = 50f;
    public float minGap = 20f;
    public Vector2 spawnInterval = new Vector2(0.4f, 1.2f);
    public float vehiclePositionY = 0f; // so that the cars dont clip into the ground 

    Transform[] lastCar;
    float timer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        lastCar = new Transform[lanes.Length];
    }

    static float GetBottomY(GameObject go)
{
    Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
    float min = renderers[0].bounds.min.y;
    for (int i = 1; i < renderers.Length; i++)
        min = Mathf.Min(min, renderers[i].bounds.min.y);
    return min;
}

    // Update is called once per frame
    void Update()
    {
        timer -= Time.deltaTime;
        
        // if not enough time then dont generate a new car
        if (timer > 0f)
        {
            return;
        }

        timer = Random.Range(spawnInterval.x, spawnInterval.y);

        int laneChosen = Random.Range(0, lanes.Length);
        Lane lane = lanes[laneChosen];
        float z = playerMotorcycle.position.z + spawnDistance;

        // stop cars from spawning in each other 
        if (lastCar[laneChosen] != null &&
    Mathf.Abs(lastCar[laneChosen].position.z - z) < minGap) return;

        var newCarPrefab = carPrefabs[Random.Range(0, carPrefabs.Length)];
        Quaternion rotation = Quaternion.Euler(0f, 0f, 0f);

        if(lane.isOncomingTraffic)
        {
            rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        GameObject spawnedNewCarPrefab = Instantiate(newCarPrefab, new Vector3(lane.positionX, 0f, z), rotation);

        // stick the car to the ground 
        float bottom = GetBottomY(spawnedNewCarPrefab);
        // spawnedNewCarPrefab.transform.position += Vector3.up * (vehiclePositionY - bottom);

        // initialize the car
        spawnedNewCarPrefab.GetComponent<TrafficCarController>().Init(playerMotorcycle, lane.speed, lane.isOncomingTraffic,
                                            despawnDistance, spawnDistance + 50f);

        lastCar[laneChosen] = spawnedNewCarPrefab.transform;
    }
}
