using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Music and sound level, vibration, shaking, language, and on which side the phone buttons are
public class SettingsMenu : MenuWindow
{
    // Sliders: 0 = music, 1 = sound
    private readonly UiSlider[] sliders = new UiSlider[2];
    private readonly Image[] icons = new Image[2];
    private readonly TMP_Text[] soundNames = new TMP_Text[2], percents = new TMP_Text[2];
    // Switches: 0 = vibration, 1 = shaking, 2 = language
    private readonly Image[] pills = new Image[3];
    private readonly TMP_Text[] names = new TMP_Text[3], states = new TMP_Text[3];
    private readonly RectTransform[] cards = new RectTransform[2];
    private readonly Image[] frames = new Image[2], checks = new Image[2];
    private readonly TMP_Text[] sides = new TMP_Text[2];
    private TMP_Text question;

    static readonly Color FrameBlue = new Color(0.45f, 0.6f, 0.85f);

    protected override void Build()
    {
        const float gap = 16f, topH = 150f, midH = 112f;
        Vector2 left = new Vector2(0f, 0.5f), top = new Vector2(0.5f, 1f);
        MainMenu menu = MainMenu.Instance;

        // Music and sound
        float w = (AreaW - gap) / 2f;
        for (int i = 0; i < 2; i++)
        {
            int number = i;
            RectTransform r = UiKit.Rect("Sound" + i, area, top, new Vector2((i - 0.5f) * (w + gap), -topH * 0.5f), new Vector2(w, topH));
            UiKit.Framed(r, FrameBlue, 6f);
            Image from = i == 0 ? menu.musicIcon : menu.sfxIcon;
            RectTransform ir = UiKit.Rect("Icon", r, left, new Vector2(76f, 0f), Vector2.one * 108f);
            icons[i] = ir.gameObject.AddComponent<Image>();
            icons[i].sprite = from != null ? from.sprite : null;
            UiKit.MakeButton(ir, () => Mute(number));
            soundNames[i] = UiKit.Label("Name", r, left, new Vector2(248f, 32f), new Vector2(200f, 57f), 34, Color.white, style);
            soundNames[i].alignment = TextAlignmentOptions.Left;
            percents[i] = UiKit.Label("Percent", r, new Vector2(1f, 0.5f), new Vector2(-78f, 32f), new Vector2(110f, 57f), 34, UiKit.Gold, style);
            percents[i].alignment = TextAlignmentOptions.Right;
            sliders[i] = UiSlider.Create("Slider", r, left, new Vector2(318f, -28f), new Vector2(346f, 30f), i == 0 ? new Color32(70, 200, 90, 255) : new Color32(255, 170, 50, 255),
                v => Pull(number, v), () => LetGo(number));
        }

        // Switches
        w = (AreaW - 2f * gap) / 3f;
        string[] pictures = { "IconShake", "IconCrash", "IconGlobe" };
        for (int i = 0; i < 3; i++)
        {
            int number = i;
            RectTransform r = UiKit.Rect("Switch" + i, area, top, new Vector2((i - 1) * (w + gap), -topH - gap - midH * 0.5f), new Vector2(w, midH));
            UiKit.Framed(r, FrameBlue, 6f);
            UiKit.Picture("Icon", r, left, new Vector2(62f, 0f), Vector2.one * 84f, RaceManager.LoadPicture(pictures[i]));
            names[i] = UiKit.Label("Name", r, left, new Vector2(222f, 25f), new Vector2(214f, 47f), 28, Color.white, style);
            RectTransform pill = UiKit.Rect("State", r, left, new Vector2(222f, -21f), new Vector2(190f, 48f));
            pills[i] = UiKit.Box(pill, "ShopTile", Color.white);
            states[i] = UiKit.Label("Text", pill, UiKit.Middle, Vector2.zero, new Vector2(172f, 45f), 27, Color.white, style);
            UiKit.MakeButton(r, () => Switch(number));
        }

        // Phone buttons
        const float used = topH + gap + midH;
        question = UiKit.Label("Question", area, top, new Vector2(0f, -used - 32f), new Vector2(AreaW, 52f), 31, UiKit.Gold, style);
        float cardW = (AreaW - gap) / 2f, cardH = AreaH - used - 58f;
        for (int i = 0; i < 2; i++)
        {
            // 0 = as always (brake on the right), 1 = everything the other way round
            cards[i] = UiKit.Rect("Side" + i, area, new Vector2(0.5f, 0f), new Vector2((i == 0 ? 0.5f : -0.5f) * (cardW + gap), cardH * 0.5f), new Vector2(cardW, cardH));
            frames[i] = UiKit.Framed(cards[i], Color.white, 7f);
            UiKit.Picture("Phone", cards[i], left, new Vector2(192f, 0f), new Vector2(348f, cardH - 34f), RaceManager.LoadPicture(i == 0 ? "ButtonsRight" : "ButtonsLeft"));
            sides[i] = UiKit.Label("Name", cards[i], new Vector2(1f, 0.5f), new Vector2(-82f, 0f), new Vector2(136f, 57f), 34, Color.white, style);
            checks[i] = UiKit.Picture("Check", cards[i], new Vector2(1f, 1f), new Vector2(-82f, -44f), Vector2.one * 54f, RaceManager.LoadPicture("ShopCheck"));
            bool leftSide = i == 1;
            UiKit.MakeButton(cards[i], () => ChooseSide(leftSide));
        }
    }

    protected override void Refresh()
    {
        title.text = Loc.T("SETTINGS", "AYARLAR");
        hint.text = "";
        soundNames[0].text = Loc.T("MUSIC", "MÜZİK");
        soundNames[1].text = Loc.T("SOUND", "SES");
        ShowSound(0, GameAudio.MusicOn, GameAudio.MusicLevel);
        ShowSound(1, GameAudio.SfxOn, GameAudio.SfxLevel);

        names[0].text = Loc.T("VIBRATION", "TİTREŞİM");
        names[1].text = Loc.T("CRASH SHAKE", "SARSINTI");
        names[2].text = Loc.T("LANGUAGE", "DİL");
        ShowSwitch(0, Haptics.On);
        ShowSwitch(1, GameSettings.Shake);
        pills[2].color = new Color32(35, 110, 205, 255);
        states[2].text = Loc.TR ? "TÜRKÇE" : "ENGLISH";

        question.text = Loc.T("PHONE: WHERE ARE BRAKE, POWER AND REWIND?", "TELEFON: FREN, GÜÇ VE GERİ ALMA NEREDE OLSUN?");
        for (int i = 0; i < 2; i++)
        {
            bool on = GameSettings.ButtonsLeft == (i == 1);
            frames[i].color = on ? (Color)UiKit.Gold : FrameBlue;
            checks[i].gameObject.SetActive(on);
            sides[i].text = i == 0 ? Loc.T("RIGHT", "SAĞDA") : Loc.T("LEFT", "SOLDA");
            sides[i].color = on ? (Color)UiKit.Gold : Color.white;
        }
    }

    void ShowSound(int i, bool on, float level)
    {
        int n = on ? Mathf.RoundToInt(level * 100f) : 0;
        percents[i].text = on && n > 0 ? Loc.T(n + "%", "%" + n) : Loc.T("OFF", "KAPALI");
        icons[i].color = on ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.85f);
        MainMenu.OffMark(icons[i]).SetActive(!on);
        sliders[i].Show(level, on);
    }

    void ShowSwitch(int i, bool on)
    {
        pills[i].color = on ? new Color32(60, 165, 60, 255) : new Color32(170, 50, 55, 255);
        states[i].text = on ? Loc.T("ON", "AÇIK") : Loc.T("OFF", "KAPALI");
    }

    // ---- Tapping ----

    void Pull(int i, float level)
    {
        if (i == 0) GameAudio.MusicLevel = level; else GameAudio.SfxLevel = level;
        ShowSound(i, level > 0f, level);
        MainMenu.Instance.RefreshSound();
    }

    void LetGo(int i)
    {
        PlayerPrefs.Save();
        if (i == 1) MainMenu.Instance.PlayClick();   // so you hear how loud it is now
    }

    void Mute(int i)
    {
        if (i == 0) MainMenu.Instance.ToggleMusic(); else MainMenu.Instance.ToggleSfx();
        Refresh();
    }

    void Switch(int i)
    {
        MainMenu.Instance.PlayClick();
        if (i == 0) { Haptics.On = !Haptics.On; Haptics.Medium(); }
        else if (i == 1) GameSettings.Shake = !GameSettings.Shake;
        else Loc.Language = Loc.TR ? 0 : 1;
        Refresh();
    }

    void ChooseSide(bool left)
    {
        MainMenu.Instance.PlayClick();
        GameSettings.ButtonsLeft = left;
        Refresh();
        StartCoroutine(Pop(cards[left ? 1 : 0]));
    }
}
