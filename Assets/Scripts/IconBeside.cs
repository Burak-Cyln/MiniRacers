using TMPro;
using UnityEngine;

// Keeps a small picture right beside a text, both together in the middle of the button,
// however long the words are (they change with the language)
public class IconBeside : MonoBehaviour
{
    [SerializeField] private RectTransform icon;
    [SerializeField] private TMP_Text words;
    [SerializeField] private float gap;
    private string last;

    public static void Add(RectTransform button, RectTransform icon, TMP_Text words, float gap)
    {
        IconBeside b = button.gameObject.AddComponent<IconBeside>();
        b.icon = icon;
        b.words = words;
        b.gap = gap;
        b.Place();
    }

    void LateUpdate()
    {
        if (words == null || words.text == last) return;
        last = words.text;
        Place();
    }

    public void Place()
    {
        float width = Mathf.Min(words.preferredWidth, words.rectTransform.rect.width);
        icon.anchoredPosition = new Vector2(-(width + gap) * 0.5f, icon.anchoredPosition.y);
    }
}
