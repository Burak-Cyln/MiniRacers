using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Three small tasks every day. The game reports what happens with Missions.Add("id").
public static class Missions
{
    public class Mission
    {
        public string id, en, tr;
        public int target, reward;
        public Mission(string id, int target, int reward, string en, string tr)
        { this.id = id; this.target = target; this.reward = reward; this.en = en; this.tr = tr; }
        public string Text { get { return Loc.T(en, tr); } }
    }

    public const int PerDay = 3;

    static readonly Mission[] Pool =
    {
        new Mission("race", 3, 60, "Finish 3 races", "3 yarış bitir"),
        new Mission("podium", 2, 80, "Finish in the first three 2 times", "2 kez ilk üçe gir"),
        new Mission("win", 1, 100, "Win a race", "Bir yarışı birinci bitir"),
        new Mission("power", 8, 50, "Use 8 powers", "8 kez güç kullan"),
        new Mission("boost", 3, 50, "Use the speed boost 3 times", "3 kez hızlanma kullan"),
        new Mission("box", 10, 50, "Collect 10 power boxes", "10 güç kutusu topla"),
        new Mission("pit", 2, 50, "Do the Pit Lap 2 times", "2 kez Pit Lap yap"),
        new Mission("lap", 8, 60, "Drive 8 laps", "8 tur at"),
        new Mission("clean", 1, 80, "Drive a lap without hitting anything", "Hiçbir yere çarpmadan bir tur at"),
        new Mission("night", 1, 60, "Finish a race at night", "Gece bir yarış bitir"),
        new Mission("hard", 1, 90, "Finish a race on Hard", "Zor modda bir yarış bitir"),
    };

    // The same three all day long, others tomorrow
    public static Mission[] Today()
    {
        string day = DailyReward.DayName(DateTime.Now);
        if (PlayerPrefs.GetString("MissionDay", "") != day)
        {
            PlayerPrefs.SetString("MissionDay", day);
            for (int i = 0; i < PerDay; i++)
            {
                PlayerPrefs.DeleteKey("MissionCount" + i);
                PlayerPrefs.DeleteKey("MissionTaken" + i);
            }
            today = null;
        }
        if (today != null) return today;

        System.Random random = new System.Random(int.Parse(day));
        Mission[] all = (Mission[])Pool.Clone();
        today = new Mission[PerDay];
        for (int i = 0; i < PerDay; i++)
        {
            int k = random.Next(i, all.Length);
            Mission m = all[k]; all[k] = all[i]; all[i] = m;
            today[i] = m;
        }
        return today;
    }
    private static Mission[] today;

    public static int Count(int i) { return Mathf.Min(PlayerPrefs.GetInt("MissionCount" + i, 0), Today()[i].target); }
    public static bool Done(int i) { return Count(i) >= Today()[i].target; }
    public static bool Taken(int i) { return PlayerPrefs.GetInt("MissionTaken" + i, 0) == 1; }

    public static bool SomethingToTake
    {
        get
        {
            Today();
            for (int i = 0; i < PerDay; i++) if (Done(i) && !Taken(i)) return true;
            return false;
        }
    }

    public static void Add(string id)
    {
        if (Tutorial.Active) return;
        Mission[] list = Today();
        for (int i = 0; i < PerDay; i++)
        {
            if (list[i].id != id || Done(i)) continue;
            PlayerPrefs.SetInt("MissionCount" + i, Count(i) + 1);
            PlayerPrefs.Save();
            if (Done(i)) Toast.Show(Loc.T("Mission done: ", "Görev tamam: ") + "<color=#FFD34D>" + list[i].Text + "</color>");
        }
    }

    public static bool Take(int i)
    {
        if (!Done(i) || Taken(i)) return false;
        PlayerPrefs.SetInt("MissionTaken" + i, 1);
        Garage.AddCoins(Today()[i].reward);   // also saves
        return true;
    }
}

public class MissionWindow : MenuWindow
{
    class Row
    {
        public RectTransform root, fill, button;
        public Image frame, buttonImage, check;
        public TMP_Text text, count, reward, label;
    }

    const float BarW = 560f;
    private readonly Row[] rows = new Row[Missions.PerDay];

    protected override void Build()
    {
        const float gap = 20f;
        float h = (AreaH - gap * (rows.Length - 1)) / rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            Row r = new Row();
            r.root = UiKit.Rect("Mission" + i, area, UiKit.Middle, new Vector2(0f, (1 - i) * (h + gap)), new Vector2(AreaW, h));
            r.frame = UiKit.Framed(r.root, Color.white, 6f);
            Vector2 left = new Vector2(0f, 0.5f);

            r.text = UiKit.Label("Text", r.root, left, new Vector2(40f + BarW * 0.5f, 34f), new Vector2(BarW, 60f), 36, Color.white, style);
            r.text.alignment = TextAlignmentOptions.Left;
            RectTransform bar = UiKit.Rect("Bar", r.root, left, new Vector2(40f + BarW * 0.5f, -32f), new Vector2(BarW, 46f));
            UiKit.Box(bar, "ShopTile", new Color32(14, 24, 50, 255));
            r.fill = UiKit.Rect("Fill", bar, left, Vector2.zero, new Vector2(BarW, 46f));
            r.fill.pivot = left;
            UiKit.Box(r.fill, "ShopTile", new Color32(70, 200, 90, 255));
            r.count = UiKit.Label("Count", bar, UiKit.Middle, Vector2.zero, new Vector2(BarW - 20f, 40f), 28, Color.white, style);

            UiKit.Picture("Coin", r.root, left, new Vector2(662f, 0f), Vector2.one * 62f, RaceManager.LoadPicture("Coin"));
            r.reward = UiKit.Label("Reward", r.root, left, new Vector2(742f, 0f), new Vector2(92f, 60f), 40, UiKit.Gold, style);
            r.reward.alignment = TextAlignmentOptions.Left;

            r.button = UiKit.Rect("Take", r.root, new Vector2(1f, 0.5f), new Vector2(-146f, 0f), new Vector2(230f, 84f));
            r.buttonImage = r.button.gameObject.AddComponent<Image>();
            int number = i;
            UiKit.MakeButton(r.button, () => Tap(number));
            r.label = UiKit.Label("Label", r.button, UiKit.Middle, new Vector2(0f, 2f), new Vector2(186f, 60f), 34, Color.white, style);
            rows[i] = r;
        }
    }

    protected override void Refresh()
    {
        title.text = Loc.T("MISSIONS", "GÖREVLER");
        Missions.Mission[] list = Missions.Today();
        for (int i = 0; i < rows.Length; i++)
        {
            Row r = rows[i];
            int n = Missions.Count(i);
            bool done = Missions.Done(i), taken = Missions.Taken(i);
            r.text.text = list[i].Text;
            r.count.text = n + " / " + list[i].target;
            r.fill.gameObject.SetActive(n > 0);
            r.fill.sizeDelta = new Vector2(Mathf.Max(46f, BarW * n / list[i].target), 46f);
            r.reward.text = "+" + list[i].reward;
            r.buttonImage.sprite = RaceManager.LoadPicture(done && !taken ? "ShopGreen" : "ShopGray");
            r.label.text = taken ? Loc.T("TAKEN", "ALINDI") : done ? Loc.T("TAKE", "AL") : Loc.T("NOT YET", "SÜRÜYOR");
            r.frame.color = taken ? new Color(0.35f, 0.65f, 0.4f) : done ? (Color)UiKit.Gold : new Color(0.45f, 0.6f, 0.85f);
        }
    }

    protected override void Update()
    {
        base.Update();
        TimeSpan left = DateTime.Today.AddDays(1) - DateTime.Now;
        hint.text = Loc.T("New missions in ", "Yeni görevlere kalan: ") + left.Hours + Loc.T(" h ", " sa ") + left.Minutes + Loc.T(" min", " dk");
    }

    void Tap(int i)
    {
        if (!Missions.Take(i)) return;
        if (SoundBank.Get != null) MainMenu.Instance.PlaySound(SoundBank.Get.pickup);
        Refresh();
        StartCoroutine(Pop(rows[i].root));
    }
}

// Short message that drops in at the top of the race screen
public class Toast : MonoBehaviour
{
    private static Toast last;
    private RectTransform rect;
    private float wait;

    public static void Show(string words)
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.centerText == null) return;
        RectTransform r = UiKit.Rect("Toast", rm.centerText.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, 200f), new Vector2(800f, 86f));
        UiKit.Framed(r, UiKit.Gold, 5f);
        UiKit.Picture("Check", r, new Vector2(0f, 0.5f), new Vector2(50f, 0f), Vector2.one * 58f, RaceManager.LoadPicture("ShopCheck"));
        TMP_Text t = UiKit.Label("Text", r, UiKit.Middle, new Vector2(34f, 0f), new Vector2(680f, 60f), 32, Color.white, rm.lapText);
        t.text = words;
        Toast toast = r.gameObject.AddComponent<Toast>();
        toast.rect = r;
        if (last != null) toast.wait = Mathf.Max(0f, last.wait + 3.4f - last.age);   // one after the other
        last = toast;
        if (SoundBank.Get != null && PowerManager.Instance != null) PowerManager.Instance.Play(SoundBank.Get.pickup, FindFirstObjectByType<PlayerCar>());
    }

    private float age;

    void Update()
    {
        if (wait > 0f) { wait -= Time.unscaledDeltaTime; return; }
        age += Time.unscaledDeltaTime;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.35f)) * Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((age - 3f) / 0.35f));
        rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(120f, -262f, k));
        if (age > 3.4f) Destroy(gameObject);
    }
}
