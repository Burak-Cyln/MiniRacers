using UnityEngine;

// Chosen difficulty, kept between games. 0 = Easy, 1 = Medium, 2 = Hard
public static class GameSettings
{
    public static int Difficulty
    {
        get { return PlayerPrefs.GetInt("Difficulty", 1); }
        set { PlayerPrefs.SetInt("Difficulty", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    // AI top speed / acceleration multiplier
    public static float AISpeed { get { return new[] { 0.88f, 0.95f, 1.04f }[Difficulty]; } }

    // AI corner bravery range
    public static Vector2 AICorner { get { return new[] { new Vector2(0.85f, 0.95f), new Vector2(0.85f, 1f), new Vector2(0.95f, 1.05f) }[Difficulty]; } }
}
