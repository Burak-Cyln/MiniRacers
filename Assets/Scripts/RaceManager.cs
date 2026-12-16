using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Countdown, laps, joker rule, live ranking, HUD and results.
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Race")]
    public int totalLaps = 5;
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
    [Tooltip("MAIN MENU / PLAY AGAIN buttons (Tools > Build Results Buttons)")]
    public GameObject resultsButtons;
    public string menuScene = "MainMenu";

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
    private readonly List<Car> finishOrder = new List<Car>();
    private float resultsAt = float.MaxValue;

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
        if (resultsButtons != null) resultsButtons.SetActive(false);
        CreatePitBlocker();
        BuildStandings();

        // Power circle sits exactly on the bottom edge of the screen (picture has ~1.5% empty border)
        PowerManager pm = FindFirstObjectByType<PowerManager>();
        if (pm != null && pm.itemIcon != null)
        {
            RectTransform slot = (RectTransform)pm.itemIcon.transform.parent;
            slot.anchoredPosition = new Vector2(slot.anchoredPosition.x, -slot.sizeDelta.y * 0.015f);
        }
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
        // ESC: pause / continue (only while racing)
        if (!playerDone && Input.GetKeyDown(KeyCode.Escape)) SetPaused(!paused);   // also during 3-2-1
        if (paused) return;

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
                SetCenter(Loc.T("GO!", "BAŞLA!"), 1f);
            }
            UpdateHud();
            return;
        }

        // The race clock keeps running for the cars still racing (their finish times)
        RaceTime += Time.deltaTime;
        if (centerText != null && Time.time > messageUntil) centerText.text = "";

        UpdateHud();
        if (playerDone && Time.time >= resultsAt)
        {
            if (resultsPanel != null && !resultsPanel.activeSelf) resultsPanel.SetActive(true);
            if (resultsButtons != null && !resultsButtons.activeSelf) resultsButtons.SetActive(true);
            ShowResults();
        }
    }

    // ---------------- Called by cars ----------------

    public void OnLapCompleted(Car car)
    {
        // Final lap: the pit is closed for everyone who has not used the joker
        if (car.CurrentLap == totalLaps && totalLaps > 1) BlockPit(car);

        if (car == player && car.CurrentLap == totalLaps)
            SetCenter(car.JokerDone ? Loc.T("FINAL LAP", "SON TUR") : Loc.T("FINAL LAP\n<size=50%>Pit Lap missed: DSQ!</size>", "SON TUR\n<size=50%>Pit Lap kaçtı: DİSKALİFİYE!</size>"), 2.5f);
    }

    public void OnPitEntered(Car car)
    {
        if (car == player) ShowBanner("PitLap", 380f, 1.6f);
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

        if (!finishOrder.Contains(car)) finishOrder.Add(car);

        if (car == player)
        {
            playerDone = true;
            // "FINISH!" first, then the results table
            if (car.JokerDone) ShowFinishBanner();
            else SetCenter(Loc.T("DISQUALIFIED\n<size=50%>No Pit Lap</size>", "DİSKALİFİYE\n<size=50%>Pit Lap yapılmadı</size>"), 2f);
            resultsAt = Time.time + 2f;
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
        // Finished cars in the order they crossed the line
        int order = finishOrder.IndexOf(c);
        if (c.Finished && !c.JokerDone) return -100000f - order;
        if (c.Finished) return 100000f - order;
        return c.Progress;
    }

    // ---------------- UI ----------------

    void UpdateHud()
    {
        if (player == null) return;

        List<Car> standings = GetStandings();
        int position = standings.IndexOf(player) + 1;

        if (lapText != null) lapText.text = Loc.T("Lap ", "Tur ") + Mathf.Min(player.CurrentLap, totalLaps) + "/" + totalLaps;
        if (positionText != null) positionText.text = Loc.T("Pos ", "Sıra ") + position + "/" + cars.Length;
        if (jokerText != null)
        {
            // Green when taken; orange while it can still be taken; red once it is too late (final lap)
            string col = player.JokerDone ? "#5f5" : player.CurrentLap >= totalLaps && totalLaps > 1 ? "#f55" : "#fc5";
            string state = player.JokerDone ? Loc.T("TAKEN", "GİRİLDİ") : Loc.T("NOT TAKEN", "GİRİLMEDİ");
            jokerText.text = "Pit Lap: " + "<size=82%><color=" + col + ">" + state + "</color></size>";
        }
        UpdateStandings(standings);
        if (timerText != null) timerText.text = FormatTime(playerDone ? player.FinishTime : RaceTime);
    }

    private bool finishPlayed;

    void ShowResults()
    {
        if (!finishPlayed)
        {
            finishPlayed = true;
            if (SoundBank.Get != null && SoundBank.Get.finish != null && PowerManager.Instance != null)
                PowerManager.Instance.Play(SoundBank.Get.finish, player);
        }
        if (resultsText == null) return;

        if (resultRows == null) BuildResultRows();

        List<Car> standings = GetStandings();
        string[] medal = { "#FFD34D", "#D9E2EC", "#E0965A" };
        for (int i = 0; i < resultRows.Length && i < standings.Count; i++)
        {
            Car c = standings[i];
            ResultRow row = resultRows[i];
            bool dsq = c.Finished && !c.JokerDone;
            bool me = c == player;
            row.place.text = i < 3 && !dsq ? "<color=" + medal[i] + ">" + (i + 1) + ".</color>" : (i + 1) + ".";
            row.name.text = me ? "<color=#FFF27A>" + Loc.T("YOU", "SEN") + "</color>" : c.driverName;
            if (dsq) row.time.text = "<color=#FF6B6B>DSQ</color>";
            else if (c.Finished) row.time.text = (me ? "<color=#FFF27A>" : "") + FormatTime(c.FinishTime);
            else row.time.text = "<color=#9FB8D8>" + Loc.T("Lap ", "Tur ") + Mathf.Min(c.CurrentLap, totalLaps) + "/" + totalLaps + "</color>";
            row.car.sprite = BodySprite(c);
        }
    }

    // ---------------- Car pictures in the HUD ----------------

    class ResultRow { public TMP_Text place, name, time; public Image car; }
    private ResultRow[] resultRows;
    private TMP_Text[] standNums;

    static Sprite BodySprite(Car c)
    {
        SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    TMP_Text NewText(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, TMP_Text style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (style != null) { t.font = style.font; t.fontSharedMaterial = style.fontSharedMaterial; }
        t.fontSize = fontSize;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // Top-down car picture turned to lie flat (nose to the right)
    static Image NewCar(Transform parent, Vector2 pos, float length)
    {
        GameObject go = new GameObject("Car", typeof(RectTransform), typeof(Image));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(length * 0.75f, length);
        r.localRotation = Quaternion.Euler(0f, 0f, -90f);
        Image img = go.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // Results table: centred title under the cup, then place / car / driver / time rows
    void BuildResultRows()
    {
        Transform panel = resultsPanel.transform;
        RectTransform tr = resultsText.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = new Vector2(0f, 132f);
        tr.sizeDelta = new Vector2(500f, 56f);
        resultsText.alignment = TextAlignmentOptions.Center;
        resultsText.fontSize = 42;
        resultsText.text = "<color=#FFD34D>" + Loc.T("RESULTS", "SONUÇLAR") + "</color>";

        const float xPlace = -268f, xCar = -200f, xName = -150f, xTime = 205f;
        string head = "<color=#9FB8D8>";
        NewText(panel, "HeadPlace", new Vector2(xPlace, 88f), new Vector2(50f, 34f), 22, TextAlignmentOptions.Center, resultsText).text = head + "#";
        NewText(panel, "HeadName", new Vector2(xName + 140f, 88f), new Vector2(280f, 34f), 22, TextAlignmentOptions.Left, resultsText).text = head + Loc.T("DRIVER", "SÜRÜCÜ");
        NewText(panel, "HeadTime", new Vector2(xTime, 88f), new Vector2(150f, 34f), 22, TextAlignmentOptions.Center, resultsText).text = head + Loc.T("TIME", "SÜRE");

        resultRows = new ResultRow[cars.Length];
        for (int i = 0; i < cars.Length; i++)
        {
            float y = 46f - i * 50f;
            ResultRow row = new ResultRow();
            row.place = NewText(panel, "Place" + i, new Vector2(xPlace, y), new Vector2(50f, 46f), 30, TextAlignmentOptions.Center, resultsText);
            row.car = NewCar(panel, new Vector2(xCar, y), 62f);
            row.name = NewText(panel, "Name" + i, new Vector2(xName + 140f, y), new Vector2(280f, 46f), 30, TextAlignmentOptions.Left, resultsText);
            row.name.enableAutoSizing = true; row.name.fontSizeMin = 20; row.name.fontSizeMax = 30;
            row.time = NewText(panel, "Time" + i, new Vector2(xTime, y), new Vector2(150f, 46f), 30, TextAlignmentOptions.Center, resultsText);
            resultRows[i] = row;
        }
    }

    // Live order in the empty right part of the lap panel: 1-3 and 4-6, small cars.
    // Every car has its own picture that glides to its new place when the order changes.
    private readonly Dictionary<Car, RectTransform> carIcons = new Dictionary<Car, RectTransform>();
    private Vector2[] slots;

    void BuildStandings()
    {
        if (lapText == null) return;
        RectTransform info = (RectTransform)lapText.transform.parent;
        GameObject area = new GameObject("Standings", typeof(RectTransform));
        RectTransform a = (RectTransform)area.transform;
        a.SetParent(info, false);
        a.anchorMin = a.anchorMax = a.pivot = new Vector2(0f, 1f);
        a.anchoredPosition = Vector2.zero;
        a.sizeDelta = Vector2.zero;

        int n = cars.Length;
        slots = new Vector2[n];
        standNums = new TMP_Text[n];
        for (int i = 0; i < n; i++)
        {
            int col = i / 3, row = i % 3;
            float x = 276f + col * 70f;
            float y = -43f - row * 38f;   // rows closer together, centred in the panel
            slots[i] = new Vector2(x + 36f, y);
            standNums[i] = NewText(a, "Num" + (i + 1), new Vector2(x, y), new Vector2(30f, 36f), 24, TextAlignmentOptions.Center, lapText);
            standNums[i].text = (i + 1).ToString();
        }

        List<Car> order = GetStandings();
        for (int i = 0; i < order.Count; i++)
        {
            Image img = NewCar(a, slots[i], 46f);
            img.sprite = BodySprite(order[i]);
            if (order[i] == player)
            {
                Outline o = img.gameObject.AddComponent<Outline>();
                o.effectColor = new Color32(90, 225, 255, 255);
                o.effectDistance = new Vector2(2f, -2f);
            }
            carIcons[order[i]] = img.rectTransform;
        }
    }

    void UpdateStandings(List<Car> standings)
    {
        if (slots == null) return;
        float k = 1f - Mathf.Exp(-Time.deltaTime * 7f);   // smooth glide
        for (int i = 0; i < standings.Count && i < slots.Length; i++)
        {
            RectTransform icon;
            if (carIcons.TryGetValue(standings[i], out icon))
                icon.anchoredPosition = Vector2.Lerp(icon.anchoredPosition, slots[i], k);
            // You: light blue. Others: yellow once they have driven through the pit, white if not yet
            Color target = standings[i] == player ? (Color)new Color32(90, 225, 255, 255)
                : standings[i].JokerDone ? (Color)new Color32(255, 205, 50, 255) : Color.white;
            standNums[i].color = Color.Lerp(standNums[i].color, target, k);
        }
    }

    // ---------------- FINISH banner ----------------

    // Pictures in Assets/Resources (imported as sprites, so their real proportions are kept)
    static Sprite LoadPicture(string name)
    {
        Sprite s = Resources.Load<Sprite>(name);
        if (s != null) return s;
        Texture2D tex = Resources.Load<Texture2D>(name);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
    }

    void ShowFinishBanner() { ShowBanner(Loc.TR ? "FinishTR" : "FinishEN", 560f, -1f); }

    // Big animated picture in the middle of the screen (FINISH / BİTİŞ / PIT LAP).
    // hold < 0: stays until the results table opens.
    void ShowBanner(string picture, float width, float hold)
    {
        Sprite sprite = LoadPicture(picture);
        if (sprite == null || centerText == null) { SetCenter(picture.StartsWith("Pit") ? "PIT LAP" : Loc.T("FINISH!", "BİTİŞ!"), 2f); return; }

        GameObject go = new GameObject(picture + "Banner", typeof(RectTransform), typeof(Image));
        RectTransform banner = (RectTransform)go.transform;
        banner.SetParent(centerText.transform.parent, false);
        banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.5f);
        banner.anchoredPosition = new Vector2(0f, 120f);
        banner.sizeDelta = new Vector2(width, width * sprite.rect.height / sprite.rect.width);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        LogoFX fx = go.AddComponent<LogoFX>();   // wave, light sweep and stars, like the menu title
        fx.sparkleSize = 34f;
        StartCoroutine(AnimateBanner(banner, hold));
    }

    System.Collections.IEnumerator AnimateBanner(RectTransform banner, float hold)
    {
        // Pops in with a springy overshoot and a little twist
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float u = t / 0.7f;
            float s = 1f + Mathf.Sin(u * Mathf.PI * 2.5f) * Mathf.Exp(-u * 4f) * 0.35f;
            banner.localScale = Vector3.one * Mathf.Min(1f, u * 3f) * s;
            banner.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Exp(-u * 3f) * 8f);
            yield return null;
        }
        banner.localRotation = Quaternion.identity;

        // Gentle pulse while it stays
        float end = hold < 0f ? resultsAt : Time.time + hold;
        float p = 0f;
        while (Time.time < (hold < 0f ? resultsAt : end))
        {
            p += Time.deltaTime;
            banner.localScale = Vector3.one * (1f + Mathf.Sin(p * 5f) * 0.03f);
            yield return null;
        }

        // Then it flies up and fades out
        Image img = banner.GetComponent<Image>();
        Vector2 from = banner.anchoredPosition;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float u = t / 0.4f;
            banner.anchoredPosition = from + new Vector2(0f, u * u * 400f);
            banner.localScale = Vector3.one * (1f - u * 0.4f);
            img.color = new Color(1f, 1f, 1f, 1f - u);
            yield return null;
        }
        Destroy(banner.gameObject);
    }

    // ---------------- Results buttons ----------------

    // ---------------- Pause ----------------
    // ESC opens a pause window in the same style as the difficulty window:
    // music/sound switches, green CONTINUE, orange RESTART, red MAIN MENU, X closes. ESC also closes it.

    private bool paused;
    private GameObject pauseRoot;
    private RectTransform pauseBoard;
    private CanvasGroup pauseGroup;
    private float pauseOpenedAt;

    void SetPaused(bool on)
    {
        paused = on;
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
        if (countdownVideo != null) countdownVideo.SetPaused(on);
        if (on && pauseRoot == null) BuildPause();
        if (pauseRoot != null)
        {
            pauseRoot.SetActive(on);
            pauseOpenedAt = Time.unscaledTime;
        }
        else if (centerText != null)
        {
            centerText.text = on ? Loc.T("PAUSED", "DURAKLATILDI") : "";
            messageUntil = on ? float.MaxValue : 0f;
        }
    }

    public void Continue() { SetPaused(false); }

    void LateUpdate()
    {
        // Pop-in animation (runs while the game is frozen)
        if (!paused || pauseBoard == null) return;
        float u = Mathf.Clamp01((Time.unscaledTime - pauseOpenedAt) / 0.28f);
        float s = u < 0.7f ? Mathf.Lerp(0.85f, 1.04f, u / 0.7f) : Mathf.Lerp(1.04f, 1f, (u - 0.7f) / 0.3f);
        pauseBoard.localScale = Vector3.one * s;
        pauseGroup.alpha = Mathf.Clamp01(u * 2f);
    }

    private Image musicOff, sfxOff;

    void BuildPause()
    {
        Sprite sprite = LoadPicture("PausePanel");
        if (sprite == null || centerText == null) return;
        Transform canvas = centerText.transform.parent;

        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

        pauseRoot = new GameObject("PauseMenu", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform root = (RectTransform)pauseRoot.transform;
        root.SetParent(canvas, false);
        root.SetAsLastSibling();
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        pauseRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);   // also blocks clicks behind
        pauseGroup = pauseRoot.GetComponent<CanvasGroup>();

        GameObject b = new GameObject("Board", typeof(RectTransform), typeof(Image));
        pauseBoard = (RectTransform)b.transform;
        pauseBoard.SetParent(root, false);
        pauseBoard.sizeDelta = new Vector2(1040f, 1040f * sprite.rect.height / sprite.rect.width);
        Image bi = b.GetComponent<Image>();
        bi.sprite = sprite;
        bi.preserveAspect = true;

        TMP_Text style = lapText != null ? lapText : centerText;
        Color32 brown = new Color32(110, 55, 10, 255);
        TMP_Text title = PauseLabel(pauseBoard, "Title", new Vector2(0.496f, 0.927f), new Vector2(0.44f, 0.1f), 48, brown, style);
        title.alignment = TextAlignmentOptions.CenterGeoAligned;   // centred on the letters, in the middle of the ribbon
        title.text = Loc.T("PAUSED", "DURAKLATILDI");
        title.fontSharedMaterial = title.font.material;   // brown letters on the gold ribbon: no outline

        // Music / sound switches (same settings as the main menu)
        RectTransform mb = HitBox(pauseBoard, "Music", new Vector2(0.418f, 0.671f), new Vector2(0.118f, 0.16f), ToggleMusic);
        RectTransform sb = HitBox(pauseBoard, "Sfx", new Vector2(0.571f, 0.671f), new Vector2(0.118f, 0.16f), ToggleSfx);
        musicOff = OffMark(mb);
        sfxOff = OffMark(sb);
        RefreshAudioMarks();

        // Bars: green CONTINUE, orange RESTART, red MAIN MENU (words in the cream part)
        string[] words = { Loc.T("CONTINUE", "DEVAM ET"), Loc.T("RESTART", "YENİDEN BAŞLA"), Loc.T("MAIN MENU", "ANA MENÜ") };
        Color32[] cols = { new Color32(40, 110, 35, 255), new Color32(170, 105, 0, 255), new Color32(170, 30, 30, 255) };
        UnityEngine.Events.UnityAction[] acts = { Continue, PlayAgain, GoToMenu };
        float[] ys = { 0.494f, 0.348f, 0.203f };
        for (int i = 0; i < 3; i++)
        {
            RectTransform bar = HitBox(pauseBoard, "Bar" + i, new Vector2(0.496f, ys[i]), new Vector2(0.804f, 0.115f), acts[i]);
            TMP_Text t = PauseLabel(bar, "Label", new Vector2(0.597f, 0.5f), new Vector2(0.74f, 0.85f), 46, cols[i], style);
            t.text = words[i];
            t.fontSharedMaterial = t.font.material;
            bar.GetComponent<DifficultyOption>().label = t;
        }

        HitBox(pauseBoard, "Close", new Vector2(0.948f, 0.827f), new Vector2(0.1f, 0.13f), Continue);

    }

    void ToggleMusic() { GameAudio.MusicOn = !GameAudio.MusicOn; RefreshAudioMarks(); }
    void ToggleSfx() { GameAudio.SfxOn = !GameAudio.SfxOn; RefreshAudioMarks(); }

    void RefreshAudioMarks()
    {
        if (musicOff != null) musicOff.gameObject.SetActive(!GameAudio.MusicOn);
        if (sfxOff != null) sfxOff.gameObject.SetActive(!GameAudio.SfxOn);
    }

    // Dark cover + red slash shown over a switched-off sound button
    static Image OffMark(RectTransform button)
    {
        GameObject cover = new GameObject("Off", typeof(RectTransform), typeof(Image));
        RectTransform c = (RectTransform)cover.transform;
        c.SetParent(button, false);
        c.anchorMin = new Vector2(0.12f, 0.12f); c.anchorMax = new Vector2(0.88f, 0.88f);
        c.offsetMin = c.offsetMax = Vector2.zero;
        Image ci = cover.GetComponent<Image>();
        ci.color = new Color(0f, 0f, 0f, 0.45f);
        ci.raycastTarget = false;

        GameObject slash = new GameObject("Slash", typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform s = (RectTransform)slash.transform;
        s.SetParent(c, false);
        s.sizeDelta = new Vector2(100f, 11f);
        s.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image si = slash.GetComponent<Image>();
        si.color = new Color(0.92f, 0.12f, 0.12f, 1f);
        si.raycastTarget = false;
        Outline o = slash.GetComponent<Outline>();
        o.effectColor = new Color(0.15f, 0f, 0f, 0.9f);
        o.effectDistance = new Vector2(2f, -2f);
        return ci;
    }

    // Invisible clickable area (fires on press) whose word grows under the mouse
    static RectTransform HitBox(RectTransform parent, string name, Vector2 center, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(DifficultyOption));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = center - size * 0.5f; r.anchorMax = center + size * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(action);
        go.AddComponent<ClickOnPress>();
        return r;
    }

    static TMP_Text PauseLabel(RectTransform parent, string name, Vector2 center, Vector2 size, float fontSize, Color color, TMP_Text style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        if (size != Vector2.zero)
        {
            r.anchorMin = center - size * 0.5f; r.anchorMax = center + size * 0.5f;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = style.font;
        t.fontSharedMaterial = style.fontSharedMaterial;
        t.fontSize = fontSize;
        t.enableAutoSizing = true; t.fontSizeMin = fontSize * 0.6f; t.fontSizeMax = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(menuScene);
    }

    public void PlayAgain()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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
