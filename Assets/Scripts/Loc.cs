using System;
using UnityEngine;

// English / Turkish. Loc.T("Lap", "Tur") returns the text in the chosen language.
public static class Loc
{
    public static event Action Changed;

    // 0 = English, 1 = Turkish (kept between games). The first time: the language of the phone
    public static int Language
    {
        get { return PlayerPrefs.GetInt("Language", Application.systemLanguage == SystemLanguage.Turkish ? 1 : 0); }
        set
        {
            PlayerPrefs.SetInt("Language", Mathf.Clamp(value, 0, 1));
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }
    }

    public static bool TR { get { return Language == 1; } }

    public static string T(string en, string tr) { return TR ? tr : en; }
}
