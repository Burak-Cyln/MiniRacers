using UnityEngine;

// A picture that pops up, grows and fades away (sparks, box pickup sparkle).
public class EffectBurst : MonoBehaviour
{
    private float born;
    private float life;
    private float scale;
    private SpriteRenderer sr;

    public static void Spawn(Sprite sprite, Vector3 position, float size, float life)
    {
        if (sprite == null) return;
        GameObject go = new GameObject("Burst");
        go.transform.position = new Vector3(position.x, 1.5f, position.z);
        go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);

        EffectBurst b = go.AddComponent<EffectBurst>();
        b.sr = go.AddComponent<SpriteRenderer>();
        b.sr.sprite = sprite;
        b.sr.sortingOrder = 4;
        b.born = Time.time;
        b.life = life;
        b.scale = size / sprite.bounds.size.x;
        b.Update();
    }

    void Update()
    {
        float k = (Time.time - born) / life;
        if (k >= 1f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * scale * Mathf.Lerp(0.6f, 1.2f, k);
        Color c = sr.color;
        c.a = 1f - k * k;
        sr.color = c;
    }
}
