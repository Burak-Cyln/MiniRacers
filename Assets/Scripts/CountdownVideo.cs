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

    public bool ReachedGo { get; private set; }
    public bool Failed { get; private set; }

    private VideoPlayer player;
    private RenderTexture texture;
    private float startedAt;

    void Awake()
    {
        player = GetComponent<VideoPlayer>();
        texture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
        texture.Create();
        ClearTexture();

        player.playOnAwake = false;
        player.isLooping = false;
        player.SetDirectAudioMute(0, !GameAudio.SfxOn);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;

        target.texture = texture;
        target.enabled = false;

        player.errorReceived += (source, message) => Failed = true;
        player.prepareCompleted += source => { target.enabled = true; player.Play(); };
        player.loopPointReached += source => target.enabled = false;

        startedAt = Time.time;
        player.Prepare();
    }

    void Update()
    {
        if (!ReachedGo && player.isPlaying && player.time >= goTime) ReachedGo = true;
        if (!player.isPlaying && !ReachedGo && Time.time - startedAt > timeout) Failed = true;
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
