using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opening screen: fade in, slow zoom on the background, flickering exhaust flames,
// floating "?" box, logo drops in with a bounce, "PRESS ANY KEY" blinks.
// A key or mouse click fades out and opens the next scene.
public class IntroScreen : MonoBehaviour
{
    [Header("Parts")]
    public RectTransform background;
    public RectTransform logo;
    public TMP_Text pressText;
    public Image fade;
    public RectTransform box;
    public RectTransform sparkle;
    public RectTransform[] flames;

    [Header("Timing")]
    public float fadeInTime = 0.6f;
    public float logoDelay = 0.5f;
    public float logoDropTime = 1.0f;
    public float zoomAmount = 0.06f;
    public float zoomPeriod = 20f;

    [Header("Next")]
    public string nextScene = "GameScreen";
    [Tooltip("Off: no PRESS ANY KEY, the main menu buttons take over")]
    public bool pressAnyKey = false;

    public bool LogoLanded { get { return landed; } }

    [Header("Sounds (optional)")]
    public AudioClip logoLandSound;
    public AudioClip pressSound;
    public AudioClip music;

    private Vector2 logoHome;
    private Vector3[] flameScale;
    private float start;
    private bool ready;
    private bool leaving;
    private bool landed;
    private AudioSource audioSource;
    private AudioSource musicSource;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (logo != null) logoHome = logo.anchoredPosition;
        if (logo != null && logo.GetComponent<LogoFX>() == null && logo.GetComponent<UnityEngine.UI.Image>() != null)
            logo.gameObject.AddComponent<LogoFX>();   // wave, shine and sparkles on the title
        AimFlames();
        flameScale = new Vector3[flames.Length];
        for (int i = 0; i < flames.Length; i++) flameScale[i] = flames[i].localScale;

        SetAlpha(pressText, 0f);
        SetAlpha(fade, 1f);
        if (logo != null) logo.anchoredPosition = logoHome + new Vector2(0f, 700f);
    }

    // The fire in the picture comes out of the two exhausts sideways. The flickering flames lie exactly on top of it:
    // where the exhaust is (0..1 of the picture, from the bottom left), how far it is turned, how big
    void AimFlames()
    {
        if (flames.Length < 2) return;
        Aim(flames[0], new Vector2(0.224f, 0.212f), -70f, new Vector2(120f, 330f));
        Aim(flames[1], new Vector2(0.287f, 0.190f), -52f, new Vector2(125f, 330f));
    }

    static void Aim(RectTransform flame, Vector2 exhaust, float angle, Vector2 size)
    {
        flame.anchorMin = flame.anchorMax = exhaust;
        flame.anchoredPosition = Vector2.zero;
        flame.sizeDelta = size;
        flame.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Start()
    {
        start = Time.time;

        // Dark outline so the text reads on any background. In Start, not Awake:
        // the text sets itself up in its own Awake, which may run after ours
        if (pressAnyKey && pressText != null && pressText.isActiveAndEnabled)
        {
            pressText.outlineWidth = 0.25f;
            pressText.outlineColor = new Color32(20, 25, 60, 255);
        }

        // The SoundBank music (MusicPlayer) plays through the whole game, so no second track here
        if (music != null && (SoundBank.Get == null || SoundBank.Get.music == null))
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.volume = 0.5f * GameAudio.MusicLevel;
            musicSource.mute = !GameAudio.MusicOn;
            musicSource.Play();
        }
    }

    void Update()
    {
        float t = Time.time - start;
        if (musicSource != null) { musicSource.mute = !GameAudio.MusicOn; musicSource.volume = 0.5f * GameAudio.MusicLevel; }

        // Fade in from black
        if (!leaving) SetAlpha(fade, 1f - Mathf.Clamp01(t / fadeInTime));

        // Slow zoom in and out on the background
        float z = 1f + zoomAmount * (0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI / zoomPeriod));
        background.localScale = Vector3.one * z;

        // Exhaust flames flicker
        for (int i = 0; i < flames.Length; i++)
        {
            float f = 0.85f + Mathf.PerlinNoise(t * 9f, i * 3.7f) * 0.35f;
            flames[i].localScale = new Vector3(flameScale[i].x * (0.9f + f * 0.1f), flameScale[i].y * f, 1f);
        }

        // "?" box floats, sparkle turns and pulses behind it
        if (box != null)
        {
            box.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 2.2f) * 8f);
            box.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 8f);
        }
        if (sparkle != null)
        {
            sparkle.localRotation = Quaternion.Euler(0f, 0f, t * 25f);
            sparkle.localScale = Vector3.one * (0.9f + Mathf.Sin(t * 3f) * 0.12f);
        }

        // Logo drops in with a bounce, then breathes
        float lt = (t - logoDelay) / logoDropTime;
        if (logo == null)
        {
            // Logo is part of the background picture: just wait the same time
            if (lt >= 1f) { landed = true; ready = true; }
        }
        else if (lt < 1f)
        {
            float k = BounceOut(Mathf.Clamp01(lt));
            logo.anchoredPosition = logoHome + new Vector2(0f, 700f * (1f - k));
        }
        else
        {
            if (!landed) { landed = true; Play(logoLandSound); }
            float b = t - logoDelay - logoDropTime;
            // Soft float: up/down, a tiny tilt and a gentle "breath"
            logo.anchoredPosition = logoHome + new Vector2(0f, Mathf.Sin(b * 1.3f) * 12f);
            logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(b * 0.8f) * 1.2f);
            logo.localScale = Vector3.one * (1f + Mathf.Sin(b * 1.9f) * 0.02f);
            ready = true;
        }

        if (!pressAnyKey) { if (pressText != null) SetAlpha(pressText, 0f); return; }

        // "PRESS ANY KEY" blinks once the logo has landed
        if (ready && !leaving)
            SetAlpha(pressText, 0.55f + 0.45f * Mathf.Sin((t - logoDelay - logoDropTime) * 4f));

        if (ready && !leaving && GameInput.AnyDown) StartCoroutine(Leave());
    }

    // Used by the main menu: fade to black and open a scene
    public void FadeAndLoad(string scene)
    {
        if (leaving) return;
        nextScene = scene;
        StartCoroutine(Leave());
    }

    IEnumerator Leave()
    {
        leaving = true;
        Play(pressSound);
        SetAlpha(pressText, 1f);

        // Text pops, then everything fades to black
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            pressText.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI) * 0.15f);
            SetAlpha(fade, Mathf.Clamp01((t - 0.15f) / 0.45f));
            yield return null;
        }
        SceneManager.LoadScene(nextScene);
    }

    void Play(AudioClip clip)
    {
        if (clip != null && GameAudio.SfxOn) audioSource.PlayOneShot(clip, GameAudio.SfxLevel);
    }

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        Color c = g.color;
        c.a = a;
        g.color = c;
    }

    // Standard "bounce out" easing: falls and bounces a few times before settling
    static float BounceOut(float x)
    {
        const float n = 7.5625f, d = 2.75f;
        if (x < 1f / d) return n * x * x;
        if (x < 2f / d) { x -= 1.5f / d; return n * x * x + 0.75f; }
        if (x < 2.5f / d) { x -= 2.25f / d; return n * x * x + 0.9375f; }
        x -= 2.625f / d;
        return n * x * x + 0.984375f;
    }
}
