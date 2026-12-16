using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tools > Apply Fonts And Language (run once in MainMenu and once in GameScreen):
//  - every text in the open scene gets the game font (Baloo 2, has Turkish letters)
//  - known words get a Turkish version (LocText)
//  - in the MainMenu scene: EN | TR switch at the bottom right
public static class LanguageSetup
{
    static readonly Dictionary<string, string> words = new Dictionary<string, string>
    {
        { "PLAY", "OYNA" }, { "HOW TO PLAY", "NASIL OYNANIR" }, { "QUIT", "ÇIKIŞ" },
        { "DIFFICULTY", "ZORLUK" }, { "EASY", "KOLAY" }, { "MEDIUM", "ORTA" }, { "HARD", "ZOR" },
        { "BACK", "GERİ" }, { "RESULTS", "SONUÇLAR" }
    };

    [MenuItem("Tools/Apply Fonts And Language")]
    static void Apply()
    {
        TMP_FontAsset heavy = UiStyle.Heavy;
        if (heavy == null) return;
        int fonts = 0, words2 = 0;

        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.GetComponentInParent<HowToPages>(true) != null) continue;   // How to Play is styled by its own tool
            if (t.font != UiStyle.Heavy && t.font != UiStyle.Body)
            {
                Undo.RecordObject(t, "Font");
                t.font = heavy;
                t.fontSharedMaterial = heavy.material;
                if ((t.fontStyle & FontStyles.Bold) != 0) t.fontStyle &= ~FontStyles.Bold;
                EditorUtility.SetDirty(t);
                fonts++;
            }

            string key = t.text != null ? t.text.Trim() : "";
            string tr;
            if (words.TryGetValue(key, out tr) && t.GetComponent<LocText>() == null)
            {
                LocText lt = Undo.AddComponent<LocText>(t.gameObject);
                lt.en = key;
                lt.tr = tr;
                words2++;
            }
        }

        MainMenu mm = Object.FindFirstObjectByType<MainMenu>();
        if (mm != null) BuildSwitch(mm);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Fonts changed on " + fonts + " texts, Turkish added to " + words2 + " texts.");
    }

    static void BuildSwitch(MainMenu mm)
    {
        Canvas canvas = mm.toggles.GetComponentInParent<Canvas>().rootCanvas;
        Transform old = canvas.transform.Find("LanguageSwitch");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject("LanguageSwitch", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LanguageButton), typeof(Outline));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(canvas.transform, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
        r.anchoredPosition = new Vector2(-30f, 30f);
        r.sizeDelta = new Vector2(220f, 76f);
        // Above the menu, below the panels and the black fade
        if (mm.toggles.parent == canvas.transform) r.SetSiblingIndex(mm.toggles.GetSiblingIndex() + 1);

        Image img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = new Color32(10, 30, 75, 225);
        Outline o = go.GetComponent<Outline>();
        o.effectColor = new Color32(255, 200, 60, 230);
        o.effectDistance = new Vector2(3f, -3f);

        Button b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;
        LanguageButton lb = go.GetComponent<LanguageButton>();
        UnityEventTools.AddPersistentListener(b.onClick, new UnityAction(lb.Toggle));

        lb.en = Word(r, "EN", new Vector2(0f, 0f), new Vector2(0.45f, 1f));
        Word(r, "|", new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)).color = new Color(1f, 1f, 1f, 0.5f);
        lb.tr = Word(r, "TR", new Vector2(0.55f, 0f), new Vector2(1f, 1f));
    }

    static TMP_Text Word(RectTransform parent, string text, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(text == "|" ? "Bar" : text, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = min; r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        UiStyle.Apply(t, UiStyle.Heading);
        t.text = text;
        t.fontSize = 32;
        t.alignment = TextAlignmentOptions.CenterGeoAligned;
        t.raycastTarget = false;
        return t;
    }
}
