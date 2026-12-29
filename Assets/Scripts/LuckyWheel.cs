using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One free spin every day, a few more for a video. All prizes are coins.
public static class LuckyWheel
{
    public class Slice
    {
        public int coins, chance;
        public Slice(int coins, int chance) { this.coins = coins; this.chance = chance; }
    }

    // Clockwise. The first one is the golden slice at the top of Assets/Resources/Wheel.png.
    // The numbers on the wheel and the list of chances are made from this; the chances add up to 100
    public static readonly Slice[] Slices =
    {
        new Slice(500, 1), new Slice(25, 20), new Slice(100, 13), new Slice(40, 18),
        new Slice(200, 5), new Slice(50, 19), new Slice(75, 14), new Slice(30, 10),
    };

    public const int VideosPerDay = 3;

    static string Today { get { return DailyReward.DayName(DateTime.Now); } }

    // Also false when the clock of the phone was turned back
    public static bool Free { get { return string.CompareOrdinal(PlayerPrefs.GetString("WheelFree", ""), Today) < 0; } }

    public static int VideosLeft
    {
        get
        {
            int used = PlayerPrefs.GetString("WheelVideoDay", "") == Today ? PlayerPrefs.GetInt("WheelVideos", 0) : 0;
            return Mathf.Max(0, VideosPerDay - used);
        }
    }

    // Uses one spin and decides the prize. It is written down at once: closing the game in the middle loses nothing
    public static int Spin(bool video)
    {
        if (video)
        {
            int left = VideosLeft;
            PlayerPrefs.SetString("WheelVideoDay", Today);
            PlayerPrefs.SetInt("WheelVideos", VideosPerDay - left + 1);
        }
        else PlayerPrefs.SetString("WheelFree", Today);

        int all = 0;
        foreach (Slice s in Slices) all += s.chance;
        int luck = UnityEngine.Random.Range(0, all), slice = 0;
        while (luck >= Slices[slice].chance) { luck -= Slices[slice].chance; slice++; }
        PlayerPrefs.SetInt("WheelPrize", Slices[slice].coins);
        PlayerPrefs.Save();
        return slice;
    }

    // Pays the prize that is still waiting
    public static int Collect()
    {
        int coins = PlayerPrefs.GetInt("WheelPrize", 0);
        if (coins <= 0) return 0;
        PlayerPrefs.DeleteKey("WheelPrize");
        Garage.AddCoins(coins);   // also saves
        return coins;
    }
}

// Left: the wheel (a big racing tyre). Right: the chances and the button.
public class WheelWindow : MenuWindow
{
    const float Size = 560f;
    const float SpinTime = 4.6f;
    const int Turns = 6;

    private RectTransform wheel, pointer, rays, button, prize;
    private Image buttonImage, prizePicture;
    private TMP_Text buttonLabel, note, chances, prizeText, prizeTitle;
    private bool spinning;
    private float kick;             // the pointer is pushed aside by every slice

    protected override void Build()
    {
        Vector2 middle = new Vector2(-AreaW * 0.5f + Size * 0.5f - 6f, -4f);
        rays = UiKit.Picture("Rays", area, UiKit.Middle, middle, Vector2.one * (Size + 130f), RaceManager.LoadPicture("ShopRays")).rectTransform;
        rays.GetComponent<Image>().color = new Color(1f, 0.85f, 0.4f, 0.35f);
        wheel = UiKit.Picture("Wheel", area, UiKit.Middle, middle, Vector2.one * Size, RaceManager.LoadPicture("Wheel")).rectTransform;
        AddNumbers(wheel, Size, style);
        UiKit.Picture("Hub", area, UiKit.Middle, middle, Vector2.one * 118f, RaceManager.LoadPicture("Coin"));
        pointer = UiKit.Picture("Pointer", area, UiKit.Middle, middle + new Vector2(0f, Size * 0.5f + 8f), new Vector2(78f, 100f), RaceManager.LoadPicture("WheelPointer")).rectTransform;
        pointer.pivot = new Vector2(0.5f, 0.75f);

        // Right side: what can be won, how likely it is (also fair to know before watching a video), the button
        const float w = 446f;
        float x = AreaW * 0.5f - w * 0.5f;
        RectTransform list = UiKit.Rect("Chances", area, new Vector2(0.5f, 1f), new Vector2(x, -170f), new Vector2(w, 340f));
        UiKit.Framed(list, new Color(0.45f, 0.6f, 0.85f), 6f);
        chances = UiKit.Label("Title", list, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(w - 40f, 57f), 34, UiKit.Gold, style);
        LuckyWheel.Slice[] best = (LuckyWheel.Slice[])LuckyWheel.Slices.Clone();
        Array.Sort(best, (a, b) => b.coins.CompareTo(a.coins));
        for (int i = 0; i < best.Length; i++)
        {
            int row = i % 4;
            RectTransform r = UiKit.Rect("Prize" + i, list, new Vector2(0.5f, 1f), new Vector2(i < 4 ? -106f : 106f, -96f - row * 62f), new Vector2(200f, 54f));
            UiKit.Box(r, "ShopTile", i == 0 ? (Color)new Color32(150, 100, 20, 255) : (Color)UiKit.Row);
            UiKit.Picture("Coin", r, new Vector2(0f, 0.5f), new Vector2(30f, 0f), Vector2.one * 38f, RaceManager.LoadPicture("Coin"));
            TMP_Text c = UiKit.Label("Coins", r, new Vector2(0f, 0.5f), new Vector2(88f, 0f), new Vector2(72f, 50f), 30, Color.white, style);
            c.alignment = TextAlignmentOptions.Left;
            c.text = best[i].coins.ToString();
            TMP_Text p = UiKit.Label("Chance", r, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(66f, 42f), 25, new Color(0.75f, 0.85f, 1f), style);
            p.alignment = TextAlignmentOptions.Right;
            p.text = Loc.T(best[i].chance + "%", "%" + best[i].chance);
            percents[i] = p;
            sorted[i] = best[i];
        }

        button = UiKit.Rect("Spin", area, new Vector2(0.5f, 0f), new Vector2(x, 132f), new Vector2(400f, 126f));
        buttonImage = button.gameObject.AddComponent<Image>();
        UiKit.MakeButton(button, Tap);
        buttonLabel = UiKit.Label("Label", button, UiKit.Middle, new Vector2(0f, 3f), new Vector2(330f, 84f), 44, Color.white, style);
        note = UiKit.Label("Note", area, new Vector2(0.5f, 0f), new Vector2(x, 36f), new Vector2(w, 60f), 27, new Color(0.85f, 0.93f, 1f), style);

        BuildPrize(middle);
    }

    private readonly TMP_Text[] percents = new TMP_Text[8];
    private readonly LuckyWheel.Slice[] sorted = new LuckyWheel.Slice[8];

    // The numbers belong to the wheel and turn with it (also on the small wheel of the main menu)
    public static void AddNumbers(RectTransform wheel, float size, TMP_Text style)
    {
        for (int i = 0; i < LuckyWheel.Slices.Length; i++)
        {
            RectTransform arm = UiKit.Rect("Slice" + i, wheel, UiKit.Middle, Vector2.zero, Vector2.zero);
            arm.localRotation = Quaternion.Euler(0f, 0f, -45f * i);
            TMP_Text t = UiKit.Label("Coins", arm, UiKit.Middle, new Vector2(0f, size * 0.292f), new Vector2(size * 0.2f, size * 0.15f), size * (i == 0 ? 0.084f : 0.076f), i == 0 ? (Color)UiKit.Brown : Color.white, style, i != 0);
            t.text = LuckyWheel.Slices[i].coins.ToString();
            UiKit.Picture("Coin", arm, UiKit.Middle, new Vector2(0f, size * 0.202f), Vector2.one * size * 0.075f, RaceManager.LoadPicture("Coin"));
        }
    }

    // "+100" in front of the wheel when it has stopped
    void BuildPrize(Vector2 middle)
    {
        prize = UiKit.Rect("Won", area, UiKit.Middle, middle + new Vector2(0f, -8f), new Vector2(430f, 330f));
        UiKit.Framed(prize, UiKit.Gold, 8f);
        prizeTitle = UiKit.Label("Title", prize, new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(380f, 70f), 42, Color.white, style);
        prizePicture = UiKit.Picture("Coins", prize, UiKit.Middle, new Vector2(0f, 8f), new Vector2(246f, 164f), null);
        prizeText = UiKit.Label("Amount", prize, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(380f, 116f), 70, UiKit.Gold, style);
        UiKit.MakeButton(prize, () => prize.gameObject.SetActive(false));
        prize.gameObject.SetActive(false);
    }

    protected override void Refresh()
    {
        title.text = Loc.T("LUCKY WHEEL", "ŞANS ÇARKI");
        hint.text = "";
        chances.text = Loc.T("CHANCES", "KAZANMA ŞANSI");
        prizeTitle.text = Loc.T("YOU WON!", "KAZANDIN!");
        for (int i = 0; i < percents.Length; i++) percents[i].text = Loc.T(sorted[i].chance + "%", "%" + sorted[i].chance);

        bool free = LuckyWheel.Free;
        int videos = LuckyWheel.VideosLeft;
        buttonImage.sprite = RaceManager.LoadPicture(spinning ? "ShopGray" : free ? "ShopGreen" : videos > 0 ? "ShopOrange" : "ShopGray");
        buttonLabel.text = spinning ? Loc.T("GOOD LUCK!", "BOL ŞANS!") : free ? Loc.T("SPIN: FREE", "BEDAVA ÇEVİR") : videos > 0 ? Loc.T("WATCH VIDEO", "VİDEO İZLE") : Loc.T("TOMORROW", "YARIN GEL");
        ShowNote();
    }

    void ShowNote()
    {
        TimeSpan left = DateTime.Today.AddDays(1) - DateTime.Now;
        string time = left.Hours + Loc.T(" h ", " sa ") + left.Minutes + Loc.T(" min", " dk");
        int videos = LuckyWheel.VideosLeft;
        note.text = LuckyWheel.Free ? Loc.T("One free spin every day!", "Her gün bir çevirme bedava!")
            : (videos > 0 ? Loc.T("Spins left: ", "Kalan hak: ") + videos + "   " : "") + Loc.T("Free in ", "Bedava: ") + time;
    }

    protected override void Update()
    {
        if (!spinning) base.Update();       // ESC
        rays.Rotate(0f, 0f, -10f * Time.unscaledDeltaTime);
        kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 160f);
        pointer.localRotation = Quaternion.Euler(0f, 0f, kick);
        if (!spinning)
        {
            ShowNote();
            if (LuckyWheel.Free) button.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.02f);
        }
    }

    public override void Close()
    {
        if (!spinning) base.Close();
    }

    void OnDisable()
    {
        spinning = false;
        if (button != null) button.localScale = Vector3.one;
        LuckyWheel.Collect();               // closed in the middle: the prize is paid all the same
        if (prize != null) prize.gameObject.SetActive(false);
    }

    void Tap()
    {
        if (spinning) return;
        if (LuckyWheel.Free) { StartCoroutine(Spin(LuckyWheel.Spin(false))); return; }
        MainMenu.Instance.PlayClick();
        if (LuckyWheel.VideosLeft <= 0) return;
        Ads.ShowRewarded(watched => { if (watched && isActiveAndEnabled && !spinning) StartCoroutine(Spin(LuckyWheel.Spin(true))); });
    }

    IEnumerator Spin(int slice)
    {
        spinning = true;
        prize.gameObject.SetActive(false);
        button.localScale = Vector3.one;
        MainMenu.Instance.PlayClick();
        Refresh();

        // Clockwise, some whole turns, and it stops somewhere inside the slice
        float from = wheel.localEulerAngles.z;
        float stop = 45f * slice + UnityEngine.Random.Range(-15f, 15f);
        float way = Mathf.Repeat(from - stop, 360f) + 360f * Turns;
        float passed = Mathf.Floor((from + 22.5f) / 45f), heard = 0f;
        for (float t = 0f; t < SpinTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float k = t / SpinTime;
            float angle = from - way * (1f - Mathf.Pow(1f - k, 3.4f));
            wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
            float now = Mathf.Floor((angle + 22.5f) / 45f);
            if (now != passed)              // the next slice pushes the pointer: tick
            {
                passed = now;
                kick = Mathf.Lerp(26f, 14f, k);
                if (Time.unscaledTime - heard > 0.06f)      // it is very fast at first: not a tick for every slice
                {
                    heard = Time.unscaledTime;
                    MainMenu.Instance.PlayHover();
                    if (k > 0.45f) Haptics.Light();
                }
            }
            yield return null;
        }
        wheel.localRotation = Quaternion.Euler(0f, 0f, stop);
        yield return new WaitForSecondsRealtime(0.25f);

        int coins = LuckyWheel.Collect();
        spinning = false;
        Refresh();
        prizePicture.sprite = RaceManager.LoadPicture(coins >= 200 ? "Coins3" : coins >= 75 ? "Coins2" : "Coins1");
        prizeText.text = "+" + coins;
        prize.gameObject.SetActive(true);
        if (SoundBank.Get != null) MainMenu.Instance.PlaySound(coins >= 200 && SoundBank.Get.finish != null ? SoundBank.Get.finish : SoundBank.Get.pickup);
        Haptics.Medium();
        yield return Pop(prize);
        yield return new WaitForSecondsRealtime(2.6f);
        if (!spinning) prize.gameObject.SetActive(false);
    }
}
