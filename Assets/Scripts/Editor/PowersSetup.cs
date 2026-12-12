using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Setup Powers: power boxes on the track, PowerManager and the item slot on the HUD.
public static class PowersSetup
{
    const float S = 160f / 1344f;
    const string SkillFolder = "Assets/img/Skills/";

    // Box rows across the road (image pixels): top straight, right straight, left straight
    static readonly Vector2[] BoxPixels =
    {
        new Vector2(640f, 92f), new Vector2(640f, 112f), new Vector2(640f, 132f),
        new Vector2(1180f, 420f), new Vector2(1202f, 420f), new Vector2(1224f, 420f),
        new Vector2(120f, 430f), new Vector2(140f, 430f), new Vector2(160f, 430f),
    };

    static Vector3 ToWorld(float x, float y)
    {
        return new Vector3((x - 672f) * S, 0f, (378f - y) * S);
    }

    [MenuItem("Tools/Setup Powers")]
    static void Setup()
    {
        Sprite box = LoadSprite("Box.png");
        Sprite lightning = LoadSprite("Lightning.png");
        Sprite oil = LoadSprite("Oil.png");

        // Keep an existing PowerManager (its icons, sounds and tuning), rebuild only the boxes
        PowerManager pm = Object.FindFirstObjectByType<PowerManager>();
        GameObject root;
        if (pm != null)
        {
            root = pm.gameObject;
            foreach (PowerBox pb in root.GetComponentsInChildren<PowerBox>(true))
                Object.DestroyImmediate(pb.gameObject);
        }
        else
        {
            root = new GameObject("Powers");
            pm = root.AddComponent<PowerManager>();
        }
        if (pm.lightningIcon == null) pm.lightningIcon = lightning;
        if (pm.oilIcon == null) pm.oilIcon = oil;

        // Start spots only matter in the editor: in play mode every box jumps to a random road spot
        for (int i = 0; i < BoxPixels.Length; i++)
            MakeBox(root.transform, i, ToWorld(BoxPixels[i].x, BoxPixels[i].y), box);

        BuildHud(pm);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Powers ready. Add the missing icons and sounds on the Powers object.");
    }

    static void MakeBox(Transform parent, int index, Vector3 position, Sprite sprite)
    {
        GameObject go = new GameObject("PowerBox" + (index + 1));
        go.transform.SetParent(parent);
        go.transform.position = position;
        BoxCollider col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = Vector3.up;
        col.size = new Vector3(2.6f, 2f, 2.6f);

        // Pivot spins and pulses, the sprite inside lies flat on the ground
        GameObject pivot = new GameObject("Visual");
        pivot.transform.SetParent(go.transform, false);
        pivot.transform.localPosition = Vector3.up * 0.3f;

        GameObject img = new GameObject("Sprite");
        img.transform.SetParent(pivot.transform, false);
        img.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        SpriteRenderer sr = img.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (sprite != null) img.transform.localScale = Vector3.one * (2.6f / sprite.bounds.size.x);

        PowerBox pb = go.AddComponent<PowerBox>();
        pb.visual = pivot.transform;
    }

    static void BuildHud(PowerManager pm)
    {
        GameObject ui = GameObject.Find("RaceUI");
        if (ui == null) { Debug.LogWarning("RaceUI not found: run Tools > Setup Race first for the item slot."); return; }

        Transform old = ui.transform.Find("ItemPanel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject panel = new GameObject("ItemPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ui.transform, false);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f);
        pr.anchoredPosition = new Vector2(0f, 20f);
        pr.sizeDelta = new Vector2(170f, 190f);

        GameObject icon = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(panel.transform, false);
        RectTransform ir = icon.GetComponent<RectTransform>();
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 1f);
        ir.anchoredPosition = new Vector2(0f, -10f);
        ir.sizeDelta = new Vector2(140f, 140f);
        Image iconImage = icon.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false;

        GameObject text = new GameObject("ItemText", typeof(RectTransform));
        text.transform.SetParent(panel.transform, false);
        TextMeshProUGUI t = text.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Bottom;
        t.fontSize = 30;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.raycastTarget = false;
        RectTransform tr = text.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0f, 0f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.offsetMin = new Vector2(5f, 6f);
        tr.offsetMax = new Vector2(-5f, -5f);

        pm.itemIcon = iconImage;
        pm.itemText = t;
    }

    static Sprite LoadSprite(string file)
    {
        string path = SkillFolder + file;
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " not found."); return null; }
        if (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 512;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
