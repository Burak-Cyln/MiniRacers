using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tools > Build Difficulty Panel: the Easy / Medium / Hard window that PLAY opens.
// Only creates (or replaces) "DifficultyPanel"; the rest of the menu is untouched.
public static class DifficultySetup
{
    [MenuItem("Tools/Build Difficulty Panel")]
    static void Build()
    {
        MainMenu mm = Object.FindFirstObjectByType<MainMenu>();
        if (mm == null || mm.toggles == null) { Debug.LogWarning("Open the MainMenu scene first."); return; }
        Canvas canvas = mm.toggles.GetComponentInParent<Canvas>().rootCanvas;

        Transform old = canvas.transform.Find("DifficultyPanel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        TMP_FontAsset font = null;
        if (mm.buttons != null && mm.buttons.Length > 0)
        {
            TMP_Text t = mm.buttons[0].GetComponentInChildren<TMP_Text>();
            if (t != null) font = t.font;
        }

        // Root: whole screen, light see-through shade so the menu stays visible
        GameObject root = new GameObject("DifficultyPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(DifficultyMenu));
        RectTransform rr = (RectTransform)root.transform;
        rr.SetParent(canvas.transform, false);
        Stretch(rr);
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);

        IntroScreen intro = Object.FindFirstObjectByType<IntroScreen>();
        if (intro != null && intro.fade != null && intro.fade.transform.parent == canvas.transform)
            rr.SetSiblingIndex(intro.fade.transform.GetSiblingIndex());   // just under the black fade
        else rr.SetAsLastSibling();

        // Board picture
        GameObject boardGo = new GameObject("Board", typeof(RectTransform), typeof(Image));
        RectTransform board = (RectTransform)boardGo.transform;
        board.SetParent(rr, false);
        board.sizeDelta = new Vector2(1000f, 723f);
        Image bi = boardGo.GetComponent<Image>();
        bi.sprite = Load("Assets/img/Menu/DifficultyPanel.png");
        bi.preserveAspect = true;

        DifficultyMenu dm = root.GetComponent<DifficultyMenu>();
        dm.board = board;
        dm.group = root.GetComponent<CanvasGroup>();

        // Title on the ribbon
        Text(board, "Title", "DIFFICULTY", font, new Vector2(0.494f, 0.898f), new Vector2(420f, 70f), 46f, new Color32(120, 60, 10, 255));

        string[] names = { "EASY", "MEDIUM", "HARD" };
        float[] ys = { 0.616f, 0.410f, 0.204f };
        Color32[] cols = { new Color32(40, 110, 35, 255), new Color32(170, 105, 0, 255), new Color32(170, 30, 30, 255) };
        for (int i = 0; i < 3; i++)
        {
            // Click area = the whole bar
            GameObject bar = new GameObject(names[i] + "Bar", typeof(RectTransform), typeof(Image), typeof(Button), typeof(DifficultyOption));
            RectTransform br = (RectTransform)bar.transform;
            br.SetParent(board, false);
            Place(br, new Vector2(0.494f, ys[i]), new Vector2(0.81f, 0.152f));
            bar.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            Button b = bar.GetComponent<Button>();
            b.transition = Selectable.Transition.None;
            UnityEventTools.AddIntPersistentListener(b.onClick, new UnityAction<int>(dm.Choose), i);

            // Word in the cream part
            TMP_Text label = Text(br, "Label", names[i], font, new Vector2(0.6f, 0.5f), new Vector2(520f, 80f), 52f, cols[i]);
            label.raycastTarget = false;
            bar.GetComponent<DifficultyOption>().label = label;
            dm.labels[i] = label;
        }

        // Red X
        GameObject x = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform xr = (RectTransform)x.transform;
        xr.SetParent(board, false);
        Place(xr, new Vector2(0.945f, 0.825f), new Vector2(0.09f, 0.125f));
        x.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button xb = x.GetComponent<Button>();
        xb.transition = Selectable.Transition.None;
        UnityEventTools.AddVoidPersistentListener(xb.onClick, new UnityAction(dm.Close));

        mm.difficulty = dm;
        root.SetActive(false);

        EditorUtility.SetDirty(mm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("Difficulty panel built.");
    }

    static TMP_Text Text(Transform parent, string name, string text, TMP_FontAsset font, Vector2 anchor, Vector2 size, float fontSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = size;
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    // Anchor box centred at c with size s (fractions of the parent), so it scales with the board
    static void Place(RectTransform r, Vector2 c, Vector2 s)
    {
        r.anchorMin = c - s * 0.5f;
        r.anchorMax = c + s * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Sprite Load(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " not found."); return null; }
        if (ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
