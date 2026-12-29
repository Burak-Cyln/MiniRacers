using UnityEngine;
using UnityEngine.SceneManagement;

// Every track of the game: its scene, its pictures and its best lap.
// A new track = a new line here + its scene (see Docs/NOTLAR.md).
public static class Tracks
{
    public class Track
    {
        public string scene, en, tr;
        public string card;            // small picture for the menu     (Assets/Resources)
        public string map;             // small map beside the lap panel (Assets/Resources)
        public string night;           // track picture for the night    (Assets/Resources)
        public string bestKey;         // where the best lap is kept
        public Color32 edge, nightEdge;   // colour outside the track picture, same as the edge of the picture
        public bool snow;              // snow is falling

        public string Name { get { return Loc.T(en, tr); } }
        public float BestLap
        {
            get { return PlayerPrefs.GetFloat(bestKey, 0f); }
            set { PlayerPrefs.SetFloat(bestKey, value); PlayerPrefs.Save(); }
        }
    }

    public static readonly Track[] All =
    {
        new Track { scene = "GameScreen", en = "GREEN VALLEY", tr = "YEŞİL VADİ", card = "TrackForest", map = "MiniMap", night = "NightTrack", bestKey = "BestLap",
                    edge = new Color32(114, 222, 60, 255), nightEdge = new Color32(16, 43, 54, 255) },
        new Track { scene = "SnowTrack", en = "SNOW PEAK", tr = "KAR ZİRVESİ", card = "TrackSnow", map = "MiniMapSnow", night = "SnowNight", bestKey = "BestLapSnow",
                    edge = new Color32(234, 244, 253, 255), nightEdge = new Color32(27, 45, 91, 255), snow = true },
    };

    // Chosen in the menu, kept between games
    public static int Selected
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("Track", 0), 0, All.Length - 1); }
        set { PlayerPrefs.SetInt("Track", Mathf.Clamp(value, 0, All.Length - 1)); PlayerPrefs.Save(); }
    }

    // The one that is being driven right now
    public static Track Current
    {
        get
        {
            string scene = SceneManager.GetActiveScene().name;
            foreach (Track t in All) if (t.scene == scene) return t;
            return All[0];
        }
    }

    public static string FormatTime(float t)
    {
        int minutes = (int)(t / 60f);
        float seconds = t - minutes * 60f;
        return minutes + ":" + seconds.ToString("00.0");
    }
}
