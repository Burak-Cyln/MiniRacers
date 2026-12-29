using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Touch controls for phones: steering arrows on the left, brake and power on the right, pause at the top.
// The settings can swap the two sides.
// The gas is automatic (see PlayerCar). RaceManager creates this at the start of a race.
// The fingers are read straight from the screen, not through Unity's menu buttons: any number of
// fingers can be held at once, and the areas are bigger than the pictures.
// To try it in the editor: Game window > "Simulator" instead of "Game". There the keyboard works as well:
// arrows (or A D) = steer, down (or S) = brake, SPACE = power, R = rewind, ESC = pause.
public class MobileControls : MonoBehaviour
{
    public static bool Active { get; private set; }

    // Read by PlayerCar
    public static float Turn { get; private set; }
    public static bool Brake { get; private set; }

    // ---- Layout (canvas units, the screen is about 1080 high) ----
    const float ButtonSize = 224f;
    const float SkillSize = 236f;
    public const float RewindSize = 174f;
    const float PauseSize = 112f;
    const float PanelScale = 1.12f;     // lap, map and time panels
    const float Gap = 14f;
    public const float SideMargin = 20f;
    const float BottomMargin = 34f;
    const float idleAlpha = 0.72f;      // a little see-through: the road runs under the buttons

    public static float Alpha { get { return Active ? idleAlpha : 1f; } }

    // For other touch buttons (rewind): their parent and the height where the column ends
    public static RectTransform Panel { get; private set; }
    public const float TopOfButtons = BottomMargin + ButtonSize + 30f + SkillSize;
    // The column brake / power / rewind is on the right, or on the left if chosen in the settings;
    // the arrows are always on the other side.
    public static bool ColumnLeft { get { return GameSettings.ButtonsLeft; } }
    public static Vector2 ColumnCorner { get { return new Vector2(ColumnLeft ? 0f : 1f, 0f); } }
    // Everything in the column has the same middle line
    public static float ColumnX(float size) { return (SideMargin + (ButtonSize - size) * 0.5f) * (ColumnLeft ? 1f : -1f); }

    class Tap
    {
        public RectTransform rect;
        public float extra;
        public Action action;
        public float last = -1f;
        public bool held;          // a finger is on it; the action runs when it lets go
        public int finger;
        public Vector2 at;         // where that finger was last

        // Both ways of noticing a finger end here; one touch counts once
        public void Fire()
        {
            if (Time.unscaledTime - last < 0.25f) return;
            last = Time.unscaledTime;
            action();
        }
    }
    private static readonly List<Tap> taps = new List<Tap>();
    private readonly List<GameInput.Finger> fingers = new List<GameInput.Finger>();
    private RectTransform padRect;
    private Image left, right, brake;
    private Canvas canvasRoot;
    private readonly Vector3[] corners = new Vector3[4];
    private static float powerPressedAt = -1f;

    private RectTransform safe;
    private GameObject touch;
    private Car player;
    private Rect lastSafe;
    private Vector2 lastSize;

    // A phone, or the Device Simulator in the editor
    public static bool IsPhone { get { return UnityEngine.Device.Application.isMobilePlatform; } }

    // True once after the power button is pressed
    public static bool TakePowerPress()
    {
        bool pressed = powerPressedAt >= 0f && Time.time - powerPressedAt < 0.2f;
        powerPressedAt = -1f;
        return pressed;
    }

    // A touch button: press, and the action runs when the finger lets go on it.
    // Sliding away before that cancels it. (extra = how far outside still counts)
    public static void AddTap(RectTransform rect, float extra, Action action)
    {
        Tap tap = new Tap { rect = rect, extra = extra, action = action };
        taps.Add(tap);

        // Also through Unity's own buttons: they never miss a very quick tap
        // that starts and ends within one frame
        Image img = rect.GetComponent<Image>();
        if (img == null) { img = rect.gameObject.AddComponent<Image>(); img.color = Color.clear; }
        img.raycastTarget = true;
        rect.gameObject.AddComponent<HoldButton>().onRelease = () => { if (Time.timeScale > 0f) tap.Fire(); };
    }

    public static void Create(Transform canvas, Car player)
    {
        Active = false;
        taps.Clear();
        Turn = 0f;
        Brake = false;
        powerPressedAt = -1f;
        if (!IsPhone || canvas == null) return;

        GameObject go = new GameObject("MobileControls", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        go.transform.SetAsFirstSibling();   // under the pause and results windows
        MobileControls m = go.AddComponent<MobileControls>();
        m.player = player;
        m.Build(canvas);
        Active = true;
    }

    void OnDestroy()
    {
        Active = false;
        Turn = 0f;
        Brake = false;
        taps.Clear();
        Panel = null;
        powerPressedAt = -1f;
    }

    void Build(Transform canvas)
    {
        safe = (RectTransform)transform;
        canvasRoot = canvas.GetComponentInParent<Canvas>().rootCanvas;
        safe.offsetMin = safe.offsetMax = Vector2.zero;

        FitScreen();

        // Lap and time panels move inside the safe area too (camera notch)
        foreach (string panel in new[] { "InfoPanel", "TimerPanel" })
        {
            Transform p = canvas.Find(panel);
            if (p == null) continue;
            p.SetParent(safe, false);
            p.localScale = Vector3.one * PanelScale;
            if (panel == "InfoPanel" && RaceManager.Instance != null) MiniMap.Create((RectTransform)p, player, RaceManager.Instance.Cars);
        }

        touch = new GameObject("Touch", typeof(RectTransform));
        RectTransform t = (RectTransform)touch.transform;
        t.SetParent(safe, false);
        t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
        t.offsetMin = t.offsetMax = Vector2.zero;
        Panel = t;

        padRect = NewRect("SteerPad", t, new Vector2(ColumnLeft ? 1f : 0f, 0f), new Vector2(ColumnLeft ? -SideMargin : SideMargin, BottomMargin), new Vector2(ButtonSize * 2f + Gap, ButtonSize));
        right = NewPicture("Right", padRect, new Vector2(1f, 0f), "MobileArrow");
        left = NewPicture("Left", padRect, new Vector2(0f, 0f), "MobileArrowLeft");

        // Brake: bottom corner of the column
        RectTransform brakeRect = NewRect("Brake", t, ColumnCorner, new Vector2(ColumnX(ButtonSize), BottomMargin), Vector2.one * ButtonSize);
        brake = AddPicture(brakeRect, "MobileBrake");

        // Power: the circle that already shows the held power moves above the brake
        PowerManager pm = PowerManager.Instance;
        if (pm != null && pm.itemIcon != null)
        {
            RectTransform slot = (RectTransform)pm.itemIcon.transform.parent;
            slot.SetParent(t, false);
            Place(slot, ColumnCorner, new Vector2(ColumnX(SkillSize), BottomMargin + ButtonSize + 30f), Vector2.one * SkillSize);
            AddTap(slot, 22f, () => powerPressedAt = Time.time);
            pm.itemIcon.color = new Color(1f, 1f, 1f, idleAlpha);
        }

        // Pause: left of the race clock, on the same middle line
        Vector2 pauseAt = new Vector2(-368f, -5f);
        RectTransform clock = safe.Find("TimerPanel") as RectTransform;
        if (clock != null)
        {
            Vector2 size = clock.sizeDelta * PanelScale;
            pauseAt = new Vector2(clock.anchoredPosition.x - size.x - 12f, clock.anchoredPosition.y - size.y * 0.5f + PauseSize * 0.5f);
        }
        RectTransform pauseRect = NewRect("Pause", t, new Vector2(1f, 1f), pauseAt, Vector2.one * PauseSize);
        AddPicture(pauseRect, "MobilePause");
        AddTap(pauseRect, 8f, () => { if (RaceManager.Instance != null) RaceManager.Instance.Pause(); });

        if (Application.isEditor && !Tutorial.Active) KeyHelp.Create(t);
    }

    void Update()
    {
        FitScreen();
        bool show = player == null || !player.Finished;
        if (touch.activeSelf != show) touch.SetActive(show);
        ReadFingers(show && Time.timeScale > 0f);
    }

    void ReadFingers(bool live)
    {
        float turn = 0f;
        bool braking = false;
        GameInput.Fingers(fingers);   // also while paused, so a finger held since then is not "new"
        if (live)
        {
            Rect pad = OnScreen(padRect), stop = OnScreen(brake.rectTransform);
            float unit = canvasRoot.scaleFactor;
            float screenW = UnityEngine.Device.Screen.width, screenH = UnityEngine.Device.Screen.height;

            // Steering: the whole bottom part of the screen on that side; which side of the pad's middle decides
            bool flip = ColumnLeft;
            float steerEdge = flip ? Mathf.Min(pad.xMin - 90f * unit, screenW * 0.64f) : Mathf.Max(pad.xMax + 90f * unit, screenW * 0.36f);
            float steerTop = Mathf.Max(pad.yMax + 120f * unit, screenH * 0.55f);
            // Brake: the bottom corner on the other side, up to just under the power circle
            float stopEdge = flip ? stop.xMax + 70f * unit : stop.xMin - 70f * unit, stopTop = stop.yMax + 10f * unit;

            foreach (GameInput.Finger f in fingers)
            {
                Vector2 p = f.position;
                if ((flip ? p.x > steerEdge : p.x < steerEdge) && p.y < steerTop) turn = p.x < pad.center.x ? -1f : 1f;
                else if ((flip ? p.x < stopEdge : p.x > stopEdge) && p.y < stopTop) braking = true;
                else if (f.began)
                {
                    for (int i = 0; i < taps.Count; i++)
                    {
                        Tap tap = taps[i];
                        if (tap.rect == null || !tap.rect.gameObject.activeInHierarchy) continue;
                        Rect r = OnScreen(tap.rect);
                        float e = tap.extra * unit;
                        if (p.x < r.xMin - e || p.x > r.xMax + e || p.y < r.yMin - e || p.y > r.yMax + e) continue;
                        tap.held = true;
                        tap.finger = f.id;
                        tap.at = p;
                        Press(tap, true);
                        break;
                    }
                }
            }
        }

        ReleaseTaps(live);

        // The keyboard (or a gamepad) works too: for testing on a computer without a phone.
        // The buttons on the screen light up as if they were touched
        if (live)
        {
            float keys = GameInput.Steer;
            if (keys != 0f) turn = keys;
            if (GameInput.Gas < 0f) braking = true;
        }

        if (turn != Turn) { Turn = turn; Show(left, turn < 0f); Show(right, turn > 0f); }
        if (braking != Brake) { Brake = braking; Show(brake, braking); }
    }

    // Fingers that left a touch button since the last frame
    void ReleaseTaps(bool live)
    {
        for (int i = 0; i < taps.Count; i++)
        {
            Tap tap = taps[i];
            if (!tap.held) continue;
            bool down = false;
            foreach (GameInput.Finger f in fingers)
                if (f.id == tap.finger) { down = true; tap.at = f.position; }
            if (down && live) continue;

            tap.held = false;
            if (tap.rect == null) continue;
            Press(tap, false);
            if (!live) continue;
            Rect r = OnScreen(tap.rect);
            float e = (tap.extra + 30f) * canvasRoot.scaleFactor;
            if (tap.at.x > r.xMin - e && tap.at.x < r.xMax + e && tap.at.y > r.yMin - e && tap.at.y < r.yMax + e) tap.Fire();
        }
    }

    static void Press(Tap tap, bool on) { tap.rect.localScale = Vector3.one * (on ? 0.9f : 1f); }

    Rect OnScreen(RectTransform r)
    {
        r.GetWorldCorners(corners);   // overlay canvas: world = screen pixels
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    void FitScreen()
    {
        // Stay clear of the camera notch and rounded corners
        Rect area = UnityEngine.Device.Screen.safeArea;
        float w = UnityEngine.Device.Screen.width, h = UnityEngine.Device.Screen.height;
        if (w < 1f || h < 1f || (area == lastSafe && lastSize.x == w && lastSize.y == h)) return;
        lastSafe = area;
        lastSize = new Vector2(w, h);
        safe.anchorMin = new Vector2(area.xMin / w, area.yMin / h);
        safe.anchorMax = new Vector2(area.xMax / w, area.yMax / h);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    // ---------------- Building helpers ----------------

    static RectTransform NewRect(string name, Transform parent, Vector2 corner, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        Place(r, corner, pos, size);
        return r;
    }

    static void Place(RectTransform r, Vector2 corner, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = corner;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static Image NewPicture(string name, RectTransform parent, Vector2 corner, string picture)
    {
        RectTransform r = NewRect(name, parent, corner, Vector2.zero, Vector2.one * ButtonSize);
        // Pivot in the middle, so it grows around its centre
        r.pivot = Vector2.one * 0.5f;
        r.anchoredPosition = new Vector2((0.5f - corner.x) * ButtonSize, (0.5f - corner.y) * ButtonSize);
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = RaceManager.LoadPicture(picture);
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, idleAlpha);
        return img;
    }

    static Image AddPicture(RectTransform r, string picture)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = RaceManager.LoadPicture(picture);
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, idleAlpha);
        return img;
    }

    public static void Show(Image img, bool pressed)
    {
        if (img == null) return;
        img.color = new Color(1f, 1f, 1f, pressed ? 1f : idleAlpha);
        img.rectTransform.localScale = Vector3.one * (pressed ? 1.08f : 1f);
    }
}

// Only in the Unity editor, for the first seconds of a race: which keys can be used for testing
public class KeyHelp : MonoBehaviour
{
    private float age;

    public static void Create(Transform parent)
    {
        RectTransform r = UiKit.Rect("KeyHelp", parent, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(980f, 62f));
        UiKit.Box(r, "ShopTile", UiKit.Navy);
        TMPro.TMP_Text t = UiKit.Label("Text", r, UiKit.Middle, new Vector2(0f, 1f), new Vector2(950f, 50f), 28, Color.white, RaceManager.Instance != null ? RaceManager.Instance.lapText : null);
        t.text = Loc.T("TEST KEYS:  A D steer   S brake   SPACE power   R rewind   ESC pause", "TEST TUŞLARI:  A D yön   S fren   BOŞLUK güç   R geri al   ESC duraklat");
        r.gameObject.AddComponent<KeyHelp>();
    }

    void Update()
    {
        if (RaceManager.Instance != null && RaceManager.Instance.Started) age += Time.deltaTime;
        if (age > 6f) Destroy(gameObject);
    }
}

// A picture that can be clicked with the mouse (computer)
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Image hit;             // picture that lights up (may be empty)
    public Action onRelease;      // let go while still on the button
    public bool Held { get; private set; }

    public void OnPointerDown(PointerEventData e)
    {
        Held = true;
        MobileControls.Show(hit, true);
    }

    public void OnPointerUp(PointerEventData e)
    {
        bool ok = Held && ClickOnPress.Inside((RectTransform)transform, e, 30f);
        Release();
        if (ok && onRelease != null) onRelease();
    }
    void OnDisable() { Release(); }

    void Release()
    {
        Held = false;
        MobileControls.Show(hit, false);
    }
}
