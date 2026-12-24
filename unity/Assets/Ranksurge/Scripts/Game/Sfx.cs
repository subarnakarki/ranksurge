using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>The three volume settings, kept on this device. Stored as shown in Settings, squared when used so each step sounds the same size.</summary>
    public static class Volumes
    {
        public static float Music { get => Get("vol-music"); set => Set("vol-music", value); }
        public static float Effects { get => Get("vol-effects"); set => Set("vol-effects", value); }
        public static float Voices { get => Get("vol-voices"); set => Set("vol-voices", value); }

        static readonly Dictionary<string, float> _values = new Dictionary<string, float>();

        static float Get(string key)
        {
            if (_values.TryGetValue(key, out var v)) return v;
            // Before 2026-12-23 music was used as stored (55% at first) and effects were only on or off.
            float first = key == "vol-music" ? Mathf.Round(Mathf.Sqrt(PlayerPrefs.GetFloat("music-volume", 0.55f)) * 10) / 10
                : key == "vol-effects" ? PlayerPrefs.GetInt("sfx-muted", 0) == 1 ? 0 : 1 : 1;
            return _values[key] = Mathf.Clamp01(PlayerPrefs.GetFloat(key, first));
        }

        static void Set(string key, float value)
        {
            _values[key] = value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Plays the sound effects, which Core/Synth makes at startup (no audio files). Everything passes one limiter on the
    /// camera's listener, so hits landing together don't crackle.
    /// </summary>
    public static class Sfx
    {
        /// <summary>Room left for several sounds at once: 3 dB under full.</summary>
        const float Headroom = 0.7f;
        /// <summary>The same sound started again this soon is the same moment: play it once.</summary>
        const float SameMoment = 0.04f;

        static AudioSource[] _pool;
        static int _next;
        static readonly Dictionary<AudioClip, float> _last = new Dictionary<AudioClip, float>();
        static readonly Dictionary<AudioClip, AudioClip[]> _takes = new Dictionary<AudioClip, AudioClip[]>();
        static readonly Dictionary<AudioClip, int> _lastTake = new Dictionary<AudioClip, int>();

        public static AudioClip Click, Hit, HeavyHit, Slash, Zap, Fire, Ice, Heal, Shield, Chain, Whoosh, Ult, Victory, Defeat, Reveal, RevealBig, Coin, Boom, Stun;
        public static AudioClip Crit, Soak, Good, Bad, Poison, Turn, Ready, Fallen;

        public static void Init(GameObject host)
        {
            _pool = new AudioSource[10];
            for (int i = 0; i < _pool.Length; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0;
                _pool[i] = s;
            }
            Click = Make("click"); Hit = Make("hit"); HeavyHit = Make("heavy"); Slash = Make("slash"); Zap = Make("zap"); Fire = Make("fire");
            Ice = Make("ice"); Heal = Make("heal"); Shield = Make("shield"); Chain = Make("chain"); Whoosh = Make("whoosh"); Ult = Make("ult");
            Victory = Make("victory"); Defeat = Make("defeat"); Reveal = Make("reveal"); RevealBig = Make("reveal-big"); Coin = Make("coin");
            Boom = Make("boom"); Stun = Make("stun"); Crit = Make("crit"); Soak = Make("soak"); Good = Make("good"); Bad = Make("bad");
            Poison = Make("poison"); Turn = Make("turn"); Ready = Make("ready"); Fallen = Make("fallen");
            var ears = Object.FindObjectOfType<AudioListener>();
            if (ears && !ears.GetComponent<MixLimiter>()) ears.gameObject.AddComponent<MixLimiter>();
        }

        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            float level = Volumes.Effects;
            // Nothing was touched: a swing through the air instead of the thud.
            if (Fx.Whiff && clip != null && (clip == Hit || clip == HeavyHit)) { clip = Whoosh; volume = 0.5f; pitch = 1f; }
            if (level <= 0 || clip == null || _pool == null) return;
            float now = Time.unscaledTime;
            if (_last.TryGetValue(clip, out float at) && now - at < SameMoment && now >= at) return;
            _last[clip] = now;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            s.pitch = pitch * Random.Range(0.96f, 1.04f);
            s.PlayOneShot(Take(clip), volume * Headroom * level * level * Random.Range(0.92f, 1.08f));
        }

        /// <summary>Another version of a sound that repeats all the time, never the one just heard.</summary>
        static AudioClip Take(AudioClip clip)
        {
            if (!_takes.TryGetValue(clip, out var all)) return clip;
            _lastTake.TryGetValue(clip, out int was);
            int i = (was + Random.Range(1, all.Length)) % all.Length;
            _lastTake[clip] = i;
            return all[i];
        }

        static AudioClip Make(string name)
        {
            var first = Clip(name, 0);
            if (Synth.Repeated.Contains(name)) _takes[first] = Enumerable.Range(0, Synth.Takes).Select(i => i == 0 ? first : Clip(name, i)).ToArray();
            return first;
        }

        static AudioClip Clip(string name, int take)
        {
            var data = Synth.Make(name, take);
            var clip = AudioClip.Create(name + (take > 0 ? "-" + take : ""), data.Length, 1, Synth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>The limiter on the whole mix. Unity runs OnAudioFilterRead on the audio thread, so nothing is allocated there after the first block.</summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class MixLimiter : MonoBehaviour
    {
        volatile int _rate;
        int _madeFor;
        Limiter _limiter;

        void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += Changed;
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= Changed;

        // Headphones or Bluetooth can change the output rate.
        void Changed(bool deviceWasChanged) => _rate = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] data, int channels)
        {
            int rate = _rate;
            if (rate <= 0) return;
            if (_limiter == null || _limiter.Channels != channels || _madeFor != rate) { _limiter = new Limiter(rate, channels); _madeFor = rate; }
            _limiter.Process(data);
        }
    }
}
