using UnityEngine;

// Engine of the player's car: the faster it goes, the higher and louder it sounds.
// Its level is set in Assets/Resources/SoundBank (Engine Volume), so it stays under the music.
[RequireComponent(typeof(Car))]
public class EngineSound : MonoBehaviour
{
    const float IdlePitch = 0.7f;
    const float FullPitch = 1.7f;
    const float IdleLevel = 0.5f;   // part of the full volume while standing still

    private Car car;
    private AudioSource source;
    private float revs;             // 0 = standing, 1 = top speed (more with a boost)
    private float volume;

    void Start()
    {
        car = GetComponent<Car>();
        SoundBank bank = SoundBank.Get;
        AudioClip clip = bank != null ? bank.engine : null;
        if (clip == null) clip = Resources.Load<AudioClip>("EngineLoop");
        if (clip == null) { enabled = false; return; }

        source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.Play();
    }

    void Update()
    {
        float target = Mathf.Abs(car.Speed) / car.stats.maxSpeed;

        // Revs climb a little slower than the car, so you can hear it speeding up
        float follow = target > revs ? 3f : 5f;
        revs = Mathf.Lerp(revs, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
        source.pitch = Mathf.LerpUnclamped(IdlePitch, FullPitch, revs);

        float full = SoundBank.Get != null ? SoundBank.Get.engineVolume : 0.35f;
        float wanted = car.Finished || RewindManager.Playing ? 0f : full * Mathf.Lerp(IdleLevel, 1f, revs);
        volume = Mathf.MoveTowards(volume, wanted, Time.unscaledDeltaTime * (RewindManager.Playing ? 3f : 0.6f));
        source.volume = volume * GameAudio.SfxLevel;
        source.mute = !GameAudio.SfxOn;
    }
}
