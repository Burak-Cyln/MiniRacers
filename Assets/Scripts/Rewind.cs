using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// How many rewinds the player owns (kept between games). One is a gift, more come from videos.
public static class RewindStock
{
    public const int Max = 3;

    public static int Count
    {
        get { return PlayerPrefs.GetInt("Rewinds", 1); }
        private set { PlayerPrefs.SetInt("Rewinds", Mathf.Clamp(value, 0, Max)); PlayerPrefs.Save(); }
    }

    public static bool Full { get { return Count >= Max; } }
    public static void Add() { Count++; }
    public static bool Take()
    {
        if (Count <= 0) return false;
        Count--;
        return true;
    }
}

// Everything about one car at one moment. Times are stored as "seconds left",
// because the game clock itself never runs backwards.
public struct CarState
{
    public Vector3 position, velocity, lastForward, lastRight, spinDirection;
    public Quaternion rotation;
    public float speed, lastSpeed, progress, finishTime;
    public float ghostLeft, spinLeft, spinDuration, effect, effectLeft;
    public int laps, segment, pitIndex;
    public bool joker, checkpoint, inPit, finished;
    public PowerType power;
    // AI drivers only
    public int aiTarget;
    public bool aiToPit;
    public float aiOffset;
}

// The player's rewind: the whole race goes back up to 3 seconds. Once per race.
// While racing, 25 pictures a second of every car and box are kept in memory (always the same
// memory again). Rewinding stops the game clock, shows them backwards and loads the oldest one.
public class RewindManager : MonoBehaviour
{
    public const float Seconds = 3f;
    const float PlayTime = 1.4f;       // how long the backwards film lasts
    const float SlowTime = 0.7f;       // slow motion afterwards
    const float SlowSpeed = 0.35f;
    const float MinHistory = 1f;
    const int Capacity = 90;

    class Frame
    {
        public float time, raceTime;
        public CarState[] cars;
        public PowerBox.State[] boxes;
    }

    public static RewindManager Instance { get; private set; }
    public static bool Playing { get; private set; }   // the film is running backwards
    public static bool Busy { get; private set; }      // film or the slow motion after it
    public static bool UsedThisRace { get; private set; }

    // Game time shown on the track: goes backwards during the film (oil and cones look at this)
    public static float Clock { get { return Playing ? cursor : Time.time; } }
    private static float cursor;

    private Car[] cars;
    private PlayerCar player;
    private PowerBox[] boxes;
    private readonly Frame[] ring = new Frame[Capacity];
    private int count, head;           // head = where the next frame goes
    private bool skip;

    private Image button, tint, tape;
    private TMP_Text badge, keyText;
    private AudioSource sound;

    public static void Create(Transform canvas, PlayerCar player, Car[] cars, TMP_Text style)
    {
        if (canvas == null || player == null) return;
        RewindManager m = new GameObject("RewindManager").AddComponent<RewindManager>();
        m.player = player;
        m.cars = cars;
        m.boxes = FindObjectsByType<PowerBox>(FindObjectsSortMode.None);
        for (int i = 0; i < Capacity; i++)
            m.ring[i] = new Frame { cars = new CarState[cars.Length], boxes = new PowerBox.State[m.boxes.Length] };
        m.BuildUi(canvas, style);
    }

    void Awake()
    {
        Instance = this;
        Playing = Busy = UsedThisRace = false;
    }

    void OnDestroy()
    {
        if (Busy) Time.timeScale = 1f;
        Playing = Busy = false;
        MusicPlayer.Duck = 1f;
        if (Instance == this) Instance = null;
    }

    // ---------------- Recording ----------------

    bool Racing
    {
        get { return RaceManager.Instance != null && RaceManager.Instance.Started && !player.Finished; }
    }

    void FixedUpdate()
    {
        if (!Racing || Playing) return;
        skip = !skip;
        if (skip) return;

        Frame f = ring[head];
        f.time = Time.time;
        f.raceTime = RaceManager.Instance.RaceTime;
        for (int i = 0; i < cars.Length; i++) cars[i].Save(ref f.cars[i]);
        for (int i = 0; i < boxes.Length; i++) boxes[i].Save(ref f.boxes[i]);
        head = (head + 1) % Capacity;
        if (count < Capacity) count++;
    }

    // 0 = oldest frame
    Frame At(int i) { return ring[(head - count + i + Capacity * 2) % Capacity]; }

    // ---------------- Using it ----------------

    bool CanUse
    {
        get
        {
            return Racing && !Busy && !UsedThisRace && Time.timeScale > 0f && RewindStock.Count > 0
                && count > 1 && Time.time - At(0).time >= MinHistory;
        }
    }

    void Update()
    {
        if (GameInput.RewindDown) Press();
        RefreshButton();
    }

    void Press()
    {
        if (!CanUse) return;
        if (!RewindStock.Take()) return;
        UsedThisRace = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // The oldest frame that is not more than 3 seconds away
        float now = Time.time;
        int target = 0;
        while (target < count - 2 && now - At(target).time > Seconds) target++;
        float goal = At(target).time;

        Playing = Busy = true;
        cursor = now;
        Time.timeScale = 0f;
        MusicPlayer.Duck = 0.35f;
        if (sound != null && sound.clip != null && GameAudio.SfxOn) { sound.volume = 0.42f * GameAudio.SfxLevel; sound.Play(); }
        Haptics.Medium();
        foreach (Car c in cars) SetSmoke(c, false);

        // The film: slow start, fast middle, slow end
        float length = PlayTime * Mathf.Clamp01(0.4f + 0.6f * (now - goal) / Seconds);
        int at = count - 1;
        for (float t = 0f; t < length; t += Time.unscaledDeltaTime)
        {
            cursor = Mathf.Lerp(now, goal, Mathf.SmoothStep(0f, 1f, t / length));
            while (at > target && At(at).time > cursor) at--;
            Show(At(at), At(Mathf.Min(at + 1, count - 1)));
            ShowScreen(Mathf.Clamp01(t / 0.12f), t);
            yield return null;
        }

        // Really go back
        cursor = goal;
        float back = now - goal;
        Frame f = At(target);
        for (int i = 0; i < cars.Length; i++) cars[i].Load(ref f.cars[i]);
        for (int i = 0; i < boxes.Length; i++) boxes[i].Load(ref f.boxes[i]);
        RaceManager.Instance.GoBack(f.raceTime);
        OilSlick.GoBack(goal, back);
        ConeBarrier.GoBack(goal, back);
        Physics.SyncTransforms();
        count = 0;                     // the old future never happened
        Playing = false;
        foreach (Car c in cars) SetSmoke(c, true);

        // Slow motion: time to react
        for (float t = 0f; t < SlowTime; t += Time.unscaledDeltaTime)
        {
            float k = t / SlowTime;
            Time.timeScale = Mathf.Lerp(SlowSpeed, 1f, k * k);
            MusicPlayer.Duck = Mathf.Lerp(0.35f, 1f, k);
            ShowScreen(1f - Mathf.Clamp01(k * 2f), t);
            yield return null;
        }
        Time.timeScale = 1f;
        MusicPlayer.Duck = 1f;
        ShowScreen(0f, 0f);
        Busy = false;
    }

    // One picture of the film, between two recorded frames
    void Show(Frame a, Frame b)
    {
        float k = b.time > a.time ? Mathf.Clamp01((cursor - a.time) / (b.time - a.time)) : 0f;
        for (int i = 0; i < cars.Length; i++)
        {
            cars[i].Preview(ref a.cars[i]);
            cars[i].transform.SetPositionAndRotation(
                Vector3.Lerp(a.cars[i].position, b.cars[i].position, k),
                Quaternion.Slerp(a.cars[i].rotation, b.cars[i].rotation, k));
        }
        for (int i = 0; i < boxes.Length; i++) boxes[i].Load(ref a.boxes[i]);
        RaceManager.Instance.ShowTime(Mathf.Lerp(a.raceTime, b.raceTime, k));
    }

    static void SetSmoke(Car c, bool on)
    {
        CarSmoke s = c.GetComponent<CarSmoke>();
        if (s != null) s.SetOn(on);
    }

    // ---------------- Button and screen effect ----------------

    void BuildUi(Transform canvas, TMP_Text style)
    {
        // Blue film look, under the buttons and windows
        RectTransform tr = NewRect("RewindTint", canvas);
        tr.SetAsFirstSibling();
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        tint = tr.gameObject.AddComponent<Image>();
        tint.raycastTarget = false;

        RectTransform tp = NewRect("RewindSign", canvas);
        tp.SetSiblingIndex(1);
        tp.sizeDelta = Vector2.one * 260f;
        tape = tp.gameObject.AddComponent<Image>();
        tape.sprite = RaceManager.LoadPicture("MobileRewind");
        tape.preserveAspect = true;
        tape.raycastTarget = false;
        ShowScreen(0f, 0f);

        // Phone: above the power circle. Computer: right of the power circle, with the R key
        bool phone = MobileControls.Active && MobileControls.Panel != null;
        RectTransform r = NewRect("RewindButton", phone ? MobileControls.Panel : canvas);
        if (phone)
        {
            r.anchorMin = r.anchorMax = r.pivot = MobileControls.ColumnCorner;
            r.anchoredPosition = new Vector2(MobileControls.ColumnX(MobileControls.RewindSize), MobileControls.TopOfButtons + 26f);
            r.sizeDelta = Vector2.one * MobileControls.RewindSize;
        }
        else
        {
            r.SetSiblingIndex(2);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(290f, 2f);
            r.sizeDelta = Vector2.one * 112f;
        }
        button = r.gameObject.AddComponent<Image>();
        button.sprite = tape.sprite;
        button.preserveAspect = true;
        if (phone) MobileControls.AddTap(r, 24f, Press);
        else r.gameObject.AddComponent<HoldButton>().onRelease = Press;

        // How many are left
        RectTransform br = NewRect("Count", r);
        br.anchorMin = br.anchorMax = new Vector2(0.86f, 0.86f);
        br.sizeDelta = Vector2.one * (phone ? 60f : 42f);
        Image dot = br.gameObject.AddComponent<Image>();
        dot.sprite = RaceManager.LoadPicture("Badge");
        dot.raycastTarget = false;
        badge = NewText(br, style, phone ? 38f : 27f);

        if (!phone)
        {
            RectTransform kr = NewRect("Key", r);
            kr.anchorMin = kr.anchorMax = new Vector2(1f, 0f);
            kr.anchoredPosition = new Vector2(20f, 24f);
            kr.sizeDelta = new Vector2(50f, 44f);
            keyText = NewText(kr, style, 30f);
            keyText.text = "R";
        }

        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;
        sound.volume = 0.42f;
        SoundBank bank = SoundBank.Get;
        sound.clip = bank != null && bank.rewind != null ? bank.rewind : Resources.Load<AudioClip>("Rewind");
    }

    void RefreshButton()
    {
        if (button == null) return;
        bool finished = player.Finished;
        if (button.gameObject.activeSelf == finished) button.gameObject.SetActive(!finished);
        if (finished) return;

        badge.text = UsedThisRace ? "0" : RewindStock.Count.ToString();
        bool ready = CanUse;
        button.color = ready ? new Color(1f, 1f, 1f, MobileControls.Alpha) : new Color(0.55f, 0.55f, 0.6f, 0.5f);
    }

    void ShowScreen(float amount, float t)
    {
        tint.enabled = tape.enabled = amount > 0f;
        if (amount <= 0f) return;
        tint.color = new Color(0.16f, 0.36f, 1f, 0.26f * amount);
        tape.color = new Color(1f, 1f, 1f, 0.8f * amount);
        tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Playing ? t * 300f : 0f);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        return r;
    }

    static TMP_Text NewText(RectTransform parent, TMP_Text style, float size)
    {
        RectTransform r = NewRect("Text", parent);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (style != null) { t.font = style.font; t.fontSharedMaterial = style.fontSharedMaterial; }
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
