using System;
using System.Data;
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
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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
            if (gear == 0) gearText.text = "Gear: 1";
            else if (gear == 1) gearText.text = "Gear: N";
            else gearText.text = "Gear: " + gear;
        }

        if(Keyboard.current.zKey.wasPressedThisFrame)
        {
            Shift(-1);
            if (gear == 0) gearText.text = "Gear: 1";
            else if (gear == 1) gearText.text = "Gear: N";
            else gearText.text = "Gear: " + gear;
        }

        if(Keyboard.current.upArrowKey.isPressed)
        {
            throttle = Mathf.MoveTowards(throttle, 1f, throttleRiseRate);
        }
        else
        {
            throttle = Mathf.MoveTowards(throttle, 0f, throttleFallRate);
        }

       

        if(Keyboard.current.downArrowKey.isPressed)
        {
            brake = Mathf.MoveTowards(brake, 1f, brakeRiseRate);
        }
        else
        {
            brake = Mathf.MoveTowards(brake, 0f, brakeFallRate);
        }

        if(Keyboard.current.leftArrowKey.isPressed)
        {

        }

        if(Keyboard.current.rightArrowKey.isPressed)
        {

        }

        // update the speed text
        speedText.text = (wheelSpeed * 3.6).ToString("F0") + " km/h";

        // update tachometer
        float smoothRpm = currentRpm;
        smoothRpm = Mathf.Lerp(smoothRpm, currentRpm, 15f * Time.deltaTime);
        tachometer.value = Mathf.InverseLerp(0f, maxRpm, smoothRpm);
        transform.Translate(Vector3.forward * wheelSpeed * Time.deltaTime);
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
    }
}
