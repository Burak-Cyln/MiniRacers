using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// One difficulty bar: its word grows a little under the mouse
public class DifficultyOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TMP_Text label;
    private bool over;

    public void OnPointerEnter(PointerEventData e) { over = true; if (MainMenu.Instance != null) MainMenu.Instance.PlayHover(); }
    public void OnPointerExit(PointerEventData e) { over = false; }

    void OnDisable() { over = false; if (label != null) label.transform.localScale = Vector3.one; }

    void Update()
    {
        if (label == null) return;
        float s = Mathf.MoveTowards(label.transform.localScale.x, over ? 1.12f : 1f, Time.unscaledDeltaTime * 1.5f);
        label.transform.localScale = Vector3.one * s;
    }
}
