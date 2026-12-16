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
    [Tooltip("If the video cannot play within this time, the text countdown is used")]
    public float timeout = 4f;

    [Tooltip("3-2-1-GO sound (empty = SoundBank countdown). The video's own sound is muted when this is used")]
    public AudioClip countdownSound;
    [Tooltip("Seconds after the video starts before the sound starts")]
    public float soundDelay = 0f;

    public bool ReachedGo { get; private set; }
    public bool Failed { get; private set; }

    private VideoPlayer player;
    private RenderTexture texture;
    private float startedAt;
    private bool paused, wasPlaying;
    private AudioSource sound;

    // ESC pause during the countdown: the video waits too
    public void SetPaused(bool on)
    {
        paused = on;
        if (on) { wasPlaying = player.isPlaying; if (wasPlaying) player.Pause(); }
        else if (wasPlaying) { player.Play(); wasPlaying = false; }
    }

    void Awake()
    {
        player = GetComponent<VideoPlayer>();
        texture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
        texture.Create();
        ClearTexture();

        player.playOnAwake = false;
        player.isLooping = false;
        if (SoundBank.Get != null) countdownSound = SoundBank.Pick(countdownSound, SoundBank.Get.countdown);
        player.SetDirectAudioMute(0, countdownSound != null || !GameAudio.SfxOn);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;

        target.texture = texture;
        target.enabled = false;

        player.errorReceived += (source, message) => Failed = true;
        player.prepareCompleted += source =>
        {
            target.enabled = true;
            player.Play();
            if (countdownSound != null && GameAudio.SfxOn)
            {
                // The sound is started and kept in step by the video's own clock (see Update)
                sound = gameObject.AddComponent<AudioSource>();
                sound.clip = countdownSound;
                sound.playOnAwake = false;
            }
        };
        player.loopPointReached += source => target.enabled = false;

        startedAt = Time.time;
        player.Prepare();
    }

    void Update()
    {
        if (paused) return;
        SyncSound();
        if (!ReachedGo && player.isPlaying && player.time >= goTime) ReachedGo = true;
        if (!player.isPlaying && !ReachedGo && Time.time - startedAt > timeout) Failed = true;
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
