using UnityEngine;

// Phone vibration: short and light for small things, stronger for crashes. Switched off in the settings.
// Does nothing on a computer.
public static class Haptics
{
    public static bool On
    {
        get { return PlayerPrefs.GetInt("Vibration", 1) == 1; }
        set { PlayerPrefs.SetInt("Vibration", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void Light() { Play(18, 70); }      // power box, power used
    public static void Medium() { Play(38, 150); }    // oil, rewind, small crash
    public static void Heavy() { Play(75, 255); }     // hard crash

    private static float last = -1f;

    // ms = how long, strength = 1..255 (phones before Android 8 only know how long)
    static void Play(long ms, int strength)
    {
        if (!On || !MobileControls.IsPhone) return;
        if (Mathf.Abs(Time.unscaledTime - last) < 0.06f) return;   // not two at once
        last = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!looked) Find();
        // Because of this line Unity also asks Android for the vibration permission
        if (vibrator == null) { if (strength > 200) Handheld.Vibrate(); return; }
        try
        {
            if (api >= 26)
            {
                using (AndroidJavaClass effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot", ms, strength))
                    vibrator.Call("vibrate", effect);
            }
            else vibrator.Call("vibrate", ms);
        }
        catch (System.Exception e) { Debug.LogWarning("Vibration: " + e.Message); vibrator = null; }
#elif UNITY_IOS && !UNITY_EDITOR
        if (strength > 200) Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int api;
    private static bool looked;

    static void Find()
    {
        looked = true;
        try
        {
            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION")) api = version.GetStatic<int>("SDK_INT");
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator != null && !vibrator.Call<bool>("hasVibrator")) vibrator = null;
        }
        catch (System.Exception e) { Debug.LogWarning("Vibration: " + e.Message); }
    }
#endif
}
