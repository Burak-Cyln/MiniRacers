using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A present for every day. Coming back the next day moves on to the next one; missing a day starts again.
public static class DailyReward
{
    public static readonly int[] Coins = { 50, 75, 100, 125, 150, 200, 500 };

    public static string DayName(DateTime d) { return d.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

    static string Last { get { return PlayerPrefs.GetString("DailyLast", ""); } }
    static int LastDay { get { return PlayerPrefs.GetInt("DailyDay", -1); } }
    static string Today { get { return DayName(DateTime.Now); } }

    // Also false when the clock of the phone was turned back
    public static bool CanTake { get { return string.CompareOrdinal(Last, Today) < 0; } }

    // Which present is it today? 0..6
    public static int Day
    {
        get
        {
            if (!CanTake) return Mathf.Clamp(LastDay, 0, Coins.Length - 1);
            return Last == DayName(DateTime.Now.AddDays(-1)) ? (LastDay + 1) % Coins.Length : 0;
        }
    }

    public static int Take()
    {
        if (!CanTake) return 0;
        int day = Day;
        PlayerPrefs.SetInt("DailyDay", day);
        PlayerPrefs.SetString("DailyLast", Today);
        Garage.AddCoins(Coins[day]);   // also saves
        return Coins[day];
    }
}

// Calendar with seven presents: four on top, two and the big seventh one below
public class DailyWindow : MenuWindow
{
    class Card
    {
        public RectTransform root;
        public Image frame, picture, check, glow;
        public TMP_Text day, amount, take;
        public GameObject takeBar;
    }

    private readonly Card[] cards = new Card[7];

    protected override void Build()
    {
        const float gap = 16f;
        float w = (AreaW - 3f * gap) / 4f, h = (AreaH - gap) / 2f;
        for (int i = 0; i < 7; i++)
        {
            bool big = i == 6;
            int col = i % 4, row = i / 4;
            float cardW = big ? w * 2f + gap : w;
            float x = -AreaW * 0.5f + col * (w + gap) + cardW * 0.5f;
            Card c = new Card();
            c.root = UiKit.Rect("Day" + (i + 1), area, UiKit.Middle, new Vector2(x, (0.5f - row) * (h + gap)), new Vector2(cardW, h));
            c.frame = UiKit.Framed(c.root, Color.white, 6f);
            c.glow = UiKit.Picture("Glow", c.root, UiKit.Middle, new Vector2(0f, 6f), new Vector2(cardW - 14f, h - 30f), RaceManager.LoadPicture("ShopGlow"));
            c.glow.preserveAspect = false;
            c.day = UiKit.Label("Day", c.root, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(cardW - 24f, 42f), 32, Color.white, style);
            c.picture = UiKit.Picture("Coins", c.root, UiKit.Middle, new Vector2(0f, 14f), big ? new Vector2(230f, 153f) : new Vector2(174f, 116f),
                RaceManager.LoadPicture(i < 2 ? "Coins1" : i < 5 ? "Coins2" : "Coins3"));
            c.amount = UiKit.Label("Amount", c.root, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(cardW - 24f, 52f), 40, UiKit.Gold, style);
            RectTransform bar = UiKit.Rect("Take", c.root, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(210f, 66f));
            bar.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture("ShopGreen");
            c.takeBar = bar.gameObject;
            c.take = UiKit.Label("Label", bar, UiKit.Middle, new Vector2(0f, 2f), new Vector2(170f, 50f), 32, Color.white, style);
            c.check = UiKit.Picture("Check", c.root, UiKit.Middle, new Vector2(0f, 14f), Vector2.one * 104f, RaceManager.LoadPicture("ShopCheck"));
            int number = i;
            UiKit.MakeButton(c.root, () => Tap(number));
            cards[i] = c;
        }
    }

    protected override void Refresh()
    {
        title.text = Loc.T("DAILY REWARD", "GÜNLÜK ÖDÜL");
        hint.text = DailyReward.CanTake ? Loc.T("Come every day. If you miss a day, it starts again!", "Her gün gel. Bir gün kaçırırsan baştan başlar!")
                                        : Loc.T("Come back tomorrow for the next one!", "Yarın gel, sıradaki ödülü al!");
        int today = DailyReward.Day;
        bool can = DailyReward.CanTake;
        for (int i = 0; i < cards.Length; i++)
        {
            Card c = cards[i];
            bool taken = i < today || (i == today && !can);
            bool now = i == today && can;
            c.day.text = Loc.T("DAY " + (i + 1), (i + 1) + ". GÜN");
            c.amount.text = "+" + DailyReward.Coins[i];
            c.take.text = Loc.T("TAKE +", "AL +") + DailyReward.Coins[i];
            c.takeBar.SetActive(now);
            c.amount.gameObject.SetActive(!now);
            c.check.gameObject.SetActive(taken);
            c.frame.color = now ? (Color)UiKit.Gold : taken ? new Color(0.35f, 0.65f, 0.4f) : i == 6 ? new Color(0.75f, 0.45f, 1f) : new Color(0.45f, 0.6f, 0.85f);
            c.picture.color = taken ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            c.glow.color = now ? new Color(1f, 0.8f, 0.3f, 0.55f) : i == 6 && !taken ? new Color(0.75f, 0.45f, 1f, 0.45f) : new Color(0.4f, 0.6f, 1f, 0.18f);
        }
    }

    protected override void Update()
    {
        base.Update();
        for (int i = 0; i < cards.Length; i++)   // today's present breathes
            if (cards[i].takeBar.activeSelf) cards[i].root.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.015f);
    }

    void Tap(int i)
    {
        if (!DailyReward.CanTake || i != DailyReward.Day) return;
        DailyReward.Take();
        if (SoundBank.Get != null) MainMenu.Instance.PlaySound(SoundBank.Get.pickup);
        Refresh();
        StartCoroutine(Pop(cards[i].root));
    }
}
