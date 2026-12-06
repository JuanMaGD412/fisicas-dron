
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DroneConfiguration : MonoBehaviour
{
    [Header("Physical Properties")]
    [Min(0.01f)]
    public float mass = 1.2f;

    [Min(0.01f)]
    public float armLength = 0.35f;

    [Header("Motor References")]
    public Transform[] motorMounts = new Transform[4];

    [Header("Motor Rotation")]
    // +1 = CCW, -1 = CW 
    public int[] spinDirections = { 1, -1, -1, 1 };

    private Rigidbody droneBody;

    public Rigidbody Body => droneBody;

    private void Awake()
    {
        droneBody = GetComponent<Rigidbody>();
        droneBody.mass = mass;
    }

    private void OnValidate()
    {
        if (motorMounts == null || motorMounts.Length != 4)
        {
            Debug.LogWarning(
                "The drone must have exactly 4 motor mounts.", this);
        }

        if (spinDirections == null || spinDirections.Length != 4)
        {
            Debug.LogWarning(
                "The drone must have exactly 4 spin directions.", this);
            return;
        }

        foreach (int direction in spinDirections)
        {
            if (direction != 1 && direction != -1)
            {
                Debug.LogWarning(
                    "Motor direction must be +1 or -1.", this);
                break;
            }
        }
    }
}
