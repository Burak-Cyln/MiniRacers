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

    private readonly Image[] times = new Image[2];
    private readonly TMP_Text[] timeNames = new TMP_Text[2], timeNotes = new TMP_Text[2];

    // Two buttons under the board
    void BuildTimes()
    {
        const float w = 330f, h = 112f, gap = 16f;
        for (int i = 0; i < 2; i++)
        {
            RectTransform r = UiKit.Rect(i == 0 ? "Day" : "Night", board, new Vector2(0.5f, 0f), new Vector2((i - 0.5f) * (w + gap), -74f), new Vector2(w, h));
            times[i] = UiKit.Box(r, "ShopTile", UiKit.Navy);
            UiKit.Picture("Icon", r, new Vector2(0f, 0.5f), new Vector2(66f, 0f), Vector2.one * 92f, RaceManager.LoadPicture(i == 0 ? "IconSun" : "IconMoon"));
            timeNames[i] = UiKit.Label("Name", r, new Vector2(0f, 0.5f), new Vector2(216f, i == 0 ? 0f : 17f), new Vector2(196f, 50f), 38, Color.white, labels[0], false);
            if (i == 1) timeNotes[i] = UiKit.Label("Note", r, new Vector2(0f, 0.5f), new Vector2(216f, -26f), new Vector2(196f, 34f), 25, Color.white, labels[0], false);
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
            times[i].color = on ? (Color)UiKit.Gold : (Color)UiKit.Navy;
            timeNames[i].color = on ? (Color)UiKit.Brown : Color.white;
            if (timeNotes[i] != null) timeNotes[i].color = on ? (Color)UiKit.Brown : (Color)UiKit.Gold;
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
