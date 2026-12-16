using UnityEngine;

// Music and sound effect switches, remembered between games (main menu, top right).
public static class GameAudio
{
    public static bool MusicOn
    {
        get { return PlayerPrefs.GetInt("MusicOn", 1) == 1; }
        set { PlayerPrefs.SetInt("MusicOn", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool SfxOn
    {
        get { return PlayerPrefs.GetInt("SfxOn", 1) == 1; }
        set { PlayerPrefs.SetInt("SfxOn", value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
