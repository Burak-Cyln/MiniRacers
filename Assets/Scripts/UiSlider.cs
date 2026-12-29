using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A bar with a little tyre that is pulled left and right (volume in the settings). Built in code.
public class UiSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    private RectTransform rect, fill, knob;
    private Image fillImage;
    private Color colour;
    private Action<float> changed;   // while pulling
    private Action released;
    private float value;

    public static UiSlider Create(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color colour, Action<float> changed, Action released)
    {
        // The part that can be touched is higher than the bar
        RectTransform r = UiKit.Rect(name, parent, anchor, pos, new Vector2(size.x, size.y + 44f));
        Image hit = r.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        UiSlider s = r.gameObject.AddComponent<UiSlider>();
        s.rect = r;
        s.colour = colour;
        s.changed = changed;
        s.released = released;

        RectTransform bar = UiKit.Rect("Bar", r, UiKit.Middle, Vector2.zero, size);
        UiKit.Box(bar, "ShopTile", new Color32(14, 24, 50, 255));
        s.fill = UiKit.Rect("Fill", bar, new Vector2(0f, 0.5f), Vector2.zero, size);
        s.fill.pivot = new Vector2(0f, 0.5f);
        s.fillImage = UiKit.Box(s.fill, "ShopTile", colour);
        s.knob = UiKit.Picture("Knob", r, new Vector2(0f, 0.5f), Vector2.zero, Vector2.one * (size.y + 36f), RaceManager.LoadPicture("SliderKnob")).rectTransform;
        return s;
    }

    // Moves the bar without telling anyone
    public void Show(float v, bool on)
    {
        value = Mathf.Clamp01(v);
        float room = rect.sizeDelta.x - knob.sizeDelta.x;
        float x = knob.sizeDelta.x * 0.5f + room * value;
        knob.anchoredPosition = new Vector2(x, 0f);
        knob.localRotation = Quaternion.Euler(0f, 0f, -value * 360f);   // it rolls
        fill.sizeDelta = new Vector2(x, fill.sizeDelta.y);
        fillImage.color = on ? colour : new Color(0.42f, 0.46f, 0.56f);
    }

    public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
    public void OnPointerDown(PointerEventData e) { Pull(e); }
    public void OnDrag(PointerEventData e) { Pull(e); }
    public void OnPointerUp(PointerEventData e) { if (released != null) released(); }

    void Pull(PointerEventData e)
    {
        Vector2 p;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out p)) return;
        float room = rect.sizeDelta.x - knob.sizeDelta.x;
        float v = Mathf.Clamp01((p.x + room * 0.5f) / room);
        v = Mathf.Round(v * 20f) / 20f;       // steps of 5 %
        if (Mathf.Approximately(v, value)) return;
        if (changed != null) changed(v);
    }
}
