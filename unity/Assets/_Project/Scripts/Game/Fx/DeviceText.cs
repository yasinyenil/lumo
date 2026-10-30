using UnityEngine;

namespace Lumo.Game.Fx
{
    /// <summary>Reads the phone's text size setting: Android's font scale, iOS's Dynamic Type (LumoDevice.mm). 1 elsewhere.</summary>
    public static class DeviceText
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern float LumoFontScale();
#endif

        public static float Scale()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                return LumoFontScale();
#elif UNITY_ANDROID && !UNITY_EDITOR
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var config = resources.Call<AndroidJavaObject>("getConfiguration");
                return config.Get<float>("fontScale");
#else
                return 1f;
#endif
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Lumo] Device text size unavailable: " + e.Message);
                return 1f;
            }
        }
    }
}
