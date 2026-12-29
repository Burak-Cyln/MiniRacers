using UnityEngine;

// Put on something in a screen corner: moves it in when there is a notch on that side.
public class KeepOffNotch : MonoBehaviour
{
    private RectTransform rect;
    private Canvas canvas;
    private Vector2 home;

    void Start()
    {
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        home = rect.anchoredPosition;
    }

    void LateUpdate()
    {
        rect.anchoredPosition = home + Offset(rect, canvas);
    }

    public static Vector2 Offset(RectTransform r, Canvas canvas)
    {
        Vector4 n = ScreenFit.Notch(canvas);
        float x = r.anchorMin.x < 0.25f ? n.x : r.anchorMin.x > 0.75f ? -n.z : 0f;
        float y = r.anchorMin.y < 0.25f ? n.y : r.anchorMin.y > 0.75f ? -n.w : 0f;
        return new Vector2(x, y);
    }
}
