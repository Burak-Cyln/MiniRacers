using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Countdown, laps, joker rule, live ranking, HUD and results.
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Race")]
    public int totalLaps = 3;
    public float countdownTime = 3f;
    public Transform waypointRoot;
    public Transform finishLine;
    public Transform[] pitPathPoints;
    public Transform pitEntryTarget;
    [Tooltip("Optional: 3-2-1-GO video. If empty, a text countdown is shown")]
    public CountdownVideo countdownVideo;

    [Header("UI")]
    public TMP_Text lapText;
    public TMP_Text positionText;
    public TMP_Text jokerText;
    public TMP_Text timerText;
    public TMP_Text centerText;
    public GameObject resultsPanel;
    public TMP_Text resultsText;

    public Vector3[] Waypoints { get; private set; }
    public Vector3[] PitPath { get; private set; }
    public float FinishS { get; private set; }
    public bool Started { get; private set; }
    public Car[] Cars { get { return cars; } }
    public float RaceTime { get; private set; }

    private Car[] cars;
    private PlayerCar player;
    private float countdown;
    private float messageUntil;
    private bool playerDone;
    private Collider pitBlocker;

    void Awake()
    {
        Instance = this;

        if (waypointRoot == null) waypointRoot = GameObject.Find("Waypoints").transform;
        int n = waypointRoot.childCount;
        Waypoints = new Vector3[n];
        for (int i = 0; i < n; i++) Waypoints[i] = waypointRoot.GetChild(i).position;

        PitPath = new Vector3[pitPathPoints.Length];
        for (int i = 0; i < pitPathPoints.Length; i++) PitPath[i] = pitPathPoints[i].position;

        // Where the finish line sits on the last waypoint segment
        Vector3 a = Waypoints[n - 1];
        Vector3 ab = Waypoints[0] - a;
        Vector3 ap = finishLine.position - a;
        ab.y = 0f;
        ap.y = 0f;
        FinishS = (n - 1) + Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude);
    }

    void Start()
    {
        cars = FindObjectsByType<Car>(FindObjectsSortMode.None);
        player = FindFirstObjectByType<PlayerCar>();
        countdown = countdownTime;
        if (resultsPanel != null) resultsPanel.SetActive(false);
        CreatePitBlocker();
    }

    // An invisible wall along the PIT IN dashed line. Every car ignores it at the
    // start; it becomes solid for a car once that car has used its joker.
    void CreatePitBlocker()
    {
        foreach (RaceTrigger t in FindObjectsByType<RaceTrigger>(FindObjectsSortMode.None))
        {
            if (t.kind != RaceTrigger.Kind.PitEntry) continue;
            PitGate.Create(t.transform, t.GetComponent<BoxCollider>());
            break;
        }

        // Use the PitBlocker placed in the scene (Tools > Add Pit Blocker), or make a default one
        Transform existing = transform.Find("PitBlocker");
        if (existing != null) pitBlocker = existing.GetComponent<Collider>();
        if (pitBlocker == null)
        {
            // Dashed line in image pixels: x 905..1025 at y 596  ->  world
            const float S = 160f / 1344f;
            GameObject go = new GameObject("PitBlocker");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3((965f - 672f) * S, 1f, (378f - 596f) * S);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(120f * S, 3f, 0.5f);
            pitBlocker = box;
        }

        foreach (Car car in cars)
            foreach (Collider col in car.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(col, pitBlocker, true);
    }

    public void OnPitExited(Car car)
    {
        BlockPit(car);
    }

    // From now on the pit blocker is solid for this car
    public void BlockPit(Car car)
    {
        if (pitBlocker == null) return;
        foreach (Collider col in car.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(col, pitBlocker, false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        if (!Started && countdownVideo != null && !countdownVideo.Failed)
        {
            if (centerText != null) centerText.text = "";
            if (countdownVideo.ReachedGo) Started = true;
            UpdateHud();
            return;
        }

        if (!Started)
        {
            countdown -= Time.deltaTime;
            if (countdown > 0f) SetCenter(Mathf.CeilToInt(countdown).ToString(), 0f);
            else
            {
                Started = true;
                SetCenter("GO!", 1f);
            }
            UpdateHud();
            return;
        }

        if (!playerDone) RaceTime += Time.deltaTime;
        if (centerText != null && Time.time > messageUntil && !playerDone) centerText.text = "";

        UpdateHud();
        if (playerDone) ShowResults();
    }

    // ---------------- Called by cars ----------------

    public void OnLapCompleted(Car car)
    {
        // Final lap: the pit is closed for everyone who has not used the joker
        if (car.CurrentLap == totalLaps && totalLaps > 1) BlockPit(car);

        if (car == player && car.CurrentLap == totalLaps)
            SetCenter(car.JokerDone ? "FINAL LAP" : "FINAL LAP\n<size=50%>Joker missed: DSQ!</size>", 2.5f);
    }

    public void OnPitEntered(Car car)
    {
        if (car == player) SetCenter("JOKER LAP", 1.5f);
    }

    public void OnCarFinished(Car car)
    {
        // Finished cars stop where they are and become ghosts: nobody crashes into them
        if (PowerManager.Instance != null) PowerManager.Instance.SetGhostCollisions(car, true);
        else
            foreach (Car other in cars)
                if (other != car)
                    foreach (Collider a in car.GetComponentsInChildren<Collider>())
                        foreach (Collider b in other.GetComponentsInChildren<Collider>())
                            Physics.IgnoreCollision(a, b, true);

        if (car == player)
        {
            playerDone = true;
            SetCenter(car.JokerDone ? "FINISH!" : "DISQUALIFIED\n<size=50%>No joker lap</size>", 0f);
            if (resultsPanel != null) resultsPanel.SetActive(true);
        }
    }

    // ---------------- Ranking ----------------

    public List<Car> GetStandings()
    {
        List<Car> list = new List<Car>(cars);
        list.Sort((x, y) => Rank(y).CompareTo(Rank(x)));
        return list;
    }

    // Higher is better: finished cars by time, then racing cars by progress, then disqualified
    float Rank(Car c)
    {
        if (c.Finished && !c.JokerDone) return -100000f - c.FinishTime;
        if (c.Finished) return 100000f - c.FinishTime;
        return c.Progress;
    }

    // ---------------- UI ----------------

    void UpdateHud()
    {
        if (player == null) return;

        List<Car> standings = GetStandings();
        int position = standings.IndexOf(player) + 1;

        if (lapText != null) lapText.text = "Lap " + Mathf.Min(player.CurrentLap, totalLaps) + "/" + totalLaps;
        if (positionText != null) positionText.text = "Pos " + position + "/" + cars.Length;
        if (jokerText != null)
            jokerText.text = player.JokerDone ? "Joker: <color=#5f5>DONE</color>"
                : player.CurrentLap >= totalLaps && totalLaps > 1 ? "Joker: <color=#f55>MISSED</color>"
                : "Joker: <color=#fc5>NOT USED</color>";
        if (timerText != null) timerText.text = FormatTime(RaceTime);
    }

    void ShowResults()
    {
        if (resultsText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b>RESULTS</b>\n");
        List<Car> standings = GetStandings();
        for (int i = 0; i < standings.Count; i++)
        {
            Car c = standings[i];
            string name = c == player ? "<color=#ff5>" + c.driverName + "</color>" : c.driverName;
            string result;
            if (c.Finished && !c.JokerDone) result = "<color=#f55>DSQ (no joker)</color>";
            else if (c.Finished) result = FormatTime(c.FinishTime);
            else result = "Lap " + c.CurrentLap + "/" + totalLaps;
            sb.AppendLine((i + 1) + ".  " + name + "   " + result);
        }
        sb.AppendLine("\n<size=70%>Press R to restart</size>");
        resultsText.text = sb.ToString();
    }

    void SetCenter(string message, float seconds)
    {
        if (centerText == null) return;
        centerText.text = message;
        messageUntil = seconds > 0f ? Time.time + seconds : float.MaxValue;
    }

    // Shows the pit autopilot line in the Scene view (yellow)
    void OnDrawGizmos()
    {
        if (pitPathPoints == null) return;
        Gizmos.color = Color.yellow;
        for (int i = 0; i < pitPathPoints.Length; i++)
        {
            if (pitPathPoints[i] == null) continue;
            Gizmos.DrawSphere(pitPathPoints[i].position + Vector3.up * 0.5f, 0.35f);
            if (i > 0 && pitPathPoints[i - 1] != null)
                Gizmos.DrawLine(pitPathPoints[i - 1].position + Vector3.up * 0.5f, pitPathPoints[i].position + Vector3.up * 0.5f);
        }
    }

    static string FormatTime(float t)
    {
        int minutes = (int)(t / 60f);
        float seconds = t - minutes * 60f;
        return minutes + ":" + seconds.ToString("00.0");
    }
}
