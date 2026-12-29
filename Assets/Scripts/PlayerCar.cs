using UnityEngine;

public class PlayerCar : Car
{
    [Header("Phone: automatic gas")]
    [Tooltip("How long the brake must be held after stopping before the car reverses (s)")]
    public float reverseDelay = 0.3f;
    [Tooltip("Reverse speed, as a part of the top speed")]
    public float reverseSpeed = 0.4f;

    [Tooltip("Steering strength on a phone (1 = same as the keyboard)")]
    public float touchSteer = 0.88f;
    [Tooltip("How long the wheel takes to turn fully on a phone (s)")]
    public float touchSteerTime = 0.12f;

    private float stoppedFor;
    private float wheel;

    protected override void Awake()
    {
        base.Awake();

        // The skin chosen in the shop (red keeps the picture from the scene)
        Garage.Skin skin = Garage.Selected;
        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        Sprite picture = skin.price > 0 ? Garage.Picture(skin) : null;
        if (body != null && picture != null) body.sprite = picture;

        if (GetComponent<EngineSound>() == null) gameObject.AddComponent<EngineSound>();
    }

    protected override void ReadInput()
    {
        if (MobileControls.Active) { ReadTouch(); return; }

        gas = GameInput.Gas;
        turn = GameInput.Steer;
        if (GameInput.PowerDown) UsePower();
    }

    // Phone: the car drives by itself. Brake = slow down, stop, then reverse slowly while still held.
    void ReadTouch()
    {
        // The wheel turns in smoothly instead of jumping; letting go straightens it twice as fast
        float want = MobileControls.Turn;
        float time = want == 0f ? touchSteerTime * 0.5f : touchSteerTime;
        wheel = Mathf.MoveTowards(wheel, want, Time.deltaTime / Mathf.Max(0.01f, time));
        turn = wheel * touchSteer;
        if (MobileControls.TakePowerPress() || GameInput.PowerDown) UsePower();

        if (!MobileControls.Brake) { gas = 1f; stoppedFor = 0f; }
        else if (Speed > 0.5f) { gas = 0f; stoppedFor = 0f; }
        else
        {
            stoppedFor += Time.deltaTime;
            gas = stoppedFor < reverseDelay ? 0f : -reverseSpeed;
        }
    }
}
