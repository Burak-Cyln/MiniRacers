using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tools > Test Rival Cars (during a race): 6 races (Easy, Medium, Hard, twice), 4 times faster.
// Every 1.5 seconds a random rival crashes: thrown aside, sometimes turned around.
// Counts how often a car then drives a full circle by itself. Results: Console.
public static class RaceTest
{
    const int Races = 6;

    class Watch { public float yaw, angle; public Vector3 from; public bool spinning; }

    static readonly Dictionary<Car, Watch> watches = new Dictionary<Car, Watch>();
    static float started, nextCrash;
    static int frame, race, crashes, circles, oil, difficulty;
    static bool running;

    [MenuItem("Tools/Test Rival Cars")]
    static void Run()
    {
        if (!Application.isPlaying || RaceManager.Instance == null)
        {
            Debug.LogWarning("[RaceTest] Start a race first.");
            return;
        }
        race = 0;
        difficulty = GameSettings.Difficulty;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Load();
    }

    static void Load()
    {
        running = false;
        crashes = circles = oil = 0;
        watches.Clear();
        GameSettings.Difficulty = race % 3;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static void Stop()
    {
        EditorApplication.update -= Tick;
        GameSettings.Difficulty = difficulty;
        Time.timeScale = 1f;
    }

    static void Tick()
    {
        if (!Application.isPlaying) { Stop(); return; }
        if (Time.frameCount == frame) return;
        frame = Time.frameCount;
        RaceManager rm = RaceManager.Instance;
        if (rm == null || !rm.Started) return;
        Time.timeScale = 4f;
        if (!running)
        {
            running = true;
            started = Time.time;
            nextCrash = Time.time + 2f;
        }

        int racing = 0;
        List<Car> rivals = new List<Car>();
        foreach (Car c in rm.Cars)
        {
            if (c is PlayerCar || c.Finished) continue;
            racing++;
            float yaw = c.transform.eulerAngles.y;
            Watch w;
            if (!watches.TryGetValue(c, out w)) watches[c] = w = new Watch { yaw = yaw, from = c.transform.position };
            if (c.IsSpinning && !w.spinning) oil++;
            w.spinning = c.IsSpinning;
            if (c.IsSpinning || c.InPit) w.angle = 0f;
            else { w.angle += Mathf.DeltaAngle(w.yaw, yaw); rivals.Add(c); }
            w.yaw = yaw;
            // Got away from the place: not a circle
            if (Vector3.Distance(c.transform.position, w.from) > 20f) { w.from = c.transform.position; w.angle = 0f; }
            if (Mathf.Abs(w.angle) > 360f)
            {
                circles++;
                w.angle = 0f;
                Debug.LogWarning("[RaceTest] CIRCLE: " + c.driverName + " at " + c.transform.position + ", speed " + c.Speed.ToString("0.0"));
            }
        }

        if (Time.time > nextCrash && rivals.Count > 0)
        {
            nextCrash = Time.time + 1.5f;
            Car c = rivals[Random.Range(0, rivals.Count)];
            Rigidbody body = c.GetComponent<Rigidbody>();
            float side = Random.value < 0.5f ? -1f : 1f;
            body.linearVelocity += c.transform.right * side * Random.Range(12f, 20f);
            float turned = Random.value < 0.4f ? 0f : side * Random.Range(80f, 180f);
            body.rotation *= Quaternion.Euler(0f, turned, 0f);
            watches[c].yaw += turned;      // this turn is ours, not the driver's
            watches[c].angle = 0f;
            watches[c].from = c.transform.position;
            crashes++;
        }

        if (racing > 0 && Time.time - started < 240f) return;
        string times = "";
        foreach (Car c in rm.Cars)
            if (!(c is PlayerCar)) times += " | " + c.driverName + ": " + (c.Finished ? c.FinishTime.ToString("0.0") + " s" : "NOT FINISHED, lap " + c.CurrentLap);
        Debug.Log("[RaceTest] Race " + (race + 1) + ", difficulty " + GameSettings.Difficulty + ": " + circles + " circles, " + crashes + " crashes, " + oil + " oil spins" + times);
        race++;
        if (race < Races) Load();
        else { Stop(); Debug.Log("[RaceTest] ALL FINISHED"); }
    }

}
