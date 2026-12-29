using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bottom-right EN | TR switch on the main menu.
// The chosen language sits on a golden pill that slides over when you switch.
public class LanguageButton : MonoBehaviour
{
    public TMP_Text en;
    public TMP_Text tr;

    static readonly Color Picked = new Color32(70, 35, 5, 255);
    static readonly Color Other = new Color(1f, 1f, 1f, 0.55f);

    private RectTransform pill;
    private float pillX;          // 0 = EN side, 1 = TR side
    private Transform bar;

    void Awake()
    {
        // Golden pill behind the chosen word (made here, no picture needed)
        GameObject go = new GameObject("Highlight", typeof(RectTransform), typeof(Image), typeof(Shadow));
        pill = (RectTransform)go.transform;
        pill.SetParent(transform, false);
        pill.SetSiblingIndex(0);
        pill.anchorMin = new Vector2(0f, 0f);
        pill.anchorMax = new Vector2(0.5f, 1f);
        pill.offsetMin = new Vector2(6f, 6f);
        pill.offsetMax = new Vector2(-2f, -6f);
        Image img = go.GetComponent<Image>();
        Image bg = GetComponent<Image>();
        if (bg != null) { img.sprite = bg.sprite; img.type = Image.Type.Sliced; }
        img.color = new Color32(255, 205, 60, 255);
        img.raycastTarget = false;
        go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.4f);

        // Each word exactly in the middle of its half, so in the middle of the pill too
        Half(en, 0f);
        Half(tr, 0.5f);

        bar = transform.Find("Bar");
        if (bar != null) bar.gameObject.SetActive(false);   // the pill already separates the two
        pillX = Loc.TR ? 1f : 0f;
    }

    static void Half(TMP_Text t, float from)
    {
        if (t == null) return;
        t.rectTransform.anchorMin = new Vector2(from, 0f);
        t.rectTransform.anchorMax = new Vector2(from + 0.5f, 1f);
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
    }

    void OnEnable() { Loc.Changed += Changed; Refresh(); }
    void OnDisable() { Loc.Changed -= Changed; }

    public void Toggle()
    {
        if (MainMenu.Instance != null) MainMenu.Instance.PlayClick();
        Loc.Language = Loc.TR ? 0 : 1;
    }

    void Changed()
    {
        Refresh();
        StopAllCoroutines();
        StartCoroutine(Pop(Loc.TR ? tr : en));
    }

    void Refresh()
    {
        if (en != null) { en.color = Loc.TR ? Other : Picked; en.fontSize = Loc.TR ? 28 : 34; }
        if (tr != null) { tr.color = Loc.TR ? Picked : Other; tr.fontSize = Loc.TR ? 34 : 28; }
        if (en != null) en.fontSharedMaterial = en.font.material;   // dark letters on gold: no outline
        if (tr != null) tr.fontSharedMaterial = tr.font.material;
    }

    void Update()
    {
        // Slide the pill to the chosen side
        pillX = Mathf.MoveTowards(pillX, Loc.TR ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        float k = Mathf.SmoothStep(0f, 1f, pillX);
        pill.anchorMin = new Vector2(0.5f * k, 0f);
        pill.anchorMax = new Vector2(0.5f + 0.5f * k, 1f);
        pill.offsetMin = new Vector2(Mathf.Lerp(6f, 2f, k), 6f);
        pill.offsetMax = new Vector2(Mathf.Lerp(-2f, -6f, k), -6f);
    }

    IEnumerator Pop(TMP_Text t)
    {
        if (t == null) yield break;
        for (float x = 0f; x < 0.25f; x += Time.unscaledDeltaTime)
        {
            t.transform.localScale = Vector3.one * (1f + Mathf.Sin(x / 0.25f * Mathf.PI) * 0.25f);
            yield return null;
        }
        t.transform.localScale = Vector3.one;
    }
}
