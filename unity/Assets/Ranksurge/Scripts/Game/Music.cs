using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Plays the music loops, which Core/MusicSynth makes on a background thread (no audio files): city for menus and the
    /// map, battle, boss battle and story scenes. Tracks crossfade. The loops for bosses and stories are made when first wanted.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public enum Track { None, City, Battle, Boss, Story }

        const float Fade = 1.2f;
        /// <summary>A long frame (a battle loading) must not finish a fade in one step.</summary>
        const float LongestStep = 1 / 20f;

        static Music _i;
        AudioSource _a, _b;
        /// <summary>How far each side of the crossfade is in, 0 to 1.</summary>
        float _inA, _inB, _levelA, _levelB, _dip = 1;
        readonly Dictionary<Track, Task<float[]>> _notes = new Dictionary<Track, Task<float[]>>();
        readonly Dictionary<Track, AudioClip> _clips = new Dictionary<Track, AudioClip>();
        Track _want = Track.None, _playing = Track.None;

        /// <summary>Who has asked for quieter music, and how quiet. The lowest wins; each lets go of its own.</summary>
        static readonly Dictionary<object, float> _dips = new Dictionary<object, float>();
        public static void Dip(object who, float to) => _dips[who] = to;
        public static void Release(object who) => _dips.Remove(who);

        /// <summary>The player's own music or podcast is on, so ours stays silent. Effects still play.</summary>
        public static bool PlayersOwn { get; private set; }

        public static void Init(GameObject host)
        {
            _i = host.AddComponent<Music>();
            _i._a = host.AddComponent<AudioSource>();
            _i._b = host.AddComponent<AudioSource>();
            foreach (var s in new[] { _i._a, _i._b }) { s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; }
            // Asked before our own music starts, or Android would count ours.
            PlayersOwn = OtherMusicPlaying();
            // Tens of millions of sine calls: on the main thread this froze the first screen and the first battle.
            // One loop at a time, so it uses one core, and the battle loop is ready long before the first fight.
            _i._notes[Track.City] = Task.Run(MusicSynth.City);
            _i._notes[Track.Battle] = _i._notes[Track.City].ContinueWith(_ => MusicSynth.Battle(false), TaskScheduler.Default);
        }

        public static void Play(Track t)
        {
            if (_i == null) return;
            _i._want = t;
            _dips.Clear();
            if (t != Track.None && !_i._notes.ContainsKey(t)) _i._notes[t] = Task.Run(() => t == Track.Boss ? MusicSynth.Battle(true) : MusicSynth.Story());
        }

        /// <summary>Quick silence for the end of a battle: the victory or defeat tune plays alone.</summary>
        public static void Hush() => Dip(HushKey, 0);
        static readonly object HushKey = new object();

        /// <summary>After the tune: the calm loop, under the results.</summary>
        public static void AfterBattle(MonoBehaviour host, float seconds) => host.StartCoroutine(Later(seconds));
        static IEnumerator Later(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Play(Track.City);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            // A track that is still being computed starts as soon as it is ready; until then the old one plays on.
            if (_want != _playing && Ready(_want))
            {
                // The old track fades out on _b while the new one starts on _a.
                (_a, _b) = (_b, _a);
                (_inA, _inB) = (0, _inA);
                _levelB = _levelA;
                // Silenced for the victory tune: the battle loop must not come back up as it fades out.
                if (_dip < 0.05f) _inB = 0;
                _a.clip = _want == Track.None ? null : Clip(_want);
                _levelA = _want == Track.City || _want == Track.Story ? 0.7f : 0.8f;
                if (_a.clip != null) _a.Play();
                _playing = _want;
            }
            // Changing headphones can stop every source: start the loop again.
            else if (_a.clip != null && !_a.isPlaying && !AudioListener.pause && Application.isFocused) _a.Play();

            float dip = 1;
            foreach (var d in _dips.Values) dip = Mathf.Min(dip, d);
            _dip = Mathf.MoveTowards(_dip, dip, dt / (dip < _dip ? 0.2f : 0.7f));
            _inA = Mathf.MoveTowards(_inA, _a.clip != null ? 1 : 0, dt / Fade);
            _inB = Mathf.MoveTowards(_inB, 0, dt / Fade);
            float level = PlayersOwn ? 0 : Volumes.Music * Volumes.Music * _dip;
            _a.volume = _inA * _levelA * level;
            _b.volume = _inB * _levelB * level;
            if (_inB <= 0 && _b.isPlaying) _b.Stop();
        }

        void OnApplicationPause(bool paused)
        {
            // Our own sound is stopped while the game is away, so what Android reports on the way back is someone else's.
            if (!paused) PlayersOwn = OtherMusicPlaying();
        }

        /// <summary>Whether another app is playing music right now. Only Android can say; anything else, or an error, is "no".</summary>
        static bool OtherMusicPlaying()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
                    return audio.Call<bool>("isMusicActive");
            }
            catch (Exception e) { Debug.LogWarning("Could not ask about other music: " + e.Message); }
#endif
            return false;
        }

        bool Ready(Track t) => t == Track.None || (_notes.TryGetValue(t, out var n) && n.IsCompleted);

        AudioClip Clip(Track t)
        {
            if (_clips.TryGetValue(t, out var made)) return made;
            var notes = _notes[t];
            if (notes.IsFaulted) { Debug.LogWarning($"The {t} music could not be made: {notes.Exception?.GetBaseException().Message}"); return _clips[t] = null; }
            var clip = AudioClip.Create("music-" + t.ToString().ToLowerInvariant(), notes.Result.Length, 1, MusicSynth.Rate, false);
            clip.SetData(notes.Result, 0);
            // The clip holds its own copy now.
            _notes[t] = Task.FromResult(Array.Empty<float>());
            return _clips[t] = clip;
        }
    }
}
