using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Plays the music loops, which Core/MusicSynth makes on a background thread (no audio files): city for menus and the
    /// map, battle, boss battle and story scenes, and the pieces for a won and a lost battle. Tracks crossfade. The loops for bosses and stories are made when first wanted.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public enum Track { None, City, Battle, Boss, Story, Victory, Defeat }
        /// <summary>Played once, straight after a battle. The city loop follows by itself.</summary>
        static bool Once(Track t) => t == Track.Victory || t == Track.Defeat;

        const float Fade = 1.2f, EndFade = 0.35f, LastPart = 2f;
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

        /// <summary>The player's own music or podcast was on when the game started, so ours stays silent. Effects still play.</summary>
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
            _dips.Clear();
            // Back to the map while the victory piece plays: it ends in the city loop anyway, so let it finish.
            if (t == Track.City && Once(_i._want)) return;
            _i._want = t;
            _i.Make(t);
            // Short, so they are ready long before the fight is.
            if (t == Track.Battle || t == Track.Boss) { _i.Make(Track.Victory); _i.Make(Track.Defeat); }
        }

        void Make(Track t)
        {
            if (t == Track.None || _notes.ContainsKey(t)) return;
            _notes[t] = Task.Run(() => t == Track.Boss ? MusicSynth.Battle(true) : t == Track.Victory ? MusicSynth.Victory() : t == Track.Defeat ? MusicSynth.Defeat() : MusicSynth.Story());
        }

        /// <summary>The last blow has landed: the battle loop steps back while they fall, but never stops.</summary>
        public static void BattleOver() => Dip(OverKey, 0.5f);
        static readonly object OverKey = new object();

        /// <summary>The victory or defeat piece takes over from the battle loop. With music off, or the player's own on, the short effect plays instead.</summary>
        public static void BattleEnd(bool won)
        {
            Play(won ? Track.Victory : Track.Defeat);
            if (_i == null || PlayersOwn || Volumes.Music <= 0) Cue(won);
        }
        static void Cue(bool won) => Sfx.Play(won ? Sfx.Victory : Sfx.Defeat, 0.9f);

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            // The end of the victory or defeat piece: the calm loop comes in as it fades. The same if the phone stopped it halfway.
            bool over = Once(_playing) && (_a.clip == null || _a.time > _a.clip.length - LastPart || !_a.isPlaying && !AudioListener.pause && Application.isFocused);
            if (over && _want == _playing) _want = Track.City;
            // Its follower is still being made: something that is ready plays until then, so the piece neither starts over nor leaves a gap.
            var next = Ready(_want) ? _want : !over ? _playing : _want == Track.Boss && Ready(Track.Battle) ? Track.Battle : Ready(Track.City) ? Track.City : _playing;
            // A track that is still being computed starts as soon as it is ready; until then the old one plays on.
            if (next != _playing)
            {
                // The old track fades out on _b while the new one starts on _a.
                (_a, _b) = (_b, _a);
                (_inA, _inB) = (0, _inA);
                _levelB = _levelA;
                // The victory piece starts on its first note, at full level; the battle loop goes from where it was, never up again.
                if (Once(next)) { _inA = 1; _levelB *= _dip; _dip = 1; }
                _a.clip = next == Track.None ? null : Clip(next);
                // The piece could not be made: the short effect still says how it ended.
                if (Once(next) && _a.clip == null && !PlayersOwn && Volumes.Music > 0) Cue(next == Track.Victory);
                _levelA = next == Track.City || next == Track.Story ? 0.7f : 0.8f;
                _a.loop = !Once(next);
                if (_a.clip != null) { _a.time = 0; _a.Play(); }
                _playing = next;
            }
            // Changing headphones can stop every source: start the loop again.
            else if (_a.clip != null && !Once(_playing) && !_a.isPlaying && !AudioListener.pause && Application.isFocused) _a.Play();

            float dip = 1;
            foreach (var d in _dips.Values) dip = Mathf.Min(dip, d);
            _dip = Mathf.MoveTowards(_dip, dip, dt / (dip < _dip ? 0.2f : 0.7f));
            _inA = Mathf.MoveTowards(_inA, _a.clip != null ? 1 : 0, dt / Fade);
            _inB = Mathf.MoveTowards(_inB, 0, dt / (Once(_playing) ? EndFade : Fade));
            float level = PlayersOwn ? 0 : Volumes.Music * Volumes.Music * _dip;
            _a.volume = _inA * _levelA * level;
            _b.volume = _inB * _levelB * level;
            if (_inB <= 0 && _b.isPlaying) _b.Stop();
        }

        void OnApplicationPause(bool paused)
        {
            // Coming back can only bring our music back, never turn it off: Android counts the game's own sound, which is already
            // on again by now, so a "yes" here says nothing. Taking it at its word left the game without music after switching apps.
            // For the same reason it may stay off after the player's own music has ended: + in Settings turns it on.
            if (!paused && PlayersOwn) PlayersOwn = OtherMusicPlaying();
        }

        /// <summary>The player asked for the game's music in Settings: it plays, whatever else is on.</summary>
        public static void PlayOurs() => PlayersOwn = false;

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
