using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Ranksurge.Core
{
    /// <summary>One downloadable story video, as listed in the bucket's videos.txt.</summary>
    public sealed class SceneVideo
    {
        public string scene;
        public int version;
        public long bytes;
        /// <summary>SHA-256 of the file, 64 lower-case hex digits.</summary>
        public string sha256;

        /// <summary>Its name in the bucket and on the phone. The version is in it, so a list and a file of different releases never mix.</summary>
        public string File => scene + ".v" + version + ".mp4";

        public bool Same(SceneVideo o) => o != null && o.scene == scene && o.version == version && o.bytes == bytes && o.sha256 == sha256;

        public override string ToString() => $"{scene} {version} {bytes} {sha256}";
    }

    /// <summary>Which story scenes have a video, and which to download next (plans/2026-12-25-story-videos.md).</summary>
    public static class SceneVideos
    {
        /// <summary>Scenes whose video ships inside the app: StreamingAssets/Cutscenes/&lt;scene id&gt;.mp4.</summary>
        public static readonly string[] Bundled = { Story.PrologueId };

        public static bool InApp(string scene) => Array.IndexOf(Bundled, scene) >= 0;

        public const string ListName = "videos.txt";
        const long Biggest = 200_000_000;

        /// <summary>
        /// Reads the list: "scene version bytes sha256" on each line, # for a remark. A line that makes no sense, or names a scene this
        /// version of the game doesn't have, is left out. Of two lines for one scene the higher version counts.
        /// </summary>
        public static List<SceneVideo> Read(string text)
        {
            var list = new List<SceneVideo>();
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var p = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length != 4 || p[0].StartsWith("#")) continue;
                if (Story.Get(p[0]) == null || InApp(p[0])) continue;
                if (!int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int version) || version < 1) continue;
                if (!long.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out long bytes) || bytes < 1 || bytes > Biggest) continue;
                string sha = p[3].ToLowerInvariant();
                if (sha.Length != 64 || !sha.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) continue;
                int had = list.FindIndex(v => v.scene == p[0]);
                if (had >= 0 && list[had].version >= version) continue;
                if (had >= 0) list.RemoveAt(had);
                list.Add(new SceneVideo { scene = p[0], version = version, bytes = bytes, sha256 = sha });
            }
            return list;
        }

        /// <summary>What is still to download, in order: the scenes the player hasn't seen, next one first, then the ones they have.</summary>
        public static List<SceneVideo> Queue(IEnumerable<SceneVideo> listed, IEnumerable<SceneVideo> onPhone, PlayerSave save)
        {
            var have = onPhone.ToList();
            return listed.Where(v => !have.Any(v.Same))
                .OrderBy(v => save != null && Story.Seen(save, v.scene) ? 1 : 0)
                .ThenBy(v => Array.FindIndex(Story.All, s => s.id == v.scene)).ToList();
        }
    }

    /// <summary>
    /// Where the bucket is, in Unity Cloud Content Delivery. It must be a public bucket: those need no password, and no key may
    /// ever be put in the app. The addresses follow https://docs.unity.com/en-us/oas-content-delivery-client/1.0.0.
    /// </summary>
    public sealed class VideoBucket
    {
        public string project = "", environment = "", bucket = "", badge = "";

        /// <summary>Downloads stay off, without a word to the player, until both IDs are filled in.</summary>
        public bool On => Guid.TryParseExact(project, "D", out _) && Guid.TryParseExact(bucket, "D", out _) && !string.IsNullOrWhiteSpace(badge);

        /// <summary>The address of a file in the badged release, or null while downloads are off. Always HTTPS.</summary>
        public string Url(string file) => !On ? null
            : $"https://{project}.client-api.unity3dusercontent.com/client_api/v1/"
              + (string.IsNullOrWhiteSpace(environment) ? "" : $"environments/{Uri.EscapeDataString(environment)}/")
              + $"buckets/{bucket}/release_by_badge/{Uri.EscapeDataString(badge)}/entry_by_path/content/?path={Uri.EscapeDataString(file)}";
    }

    /// <summary>
    /// The downloaded videos on this phone. A file counts only once its size and SHA-256 are right: it arrives as .part and gets its
    /// real name after the check. Safe to use from the game and from a background task at once.
    /// </summary>
    public sealed class VideoShelf
    {
        readonly string _dir;
        readonly object _lock = new object();
        readonly List<SceneVideo> _ready = new List<SceneVideo>();

        public VideoShelf(string dir) { _dir = dir; }

        string At(string name) => Path.Combine(_dir, name);

        /// <summary>Where a download is written until it has been checked.</summary>
        public string PartOf(SceneVideo v) => At(v.File + ".part");

        public List<SceneVideo> Ready { get { lock (_lock) return _ready.ToList(); } }

        public long Bytes => Ready.Sum(v => v.bytes);

        /// <summary>Reads the shelf at start-up: checks every file again and clears out halves, damaged files and old versions. Slow, so not for the main thread.</summary>
        public void Open()
        {
            // Checked outside the lock: a screen that asks meanwhile gets "nothing yet" at once instead of waiting.
            var good = new List<SceneVideo>();
            Directory.CreateDirectory(_dir);
            string list = At(SceneVideos.ListName);
            // Closed in the middle of Write. The list set aside comes first: its videos are all still here, while the unfinished
            // one may name a video that was taken away again.
            foreach (var other in new[] { list + ".old", list + ".part" })
                if (!File.Exists(list) && File.Exists(other)) File.Move(other, list);
            if (File.Exists(list)) good.AddRange(SceneVideos.Read(File.ReadAllText(list)).Where(v => Matches(At(v.File), v)));
            foreach (var path in Directory.GetFiles(_dir))
                if (Path.GetFileName(path) != SceneVideos.ListName && !good.Any(v => v.File == Path.GetFileName(path))) Remove(path);
            lock (_lock) { _ready.Clear(); _ready.AddRange(good); }
        }

        /// <summary>Takes in a finished download. False, and the file is gone, when it isn't exactly the listed one. Throws, and nothing changed, when the phone can't store it. Slow, so not for the main thread.</summary>
        public bool Accept(SceneVideo v)
        {
            string part = PartOf(v);
            bool good = Matches(part, v);
            lock (_lock)
            {
                if (!good) { Remove(part); return false; }
                var old = _ready.Where(o => o.scene == v.scene).ToList();
                var next = _ready.Where(o => o.scene != v.scene).Append(v).ToList();
                try
                {
                    Remove(At(v.File));
                    File.Move(part, At(v.File));
                    // The list is written before the old version goes: closing the game in between only leaves a file that Open clears out.
                    Write(next);
                }
                catch
                {
                    // A video that isn't on the list would be cleared out at the next start, so it isn't ready: the caller counts a failed try.
                    Remove(At(v.File));
                    _ready.RemoveAll(o => o.File == v.File);
                    throw;
                }
                _ready.Clear();
                _ready.AddRange(next);
                foreach (var o in old) if (o.File != v.File) Remove(At(o.File));
                return true;
            }
        }

        /// <summary>The checked video of a scene, or null.</summary>
        public string PathFor(string scene)
        {
            SceneVideo v;
            lock (_lock) v = _ready.Find(o => o.scene == scene);
            if (v == null) return null;
            var file = new FileInfo(At(v.File));
            return file.Exists && file.Length == v.bytes ? file.FullName : null;
        }

        public void Clear()
        {
            lock (_lock)
            {
                _ready.Clear();
                if (Directory.Exists(_dir)) foreach (var path in Directory.GetFiles(_dir)) Remove(path);
            }
        }

        void Write(List<SceneVideo> videos)
        {
            // At every step a whole list of videos that are really here is on the phone: under its own name, or as ".old".
            string list = At(SceneVideos.ListName), next = list + ".part", old = list + ".old";
            try
            {
                File.WriteAllText(next, string.Join("\n", videos));
                // No list here means that putting it back failed last time: then ".old" is the only one, and stays.
                if (File.Exists(list)) { Remove(old); File.Move(list, old); }
                File.Move(next, list);
            }
            catch
            {
                Remove(next);
                if (!File.Exists(list) && File.Exists(old)) File.Move(old, list);
                throw;
            }
            Remove(old);
        }

        static void Remove(string path) { try { File.Delete(path); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }

        static bool Matches(string path, SceneVideo v)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists || info.Length != v.bytes) return false;
                using (var file = File.OpenRead(path))
                using (var sha = SHA256.Create())
                    return string.Concat(sha.ComputeHash(file).Select(b => b.ToString("x2"))) == v.sha256;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>
    /// Counts the downloads that came to nothing for a reason that trying again won't change: a full phone, a file missing from the
    /// bucket, or one that isn't what the list says. Without a limit such a video would be fetched whole every half hour, mobile data
    /// included, and hold up the ones after it. The count starts again with the game, a corrected list, or Download in Settings.
    /// </summary>
    public sealed class VideoTries
    {
        public const int Most = 3;
        readonly Dictionary<string, int> _failed = new Dictionary<string, int>();

        public void Failed(SceneVideo v) { _failed.TryGetValue(v.ToString(), out int n); _failed[v.ToString()] = n + 1; }
        public bool GivenUp(SceneVideo v) => _failed.TryGetValue(v.ToString(), out int n) && n >= Most;
        public void Clear() => _failed.Clear();
    }

    public enum VideoStep { Wait, Finish, Illustrate }

    /// <summary>
    /// Decides how a playing video ends: finished, or given up for the illustrated scene. It answers once, whatever happens after
    /// that, so the next screen can never open twice and nobody is left on a black screen.
    /// </summary>
    public sealed class VideoWatch
    {
        /// <summary>Seconds to wait for the first picture, and for the next one once it plays.</summary>
        public const float StartLimit = 6f, StallLimit = 4f;
        /// <summary>A fault this close to the end counts as the end.</summary>
        public const float NearEnd = 1.5f;
        /// <summary>Coming back from another app, or a long hitch, must not use up the patience in one step.</summary>
        const float LongestStep = 0.25f;

        float _still;
        double _time;
        bool _over;

        /// <param name="time">Where the video is, in seconds; 0 or less before the first picture.</param>
        /// <param name="length">How long it is, or 0 when not known yet.</param>
        public VideoStep Tick(float dt, double time, double length, bool ended, bool failed)
        {
            if (_over) return VideoStep.Wait;
            bool started = _time > 0 || time > 0;
            if (ended && started) return End(VideoStep.Finish);
            if (failed || ended) return End(Fault(length));
            if (time > _time) { _time = time; _still = 0; return VideoStep.Wait; }
            _still += Math.Min(dt, LongestStep);
            return _still < (started ? StallLimit : StartLimit) ? VideoStep.Wait : End(Fault(length));
        }

        /// <summary>The player skips. False when it was already over.</summary>
        public bool Skip()
        {
            if (_over) return false;
            _over = true;
            return true;
        }

        VideoStep Fault(double length) => _time > 0 && length > 0 && _time >= length - NearEnd ? VideoStep.Finish : VideoStep.Illustrate;

        VideoStep End(VideoStep how) { _over = true; return how; }

        /// <summary>Most of the picture's width a tall phone may lose, both sides together.</summary>
        public const float MostCut = 0.25f;

        /// <summary>
        /// The picture's size on a screen, never stretched. It fills the height: a tall phone cuts a strip off both sides, a tablet
        /// gets black sides. Only a screen so narrow that more than MostCut would go gets black above and below as well.
        /// </summary>
        public static (float width, float height) Fit(float screenWidth, float screenHeight, float videoWidth, float videoHeight)
        {
            float aspect = videoWidth / Math.Max(1f, videoHeight);
            float height = Math.Min(screenHeight, screenWidth / (1 - MostCut) / aspect);
            return (height * aspect, height);
        }
    }
}
