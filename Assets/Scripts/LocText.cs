using TMPro;
using UnityEngine;

// Put on a text: shows "en" or "tr" depending on the chosen language.
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    [TextArea] public string en;
    [TextArea] public string tr;

    void OnEnable() { Loc.Changed += Apply; Apply(); }
    void OnDisable() { Loc.Changed -= Apply; }

    public void Apply()
    {
        TMP_Text t = GetComponent<TMP_Text>();
        if (t != null) t.text = Loc.TR && !string.IsNullOrEmpty(tr) ? tr : en;
    }
}
