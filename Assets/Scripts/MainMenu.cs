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

    void Awake()
    {
        Instance = this;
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
            buttons[i].anchoredPosition = home[i] + new Vector2(1200f, 0f);
            TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>();
            if (label != null) { label.outlineWidth = 0.2f; label.outlineColor = new Color32(15, 30, 80, 255); }
        }
        togglesHome = toggles.anchoredPosition;
        toggles.anchoredPosition = togglesHome + new Vector2(0f, 300f);
        howToPanel.SetActive(false);
        Calm(musicIcon);
        Calm(sfxIcon);
        Refresh();
    }

    void Update()
    {
        // Buttons come in right after the screen fades in
        if (shownAt < 0f && Time.timeSinceLevelLoad > buttonsDelay) shownAt = Time.time;

        if (shownAt >= 0f)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                float t = (Time.time - shownAt - i * 0.12f) / 0.5f;
                float k = BackOut(Mathf.Clamp01(t));
                float bob = t > 1f ? Mathf.Sin(Time.time * 1.6f + i * 0.9f) * 4f : 0f;
                buttons[i].anchoredPosition = home[i] + new Vector2(1200f * (1f - k), bob);
            }
            float tt = Mathf.Clamp01((Time.time - shownAt - 0.3f) / 0.5f);
            toggles.anchoredPosition = togglesHome + new Vector2(0f, 300f * (1f - BackOut(tt)));
        }

        // How to Play board pops in
        if (howToPanel.activeSelf)
        {
            float p = Mathf.Clamp01((Time.unscaledTime - panelAt) / 0.3f);
            howToBoard.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, BackOut(p));
            if (Input.GetKeyDown(KeyCode.Escape)) CloseHowTo();
        }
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
        if (difficulty != null) { Click(); difficulty.Open(); return; }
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
