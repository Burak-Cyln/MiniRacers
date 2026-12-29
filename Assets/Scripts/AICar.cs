using UnityEngine;
using UnityEngine.AI;

// An AI driver: NavMesh finds the way, this script turns it into gas and steering.
[RequireComponent(typeof(NavMeshAgent))]
public class AICar : Car
{
    [Header("Driver personality (randomized at start)")]
    public float lineOffset;          // meters, which side of the road it likes
    public float cornerSkill = 1f;    // 0.85 = careful, 1 = brave

    [Header("Driving")]
    public float lookAhead = 7f;
    public float reachDistance = 5f;
    public Transform[] waypoints;

    private NavMeshAgent agent;
    private int index;
    private float overtakeOffset;
    private float overtakeUntil;
    private float stuckTime;
    private float reverseUntil;
    private int failedTries;
    private int jokerLap;
    private bool goingToPit;
    private float nextRepath;
    private float powerUseAt = -1f;

    // Going round in circles (see CheckCircling)
    private float circleAngle, lastYaw, bestProgress = float.MinValue, circleSlowUntil;
    private int circles;

    protected override void Awake()
    {
        base.Awake();
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        // Default "AI 1".."AI 5" names become racing names that match the car colour
        if (string.IsNullOrEmpty(driverName) || driverName.StartsWith("AI")) driverName = RacingName();

        if (waypoints == null || waypoints.Length == 0)
        {
            Transform root = GameObject.Find("Waypoints").transform;
            waypoints = new Transform[root.childCount];
            for (int i = 0; i < root.childCount; i++)
                waypoints[i] = root.GetChild(i);
        }

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

        int laps = RaceManager.Instance != null ? RaceManager.Instance.totalLaps : 3;
        // The lap on which this driver takes the joker (never the last lap)
        jokerLap = Random.Range(1, Mathf.Max(1, laps - 1) + 1);

        lineOffset = Random.Range(-1.8f, 1.8f);
        // Difficulty chosen in the menu: own copy of the stats, faster or slower
        Vector2 corner = GameSettings.AICorner;
        cornerSkill = Random.Range(corner.x, corner.y);
        stats = Instantiate(stats);
        stats.maxSpeed *= GameSettings.AISpeed;
        // Only Hard pulls away faster; weaker acceleration made easy drivers bunch up and bump
        stats.acceleration *= Mathf.Max(1f, GameSettings.AISpeed);

        SetTarget();
    }

    protected override void ReadInput()
    {
        agent.nextPosition = transform.position;
        // Thrown across the grass onto another piece of road: the agent stays behind at the old edge,
        // and the car would circle around it. Bring it along.
        Vector3 behind = agent.nextPosition - transform.position;
        behind.y = 0f;
        if (behind.magnitude > 2.5f && RoadArea.Instance != null && RoadArea.Instance.IsOnRoad(transform.position)
            && agent.Warp(transform.position)) SetTarget();

        if (goingToPit && Time.time > nextRepath)
        {
            nextRepath = Time.time + 0.5f;   // the gate may have opened: ask for a fresh path
            agent.SetDestination(RaceManager.Instance.pitEntryTarget.position);
        }

        if (goingToPit)
        {
            // Pushed past the pit entrance without entering: try again next lap
            Vector3 entry = RaceManager.Instance.pitEntryTarget.position;
            if (Vector3.Dot(transform.position - entry, RaceManager.Instance.Forward) > 3f) { goingToPit = false; SetTarget(); }
        }
        else if ((!agent.pathPending && agent.remainingDistance < reachDistance) || PassedTarget())
        {
            index = (index + 1) % waypoints.Length;
            if (index == 0)
            {
                lineOffset = Mathf.Clamp(lineOffset + Random.Range(-0.8f, 0.8f), -1.8f, 1.8f);
                if (WantsJoker()) goingToPit = true;
            }
            SetTarget();
        }

        // Steering: aim at a point a few meters ahead on the path.
        // If the car was pushed onto the grass, the agent waits on the road edge,
        // so the same path leads the car back to the road.
        float near = AngleTo(SafePointAhead(lookAhead));
        float far = AngleTo(PointAhead(lookAhead * 2f));
        turn = Mathf.Clamp(near / 25f, -1f, 1f);

        // Brake before sharp corners
        float bend = Mathf.Max(Mathf.Abs(near), Mathf.Abs(far) * 0.8f);
        float minGas = Mathf.Lerp(0.4f, 0.55f, Mathf.InverseLerp(0.85f, 1f, cornerSkill));
        gas = Mathf.Lerp(1f, minGas, Mathf.InverseLerp(10f, 70f, bend));

        SlowForTightTurn();
        CheckOvertake();
        DecidePower(far);
        CheckStuck();
        CheckCircling();
    }

    // Drove past the waypoint without touching it (pushed aside, overtaking): it still counts.
    // Turning back for it would make the car circle around it.
    bool PassedTarget()
    {
        int n = waypoints.Length;
        Vector3 to = transform.position - waypoints[index].position;
        to.y = 0f;
        if (to.magnitude > 14f) return false;   // another part of the track
        Vector3 dir = waypoints[(index + 1) % n].position - waypoints[(index - 1 + n) % n].position;
        dir.y = 0f;
        return Vector3.Dot(to, dir.normalized) > 0.5f;
    }

    // A point beside or behind the car can only be reached if the turning circle is small enough
    void SlowForTightTurn()
    {
        Vector3 to = SafePointAhead(lookAhead) - transform.position;
        to.y = 0f;
        float angle = Vector3.Angle(transform.forward, to);
        if (angle < 75f) return;
        float radius = to.magnitude * 0.5f / Mathf.Sin(Mathf.Min(angle, 90f) * Mathf.Deg2Rad);
        float limit = stats.turnSpeed * Mathf.Deg2Rad * radius * 0.85f;
        gas = Mathf.Min(gas, Mathf.Max(0.2f, limit / stats.maxSpeed));
    }

    // Safety net: more than one full turn without getting further on the track
    void CheckCircling()
    {
        float yaw = transform.eulerAngles.y;
        circleAngle += Mathf.DeltaAngle(lastYaw, yaw);
        lastYaw = yaw;
        if (Progress > bestProgress + 0.5f || Progress < bestProgress - 3f)
        {
            bestProgress = Progress;
            circleAngle = 0f;
            circles = 0;
        }
        if (Time.time < circleSlowUntil) gas = Mathf.Min(gas, 0.25f);
        if (Mathf.Abs(circleAngle) < 400f) return;

        circleAngle = 0f;
        circles++;
        goingToPit = false;
        index = (Segment + 1) % waypoints.Length;   // the next point of the road from here
        if (circles >= 2) { circles = 0; Recover(); return; }
        circleSlowUntil = Time.time + 1.5f;
        SetTarget();
    }

    // Use the held power after a short random delay; the speed boost only on a straight
    void DecidePower(float angleAhead)
    {
        if (HeldPower == PowerType.None) { powerUseAt = -1f; return; }
        if (powerUseAt < 0f) powerUseAt = Time.time + Random.Range(1.5f, 4f);
        if (Time.time < powerUseAt) return;
        if (HeldPower == PowerType.Lightning && Mathf.Abs(angleAhead) > 12f) return;

        UsePower();
        powerUseAt = -1f;
    }

    public override bool WantsPitEntry { get { return goingToPit && CanTakeJoker; } }

    bool WantsJoker()
    {
        return CanTakeJoker && RaceManager.Instance != null && RaceManager.Instance.pitEntryTarget != null
            && CurrentLap >= jokerLap;
    }

    public override void Save(ref CarState s)
    {
        base.Save(ref s);
        s.aiTarget = index;
        s.aiToPit = goingToPit;
        s.aiOffset = lineOffset;
    }

    public override void Load(ref CarState s)
    {
        base.Load(ref s);
        index = s.aiTarget;
        goingToPit = s.aiToPit;
        lineOffset = s.aiOffset;
        overtakeOffset = 0f;
        overtakeUntil = reverseUntil = 0f;
        stuckTime = 0f;
        failedTries = 0;
        powerUseAt = -1f;
        circleAngle = circleSlowUntil = 0f;
        circles = 0;
        lastYaw = transform.eulerAngles.y;
        bestProgress = Progress;
        agent.Warp(s.position);
        SetTarget();
    }

    protected override void OnPitExit()
    {
        goingToPit = false;
        agent.Warp(transform.position);
        SetTarget();
    }

    void SetTarget()
    {
        if (goingToPit)
        {
            agent.SetDestination(RaceManager.Instance.pitEntryTarget.position);
            return;
        }

        int n = waypoints.Length;
        Vector3 prev = waypoints[(index - 1 + n) % n].position;
        Vector3 next = waypoints[(index + 1) % n].position;
        Vector3 dir = (next - prev).normalized;
        Vector3 side = new Vector3(dir.z, 0f, -dir.x);

        float offset = Mathf.Clamp(lineOffset + overtakeOffset, -2.5f, 2.5f);
        Vector3 point = waypoints[index].position + side * offset;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(point, out hit, 1f, NavMesh.AllAreas)) point = hit.position;
        else point = waypoints[index].position;

        agent.SetDestination(point);
    }

    // Like PointAhead, but does not cut a corner across the grass
    Vector3 SafePointAhead(float distance)
    {
        Vector3 point = PointAhead(distance);
        if (RoadArea.Instance == null || !RoadArea.Instance.IsOnRoad(transform.position)) return point;

        for (int i = 0; i < 3; i++)
        {
            Vector3 middle = (transform.position + point) * 0.5f;
            if (RoadArea.Instance.IsOnRoad(middle)) break;
            distance *= 0.6f;
            point = PointAhead(distance);
        }
        return point;
    }

    Vector3 PointAhead(float distance)
    {
        Vector3[] corners = agent.path.corners;
        if (corners.Length < 2) return agent.destination;

        Vector3 from = transform.position;
        float left = distance;
        int start = Vector3.Distance(from, corners[0]) > 1f ? 0 : 1;
        for (int i = start; i < corners.Length; i++)
        {
            float d = Vector3.Distance(from, corners[i]);
            if (d >= left) return from + (corners[i] - from).normalized * left;
            left -= d;
            from = corners[i];
        }
        return corners[corners.Length - 1];
    }

    float AngleTo(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return 0f;
        return Vector3.SignedAngle(transform.forward, to, Vector3.up);
    }

    void CheckOvertake()
    {
        Vector3 origin = transform.position + transform.forward * stats.carSize * 1.6f;
        RaycastHit hit;
        if (Physics.SphereCast(origin, 0.7f, transform.forward, out hit, 8f))
        {
            Car other = hit.collider.GetComponentInParent<Car>();
            if (other != null && (other == this || other.IsGhost || other.Finished || IsGhost)) other = null;

            // Too close behind a slower car: ease off instead of ramming it
            if (other != null && hit.distance < 3.5f && other.Speed < Speed)
                gas = Mathf.Min(gas, Mathf.Max(0.25f, other.Speed / stats.maxSpeed));

            if (other != null && other.Speed < Speed + 1f && Time.time > overtakeUntil)
            {
                float sideOfOther = Vector3.Dot(other.transform.position - transform.position, transform.right);
                overtakeOffset = sideOfOther > 0f ? -1.6f : 1.6f;
                overtakeUntil = Time.time + 2f;
                SetTarget();
            }
        }

        if (Time.time > overtakeUntil && overtakeOffset != 0f)
        {
            overtakeOffset = 0f;
            SetTarget();
        }
    }

    void CheckStuck()
    {
        if (Time.time < reverseUntil)
        {
            gas = -1f;
            turn = -turn;
            return;
        }

        // Use the real physical speed: pushing against a wall means almost zero
        bool barelyMoving = rb.linearVelocity.magnitude < 1f;
        if (barelyMoving && gas > 0.1f) stuckTime += Time.deltaTime;
        else stuckTime = 0f;

        if (stuckTime > 1.2f)
        {
            stuckTime = 0f;
            failedTries++;

            if (failedTries >= 3)
            {
                Recover();
                return;
            }
            reverseUntil = Time.time + 1.2f;
        }

        if (rb.linearVelocity.magnitude > 4f) failedTries = 0;
    }

    // Last resort: put the car back on the road, facing along the path
    void Recover()
    {
        failedTries = 0;
        Vector3 roadPoint = agent.nextPosition;
        Vector3 ahead = PointAhead(4f) - roadPoint;
        ahead.y = 0f;

        rb.position = new Vector3(roadPoint.x, transform.position.y, roadPoint.z);
        if (ahead.sqrMagnitude > 0.01f) rb.rotation = Quaternion.LookRotation(ahead);
        rb.linearVelocity = Vector3.zero;
        SetTarget();
    }

    string RacingName()
    {
        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        string pic = body != null && body.sprite != null ? body.sprite.name.ToLower() : "";
        if (pic.Contains("black")) return "Night Shadow";
        if (pic.Contains("blue")) return "Blue Thunder";
        if (pic.Contains("green")) return "Venom";
        if (pic.Contains("red")) return "Red Fury";
        if (pic.Contains("white")) return "Ice Storm";
        if (pic.Contains("yellow")) return "Yellow Flash";
        string[] spare = { "Nitro Nick", "Turbo Tina", "Max Blaze", "Rocket Rex", "Viper" };
        return spare[Mathf.Abs(name.GetHashCode()) % spare.Length];
    }
}
