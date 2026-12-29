using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small helpers for windows and buttons that are built in code
public static class UiKit
{
    public static readonly Color32 Navy = new Color32(24, 42, 84, 255);
    public static readonly Color32 Row = new Color32(44, 66, 124, 255);
    public static readonly Color32 Gold = new Color32(255, 200, 60, 255);
    public static readonly Color32 Brown = new Color32(110, 55, 10, 255);

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

    public static void Fill(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // Stretching box (ShopTile = coloured frame, ShopPanel = dark inside)
    public static Image Box(RectTransform r, string picture, Color color)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = RaceManager.LoadPicture(picture);
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Coloured frame with a dark inside
    public static Image Framed(RectTransform r, Color frame, float border)
    {
        Image f = Box(r, "ShopTile", frame);
        RectTransform inner = Rect("Inner", r, Middle, Vector2.zero, Vector2.zero);
        Fill(inner);
        inner.offsetMin = Vector2.one * border;
        inner.offsetMax = -Vector2.one * border;
        Box(inner, "ShopPanel", Color.white);
        return f;
    }

    public static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite)
    {
        Image img = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // The whole rectangle can be tapped (press and let go, see ClickOnPress)
    // Also for buttons that are already in the scene: they get this action instead of their old one
    public static void MakeButton(RectTransform r, UnityEngine.Events.UnityAction action)
    {
        Image hit = r.GetComponent<Image>();
        if (hit == null) { hit = r.gameObject.AddComponent<Image>(); hit.color = Color.clear; }
        hit.raycastTarget = true;
        Button b = r.GetComponent<Button>();
        if (b == null) b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick = new Button.ButtonClickedEvent();
        if (action != null) b.onClick.AddListener(action);
        if (r.GetComponent<ClickOnPress>() == null) r.gameObject.AddComponent<ClickOnPress>();
    }

    // Changes the background of a button from the scene (<picture>Hover is for the mouse).
    // The colour tells what it does: green = play, orange = shop, blue = help and menu, red = leave
    public static void Paint(Transform button, string picture)
    {
        Sprite normal = RaceManager.LoadPicture(picture);
        if (normal == null) return;
        button.GetComponent<Image>().sprite = normal;
        MenuButton lively = button.GetComponent<MenuButton>();
        if (lively != null) { lively.normal = normal; lively.hover = RaceManager.LoadPicture(picture + "Hover"); }
    }

    // Round red X on the top right corner of a board, like on the difficulty window
    public static void CloseButton(RectTransform board, UnityEngine.Events.UnityAction action)
    {
        RectTransform r = Rect("Close", board, new Vector2(0.945f, 0.832f), Vector2.zero, Vector2.one * 116f);
        r.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture("ButtonClose");
        MakeButton(r, action);
    }

    // Small red tag, for example NEW
    public static TMP_Text Tag(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float letters, TMP_Text style)
    {
        RectTransform r = Rect("Tag", parent, anchor, pos, size);
        r.localRotation = Quaternion.Euler(0f, 0f, 8f);
        Box(r, "ShopTile", new Color32(232, 48, 72, 255));
        return Label("Text", r, Middle, new Vector2(0f, 1f), new Vector2(size.x - 12f, letters * 1.65f), letters, Color.white, style);
    }

    // The box has to be 1.65 times as high as the letters, otherwise they become smaller (this font has very high lines)
    public static TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float letters, Color color, TMP_Text style, bool outline = true)
    {
        TextMeshProUGUI t = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (style != null)
        {
            t.font = style.font;
            t.fontSharedMaterial = outline ? style.fontSharedMaterial : style.font.material;
        }
        t.enableAutoSizing = true;
        t.fontSizeMin = letters * 0.5f;
        t.fontSizeMax = letters;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}

// A window of the main menu: dark background, golden board, title and a red X. Closes with ESC too.
public abstract class MenuWindow : MonoBehaviour
{
    protected const float BoardHeight = 900f;
    protected const float AreaW = 1054f, AreaH = 550f, AreaY = -38f;   // free part of the board

    protected RectTransform board, area;
    protected TMP_Text style, title, hint;
    private CanvasGroup group;
    private Coroutine opening;

    // "above" = the window that comes right after this one in the canvas
    public static T Create<T>(Transform above, Sprite boardSprite, TMP_Text style) where T : MenuWindow
    {
        GameObject go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform root = (RectTransform)go.transform;
        root.SetParent(above.parent, false);
        root.SetSiblingIndex(above.GetSiblingIndex());
        UiKit.Fill(root);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);   // also blocks the menu behind

        T w = go.AddComponent<T>();
        w.style = style;
        w.group = go.GetComponent<CanvasGroup>();
        w.board = UiKit.Rect("Board", root, UiKit.Middle, Vector2.zero, new Vector2(BoardHeight * 1342f / 996f, BoardHeight));
        Image bi = w.board.gameObject.AddComponent<Image>();
        bi.sprite = boardSprite;
        bi.preserveAspect = true;
        w.title = UiKit.Label("Title", w.board, new Vector2(0.5f, 0.905f), Vector2.zero, new Vector2(480f, 90f), 58, UiKit.Brown, style, false);
        w.area = UiKit.Rect("Area", w.board, UiKit.Middle, new Vector2(0f, AreaY), new Vector2(AreaW, AreaH));
        w.hint = UiKit.Label("Hint", w.board, UiKit.Middle, new Vector2(0f, AreaY - AreaH * 0.5f - 21f), new Vector2(AreaW, 34f), 26, new Color(0.85f, 0.93f, 1f), style);
        w.Build();
        UiKit.CloseButton(w.board, () => w.Close());
        Loc.Changed += w.Refresh;
        go.SetActive(false);
        return w;
    }

    protected abstract void Build();
    protected abstract void Refresh();

    public void Open()
    {
        MainMenu.Instance.PlayClick();
        gameObject.SetActive(true);
        Refresh();
        if (opening != null) StopCoroutine(opening);
        opening = StartCoroutine(Show());
    }

    public virtual void Close()
    {
        MainMenu.Instance.PlayClick();
        gameObject.SetActive(false);
    }

    protected virtual void Update() { if (GameInput.BackDown) Close(); }
    void OnDestroy() { Loc.Changed -= Refresh; }

    System.Collections.IEnumerator Show()
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.25f;
            group.alpha = k;
            board.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0.85f, 1.03f, k / 0.7f) : Mathf.Lerp(1.03f, 1f, (k - 0.7f) / 0.3f));
            yield return null;
        }
        group.alpha = 1f;
        board.localScale = Vector3.one;
    }

    protected System.Collections.IEnumerator Pop(RectTransform r)
    {
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            r.localScale = Vector3.one * (1f + Mathf.Sin(t / 0.3f * Mathf.PI) * 0.12f);
            yield return null;
        }
        r.localScale = Vector3.one;
    }
}
