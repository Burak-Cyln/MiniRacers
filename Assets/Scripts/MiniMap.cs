using UnityEngine;
using UnityEngine.UI;

// Phone: small map of the whole track, right beside the lap / standings panel.
// It is a child of that panel: same top edge, same bottom edge, same frame, on every screen.
public class MiniMap : MonoBehaviour
{
    const float Gap = 12f;

    // The pictures (MiniMap.png, MiniMapSnow.png) are 378 x 243 pixels; the panel is 243 pixels high too.
    // The map part: 298 x 168 pixels from (40, 37), showing 146 x 82.3 m of the track around (0, 0.5)
    const float PicW = 378f, PicH = 243f;
    const float MapX = 40f, MapY = 37f, MapW = 298f, MapH = 168f;
    const float Meters = 146f, CenterZ = 0.5f;

    private Car[] cars;
    private RectTransform[] dots;
    private RectTransform area;
    private float scale;

    public static void Create(RectTransform panel, Car player, Car[] cars)
    {
        Sprite picture = RaceManager.LoadPicture(Tracks.Current.map);
        if (panel == null || picture == null || cars == null) return;

        RectTransform r = NewRect("MiniMap", panel);
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0f, 1f);
        float h = panel.sizeDelta.y;
        r.anchoredPosition = new Vector2(Gap, 0f);
        r.sizeDelta = new Vector2(h * PicW / PicH, h);
        AddImage(r, picture, Color.white);

        MiniMap m = r.gameObject.AddComponent<MiniMap>();
        m.Build(h / PicH, player, cars);
    }

    void Build(float unit, Car player, Car[] all)
    {
        area = NewRect("Cars", transform);
        area.anchorMin = area.anchorMax = new Vector2(0f, 1f);
        area.anchoredPosition = new Vector2(MapX + MapW * 0.5f, -(MapY + MapH * 0.5f)) * unit;
        area.sizeDelta = new Vector2(MapW, MapH) * unit;
        scale = MapW * unit / Meters;

        // The player last, so it is always on top
        cars = (Car[])all.Clone();
        System.Array.Sort(cars, (a, b) => (a == player).CompareTo(b == player));

        Sprite dot = RaceManager.LoadPicture("MiniDot");
        dots = new RectTransform[cars.Length];
        for (int i = 0; i < cars.Length; i++)
        {
            bool me = cars[i] == player;
            Color color = me ? (Color)new Color32(90, 225, 255, 255) : ColorOf(cars[i]);
            bool white = !me && color.grayscale > 0.9f;

            RectTransform ring = NewRect(me ? "Player" : "Car", area);
            ring.sizeDelta = Vector2.one * (me ? 23f : 16f);
            AddImage(ring, dot, white ? (Color)new Color32(25, 32, 48, 255) : Color.white);
            RectTransform fill = NewRect("Color", ring);
            fill.sizeDelta = Vector2.one * (me ? 16f : 11f);
            AddImage(fill, dot, color);
            dots[i] = ring;
        }
        LateUpdate();
    }

    void LateUpdate()
    {
        for (int i = 0; i < dots.Length; i++)
        {
            if (cars[i] == null) continue;
            Vector3 p = cars[i].transform.position;
            Vector2 half = area.sizeDelta * 0.5f;
            dots[i].anchoredPosition = new Vector2(
                Mathf.Clamp(p.x * scale, -half.x, half.x),
                Mathf.Clamp((p.z - CenterZ) * scale, -half.y, half.y));
        }
    }

    // Rivals have the colour of their car picture (blackCar, blueCar...)
    static Color ColorOf(Car c)
    {
        SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>();
        string n = sr != null && sr.sprite != null ? sr.sprite.texture.name.ToLowerInvariant() : "";
        if (n.Contains("black")) return new Color32(25, 25, 30, 255);
        if (n.Contains("blue")) return new Color32(35, 80, 230, 255);
        if (n.Contains("green")) return new Color32(25, 160, 65, 255);
        if (n.Contains("yellow")) return new Color32(255, 200, 0, 255);
        if (n.Contains("white")) return Color.white;
        return new Color32(235, 60, 50, 255);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        return r;
    }

    static void AddImage(RectTransform r, Sprite sprite, Color color)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
    }
}
