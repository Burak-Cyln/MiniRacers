using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Plays the transparent 3-2-1-GO video over the game and tells the RaceManager when "GO!" appears.
[RequireComponent(typeof(VideoPlayer))]
public class CountdownVideo : MonoBehaviour
{
    public RawImage target;
    [Tooltip("Second of the video where GO! appears")]
    public float goTime = 4.8f;
    [Tooltip("If the video cannot play within this time, the game draws the numbers itself")]
    public float timeout = 4f;

    [Tooltip("3-2-1-GO sound (empty = SoundBank countdown). The video's own sound is muted when this is used")]
    public AudioClip countdownSound;
    [Tooltip("Seconds after the video starts before the sound starts")]
    public float soundDelay = 0f;

    public bool ReachedGo { get; private set; }
    public bool Failed { get { return false; } }   // there is always a countdown now

    private VideoPlayer player;
    private RenderTexture texture;
    private bool broken;
    private bool paused, wasPlaying;
    private AudioSource sound;
    private float waited, sinceGo, still;
    private double lastTime;

    // Phones: big numbers drawn by the game. The see-through video is too heavy there:
    // it stuttered or stood still, and then the race never started.
    static readonly float[] Beats = { 0.05f, 1.53f, 3.03f, 4.82f };   // the beeps in the sound
    private bool numbers;
    private float clock = -0.5f;      // half a second to settle after loading
    private TMP_Text big;

    // ESC pause during the countdown: the video waits too
    public void SetPaused(bool on)
    {
        paused = on;
        if (numbers) return;
        if (on) { wasPlaying = player.isPlaying; if (wasPlaying) player.Pause(); }
        else if (wasPlaying) { player.Play(); wasPlaying = false; }
    }

    void Awake()
    {
        player = GetComponent<VideoPlayer>();
        if (SoundBank.Get != null) countdownSound = SoundBank.Pick(countdownSound, SoundBank.Get.countdown);
        numbers = UnityEngine.Device.Application.isMobilePlatform;
        if (numbers) { player.playOnAwake = false; player.enabled = false; target.enabled = false; return; }

        texture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
        texture.Create();
        ClearTexture();

        player.playOnAwake = false;
        player.isLooping = false;
        player.SetDirectAudioMute(0, countdownSound != null || !GameAudio.SfxOn);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;

        target.texture = texture;
        target.enabled = false;

        player.errorReceived += (source, message) => broken = true;
        player.prepareCompleted += source =>
        {
            if (numbers) return;      // too late
            if (LoadingScreen.Busy) StartCoroutine(PlayLater()); else { target.enabled = true; player.Play(); }
            if (countdownSound != null && GameAudio.SfxOn)
            {
                // The sound is started and kept in step by the video's own clock (see Update)
                sound = gameObject.AddComponent<AudioSource>();
                sound.clip = countdownSound;
                sound.playOnAwake = false;
                sound.volume = GameAudio.SfxLevel;
            }
        };
        player.loopPointReached += source => target.enabled = false;

        player.Prepare();
    }

    // The loading screen is still there: nobody would see the 3
    System.Collections.IEnumerator PlayLater()
    {
        while (LoadingScreen.Busy) yield return null;
        waited = 0f;
        while (paused) yield return null;
        if (numbers) yield break;
        target.enabled = true;
        player.Play();
    }

    void Update()
    {
        if (paused || LoadingScreen.Busy) return;
        if (numbers) { CountNumbers(); return; }
        SyncSound();
        if (!ReachedGo && player.isPlaying && player.time >= goTime) ReachedGo = true;

        // The video is not ready in time, or it stands still: draw the numbers instead, like on a phone
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        waited += dt;
        still = target.enabled && player.time == lastTime ? still + dt : 0f;
        lastTime = player.time;
        if (!ReachedGo && (broken || still > 0.5f || (!target.enabled && waited > timeout) || waited > goTime + timeout)) { DrawNumbers(); return; }

        // After GO! the picture has to go away, also when the video stops just before its end
        if (ReachedGo && target.enabled)
        {
            sinceGo += dt;
            if (still > 0.3f || sinceGo > 2.5f) { player.Stop(); target.enabled = false; }
        }
    }

    void DrawNumbers()
    {
        numbers = true;
        clock = -0.2f;
        player.Stop();
        player.enabled = false;
        target.enabled = false;
        if (sound != null) sound.Stop();
    }

    void CountNumbers()
    {
        if (big == null) MakeNumbers();
        float before = clock;
        clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (before < 0f && clock >= 0f && countdownSound != null && GameAudio.SfxOn)
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.PlayOneShot(countdownSound, GameAudio.SfxLevel);
        }
        if (clock >= Beats[3]) ReachedGo = true;

        int beat = -1;
        for (int i = 0; i < Beats.Length; i++) if (clock >= Beats[i]) beat = i;
        float age = beat >= 0 ? clock - Beats[beat] : 0f;
        bool show = beat >= 0 && age < 1.1f;
        if (big.gameObject.activeSelf != show) big.gameObject.SetActive(show);
        if (!show) { if (beat == 3) enabled = false; return; }

        string word = beat == 3 ? Loc.T("GO!", "BAŞLA!") : (3 - beat).ToString();
        if (big.text != word) big.text = word;
        // Slams in big, settles, then fades
        float s = age < 0.18f ? Mathf.Lerp(2.2f, 0.92f, age / 0.18f) : Mathf.Lerp(0.92f, 1f, Mathf.Clamp01((age - 0.18f) / 0.12f));
        big.rectTransform.localScale = Vector3.one * s;
        big.alpha = Mathf.Clamp01(age / 0.08f) * Mathf.Clamp01((1.1f - age) / 0.35f);
        big.colorGradient = beat == 3
            ? new VertexGradient(new Color32(200, 255, 120, 255), new Color32(200, 255, 120, 255), new Color32(40, 180, 50, 255), new Color32(40, 180, 50, 255))
            : new VertexGradient(new Color32(255, 240, 130, 255), new Color32(255, 240, 130, 255), new Color32(245, 120, 20, 255), new Color32(245, 120, 20, 255));
    }

    void MakeNumbers()
    {
        GameObject go = new GameObject("CountNumber", typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(target.transform.parent, false);
        r.SetSiblingIndex(target.transform.GetSiblingIndex());
        r.sizeDelta = new Vector2(1400f, 460f);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        TMP_Text style = RaceManager.Instance != null ? RaceManager.Instance.lapText : null;
        if (style != null) { t.font = style.font; t.fontSharedMaterial = style.fontSharedMaterial; }
        t.fontSize = 330f;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableVertexGradient = true;
        t.raycastTarget = false;
        big = t;
        go.SetActive(false);
    }

    // Beeps follow the picture exactly: start when the video really shows its first frame,
    // and jump back in line if they drift apart (video decoding can lag at the start)
    void SyncSound()
    {
        if (sound == null || !player.isPlaying) return;
        float want = (float)player.time - soundDelay;
        if (want < 0f || want >= sound.clip.length) return;
        if (!sound.isPlaying) { sound.time = want; sound.Play(); }
        else if (Mathf.Abs(sound.time - want) > 0.06f) sound.time = want;
    }

    void ClearTexture()
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = texture;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = previous;
    }

    void OnDestroy()
    {
        if (texture != null) texture.Release();
    }
}
