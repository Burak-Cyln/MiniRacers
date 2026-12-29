using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The shop on the main menu, built in code. MainMenu creates it and opens it with the SHOP button.
// Three tabs: CARS (skins), EXHAUSTS and SKILLS (rewind). Left: the chosen thing, big, with its button. Right: the list.
public class ShopMenu : MonoBehaviour
{
    class Card
    {
        public Garage.Skin skin;
        public RectTransform root;
        public Image frame, coin, check;
        public TMP_Text name, price, tag;
    }

    const float BoardHeight = 900f;
    const int Columns = 4, PageSize = 8;
    const float CardW = 164f, CardH = 267f, Gap = 16f;
    const float AreaW = 1054f, AreaH = 550f, AreaY = -38f;     // free part of the board
    const float ShowW = 330f, ListW = AreaW - ShowW - 20f;     // showcase on the left, list on the right
    const float ListX = (AreaW - ListW) * 0.5f;
    const float CoinSize = 36f;

    private RectTransform board;
    private CanvasGroup group;
    private TMP_Text style, title, balance;
    private float shownCoins;
    private Coroutine opening;
    private int tab;                // 0 cars, 1 exhausts, 2 skills
    private readonly int[] page = new int[2];

    // Tabs
    private readonly Image[] tabs = new Image[3];
    private readonly TMP_Text[] tabNames = new TMP_Text[3];

    // Showcase
    private RectTransform show, rays, picture, buy;
    private Image showFrame, raysImage, pictureImage, buyImage, buyCoin;
    private TMP_Text showName, showTier, buyLabel;
    private readonly Image[] stock = new Image[RewindStock.Max];

    // Lists
    private RectTransform skillList, previous, next, dotRow;
    private Image[] dots;           // one for each page
    private readonly RectTransform[] lists = new RectTransform[2];
    private readonly Card[][] cards = new Card[2][];
    private readonly Garage.Skin[] shownIn = new Garage.Skin[2];
    private Garage.Skin shown { get { return shownIn[tab == 1 ? 1 : 0]; } }
    private bool asking;            // waiting for the second tap on the buy button
    private readonly TMP_Text[] help = new TMP_Text[7];

    static readonly Color32 Navy = new Color32(24, 42, 84, 255);
    static readonly Color32 Gold = new Color32(255, 200, 60, 255);
    static readonly Color32 Brown = new Color32(110, 55, 10, 255);
    static readonly Color32 Violet = new Color32(170, 110, 255, 255);

    public static ShopMenu Create(Transform canvas, Transform below, Sprite boardSprite, TMP_Text style)
    {
        GameObject go = new GameObject("ShopPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform root = (RectTransform)go.transform;
        root.SetParent(canvas, false);
        if (below != null && below.parent == canvas) root.SetSiblingIndex(below.GetSiblingIndex());
        Fill(root);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);   // also blocks the menu behind

        ShopMenu shop = go.AddComponent<ShopMenu>();
        shop.style = style;
        shop.group = go.GetComponent<CanvasGroup>();
        shop.Build(boardSprite);
        shop.BuildChip(canvas, root);
        go.SetActive(false);
        return shop;
    }

    // ---------------- Open / close ----------------

    public void Open() { Open(null); }

    // With "look at this one" (main menu card), or with the chosen car in front
    public void Open(Garage.Skin wanted)
    {
        MainMenu.Instance.PlayClick();
        gameObject.SetActive(true);
        tab = wanted != null && wanted.exhaust ? 1 : 0;
        for (int i = 0; i < 2; i++)     // the page with the chosen one
        {
            shownIn[i] = wanted != null && i == tab ? wanted : Garage.ChosenFrom(Items(i));
            page[i] = System.Array.IndexOf(Items(i), shownIn[i]) / PageSize;
        }
        asking = false;
        Refresh();
        if (opening != null) StopCoroutine(opening);
        opening = StartCoroutine(Show());
    }

    public void Close()
    {
        MainMenu.Instance.PlayClick();
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (GameInput.BackDown) { Close(); return; }

        // Slowly turning rays, gently floating car
        rays.Rotate(0f, 0f, -14f * Time.unscaledDeltaTime);
        picture.anchoredPosition = new Vector2(0f, PictureY + Mathf.Sin(Time.unscaledTime * 2f) * 6f);
    }

    // The counter at the top left runs up or down to the real amount (called by MainMenu, also while the shop is closed)
    public void CountCoins()
    {
        int coins = Garage.Coins;
        if (Mathf.RoundToInt(shownCoins) == coins) return;
        shownCoins = Mathf.MoveTowards(shownCoins, coins, Time.unscaledDeltaTime * Mathf.Max(150f, Mathf.Abs(coins - shownCoins) * 5f));
        balance.text = Garage.Number(Mathf.RoundToInt(shownCoins));
    }

    const float PictureY = 108f;

    void OnDisable()
    {
        if (picture != null) picture.localScale = Vector3.one;      // undo half-finished animations
        if (buy != null) buy.anchoredPosition = new Vector2(0f, BuyY);
    }

    void OnDestroy() { Loc.Changed -= Refresh; }

    static Garage.Skin[] Items(int list) { return list == 1 ? Garage.Exhausts : Garage.Skins; }

    // ---------------- Tapping ----------------

    void OpenTab(int t)
    {
        MainMenu.Instance.PlayClick();
        tab = t;
        asking = false;
        Refresh();
        StartCoroutine(Pop());
    }

    void Turn(int step)
    {
        MainMenu.Instance.PlayClick();
        page[tab] += step;
        Refresh();
    }

    // A card: shows the car on the left; one that is already yours is chosen right away
    void Tap(Card c)
    {
        MainMenu.Instance.PlayClick();
        shownIn[tab] = c.skin;
        asking = false;
        if (Garage.Owns(shown)) Garage.Select(shown);
        Refresh();
        StartCoroutine(Pop());
    }

    // The big button under the showcase
    void TapBuy()
    {
        MainMenu menu = MainMenu.Instance;
        if (tab == 2) { WatchForRewind(); return; }
        if (Garage.Owns(shown)) return;
        if (Garage.Coins < shown.price) { menu.PlayClick(); StartCoroutine(NotEnough()); return; }
        if (!asking) { asking = true; menu.PlayClick(); Refresh(); return; }

        asking = false;
        if (Garage.Buy(shown))
        {
            Garage.Select(shown);
            if (SoundBank.Get != null) menu.PlaySound(SoundBank.Get.pickup);
            StartCoroutine(Pop());
        }
        Refresh();
    }

    void WatchForRewind()
    {
        MainMenu.Instance.PlayClick();
        if (RewindStock.Full) return;
        Ads.ShowRewarded(watched =>
        {
            if (!watched) return;
            RewindStock.Add();
            if (SoundBank.Get != null) MainMenu.Instance.PlaySound(SoundBank.Get.pickup);
            Refresh();
            StartCoroutine(Pop());
        });
    }

    // ---------------- What is on the screen ----------------

    void Refresh()
    {
        if (cards[1] == null || shown == null) return;
        title.text = Loc.T("SHOP", "MAĞAZA");
        tabNames[0].text = Loc.T("CARS", "ARABALAR");
        tabNames[1].text = Loc.T("EXHAUSTS", "EGZOZLAR");
        tabNames[2].text = Loc.T("SKILLS", "YETENEKLER");
        for (int i = 0; i < 3; i++)
        {
            tabs[i].color = i == tab ? (Color)Gold : (Color)Navy;
            tabNames[i].color = i == tab ? (Color)Brown : Color.white;
        }

        bool cars = tab < 2;     // something with cards
        for (int i = 0; i < 2; i++) lists[i].gameObject.SetActive(i == tab);
        skillList.gameObject.SetActive(!cars);
        previous.gameObject.SetActive(cars && page[tab] > 0);
        next.gameObject.SetActive(cars && (page[tab] + 1) * PageSize < cards[tab].Length);
        dotRow.gameObject.SetActive(cars);
        if (cars) ShowDots(page[tab], (cards[tab].Length + PageSize - 1) / PageSize);
        showTier.gameObject.SetActive(cars);
        foreach (Image s in stock) s.gameObject.SetActive(!cars);

        if (cars) ShowCar(); else ShowRewind();
        if (cars) RefreshCards();
    }

    void ShowCar()
    {
        Color c = TierColor(shown.tier);
        showFrame.color = c;
        raysImage.color = new Color(c.r, c.g, c.b, 0.55f);
        pictureImage.sprite = Garage.Picture(shown);
        picture.sizeDelta = new Vector2(216f, 288f);
        showName.text = Loc.T(shown.en, shown.tr);
        showTier.text = TierName(shown.tier);
        showTier.color = Color.Lerp(c, Color.white, 0.25f);

        if (Garage.Owns(shown)) SetBuy(Loc.T("SELECTED", "SEÇİLİ"), "ShopGray", false);
        else if (asking) SetBuy(Loc.T("BUY?", "ALINSIN MI?"), "ShopOrange", false);
        else SetBuy(Garage.Number(shown.price), Garage.Coins >= shown.price ? "ShopGreen" : "ShopGray", true);
    }

    void ShowRewind()
    {
        showFrame.color = Violet;
        raysImage.color = new Color(0.66f, 0.43f, 1f, 0.55f);
        pictureImage.sprite = RaceManager.LoadPicture("MobileRewind");
        picture.sizeDelta = new Vector2(236f, 236f);
        showName.text = Loc.T("REWIND", "GERİ ALMA");
        for (int i = 0; i < stock.Length; i++)
            stock[i].color = i < RewindStock.Count ? Color.white : new Color(0.25f, 0.28f, 0.4f, 0.75f);
        SetBuy(RewindStock.Full ? Loc.T("FULL", "DOLU") : Loc.T("WATCH VIDEO +1", "VİDEO İZLE +1"), RewindStock.Full ? "ShopGray" : "ShopGreen", false);

        help[0].text = Loc.T("HOW DOES IT WORK?", "NASIL ÇALIŞIR?");
        help[1].text = Loc.T("3 SECONDS BACK", "3 SANİYE GERİ");
        help[2].text = Loc.T("Crashed? Turn back time and fix your mistake.", "Kaza mı yaptın? Zamanı geri al, hatanı düzelt.");
        help[3].text = Loc.T("ONCE PER RACE", "YARIŞTA 1 KEZ");
        help[4].text = Loc.T("Only you have it, your rivals do not.", "Sadece sende var, rakiplerin kullanamaz.");
        help[5].text = Loc.T("UP TO 3 IN STOCK", "EN FAZLA 3 TANE");
        help[6].text = Loc.T("Watch a video and get one more.", "Video izle, bir tane daha kazan.");
    }

    void RefreshCards()
    {
        Garage.Skin selected = Garage.ChosenFrom(Items(tab));
        for (int i = 0; i < cards[tab].Length; i++)
        {
            Card c = cards[tab][i];
            c.root.gameObject.SetActive(i / PageSize == page[tab]);
            bool owned = Garage.Owns(c.skin);
            bool here = c.skin == shown;
            c.name.text = Loc.T(c.skin.en, c.skin.tr);
            c.frame.color = here ? Color.white : TierColor(c.skin.tier);
            c.root.localScale = Vector3.one * (here ? 1.04f : 1f);
            c.check.gameObject.SetActive(c.skin == selected);
            c.coin.gameObject.SetActive(!owned);
            c.price.text = owned ? Loc.T("OWNED", "SENİN") : Garage.Number(c.skin.price);
            c.price.color = owned ? new Color32(140, 240, 140, 255) : Garage.Coins < c.skin.price ? new Color32(255, 160, 150, 255) : new Color32(255, 255, 255, 255);
            c.tag.transform.parent.gameObject.SetActive(c.skin.fresh && !owned);
            c.tag.text = Loc.T("NEW", "YENİ");

            // Coin and number stand in the middle together, however long the number is
            float words = c.price.preferredWidth, x = owned ? 0f : (CoinSize + 6f) * 0.5f;
            c.price.rectTransform.anchoredPosition = new Vector2(x, 29f);
            c.coin.rectTransform.anchoredPosition = new Vector2(x - words * 0.5f - 6f - CoinSize * 0.5f, 29f);
        }
    }

    // Where am I? The golden dot is this page
    void ShowDots(int now, int pages)
    {
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].gameObject.SetActive(pages > 1 && i < pages);
            dots[i].rectTransform.anchoredPosition = new Vector2((i - (pages - 1) * 0.5f) * 34f, 0f);
            dots[i].rectTransform.sizeDelta = new Vector2(i == now ? 30f : 18f, 18f);
            dots[i].color = i == now ? (Color)Gold : new Color(0.05f, 0.12f, 0.32f, 0.75f);
        }
    }

    void SetBuy(string text, string picture, bool withCoin)
    {
        buyLabel.text = text;
        buyImage.sprite = RaceManager.LoadPicture(picture);
        buyCoin.gameObject.SetActive(withCoin);
        buyLabel.rectTransform.offsetMin = new Vector2(withCoin ? 84f : 36f, 8f);
    }

    static string TierName(Garage.Tier t)
    {
        switch (t)
        {
            case Garage.Tier.Common: return Loc.T("COMMON", "SIRADAN");
            case Garage.Tier.Rare: return Loc.T("RARE", "NADİR");
            case Garage.Tier.Epic: return Loc.T("EPIC", "EPİK");
            case Garage.Tier.Legendary: return Loc.T("LEGENDARY", "EFSANEVİ");
        }
        return Loc.T("STARTER", "BAŞLANGIÇ");
    }

    // ---------------- Building ----------------

    const float BuyY = -212f;

    void Build(Sprite boardSprite)
    {
        board = Rect("Board", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BoardHeight * 1342f / 996f, BoardHeight));
        Image bi = board.gameObject.AddComponent<Image>();
        bi.sprite = boardSprite;
        bi.preserveAspect = true;
        if (boardSprite == null) bi.color = new Color32(25, 80, 140, 255);

        title = Label("Title", board, new Vector2(0.5f, 0.905f), new Vector2(480f, 90f), 58, Brown);
        title.fontSharedMaterial = title.font.material;   // brown on the gold ribbon, no outline

        BuildTabs();
        BuildShowcase();
        BuildCars();
        BuildSkills();

        // Bottom: page arrows under the cards
        previous = Arrow("Previous", "MobileArrowLeft", -1);
        next = Arrow("Next", "MobileArrow", 1);
        UiKit.CloseButton(board, Close);

        dotRow = Rect("Pages", board, new Vector2(0.5f, 0.5f), new Vector2(ListX, AreaY - AreaH * 0.5f - 22f), new Vector2(300f, 20f));
        dots = new Image[6];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = Box(Rect("Dot" + i, dotRow, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 18f), Art("ShopCard"), Navy);
            dots[i].pixelsPerUnitMultiplier = 2.3f;     // small and round
            dots[i].raycastTarget = false;
        }

        Loc.Changed += Refresh;
    }

    // Left of the board, one above the other
    void BuildTabs()
    {
        for (int i = 0; i < 3; i++)
        {
            int number = i;
            RectTransform r = Rect("Tab" + i, board, new Vector2(0f, 0.5f), new Vector2(-84f, AreaY + (1 - i) * 152f), new Vector2(176f, 140f));
            tabs[i] = Box(r, Art("ShopTile"), Navy);
            MakeButton(r, () => OpenTab(number));
            RectTransform icon = Rect("Icon", r, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), i < 2 ? new Vector2(69f, 92f) : new Vector2(82f, 82f));
            if (i < 2) icon.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Picture(icon, i == 0 ? Garage.Picture(Garage.Skins[0]) : i == 1 ? Garage.Picture(Garage.Exhausts[2]) : RaceManager.LoadPicture("MobileRewind"));
            tabNames[i] = Label("Name", r, new Vector2(0.5f, 0f), new Vector2(156f, 34f), 26, Color.white);
            tabNames[i].rectTransform.anchoredPosition = new Vector2(0f, 26f);
            tabNames[i].fontSharedMaterial = tabNames[i].font.material;
        }
    }

    void BuildShowcase()
    {
        show = Rect("Showcase", board, new Vector2(0.5f, 0.5f), new Vector2(-(AreaW - ShowW) * 0.5f, AreaY), new Vector2(ShowW, AreaH));
        showFrame = Box(show, Art("ShopTile"), Color.white);
        showFrame.raycastTarget = false;
        RectTransform inner = Rect("Inner", show, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShowW - 12f, AreaH - 12f));
        Box(inner, Art("ShopPanel"), Color.white).raycastTarget = false;

        RectTransform window = Rect("Window", inner, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShowW - 28f, AreaH - 28f));
        window.gameObject.AddComponent<RectMask2D>();
        rays = Rect("Rays", window, new Vector2(0.5f, 0.5f), new Vector2(0f, PictureY), new Vector2(620f, 620f));
        raysImage = Picture(rays, Art("ShopRays"));
        RectTransform shadow = Rect("Shadow", window, new Vector2(0.5f, 0.5f), new Vector2(8f, PictureY - 14f), new Vector2(270f, 330f));
        Image si = Picture(shadow, Art("ShopGlow"));
        si.preserveAspect = false;
        si.color = new Color(0f, 0f, 0f, 0.5f);

        picture = Rect("Picture", show, new Vector2(0.5f, 0.5f), new Vector2(0f, PictureY), new Vector2(216f, 288f));
        pictureImage = Picture(picture, null);

        showName = Label("Name", show, new Vector2(0.5f, 0.5f), new Vector2(ShowW - 36f, 56f), 44, Color.white);
        showName.rectTransform.anchoredPosition = new Vector2(0f, -86f);
        showTier = Label("Tier", show, new Vector2(0.5f, 0.5f), new Vector2(ShowW - 36f, 36f), 27, Color.white);
        showTier.rectTransform.anchoredPosition = new Vector2(0f, -130f);
        for (int i = 0; i < stock.Length; i++)
            stock[i] = Picture(Rect("Stock" + i, show, new Vector2(0.5f, 0.5f), new Vector2((i - (stock.Length - 1) * 0.5f) * 62f, -134f), Vector2.one * 54f), RaceManager.LoadPicture("MobileRewind"));

        buy = Rect("Buy", show, new Vector2(0.5f, 0.5f), new Vector2(0f, BuyY), new Vector2(290f, 92f));
        buyImage = buy.gameObject.AddComponent<Image>();
        MakeButton(buy, TapBuy);
        buyCoin = Picture(Rect("Coin", buy, new Vector2(0f, 0.5f), new Vector2(62f, 2f), Vector2.one * 52f), RaceManager.LoadPicture("Coin"));
        buyLabel = Label("Label", buy, new Vector2(0.5f, 0.5f), Vector2.zero, 38, Color.white);
        Fill(buyLabel.rectTransform);
        buyLabel.rectTransform.offsetMax = new Vector2(-36f, -4f);
    }

    void BuildCars()
    {
        for (int l = 0; l < 2; l++)
        {
            lists[l] = Rect(l == 0 ? "Cars" : "Exhausts", board, new Vector2(0.5f, 0.5f), new Vector2(ListX, AreaY), new Vector2(ListW, AreaH));
            cards[l] = new Card[Items(l).Length];
            for (int i = 0; i < cards[l].Length; i++) cards[l][i] = MakeCard(lists[l], Items(l)[i], i);
        }
    }

    Card MakeCard(Transform list, Garage.Skin skin, int i)
    {
        Card c = new Card();
        c.skin = skin;
        int col = i % PageSize % Columns, row = i % PageSize / Columns;
        c.root = Rect(c.skin.id, list, new Vector2(0.5f, 0.5f),
            new Vector2((col - (Columns - 1) * 0.5f) * (CardW + Gap), (0.5f - row) * (CardH + Gap)), new Vector2(CardW, CardH));
        c.frame = Box(c.root, Art("ShopTile"), TierColor(c.skin.tier));
        MakeButton(c.root, () => Tap(c));
        RectTransform inner = Rect("Inner", c.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardW - 10f, CardH - 10f));
        Box(inner, Art("ShopPanel"), Color.white).raycastTarget = false;

        // Light in the colour of the class behind the car
        Image glow = Picture(Rect("Glow", c.root, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(158f, 176f)), Art("ShopGlow"));
        Color tier = TierColor(c.skin.tier);
        glow.preserveAspect = false;
        glow.color = new Color(tier.r, tier.g, tier.b, 0.55f);
        Picture(Rect("Car", c.root, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(120f, 160f)), Garage.Picture(c.skin));

        c.name = Label("Name", c.root, new Vector2(0.5f, 0f), new Vector2(CardW - 18f, 34f), 25, Color.white);
        c.name.rectTransform.anchoredPosition = new Vector2(0f, 66f);
        c.price = Label("Price", c.root, new Vector2(0.5f, 0f), new Vector2(100f, 47f), 28, Color.white);
        c.coin = Picture(Rect("Coin", c.root, new Vector2(0.5f, 0f), new Vector2(-48f, 29f), Vector2.one * CoinSize), RaceManager.LoadPicture("Coin"));
        c.check = Picture(Rect("Check", c.root, new Vector2(1f, 1f), new Vector2(-18f, -18f), Vector2.one * 50f), Art("ShopCheck"));
        c.tag = UiKit.Tag(c.root, new Vector2(1f, 1f), new Vector2(-28f, -16f), new Vector2(74f, 34f), 23f, style);
        return c;
    }

    void BuildSkills()
    {
        skillList = Rect("Skills", board, new Vector2(0.5f, 0.5f), new Vector2(ListX, AreaY), new Vector2(ListW, AreaH));
        Box(skillList, Art("ShopTile"), Violet).raycastTarget = false;
        RectTransform inner = Rect("Inner", skillList, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ListW - 12f, AreaH - 12f));
        Box(inner, Art("ShopPanel"), Color.white).raycastTarget = false;

        help[0] = Label("Question", skillList, new Vector2(0.5f, 1f), new Vector2(ListW - 80f, 60f), 42, Gold);
        help[0].rectTransform.anchoredPosition = new Vector2(0f, -56f);
        for (int i = 0; i < 3; i++)
        {
            RectTransform row = Rect("Row" + i, skillList, new Vector2(0.5f, 1f), new Vector2(0f, -170f - i * 142f), new Vector2(ListW - 56f, 126f));
            Box(row, Art("ShopTile"), new Color32(44, 66, 124, 255)).raycastTarget = false;
            RectTransform dot = Rect("Number", row, new Vector2(0f, 0.5f), new Vector2(66f, 0f), Vector2.one * 80f);
            Box(dot, Art("ShopTile"), Gold).raycastTarget = false;
            TMP_Text n = Label("Text", dot, new Vector2(0.5f, 0.5f), new Vector2(70f, 70f), 46, Brown);
            n.text = (i + 1).ToString();
            n.fontSharedMaterial = n.font.material;
            for (int k = 0; k < 2; k++)
            {
                TMP_Text t = Label(k == 0 ? "Head" : "Line", row, new Vector2(0.5f, 0.5f), Vector2.zero, k == 0 ? 33 : 26, k == 0 ? Color.white : new Color(0.8f, 0.88f, 1f));
                Fill(t.rectTransform);
                t.rectTransform.offsetMin = new Vector2(126f, k == 0 ? 62f : 14f);
                t.rectTransform.offsetMax = new Vector2(-20f, k == 0 ? -12f : -64f);
                t.alignment = TextAlignmentOptions.Left;
                help[1 + i * 2 + k] = t;
            }
        }
    }

    RectTransform Arrow(string name, string picture, int step)
    {
        RectTransform r = Rect(name, board, new Vector2(0.5f, 0.06f), new Vector2(ListX + step * 62f, 0f), new Vector2(100f, 100f));
        Picture(r, RaceManager.LoadPicture(picture)).raycastTarget = true;
        MakeButton(r, () => Turn(step));
        return r;
    }

    // Coin counter at the top left of the menu, also visible over the shop
    void BuildChip(Transform canvas, RectTransform root)
    {
        Transform there = canvas.Find("CoinChip");      // already in the scene?
        if (there == null) there = MakeChip(canvas, style);
        there.SetAsLastSibling();
        there.SetSiblingIndex(root.GetSiblingIndex() + 1);   // right after the shop, so it is seen over it
        balance = there.Find("Amount").GetComponent<TMP_Text>();
        shownCoins = Garage.Coins;
        balance.text = Garage.Number(Garage.Coins);
    }

    public static Transform MakeChip(Transform canvas, TMP_Text style)
    {
        RectTransform chip = Rect("CoinChip", canvas, new Vector2(0f, 1f), new Vector2(30f, -28f), new Vector2(260f, 76f));
        chip.pivot = new Vector2(0f, 1f);
        chip.gameObject.AddComponent<KeepOffNotch>();
        Box(chip, Art("ShopTile"), Gold).raycastTarget = false;
        Box(Rect("Inner", chip, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 66f)), Art("ShopPanel"), Color.white).raycastTarget = false;
        Picture(Rect("Coin", chip, new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(56f, 56f)), RaceManager.LoadPicture("Coin"));
        TMP_Text amount = UiKit.Label("Amount", chip, UiKit.Middle, new Vector2(30f, 0f), new Vector2(166f, 63f), 38, Color.white, style);
        amount.text = Garage.Number(Garage.Coins);
        return chip;
    }

    static Sprite Art(string name) { return RaceManager.LoadPicture(name); }

    static Image Picture(RectTransform r, Sprite sprite)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    public static Color TierColor(Garage.Tier t)
    {
        switch (t)
        {
            case Garage.Tier.Common: return new Color32(150, 175, 205, 255);
            case Garage.Tier.Rare: return new Color32(40, 170, 255, 255);
            case Garage.Tier.Epic: return new Color32(190, 80, 255, 255);
            case Garage.Tier.Legendary: return new Color32(255, 190, 40, 255);
        }
        return new Color32(110, 200, 110, 255);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static void Fill(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image Box(RectTransform r, Sprite sprite, Color color)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        return img;
    }

    static void MakeButton(RectTransform r, UnityEngine.Events.UnityAction action)
    {
        Button b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(action);
        r.gameObject.AddComponent<ClickOnPress>();
    }

    TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 size, float fontSize, Color color)
    {
        RectTransform r = Rect(name, parent, anchor, Vector2.zero, size);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (style != null) { t.font = style.font; t.fontSharedMaterial = style.fontSharedMaterial; }
        t.enableAutoSizing = true;
        t.fontSizeMin = fontSize * 0.5f;
        t.fontSizeMax = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // ---------------- Animations ----------------

    IEnumerator Show()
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

    // The picture on the left jumps
    IEnumerator Pop()
    {
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            picture.localScale = Vector3.one * (1f + Mathf.Sin(t / 0.3f * Mathf.PI) * 0.14f);
            yield return null;
        }
        picture.localScale = Vector3.one;
    }

    // Not enough coins: the button says so and shakes
    IEnumerator NotEnough()
    {
        SetBuy(Loc.T("NOT ENOUGH", "YETERSİZ"), "ShopRed", false);
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            buy.anchoredPosition = new Vector2(Mathf.Sin(t * 50f) * 9f * (1f - t / 0.4f), BuyY);
            yield return null;
        }
        buy.anchoredPosition = new Vector2(0f, BuyY);
        yield return new WaitForSecondsRealtime(0.6f);
        Refresh();
    }
}
