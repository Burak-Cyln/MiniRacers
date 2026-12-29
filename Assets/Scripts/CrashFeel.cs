using UnityEngine;
using UnityEngine.UI;

// How a crash of the player feels: the camera shakes, the phone vibrates, hard hits flash red at the
// edges of the screen. CarEffects calls Hit; the shaking and the vibration can be switched off in the settings.
public class CrashFeel : MonoBehaviour
{
    const float Soft = 3f, Hard = 15f;   // m/s straight into the other thing
    const float FlashTime = 0.45f;

    private static CrashFeel instance;
    private Image edge;
    private float left, power;

    // speed = how fast the car drove INTO something (sliding along a wall is slow, however fast the car is)
    public static void Hit(float speed)
    {
        float k = Mathf.InverseLerp(Soft, Hard, speed);
        if (k <= 0f) return;
        TrackCamera.Shake(Mathf.Lerp(0.3f, 1f, k));
        if (k > 0.55f) Haptics.Heavy();
        else if (k > 0.2f) Haptics.Medium();
        else Haptics.Light();
        if (k > 0.3f) Flash(k);
    }

    static void Flash(float k)
    {
        if (instance == null)
        {
            RaceManager rm = RaceManager.Instance;
            if (rm == null || rm.centerText == null) return;
            RectTransform r = UiKit.Rect("CrashEdge", rm.centerText.transform.parent, UiKit.Middle, Vector2.zero, Vector2.zero);
            UiKit.Fill(r);
            r.SetAsFirstSibling();   // under the panels and buttons
            instance = r.gameObject.AddComponent<CrashFeel>();
            instance.edge = r.gameObject.AddComponent<Image>();
            instance.edge.sprite = RaceManager.LoadPicture("CrashEdge");
            instance.edge.raycastTarget = false;
        }
        instance.left = FlashTime;
        instance.power = k;
    }

    void Update()
    {
        left = Mathf.Max(0f, left - Time.unscaledDeltaTime);
        float k = left / FlashTime;
        edge.enabled = k > 0f;
        edge.color = new Color(1f, 0.22f, 0.12f, k * k * 0.75f * power);
    }

    void OnDestroy() { if (instance == this) instance = null; }
}
