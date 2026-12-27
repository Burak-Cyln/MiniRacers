using UnityEngine;

// All game sounds in one place: Assets/Resources/SoundBank.asset (filled by Tools > Apply Sounds).
// Every script asks here when its own sound slot is empty.
public class SoundBank : ScriptableObject
{
    public AudioClip music;
    public AudioClip countdown;
    public AudioClip hover;
    public AudioClip click;
    public AudioClip pickup;
    public AudioClip oil;
    public AudioClip oilHit;
    public AudioClip cones;
    public AudioClip lightning;
    public AudioClip slow;
    public AudioClip ghost;
    public AudioClip crash;
    public AudioClip finish;
    [Tooltip("Engine loop. Empty = Resources/EngineLoop")]
    public AudioClip engine;
    [Tooltip("Rewind power. Empty = Resources/Rewind")]
    public AudioClip rewind;

    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Tooltip("Engine at top speed. 0.35 keeps it clearly under the music")]
    [Range(0f, 1f)] public float engineVolume = 0.35f;

    private static SoundBank instance;
    private static bool loaded;

    public static SoundBank Get
    {
        get
        {
            if (!loaded) { instance = Resources.Load<SoundBank>("SoundBank"); loaded = true; }
            return instance;
        }
    }

    // Use a when it is set, otherwise b
    public static AudioClip Pick(AudioClip a, AudioClip b) { return a != null ? a : b; }
}
