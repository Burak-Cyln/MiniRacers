using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Makes every screen fit every display: phone, tablet, laptop, wide monitor.
// All windows are designed for 1920 x 1080. "Expand" never makes the canvas smaller than that,
// so whatever fits 1920 x 1080 fits everywhere; extra room goes to the sides (or top and bottom).
public static class ScreenFit
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        GameInput.FixEventSystems();
        foreach (CanvasScaler s in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }
    }

    // Space taken by a camera notch or rounded corners, in canvas units: x left, y bottom, z right, w top
    public static Vector4 Notch(Canvas canvas)
    {
        float k = canvas != null ? canvas.scaleFactor : 1f;
        if (k <= 0f) return Vector4.zero;
        Rect a = UnityEngine.Device.Screen.safeArea;
        float w = UnityEngine.Device.Screen.width, h = UnityEngine.Device.Screen.height;
        return new Vector4(Mathf.Max(0f, a.xMin), Mathf.Max(0f, a.yMin), Mathf.Max(0f, w - a.xMax), Mathf.Max(0f, h - a.yMax)) / k;
    }
}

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
