using UnityEngine;

// Shared driving physics and race state for every car.
// Subclasses (PlayerCar, AICar) only decide the gas and steering inputs.
[RequireComponent(typeof(SpeedEffect), typeof(Rigidbody))]
public abstract class Car : MonoBehaviour
{
    public CarStats stats;
    public string driverName = "Driver";

    // ---- Race state (read by RaceManager and the HUD) ----
    public int LapsCompleted { get; private set; } = -1; // -1 = still behind the start line
    public bool JokerDone { get; private set; }
    public bool Finished { get; private set; }
    public float FinishTime { get; private set; }
    public bool InPit { get; private set; }
    public float Progress { get; private set; }
    protected int Segment { get { return segment; } }   // the waypoint behind the car
    public int CurrentLap { get { return Mathf.Max(1, LapsCompleted + 1); } }

    // ---- Powers ----
    public PowerType HeldPower { get; set; }
    public bool IsGhost { get { return Time.time < ghostUntil; } }
    public bool IsSpinning { get { return Time.time < spinUntil; } }

    // The joker can be taken on any lap except the last one
    public bool CanTakeJoker
    {
        get
        {
            if (JokerDone || LapsCompleted < 0) return false;
            int total = RaceManager.Instance != null ? RaceManager.Instance.totalLaps : 3;
            return total <= 1 || CurrentLap < total;
        }
    }

    // Should the pit gate open for this car? (AI overrides: only when it plans to pit)
    public virtual bool WantsPitEntry { get { return CanTakeJoker; } }

    protected Rigidbody rb;
    protected float gas;   // -1 .. 1
    protected float turn;  // -1 .. 1

    private SpeedEffect effect;
    private float speed;
    private float lastSpeed;
    private Vector3 lastForward;
    private Vector3 lastRight;
    private bool checkpointPassed;
    private int segment = -1;
    private Vector3[] pitPath;
    private int pitIndex;
    private float ghostUntil;
    private float spinUntil;
    private float spinDuration;
    private Vector3 spinDirection;
    private SpriteRenderer body;

    public float Speed { get { return speed; } }

    protected virtual void Awake()
    {
        effect = GetComponent<SpeedEffect>();
        rb = GetComponent<Rigidbody>();
        body = GetComponentInChildren<SpriteRenderer>();
        if (GetComponent<CarSmoke>() == null) gameObject.AddComponent<CarSmoke>();
        if (GetComponent<CarEffects>() == null) gameObject.AddComponent<CarEffects>();
    }

    protected abstract void ReadInput();
    protected virtual void OnPitExit() { }

    protected virtual void Update()
    {
        if (Time.timeScale == 0f) return;   // paused or rewinding: no input
        UpdateProgress();
        if (InPit) return; // the autopilot drives

        bool raceOn = RaceManager.Instance == null || RaceManager.Instance.Started;
        bool stopped = !raceOn || Finished || IsSpinning;
        if (stopped) { gas = 0f; turn = 0f; }
        else ReadInput();
        UpdateLook();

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
        if (InPit) { PitStep(); return; }
        if (IsSpinning) { SpinStep(); return; }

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
        // With a speed boost the car also turns faster, so corners keep the same radius
        float boostTurn = effect != null ? Mathf.Max(1f, effect.Multiplier) : 1f;
        float angle = turn * stats.turnSpeed * steer * boostTurn * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, angle, 0f));

        rb.angularVelocity = Vector3.zero;
        rb.linearVelocity = forward * speed + right * side;
        lastSpeed = speed;
        lastForward = forward;
        lastRight = right;
    }

    // ---------------- Powers ----------------

    protected void UsePower()
    {
        if (HeldPower == PowerType.None || InPit || IsSpinning || PowerManager.Instance == null) return;
        PowerType p = HeldPower;
        HeldPower = PowerType.None;
        PowerManager.Instance.Use(this, p);
    }

    public void MakeGhost(float seconds)
    {
        ghostUntil = Mathf.Max(ghostUntil, Time.time + seconds);
    }

    // Oil: one full turn while sliding on, no control
    public void SpinOut(float seconds)
    {
        spinDuration = seconds;
        spinUntil = Time.time + seconds;
        spinDirection = rb.linearVelocity.sqrMagnitude > 0.1f ? rb.linearVelocity.normalized : transform.forward;
    }

    void SpinStep()
    {
        float degrees = 360f / spinDuration * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, degrees, 0f));
        speed = Mathf.MoveTowards(speed, 0f, stats.brakePower * 0.4f * Time.fixedDeltaTime);
        rb.angularVelocity = Vector3.zero;
        rb.linearVelocity = spinDirection * Mathf.Abs(speed);

        lastSpeed = speed;
        lastForward = rb.rotation * Vector3.forward;
        lastRight = rb.rotation * Vector3.right;
    }

    // Ghost = see-through, slowed = blue tint, boosted = warm tint
    void UpdateLook()
    {
        if (body == null) return;
        Color c = Color.white;
        float m = effect != null ? effect.Multiplier : 1f;
        if (m < 1f) c = new Color(0.6f, 0.75f, 1f);
        else if (m > 1f) c = new Color(1f, 0.95f, 0.6f);
        if (IsGhost) c.a = 0.35f;
        body.color = c;
    }

    // ---------------- Rewind (see Rewind.cs) ----------------

    public virtual void Save(ref CarState s)
    {
        s.position = rb.position;
        s.rotation = rb.rotation;
        s.velocity = rb.linearVelocity;
        s.speed = speed;
        s.lastSpeed = lastSpeed;
        s.lastForward = lastForward;
        s.lastRight = lastRight;
        s.laps = LapsCompleted;
        s.checkpoint = checkpointPassed;
        s.segment = segment;
        s.progress = Progress;
        s.joker = JokerDone;
        s.inPit = InPit;
        s.pitIndex = pitIndex;
        s.finished = Finished;
        s.finishTime = FinishTime;
        s.power = HeldPower;
        s.ghostLeft = Mathf.Max(0f, ghostUntil - Time.time);
        s.spinLeft = Mathf.Max(0f, spinUntil - Time.time);
        s.spinDuration = spinDuration;
        s.spinDirection = spinDirection;
        s.effect = effect != null ? effect.Multiplier : 1f;
        s.effectLeft = effect != null ? effect.Left : 0f;
    }

    // While the film runs backwards: only what can be seen on the car and the screen
    public void Preview(ref CarState s)
    {
        LapsCompleted = s.laps;
        JokerDone = s.joker;
        Finished = s.finished;
        Progress = s.progress;
        HeldPower = s.power;
        ghostUntil = Time.time + s.ghostLeft;
        spinUntil = Time.time + s.spinLeft;
        if (effect != null) effect.Apply(s.effectLeft > 0f ? s.effect : 1f, s.effectLeft);
        UpdateLook();
    }

    public virtual void Load(ref CarState s)
    {
        Preview(ref s);
        transform.SetPositionAndRotation(s.position, s.rotation);
        rb.position = s.position;
        rb.rotation = s.rotation;
        rb.linearVelocity = s.velocity;
        rb.angularVelocity = Vector3.zero;
        speed = s.speed;
        lastSpeed = s.lastSpeed;
        lastForward = s.lastForward;
        lastRight = s.lastRight;
        checkpointPassed = s.checkpoint;
        segment = s.segment;
        InPit = s.inPit;
        pitIndex = s.pitIndex;
        FinishTime = s.finishTime;
        spinDuration = s.spinDuration;
        spinDirection = s.spinDirection;
        if (RaceManager.Instance != null) RaceManager.Instance.RefreshPitBlock(this);
    }

    // ---------------- Laps ----------------

    public void CrossFinishLine()
    {
        if (Finished) return;

        if (LapsCompleted == -1)          // leaving the grid: lap 1 starts
        {
            LapsCompleted = 0;
            return;
        }
        if (!checkpointPassed) return;    // no shortcuts / going back and forth

        checkpointPassed = false;
        LapsCompleted++;

        RaceManager rm = RaceManager.Instance;
        if (rm == null) return;
        if (LapsCompleted >= rm.totalLaps)
        {
            Finished = true;
            FinishTime = rm.RaceTime;
            MakeGhost(float.MaxValue / 2f);   // finished cars stop and others drive through them
            rm.OnCarFinished(this);
        }
        else rm.OnLapCompleted(this);
    }

    public void PassCheckpoint()
    {
        if (LapsCompleted >= 0) checkpointPassed = true;
    }

    // Distance along the track, used for the live ranking
    void UpdateProgress()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.Waypoints == null) return;

        Vector3[] w = rm.Waypoints;
        int n = w.Length;
        if (segment < 0) segment = n - 1;

        float t = 0f;
        for (int k = 0; k < 4; k++)
        {
            Vector3 a = w[segment];
            Vector3 ab = w[(segment + 1) % n] - a;
            Vector3 ap = transform.position - a;
            ab.y = 0f;
            ap.y = 0f;
            t = Vector3.Dot(ap, ab) / ab.sqrMagnitude;
            if (t > 1f) segment = (segment + 1) % n;
            else if (t < 0f) segment = (segment - 1 + n) % n;
            else break;
        }

        float s = segment + Mathf.Clamp01(t);
        if (s >= rm.FinishS) s -= n;
        Progress = LapsCompleted * n + s;
    }

    // ---------------- Joker pit (autopilot) ----------------

    public void EnterPit(Vector3[] path)
    {
        if (InPit || path == null || path.Length == 0) return;
        InPit = true;
        JokerDone = true;   // counts on entry: the finish line is inside the pit lane
        pitPath = path;
        pitIndex = 0;
        if (RaceManager.Instance != null) RaceManager.Instance.OnPitEntered(this);
    }

    public void EndPit()
    {
        if (!InPit) return;
        InPit = false;
        speed = stats.pitSpeed;
        lastSpeed = speed;
        if (RaceManager.Instance != null) RaceManager.Instance.OnPitExited(this);
        OnPitExit();
    }

    void PitStep()
    {
        Vector3 target = pitPath[pitIndex];
        Vector3 to = target - rb.position;
        to.y = 0f;

        if (to.magnitude < 1f)
        {
            pitIndex++;
            if (pitIndex >= pitPath.Length) { EndPit(); return; }
            to = pitPath[pitIndex] - rb.position;
            to.y = 0f;
        }

        // Drive along the line at a fixed low speed, nose turning smoothly
        Quaternion look = Quaternion.LookRotation(to);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, look, 240f * Time.fixedDeltaTime));
        rb.angularVelocity = Vector3.zero;
        rb.linearVelocity = to.normalized * stats.pitSpeed;

        speed = stats.pitSpeed;
        lastSpeed = speed;
        lastForward = rb.rotation * Vector3.forward;
        lastRight = rb.rotation * Vector3.right;
    }
}
