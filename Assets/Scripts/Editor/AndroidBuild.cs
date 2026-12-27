using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Makes a test version for Android phones: Tools > Android.
// The file goes to Builds/Android/MiniRacers.apk in the project folder.
public static class AndroidBuild
{
    const string PackageName = "com.burakceylan.miniracers";
    const string Output = "Builds/Android/MiniRacers.apk";
    const long NeededGB = 10;

    [MenuItem("Tools/Android/Build APK")]
    static void BuildApk() { Build(false); }

    [MenuItem("Tools/Android/Build And Run On Phone (USB)")]
    static void BuildAndRun() { Build(true); }

    static void Build(bool run)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("MiniRacers", "Önce Play modunu kapat.", "Tamam");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("Android desteği yok",
                "Unity Hub > Installs > 6000.3 > Add modules:\nAndroid Build Support (SDK, NDK ve OpenJDK ile birlikte) kur, sonra Unity'yi yeniden aç.", "Tamam");
            return;
        }

        // The first Android build needs a lot of temporary space
        DriveInfo drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(".")));
        long free = drive.AvailableFreeSpace / (1024L * 1024L * 1024L);
        if (free < NeededGB && !EditorUtility.DisplayDialog("Disk alanı az",
            drive.Name + " sürücüsünde " + free + " GB boş yer var. Build yarıda kalabilir (önerilen: " + NeededGB + " GB).", "Yine de dene", "Vazgeç"))
            return;

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;   // every current phone
        EditorUserBuildSettings.buildAppBundle = false;                           // APK, not the Play Store AAB
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = Output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = run ? BuildOptions.AutoRunPlayer : BuildOptions.ShowBuiltPlayer
        };

        BuildSummary result = BuildPipeline.BuildPlayer(options).summary;
        if (result.result == BuildResult.Succeeded)
            Debug.Log("APK ready: " + Path.GetFullPath(Output) + " (" + new FileInfo(Output).Length / (1024 * 1024) + " MB)");
        else if (result.result != BuildResult.Cancelled)
            EditorUtility.DisplayDialog("Build olmadı", "Console'daki ilk kırmızı hatayı kopyalayıp Claude'a gönder.", "Tamam");
    }
}
