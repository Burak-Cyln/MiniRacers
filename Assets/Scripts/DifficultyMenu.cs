using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Difficulty window opened by PLAY. Picking one starts the race.
public class DifficultyMenu : MonoBehaviour
{
    public RectTransform board;
    public CanvasGroup group;
    public TMP_Text[] labels = new TMP_Text[3];

    private bool chosen;

    public void Open()
    {
        chosen = false;
        if (times[0] == null) BuildTimes();
        ShowTimes();
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Show());
    }

    public void Close()
    {
        if (chosen) return;
        MainMenu.Instance.PlayClick();
        gameObject.SetActive(false);
    }

    public void Choose(int level)
    {
        if (chosen) return;
        chosen = true;
        GameSettings.Difficulty = level;
        MainMenu.Instance.PlayClick();
        if (labels[level] != null) StartCoroutine(Pop(labels[level].transform));
        MainMenu.Instance.StartGame();
    }

    void Update()
    {
        if (GameInput.BackDown) Close();
    }

    // ---------------- Day or night ----------------

    private readonly Image[] times = new Image[2], timeChecks = new Image[2];
    private readonly TMP_Text[] timeNames = new TMP_Text[2], timeNotes = new TMP_Text[2];

    // Two buttons under the board
    void BuildTimes()
    {
        // As wide as the board together, framed like the cards in the settings: the chosen one is golden
        const float w = 478f, h = 118f, gap = 18f;
        for (int i = 0; i < 2; i++)
        {
            RectTransform r = UiKit.Rect(i == 0 ? "Day" : "Night", board, new Vector2(0.494f, 0f), new Vector2((i - 0.5f) * (w + gap), -72f), new Vector2(w, h));
            times[i] = UiKit.Framed(r, UiKit.Navy, 7f);
            UiKit.Picture("Icon", r, new Vector2(0f, 0.5f), new Vector2(84f, 0f), Vector2.one * 88f, RaceManager.LoadPicture(i == 0 ? "IconSun" : "IconMoon"));
            timeNames[i] = UiKit.Label("Name", r, new Vector2(0f, 0.5f), new Vector2(258f, i == 0 ? 2f : 19f), new Vector2(230f, 66f), 40, Color.white, labels[0], false);
            if (i == 1) timeNotes[i] = UiKit.Label("Note", r, new Vector2(0f, 0.5f), new Vector2(258f, -24f), new Vector2(230f, 45f), 27, Color.white, labels[0], false);
            timeChecks[i] = UiKit.Picture("Check", r, new Vector2(1f, 0.5f), new Vector2(-54f, 0f), Vector2.one * 58f, RaceManager.LoadPicture("ShopCheck"));
            bool night = i == 1;
            UiKit.MakeButton(r, () => { MainMenu.Instance.PlayClick(); GameSettings.Night = night; ShowTimes(); });
        }
    }

    void ShowTimes()
    {
        timeNames[0].text = Loc.T("DAY", "GÜNDÜZ");
        timeNames[1].text = Loc.T("NIGHT", "GECE");
        timeNotes[1].text = Loc.T("+20% coins", "+%20 coin");
        for (int i = 0; i < 2; i++)
        {
            bool on = GameSettings.Night == (i == 1);
            times[i].color = on ? (Color)UiKit.Gold : new Color(0.45f, 0.6f, 0.85f);
            timeChecks[i].gameObject.SetActive(on);
            timeNames[i].color = on ? (Color)UiKit.Gold : Color.white;
            if (timeNotes[i] != null) timeNotes[i].color = new Color(0.55f, 0.95f, 0.55f);
        }
    }

    IEnumerator Show()
    {
        for (float t = 0f; t <= 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.25f;
            if (group != null) group.alpha = k;
            // small pop: 0.85 -> 1.03 -> 1
            float s = k < 0.7f ? Mathf.Lerp(0.85f, 1.03f, k / 0.7f) : Mathf.Lerp(1.03f, 1f, (k - 0.7f) / 0.3f);
            board.localScale = Vector3.one * s;
            yield return null;
        }
        if (group != null) group.alpha = 1f;
        board.localScale = Vector3.one;
    }

    IEnumerator Pop(Transform t)
    {
        for (float x = 0f; x < 0.2f; x += Time.unscaledDeltaTime)
        {
            t.localScale = Vector3.one * (1f + Mathf.Sin(x / 0.2f * Mathf.PI) * 0.15f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
