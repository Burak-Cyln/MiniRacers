using TMPro;
using UnityEngine;
using UnityEngine.UI;

// PLAY opens this window: one card for every track. A tap chooses it, then the difficulty window comes.
public class TrackMenu : MenuWindow
{
    class Card
    {
        public RectTransform root, tag;
        public Image frame;
        public TMP_Text name, best, button, fresh;
    }

    private readonly Card[] cards = new Card[Tracks.All.Length];

    protected override void Build()
    {
        const float gap = 26f;
        int n = cards.Length;
        float w = (AreaW - gap * (n - 1)) / n;
        float pictureW = w - 32f, pictureH = pictureW * 9f / 16f;
        for (int i = 0; i < n; i++)
        {
            Card c = new Card();
            c.root = UiKit.Rect("Track" + i, area, UiKit.Middle, new Vector2((i - (n - 1) * 0.5f) * (w + gap), 0f), new Vector2(w, AreaH));
            c.frame = UiKit.Framed(c.root, Color.white, 7f);
            Vector2 top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f);
            UiKit.Picture("Picture", c.root, top, new Vector2(0f, -16f - pictureH * 0.5f), new Vector2(pictureW, pictureH), RaceManager.LoadPicture(Tracks.All[i].card));
            c.name = UiKit.Label("Name", c.root, top, new Vector2(0f, -pictureH - 48f), new Vector2(w - 40f, 74f), 44, UiKit.Gold, style);
            c.best = UiKit.Label("Best", c.root, top, new Vector2(0f, -pictureH - 96f), new Vector2(w - 40f, 48f), 28, new Color(0.85f, 0.93f, 1f), style);
            RectTransform b = UiKit.Rect("Go", c.root, bottom, new Vector2(0f, 62f), new Vector2(290f, 90f));
            b.gameObject.AddComponent<Image>().sprite = RaceManager.LoadPicture("ShopGreen");
            c.button = UiKit.Label("Label", b, UiKit.Middle, new Vector2(0f, 3f), new Vector2(236f, 66f), 38, Color.white, style);
            c.fresh = UiKit.Tag(c.root, Vector2.one, new Vector2(-52f, -8f), new Vector2(112f, 48f), 32, style);
            c.tag = (RectTransform)c.fresh.transform.parent;
            int number = i;
            UiKit.MakeButton(c.root, () => Tap(number));
            cards[i] = c;
        }
    }

    protected override void Refresh()
    {
        title.text = Loc.T("CHOOSE A TRACK", "PİST SEÇ");
        hint.text = "";
        for (int i = 0; i < cards.Length; i++)
        {
            Card c = cards[i];
            Tracks.Track t = Tracks.All[i];
            c.name.text = t.Name;
            c.best.text = t.BestLap > 0f ? Loc.T("Best lap: ", "En iyi tur: ") + "<color=#FFD34D>" + Tracks.FormatTime(t.BestLap) + "</color>" : Loc.T("No lap time yet", "Henüz turun yok");
            c.button.text = Loc.T("RACE", "YARIŞ");
            c.fresh.text = Loc.T("NEW", "YENİ");
            c.tag.gameObject.SetActive(i > 0 && t.BestLap <= 0f);       // until the first lap there
            c.frame.color = i == Tracks.Selected ? (Color)UiKit.Gold : new Color(0.45f, 0.6f, 0.85f);
        }
    }

    void Tap(int i)
    {
        Tracks.Selected = i;
        gameObject.SetActive(false);
        MainMenu.Instance.ChooseDifficulty();
    }
}
