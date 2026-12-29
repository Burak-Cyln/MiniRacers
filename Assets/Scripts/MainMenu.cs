using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu: buttons slide in after the logo lands, then float gently.
// Left: coins, daily reward, missions, lucky wheel. Right: settings and sound, a card with new cars and exhausts.
public class MainMenu : MonoBehaviour
{
    public static MainMenu Instance { get; private set; }

    public IntroScreen intro;
    public RectTransform[] buttons;      // slide in from the right, in this order
    public RectTransform toggles;        // music / effects group, slides in from the top
    public TMP_Text musicLabel;
    public TMP_Text sfxLabel;
    public Image musicIcon;
    public DifficultyMenu difficulty;
    public Image sfxIcon;
    public GameObject howToPanel;
    public RectTransform howToBoard;
    [Tooltip("Scene of the tutorial")] public string gameScene = "GameScreen";
    [Tooltip("Seconds after the menu opens before the buttons slide in")]
    public float buttonsDelay = 0.3f;

    [Header("Sounds (optional)")]
    public AudioClip hoverSound;
    public AudioClip clickSound;

    private Vector2[] home;
    private Vector2 togglesHome;
    private float shownAt = -1f;
    private float panelAt;
    private AudioSource source;
    private bool leaving;
    private ShopMenu shop;
    private TrackMenu tracks;
    private DailyWindow daily;
    private MissionWindow missions;
    private SettingsMenu settings;
    private WheelWindow wheel;

    // These are in the scene and can be moved there. If something is missing, Tools > Menu > Rebuild Menu Buttons makes it again
    [Header("Side buttons")]
    [SerializeField] private RectTransform shopButton;
    [SerializeField] private RectTransform tutorialButton, dailyButton, missionButton, wheelButton, gearButton;
    [SerializeField] private NewsCard news;
    private GameObject dailyDot, missionDot, wheelDot;
    private TMP_Text dailyName, missionName, wheelName;
    private Image wheelPlate;
    private RectTransform wheelPicture;

    private float nextLook;
    private static bool offered;       // the daily reward opens by itself once
    private Canvas canvas;

    void Awake()
    {
        Instance = this;
        Tutorial.Active = false;
        BuildButtons();
        AddWindows();
        Connect();
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = toggles.GetComponentInParent<Canvas>();
        canvas = canvas.rootCanvas;
        Transform language = canvas.transform.Find("LanguageSwitch");
        if (language != null) language.gameObject.AddComponent<KeepOffNotch>();
        if (MobileControls.IsPhone) PhoneHelp();
        ClickOnPress.ApplyToAll();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;   // the last click is still heard when the loading screen comes
        if (SoundBank.Get != null)
        {
            hoverSound = SoundBank.Pick(hoverSound, SoundBank.Get.hover);
            clickSound = SoundBank.Pick(clickSound, SoundBank.Get.click);
        }

        home = new Vector2[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            home[i] = buttons[i].anchoredPosition;
            buttons[i].anchoredPosition = home[i] + new Vector2(4000f, 0f);   // far outside every screen
        }
        togglesHome = toggles.anchoredPosition;
        toggles.anchoredPosition = togglesHome + new Vector2(0f, 300f);
        howToPanel.SetActive(false);
        Calm(musicIcon);
        Calm(sfxIcon);
        Refresh();
    }

    void Start()
    {
        // In Start, not Awake: the texts set themselves up in their own Awake, which may run after ours
        foreach (RectTransform b in buttons)
        {
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            if (label == null || !label.isActiveAndEnabled) continue;
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(15, 30, 80, 255);
        }

        if (Tutorial.RaceNext) { Tutorial.RaceNext = false; StartCoroutine(OfferRace()); }
        else if (Tutorial.Done && !offered && DailyReward.CanTake) StartCoroutine(OfferReward());
    }

    // Makes what is not in the scene yet (also used by the editor tool)
    public void BuildButtons()
    {
        if (tutorialButton == null) AddTutorialButton();     // first: it is a copy of PLAY without its icon
        if (shopButton == null) AddShopButton();
        AddIcons(shopButton.GetComponentInChildren<TMP_Text>(true));
    }

    // Left, under the coins and together just as wide: daily reward and missions, and the lucky wheel in the middle below them.
    // Right, beside the sound buttons and just as big: settings.
    void AddIcons(TMP_Text style)
    {
        Transform canvasRoot = howToPanel.transform.parent;
        if (canvasRoot.Find("CoinChip") == null) ShopMenu.MakeChip(canvasRoot, style).SetSiblingIndex(howToPanel.transform.GetSiblingIndex());
        for (int i = 0; i < 2; i++)
        {
            if ((i == 0 ? dailyButton : missionButton) != null) continue;
            RectTransform r = UiKit.Rect(i == 0 ? "DailyButton" : "MissionButton", canvasRoot, new Vector2(0f, 1f), new Vector2(30f + 61f + i * 138f, -116f - 61f), Vector2.one * 122f);
            r.SetSiblingIndex(howToPanel.transform.GetSiblingIndex());
            Image img = r.gameObject.AddComponent<Image>();
            img.sprite = RaceManager.LoadPicture(i == 0 ? "IconGift" : "IconTasks");
            r.gameObject.AddComponent<KeepOffNotch>();
            RectTransform plate = UiKit.Rect("Plate", r, new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(124f, 38f));
            UiKit.Box(plate, "ShopTile", UiKit.Navy);
            UiKit.Label("Name", plate, UiKit.Middle, new Vector2(0f, 1f), new Vector2(112f, 40f), 23, Color.white, style).text = i == 0 ? Loc.T("REWARD", "ÖDÜL") : Loc.T("MISSIONS", "GÖREVLER");
            Image dot = UiKit.Picture("Dot", r, Vector2.one, new Vector2(-14f, -14f), Vector2.one * 46f, RaceManager.LoadPicture("Badge"));
            UiKit.Label("Text", dot.transform, UiKit.Middle, Vector2.zero, Vector2.one * 40f, 32, Color.white, style).text = "!";
            if (i == 0) dailyButton = r; else missionButton = r;
        }

        // A small lucky wheel that keeps turning
        const float size = 176f;
        if (wheelButton == null)
        {
            RectTransform w = UiKit.Rect("WheelButton", canvasRoot, new Vector2(0f, 1f), new Vector2(30f + 130f, -292f - size * 0.5f), Vector2.one * size);
            w.SetSiblingIndex(howToPanel.transform.GetSiblingIndex());
            w.gameObject.AddComponent<KeepOffNotch>();
            UiKit.Picture("Wheel", w, UiKit.Middle, Vector2.zero, Vector2.one * size, RaceManager.LoadPicture("Wheel"));
            UiKit.Picture("Hub", w, UiKit.Middle, Vector2.zero, Vector2.one * 46f, RaceManager.LoadPicture("Coin"));
            UiKit.Picture("Pointer", w, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(32f, 41f), RaceManager.LoadPicture("WheelPointer"));
            RectTransform wp = UiKit.Rect("Plate", w, new Vector2(0.5f, 0f), new Vector2(0f, -12f), new Vector2(150f, 42f));
            UiKit.Box(wp, "ShopTile", UiKit.Navy);
            UiKit.Label("Name", wp, UiKit.Middle, new Vector2(0f, 1f), new Vector2(138f, 46f), 27, Color.white, style).text = Loc.T("WHEEL", "ÇARK");
            Image wd = UiKit.Picture("Dot", w, Vector2.one, new Vector2(-20f, -20f), Vector2.one * 46f, RaceManager.LoadPicture("Badge"));
            UiKit.Label("Text", wd.transform, UiKit.Middle, Vector2.zero, Vector2.one * 40f, 32, Color.white, style).text = "!";
            wheelButton = w;
        }

        if (news == null) news = NewsCard.Create(howToPanel.transform, style);
        if (gearButton == null)
        {
            gearButton = UiKit.Rect("SettingsButton", toggles, new Vector2(0f, 0.5f), new Vector2(-54f, 0f), Vector2.one * 115f);
            gearButton.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture("IconGear");
        }
    }

    // What every button does
    void Connect()
    {
        UiKit.MakeButton(tutorialButton, StartTutorial);
        UiKit.MakeButton(shopButton, shop.Open);
        UiKit.MakeButton(dailyButton, daily.Open);
        UiKit.MakeButton(missionButton, missions.Open);
        UiKit.MakeButton(wheelButton, wheel.Open);
        UiKit.MakeButton(gearButton, settings.Open);
        news.Connect(shop);

        dailyDot = dailyButton.Find("Dot").gameObject;
        missionDot = missionButton.Find("Dot").gameObject;
        wheelDot = wheelButton.Find("Dot").gameObject;
        dailyName = dailyButton.Find("Plate/Name").GetComponent<TMP_Text>();
        missionName = missionButton.Find("Plate/Name").GetComponent<TMP_Text>();
        wheelName = wheelButton.Find("Plate/Name").GetComponent<TMP_Text>();
        wheelPlate = wheelButton.Find("Plate").GetComponent<Image>();
        wheelPicture = (RectTransform)wheelButton.Find("Wheel");

        if (MobileControls.IsPhone)          // phones have their own way to leave a game
            foreach (RectTransform b in buttons) if (b.name.StartsWith("QUIT")) b.gameObject.SetActive(false);
    }

    // Red dots: something is waiting
    void LookForPresents()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.4f;
        dailyDot.SetActive(DailyReward.CanTake);
        missionDot.SetActive(Missions.SomethingToTake);
        bool free = LuckyWheel.Free;
        wheelDot.SetActive(free);
        wheelPlate.color = free ? new Color32(46, 150, 52, 255) : UiKit.Navy;
        wheelName.text = free ? Loc.T("FREE SPIN", "BEDAVA") : Loc.T("WHEEL", "ÇARK");
        dailyName.text = Loc.T("REWARD", "ÖDÜL");
        missionName.text = Loc.T("MISSIONS", "GÖREVLER");
    }

    bool WindowOpen
    {
        get
        {
            return shop.gameObject.activeSelf || tracks.gameObject.activeSelf || daily.gameObject.activeSelf || missions.gameObject.activeSelf || settings.gameObject.activeSelf || wheel.gameObject.activeSelf
                || howToPanel.activeSelf || (difficulty != null && difficulty.gameObject.activeSelf);
        }
    }

    // Once after starting the game: today's reward
    System.Collections.IEnumerator OfferReward()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        if (leaving || WindowOpen || !DailyReward.CanTake) yield break;
        offered = true;
        daily.Open();
    }

    // TUTORIAL button on the right of the How to Play board
    void AddTutorialButton()
    {
        RectTransform b = Instantiate(buttons[0], howToBoard);
        b.name = "TutorialButton";
        b.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();   // drop the copied PLAY action
        LocText words = b.GetComponentInChildren<LocText>(true);   // true: the board is still hidden now
        if (words != null) Words(words, "TUTORIAL", "ÖĞRETİCİ");
        b.anchorMin = b.anchorMax = new Vector2(1f, 0.5f);
        Style(b, "ShopGreen", new Vector2(142f, 0f), new Vector2(290f, 92f), 42f);
        tutorialButton = b;
    }

    // After the tutorial: straight to the tracks
    System.Collections.IEnumerator OfferRace()
    {
        yield return new WaitForSecondsRealtime(1.3f);
        if (!leaving && !WindowOpen) tracks.Open();
    }

    void Update()
    {
        LookForPresents();
        shop.CountCoins();
        wheelPicture.Rotate(0f, 0f, -14f * Time.unscaledDeltaTime);

        // Buttons come in right after the screen fades in
        if (shownAt < 0f && Time.timeSinceLevelLoad > buttonsDelay) shownAt = Time.time;

        if (shownAt >= 0f)
        {
            // Just outside the right edge, on any screen width
            float outside = ((RectTransform)canvas.transform).rect.width * 0.5f + 300f;
            for (int i = 0; i < buttons.Length; i++)
            {
                float t = (Time.time - shownAt - i * 0.12f) / 0.5f;
                float k = BackOut(Mathf.Clamp01(t));
                float bob = t > 1f ? Mathf.Sin(Time.time * 1.6f + i * 0.9f) * 4f : 0f;
                buttons[i].anchoredPosition = home[i] + new Vector2(outside * (1f - k), bob);
            }
            float tt = Mathf.Clamp01((Time.time - shownAt - 0.3f) / 0.5f);
            toggles.anchoredPosition = togglesHome + KeepOffNotch.Offset(toggles, canvas) + new Vector2(0f, 300f * (1f - BackOut(tt)));
        }

        // How to Play board pops in
        if (howToPanel.activeSelf)
        {
            float p = Mathf.Clamp01((Time.unscaledTime - panelAt) / 0.3f);
            howToBoard.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, BackOut(p));
            if (GameInput.BackDown) CloseHowTo();
        }
    }

    // How to Play talks about touch buttons instead of keys on a phone
    void PhoneHelp()
    {
        const string g = "<color=#FFD34D>", e = "</color>";
        foreach (LocText t in howToPanel.GetComponentsInChildren<LocText>(true))
        {
            switch (t.transform.parent.name + "/" + t.name)
            {
                case "Key0/Text": Words(t, g + "GAS" + e + " = AUTOMATIC", g + "GAZ" + e + " = OTOMATİK"); break;
                case "Key1/Text": Words(t, g + "RED PEDAL" + e + " = BRAKE / REVERSE", g + "KIRMIZI PEDAL" + e + " = FREN / GERİ"); break;
                case "Key2/Text": Words(t, g + "← →" + e + " = STEER", g + "← →" + e + " = DİREKSİYON"); break;
                case "Key3/Text": Words(t, g + "CIRCLE" + e + " = POWER", g + "DAİRE" + e + " = GÜÇ"); break;
                case "Key4/Text": Words(t, g + "TOP RIGHT" + e + " = PAUSE", g + "SAĞ ÜST" + e + " = DURAKLAT"); break;
                case "Page3_Powers/Intro":
                    Words(t, "Drive through the " + g + "?" + e + " boxes to get a random power.\nTap the " + g + "power circle" + e + " above the brake to use it.",
                             "Rastgele bir güç almak için " + g + "?" + e + " kutularından geç.\nKullanmak için frenin üstündeki " + g + "güç dairesine" + e + " dokun.");
                    break;
                case "Page2_Screen/Note6":
                    Words(t, g + "<size=115%>POWER</size>" + e + "\nAbove the brake. Tap it to use your power.",
                             g + "<size=115%>GÜÇ</size>" + e + "\nFrenin üstünde. Kullanmak için dokun.");
                    break;
            }
        }
    }

    static void Words(LocText t, string en, string tr) { t.en = en; t.tr = tr; t.Apply(); }

    // SHOP button: a copy of PLAY, second in the list
    void AddShopButton()
    {
        RectTransform play = buttons[0];
        RectTransform b = Instantiate(play, play.parent);
        b.name = "SHOPButton";
        b.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();

        TMP_Text label = b.GetComponentInChildren<TMP_Text>();
        LocText words = label.GetComponent<LocText>();
        if (words == null) words = label.gameObject.AddComponent<LocText>();
        words.en = "SHOP";
        words.tr = "MAĞAZA";
        words.Apply();

        System.Collections.Generic.List<RectTransform> list = new System.Collections.Generic.List<RectTransform>(buttons);
        list.Insert(1, b);
        buttons = list.ToArray();
        shopButton = b;
        Arrange();
    }

    // The windows are made by code when the game starts
    void AddWindows()
    {
        TMP_Text label = shopButton.GetComponentInChildren<TMP_Text>(true);
        Sprite board = RaceManager.LoadPicture("WindowBoard");
        Transform fade = intro != null && intro.fade != null ? intro.fade.transform : null;
        shop = ShopMenu.Create(howToPanel.transform.parent, fade, board, label);
        tracks = MenuWindow.Create<TrackMenu>(shop.transform, board, label);
        daily = MenuWindow.Create<DailyWindow>(shop.transform, board, label);
        missions = MenuWindow.Create<MissionWindow>(shop.transform, board, label);
        settings = MenuWindow.Create<SettingsMenu>(shop.transform, board, label);
        wheel = MenuWindow.Create<WheelWindow>(shop.transform, board, label);
        UiKit.CloseButton(howToBoard, CloseHowTo);
    }

    // Big green PLAY, under it SHOP and HOW TO PLAY side by side, exactly as wide as PLAY together.
    // QUIT is small in the bottom left corner, level with the language switch.
    // The sizes keep the proportions of the pictures, so the golden corners stay round.
    void Arrange()
    {
        const float width = 640f, playH = width * 255f / 930f, gap = 16f, top = 66f;
        const float half = (width - gap) * 0.5f, smallH = half * 183f / 455f;
        float rowY = top - playH - gap - smallH * 0.5f;
        foreach (RectTransform b in buttons)
        {
            if (b.name.StartsWith("PLAY")) Style(b, "MenuPlay", new Vector2(0f, top - playH * 0.5f), new Vector2(width, playH), 92f, "IconPlay", 100f, 22f);
            else if (b.name.StartsWith("SHOP")) Style(b, "MenuOrange", new Vector2(-(half + gap) * 0.5f, rowY), new Vector2(half, smallH), 44f, "IconShop", 70f, 8f);
            else if (b.name.StartsWith("HOW"))
            {
                // Two short lines are easier to read than one small one
                LocText words = b.GetComponentInChildren<LocText>();
                if (words != null) Words(words, "HOW TO\nPLAY", "NASIL\nOYNANIR");
                Style(b, "MenuSmall", new Vector2((half + gap) * 0.5f, rowY), new Vector2(half, smallH), 36f, "IconHelp", 70f, 10f);
                TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.lineSpacing = -52f;     // this font has very high lines
            }
            else if (b.name.StartsWith("QUIT"))
            {
                b.anchorMin = b.anchorMax = Vector2.zero;
                Style(b, "MenuRed", new Vector2(30f + 110f, 30f + 38f), new Vector2(220f, 76f), 36f, "IconQuit", 44f, 8f);
            }
        }

        // The sound buttons end exactly above the right edge of the language switch
        if (sfxIcon != null) toggles.anchoredPosition += new Vector2(7f, 0f);
    }

    // picture = background (see UiKit.Paint), icon = small picture in front of the words
    static void Style(RectTransform b, string picture, Vector2 pos, Vector2 size, float letters, string icon = null, float iconSize = 0f, float gap = 0f)
    {
        b.anchoredPosition = pos;
        b.sizeDelta = size;
        b.GetComponent<Image>().preserveAspect = false;
        UiKit.Paint(b, picture);
        TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = letters;

        // The words stay between the golden corners and leave room for the icon
        float side = size.y * 0.24f;
        label.margin = Vector4.zero;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(side + iconSize + gap, 8f);
        label.rectTransform.offsetMax = new Vector2(-side, -4f);
        if (icon != null) IconBeside.Add(b, UiKit.Picture("Icon", b, UiKit.Middle, new Vector2(0f, 2f), Vector2.one * iconSize, RaceManager.LoadPicture(icon)).rectTransform, label, gap);
    }

    // Red slash over a switched-off sound icon (made in code, no picture needed)
    public static GameObject OffMark(Image icon)
    {
        Transform t = icon.transform.Find("OffMark");
        if (t != null) return t.gameObject;

        GameObject go = new GameObject("OffMark", typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(icon.transform, false);
        float w = Mathf.Max(icon.rectTransform.rect.width, 60f);
        r.sizeDelta = new Vector2(w * 1.05f, w * 0.12f);
        r.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image img = go.GetComponent<Image>();
        img.color = new Color(0.92f, 0.12f, 0.12f, 1f);
        img.raycastTarget = false;
        Outline o = go.GetComponent<Outline>();
        o.effectColor = new Color(0.15f, 0f, 0f, 0.9f);
        o.effectDistance = new Vector2(3f, -3f);
        return go;
    }

    // Sound switches stay still: no grow / wiggle on hover
    static void Calm(Image icon)
    {
        if (icon == null) return;
        MenuButton mb = icon.GetComponent<MenuButton>();
        if (mb != null) mb.enabled = false;
        icon.transform.localScale = Vector3.one;
        Button b = icon.GetComponent<Button>();
        if (b != null) b.transition = Selectable.Transition.None;
    }

    // ---- Button actions ----

    public void Play()
    {
        // The very first time: the tutorial
        if (!Tutorial.Done) { StartTutorial(); return; }
        tracks.Open();
    }

    // A track was chosen
    public void ChooseDifficulty() { Click(); difficulty.Open(); }

    public void StartTutorial()
    {
        Click();
        Tutorial.Active = true;
        StartGame();
    }

    public void StartGame()
    {
        if (leaving) return;
        leaving = true;
        LoadingScreen.Open(Tutorial.Active ? gameScene : Tracks.All[Tracks.Selected].scene, buttons[0].GetComponentInChildren<TMP_Text>(true));
    }

    public void OpenHowTo()
    {
        Click();
        howToPanel.SetActive(true);
        panelAt = Time.unscaledTime;
    }

    public void CloseHowTo()
    {
        Click();
        howToPanel.SetActive(false);
    }

    public void Quit()
    {
        Click();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void ToggleMusic()
    {
        GameAudio.MusicOn = !GameAudio.MusicOn;
        Click();
        Refresh();
    }

    public void ToggleSfx()
    {
        GameAudio.SfxOn = !GameAudio.SfxOn;
        Click();
        Refresh();
    }

    // The sliders in the settings change the switches as well
    public void RefreshSound() { Refresh(); }

    void Refresh()
    {
        SetToggle(musicIcon, musicLabel, "MUSIC", GameAudio.MusicOn);
        SetToggle(sfxIcon, sfxLabel, "SFX", GameAudio.SfxOn);
    }

    // With a picture: dimmed + red "OFF" when off. Without: the word, crossed out when off.
    static void SetToggle(Image icon, TMP_Text t, string word, bool on)
    {
        if (icon != null)
        {
            icon.color = on ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.85f);
            OffMark(icon).SetActive(!on);
            if (t != null) t.text = "";
            return;
        }
        SetLabel(t, word, on);
    }

    static void SetLabel(TMP_Text t, string word, bool on)
    {
        if (t == null) return;
        t.text = on ? word : "<s>" + word + "</s>";
        t.color = on ? Color.white : new Color(1f, 1f, 1f, 0.4f);
    }

    // ---- Sounds ----

    public void PlayHover()
    {
        if (hoverSound != null && GameAudio.SfxOn) source.PlayOneShot(hoverSound, 0.6f * GameAudio.SfxLevel);
    }

    public void PlayClick() { Click(); }

    public void PlaySound(AudioClip clip)
    {
        if (clip != null && GameAudio.SfxOn) source.PlayOneShot(clip, GameAudio.SfxLevel);
    }

    void Click()
    {
        if (clickSound != null && GameAudio.SfxOn) source.PlayOneShot(clickSound, GameAudio.SfxLevel);
    }

    // Overshoots a little, then settles: lively slide-in
    static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
