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

    [MenuItem("Tools/Reset Rewards, Missions, Best Lap, Settings")]
    static void ResetDaily()
    {
        foreach (string k in new[] { "DailyLast", "DailyDay", "MissionDay", "BestLap", "Night", "ButtonsLeft" }) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        Debug.Log("Daily reward, missions, best lap, night and button side are new again.");
    }
}
