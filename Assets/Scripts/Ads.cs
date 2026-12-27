using System;

// Rewarded videos. There is no ad network yet: for now the reward is given straight away.
// When ads are added, only this file changes: show the video, then call done(true) if it was watched.
public static class Ads
{
    public static void ShowRewarded(Action<bool> done)
    {
        if (done != null) done(true);
    }
}
