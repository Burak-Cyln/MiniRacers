using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Tools > Setup Race: finish line, checkpoint, joker pit triggers + path, RaceManager and HUD.
public static class RaceObjectsSetup
{
    const float S = 160f / 1344f;

    static Vector3 ToWorld(float x, float y)
    {
        return new Vector3((x - 672f) * S, 0f, (378f - y) * S);
    }

    [MenuItem("Tools/Setup Race")]
    static void Setup()
    {
        DestroyIfExists("Race");
        DestroyIfExists("RaceUI");

        Transform root = new GameObject("Race").transform;
        RaceManager rm = root.gameObject.AddComponent<RaceManager>();

        // Triggers (image pixel coordinates -> world)
        Transform finish = MakeTrigger(root, "FinishLine", RaceTrigger.Kind.FinishLine, 672f, 606f, 1f, 14.5f, Vector3.left);
        MakeTrigger(root, "Checkpoint", RaceTrigger.Kind.Checkpoint, 620f, 97f, 1f, 17.4f, Vector3.right);
        MakeTrigger(root, "PitEntry", RaceTrigger.Kind.PitEntry, 962f, 580f, 1f, 4.2f, Vector3.left);
        MakeTrigger(root, "PitExit", RaceTrigger.Kind.PitExit, 410f, 598f, 2f, 2f, Vector3.left);

        // Autopilot line through the pit lane
        Vector2[] path = PitPathPixels;
        Transform pathRoot = new GameObject("PitPath").transform;
        pathRoot.SetParent(root);
        Transform[] points = new Transform[path.Length];
        for (int i = 0; i < path.Length; i++)
        {
            points[i] = new GameObject("P" + i).transform;
            points[i].SetParent(pathRoot);
            points[i].position = ToWorld(path[i].x, path[i].y);
        }

        Transform entryTarget = new GameObject("PitEntryTarget").transform;
        entryTarget.SetParent(root);
        entryTarget.position = ToWorld(870f, 559.5f);

        GameObject wp = GameObject.Find("Waypoints");
        rm.waypointRoot = wp != null ? wp.transform : null;
        rm.finishLine = finish;
        rm.pitPathPoints = points;
        rm.pitEntryTarget = entryTarget;

        MakePitBlocker(root);
        BuildUI(rm);
        AddSceneToBuild();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Race objects and HUD created.");
    }

    // Centre line of the pit lane, measured from GameBackground (image pixels, 1344 wide)
    static readonly Vector2[] PitPathPixels =
    {
        new Vector2(880f, 557.5f), new Vector2(515f, 557.5f), new Vector2(490f, 563f),
        new Vector2(465f, 572f), new Vector2(440f, 584f), new Vector2(410f, 598f)
    };

    // Rebuilds only the pit autopilot line, keeping every other race setting
    [MenuItem("Tools/Rebuild Pit Path")]
    static void CenterPitPath()
    {
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        if (rm == null) { Debug.LogWarning("Run Tools > Setup Race first."); return; }

        Transform pathRoot = rm.transform.Find("PitPath");
        if (pathRoot == null)
        {
            pathRoot = new GameObject("PitPath").transform;
            pathRoot.SetParent(rm.transform);
        }
        for (int i = pathRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(pathRoot.GetChild(i).gameObject);

        Transform[] points = new Transform[PitPathPixels.Length];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new GameObject("P" + i).transform;
            points[i].SetParent(pathRoot);
            points[i].position = ToWorld(PitPathPixels[i].x, PitPathPixels[i].y);
        }
        rm.pitPathPoints = points;

        Transform exit = rm.transform.Find("PitExit");
        if (exit != null) exit.position = points[points.Length - 1].position + Vector3.up * 0.5f;

        EditorUtility.SetDirty(rm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Pit path centred.");
    }

    // Adds the 3-2-1-GO video (Assets/img/Countdown.webm) to the race UI
    [MenuItem("Tools/Add Countdown Video")]
    static void AddCountdownVideo()
    {
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        GameObject ui = GameObject.Find("RaceUI");
        if (rm == null || ui == null) { Debug.LogWarning("Run Tools > Setup Race first."); return; }

        string path = "Assets/img/Countdown.webm";
        VideoClipImporter importer = AssetImporter.GetAtPath(path) as VideoClipImporter;
        if (importer == null) { Debug.LogWarning("Countdown.webm not found in Assets/img."); return; }
        if (!importer.keepAlpha) { importer.keepAlpha = true; importer.SaveAndReimport(); }
        VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(path);

        Transform old = ui.transform.Find("CountdownVideo");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject("CountdownVideo", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(ui.transform, false);
        go.transform.SetAsFirstSibling();
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(1440f, 810f);
        RawImage image = go.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.enabled = false;   // turned on by CountdownVideo once the video is playing

        VideoPlayer vp = go.AddComponent<VideoPlayer>();
        vp.clip = clip;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        CountdownVideo cv = go.AddComponent<CountdownVideo>();
        cv.target = image;
        rm.countdownVideo = cv;

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Countdown video added.");
    }

    // Adds only the pit blocker to an existing Race object, without touching anything else
    [MenuItem("Tools/Add Pit Blocker")]
    static void AddPitBlocker()
    {
        GameObject race = GameObject.Find("Race");
        if (race == null) { Debug.LogWarning("Run Tools > Setup Race first."); return; }
        Transform old = race.transform.Find("PitBlocker");
        if (old != null) { Selection.activeTransform = old; Debug.Log("PitBlocker already exists, selected it."); return; }

        Selection.activeTransform = MakePitBlocker(race.transform);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // Invisible wall on the PIT IN dashed line (solid only for cars that used their joker)
    static Transform MakePitBlocker(Transform parent)
    {
        GameObject go = new GameObject("PitBlocker");
        go.transform.SetParent(parent);
        go.transform.position = ToWorld(965f, 596f) + Vector3.up;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(120f * S, 3f, 0.5f);
        return go.transform;
    }

    static Transform MakeTrigger(Transform parent, string name, RaceTrigger.Kind kind, float px, float py, float sizeX, float sizeZ, Vector3 forward)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = ToWorld(px, py) + Vector3.up * 0.5f;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(sizeX, 3f, sizeZ);
        RaceTrigger t = go.AddComponent<RaceTrigger>();
        t.kind = kind;
        t.forward = forward;
        return go.transform;
    }

    // ---------------- HUD ----------------

    static void BuildUI(RaceManager rm)
    {
        GameObject canvasGo = new GameObject("RaceUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform c = canvasGo.transform;

        RectTransform info = MakePanel(c, "InfoPanel", new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(300f, 160f), 0.55f);
        rm.lapText = MakeText(info, "LapText", new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(280f, 45f), 38, TextAlignmentOptions.TopLeft);
        rm.positionText = MakeText(info, "PositionText", new Vector2(0f, 1f), new Vector2(20f, -60f), new Vector2(280f, 45f), 38, TextAlignmentOptions.TopLeft);
        rm.jokerText = MakeText(info, "JokerText", new Vector2(0f, 1f), new Vector2(20f, -108f), new Vector2(280f, 40f), 28, TextAlignmentOptions.TopLeft);

        RectTransform timer = MakePanel(c, "TimerPanel", new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(220f, 70f), 0.55f);
        rm.timerText = MakeText(timer, "TimerText", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 60f), 40, TextAlignmentOptions.Center);

        rm.centerText = MakeText(c, "CenterText", new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 300f), 120, TextAlignmentOptions.Center);

        RectTransform results = MakePanel(c, "ResultsPanel", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(720f, 620f), 0.8f);
        rm.resultsPanel = results.gameObject;
        rm.resultsText = MakeText(results, "ResultsText", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 580f), 36, TextAlignmentOptions.Center);
        results.gameObject.SetActive(false);
    }

    static RectTransform MakePanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, float alpha)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, alpha);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static TMP_Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = "";
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return t;
    }

    // ---------------- helpers ----------------

    static void DestroyIfExists(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }

    // R (restart) reloads the scene by name, so it must be in the build list
    static void AddSceneToBuild()
    {
        string path = EditorSceneManager.GetActiveScene().path;
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == path))
        {
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
