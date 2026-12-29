using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// Tools > Test Whole Race (during a race in the Simulator): invisible fingers drive the player's car,
// with the Pit Lap in lap 2, until the results are shown. What happens is written to the Console.
public static class WholeRaceTest
{
    static InputSettings.EditorInputBehaviorInPlayMode before;
    static int lap, coins;
    static float stuck;

    [MenuItem("Tools/Test Whole Race")]
    static void Run()
    {
        if (!Application.isPlaying || RaceManager.Instance == null || !MobileControls.Active || Tutorial.Active) { Debug.LogWarning("[WholeRace] Start a race in the Simulator first."); return; }
        before = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        lap = -2;
        coins = Garage.Coins;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void End(string words)
    {
        EditorApplication.update -= Tick;
        foreach (string b in new[] { "Left", "Right", "Brake", "Power" }) TutorialTest.Hold(b, false);
        InputSystem.settings.editorInputBehaviorInPlayMode = before;
        Time.timeScale = 1f;
        Debug.Log("[WholeRace] " + words);
    }

    static void Tick()
    {
        if (!Application.isPlaying || RaceManager.Instance == null) { End("stopped"); return; }
        PlayerCar car = Object.FindFirstObjectByType<PlayerCar>();
        RaceManager rm = RaceManager.Instance;
        if (car.LapsCompleted != lap)
        {
            lap = car.LapsCompleted;
            Debug.Log("[WholeRace] laps " + lap + ", race time " + rm.RaceTime.ToString("0.0") + ", best lap " + GameSettings.BestLap.ToString("0.00") + ", pit " + car.JokerDone);
        }
        if (car.Finished)
        {
            string missions = "";
            for (int i = 0; i < Missions.PerDay; i++) missions += " | " + Missions.Today()[i].en + " " + Missions.Count(i);
            End("FINISHED: place " + (rm.GetStandings().IndexOf(car) + 1) + ", coins +" + (Garage.Coins - coins) + ", night " + NightMode.On + missions);
            return;
        }
        if (Time.timeScale == 0f || !rm.Started) return;

        float angle = Aim(car, rm);
        stuck = car.Speed < 1.5f ? stuck + Time.deltaTime : Mathf.Max(0f, stuck - Time.deltaTime * 2f);
        bool back = stuck > 1f && stuck < 2.6f;
        if (stuck > 2.6f) stuck = 0f;
        TutorialTest.Hold("Left", back ? angle > 0f : angle < -4f);
        TutorialTest.Hold("Right", back ? angle < 0f : angle > 4f);
        TutorialTest.Hold("Brake", back || (Mathf.Abs(angle) > 32f && car.Speed > 11f));
        TutorialTest.Hold("Power", car.HeldPower != PowerType.None && Time.time % 1f < 0.4f);
    }

    // Angle to a point 8 m further along the road
    static float Aim(PlayerCar car, RaceManager rm)
    {
        Vector3 p = car.transform.position;
        Vector3[] w = rm.Waypoints;
        Vector3 aim = p;
        Vector3 pit = rm.pitEntryTarget.position;
        float past = Vector3.Dot(p - pit, rm.Forward);     // how far past the pit entrance
        if (car.LapsCompleted >= 1 && !car.JokerDone && past < 2f && past > -32f && p.z < pit.z + 8f) aim = pit;
        else
        {
            float best = float.MaxValue;
            for (int i = 0; i < w.Length; i++)
            {
                Vector3 a = w[i], b = w[(i + 1) % w.Length], on = a + Vector3.Project(p - a, b - a);
                float t = Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude;
                on = Vector3.Lerp(a, b, t);
                float d = (on - p).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                float left = 8f, rest = Vector3.Distance(on, b);
                int k = i;
                Vector3 from = on;
                while (left > rest) { left -= rest; k = (k + 1) % w.Length; from = w[k]; rest = Vector3.Distance(w[k], w[(k + 1) % w.Length]); }
                aim = Vector3.MoveTowards(from, w[(k + 1) % w.Length], left);
            }
        }
        aim.y = p.y;
        return Vector3.SignedAngle(car.transform.forward, aim - p, Vector3.up);
    }
}
