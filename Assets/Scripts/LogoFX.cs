using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Title animation (added to the Logo by IntroScreen, no setup needed):
//  - letters move in a soft wave
//  - a light sweeps across the letters every few seconds (only on the letters)
//  - little stars twinkle around the title
[RequireComponent(typeof(Image))]
public class LogoFX : BaseMeshEffect
{
    [Header("Wave")]
    public float waveHeight = 0.022f;     // part of the logo height
    public float waveLength = 1.1f;       // waves across the logo
    public float waveSpeed = 2.2f;

    [Header("Shine")]
    public float shineEvery = 3.5f;
    public float shineTime = 0.9f;
    [Range(0f, 1f)] public float shineStrength = 0.55f;

    [Header("Sparkles")]
    public int sparkleCount = 6;
    public float sparkleSize = 46f;

    private RectTransform rt;
    private RectTransform shine;
    private RectTransform sparkleLayer;
    private readonly List<Twinkle> twinkles = new List<Twinkle>();
    private static Sprite starSprite, shineSprite;

    class Twinkle { public RectTransform r; public Image img; public float start, life; }

    protected override void Start()
    {
        base.Start();
        if (!Application.isPlaying) return;
        rt = (RectTransform)transform;

        // Light only shows on the letters: the logo works as a mask
        Mask mask = GetComponent<Mask>();
        if (mask == null) mask = gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        GameObject s = new GameObject("Shine", typeof(RectTransform), typeof(Image));
        shine = (RectTransform)s.transform;
        shine.SetParent(transform, false);
        Image si = s.GetComponent<Image>();
        si.sprite = ShineSprite();
        si.color = new Color(1f, 1f, 0.9f, shineStrength);
        si.raycastTarget = false;
        shine.localRotation = Quaternion.Euler(0f, 0f, -20f);
        shine.gameObject.SetActive(false);

        // Stars sit on their own layer next to the logo (not cut by the mask)
        GameObject layer = new GameObject("LogoSparkles", typeof(RectTransform));
        sparkleLayer = (RectTransform)layer.transform;
        sparkleLayer.SetParent(transform.parent, false);
        sparkleLayer.SetSiblingIndex(transform.GetSiblingIndex() + 1);
        for (int i = 0; i < sparkleCount; i++)
        {
            GameObject g = new GameObject("Star" + i, typeof(RectTransform), typeof(Image));
            Twinkle tw = new Twinkle { r = (RectTransform)g.transform, img = g.GetComponent<Image>() };
            tw.r.SetParent(sparkleLayer, false);
            tw.img.sprite = StarSprite();
            tw.img.raycastTarget = false;
            tw.r.localScale = Vector3.zero;
            tw.start = Time.time + Random.Range(0.5f, 3f);
            twinkles.Add(tw);
        }
    }

    void Update()
    {
        if (!Application.isPlaying || rt == null) return;
        graphic.SetVerticesDirty();   // wave moves every frame

        Rect r = rt.rect;

        // Shine sweep
        float ph = Time.time % shineEvery;
        bool on = ph < shineTime;
        shine.gameObject.SetActive(on);
        if (on)
        {
            float k = Mathf.SmoothStep(0f, 1f, ph / shineTime);
            shine.sizeDelta = new Vector2(r.width * 0.13f, r.height * 2.2f);
            shine.anchoredPosition = new Vector2(Mathf.Lerp(-0.65f, 0.65f, k) * r.width, 0f);
        }

        // Sparkle layer follows the logo (it bobs and tilts)
        sparkleLayer.anchorMin = rt.anchorMin;
        sparkleLayer.anchorMax = rt.anchorMax;
        sparkleLayer.pivot = rt.pivot;
        sparkleLayer.anchoredPosition = rt.anchoredPosition;
        sparkleLayer.sizeDelta = rt.sizeDelta;
        sparkleLayer.localRotation = rt.localRotation;
        sparkleLayer.localScale = rt.localScale;

        foreach (Twinkle tw in twinkles)
        {
            float t = Time.time - tw.start;
            if (t < 0f) continue;
            if (t > tw.life || tw.life <= 0f)
            {
                // New place on the edge area of the title, new timing
                tw.life = Random.Range(0.7f, 1.1f);
                tw.start = Time.time + Random.Range(0.2f, 2.2f);
                float x = Random.Range(-0.48f, 0.48f) * r.width;
                float y = (Random.value < 0.5f ? Random.Range(0.25f, 0.55f) : Random.Range(-0.5f, -0.3f)) * r.height;
                tw.r.anchoredPosition = new Vector2(x, y);
                tw.r.sizeDelta = Vector2.one * sparkleSize * Random.Range(0.6f, 1.2f);
                tw.r.localScale = Vector3.zero;
                continue;
            }
            float u = t / tw.life;
            float s = Mathf.Sin(u * Mathf.PI);
            tw.r.localScale = Vector3.one * s;
            tw.r.localRotation = Quaternion.Euler(0f, 0f, u * 90f);
            tw.img.color = new Color(1f, 1f, 1f, s);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (sparkleLayer != null) Destroy(sparkleLayer.gameObject);
    }

    // Splits the logo into thin columns and moves them up/down in a wave
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount != 4) return;
        UIVertex bl = new UIVertex(), tl = new UIVertex(), tr = new UIVertex(), br = new UIVertex();
        vh.PopulateUIVertex(ref bl, 0);
        vh.PopulateUIVertex(ref tl, 1);
        vh.PopulateUIVertex(ref tr, 2);
        vh.PopulateUIVertex(ref br, 3);
        vh.Clear();

        const int cols = 32;
        float h = tl.position.y - bl.position.y;
        float amp = h * waveHeight;
        float time = Application.isPlaying ? Time.time * waveSpeed : 0f;
        for (int i = 0; i <= cols; i++)
        {
            float f = i / (float)cols;
            float dy = Mathf.Sin((f * waveLength * 2f * Mathf.PI) - time) * amp;
            UIVertex b = Lerp(bl, br, f), t = Lerp(tl, tr, f);
            b.position.y += dy; t.position.y += dy;
            vh.AddVert(b);
            vh.AddVert(t);
            if (i > 0)
            {
                int v = i * 2;
                vh.AddTriangle(v - 2, v - 1, v + 1);
                vh.AddTriangle(v + 1, v, v - 2);
            }
        }
    }

    static UIVertex Lerp(UIVertex a, UIVertex b, float f)
    {
        UIVertex v = a;
        v.position = Vector3.Lerp(a.position, b.position, f);
        v.uv0 = Vector4.Lerp(a.uv0, b.uv0, f);
        v.color = Color32.Lerp(a.color, b.color, f);
        return v;
    }

    // Soft vertical light stripe
    static Sprite ShineSprite()
    {
        if (shineSprite != null) return shineSprite;
        Texture2D tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
        for (int x = 0; x < 64; x++)
        {
            float d = (x - 31.5f) / 32f;
            float a = Mathf.Exp(-d * d * 6f);
            for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();
        shineSprite = Sprite.Create(tex, new Rect(0, 0, 64, 4), new Vector2(0.5f, 0.5f));
        return shineSprite;
    }

    // Four-point twinkle star with a warm glow
    static Sprite StarSprite()
    {
        if (starSprite != null) return starSprite;
        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float arms = Mathf.Clamp01(1f - Mathf.Abs(dx * dy) * 60f) * Mathf.Clamp01(1f - r);
                float core = Mathf.Exp(-r * r * 30f);
                float glow = Mathf.Exp(-r * r * 6f) * 0.35f;
                float a = Mathf.Clamp01(arms * 0.9f + core + glow);
                tex.SetPixel(x, y, new Color(1f, 0.95f, 0.7f + 0.3f * core, a));
            }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();
        starSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        return starSprite;
    }
}
