using UnityEditor;
using UnityEngine;

// Testing helpers for the shop
public static class ShopTools
{
    [MenuItem("Tools/Shop Test/Give 5000 Coins")]
    static void Give()
    {
        Garage.AddCoins(5000);
        Debug.Log("Coins: " + Garage.Coins + " (if the menu is open, press Play again to see it)");
    }

    // To look at every car and exhaust in the race
    [MenuItem("Tools/Shop Test/Own All Cars And Exhausts")]
    static void OwnAll()
    {
        foreach (Garage.Skin s in Garage.Skins) PlayerPrefs.SetInt(s.Key, 1);
        foreach (Garage.Skin s in Garage.Exhausts) PlayerPrefs.SetInt(s.Key, 1);
        PlayerPrefs.Save();
        Debug.Log("Every car and exhaust is yours now. Undo it with Reset Coins And Skins.");
    }

    [MenuItem("Tools/Shop Test/Reset Coins And Skins")]
    static void ResetShop()
    {
        PlayerPrefs.DeleteKey("Coins");
        PlayerPrefs.DeleteKey("SelectedSkin");
        PlayerPrefs.DeleteKey("Rewinds");
        PlayerPrefs.DeleteKey("SelectedTrail");
        foreach (Garage.Skin s in Garage.Skins) PlayerPrefs.DeleteKey(s.Key);
        foreach (Garage.Skin s in Garage.Exhausts) PlayerPrefs.DeleteKey(s.Key);
        PlayerPrefs.Save();
        Debug.Log("Shop reset.");
    }

    // The next PLAY opens the tutorial again, like on a new phone
    [MenuItem("Tools/Show Tutorial Again")]
    static void ShowTutorialAgain()
    {
        PlayerPrefs.DeleteKey("TutorialDone");
        PlayerPrefs.Save();
        Debug.Log("The tutorial opens at the next PLAY.");
    }

    // A new free spin and new video spins, as often as you like
    [MenuItem("Tools/Shop Test/New Wheel Spins")]
    static void ResetWheel()
    {
        foreach (string k in new[] { "WheelFree", "WheelVideoDay", "WheelVideos" }) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        Debug.Log("The lucky wheel has a free spin again.");
    }

    [MenuItem("Tools/Reset Rewards, Missions, Best Lap, Settings")]
    static void ResetDaily()
    {
        foreach (string k in new[] { "DailyLast", "DailyDay", "MissionDay", "BestLap", "BestLapSnow", "Track", "Night", "ButtonsLeft", "Vibration", "Shake", "MusicLevel", "SfxLevel", "LastTip" }) PlayerPrefs.DeleteKey(k);
        ResetWheel();
        Debug.Log("Daily reward, missions, wheel, best lap and settings are new again.");
    }
}
