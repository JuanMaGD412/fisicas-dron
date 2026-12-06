
using UnityEngine;

public class DroneMotor : MonoBehaviour
{
    [Header("Motor Configuration")]
    [Min(1f)]
    public float maxRPM = 10000f;

    [Min(0.001f)]
    public float motorTimeConstant = 0.08f;

    [Range(-1, 1)]
    public int spinDirection = 1;

    [Header("Aerodynamic Coefficients")]
    [Min(0f)]
    public float thrustCoefficient = 0.00000268f;

    [Min(0f)]
    public float torqueCoefficient = 0.0000000268f;

    [Header("Motor Input")]
    [Range(0f, 1f)]
    public float targetThrottle = 0f;

    [Header("Motor State (Read Only)")]
    [SerializeField] private float currentRPM;
    [SerializeField] private float angularVelocity;
    [SerializeField] private float thrust;
    [SerializeField] private float reactionTorque;

    public float CurrentRPM => currentRPM;
    public float AngularVelocity => angularVelocity;
    public float Thrust => thrust;
    public float ReactionTorque => reactionTorque;

    private void FixedUpdate()
    {
        UpdateMotorSpeed();
        CalculateAerodynamics();
    }

    private void UpdateMotorSpeed()
    {
        float targetRPMValue = targetThrottle * maxRPM;

       
        float response = 1f - Mathf.Exp(
            -Time.fixedDeltaTime / motorTimeConstant
        );

        currentRPM += (targetRPMValue - currentRPM) * response;

       
        angularVelocity = currentRPM * (2f * Mathf.PI / 60f);
    }

    private void CalculateAerodynamics()
    {
        float omegaSquared = angularVelocity * angularVelocity;

        
        thrust = thrustCoefficient * omegaSquared;

     
        reactionTorque =
            -spinDirection * torqueCoefficient * omegaSquared;
    }
}
