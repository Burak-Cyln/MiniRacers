using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Game fonts (Baloo 2, supports Turkish letters) and ready-made text looks (outline + shadow).
// Everything is created once under Assets/Fonts and reused.
public static class UiStyle
{
    const string Dir = "Assets/Fonts";

    public static TMP_FontAsset Heavy { get { return Font("Baloo2-ExtraBold"); } }
    public static TMP_FontAsset Body { get { return Font("Baloo2-Bold"); } }

    // Cream letters, thick brown edge: titles and the golden plaque button
    public static Material Title { get { return Mat(Heavy, "Heavy Title", new Color32(95, 45, 8, 255), 0.28f, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.4f, -0.6f)); } }
    // White/gold letters with a dark blue edge: headings and buttons on the blue board
    public static Material Heading { get { return Mat(Heavy, "Heavy Outline", new Color32(12, 28, 70, 255), 0.22f, new Color(0f, 0f, 0f, 0.5f), new Vector2(0.5f, -0.6f)); } }
    // Readable body text on blue
    public static Material Text { get { return Mat(Body, "Body Shadow", new Color32(10, 25, 60, 255), 0.12f, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.4f, -0.5f)); } }

    static TMP_FontAsset Font(string name)
    {
        string path = Dir + "/" + name + " SDF.asset";
        TMP_FontAsset fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null) return fa;

        Font src = AssetDatabase.LoadAssetAtPath<Font>(Dir + "/" + name + ".ttf");
        if (src == null) { Debug.LogWarning(Dir + "/" + name + ".ttf not found."); return null; }

        fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = name + " SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        // Pre-fill the usual letters (English + Turkish) so text is sharp from the start
        fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?'\"-+=/()<>[]%#&*_|ÇĞİÖŞÜçğıöşü←→↑↓");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static Material Mat(TMP_FontAsset fa, string name, Color outline, float width, Color shadow, Vector2 offset)
    {
        if (fa == null) return null;
        string path = Dir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) { m = new Material(fa.material); m.name = name; }
        m.CopyPropertiesFromMaterial(fa.material);
        m.shaderKeywords = fa.material.shaderKeywords;
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetColor(ShaderUtilities.ID_OutlineColor, outline);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, shadow);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, offset.x);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, offset.y);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        if (isNew) AssetDatabase.CreateAsset(m, path);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Font + look in one call
    public static void Apply(TMP_Text t, Material look)
    {
        if (look == null) return;
        if (look.name.StartsWith("Body")) t.font = Body; else t.font = Heavy;
        t.fontSharedMaterial = look;
        t.fontStyle = FontStyles.Normal;   // the font itself is already bold
    }
}
