using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a button react the moment the mouse button goes DOWN.
// Unity's normal Button only fires if the mouse is released on the same button,
// which fails when the button is moving/growing/wiggling under the cursor.
public class ClickOnPress : MonoBehaviour, IPointerDownHandler
{
    private Button button;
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

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || button == null) return;
        if (Time.unscaledTime - lastPress < 0.15f) return;   // no double fire
        lastPress = Time.unscaledTime;
        button.onClick.Invoke();
    }
}
