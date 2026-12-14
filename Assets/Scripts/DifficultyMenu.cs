using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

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
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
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
