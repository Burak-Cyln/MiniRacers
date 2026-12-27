using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Every menu button: press and hold makes it darker, letting go on it does the action.
// Sliding the finger away before letting go cancels it.
// Unity's normal Button misses the click when the button moves/grows/wiggles under the finger;
// here the release may also be a little outside the button.
public class ClickOnPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    const float Slack = 40f;         // canvas units around the button that still count
    static readonly Color HeldTint = new Color(0.72f, 0.72f, 0.72f, 1f);

    private Button button;
    private bool held;
    private float lastPress = -1f;

    // Converts every menu button in the scene (also ones in hidden panels)
    public static void ApplyToAll()
    {
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.GetComponent<ClickOnPress>() == null) b.gameObject.AddComponent<ClickOnPress>();
    }

    void Awake()
    {
        button = GetComponent<Button>();
        // The Button stays as a holder of the OnClick list, but no longer fires by itself
        if (button != null) button.enabled = false;
    }

    void OnDisable() { if (held) SetHeld(false); }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || button == null) return;
        SetHeld(true);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!held) return;
        SetHeld(false);
        if (!Inside((RectTransform)transform, e, Slack)) return;
        if (Time.unscaledTime - lastPress < 0.15f) return;   // no double fire
        lastPress = Time.unscaledTime;
        button.onClick.Invoke();
    }

    void SetHeld(bool on)
    {
        held = on;
        foreach (Graphic g in GetComponentsInChildren<Graphic>())
            g.canvasRenderer.SetColor(on ? HeldTint : Color.white);
    }

    // Is the finger on this rectangle, or at most "slack" outside it?
    public static bool Inside(RectTransform rect, PointerEventData e, float slack)
    {
        Vector2 p;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out p)) return false;
        Rect r = rect.rect;
        return p.x > r.xMin - slack && p.x < r.xMax + slack && p.y > r.yMin - slack && p.y < r.yMax + slack;
    }
}
