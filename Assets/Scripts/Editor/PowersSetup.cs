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
    const string CircleFolder = "Assets/img/Skills/SkillCircle/";

    // How many boxes are on the track at the same time
    public const int BoxCount = 4;

    // Start spots (image pixels). Only used in the editor: in play mode every box jumps to a random road spot
    static readonly Vector2[] BoxPixels =
    {
        new Vector2(640f, 112f), new Vector2(1202f, 420f), new Vector2(140f, 430f), new Vector2(640f, 650f),
    };

    static Vector3 ToWorld(float x, float y)
    {
        return new Vector3((x - 672f) * S, 0f, (378f - y) * S);
    }

    [MenuItem("Tools/Setup Powers")]
    public static void Setup()
    {
        Sprite box = LoadSprite(SkillFolder + "Box.png");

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
        // Round icons for the HUD slot
        pm.emptyIcon = LoadSprite(CircleFolder + "SkillCircleDefault.png");
        pm.oilIcon = LoadSprite(CircleFolder + "OilCircle.png");
        pm.conesIcon = LoadSprite(CircleFolder + "ConeCircle.png");
        pm.lightningIcon = LoadSprite(CircleFolder + "LightingCircle.png");
        pm.slowIcon = LoadSprite(CircleFolder + "SlowCircle.png");
        pm.ghostIcon = LoadSprite(CircleFolder + "GhostCircle.png");

        // Square pictures for the boxes on the road
        pm.mysteryBox = box;
        pm.oilBox = LoadSprite(SkillFolder + "OilBox.png");
        pm.conesBox = LoadSprite(SkillFolder + "ConeBox.png");
        pm.lightningBox = LoadSprite(SkillFolder + "LightningBox.png");
        pm.slowBox = LoadSprite(SkillFolder + "SlowBox.png");
        pm.ghostBox = LoadSprite(SkillFolder + "GhostBox.png");
        EditorUtility.SetDirty(pm);

        for (int i = 0; i < BoxCount; i++)
        {
            Vector2 px = BoxPixels[i % BoxPixels.Length];
            MakeBox(root.transform, i, ToWorld(px.x, px.y), box);
        }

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

    // Item slot position: distance from the bottom of the screen and circle size (pixels)
    const float SlotBottom = 8f;
    const float SlotSize = 140f;

    public static void BuildHud(PowerManager pm)
    {
        GameObject ui = GameObject.Find("RaceUI");
        if (ui == null) { Debug.LogWarning("RaceUI not found: run Tools > Setup Race first for the item slot."); return; }

        Transform old = ui.transform.Find("ItemPanel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject panel = new GameObject("ItemPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ui.transform, false);
        panel.GetComponent<Image>().color = Color.clear;   // the circle picture is the frame now
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f);
        pr.anchoredPosition = new Vector2(0f, SlotBottom);
        pr.sizeDelta = new Vector2(SlotSize, SlotSize);

        // The circle fills the whole slot
        GameObject icon = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(panel.transform, false);
        RectTransform ir = icon.GetComponent<RectTransform>();
        ir.anchorMin = Vector2.zero;
        ir.anchorMax = Vector2.one;
        ir.offsetMin = ir.offsetMax = Vector2.zero;
        Image iconImage = icon.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false;

        GameObject text = new GameObject("ItemText", typeof(RectTransform));
        text.transform.SetParent(panel.transform, false);
        TextMeshProUGUI t = text.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.BottomLeft;
        t.fontSize = 36;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.raycastTarget = false;
        // "SPACE" sits next to the circle (bottom right), so the slot can go low on the screen
        RectTransform tr = text.GetComponent<RectTransform>();
        tr.anchorMin = tr.anchorMax = new Vector2(1f, 0f);
        tr.pivot = Vector2.zero;
        tr.anchoredPosition = new Vector2(6f, 12f);
        tr.sizeDelta = new Vector2(140f, 40f);

        pm.itemIcon = iconImage;
        pm.itemText = t;
    }

    static Sprite LoadSprite(string path)
    {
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
