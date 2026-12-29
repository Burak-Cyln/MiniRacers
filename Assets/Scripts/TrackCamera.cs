using UnityEngine;

// Computer: always shows the whole track (160 x 90 m), whatever the shape of the screen.
// Phone: the whole track for a moment at the start, then it follows the player, 1.7 times bigger.
// Outside the track picture there is only grass (or snow), in the colour of the picture's edge.
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]   // after the cars (and the rewind film) have moved
public class TrackCamera : MonoBehaviour
{
    const float Zoom = 1.7f;
    const float OverviewTime = 1.1f;   // whole track at the start (s)
    const float ZoomTime = 1.3f;       // gliding in or out (s)
    const float LookAhead = 0.4f;      // looks this many seconds in front of the car
    const float LookAheadMax = 9f;

    // How far the view may go past the edge of the picture (m), so the car
    // never drives under the touch buttons or the panels
    const float ExtraX = 6f, ExtraTop = 8f, ExtraBottom = 9f;

    private Camera cam;
    private Car target;
    private Vector3 home;
    private Vector3 ahead;
    private float close;      // 0 = whole track, 1 = following
    private float age;
    private bool focused;     // tutorial: looks at a place on the track instead of the car
    private Vector3 focus;
    private float focusAmount;
    private Vector3 place;    // where the camera belongs (without the shaking)
    private static float shake;   // 0..1, fades by itself

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = NightMode.On ? Tracks.Current.nightEdge : Tracks.Current.edge;
        home = place = transform.position;
        shake = 0f;
        Fit();
    }

    public void Follow(Car car) { target = car; }
    public void LookAt(Vector3 place) { focus = place; focused = true; }
    public void LookAtCar() { focused = false; }

    // The player crashed: 0 = nothing, 1 = as hard as possible
    public static void Shake(float strength) { if (GameSettings.Shake) shake = Mathf.Max(shake, Mathf.Clamp01(strength)); }

    void LateUpdate()
    {
        Fit();   // the window may be resized or the phone turned

        Vector3 off = Vector3.zero;
        if (shake > 0f)
        {
            shake = RewindManager.Playing ? 0f : Mathf.MoveTowards(shake, 0f, Time.deltaTime / 0.45f);
            float size = shake * shake * cam.orthographicSize * 0.035f, t = Time.time * 26f;
            off = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, 0f, Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * size;
        }
        transform.position = place + off;
    }

    void Fit()
    {
        if (cam.aspect <= 0f) return;
        float whole = Mathf.Max(45f, 80f / cam.aspect);
        if (target == null) { cam.orthographicSize = whole; return; }

        // Paused: stand still
        if (Time.timeScale > 0f)
        {
            age += Time.deltaTime;
            bool follow = age > OverviewTime && !target.Finished;   // after the finish: the whole track again
            close = Mathf.MoveTowards(close, follow ? 1f : 0f, Time.deltaTime / ZoomTime);
            Vector3 want = target.transform.forward * Mathf.Clamp(target.Speed * LookAhead, -LookAheadMax, LookAheadMax);
            ahead = Vector3.Lerp(ahead, want, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
        }

        float k = Mathf.SmoothStep(0f, 1f, close);
        float half = Mathf.Lerp(whole, whole / Zoom, k);
        cam.orthographicSize = half;

        // The car itself is followed exactly (no shaking); only the look-ahead glides
        Vector3 p = target.transform.position + ahead;
        focusAmount = Mathf.MoveTowards(focusAmount, focused ? 1f : 0f, Time.unscaledDeltaTime / 0.8f);
        if (focusAmount > 0f) p = Vector3.Lerp(p, focus, Mathf.SmoothStep(0f, 1f, focusAmount));
        float roomX = Mathf.Max(0f, 80f + ExtraX - half * cam.aspect);
        float roomTop = Mathf.Max(0f, 45f + ExtraTop - half);
        float roomBottom = Mathf.Max(0f, 45f + ExtraBottom - half);
        float x = Mathf.Clamp(p.x, -roomX, roomX), z = Mathf.Clamp(p.z, -roomBottom, roomTop);
        place = new Vector3(x * k, home.y, z * k);
    }
}
