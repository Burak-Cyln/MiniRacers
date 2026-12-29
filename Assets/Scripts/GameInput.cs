using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

// All keys, gamepad and touches in one place (Unity's new Input System).
public static class GameInput
{
    public struct Finger
    {
        public int id;             // stays the same while the finger is down
        public Vector2 position;   // screen pixels
        public bool began;         // touched the screen this frame
    }

    public static float Gas
    {
        get
        {
            float v = Axis(Key.S, Key.DownArrow, Key.W, Key.UpArrow);
            Gamepad g = Gamepad.current;
            if (v == 0f && g != null) v = Snap(g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue());
            return v;
        }
    }

    public static float Steer
    {
        get
        {
            float v = Axis(Key.A, Key.LeftArrow, Key.D, Key.RightArrow);
            Gamepad g = Gamepad.current;
            if (v == 0f && g != null) v = Snap(g.leftStick.x.ReadValue());
            return v;
        }
    }

    // Several keys, because some keyboards cannot read arrows + Space together
    public static bool PowerDown
    {
        get
        {
            Gamepad g = Gamepad.current;
            return Down(Key.Space) || Down(Key.E) || Down(Key.RightShift) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }
    }

    public static bool RewindDown
    {
        get
        {
            Gamepad g = Gamepad.current;
            return Down(Key.R) || (g != null && g.buttonNorth.wasPressedThisFrame);
        }
    }

    // ESC on a computer, the back button on Android
    public static bool BackDown { get { return Down(Key.Escape); } }

    public static bool AnyDown
    {
        get
        {
            Keyboard k = Keyboard.current;
            Pointer p = Pointer.current;
            return (k != null && k.anyKey.wasPressedThisFrame) || (p != null && p.press.wasPressedThisFrame);
        }
    }

    static readonly HashSet<int> known = new HashSet<int>();   // fingers of the last frame
    static readonly HashSet<int> seen = new HashSet<int>();

    // Every finger on the screen right now (the mouse counts as one if there is no finger).
    // Call it once a frame: a finger is new when it was not there the last time.
    public static void Fingers(List<Finger> list)
    {
        list.Clear();
        seen.Clear();
        if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
        foreach (Touch t in Touch.activeTouches) Add(list, t.touchId, t.screenPosition);

        Mouse mouse = Mouse.current;
        if (list.Count == 0 && mouse != null && mouse.leftButton.isPressed)
            Add(list, -1, mouse.position.ReadValue());

        known.Clear();
        foreach (int id in seen) known.Add(id);
    }

    static void Add(List<Finger> list, int id, Vector2 position)
    {
        seen.Add(id);
        list.Add(new Finger { id = id, position = position, began = !known.Contains(id) });
    }

    // Three fingers on the screen (arrow, brake, power) open Unity's own debug window on top of the race,
    // in the editor and in test builds. Not in this game
    [RuntimeInitializeOnLoadMethod]
    static void NoDebugWindow() { UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false; }

    // The scenes were made with the old button reader; swap it for the new one
    public static void FixEventSystems()
    {
        foreach (EventSystem es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            StandaloneInputModule old = es.GetComponent<StandaloneInputModule>();
            if (old != null) Object.DestroyImmediate(old);
            if (es.GetComponent<InputSystemUIInputModule>() == null) AddModule(es.gameObject);
        }
    }

    public static void AddModule(GameObject eventSystem)
    {
        InputSystemUIInputModule m = eventSystem.AddComponent<InputSystemUIInputModule>();
        if (m.actionsAsset == null) m.AssignDefaultActions();
    }

    static bool Down(Key key)
    {
        Keyboard k = Keyboard.current;
        return k != null && k[key].wasPressedThisFrame;
    }

    static float Axis(Key minus1, Key minus2, Key plus1, Key plus2)
    {
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        float v = 0f;
        if (k[minus1].isPressed || k[minus2].isPressed) v -= 1f;
        if (k[plus1].isPressed || k[plus2].isPressed) v += 1f;
        return v;
    }

    static float Snap(float v) { return Mathf.Abs(v) < 0.2f ? 0f : v; }
}
