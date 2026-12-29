using UnityEngine;

// Chosen difficulty and other settings, kept between games. 0 = Easy, 1 = Medium, 2 = Hard
public static class GameSettings
{
    public static int Difficulty
    {
        get { return PlayerPrefs.GetInt("Difficulty", 1); }
        set { PlayerPrefs.SetInt("Difficulty", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    // Race at night (chosen under the difficulty window)
    public static bool Night
    {
        get { return PlayerPrefs.GetInt("Night", 0) == 1; }
        set { PlayerPrefs.SetInt("Night", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Phone: brake, power and rewind on the left, the arrows on the right
    public static bool ButtonsLeft
    {
        get { return PlayerPrefs.GetInt("ButtonsLeft", 0) == 1; }
        set { PlayerPrefs.SetInt("ButtonsLeft", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // The camera shakes when the player crashes
    public static bool Shake
    {
        get { return PlayerPrefs.GetInt("Shake", 1) == 1; }
        set { PlayerPrefs.SetInt("Shake", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Fastest lap on this track in seconds, 0 = none yet (every track has its own)
    public static float BestLap
    {
        get { return Tracks.Current.BestLap; }
        set { Tracks.Current.BestLap = value; }
    }

    // AI top speed / acceleration multiplier
    public static float AISpeed { get { return new[] { 0.88f, 0.95f, 1.04f }[Difficulty]; } }

    // AI corner bravery range
    public static Vector2 AICorner { get { return new[] { new Vector2(0.85f, 0.95f), new Vector2(0.85f, 1f), new Vector2(0.95f, 1.05f) }[Difficulty]; } }
}
