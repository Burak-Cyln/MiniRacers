using UnityEngine;

// One music player for the whole game: starts in the menu and keeps playing into the race.
public class MusicPlayer : MonoBehaviour
{
    private static MusicPlayer instance;
    private AudioSource source;

    // Below 1: quieter for a moment (rewind)
    public static float Duck = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SoundBank bank = SoundBank.Get;
        if (instance != null || bank == null || bank.music == null) return;

        GameObject go = new GameObject("MusicPlayer");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicPlayer>();
        instance.source = go.AddComponent<AudioSource>();
        instance.source.clip = bank.music;
        instance.source.loop = true;
        instance.source.playOnAwake = false;
        instance.source.volume = bank.musicVolume;
        instance.source.Play();
    }

    void Update()
    {
        source.mute = !GameAudio.MusicOn;
        source.volume = SoundBank.Get.musicVolume * Duck;
    }
}
