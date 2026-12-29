using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Menu > Rebuild Menu Buttons (MainMenu scene): puts the buttons of the main menu into the scene,
// so they can be seen and moved without pressing Play. Buttons that are already there are not touched:
// to get the original one back, delete it in the Hierarchy and run this again.
public static class MenuSceneSetup
{
    [MenuItem("Tools/Menu/Rebuild Menu Buttons")]
    public static void Build()
    {
        MainMenu mm = Object.FindFirstObjectByType<MainMenu>();
        if (EditorApplication.isPlaying || mm == null) { Debug.LogWarning("Open the MainMenu scene first (not in play mode)."); return; }

        System.Collections.Generic.List<RectTransform> there = new System.Collections.Generic.List<RectTransform>(mm.buttons);
        there.RemoveAll(b => b == null);
        mm.buttons = there.ToArray();
        mm.BuildButtons();

        // These two parts are put on fresh every time, so their link to the script is always whole
        Transform root = mm.howToPanel.transform.parent;
        foreach (string name in new[] { "CoinChip", "DailyButton", "MissionButton", "WheelButton", "NewsCard" })
        {
            Transform t = root.Find(name);
            if (t == null) continue;
            Object.DestroyImmediate(t.GetComponent<KeepOffNotch>());
            t.gameObject.AddComponent<KeepOffNotch>();
        }
        foreach (RectTransform b in mm.buttons)
        {
            RectTransform icon = b.Find("Icon") as RectTransform;
            if (icon == null) continue;
            Object.DestroyImmediate(b.GetComponent<IconBeside>());
            IconBeside.Add(b, icon, b.GetComponentInChildren<TMPro.TMP_Text>(true), b.name.StartsWith("PLAY") ? 22f : b.name.StartsWith("HOW") ? 10f : 8f);
        }

        // The words are shown in the chosen language in the editor too
        foreach (LocText t in root.GetComponentsInChildren<LocText>(true)) t.Apply();

        // "BACK" on the pages of How to Play only turns one page back
        foreach (LocText t in mm.howToPanel.GetComponentsInChildren<LocText>(true))
            if (t.transform.parent.name == "PrevButton") { t.en = "← PREVIOUS"; t.tr = "← ÖNCEKİ"; t.Apply(); }

        // The same size in the editor as in the game (see ScreenFit)
        UnityEngine.UI.CanvasScaler size = mm.GetComponentInParent<UnityEngine.UI.CanvasScaler>();
        size.referenceResolution = new Vector2(1920f, 1080f);
        size.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

        EditorUtility.SetDirty(mm);
        EditorSceneManager.MarkSceneDirty(mm.gameObject.scene);
        Debug.Log("The menu buttons are in the scene. Save it with Ctrl + S.");
    }
}
