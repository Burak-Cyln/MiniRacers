using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Apply Audio Icons: puts the music / effects pictures on the two top-right switches.
// Touches nothing else in the menu.
public static class AudioIconsSetup
{
    [MenuItem("Tools/Apply Audio Icons")]
    static void Apply()
    {
        MainMenu mm = Object.FindFirstObjectByType<MainMenu>();
        if (mm == null || mm.toggles == null) { Debug.LogWarning("Run Tools > Build Main Menu first."); return; }

        mm.musicIcon = Setup(mm.toggles.Find("MUSICButton"), Load("Assets/img/Menu/MusicIcon.png"));
        mm.sfxIcon = Setup(mm.toggles.Find("SFXButton"), Load("Assets/img/Menu/SfxIcon.png"));

        EditorUtility.SetDirty(mm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Audio icons applied.");
    }

    static Image Setup(Transform button, Sprite sprite)
    {
        if (button == null || sprite == null) return null;
        Image img = button.GetComponent<Image>();
        img.sprite = sprite;
        MenuButton mb = button.GetComponent<MenuButton>();
        if (mb != null) { mb.normal = sprite; mb.hover = null; }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null) { label.text = ""; label.fontSize = 30; }
        EditorUtility.SetDirty(button.gameObject);
        return img;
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

// Makes sure MainMenu (first) and GameScreen are in the build list, so PLAY can open the race.
[InitializeOnLoad]
public static class BuildScenesCheck
{
    static BuildScenesCheck()
    {
        string[] need = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameScreen.unity" };
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (string p in need) list.Add(new EditorBuildSettingsScene(p, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (System.Array.IndexOf(need, s.path) < 0) list.Add(s);

        bool same = EditorBuildSettings.scenes.Length == list.Count;
        for (int i = 0; same && i < list.Count; i++)
            same = EditorBuildSettings.scenes[i].path == list[i].path && EditorBuildSettings.scenes[i].enabled == list[i].enabled;
        if (!same) EditorBuildSettings.scenes = list.ToArray();
    }
}
