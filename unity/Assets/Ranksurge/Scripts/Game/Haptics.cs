using System;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Short vibrations on hits. Android 10 and later plays the phone's own tick, click and heavy click;
    /// older phones get a short pulse. Does nothing in the editor or when the setting is off.
    /// </summary>
    public static class Haptics
    {
        static AndroidJavaObject _vibrator;
        static AndroidJavaClass _effect;
        static int _api;
        static bool _ready, _broken;

        public static void Play(Buzz buzz)
        {
            if (buzz == Buzz.None || !FeelSettings.Vibration || _broken || Application.platform != RuntimePlatform.Android) return;
            try
            {
                if (!_ready) Prepare();
                if (_vibrator == null) return;
                long ms = buzz == Buzz.Light ? 10 : buzz == Buzz.Medium ? 20 : 35;
                if (_api < 26) { _vibrator.Call("vibrate", ms); return; }
                // VibrationEffect: EFFECT_TICK 2, EFFECT_CLICK 0, EFFECT_HEAVY_CLICK 5; DEFAULT_AMPLITUDE -1.
                using var e = _api >= 29
                    ? _effect.CallStatic<AndroidJavaObject>("createPredefined", buzz == Buzz.Light ? 2 : buzz == Buzz.Medium ? 0 : 5)
                    : _effect.CallStatic<AndroidJavaObject>("createOneShot", ms, -1);
                _vibrator.Call("vibrate", e);
            }
            catch (Exception ex)
            {
                _broken = true;
                Debug.LogWarning("Vibration unavailable: " + ex.Message);
            }
        }

        static void Prepare()
        {
            _ready = true;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _api = version.GetStatic<int>("SDK_INT");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (_vibrator != null && !_vibrator.Call<bool>("hasVibrator")) _vibrator = null;
            if (_api >= 26) _effect = new AndroidJavaClass("android.os.VibrationEffect");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Never called. Unity adds the VIBRATE permission to the app when the code uses Handheld.Vibrate,
        /// and without that permission Prepare's vibrator refuses to run.</summary>
        [UnityEngine.Scripting.Preserve]
        static void KeepsThePermission() => Handheld.Vibrate();
#endif
    }
}
