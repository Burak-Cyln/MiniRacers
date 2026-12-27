using System.IO;
using UnityEditor;
using UnityEngine;

// Project settings the phone version needs. Checked every time Unity loads the project.
public static class PhoneSettings
{
    [InitializeOnLoadMethod]
    static void Apply()
    {
        // The game is played sideways only (also used by the Simulator)
        if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        if (PlayerSettings.allowedAutorotateToPortrait) PlayerSettings.allowedAutorotateToPortrait = false;
        if (PlayerSettings.allowedAutorotateToPortraitUpsideDown) PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        if (!PlayerSettings.allowedAutorotateToLandscapeLeft) PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        if (!PlayerSettings.allowedAutorotateToLandscapeRight) PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorApplication.delayCall += UseNewInput;
    }

    // Active Input Handling: "Input System Package (New)". "Both" is not supported on Android.
    static void UseNewInput()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
        Object settings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
        if (settings == null) return;
        SerializedObject so = new SerializedObject(settings);
        SerializedProperty p = so.FindProperty("activeInputHandler");
        if (p == null || p.intValue == 1) return;   // 0 = old, 1 = new, 2 = both

        p.intValue = 1;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        if (EditorUtility.DisplayDialog("MiniRacers", "Yeni giriş sistemine geçildi. Etkili olması için Unity'nin yeniden açılması gerekiyor.", "Şimdi yeniden aç", "Sonra"))
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
    }
}
