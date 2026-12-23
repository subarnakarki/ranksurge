using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>The player's comfort settings for battle: shake, flashing and vibration. Kept on this phone, like the sound settings.</summary>
    public static class FeelSettings
    {
        const string ShakeKey = "feel-shake", FlashKey = "feel-reduce-flash", BuzzKey = "feel-vibration";
        static int _shake = -1, _flash = -1, _buzz = -1;

        /// <summary>0 off, 1 half, 2 full.</summary>
        public static int Shake
        {
            get => _shake >= 0 ? _shake : _shake = Mathf.Clamp(PlayerPrefs.GetInt(ShakeKey, 2), 0, 2);
            set => Save(ShakeKey, _shake = Mathf.Clamp(value, 0, 2));
        }

        public static float ShakeScale => Shake * 0.5f;
        public static string ShakeName => Shake == 0 ? "Off" : Shake == 1 ? "Half" : "Full";

        public static bool ReduceFlashing
        {
            get => (_flash >= 0 ? _flash : _flash = PlayerPrefs.GetInt(FlashKey, 0)) == 1;
            set => Save(FlashKey, _flash = value ? 1 : 0);
        }

        /// <summary>The brightest a body may flash when it is hit.</summary>
        public static float FlashCap => ReduceFlashing ? 0.35f : 1f;

        public static bool Vibration
        {
            get => (_buzz >= 0 ? _buzz : _buzz = PlayerPrefs.GetInt(BuzzKey, 1)) == 1;
            set => Save(BuzzKey, _buzz = value ? 1 : 0);
        }

        static void Save(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
    }
}
