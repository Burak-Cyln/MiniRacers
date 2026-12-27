using System.Collections.Generic;
using UnityEngine;

// If the game opens on a vertical (portrait) monitor, it moves itself to a horizontal one.
// Only in the built game; the editor is not affected.
public static class DisplayFix
{
    // Phones: always sideways (both ways round) and 60 FPS
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SetupPhone()
    {
        // UnityEngine.Device = the same, but it also works in the editor's Simulator
        if (!UnityEngine.Device.Application.isMobilePlatform) return;
        UnityEngine.Device.Screen.autorotateToLandscapeLeft = true;
        UnityEngine.Device.Screen.autorotateToLandscapeRight = true;
        UnityEngine.Device.Screen.autorotateToPortrait = false;
        UnityEngine.Device.Screen.autorotateToPortraitUpsideDown = false;
        UnityEngine.Device.Screen.orientation = ScreenOrientation.AutoRotation;
        Application.targetFrameRate = 60;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MoveToLandscape()
    {
        if (Application.isEditor || Application.isMobilePlatform) return;

        DisplayInfo current = Screen.mainWindowDisplayInfo;
        if (current.width >= current.height) return;   // already on a horizontal screen

        List<DisplayInfo> displays = new List<DisplayInfo>();
        Screen.GetDisplayLayout(displays);

        // Pick the biggest horizontal monitor
        int best = -1;
        for (int i = 0; i < displays.Count; i++)
        {
            DisplayInfo d = displays[i];
            if (d.width < d.height) continue;
            if (best < 0 || d.width * d.height > displays[best].width * displays[best].height) best = i;
        }
        if (best < 0) return;

        DisplayInfo target = displays[best];
        Screen.MoveMainWindowTo(target, Vector2Int.zero);
    }
}
