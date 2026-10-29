using UnityEngine;

namespace Lumo.Game.Fx
{
    public enum HapticKind { Tick, Lit, Success }

    /// <summary>
    /// Short taps of the phone's vibration motor (docs/08 "Haptik"): a light tick when a piece turns, a firmer tap when a
    /// lamp lights, a success pattern when the level is solved. iOS uses UIImpactFeedbackGenerator / UINotification
    /// feedback (Plugins/iOS/LumoHaptics.mm); Android uses View.performHapticFeedback, which needs no permission and
    /// follows the phone's own "touch vibration" setting. No SDK (docs/10). Off when the player turns it off or reduces
    /// effects; callers check that.
    /// </summary>
    public static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void LumoHaptic(int kind);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _view;
        static int _sdk;

        // HapticFeedbackConstants
        const int ClockTick = 4, VirtualKey = 1, Confirm = 16, LongPress = 0;

        static AndroidJavaObject View()
        {
            if (_view != null) return _view;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _view = activity.Call<AndroidJavaObject>("getWindow").Call<AndroidJavaObject>("getDecorView");
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            _sdk = version.GetStatic<int>("SDK_INT");
            return _view;
        }
#endif

        public static void Play(HapticKind kind)
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                LumoHaptic((int)kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
                var view = View();
                int constant = kind == HapticKind.Tick ? ClockTick : kind == HapticKind.Lit ? VirtualKey : _sdk >= 30 ? Confirm : LongPress;
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() => view.Call<bool>("performHapticFeedback", constant)));
#endif
            }
            catch (System.Exception e)
            {
                // Vibration is a nicety; a device without it must never break the game.
                Debug.LogWarning("[Lumo] Haptics unavailable: " + e.Message);
            }
        }
    }
}
