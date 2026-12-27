using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Tools > Test Touch Buttons (during a race, in the Simulator): presses the phone buttons
// with invisible fingers, also two at once, and writes the results to the Console.
public static class TouchTest
{
    static Touchscreen screen;
    static int step;
    static double nextAt;
    static double giveUp;
    static int errors;
    static bool ownScreen;
    static InputSettings.EditorInputBehaviorInPlayMode before;

    [MenuItem("Tools/Test Touch Buttons")]
    static void Run()
    {
        if (!Application.isPlaying || !MobileControls.Active || RaceManager.Instance == null || !RaceManager.Instance.Started)
        {
            Debug.LogWarning("[TouchTest] Start a race in the Simulator first.");
            return;
        }
        before = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        screen = Touchscreen.current;
        ownScreen = screen == null;
        if (ownScreen) screen = InputSystem.AddDevice<Touchscreen>();
        if (RewindStock.Count < 1) RewindStock.Add();
        step = 0;
        errors = 0;
        nextAt = EditorApplication.timeSinceStartup + 0.5;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!Application.isPlaying || RaceManager.Instance == null) { End(); return; }
        double now = EditorApplication.timeSinceStartup;
        if (now < nextAt) return;
        nextAt = now + 0.6;

        switch (step++)
        {
            case 0: Down(11, "Left"); Down(12, "Brake"); break;
            case 1: Check("arrow + brake together", MobileControls.Turn < 0f && MobileControls.Brake); Up(11, "Left"); break;
            case 2: Check("brake stays held after the arrow is let go", MobileControls.Turn == 0f && MobileControls.Brake); Up(12, "Brake"); break;
            case 3: Check("everything let go", MobileControls.Turn == 0f && !MobileControls.Brake); Down(13, "RewindButton"); break;
            case 4: Check("rewind waits while held", !RewindManager.Busy); MoveAway(13); break;
            case 5: Check("sliding away cancels rewind", !RewindManager.Busy); Down(14, "Right"); Down(15, "RewindButton"); break;
            case 6: Up(15, "RewindButton"); nextAt = now + 0.25; break;
            case 7: Check("rewind starts when let go (arrow still held)", RewindManager.Busy); giveUp = now + 12; break;
            case 8:
                if (RewindManager.Busy && now < giveUp) { step = 8; return; }
                Check("rewind ends", !RewindManager.Busy);
                Up(14, "Right");
                break;
            case 9: Down(16, "Pause"); break;
            case 10: Check("pause waits while held", Time.timeScale > 0f); Up(16, "Pause"); break;
            case 11: Check("pause opens when let go", Time.timeScale == 0f); RaceManager.Instance.Continue(); break;
            default:
                Debug.Log("[TouchTest] FINISHED, errors: " + errors);
                End();
                break;
        }
    }

    static void End()
    {
        EditorApplication.update -= Tick;
        InputSystem.settings.editorInputBehaviorInPlayMode = before;
        if (ownScreen && screen != null) InputSystem.RemoveDevice(screen);
        screen = null;
    }

    static void Check(string what, bool ok)
    {
        if (!ok) errors++;
        string line = "[TouchTest] " + (ok ? "OK: " : "ERROR: ") + what;
        if (ok) Debug.Log(line); else Debug.LogError(line);
    }

    static Vector2 At(string button)
    {
        GameObject go = GameObject.Find(button);
        if (go == null) { Check("button found: " + button, false); return Vector2.zero; }
        Vector3[] c = new Vector3[4];
        ((RectTransform)go.transform).GetWorldCorners(c);
        return (c[0] + c[2]) * 0.5f;
    }

    static void Down(int id, string button) { Send(id, TouchPhase.Began, At(button)); }
    static void Up(int id, string button) { Send(id, TouchPhase.Ended, At(button)); }
    static void MoveAway(int id)
    {
        Vector2 middle = new Vector2(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height) * 0.5f;
        Send(id, TouchPhase.Moved, middle);
        Send(id, TouchPhase.Ended, middle);
    }

    static void Send(int id, TouchPhase phase, Vector2 at)
    {
        InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = at, pressure = 1f });
    }
}
