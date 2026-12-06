
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(FlightController))]
[RequireComponent(typeof(MotorMixer))]
public class GamepadInput : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FlightController flightController;
    [SerializeField] private MotorMixer motorMixer;

    [Header("Flight Limits")]
    [SerializeField] private float maxRollAngle = 25f;
    [SerializeField] private float maxPitchAngle = 25f;
    [SerializeField] private float yawSpeed = 90f;

    [Header("Throttle")]
    [SerializeField] private float hoverThrust = 11.772f;
    [SerializeField] private float throttleChangeSpeed = 8f;
    [SerializeField] private float maximumCollectiveThrust = 20f;

    [Header("Input")]
    [Range(0f, 0.5f)]
    [SerializeField] private float deadzone = 0.12f;

    [Header("Status")]
    [SerializeField] private bool controllerConnected;
    [SerializeField] private bool motorsArmed;

    private Gamepad gamepad;
    private float yawCommand;

    private void Awake()
    {
        if (flightController == null)
            flightController = GetComponent<FlightController>();

        if (motorMixer == null)
            motorMixer = GetComponent<MotorMixer>();

        DisarmMotors();
    }

    private void Update()
    {
        gamepad = Gamepad.current;
        controllerConnected = gamepad != null;

        if (gamepad == null)
        {
            if (motorsArmed)
                DisarmMotors();

            return;
        }

        HandleArming();

        if (!motorsArmed)
            return;

        ReadFlightControls();
    }

    private void HandleArming()
    {
        // Cross button: arm/disarm.
        if (gamepad.buttonSouth.wasPressedThisFrame)
        {
            if (motorsArmed)
            {
                DisarmMotors();
            }
            else
            {
                ArmMotors();
            }
        }
    }

    private void ArmMotors()
    {
        motorsArmed = true;
        motorMixer.motorsArmed = true;

        motorMixer.collectiveThrust = hoverThrust;

        yawCommand = Mathf.DeltaAngle(
            0f,
            transform.eulerAngles.y
        );

        flightController.desiredRoll = 0f;
        flightController.desiredPitch = 0f;
        flightController.desiredYaw = yawCommand;

        flightController.ResetControllers();
    }

    private void DisarmMotors()
    {
        motorsArmed = false;

        if (motorMixer != null)
        {
            motorMixer.motorsArmed = false;
            motorMixer.collectiveThrust = 0f;
        }

        if (flightController != null)
        {
            flightController.desiredRoll = 0f;
            flightController.desiredPitch = 0f;

            flightController.ResetControllers();
        }
    }

    private void ReadFlightControls()
    {
        float dt = Time.deltaTime;

        Vector2 leftStick =
            ApplyDeadzone(gamepad.leftStick.ReadValue());

        Vector2 rightStick =
            ApplyDeadzone(gamepad.rightStick.ReadValue());

        // Left stick vertical: collective thrust.
        motorMixer.collectiveThrust +=
            leftStick.y * throttleChangeSpeed * dt;

        motorMixer.collectiveThrust = Mathf.Clamp(
            motorMixer.collectiveThrust,
            0f,
            maximumCollectiveThrust
        );

        // Left stick horizontal: yaw.
        yawCommand += leftStick.x * yawSpeed * dt;

        yawCommand =
            Mathf.Repeat(yawCommand + 180f, 360f) - 180f;

        flightController.desiredYaw = yawCommand;

        // Right stick horizontal: roll.
        flightController.desiredRoll =
            rightStick.x * maxRollAngle;

        // Right stick vertical: pitch.
        flightController.desiredPitch =
            -rightStick.y * maxPitchAngle;
    }

    private Vector2 ApplyDeadzone(Vector2 input)
    {
        return input.magnitude < deadzone
            ? Vector2.zero
            : input;
    }

    private void OnDisable()
    {
        DisarmMotors();
    }
}
