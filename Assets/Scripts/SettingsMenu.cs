using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Music, sound, language, and on which side the phone buttons are
public class SettingsMenu : MenuWindow
{
    private readonly Image[] pills = new Image[3];
    private readonly TMP_Text[] names = new TMP_Text[3], states = new TMP_Text[3];
    private readonly RectTransform[] cards = new RectTransform[2];
    private readonly Image[] frames = new Image[2], checks = new Image[2];
    private readonly TMP_Text[] sides = new TMP_Text[2];
    private TMP_Text question;

    protected override void Build()
    {
        const float gap = 16f, topH = 168f;
        float w = (AreaW - 2f * gap) / 3f;
        MainMenu menu = MainMenu.Instance;
        for (int i = 0; i < 3; i++)
        {
            RectTransform r = UiKit.Rect("Switch" + i, area, new Vector2(0.5f, 1f), new Vector2((i - 1) * (w + gap), -topH * 0.5f), new Vector2(w, topH));
            UiKit.Framed(r, new Color(0.45f, 0.6f, 0.85f), 6f);
            Vector2 left = new Vector2(0f, 0.5f);
            if (i < 2)
            {
                Image icon = i == 0 ? menu.musicIcon : menu.sfxIcon;
                UiKit.Picture("Icon", r, left, new Vector2(84f, 0f), Vector2.one * 116f, icon != null ? icon.sprite : null);
            }
            else
            {
                RectTransform dot = UiKit.Rect("Icon", r, left, new Vector2(84f, 0f), Vector2.one * 96f);
                UiKit.Box(dot, "ShopTile", UiKit.Gold);
                UiKit.Label("Text", dot, UiKit.Middle, Vector2.zero, Vector2.one * 80f, 40, UiKit.Brown, style, false).text = "A";
            }
            names[i] = UiKit.Label("Name", r, left, new Vector2(238f, 34f), new Vector2(180f, 48f), 34, Color.white, style);
            RectTransform pill = UiKit.Rect("State", r, left, new Vector2(238f, -30f), new Vector2(176f, 62f));
            pills[i] = UiKit.Box(pill, "ShopTile", Color.white);
            states[i] = UiKit.Label("Text", pill, UiKit.Middle, Vector2.zero, new Vector2(156f, 48f), 30, Color.white, style);
            int number = i;
            UiKit.MakeButton(r, () => Switch(number));
        }

        question = UiKit.Label("Question", area, new Vector2(0.5f, 1f), new Vector2(0f, -topH - 36f), new Vector2(AreaW, 44f), 34, UiKit.Gold, style);
        float cardW = (AreaW - gap) / 2f, cardH = AreaH - topH - 64f;
        for (int i = 0; i < 2; i++)
        {
            // 0 = as always (brake on the right), 1 = everything the other way round
            cards[i] = UiKit.Rect("Side" + i, area, new Vector2(0.5f, 0f), new Vector2((i == 0 ? 0.5f : -0.5f) * (cardW + gap), cardH * 0.5f), new Vector2(cardW, cardH));
            frames[i] = UiKit.Framed(cards[i], Color.white, 7f);
            UiKit.Picture("Phone", cards[i], new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(470f, 212f), RaceManager.LoadPicture(i == 0 ? "ButtonsRight" : "ButtonsLeft"));
            sides[i] = UiKit.Label("Name", cards[i], new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(cardW - 40f, 50f), 34, Color.white, style);
            checks[i] = UiKit.Picture("Check", cards[i], Vector2.one, new Vector2(-26f, -26f), Vector2.one * 62f, RaceManager.LoadPicture("ShopCheck"));
            bool leftSide = i == 1;
            UiKit.MakeButton(cards[i], () => ChooseSide(leftSide));
        }
    }

    protected override void Refresh()
    {
        title.text = Loc.T("SETTINGS", "AYARLAR");
        hint.text = "";
        names[0].text = Loc.T("MUSIC", "MÜZİK");
        names[1].text = Loc.T("SOUND", "SES");
        names[2].text = Loc.T("LANGUAGE", "DİL");
        ShowSwitch(0, GameAudio.MusicOn);
        ShowSwitch(1, GameAudio.SfxOn);
        pills[2].color = new Color32(35, 110, 205, 255);
        states[2].text = Loc.TR ? "TÜRKÇE" : "ENGLISH";

        question.text = Loc.T("PHONE: WHERE ARE BRAKE, POWER AND REWIND?", "TELEFON: FREN, GÜÇ VE GERİ ALMA NEREDE OLSUN?");
        for (int i = 0; i < 2; i++)
        {
            bool on = GameSettings.ButtonsLeft == (i == 1);
            frames[i].color = on ? (Color)UiKit.Gold : new Color(0.45f, 0.6f, 0.85f);
            checks[i].gameObject.SetActive(on);
            sides[i].text = i == 0 ? Loc.T("RIGHT", "SAĞDA") : Loc.T("LEFT", "SOLDA");
            sides[i].color = on ? (Color)UiKit.Gold : Color.white;
        }
    }

    void ShowSwitch(int i, bool on)
    {
        pills[i].color = on ? new Color32(60, 165, 60, 255) : new Color32(170, 50, 55, 255);
        states[i].text = on ? Loc.T("ON", "AÇIK") : Loc.T("OFF", "KAPALI");
    }

    void Switch(int i)
    {
        if (i == 0) MainMenu.Instance.ToggleMusic();
        else if (i == 1) MainMenu.Instance.ToggleSfx();
        else { MainMenu.Instance.PlayClick(); Loc.Language = Loc.TR ? 0 : 1; }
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
