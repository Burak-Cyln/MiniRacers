using UnityEngine;

// Music and sound effect switches and levels, remembered between games.
// Switches: main menu (top right) and pause. Sliders: settings.
public static class GameAudio
{
    const float Usual = 0.7f;   // switched on again after the slider was pulled down to 0

    private static float music = -1f, sfx = -1f;   // -1 = not read yet

    public static bool MusicOn
    {
        get { return PlayerPrefs.GetInt("MusicOn", 1) == 1; }
        set
        {
            PlayerPrefs.SetInt("MusicOn", value ? 1 : 0);
            if (value && MusicLevel <= 0f) MusicLevel = Usual;
            PlayerPrefs.Save();
        }
    }

    public static bool SfxOn
    {
        get { return PlayerPrefs.GetInt("SfxOn", 1) == 1; }
        set
        {
            PlayerPrefs.SetInt("SfxOn", value ? 1 : 0);
            if (value && SfxLevel <= 0f) SfxLevel = Usual;
            PlayerPrefs.Save();
        }
    }

    // 0..1. Pulled down to 0 = switched off, anything above = switched on
    public static float MusicLevel
    {
        get { if (music < 0f) music = PlayerPrefs.GetFloat("MusicLevel", 1f); return music; }
        set
        {
            music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("MusicLevel", music);
            PlayerPrefs.SetInt("MusicOn", music > 0f ? 1 : 0);
        }
    }

    public static float SfxLevel
    {
        get { if (sfx < 0f) sfx = PlayerPrefs.GetFloat("SfxLevel", 1f); return sfx; }
        set
        {
            sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("SfxLevel", sfx);
            PlayerPrefs.SetInt("SfxOn", sfx > 0f ? 1 : 0);
        }
    }

    // What every sound is multiplied with right now (0 when switched off)
    public static float Music { get { return MusicOn ? MusicLevel : 0f; } }
    public static float Sfx { get { return SfxOn ? SfxLevel : 0f; } }
}
