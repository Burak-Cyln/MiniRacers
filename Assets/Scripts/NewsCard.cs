using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu, right side: the new cars and exhausts take turns on a card. A tap opens the shop right at that one.
// When all new ones are bought it shows the others, and when nothing is left to buy the card is gone.
public class NewsCard : MonoBehaviour
{
    const float Each = 4.5f;            // seconds for one
    const float W = 236f, H = 322f;

    [SerializeField] private RectTransform card, rays, picture;
    [SerializeField] private Image frame, raysImage, pictureImage, coin;
    [SerializeField] private TMP_Text words, price, ribbon;
    private readonly List<Garage.Skin> list = new List<Garage.Skin>();
    private Garage.Skin shown;
    private float since = -100f;
    private int turn = -1;

    // under = the first window of the menu, which has to stay in front of the card
    public static NewsCard Create(Transform under, TMP_Text style)
    {
        RectTransform root = UiKit.Rect("NewsCard", under.parent, Vector2.one, new Vector2(-30f - W * 0.5f, -178f - H * 0.5f), new Vector2(W, H));
        root.SetSiblingIndex(under.GetSiblingIndex());
        root.gameObject.AddComponent<KeepOffNotch>();
        NewsCard n = root.gameObject.AddComponent<NewsCard>();
        n.Build(root, style);
        n.Show(Garage.Skins[Garage.Skins.Length - 1]);     // only until the first turn (and in the editor)
        return n;
    }

    // The menu: a tap opens the shop at the shown one
    public void Connect(ShopMenu shop)
    {
        UiKit.MakeButton(card, () => { if (shown != null) shop.Open(shown); });
        card.localScale = Vector3.zero;      // pops in later
    }

    void Build(RectTransform root, TMP_Text style)
    {
        card = UiKit.Rect("Card", root, UiKit.Middle, Vector2.zero, new Vector2(W, H));
        frame = UiKit.Framed(card, Color.white, 6f);
        RectTransform window = UiKit.Rect("Window", card, UiKit.Middle, new Vector2(0f, 38f), new Vector2(W - 28f, H - 104f));
        window.gameObject.AddComponent<RectMask2D>();
        raysImage = UiKit.Picture("Rays", window, UiKit.Middle, Vector2.zero, Vector2.one * 400f, RaceManager.LoadPicture("ShopRays"));
        rays = raysImage.rectTransform;
        pictureImage = UiKit.Picture("Picture", card, UiKit.Middle, Vector2.zero, new Vector2(156f, 208f), null);
        picture = pictureImage.rectTransform;
        words = UiKit.Label("Name", card, new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(W - 30f, 50f), 30, Color.white, style);
        price = UiKit.Label("Price", card, new Vector2(0.5f, 0f), new Vector2(0f, 33f), new Vector2(120f, 50f), 30, UiKit.Gold, style);
        coin = UiKit.Picture("Coin", card, new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * 38f, RaceManager.LoadPicture("Coin"));
        ribbon = UiKit.Tag(card, Vector2.one, new Vector2(-42f, -10f), new Vector2(104f, 44f), 30, style);
    }

    void OnEnable() { Loc.Changed += Write; }
    void OnDisable() { Loc.Changed -= Write; }

    void Update()
    {
        float age = Time.unscaledTime - since;
        if (Time.timeSinceLevelLoad < 1.1f) return;       // after the buttons have come in
        if (age > Each) { Next(); age = 0f; }
        if (shown == null) return;

        // Pops in with every new one, then the car floats
        float k = Mathf.Clamp01(age / 0.35f);
        card.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0.86f, 1.05f, k / 0.7f) : Mathf.Lerp(1.05f, 1f, (k - 0.7f) / 0.3f));
        picture.anchoredPosition = new Vector2(0f, 40f + Mathf.Sin(Time.unscaledTime * 2.2f) * 5f);
        rays.Rotate(0f, 0f, -16f * Time.unscaledDeltaTime);
    }

    void Next()
    {
        since = Time.unscaledTime;
        Collect(true);
        if (list.Count == 0) Collect(false);
        turn++;
        Show(list.Count > 0 ? list[turn % list.Count] : null);
    }

    void Show(Garage.Skin s)
    {
        shown = s;
        card.gameObject.SetActive(shown != null);
        if (shown == null) return;

        Color c = ShopMenu.TierColor(shown.tier);
        frame.color = c;
        raysImage.color = new Color(c.r, c.g, c.b, 0.55f);
        pictureImage.sprite = Garage.Picture(shown);
        Write();
    }

    // Not bought yet: car, exhaust, car, exhaust...
    void Collect(bool fresh)
    {
        list.Clear();
        int n = Mathf.Max(Garage.Skins.Length, Garage.Exhausts.Length);
        for (int i = n - 1; i >= 0; i--)       // the most special ones first
        {
            if (i < Garage.Skins.Length) Add(Garage.Skins[i], fresh);
            if (i < Garage.Exhausts.Length) Add(Garage.Exhausts[i], fresh);
        }
    }

    void Add(Garage.Skin s, bool fresh) { if (!Garage.Owns(s) && (s.fresh || !fresh)) list.Add(s); }

    void Write()
    {
        if (shown == null) return;
        words.text = Loc.T(shown.en, shown.tr);
        price.text = Garage.Number(shown.price);
        ribbon.text = shown.fresh ? Loc.T("NEW", "YENİ") : Loc.T("SHOP", "MAĞAZA");
        float w = price.preferredWidth;
        price.rectTransform.anchoredPosition = new Vector2(22f, 33f);
        coin.rectTransform.anchoredPosition = new Vector2(22f - w * 0.5f - 27f, 33f);
    }
}
