using UnityEngine;

// Short haptic cues via Android's system haptic feedback: no VIBRATE permission, and it follows the user's
// system "touch vibration" setting. Silent in the Editor and on other platforms. Toggle with Haptics.Enabled.
public static class Haptics
{
    const string PrefKey = "haptics_enabled";

    // android.view.HapticFeedbackConstants
    const int LongPress = 0, VirtualKey = 1, Confirm = 16, Reject = 17;  // Confirm/Reject need Android 11 (API 30)

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Light tick: turn choice locked, pothole bump, order delivered.
    public static void ConfirmTick() => Cue(Confirm, VirtualKey);

    // Stronger hit: collision.
    public static void Impact() => Cue(LongPress, LongPress);

    // Failure: order cancelled (time out or Q = 0).
    public static void Fail() => Cue(Reject, LongPress);

    // Plays 'modern' on Android 11+ and 'legacy' before; any Java error turns haptics off for the session.
    static void Cue(int modern, int legacy)
    {
        if (!Enabled || broken)
            return;
        try
        {
            Play(SdkInt >= 30 ? modern : legacy);
        }
        catch (System.Exception e)
        {
            broken = true;
            Debug.LogWarning($"Haptics off: {e.Message}");
        }
    }

    static bool broken;

#if UNITY_ANDROID && !UNITY_EDITOR
    static int sdk = -1;
    static AndroidJavaObject activity, decorView;
    static AndroidJavaRunnable runnable;
    static readonly System.Collections.Generic.Queue<int> waiting = new System.Collections.Generic.Queue<int>();

    static int SdkInt
    {
        get
        {
            if (sdk < 0)
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    sdk = version.GetStatic<int>("SDK_INT");
            return sdk;
        }
    }

    // The activity, decor view and UI-thread runnable are looked up once and reused; cues wait in a queue that the
    // UI thread drains, so two cues in one frame both play.
    static void Play(int feedback)
    {
        if (activity == null)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            runnable = new AndroidJavaRunnable(() =>
            {
                try
                {
                    if (decorView == null)
                    {
                        using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
                        decorView = window.Call<AndroidJavaObject>("getDecorView");
                    }
                    while (true)
                    {
                        int next;
                        lock (waiting)
                        {
                            if (waiting.Count == 0)
                                return;
                            next = waiting.Dequeue();
                        }
                        decorView.Call<bool>("performHapticFeedback", next);
                    }
                }
                catch (System.Exception e)  // an exception here would reach Java on the UI thread and crash the app
                {
                    broken = true;
                    Debug.LogWarning($"Haptics off: {e.Message}");
                }
            });
        }
        lock (waiting)
            waiting.Enqueue(feedback);
        activity.Call("runOnUiThread", runnable);
    }
#else
    static int SdkInt => 0;
    static void Play(int feedback) { }
#endif
}
