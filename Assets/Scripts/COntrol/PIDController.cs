
using UnityEngine;

[System.Serializable]
public class PIDController
{
    [Header("PID Gains")]
    [Min(0f)] public float kp = 1f;
    [Min(0f)] public float ki = 0f;
    [Min(0f)] public float kd = 0f;

    [Header("Limits")]
    [Min(0f)] public float outputLimit = 10f;
    [Min(0f)] public float integralLimit = 5f;

    private float integral;
    private float previousMeasurement;
    private bool firstUpdate = true;

    public float Calculate(
        float setpoint,
        float measurement,
        float deltaTime)
    {
        if (deltaTime <= 0f)
            return 0f;

        // Error between desired and measured values
        float error = setpoint - measurement;

        // Derivative of the measurement
        // This avoids a sudden derivative spike when setpoint changes
        float derivative = 0f;

        if (!firstUpdate)
        {
            derivative =
                (measurement - previousMeasurement) / deltaTime;
        }

        previousMeasurement = measurement;
        firstUpdate = false;

        // Candidate integral
        float candidateIntegral = integral + error * deltaTime;

        candidateIntegral = Mathf.Clamp(
            candidateIntegral,
            -integralLimit,
            integralLimit
        );

        // PID output
        float p = kp * error;
        float i = ki * candidateIntegral;
        float d = -kd * derivative;

        float rawOutput = p + i + d;

        // Simple anti-windup:
        // Do not accumulate integral if saturation would get worse
        bool pushingFurtherIntoSaturation =
            (rawOutput > outputLimit && error > 0f) ||
            (rawOutput < -outputLimit && error < 0f);

        if (!pushingFurtherIntoSaturation)
            integral = candidateIntegral;

        // Recalculate with the accepted integral
        i = ki * integral;

        float output = p + i + d;

        return Mathf.Clamp(
            output,
            -outputLimit,
            outputLimit
        );
    }

    public void Reset()
    {
        integral = 0f;
        previousMeasurement = 0f;
        firstUpdate = true;
    }
}
