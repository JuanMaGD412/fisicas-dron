
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(DroneConfiguration))]
public class MotorController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DroneConfiguration configuration;

    private DroneMotor[] motors;
    private Rigidbody droneBody;

    private void Awake()
    {
        if (configuration == null)
            configuration = GetComponent<DroneConfiguration>();

        droneBody = configuration.Body;

        if (configuration.motorMounts == null ||
            configuration.motorMounts.Length != 4)
        {
            Debug.LogError("The drone needs exactly 4 motor mounts.", this);
            enabled = false;
            return;
        }

        motors = new DroneMotor[4];

        for (int i = 0; i < 4; i++)
        {
            Transform mount = configuration.motorMounts[i];

            if (mount == null)
            {
                Debug.LogError($"Motor mount {i} is missing.", this);
                enabled = false;
                return;
            }

            motors[i] = mount.GetComponent<DroneMotor>();

            if (motors[i] == null)
            {
                Debug.LogError(
                    $"No DroneMotor component found on {mount.name}.", this);
                enabled = false;
                return;
            }
        }
    }

    private void FixedUpdate()
    {
        ApplyMotorForces();
    }

    private void ApplyMotorForces()
    {
        for (int i = 0; i < motors.Length; i++)
        {
            DroneMotor motor = motors[i];
            Transform mount = configuration.motorMounts[i];

            Vector3 thrustDirection = mount.up;

            Vector3 thrustForce = thrustDirection * motor.Thrust;

            droneBody.AddForceAtPosition(
                thrustForce,
                mount.position,
                ForceMode.Force
            );

            Vector3 reactionTorque =
                thrustDirection * motor.ReactionTorque;

            droneBody.AddTorque(
                reactionTorque,
                ForceMode.Force
            );
        }
    }
}
