using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tools > Build Results Buttons (GameScreen):
//  - MAIN MENU / PLAY AGAIN buttons under the results table
//  - results table text fits the dark area of the frame
//  - power circle a bit lower, its key label (SPACE) moved next to the circle instead of on it
public static class RaceUISetup
{
    [MenuItem("Tools/Build Results Buttons")]
    static void Build()
    {
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        if (rm == null || rm.resultsPanel == null) { Debug.LogWarning("Open the GameScreen scene first."); return; }
        Transform canvas = rm.resultsPanel.transform.parent;

        // ---- Results text inside the dark area (below the checkered banner) ----
        if (rm.resultsText != null)
        {
            RectTransform tr = rm.resultsText.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, -40f);
            tr.sizeDelta = new Vector2(630f, 430f);
            UiStyle.Apply(rm.resultsText, UiStyle.Text);
            rm.resultsText.fontSize = 30;
            rm.resultsText.alignment = TextAlignmentOptions.TopLeft;
            rm.resultsText.lineSpacing = 4f;
            EditorUtility.SetDirty(rm.resultsText);
        }

        // ---- Buttons ----
        Transform old = canvas.Find("ResultsButtons");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject row = new GameObject("ResultsButtons", typeof(RectTransform));
        RectTransform rr = (RectTransform)row.transform;
        rr.SetParent(canvas, false);
        RectTransform panel = (RectTransform)rm.resultsPanel.transform;
        rr.anchorMin = rr.anchorMax = panel.anchorMin;
        rr.anchoredPosition = panel.anchoredPosition + new Vector2(0f, -panel.sizeDelta.y * 0.5f - 58f);
        rr.sizeDelta = new Vector2(760f, 100f);

        Sprite normal = Load("Assets/img/Menu/Button.png");
        Sprite hover = Load("Assets/img/Menu/ButtonHover.png");
        MakeButton(rr, "MenuButton", "MAIN MENU", "ANA MENÜ", normal, hover, new Vector2(-190f, 0f), rm.GoToMenu);
        MakeButton(rr, "AgainButton", "PLAY AGAIN", "TEKRAR OYNA", normal, hover, new Vector2(190f, 0f), rm.PlayAgain);
        rm.resultsButtons = row;

        // Buttons need an EventSystem to be clickable (the race scene had none)
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        row.SetActive(false);

        // ---- Power circle + key label ----
        PowerManager pm = Object.FindFirstObjectByType<PowerManager>();
        if (pm != null && pm.itemIcon != null)
        {
            RectTransform slot = (RectTransform)pm.itemIcon.transform.parent;
            slot.anchoredPosition = new Vector2(slot.anchoredPosition.x, -8f);
            EditorUtility.SetDirty(slot);
        }
        if (pm != null && pm.itemText != null)
        {
            RectTransform t = pm.itemText.rectTransform;
            t.anchorMin = t.anchorMax = new Vector2(1f, 0.5f);
            t.pivot = new Vector2(0f, 0.5f);
            t.anchoredPosition = new Vector2(6f, -6f);
            t.sizeDelta = new Vector2(170f, 50f);
            UiStyle.Apply(pm.itemText, UiStyle.Heading);
            pm.itemText.fontSize = 40;
            pm.itemText.alignment = TextAlignmentOptions.MidlineLeft;
            pm.itemText.textWrappingMode = TextWrappingModes.NoWrap;
            EditorUtility.SetDirty(pm.itemText);
        }

        EditorUtility.SetDirty(rm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Results buttons built.");
    }

    static void MakeButton(RectTransform parent, string name, string en, string tr, Sprite normal, Sprite hover, Vector2 pos, UnityAction action)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(340f, 102f);
        Image img = go.GetComponent<Image>();
        img.sprite = normal;
        img.preserveAspect = true;
        Button b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(b.onClick, action);
        MenuButton mb = go.AddComponent<MenuButton>();
        mb.normal = normal;
        mb.hover = hover;
        go.AddComponent<ClickOnPress>();   // fires on press, even while the button wiggles

        GameObject l = new GameObject("Label", typeof(RectTransform));
        RectTransform lr = (RectTransform)l.transform;
        lr.SetParent(r, false);
        lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
        lr.offsetMin = new Vector2(20f, 8f); lr.offsetMax = new Vector2(-20f, -8f);
        TextMeshProUGUI t = l.AddComponent<TextMeshProUGUI>();
        UiStyle.Apply(t, UiStyle.Heading);
        t.text = en;
        t.fontSize = 34;
        t.enableAutoSizing = true; t.fontSizeMin = 22; t.fontSizeMax = 34;
        t.alignment = TextAlignmentOptions.CenterGeoAligned;
        t.raycastTarget = false;
        LocText lt = l.AddComponent<LocText>();
        lt.en = en;
        lt.tr = tr;
    }

    static Sprite Load(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
