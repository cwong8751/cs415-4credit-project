using UnityEngine;

public class TrafficCarController : MonoBehaviour
{

    Rigidbody rb;
    Transform playerMotorcycle;
    Vector3 trafficCarDirection;
    float speed, despawnDistance, spawnDistance;

    public void Init(Transform player, float speed, bool oncoming, float behind, float ahead)
    {
        playerMotorcycle = player;
        this.speed = speed;
        this.despawnDistance = behind;
        this.spawnDistance = ahead;
        
        if(oncoming)
        {
            trafficCarDirection = Vector3.forward;
        }
        else
        {
            trafficCarDirection = Vector3.back;
        }
    }

    // attach the rigidbody for the traffic spwaner controller to work 
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        rb.MovePosition(rb.position + trafficCarDirection * speed * Time.fixedDeltaTime);
    }

    // Update is called once per frame
    void Update()
    {
        float dz = transform.position.z - playerMotorcycle.position.z;
        if (dz < -despawnDistance || dz > spawnDistance) Destroy(gameObject);
    }
}
