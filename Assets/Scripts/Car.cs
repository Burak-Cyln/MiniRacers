using UnityEngine;

// Shared driving physics for every car. Subclasses only decide the inputs.
[RequireComponent(typeof(SpeedEffect), typeof(Rigidbody))]
public abstract class Car : MonoBehaviour
{
    public CarStats stats;
    public string driverName = "Driver";

    protected Rigidbody rb;
    protected float gas;   // -1 .. 1
    protected float turn;  // -1 .. 1

    private SpeedEffect effect;
    private float speed;
    private float lastSpeed;
    private Vector3 lastForward;
    private Vector3 lastRight;

    public float Speed { get { return speed; } }

    protected virtual void Awake()
    {
        effect = GetComponent<SpeedEffect>();
        rb = GetComponent<Rigidbody>();
    }

    protected abstract void ReadInput();

    protected virtual void Update()
    {
        ReadInput();

        bool onGrass = RoadArea.Instance != null && !RoadArea.Instance.IsOnRoad(transform.position);
        float surface = onGrass ? stats.grassMultiplier : 1f;
        float boost = effect != null ? effect.Multiplier : 1f;

        float target = gas * stats.maxSpeed * boost * surface;
        bool braking = Mathf.Abs(target) < Mathf.Abs(speed) || Mathf.Sign(target) != Mathf.Sign(speed);
        float rate = braking ? stats.brakePower : stats.acceleration;
        speed = Mathf.MoveTowards(speed, target, rate * Time.deltaTime);
    }

    protected virtual void FixedUpdate()
    {
        Vector3 forward = rb.rotation * Vector3.forward;
        Vector3 right = rb.rotation * Vector3.right;
        Vector3 velocity = rb.linearVelocity;
        if (lastForward == Vector3.zero) { lastForward = forward; lastRight = right; }

        // Compare with the directions we used last step, so turning is not
        // mistaken for a sideways push. Only real crashes change these values.
        float actual = Vector3.Dot(velocity, lastForward);
        if (Mathf.Abs(actual - lastSpeed) > 0.5f) speed = actual;

        // Sideways push from a crash fades out (grip)
        float side = Vector3.Dot(velocity, lastRight);
        side = Mathf.MoveTowards(side, 0f, stats.grip * Time.fixedDeltaTime);

        float steer = Mathf.Clamp(speed / (stats.maxSpeed * 0.3f), -1f, 1f);
        float angle = turn * stats.turnSpeed * steer * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, angle, 0f));

        rb.angularVelocity = Vector3.zero;
        rb.linearVelocity = forward * speed + right * side;
        lastSpeed = speed;
        lastForward = forward;
        lastRight = right;
    }
}
