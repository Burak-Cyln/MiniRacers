using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Tools > Test Tutorial (in the Simulator, while the tutorial runs): plays the whole tutorial
// with invisible fingers and writes every finished step to the Console.
public static class TutorialTest
{
    static readonly HashSet<string> held = new HashSet<string>();
    static readonly string[] names = { "Left", "Right", "Brake", "Power", "RewindButton", "Ok" };
    static string last = "";
    static double since, started;
    static InputSettings.EditorInputBehaviorInPlayMode before;

    [MenuItem("Tools/Test Tutorial")]
    static void Run()
    {
        if (!Application.isPlaying || !Tutorial.Active || !MobileControls.Active) { Debug.LogWarning("[TutorialTest] Start the tutorial in the Simulator first."); return; }
        before = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        held.Clear();
        last = "";
        watching = false;
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void End(string words)
    {
        EditorApplication.update -= Tick;
        InputSystem.settings.editorInputBehaviorInPlayMode = before;
        Debug.Log("[TutorialTest] " + words);
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (!Application.isPlaying) { End("stopped"); return; }
        if (!Tutorial.Active) { End("FINISHED after " + (now - started).ToString("0") + " s, done: " + Tutorial.Done + ", rewinds: " + RewindStock.Count); PlayerPrefs.DeleteKey("TutorialDone"); return; }   // leave no trace
        if (now - started > 120) { End("ERROR: stuck at " + last); return; }
        Tutorial t = Object.FindFirstObjectByType<Tutorial>();
        if (t == null || Touchscreen.current == null) return;
        TMP_Text count = t.transform.Find("Panel/Count").GetComponent<TMP_Text>();
        if (count.text == "") return;
        bool reading = t.transform.Find("Panel/Ok").gameObject.activeSelf;
        string words = t.transform.Find("Panel/Text").GetComponent<TMP_Text>().text;
        if (words != last)
        {
            // While reading the car has to stand still
            if (watching && Vector3.Distance(carAt, Object.FindFirstObjectByType<PlayerCar>().transform.position) > 0.05f) Debug.LogError("[TutorialTest] ERROR: the car moved while reading " + last);
            watching = false;
            last = words;
            since = now;
            Debug.Log("[TutorialTest] " + count.text + " " + words);
        }
        if (reading && !watching) { watching = true; carAt = Object.FindFirstObjectByType<PlayerCar>().transform.position; }
        double age = now - since;
        string step = count.text;
        bool tap = age > 1.0 && age % 1.0 < 0.3;
        Hold("Ok", reading && age > 2.0 && tap);
        float steer = !reading && step.StartsWith("5/") ? Steer() : 0f;
        Hold("Left", !reading && (step.StartsWith("2/") || steer < 0f));
        Hold("Right", !reading && (step.StartsWith("3/") || steer > 0f));
        Hold("Brake", !reading && step.StartsWith("4/"));
        Hold("Power", !reading && step.StartsWith("6/") && tap);
        Hold("RewindButton", !reading && step.StartsWith("7/") && tap);
    }

    static bool watching;
    static Vector3 carAt;

    // Drives to a point a little ahead on the road
    public static float Steer()
    {
        Transform car = Object.FindFirstObjectByType<PlayerCar>().transform;
        Vector3[] w = RaceManager.Instance.Waypoints;
        int best = 0;
        for (int i = 1; i < w.Length; i++)
            if ((w[i] - car.position).sqrMagnitude < (w[best] - car.position).sqrMagnitude) best = i;
        Vector3 a = w[best], b = w[(best + 1) % w.Length];
        Vector3 aim = Vector3.Dot(car.position - a, b - a) > 0f ? b : a;
        aim.y = car.position.y;
        float angle = Vector3.SignedAngle(car.forward, aim - car.position, Vector3.up);
        return Mathf.Abs(angle) < 6f ? 0f : angle;
    }

    public static void Hold(string button, bool on)
    {
        if (on == held.Contains(button)) return;
        GameObject go = button == "Power" ? PowerManager.Instance.itemIcon.transform.parent.gameObject : GameObject.Find(button);
        if (go == null && on) return;
        Vector2 at = Vector2.zero;
        if (go != null)
        {
            Vector3[] c = new Vector3[4];
            ((RectTransform)go.transform).GetWorldCorners(c);
            at = (c[0] + c[2]) * 0.5f;
        }
        if (on) held.Add(button); else held.Remove(button);
        InputSystem.QueueStateEvent(Touchscreen.current, new TouchState
        { touchId = 30 + System.Array.IndexOf(names, button), phase = on ? TouchPhase.Began : TouchPhase.Ended, position = at, pressure = 1f });
    }
}
