using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lively menu button: grows and wiggles on hover (hover picture), squashes on click.
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    public Sprite normal;
    public Sprite hover;
    public float hoverScale = 1.08f;

    private Image image;
    private bool over;
    private float pressTime = -10f;
    private float hoverTime;

    void Awake()
    {
        image = GetComponent<Image>();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        over = true;
        hoverTime = Time.unscaledTime;
        if (hover != null) image.sprite = hover;
        if (MainMenu.Instance != null) MainMenu.Instance.PlayHover();
    }

    public void OnPointerExit(PointerEventData e)
    {
        over = false;
        if (normal != null) image.sprite = normal;
    }

    public void OnPointerDown(PointerEventData e)
    {
        pressTime = Time.unscaledTime;
    }

    void Update()
    {
        float target = over ? hoverScale : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 12f);

        // Click: quick squash and back
        float p = (Time.unscaledTime - pressTime) / 0.2f;
        if (p < 1f) s *= 1f - Mathf.Sin(p * Mathf.PI) * 0.12f;
        transform.localScale = Vector3.one * s;

        // Short wiggle when the mouse arrives
        float w = Time.unscaledTime - hoverTime;
        float angle = over && w < 0.4f ? Mathf.Sin(w * 40f) * 3f * (1f - w / 0.4f) : 0f;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
