using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Teaches the game by doing: the player is alone on the track and gets one small task at a time.
// Runs by itself the first time PLAY is pressed; later from How to Play > TUTORIAL.
public class Tutorial : MonoBehaviour
{
    public static bool Active;      // set by the menu before the race scene is loaded
    public static bool RaceNext;    // the menu opens the difficulty window

    public static bool Done
    {
        get { return PlayerPrefs.GetInt("TutorialDone", 0) == 1; }
        private set { PlayerPrefs.SetInt("TutorialDone", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    private PlayerCar player;
    private TMP_Text style;
    private Canvas canvas;
    private RectTransform panel, okButton, marker;
    private CanvasGroup group;
    private TMP_Text text, count, okText;
    private Image check;
    private GameObject skipButton;
    private readonly RectTransform[] rings = new RectTransform[2];
    private RectTransform ringTarget;
    private Image dim;              // darker while a text is being read
    private bool frozen, ok, leaving;
    private Vector3 place;          // the marker points at this place on the track
    private bool lentRewind;
    private bool phone;

    const int Steps = 9;

    public static void Create(Transform canvas, PlayerCar player, TMP_Text style)
    {
        GameObject go = new GameObject("Tutorial", typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(canvas, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        Tutorial t = go.AddComponent<Tutorial>();
        t.player = player;
        t.style = style;
        t.canvas = canvas.GetComponentInParent<Canvas>().rootCanvas;
        t.Build();
        t.StartCoroutine(t.Lessons());
    }

    void OnDestroy()
    {
        if (lentRewind && RewindStock.Count > 0) RewindStock.Take();   // left without using the lent one
    }

    // ---------------- The lessons ----------------

    // Every lesson: the game stands still while the text is read, GOT IT, then the player does it.
    IEnumerator Lessons()
    {
        phone = MobileControls.Active;
        while (!RaceManager.Instance.Started) yield return null;
        yield return new WaitForSeconds(1.1f);      // until GO! has gone

        // 1 Gas
        yield return Explain(1, phone ? Loc.T("The gas is automatic: your car drives by itself. You only steer and brake!", "Gaz otomatik: araban kendi kendine gider. Sen sadece yön ver ve fren yap!")
                                      : Loc.T("Hold <color=#FFD34D>W</color> or <color=#FFD34D>↑</color> to drive.", "Gitmek için <color=#FFD34D>W</color> ya da <color=#FFD34D>↑</color> tuşuna basılı tut."), null);
        Task(phone ? Loc.T("Watch your car drive off", "Arabanın gidişini izle") : Loc.T("Hold W or ↑", "W ya da ↑ tuşuna basılı tut"));
        yield return Until(() => player.Speed > 8f, phone ? 1.2f : 0.4f);
        yield return Praise();

        // 2, 3 Steering
        yield return Explain(2, phone ? Loc.T("Hold the glowing <color=#FFD34D>LEFT ARROW</color> to turn left.", "Sola dönmek için parlayan <color=#FFD34D>SOL OKA</color> basılı tut.")
                                      : Loc.T("Hold <color=#FFD34D>A</color> or <color=#FFD34D>←</color> to turn left.", "Sola dönmek için <color=#FFD34D>A</color> ya da <color=#FFD34D>←</color> tuşuna basılı tut."), "Left");
        Task(Loc.T("Turn left", "Sola dön"));
        yield return Until(() => Steer < 0f, 0.35f);
        yield return Praise();
        yield return Explain(3, phone ? Loc.T("The <color=#FFD34D>RIGHT ARROW</color> turns right. Hold it for a sharp turn, tap it for a small one.", "<color=#FFD34D>SAĞ OK</color> sağa döndürür. Basılı tutarsan çok, dokunup bırakırsan az döner.")
                                      : Loc.T("<color=#FFD34D>D</color> or <color=#FFD34D>→</color> turns right. Hold it for a sharp turn, tap it for a small one.", "<color=#FFD34D>D</color> ya da <color=#FFD34D>→</color> sağa döndürür. Basılı tutarsan çok, dokunup bırakırsan az döner."), "Right");
        Task(Loc.T("Turn right", "Sağa dön"));
        yield return Until(() => Steer > 0f, 0.35f);
        yield return Praise();

        // 4 Brake and reverse
        yield return Explain(4, phone ? Loc.T("The <color=#FFD34D>RED PEDAL</color> is the brake. Keep holding it and the car drives BACKWARDS. That helps when you are stuck!", "<color=#FFD34D>KIRMIZI PEDAL</color> frendir. Basılı tutmaya devam edersen araba GERİ gider. Bir yere sıkışınca işe yarar!")
                                      : Loc.T("<color=#FFD34D>S</color> or <color=#FFD34D>↓</color> is the brake. Keep holding it and the car drives BACKWARDS. That helps when you are stuck!", "<color=#FFD34D>S</color> ya da <color=#FFD34D>↓</color> frendir. Basılı tutmaya devam edersen araba GERİ gider. Bir yere sıkışınca işe yarar!"), "Brake");
        Task(Loc.T("Hold the brake until the car drives backwards", "Araba geri gidene kadar frene basılı tut"));
        yield return Until(() => player.Speed < -2f, 0.4f);
        yield return Praise();

        // 5 Drive a bit
        yield return Explain(5, Loc.T("Stay on the grey road: the <color=#FFD34D>grass</color> makes you slow. The small map shows where you are.", "Gri yolda kal: <color=#FFD34D>çimen</color> seni yavaşlatır. Nerede olduğunu küçük haritadan görürsün."), null);
        Task(Loc.T("Follow the road through the corners", "Yolu takip et, virajları dön"));
        float from = player.Progress;
        yield return Until(() => player.Progress > from + 2.5f, 0f);
        yield return Praise();

        // 6 Power
        while (player.InPit) yield return null;
        player.HeldPower = PowerType.Lightning;
        yield return Explain(6, phone ? Loc.T("Boxes on the road give you a <color=#FFD34D>POWER</color>. It waits in the glowing circle. I gave you a speed boost!", "Yoldaki kutular sana <color=#FFD34D>GÜÇ</color> verir. Güç, parlayan dairede bekler. Sana hızlanma verdim!")
                                      : Loc.T("Boxes on the road give you a <color=#FFD34D>POWER</color>. It waits in the glowing circle, <color=#FFD34D>SPACE</color> uses it. I gave you a speed boost!", "Yoldaki kutular sana <color=#FFD34D>GÜÇ</color> verir. Güç, parlayan dairede bekler, <color=#FFD34D>BOŞLUK</color> ile kullanılır. Sana hızlanma verdim!"), "Power");
        Task(phone ? Loc.T("Tap the circle", "Daireye dokun") : Loc.T("Press SPACE", "BOŞLUK tuşuna bas"));
        yield return Until(() => player.HeldPower == PowerType.None, 0f);
        yield return Praise();

        // 7 Rewind: a used one is given back, so the lesson costs nothing
        if (!RewindManager.UsedThisRace)   // it works once per race: already tried it?
        {
            bool had = RewindStock.Count > 0;
            if (!had) { RewindStock.Add(); lentRewind = true; }
            yield return Explain(7, phone ? Loc.T("Did you crash? The purple button takes you <color=#FFD34D>3 SECONDS BACK</color> in time. It works once per race.", "Kaza mı yaptın? Mor buton zamanı <color=#FFD34D>3 SANİYE GERİ</color> alır. Her yarışta bir kez kullanılır.")
                                          : Loc.T("Did you crash? <color=#FFD34D>R</color> takes you <color=#FFD34D>3 SECONDS BACK</color> in time. It works once per race.", "Kaza mı yaptın? <color=#FFD34D>R</color> tuşu zamanı <color=#FFD34D>3 SANİYE GERİ</color> alır. Her yarışta bir kez kullanılır."), "RewindButton");
            Task(phone ? Loc.T("Tap the purple button", "Mor butona dokun") : Loc.T("Press R", "R tuşuna bas"));
            yield return Until(() => RewindManager.Busy || RewindManager.UsedThisRace, 0f);
            lentRewind = false;
            if (had) RewindStock.Add();
            ringTarget = null;
            while (RewindManager.Busy) yield return null;
            yield return Praise();
        }

        // 8 Pit Lap: the most important rule
        TrackCamera view = Camera.main != null ? Camera.main.GetComponent<TrackCamera>() : null;
        Transform pit = RaceManager.Instance.pitEntryTarget;
        foreach (RaceTrigger t in FindObjectsByType<RaceTrigger>(FindObjectsSortMode.None))
            if (t.kind == RaceTrigger.Kind.PitEntry) pit = t.transform;   // where the lane begins
        if (pit != null)
        {
            place = pit.position;
            marker.gameObject.SetActive(true);
            if (view != null) view.LookAt(place + new Vector3(0f, 0f, 14f));   // lower half of the screen, clear of the text
        }
        yield return Explain(8, Loc.T("Drive through the <color=#FFD34D>PIT IN</color> lane once in every race, but not on the last lap. If you forget it, you are disqualified!",
                                      "Her yarışta bir kez <color=#FFD34D>PIT IN</color> yoluna gir, ama son turda değil. Unutursan diskalifiye olursun!"), null, false);
        marker.gameObject.SetActive(false);
        if (view != null) view.LookAtCar();

        // 9 End
        skipButton.SetActive(false);
        yield return Explain(9, Loc.T("You are ready! Finish in the first three, win coins and buy new cars and exhausts.", "Hazırsın! İlk üçe gir, coin kazan, yeni arabalar ve egzozlar al."), null, true, Loc.T("LET'S RACE", "YARIŞALIM"));
        Leave(true);
    }

    // Stops the game and shows the text until the button is pressed
    IEnumerator Explain(int step, string words, string button, bool dark = true, string okWords = null)
    {
        frozen = true;
        dim.enabled = dark;
        text.text = words;
        count.text = step + "/" + Steps;
        text.alignment = TextAlignmentOptions.Left;
        text.fontSizeMax = 40f;
        Ring(button);
        StartCoroutine(PopIn());

        ok = false;
        okText.text = okWords ?? Loc.T("GOT IT", "ANLADIM");
        yield return new WaitForSecondsRealtime(0.5f);      // no accidental tap
        okButton.gameObject.SetActive(true);
        while (!ok) yield return null;
        okButton.gameObject.SetActive(false);
        dim.enabled = false;
        frozen = false;
        if (!RaceManager.Instance.IsPaused) Time.timeScale = 1f;
    }

    // What to do now, short and big
    void Task(string words)
    {
        text.text = "<color=#FFD34D>" + Loc.T("YOUR TURN: ", "SIRA SENDE: ") + "</color>" + words;
        text.fontSizeMax = 46f;
    }

    float Steer { get { return phone ? MobileControls.Turn : GameInput.Steer; } }

    // Waits until the task has been right for "hold" seconds in total
    IEnumerator Until(System.Func<bool> task, float hold)
    {
        float right = 0f;
        while (true)
        {
            if (Time.timeScale > 0f || RewindManager.Busy)
            {
                if (task())
                {
                    right += Time.deltaTime;
                    if (right >= hold) yield break;
                }
            }
            yield return null;
        }
    }

    IEnumerator Praise()
    {
        ringTarget = null;
        check.gameObject.SetActive(true);
        if (SoundBank.Get != null && PowerManager.Instance != null) PowerManager.Instance.Play(SoundBank.Get.pickup, player);
        for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.25f);
            check.rectTransform.localScale = Vector3.one * (k < 1f ? Mathf.Lerp(0.2f, 1.25f, k) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.25f) / 0.15f)));
            yield return null;
        }
        check.gameObject.SetActive(false);
    }

    // Which button glows
    void Ring(string button)
    {
        ringTarget = null;
        if (button == null) return;
        if (button == "Power")
        {
            if (PowerManager.Instance != null && PowerManager.Instance.itemIcon != null) ringTarget = (RectTransform)PowerManager.Instance.itemIcon.transform.parent;
            return;
        }
        GameObject go = phone || button == "RewindButton" ? GameObject.Find(button) : null;
        if (go != null) ringTarget = (RectTransform)go.transform;
    }

    void Leave(bool race)
    {
        if (leaving) return;
        leaving = true;
        Done = true;
        Active = false;
        RaceNext = race;
        RaceManager.Instance.GoToMenu();
    }

    // ---------------- Every frame ----------------

    void LateUpdate()
    {
        if (leaving) return;
        bool paused = RaceManager.Instance != null && RaceManager.Instance.IsPaused;
        group.alpha = paused || text.text == "" ? 0f : 1f;
        group.blocksRaycasts = group.alpha > 0f;
        if (frozen && !paused && !RewindManager.Busy) Time.timeScale = 0f;

        // Pulsing ring around the button that is needed now
        RectTransform target = ringTarget;
        bool on = target != null && target.gameObject.activeInHierarchy;
        for (int i = 0; i < rings.Length; i++)
        {
            rings[i].gameObject.SetActive(on);
            if (!on) continue;
            float k = Mathf.Repeat(Time.unscaledTime * 0.9f + i * 0.5f, 1f);
            Vector3 middle = target.TransformPoint(target.rect.center);
            rings[i].position = middle;
            rings[i].sizeDelta = Vector2.one * Mathf.Max(target.rect.width, target.rect.height) * Mathf.Lerp(1.0f, 1.5f, k);
            rings[i].GetComponent<Image>().color = new Color(1f, 0.9f, 0.3f, 1f - k);
        }

        // Jumping arrow above the pit entrance
        if (marker.gameObject.activeSelf && Camera.main != null)
        {
            Vector3 screen = Camera.main.WorldToScreenPoint(place);
            marker.position = new Vector3(screen.x, screen.y, 0f);
            marker.anchoredPosition += new Vector2(0f, 80f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 36f);
        }
    }

    IEnumerator PopIn()
    {
        for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.22f;
            panel.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0.8f, 1.05f, k / 0.7f) : Mathf.Lerp(1.05f, 1f, (k - 0.7f) / 0.3f));
            yield return null;
        }
        panel.localScale = Vector3.one;
    }

    // ---------------- Building ----------------

    void Build()
    {
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            GameInput.AddModule(new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem)));
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        RectTransform d = Rect("Dim", transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        d.anchorMin = Vector2.zero; d.anchorMax = Vector2.one;
        d.offsetMin = d.offsetMax = Vector2.zero;
        dim = d.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0.02f, 0.08f, 0.5f);
        dim.raycastTarget = false;
        dim.enabled = false;

        for (int i = 0; i < rings.Length; i++) rings[i] = Picture("Ring" + i, transform, "TutorialRing", Vector2.zero, Vector2.one * 200f).rectTransform;
        marker = Picture("Marker", transform, "MobileArrow", Vector2.zero, Vector2.one * 110f).rectTransform;
        marker.localRotation = Quaternion.Euler(0f, 0f, -90f);
        marker.gameObject.SetActive(false);

        // Text panel: top middle, just under the lap panel and the clock
        panel = Rect("Panel", transform, new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(1040f, 210f));
        Image pi = panel.gameObject.AddComponent<Image>();
        pi.sprite = RaceManager.LoadPicture("TutorialPanel");
        pi.raycastTarget = false;
        text = Label("Text", panel, new Vector2(0.5f, 0.5f), new Vector2(-50f, 0f), new Vector2(790f, 146f), 40, TextAlignmentOptions.Left);
        text.textWrappingMode = TextWrappingModes.Normal;
        count = Label("Count", panel, new Vector2(1f, 0.5f), new Vector2(-104f, 38f), new Vector2(120f, 44f), 32, TextAlignmentOptions.Center);
        count.color = new Color32(255, 211, 77, 255);
        check = Picture("Check", panel, "ShopCheck", new Vector2(0f, -175f), Vector2.one * 110f);
        check.gameObject.SetActive(false);

        TMP_Text skip;
        skipButton = MakeButton("Skip", panel, new Vector2(1f, 0.5f), new Vector2(-104f, -28f), new Vector2(136f, 64f), "ShopGray", 28, out skip, () => Leave(false)).gameObject;
        skip.text = Loc.T("SKIP", "ATLA");
        okButton = MakeButton("Ok", panel, new Vector2(0.5f, 0f), new Vector2(0f, -70f), new Vector2(350f, 112f), "ShopGreen", 42, out okText, () => ok = true);
        okButton.gameObject.SetActive(false);
    }

    RectTransform MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string picture, float letters, out TMP_Text label, UnityEngine.Events.UnityAction action)
    {
        RectTransform r = Rect(name, parent, anchor, pos, size);
        r.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture(picture);
        Button b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(action);
        r.gameObject.AddComponent<ClickOnPress>();
        label = Label("Label", r, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(size.x - 34f, size.y - 18f), letters, TextAlignmentOptions.Center);
        return r;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static Image Picture(string name, Transform parent, string picture, Vector2 pos, Vector2 size)
    {
        Image img = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, size).gameObject.AddComponent<Image>();
        img.sprite = RaceManager.LoadPicture(picture);
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float letters, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (style != null) { t.font = style.font; t.fontSharedMaterial = style.fontSharedMaterial; }
        t.enableAutoSizing = true;
        t.fontSizeMin = letters * 0.5f;
        t.fontSizeMax = letters;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
