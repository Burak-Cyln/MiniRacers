using TMPro;
using UnityEngine;

// Two-page How to Play: page 1 the race (map), page 2 the powers.
public class HowToPages : MonoBehaviour
{
    public GameObject[] pages;
    public TMP_Text plaqueLabel;     // NEXT on page 1, CLOSE on the last page
    public GameObject prevButton;    // only on the last page

    private int page;

    void OnEnable() { Loc.Changed += Refresh; Show(0); }
    void OnDisable() { Loc.Changed -= Refresh; }

    public void Plaque()
    {
        if (page < pages.Length - 1) { MainMenu.Instance.PlayClick(); Show(page + 1); }
        else MainMenu.Instance.CloseHowTo();
    }

    public void Prev()
    {
        MainMenu.Instance.PlayClick();
        Show(Mathf.Max(0, page - 1));
    }

    void Show(int p)
    {
        page = p;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == p);
        if (prevButton != null) prevButton.SetActive(p > 0);
        Refresh();
    }

    void Refresh()
    {
        if (plaqueLabel == null) return;
        plaqueLabel.text = page < pages.Length - 1 ? Loc.T("NEXT", "İLERİ") : Loc.T("CLOSE", "KAPAT");
    }
}
