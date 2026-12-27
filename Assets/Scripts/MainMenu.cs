using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu: buttons slide in after the logo lands, then float gently.
// Music / effects switches at the top right, How to Play panel.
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
    public string gameScene = "GameScreen";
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
    private DailyWindow daily;
    private MissionWindow missions;
    private SettingsMenu settings;
    private GameObject dailyDot, missionDot;
    private TMP_Text dailyName, missionName;
    private float nextLook;
    private static bool offered;       // the daily reward opens by itself once
    private Canvas canvas;

    void Awake()
    {
        Instance = this;
        Tutorial.Active = false;
        AddShop();
        AddTutorialButton();
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = toggles.GetComponentInParent<Canvas>();
        canvas = canvas.rootCanvas;
        Transform language = canvas.transform.Find("LanguageSwitch");
        if (language != null) language.gameObject.AddComponent<KeepOffNotch>();
        if (MobileControls.IsPhone) PhoneHelp();
        ClickOnPress.ApplyToAll();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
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

    // Left, under the coins and together just as wide: daily reward and missions.
    // Right, beside the sound buttons and just as big: settings.
    void AddIcons(TMP_Text style)
    {
        for (int i = 0; i < 2; i++)
        {
            RectTransform r = UiKit.Rect(i == 0 ? "DailyButton" : "MissionButton", howToPanel.transform.parent, new Vector2(0f, 1f), new Vector2(30f + 61f + i * 138f, -116f - 61f), Vector2.one * 122f);
            r.SetSiblingIndex(howToPanel.transform.GetSiblingIndex());
            Image img = r.gameObject.AddComponent<Image>();
            img.sprite = RaceManager.LoadPicture(i == 0 ? "IconGift" : "IconTasks");
            r.gameObject.AddComponent<KeepOffNotch>();
            if (i == 0) UiKit.MakeButton(r, daily.Open); else UiKit.MakeButton(r, missions.Open);
            RectTransform plate = UiKit.Rect("Plate", r, new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(124f, 38f));
            UiKit.Box(plate, "ShopTile", UiKit.Navy);
            TMP_Text name = UiKit.Label("Name", plate, UiKit.Middle, new Vector2(0f, 1f), new Vector2(112f, 32f), 25, Color.white, style);
            Image dot = UiKit.Picture("Dot", r, Vector2.one, new Vector2(-14f, -14f), Vector2.one * 46f, RaceManager.LoadPicture("Badge"));
            UiKit.Label("Text", dot.transform, UiKit.Middle, Vector2.zero, Vector2.one * 40f, 32, Color.white, style).text = "!";
            if (i == 0) { dailyName = name; dailyDot = dot.gameObject; } else { missionName = name; missionDot = dot.gameObject; }
        }

        RectTransform gear = UiKit.Rect("SettingsButton", toggles, new Vector2(0f, 0.5f), new Vector2(-54f, 0f), Vector2.one * 115f);
        gear.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture("IconGear");
        UiKit.MakeButton(gear, settings.Open);
    }

    // Red dots: something is waiting
    void LookForPresents()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.4f;
        dailyDot.SetActive(DailyReward.CanTake);
        missionDot.SetActive(Missions.SomethingToTake);
        dailyName.text = Loc.T("REWARD", "ÖDÜL");
        missionName.text = Loc.T("MISSIONS", "GÖREVLER");
    }

    bool WindowOpen
    {
        get
        {
            return shop.gameObject.activeSelf || daily.gameObject.activeSelf || missions.gameObject.activeSelf || settings.gameObject.activeSelf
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
        Button click = b.GetComponent<Button>();
        click.onClick = new Button.ButtonClickedEvent();
        click.onClick.AddListener(StartTutorial);
        LocText words = b.GetComponentInChildren<LocText>();
        if (words != null) Words(words, "TUTORIAL", "ÖĞRETİCİ");
        b.anchorMin = b.anchorMax = new Vector2(1f, 0.5f);
        Style(b, "ShopGreen", new Vector2(142f, 0f), new Vector2(290f, 92f), 42f);
    }

    // After the tutorial: straight to the difficulty window
    System.Collections.IEnumerator OfferRace()
    {
        yield return new WaitForSecondsRealtime(1.3f);
        if (!leaving && difficulty != null && !difficulty.gameObject.activeSelf) difficulty.Open();
    }

    void Update()
    {
        LookForPresents();
        shop.CountCoins();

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

    // SHOP button (a copy of PLAY, second in the list) and the shop window
    void AddShop()
    {
        if (buttons == null || buttons.Length == 0) return;
        RectTransform play = buttons[0];
        RectTransform b = Instantiate(play, play.parent);
        b.name = "SHOPButton";
        Button click = b.GetComponent<Button>();
        click.onClick = new Button.ButtonClickedEvent();   // drop the copied PLAY action
        click.onClick.AddListener(() => { if (shop != null) shop.Open(); });

        TMP_Text label = b.GetComponentInChildren<TMP_Text>();
        LocText words = label.GetComponent<LocText>();
        if (words == null) words = label.gameObject.AddComponent<LocText>();
        words.en = "SHOP";
        words.tr = "MAĞAZA";
        words.Apply();

        System.Collections.Generic.List<RectTransform> list = new System.Collections.Generic.List<RectTransform>(buttons);
        list.Insert(1, b);
        buttons = list.ToArray();
        Arrange();

        Image board = howToBoard != null ? howToBoard.GetComponent<Image>() : null;
        Transform fade = intro != null && intro.fade != null ? intro.fade.transform : null;
        shop = ShopMenu.Create(howToPanel.transform.parent, fade, board != null ? board.sprite : null, label);
        daily = MenuWindow.Create<DailyWindow>(shop.transform, board != null ? board.sprite : null, label);
        missions = MenuWindow.Create<MissionWindow>(shop.transform, board != null ? board.sprite : null, label);
        settings = MenuWindow.Create<SettingsMenu>(shop.transform, board != null ? board.sprite : null, label);
        AddIcons(label);
    }

    // Big green PLAY, under it SHOP and HOW TO PLAY side by side, exactly as wide as PLAY together.
    // QUIT is small in the bottom left corner, level with the language switch (not on phones).
    void Arrange()
    {
        const float width = 620f, playH = 170f, smallH = 122f, gap = 14f, top = 118f;
        float half = (width - gap) * 0.5f;
        float rowY = top - playH - gap - smallH * 0.5f;
        foreach (RectTransform b in buttons)
        {
            if (b.name.StartsWith("PLAY")) Style(b, "MenuPlay", new Vector2(0f, top - playH * 0.5f), new Vector2(width, playH), 84f);
            else if (b.name.StartsWith("SHOP")) Style(b, "MenuSmall", new Vector2(-(half + gap) * 0.5f, rowY), new Vector2(half, smallH), 48f);
            else if (b.name.StartsWith("HOW")) Style(b, "MenuSmall", new Vector2((half + gap) * 0.5f, rowY), new Vector2(half, smallH), 48f);
            else if (b.name.StartsWith("QUIT"))
            {
                if (MobileControls.IsPhone) { b.gameObject.SetActive(false); continue; }
                b.anchorMin = b.anchorMax = Vector2.zero;
                Style(b, null, new Vector2(30f + 110f, 30f + 38f), new Vector2(220f, 76f), 36f);
            }
        }

        // The sound buttons end exactly above the right edge of the language switch
        if (sfxIcon != null) toggles.anchoredPosition += new Vector2(7f, 0f);
    }

    static void Style(RectTransform b, string picture, Vector2 pos, Vector2 size, float letters)
    {
        b.anchoredPosition = pos;
        b.sizeDelta = size;
        Image img = b.GetComponent<Image>();
        img.preserveAspect = false;
        Sprite normal = RaceManager.LoadPicture(picture ?? "MenuQuit"), hover = RaceManager.LoadPicture((picture ?? "MenuQuit") + "Hover");
        MenuButton lively = b.GetComponent<MenuButton>();
        if (normal != null)
        {
            img.sprite = normal;
            if (lively != null) { lively.normal = normal; lively.hover = hover; }
        }
        TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = letters;
        label.margin = new Vector4(size.y * 0.22f, 4f, size.y * 0.22f, 8f);
    }

    // Red slash over a switched-off sound icon (made in code, no picture needed)
    static GameObject OffMark(Image icon)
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
        if (difficulty != null) { Click(); difficulty.Open(); return; }
        StartGame();
    }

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
        StartCoroutine(GoToGame());
    }

    // Short fade to black (if the intro has one), then the race scene
    System.Collections.IEnumerator GoToGame()
    {
        Image fade = intro != null ? intro.fade : null;
        if (fade != null)
        {
            fade.gameObject.SetActive(true);
            fade.raycastTarget = true;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                Color c = fade.color; c.a = t / 0.5f; fade.color = c;
                yield return null;
            }
        }
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(gameScene);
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
        if (hoverSound != null && GameAudio.SfxOn) source.PlayOneShot(hoverSound, 0.6f);
    }

    public void PlayClick() { Click(); }

    public void PlaySound(AudioClip clip)
    {
        if (clip != null && GameAudio.SfxOn) source.PlayOneShot(clip);
    }

    void Click()
    {
        if (clickSound != null && GameAudio.SfxOn) source.PlayOneShot(clickSound);
    }

    // Overshoots a little, then settles: lively slide-in
    static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
