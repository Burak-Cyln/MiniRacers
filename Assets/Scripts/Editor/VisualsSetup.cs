using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Apply Visuals: puts the new pictures into the game.
//  - oil and cone pictures on the track, effect pictures and the player arrow (PowerManager)
//  - picture frames for the lap/position panel, the timer and the results
public static class VisualsSetup
{
    [MenuItem("Tools/Apply Visuals")]
    static void Apply()
    {
        PowerManager pm = Object.FindFirstObjectByType<PowerManager>();
        if (pm == null) { Debug.LogWarning("PowerManager not found: run Tools > Setup Powers first."); return; }

        pm.oilSprite = Load("Assets/img/Track/OilSlick.png", 512);
        pm.coneSprite = Load("Assets/img/Track/ConeTopCut.png", 512);
        pm.boostFlameSprite = Load("Assets/img/Effects/BoostFlame.png", 512);
        pm.slowAuraSprite = Load("Assets/img/Effects/SlowAura.png", 512);
        pm.spinStarsSprite = Load("Assets/img/Effects/SpinStars.png", 512);
        pm.sparkSprite = Load("Assets/img/Effects/Spark.png", 512);
        pm.sparkleSprite = Load("Assets/img/Effects/Sparkle.png", 512);
        pm.playerMarkerSprite = Load("Assets/img/UI/PlayerMarker.png", 256);
        EditorUtility.SetDirty(pm);

        SkinHud();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Visuals applied.");
    }

    static void SkinHud()
    {
        GameObject ui = GameObject.Find("RaceUI");
        if (ui == null) { Debug.LogWarning("RaceUI not found: run Tools > Setup Race first."); return; }
        Transform c = ui.transform;

        // Lap / position / joker (picture is 674x243)
        Transform info = c.Find("InfoPanel");
        if (info != null)
        {
            Frame(info, Load("Assets/img/UI/InfoPanel.png", 1024), new Vector2(450f, 162f));
            Text(info, "LapText", new Vector2(30f, -16f), new Vector2(390f, 44f), 34f);
            Text(info, "PositionText", new Vector2(30f, -60f), new Vector2(390f, 44f), 34f);
            Text(info, "JokerText", new Vector2(30f, -106f), new Vector2(390f, 40f), 26f);
        }

        // Timer (picture is 890x205, stopwatch on the left)
        Transform timer = c.Find("TimerPanel");
        if (timer != null)
        {
            Frame(timer, Load("Assets/img/UI/TimerPanel.png", 1024), new Vector2(300f, 69f));
            Text(timer, "TimerText", new Vector2(22f, 0f), new Vector2(230f, 60f), 36f);
        }

        // Results (picture is 988x805, checkered banner at the top)
        Transform results = c.Find("ResultsPanel");
        if (results != null)
        {
            Frame(results, Load("Assets/img/UI/ResultsPanel.png", 1024), new Vector2(760f, 619f));
            Text(results, "ResultsText", new Vector2(0f, -45f), new Vector2(640f, 470f), 30f);
        }
    }

    static void Frame(Transform panel, Sprite sprite, Vector2 size)
    {
        Image img = panel.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            img.sprite = sprite;
            img.color = Color.white;
            img.type = Image.Type.Simple;
        }
        panel.GetComponent<RectTransform>().sizeDelta = size;
        EditorUtility.SetDirty(panel.gameObject);
    }

    static void Text(Transform panel, string name, Vector2 pos, Vector2 size, float fontSize)
    {
        Transform t = panel.Find(name);
        if (t == null) return;
        RectTransform r = t.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        TMP_Text text = t.GetComponent<TMP_Text>();
        if (text != null) text.fontSize = fontSize;
        EditorUtility.SetDirty(t.gameObject);
    }

    static Sprite Load(string path, int maxSize)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " not found."); return null; }
        if (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.maxTextureSize != maxSize)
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
