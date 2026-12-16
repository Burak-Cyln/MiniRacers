using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Build Intro Screen: builds the opening screen in the MainMenu scene.
public static class IntroSetup
{
    const string Menu = "Assets/img/Menu/";

    // Places on the background picture (0..1 from the left, 0..1 from the top)
    static readonly Vector2 NozzleLeft = new Vector2(0.210f, 0.820f);
    static readonly Vector2 NozzleRight = new Vector2(0.275f, 0.830f);
    static readonly Vector2 BoxSpot = new Vector2(0.720f, 0.620f);

    [MenuItem("Tools/Build Intro Screen")]
    static void Build()
    {
        if (EditorSceneManager.GetActiveScene().name != "MainMenu")
        {
            Debug.LogWarning("Open the MainMenu scene first (Assets/Scenes/MainMenu).");
            return;
        }

        foreach (string n in new[] { "IntroUI", "Intro" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        Sprite bgSprite = Load(Menu + "MenuBackground2x.png", 4096);
        if (bgSprite == null) bgSprite = Load(Menu + "MenuBackground.png", 4096);
        Sprite logoSprite = Load(Menu + "Logo.png", 1024);
        Sprite boxSprite = Load("Assets/img/Skills/Box.png", 512);
        Sprite sparkleSprite = Load("Assets/img/Effects/Sparkle.png", 512);
        Sprite flameSprite = Load("Assets/img/Effects/BoostFlame.png", 512);

        // Canvas
        GameObject canvasGo = new GameObject("IntroUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform c = canvasGo.transform;

        // Background: always covers the screen, keeps its 16:9 shape
        RectTransform bg = MakeImage(c, "Background", bgSprite);
        Stretch(bg);
        AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;

        // Flames on the two exhausts (children of the background, so they zoom with it)
        RectTransform f1 = Flame(bg, "FlameLeft", flameSprite, NozzleLeft);
        RectTransform f2 = Flame(bg, "FlameRight", flameSprite, NozzleRight);

        // "?" box with a sparkle behind it
        RectTransform spot = new GameObject("BoxSpot", typeof(RectTransform)).GetComponent<RectTransform>();
        spot.SetParent(bg, false);
        spot.anchorMin = spot.anchorMax = new Vector2(BoxSpot.x, 1f - BoxSpot.y);
        spot.sizeDelta = Vector2.zero;
        RectTransform sparkle = MakeImage(spot, "Sparkle", sparkleSprite);
        sparkle.sizeDelta = new Vector2(260f, 260f);
        RectTransform box = MakeImage(spot, "Box", boxSprite);
        box.sizeDelta = new Vector2(150f, 150f);

        // Logo in the sky
        RectTransform logo = MakeImage(c, "Logo", logoSprite);
        logo.anchorMin = logo.anchorMax = new Vector2(0.5f, 1f);
        logo.pivot = new Vector2(0.5f, 1f);
        logo.anchoredPosition = new Vector2(0f, -40f);
        logo.sizeDelta = new Vector2(980f, 980f * 244f / 822f);

        // PRESS ANY KEY
        GameObject textGo = new GameObject("PressText", typeof(RectTransform));
        textGo.transform.SetParent(c, false);
        TextMeshProUGUI press = textGo.AddComponent<TextMeshProUGUI>();
        press.text = "PRESS ANY KEY";
        press.fontSize = 64;
        press.fontStyle = FontStyles.Bold;
        press.characterSpacing = 8f;
        press.alignment = TextAlignmentOptions.Center;
        press.color = Color.white;
        press.raycastTarget = false;
        RectTransform pr = press.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
        pr.anchoredPosition = new Vector2(260f, 90f);   // right of the red car, on the road
        pr.sizeDelta = new Vector2(1000f, 100f);

        // Black layer on top for fades
        RectTransform fadeRt = MakeImage(c, "Fade", null);
        Stretch(fadeRt);
        Image fade = fadeRt.GetComponent<Image>();
        fade.color = new Color(0f, 0f, 0f, 0f);   // see-through in the editor; IntroScreen makes it black at start

        // Controller
        IntroScreen intro = canvasGo.AddComponent<IntroScreen>();
        intro.background = bg;
        intro.logo = logo;
        intro.pressText = press;
        intro.fade = fade;
        intro.box = box;
        intro.sparkle = sparkle;
        intro.flames = new[] { f1, f2 };

        // Camera shows black behind the UI
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        AddScenesToBuild();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGo;
        Debug.Log("Intro screen built.");
    }

    static RectTransform Flame(RectTransform parent, string name, Sprite sprite, Vector2 nozzle)
    {
        RectTransform r = MakeImage(parent, name, sprite);
        r.anchorMin = r.anchorMax = new Vector2(nozzle.x, 1f - nozzle.y);
        r.pivot = new Vector2(0.5f, 0.97f);              // the bright head sits on the exhaust
        r.sizeDelta = new Vector2(95f, 300f);
        r.localRotation = Quaternion.Euler(0f, 0f, -57f); // flames go down and to the left
        r.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.9f);
        return r;
    }

    static RectTransform MakeImage(Transform parent, string name, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.preserveAspect = sprite != null;
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // MainMenu first (the game starts there), GameScreen second
    static void AddScenesToBuild()
    {
        string[] paths = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameScreen.unity" };
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
        foreach (string p in paths) list.Add(new EditorBuildSettingsScene(p, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.path != paths[0] && s.path != paths[1]) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
    }

    static Sprite Load(string path, int maxSize)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return null;
        if (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.maxTextureSize < maxSize)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = maxSize;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
