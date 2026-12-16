using System.IO;
using UnityEditor;
using UnityEngine;

// Tools > Apply Sounds: looks at every sound in Assets/Sounds and puts it in the right slot
// of Assets/Resources/SoundBank.asset by its file name. Works from any scene.
public static class SoundsSetup
{
    // slot name, words in the file name (first match wins, checked top to bottom)
    static readonly string[][] rules =
    {
        new[] { "music", "music", "theme", "soundtrack", "bgm" },
        new[] { "countdown", "321", "countdown", "3-2-1", "ready" },
        new[] { "hover", "hover" },
        new[] { "click", "click", "button", "select" },
        new[] { "oilHit", "oilhit", "skid", "slip", "spin", "tire", "tyre" },
        new[] { "oil", "oil", "splat", "slime", "goo" },
        new[] { "cones", "cone" },
        new[] { "lightning", "lightning", "boost", "zap", "turbo", "electric", "nitro" },
        new[] { "slow", "slow", "freeze" },
        new[] { "ghost", "ghost", "whoosh", "invis" },
        new[] { "crash", "crash", "hit", "impact", "bump", "collision" },
        new[] { "finish", "finish", "win", "victory", "fanfare", "result" },
        new[] { "pickup", "pickup", "pick", "box", "coin", "collect", "item", "powerup", "power" },
    };

    [MenuItem("Tools/Apply Sounds")]
    static void Apply()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        const string bankPath = "Assets/Resources/SoundBank.asset";
        SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(bankPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, bankPath);
        }

        SerializedObject so = new SerializedObject(bank);
        string report = "";
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Replace(" ", "").Replace("_", "");
            string slot = null;
            foreach (string[] r in rules)
            {
                for (int i = 1; i < r.Length && slot == null; i++)
                    if (name.Contains(r[i])) slot = r[0];
                if (slot != null) break;
            }
            if (slot == null) { report += "\n  ? " + path + " (name not recognised, drag it into SoundBank yourself)"; continue; }

            so.FindProperty(slot).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            report += "\n  " + slot + " <- " + Path.GetFileName(path);

            // Music streams from disk, short effects load into memory
            AudioImporter ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai != null)
            {
                AudioImporterSampleSettings s = ai.defaultSampleSettings;
                s.loadType = slot == "music" ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                ai.defaultSampleSettings = s;
                ai.SaveAndReimport();
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        Selection.activeObject = bank;
        Debug.Log("Sounds applied:" + report);
    }
}
