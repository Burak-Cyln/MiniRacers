using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools > Build Main Menu: buttons, music/effects switches and the How to Play panel,
// added to the intro screen (run Tools > Build Intro Screen first).
public static class MainMenuSetup
{
    [MenuItem("Tools/Build Main Menu")]
    static void Build()
    {
        IntroScreen intro = Object.FindFirstObjectByType<IntroScreen>();
        if (intro == null) { Debug.LogWarning("Run Tools > Build Intro Screen first (MainMenu scene)."); return; }
        intro.pressAnyKey = false;
        Transform c = intro.transform;

        foreach (string n in new[] { "MenuButtons", "Toggles", "HowToPanel" })
        {
            Transform old = c.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Sprite btn = Load("Assets/img/Menu/Button.png");
        Sprite btnHover = Load("Assets/img/Menu/ButtonHover.png");
        Sprite circle = Load("Assets/img/Skills/SkillCircle/SkillCircleDefault.png");
        Sprite board = Load("Assets/img/UI/ResultsPanel.png");

        MainMenu mm = intro.gameObject.GetComponent<MainMenu>();
        if (mm == null) mm = intro.gameObject.AddComponent<MainMenu>();
        mm.intro = intro;

        // ---- Main buttons, right side ----
        RectTransform group = Empty(c, "MenuButtons");
        Stretch(group);
        RectTransform b1 = MakeButton(group, "PLAY", btn, btnHover, new Vector2(0.78f, 0.52f), new Vector2(460f, 138f), 54, mm.Play);
        RectTransform b2 = MakeButton(group, "HOW TO PLAY", btn, btnHover, new Vector2(0.78f, 0.38f), new Vector2(460f, 138f), 44, mm.OpenHowTo);
        RectTransform b3 = MakeButton(group, "QUIT", btn, btnHover, new Vector2(0.78f, 0.24f), new Vector2(460f, 138f), 50, mm.Quit);
        mm.buttons = new[] { b1, b2, b3 };

        // ---- Music / effects switches, top right ----
        RectTransform toggles = Empty(c, "Toggles");
        toggles.anchorMin = toggles.anchorMax = toggles.pivot = new Vector2(1f, 1f);
        toggles.anchoredPosition = new Vector2(-30f, -25f);
        toggles.sizeDelta = new Vector2(260f, 120f);
        RectTransform tm = MakeButton(toggles, "MUSIC", circle, null, new Vector2(0.27f, 0.5f), new Vector2(115f, 115f), 22, mm.ToggleMusic);
        RectTransform ts = MakeButton(toggles, "SFX", circle, null, new Vector2(0.75f, 0.5f), new Vector2(115f, 115f), 26, mm.ToggleSfx);
        mm.toggles = toggles;
        mm.musicLabel = tm.GetComponentInChildren<TMP_Text>();
        mm.sfxLabel = ts.GetComponentInChildren<TMP_Text>();

        // ---- How to Play ----
        RectTransform panel = Empty(c, "HowToPanel");
        Stretch(panel);
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);   // also blocks clicks on the menu behind

        RectTransform boardRt = Empty(panel, "Board");
        boardRt.sizeDelta = new Vector2(1180f, 960f);
        Image boardImg = boardRt.gameObject.AddComponent<Image>();
        boardImg.sprite = board;
        boardImg.raycastTarget = true;
        mm.howToPanel = panel.gameObject;
        mm.howToBoard = boardRt;

        Text(boardRt, "Title", "HOW TO PLAY", new Vector2(0f, 255f), new Vector2(900f, 80f), 58, TextAlignmentOptions.Center);
        Text(boardRt, "Controls",
            "<color=#ffd34d>CONTROLS</color>\n" +
            "W / UP  -  Gas\n" +
            "S / DOWN  -  Brake, reverse\n" +
            "A D / LEFT RIGHT  -  Steer\n" +
            "SPACE / E  -  Use power\n" +
            "R  -  Restart race\n\n" +
            "<color=#ffd34d>RULES</color>\n" +
            "Finish all laps first.\n" +
            "<color=#ff7070>JOKER:</color> drive through the pit\nlane once before the final lap,\nor you are disqualified!\n" +
            "Grass slows you down.",
            new Vector2(-260f, -70f), new Vector2(500f, 560f), 27, TextAlignmentOptions.TopLeft);

        string[] icons = { "OilCircle", "ConeCircle", "LightingCircle", "SlowCircle", "GhostCircle" };
        string[] lines =
        {
            "<color=#ffd34d>OIL</color>\nSlippery puddle behind you",
            "<color=#ffd34d>CONES</color>\nBlock the road behind you",
            "<color=#ffd34d>LIGHTNING</color>\nSpeed boost",
            "<color=#ffd34d>SLOW</color>\nSlows the cars ahead",
            "<color=#ffd34d>GHOST</color>\nDrive through cars and traps"
        };
        Text(boardRt, "PowersTitle", "<color=#ffd34d>POWERS</color>  (grab the ? boxes)", new Vector2(250f, 185f), new Vector2(520f, 40f), 27, TextAlignmentOptions.Left);
        for (int i = 0; i < icons.Length; i++)
        {
            float y = 120f - i * 88f;
            RectTransform ic = Empty(boardRt, "Icon" + i);
            ic.anchoredPosition = new Vector2(30f, y);
            ic.sizeDelta = new Vector2(78f, 78f);
            Image ii = ic.gameObject.AddComponent<Image>();
            ii.sprite = Load("Assets/img/Skills/SkillCircle/" + icons[i] + ".png");
            ii.preserveAspect = true;
            ii.raycastTarget = false;
            Text(boardRt, "Power" + i, lines[i], new Vector2(290f, y), new Vector2(400f, 80f), 23, TextAlignmentOptions.Left);
        }

        MakeButton(boardRt, "BACK", btn, btnHover, new Vector2(0.5f, 0.1f), new Vector2(300f, 90f), 36, mm.CloseHowTo);
        panel.gameObject.SetActive(false);

        // The fade layer must stay on top of everything
        if (intro.fade != null) intro.fade.transform.SetAsLastSibling();

        EditorUtility.SetDirty(mm);
        EditorUtility.SetDirty(intro);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Main menu built.");
    }

    static RectTransform MakeButton(Transform parent, string label, Sprite normal, Sprite hover, Vector2 anchor, Vector2 size, float fontSize, UnityAction action)
    {
        GameObject go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.sprite = normal;
        img.preserveAspect = true;

        Button b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;   // MenuButton does the animation
        UnityEventTools.AddPersistentListener(b.onClick, action);

        MenuButton mb = go.AddComponent<MenuButton>();
        mb.normal = normal;
        mb.hover = hover;

        TMP_Text t = Text(r, "Label", label, Vector2.zero, size, fontSize, TextAlignmentOptions.Center);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return r;
    }

    static TMP_Text Text(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = size;
        return t;
    }

    static RectTransform Empty(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Sprite Load(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " not found."); return null; }
        if (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
