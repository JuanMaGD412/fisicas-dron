
using UnityEngine;

[RequireComponent(typeof(DroneConfiguration))]
public class FlightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DroneConfiguration configuration;

    [Header("Desired Angles (degrees)")]
    [Range(-45f, 45f)]
    public float desiredRoll = 0f;

    [Range(-45f, 45f)]
    public float desiredPitch = 0f;

    [Range(-180f, 180f)]
    public float desiredYaw = 0f;

    [Header("Angle PID")]
    public PIDController rollAnglePID = new PIDController();
    public PIDController pitchAnglePID = new PIDController();
    public PIDController yawAnglePID = new PIDController();

    [Header("Rate PID")]
    public PIDController rollRatePID = new PIDController();
    public PIDController pitchRatePID = new PIDController();
    public PIDController yawRatePID = new PIDController();

    [Header("Desired Angular Rates (degrees/second)")]
    [SerializeField] private float desiredRollRate;
    [SerializeField] private float desiredPitchRate;
    [SerializeField] private float desiredYawRate;

    [Header("Measured State")]
    [SerializeField] private Vector3 currentAngles;
    [SerializeField] private Vector3 currentAngularRates;

    [Header("Controller Outputs (N.m)")]
    [SerializeField] private float rollTorqueCommand;
    [SerializeField] private float pitchTorqueCommand;
    [SerializeField] private float yawTorqueCommand;

    private Rigidbody droneBody;

    public float RollTorqueCommand => rollTorqueCommand;
    public float PitchTorqueCommand => pitchTorqueCommand;
    public float YawTorqueCommand => yawTorqueCommand;

    private void Awake()
    {
        if (configuration == null)
            configuration = GetComponent<DroneConfiguration>();

        droneBody = GetComponent<Rigidbody>();

        ConfigureDefaultGains();
    }

    private void FixedUpdate()
    {
        ReadDroneState();
        CalculateAngleControl();
        CalculateRateControl();
    }

    private void ReadDroneState()
    {
        Vector3 angles = transform.localEulerAngles;

        currentAngles.x = Mathf.DeltaAngle(0f, angles.x);
        currentAngles.y = Mathf.DeltaAngle(0f, angles.y);
        currentAngles.z = Mathf.DeltaAngle(0f, angles.z);

        Vector3 localAngularVelocity =
            transform.InverseTransformDirection(
                droneBody.angularVelocity
            );

        currentAngularRates =
            localAngularVelocity * Mathf.Rad2Deg;
    }

    private void CalculateAngleControl()
    {
        float dt = Time.fixedDeltaTime;

        float rollTarget = currentAngles.z +
            Mathf.DeltaAngle(currentAngles.z, desiredRoll);

        float pitchTarget = currentAngles.x +
            Mathf.DeltaAngle(currentAngles.x, desiredPitch);

        float yawTarget = currentAngles.y +
            Mathf.DeltaAngle(currentAngles.y, desiredYaw);

        desiredRollRate = rollAnglePID.Calculate(
            rollTarget, currentAngles.z, dt);

        desiredPitchRate = pitchAnglePID.Calculate(
            pitchTarget, currentAngles.x, dt);

        desiredYawRate = yawAnglePID.Calculate(
            yawTarget, currentAngles.y, dt);
    }

    private void CalculateRateControl()
    {
        float dt = Time.fixedDeltaTime;

        rollTorqueCommand = rollRatePID.Calculate(
            desiredRollRate, currentAngularRates.z, dt);

        pitchTorqueCommand = pitchRatePID.Calculate(
            desiredPitchRate, currentAngularRates.x, dt);

        yawTorqueCommand = yawRatePID.Calculate(
            desiredYawRate, currentAngularRates.y, dt);
    }

    public void ResetControllers()
    {
        rollAnglePID.Reset();
        pitchAnglePID.Reset();
        yawAnglePID.Reset();

        rollRatePID.Reset();
        pitchRatePID.Reset();
        yawRatePID.Reset();

        rollTorqueCommand = 0f;
        pitchTorqueCommand = 0f;
        yawTorqueCommand = 0f;

        desiredRollRate = 0f;
        desiredPitchRate = 0f;
        desiredYawRate = 0f;
    }

    private void ConfigureDefaultGains()
    {
        // Outer loop: angle to angular rate.
        SetPID(rollAnglePID, 4f, 0f, 0f, 90f, 30f);
        SetPID(pitchAnglePID, 4f, 0f, 0f, 90f, 30f);
        SetPID(yawAnglePID, 2f, 0f, 0f, 60f, 30f);

        // Inner loop: angular rate to torque.
        SetPID(rollRatePID, 0.006f, 0f, 0.0001f, 0.6f, 20f);
        SetPID(pitchRatePID, 0.006f, 0f, 0.0001f, 0.6f, 20f);
        SetPID(yawRatePID, 0.0004f, 0f, 0.00002f, 0.04f, 20f);
    }

    private void SetPID(
        PIDController pid,
        float kp,
        float ki,
        float kd,
        float outputLimit,
        float integralLimit)
    {
        pid.kp = kp;
        pid.ki = ki;
        pid.kd = kd;
        pid.outputLimit = outputLimit;
        pid.integralLimit = integralLimit;
    }
}
