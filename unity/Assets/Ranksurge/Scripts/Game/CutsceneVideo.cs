using System.IO;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Ranksurge.Game
{
    /// <summary>
    /// A story scene's video on a canvas of its own, under the game's buttons while it plays. When it is over it moves on top, holds
    /// its last picture over the next screen and fades away with its sound (plans/2026-12-25-story-videos.md).
    /// </summary>
    public sealed class CutsceneVideo : MonoBehaviour
    {
        const float FadeSeconds = 0.5f;
        /// <summary>The next screen may open in one long frame, which must not swallow the fade.</summary>
        const float LongestStep = 1 / 20f;

        VideoPlayer _player;
        AudioSource _sound;
        RenderTexture _frame;
        RawImage _picture;
        CanvasGroup _group;
        Canvas _canvas;
        bool _ended, _failed, _leaving;
        float _left = 1;

        /// <summary>Where a scene's video is: in the app, downloaded and checked, or null when it has none.</summary>
        public static string Find(string scene)
        {
            // The automatic tutorial run films the illustrated scenes: a build machine can't play these files.
            if (TutorialFlow.AutoPlay) return null;
            if (!SceneVideos.InApp(scene)) return VideoDownloads.PathFor(scene);
            string path = Application.streamingAssetsPath + "/Cutscenes/" + scene + ".mp4";
            // On Android it lies inside the app package, where File can't look: a missing one shows up as an error instead.
            return path.Contains("://") || File.Exists(path) ? path : null;
        }

        public static CutsceneVideo Play(string path)
        {
            var canvas = Ui.MakeCanvas("cutscene-video", 5);
            DontDestroyOnLoad(canvas.gameObject);
            var v = canvas.gameObject.AddComponent<CutsceneVideo>();
            v._canvas = canvas;
            // Nothing half made may stay behind: this canvas is black and would cover every screen after it.
            try { v.Begin(path); }
            catch { Destroy(canvas.gameObject); throw; }
            return v;
        }

        void Begin(string path)
        {
            // Nothing here takes a touch: Skip is on the game's own canvas, and the fade must not block the next screen.
            Destroy(GetComponent<GraphicRaycaster>());
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            Ui.Image(transform, Art.Pixel, Color.black, "black").rectTransform.Fill();
            var rt = Ui.Rect(transform, "picture");
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            _picture = rt.gameObject.AddComponent<RawImage>();
            _picture.enabled = false;

            _sound = gameObject.AddComponent<AudioSource>();
            _sound.playOnAwake = false;
            _sound.spatialBlend = 0;
            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = false;
            _player.waitForFirstFrame = true;
            _player.skipOnDrop = true;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.source = VideoSource.Url;
            _player.url = path;
            // Through an AudioSource, so the volume setting and the limiter hold for it. It has to be set before Prepare.
            _player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _player.controlledAudioTrackCount = 1;
            _player.EnableAudioTrack(0, true);
            _player.SetTargetAudioSource(0, _sound);
            _player.errorReceived += (_, why) => { Debug.LogWarning("Story video: " + why); _failed = true; };
            _player.loopPointReached += _ => _ended = true;
            _player.prepareCompleted += _ => Ready();
            AudioSettings.OnAudioConfigurationChanged += SoundChanged;
            Level();
            _player.Prepare();
        }

        void Ready()
        {
            if (_leaving || _frame != null) return;
            _frame = new RenderTexture(Mathf.Max(16, (int)_player.width), Mathf.Max(16, (int)_player.height), 0) { name = "cutscene-video" };
            _frame.Create();
            // Black until the first picture, not whatever was in that memory.
            var was = RenderTexture.active;
            RenderTexture.active = _frame;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = was;
            _player.targetTexture = _frame;
            _picture.texture = _frame;
            _picture.enabled = true;
            Fit();
            _player.Play();
            _sound.Play();
        }

        void Fit()
        {
            if (_frame == null) return;
            var room = ((RectTransform)transform).rect;
            var (w, h) = VideoWatch.Fit(room.width, room.height, _frame.width, _frame.height);
            _picture.rectTransform.sizeDelta = new Vector2(w, h);
        }

        public double Time => _failed || _player == null ? 0 : _player.time;
        public double Length => _player == null ? 0 : _player.length;
        public bool Ended => _ended;
        public bool Failed => _failed;

        /// <summary>The scene is over. Stays on top of the next screen until it has faded.</summary>
        public void FadeOut()
        {
            _leaving = true;
            _canvas.sortingOrder = 1000;
        }

        /// <summary>Gone at once: the illustrated scene takes over, or another screen came in between.</summary>
        public void Drop()
        {
            if (!_leaving && this) Destroy(gameObject);
        }

        void Update()
        {
            if (_leaving)
            {
                _left -= Mathf.Min(UnityEngine.Time.unscaledDeltaTime, LongestStep) / FadeSeconds;
                _group.alpha = Mathf.Clamp01(_left);
                if (_left <= 0) { Destroy(gameObject); return; }
            }
            Fit(); // a foldable can open while it plays
            Level();
        }

        void Level() => _sound.volume = Volumes.Voices * Volumes.Voices * Mathf.Clamp01(_left);

        // Changing headphones stops every source.
        void SoundChanged(bool deviceWasChanged) { if (_player != null && _player.isPlaying) _sound.Play(); }

        void OnApplicationPause(bool paused)
        {
            if (_player == null || _ended || _failed || !_player.isPrepared) return;
            if (paused) { _player.Pause(); return; }
            _player.Play();
            // Headphones pulled out, or a call, while away stops the sound, and the picture waits for it.
            if (!_sound.isPlaying) _sound.Play();
        }

        void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= SoundChanged;
            if (_player != null) { _player.Stop(); _player.targetTexture = null; }
            if (_frame != null) { _frame.Release(); Destroy(_frame); }
        }
    }
}
