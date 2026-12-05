using JetBrains.Annotations;
using System;
using System.Data;
using Unity.Profiling;
using Unity.XR.Oculus.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerMotorcycleController : MonoBehaviour
{

    // motorcycle physics 
    public float wheelSpeed = 0f;
    public float engineSpeed = 0f;
    public int gear = 1; // gear 0 = 1, gear 1 = N, gear 2 = 1... and so on. use 1 down 5 up shifter pattern. 
    public int minGear = 0;
    public int maxGear = 6;
    public float finalDrive = 3.285f / 1; // reference bike suzuki gw250, rear socket 46 teeth 520 pitch. 
    public float reductionRatio = 3.238f;
    public float rearTireRadius = 0.314f;
    public float currentRpm = 0f;
    public float maxRpm = 10000f;
    public float minRpm = 0f;
   

    public float[] gearRatios = { 2.416f, 1.529f, 1.181f, 1.043f, 0.909f, 0.807f };

    public float idleRpm = 1200f;

    // throttle and brakes
    public float throttle = 0f, brake = 0f;

    // physics
    public float acceleration = 0f, engineBraking = 0f;
    public float wetMass = 258f; // stock bike wet weight 183kg + average 75kg rider 
    public float engineInertia = 0.025f;
    public float drivetrainEfficiency = 0.9f; // standard chain drive system 
    public float cdA = 0.4f; // value from claude 
    public float rollingCoefficient = 0.01f;
    public float gravity = 9.81f;
    public float maximumBrakeForce = 2530f;
    public float launchRpm = 2500f;
    public float enginerInertia = 0.025f;

    static readonly float[] rpmPts = { 1200, 3000, 4000, 5000, 6500, 7500, 8500, 9500, 10000 };
    static readonly float[] nmPts = { 10, 15, 18, 20, 22, 21.3f, 20.1f, 17, 15 };


    // brake and throttle controls 
    public float throttleRiseRate = 4f;   // how fast throttle goes 0 -> 1 per second
    public float throttleFallRate = 8f;   // how fast it snaps back when released
    public float brakeRiseRate = 6f;
    public float brakeFallRate = 10f;

    // control ui elements
    public TMPro.TMP_Text gearText;
    public TMPro.TMP_Text speedText;
    public Slider tachometer;

    // turning related
    float leanAngle;
    public float maxLeanAngle = 40f; // edge of the lean angle of the stock suzuki gw250 at moderate speeds
    public float maxYawRateDegree = 120f;
    public float steerRate = 5f;
    public float leanSmoothFactor = 6f;
    public float steeringRecenterRate = 10f;
    public Transform motorcycleModel; // reference to mcycle prefab itself to control its leaning
    float currentYawRate;

    // since the default meshy model needs to be rotated -90, 0, -90 to stay upright, save the local rotation to multiply it to the lean 
    Quaternion baseRotation; 
    float steering;

    // player values 
    public float totalHealth = 100;
    public float totalGas = 100;

    float currentHealth;
    float currentGas;
    float score;
    float distanceTraveled = 0f; // meters 

    public Slider GasGauge;
    public Slider HealthGauge;
    public TMPro.TMP_Text scoreText;

    // collison related (walls)
    public Rigidbody rb;


    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        baseRotation = motorcycleModel.localRotation;

        // init player values
        currentHealth = totalHealth;
        currentGas = totalGas;
        score = 0;

        // update vals 
        GasGauge.value = currentGas * 0.01f;
        HealthGauge.value = currentHealth * 0.01f;
        scoreText.text = "Score: " + score;

        // get rigid body
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        // user input 
        // x is up gear, z is down gear
        // wasd is movement
        // 
        
        if(Keyboard.current.xKey.wasPressedThisFrame)
        {
            Shift(1);
            if (gear == 0) gearText.text = "1";
            else if (gear == 1) gearText.text = "N";
            else gearText.text = gear.ToString();
        }

        if(Keyboard.current.zKey.wasPressedThisFrame)
        {
            Shift(-1);
            if (gear == 0) gearText.text = "1";
            else if (gear == 1) gearText.text = "N";
            else gearText.text = gear.ToString();
        }

        if(Keyboard.current.upArrowKey.isPressed)
        {
            throttle = Mathf.MoveTowards(throttle, 1f, throttleRiseRate * Time.deltaTime);
        }
        else
        {
            throttle = Mathf.MoveTowards(throttle, 0f, throttleFallRate * Time.deltaTime);
        }

       

        if(Keyboard.current.downArrowKey.isPressed)
        {
            brake = Mathf.MoveTowards(brake, 1f, brakeRiseRate * Time.deltaTime);
        }
        else
        {
            brake = Mathf.MoveTowards(brake, 0f, brakeFallRate * Time.deltaTime);
        }

        if(Keyboard.current.leftArrowKey.isPressed)
        {
            if (steering > 0f) steering = 0f;
            steering = Mathf.MoveTowards(steering, -1, steerRate * Time.deltaTime);

            // calculate turn rate depending on speed
            float maxLateralAcceleration = gravity * Mathf.Tan(maxLeanAngle * Mathf.Deg2Rad);
            float yawLimitDegrees;

            if(wheelSpeed > 0.1f)
            {
                yawLimitDegrees = Mathf.Min(maxYawRateDegree, maxLateralAcceleration / wheelSpeed * Mathf.Rad2Deg);
            }
            else
            {
                yawLimitDegrees = maxYawRateDegree;
            }

            float yawRateDegrees = steering * yawLimitDegrees * Mathf.Clamp01(wheelSpeed / 1.5f);
            //transform.Rotate(0f, yawRateDegrees * Time.deltaTime, 0f);
            currentYawRate = yawRateDegrees; // since we are using rigidbody 

            // lean physics 
            float yawRateRadians = yawRateDegrees * Mathf.Deg2Rad;
            float targetLean = Mathf.Atan(wheelSpeed * yawRateRadians / gravity) * Mathf.Rad2Deg;
            leanAngle = Mathf.Lerp(leanAngle, targetLean, leanSmoothFactor * Time.deltaTime);
            motorcycleModel.localRotation = Quaternion.AngleAxis(-leanAngle, Vector3.forward) * baseRotation;
        }

        if(Keyboard.current.rightArrowKey.isPressed)
        {
            if (steering < 0f) steering = 0f; // reset steering so that it doesnt steer the opposite direction initially 
            steering = Mathf.MoveTowards(steering, 1, steerRate * Time.deltaTime);

            // calculate turn rate depending on speed
            float maxLateralAcceleration = gravity * Mathf.Tan(maxLeanAngle * Mathf.Deg2Rad);
            float yawLimitDegrees;

            if (wheelSpeed > 0.1f)
            {
                yawLimitDegrees = Mathf.Min(maxYawRateDegree, maxLateralAcceleration / wheelSpeed * Mathf.Rad2Deg);
            }
            else
            {
                yawLimitDegrees = maxYawRateDegree;
            }

            float yawRateDegrees = steering * yawLimitDegrees * Mathf.Clamp01(wheelSpeed / 1.5f);
            // transform.Rotate(0f, yawRateDegrees * Time.deltaTime, 0f);
            currentYawRate = yawRateDegrees; // since we are using rigidbody 

            // lean physics 
            float yawRateRadians = yawRateDegrees * Mathf.Deg2Rad;
            float targetLean = Mathf.Atan(wheelSpeed * yawRateRadians / gravity) * Mathf.Rad2Deg;
            leanAngle = Mathf.Lerp(leanAngle, targetLean, leanSmoothFactor * Time.deltaTime);
            motorcycleModel.localRotation = Quaternion.AngleAxis(-leanAngle, Vector3.forward) * baseRotation;
        }

        if(!Keyboard.current.leftArrowKey.isPressed && !Keyboard.current.rightArrowKey.isPressed)
        {
            steering = Mathf.MoveTowards(steering, 0, steeringRecenterRate * Time.deltaTime);

            float maxLateralAcceleration = gravity * Mathf.Tan(maxLeanAngle * Mathf.Deg2Rad);
            float yawLimitDegrees;

            if (wheelSpeed > 0.1f)
            {
                yawLimitDegrees = Mathf.Min(maxYawRateDegree, maxLateralAcceleration / wheelSpeed * Mathf.Rad2Deg);
            }
            else
            {
                yawLimitDegrees = maxYawRateDegree;
            }

            float yawRateDegrees = steering * yawLimitDegrees * Mathf.Clamp01(wheelSpeed / 1.5f);
            // transform.Rotate(0f, yawRateDegrees * Time.deltaTime, 0f);
            currentYawRate = yawRateDegrees; // since we are using rigidbody 

            // lean eases back toward upright as steering reaches 0
            float yawRateRadians = yawRateDegrees * Mathf.Deg2Rad;
            float targetLean = Mathf.Atan(wheelSpeed * yawRateRadians / gravity) * Mathf.Rad2Deg;
            leanAngle = Mathf.Lerp(leanAngle, targetLean, leanSmoothFactor * Time.deltaTime);
            motorcycleModel.localRotation = Quaternion.AngleAxis(-leanAngle, Vector3.forward) * baseRotation;
        }

        // update the speed text
        speedText.text = (wheelSpeed * 3.6).ToString("F0"); // no need attach unit because unit is in canvas 

        // update tachometer
        float smoothRpm = currentRpm;
        smoothRpm = Mathf.Lerp(smoothRpm, currentRpm, 15f * Time.deltaTime);
        tachometer.value = Mathf.InverseLerp(0f, maxRpm, smoothRpm);
        // transform.Translate(Vector3.forward * wheelSpeed * Time.deltaTime);

        // update the score. right now, distance travelled is tied to the score 
        score = distanceTraveled; // use distance in m
        scoreText.text = "Score: " + Mathf.Round(score);
    }

    public float getEngineBrakingForce(float rpm)
    {
        return 2f + rpm * 0.0008f;
    }

    // shift up +1, shift down -1
    public void Shift(int direction) 
    {
        int newGear = Mathf.Clamp(gear + direction, minGear, maxGear);
        if(newGear != gear)
        {
            gear = newGear;
        }
    }

    public float getOverallRatio()
    {
        if (gear == 1) return 0f; // neutral
        int shifterPosition = (gear == 0) ? 0 : gear - 1;

        return finalDrive * gearRatios[shifterPosition] * reductionRatio;
    }

    public float getTorqueAtRpm(float rpm)
    {
        rpm = Mathf.Clamp(rpm, rpmPts[0], rpmPts[rpmPts.Length - 1]);

        for (int i = 1; i < rpmPts.Length; i++)
        {
            if (rpm <= rpmPts[i])
            {
                if(rpm <= rpmPts[i])
                {
                    return Mathf.Lerp(nmPts[i - 1], nmPts[i], Mathf.InverseLerp(rpmPts[i - 1], rpmPts[i], rpm));
                }
            }
        }
        return nmPts[nmPts.Length - 1];
    }

    private void FixedUpdate()
    {
        // clamp wheel speed when in collision 
        wheelSpeed = Mathf.Min(wheelSpeed, rb.linearVelocity.magnitude + 0.5f);

        float deltaTime = Time.fixedDeltaTime;
        float radPerRpm = 2f * Mathf.PI / 60f;
        float gearRatio = getOverallRatio();

        // calculate drag/friction 
        float drag = 0.5f * 1.2f * cdA * (wheelSpeed * wheelSpeed);
        float roll = wheelSpeed > 0.01f ? rollingCoefficient * wetMass * gravity : 0f;
        float brakeForce = wheelSpeed > 0.01f ? brake * maximumBrakeForce : 0f;
        float totalResistanceForce = drag + roll + brakeForce;

        // calculate torque and power 
        
        // if gearing is neutral 
        if(gearRatio == 0)
        {
            // throttle revs engine but does not move wheel 
            float torque = throttle * getTorqueAtRpm(currentRpm);
            if(currentRpm >= maxRpm)
            {
                torque = Mathf.Min(torque, 0f);
            }

            float engineSpeed = currentRpm * radPerRpm + torque / engineInertia * deltaTime;
            currentRpm = Mathf.Clamp(torque / radPerRpm, idleRpm, maxRpm);
            wheelSpeed = Mathf.Max(0f, wheelSpeed - (totalResistanceForce / wetMass) * deltaTime);
        }
        else
        {
            // engine in gear, wheel rpm matching wheel speed
            float engineRpm = (wheelSpeed / rearTireRadius) * gearRatio / radPerRpm;

            // calculate torque 
            float torque = throttle * getTorqueAtRpm(Mathf.Max(engineRpm, launchRpm))
                - (1f - throttle) * getEngineBrakingForce(engineRpm);
            if(engineRpm >= maxRpm)
            {
                torque = Mathf.Min(torque, 0f);
            }

            float effectiveMass = wetMass + engineInertia * gearRatio * gearRatio / (rearTireRadius * rearTireRadius);
            float acceleration = (torque * gearRatio * drivetrainEfficiency / rearTireRadius - totalResistanceForce) / effectiveMass;
            wheelSpeed = Mathf.Max(0f, wheelSpeed + acceleration * deltaTime);

            engineRpm = (wheelSpeed / rearTireRadius) * gearRatio / radPerRpm;

            currentRpm = Mathf.Max(idleRpm, Mathf.Max(engineRpm, throttle * launchRpm));

        }
        engineSpeed = currentRpm;

        // new move because using rigidbody 
        Quaternion newRotation = rb.rotation * Quaternion.Euler(0f, currentYawRate * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(newRotation);
        rb.linearVelocity = newRotation * Vector3.forward * wheelSpeed;

        // record traveled distance 
        distanceTraveled += wheelSpeed * Time.fixedDeltaTime;
    }
}
