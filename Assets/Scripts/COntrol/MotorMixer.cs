
using UnityEngine;

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(DroneConfiguration))]
[RequireComponent(typeof(FlightController))]
public class MotorMixer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DroneConfiguration configuration;
    [SerializeField] private FlightController flightController;

    [Header("Collective Thrust")]
    [Min(0f)]
    public float collectiveThrust = 11.772f;

    [Header("Motor Outputs (Newtons)")]
    [SerializeField] private float[] motorThrusts = new float[4];

    [Header("Safety")]
    public bool motorsArmed = false;

    [Header("Mixer Telemetry")]
    [SerializeField] private float allocationScale = 1f;
    [SerializeField] private float actualCollectiveThrust;

    private DroneMotor[] motors;
    private float[] maxMotorThrusts = new float[4];
    private float[] differential = new float[4];

    private void Awake()
    {
        if (configuration == null)
            configuration = GetComponent<DroneConfiguration>();

        if (flightController == null)
            flightController = GetComponent<FlightController>();

        if (configuration.motorMounts == null ||
            configuration.motorMounts.Length != 4)
        {
            Debug.LogError(
                "MotorMixer requires exactly 4 motors.", this);

            enabled = false;
            return;
        }

        motors = new DroneMotor[4];

        for (int i = 0; i < 4; i++)
        {
            Transform mount = configuration.motorMounts[i];

            if (mount == null)
            {
                Debug.LogError(
                    $"Motor mount {i} is missing.", this);

                enabled = false;
                return;
            }

            motors[i] = mount.GetComponent<DroneMotor>();

            if (motors[i] == null)
            {
                Debug.LogError(
                    $"DroneMotor missing on {mount.name}.", this);

                enabled = false;
                return;
            }
        }
    }

    private void FixedUpdate()
    {
        if (!motorsArmed)
        {
            StopMotors();
            return;
        }

        CalculateMaximumThrust();
        MixMotorThrusts();
        ApplyMotorCommands();
    }

    private void CalculateMaximumThrust()
    {
        for (int i = 0; i < motors.Length; i++)
        {
            float omegaMax =
                motors[i].maxRPM * (2f * Mathf.PI / 60f);

            maxMotorThrusts[i] =
                motors[i].thrustCoefficient *
                omegaMax * omegaMax;
        }
    }

    private void MixMotorThrusts()
    {
        float L = configuration.armLength;

        if (L <= 0f)
            return;

        float roll = flightController.RollTorqueCommand;
        float pitch = flightController.PitchTorqueCommand;
        float yaw = flightController.YawTorqueCommand;

        float kT = motors[0].thrustCoefficient;
        float kQ = motors[0].torqueCoefficient;

        float yawFactor = 0f;

        if (kT > 0f && kQ > 0f)
        {
            yawFactor = yaw * kT / (4f * kQ);
        }

        // Motor order: FL, FR, RL, RR.
        //
        // Roll: rotation around local Z.
        // Pitch: rotation around local X.
        // Yaw: rotation around local Y.

        // Front Left
        differential[0] =
            -pitch / (4f * L)
            - roll / (4f * L)
            - yawFactor * motors[0].spinDirection;

        // Front Right
        differential[1] =
            -pitch / (4f * L)
            + roll / (4f * L)
            - yawFactor * motors[1].spinDirection;

        // Rear Left
        differential[2] =
            pitch / (4f * L)
            - roll / (4f * L)
            - yawFactor * motors[2].spinDirection;

        // Rear Right
        differential[3] =
            pitch / (4f * L)
            + roll / (4f * L)
            - yawFactor * motors[3].spinDirection;

        // Find the smallest motor thrust limit.
        float minimumMaximumThrust = maxMotorThrusts[0];

        for (int i = 1; i < 4; i++)
        {
            minimumMaximumThrust = Mathf.Min(
                minimumMaximumThrust,
                maxMotorThrusts[i]
            );
        }

        // Limit collective thrust.
        float maximumCollective =
            minimumMaximumThrust * 4f;

        actualCollectiveThrust = Mathf.Clamp(
            collectiveThrust,
            0f,
            maximumCollective
        );

        float baseThrust = actualCollectiveThrust / 4f;

        // Calculate a common scale to prevent
        // negative or excessive motor thrust.

        allocationScale = 1f;

        for (int i = 0; i < 4; i++)
        {
            float d = differential[i];

            if (d > 0f)
            {
                float available =
                    maxMotorThrusts[i] - baseThrust;

                allocationScale = Mathf.Min(
                    allocationScale,
                    available / d
                );
            }
            else if (d < 0f)
            {
                allocationScale = Mathf.Min(
                    allocationScale,
                    baseThrust / -d
                );
            }
        }

        allocationScale = Mathf.Clamp01(allocationScale);

        // Final motor thrust distribution.
        for (int i = 0; i < 4; i++)
        {
            motorThrusts[i] = Mathf.Clamp(
                baseThrust +
                differential[i] * allocationScale,
                0f,
                maxMotorThrusts[i]
            );
        }
    }

    private void ApplyMotorCommands()
    {
        for (int i = 0; i < motors.Length; i++)
        {
            DroneMotor motor = motors[i];

            float maxThrust = maxMotorThrusts[i];

            if (maxThrust <= 0f)
            {
                motor.targetThrottle = 0f;
                continue;
            }

            float thrustRatio = Mathf.Clamp01(
                motorThrusts[i] / maxThrust
            );

            // F = kT * omega²
            // Throttle = sqrt(F / Fmax)

            motor.targetThrottle =
                Mathf.Sqrt(thrustRatio);
        }
    }

    private void StopMotors()
    {
        actualCollectiveThrust = 0f;
        allocationScale = 0f;

        for (int i = 0; i < motors.Length; i++)
        {
            motorThrusts[i] = 0f;
            motors[i].targetThrottle = 0f;
        }
    }
}
