using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Ranksurge.Game
{
    /// <summary>
    /// Downloads the story videos that aren't in the app, one at a time in the background, and keeps them on the phone. On Wi-Fi by
    /// itself; on mobile data only after the player said yes. Does nothing at all while VideoHost has no bucket.
    /// </summary>
    public sealed class VideoDownloads : MonoBehaviour
    {
        const string WantedKey = "videos-wanted", MobileKey = "videos-mobile";
        const float FirstRetry = 60, LongestRetry = 1800;

        static VideoDownloads _i;
        VideoShelf _shelf;
        List<SceneVideo> _listed;
        // Failures on mobile data are counted apart: they must not keep a video away once the phone is on Wi-Fi.
        readonly VideoTries _tries = new VideoTries(), _mobileTries = new VideoTries();
        bool _busy, _now;

        public static bool On => _i != null;

        /// <summary>The player can delete the videos, and then they stay away until asked for again.</summary>
        static bool Wanted { get => PlayerPrefs.GetInt(WantedKey, 1) == 1; set => Set(WantedKey, value ? 1 : 0); }
        /// <summary>0 not asked yet, 1 mobile data is fine, 2 wait for Wi-Fi.</summary>
        static int Mobile { get => PlayerPrefs.GetInt(MobileKey, 0); set => Set(MobileKey, value); }
        static void Set(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }

        static bool OnWifi => Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork;
        static bool OnMobile => Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork;
        static bool MayDownload => Wanted && (OnWifi || OnMobile && Mobile == 1);

        bool GivenUp(SceneVideo v) => _tries.GivenUp(v) || !OnWifi && _mobileTries.GivenUp(v);

        public static void Init(GameObject host)
        {
            if (!VideoHost.Bucket.On || _i != null) return;
            _i = host.AddComponent<VideoDownloads>();
            _i._shelf = new VideoShelf(Path.Combine(Folder(), "videos"));
            _i.StartCoroutine(_i.Run());
        }

        /// <summary>
        /// Out of the phone's own backups: Android backs up at most 25 MB per app and gives up on the whole app beyond that, the
        /// player's save included.
        /// </summary>
        static string Folder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var dir = activity.Call<AndroidJavaObject>("getNoBackupFilesDir"))
                    return dir.Call<string>("getAbsolutePath");
            }
            catch (Exception e) { Debug.LogWarning("Story videos go to the cache: " + e.Message); }
            return Application.temporaryCachePath;
#else
            return Application.persistentDataPath;
#endif
        }

        /// <summary>The checked, downloaded video of a scene, or null. Never one the player deleted, even if its file couldn't be removed.</summary>
        public static string PathFor(string scene) => _i == null || !Wanted ? null : _i._shelf.PathFor(scene);

        List<SceneVideo> Queue => _listed == null ? new List<SceneVideo>() : SceneVideos.Queue(_listed, _shelf.Ready, App.I != null ? App.I.Save : null);

        IEnumerator Run()
        {
            var open = Task.Run(_shelf.Open);
            while (!open.IsCompleted) yield return null;
            if (open.IsFaulted) { Debug.LogWarning("Story videos can't be stored: " + open.Exception?.GetBaseException().Message); yield break; }
            // A Delete that was cut short, or came before the shelf was read, is finished here.
            if (!Wanted) _shelf.Clear();
#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.SetNoBackupFlag(Path.Combine(Folder(), "videos"));
#endif
            float wait = FirstRetry;
            while (true)
            {
                bool ok = true;
                // The list is tiny, so it is read on mobile data too: the question needs the size.
                if (_listed == null && Wanted && (OnWifi || OnMobile)) { yield return ReadList(); ok = _listed != null; }
                while (ok && MayDownload)
                {
                    var next = Queue.FirstOrDefault(v => !GivenUp(v));
                    if (next == null) break;
                    _busy = true;
                    yield return Fetch(next);
                    _busy = false;
                    ok = _shelf.Ready.Any(next.Same);
                    // Another list may be up by now, so a file that didn't fit gets a fresh one.
                    if (!ok) _listed = null;
                }
                float pause = ok ? 5 : wait;
                wait = ok ? FirstRetry : Mathf.Min(wait * 2, LongestRetry);
                // Download in Settings ends the wait: the player was told it starts.
                for (float t = 0; t < pause && !_now; t += Time.unscaledDeltaTime) yield return null;
                if (_now) wait = FirstRetry;
                _now = false;
            }
        }

        IEnumerator ReadList()
        {
            using (var ask = UnityWebRequest.Get(VideoHost.Bucket.Url(SceneVideos.ListName)))
            {
                ask.timeout = 20;
                yield return ask.SendWebRequest();
                if (ask.result == UnityWebRequest.Result.Success && Secure(ask)) _listed = SceneVideos.Read(ask.downloadHandler.text);
            }
        }

        IEnumerator Fetch(SceneVideo v)
        {
            string part = _shelf.PartOf(v);
            DownloadHandlerFile file;
            try { file = new DownloadHandlerFile(part) { removeFileOnAbort = true }; }
            catch (Exception e) { Debug.LogWarning("Story video not saved: " + e.Message); _tries.Failed(v); yield break; }
            using (var ask = new UnityWebRequest(VideoHost.Bucket.Url(v.File), UnityWebRequest.kHttpVerbGET, file, null))
            {
                var going = ask.SendWebRequest();
                ulong had = 0;
                float quiet = 0;
                bool tooBig = false, stopped = false, lost = false, mobile = false;
                while (!going.isDone)
                {
                    // Off Wi-Fi, deleted in Settings, a file bigger than listed, or half a minute without a byte.
                    quiet = ask.downloadedBytes > had ? 0 : quiet + Mathf.Min(Time.unscaledDeltaTime, 1);
                    had = ask.downloadedBytes;
                    tooBig = had > (ulong)v.bytes;
                    mobile |= OnMobile && Mobile == 1;
                    lost = !OnWifi && !OnMobile;
                    stopped = !Wanted || !lost && !MayDownload;
                    if (stopped || lost || tooBig || quiet > 30) { ask.Abort(); break; }
                    yield return null;
                }
                // A full phone ends here as well: the file could not be written, and what there was of it is removed.
                if (ask.result != UnityWebRequest.Result.Success || !Secure(ask))
                {
                    // A lost connection may be tried for ever on Wi-Fi. On mobile data it may not: every try starts over and costs the
                    // player data. Nor may a full phone, a missing file or a wrong one. Stopping it ourselves is no failure.
                    if (tooBig) _tries.Failed(v);
                    else if (stopped) { }
                    else if (lost || ask.result == UnityWebRequest.Result.ConnectionError) { if (mobile) _mobileTries.Failed(v); }
                    else _tries.Failed(v);
                    Tidy(part);
                    yield break;
                }
            }
            var check = Task.Run(() => _shelf.Accept(v));
            while (!check.IsCompleted) yield return null;
            if (check.IsFaulted || !check.Result) { Debug.LogWarning("Story video thrown away: " + v.File); _tries.Failed(v); Tidy(part); }
            // Deleted in Settings during the check.
            else if (!Wanted) _shelf.Clear();
        }

        /// <summary>A redirect must not leave HTTPS.</summary>
        static bool Secure(UnityWebRequest ask) => ask.url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        static void Tidy(string path) { try { File.Delete(path); } catch (Exception) { } }

        // ---------- what the player sees ----------

        static string Size(long bytes) => Math.Max(1, Mathf.RoundToInt(bytes / 1_000_000f)) + " MB";

        /// <summary>Asks once whether mobile data is fine. True when the question is on screen.</summary>
        public static bool AskOnce()
        {
            if (_i == null || TutorialFlow.Active || !Wanted || Mobile != 0 || OnWifi || !OnMobile) return false;
            if ((App.I.Save.guideSeen & Guide.HomeIntro) == 0) return false; // the first visit is for the welcome
            long bytes = _i.Queue.Sum(v => v.bytes);
            if (bytes == 0) return false;
            Chrome.Dialog("Download the story videos?", $"The story scenes have videos: {Size(bytes)}. You are on mobile data.\n\nWithout them you see the drawn scenes.",
                "Download", () => Mobile = 1, "Wait for Wi-Fi", () => Mobile = 2, closed: () => Mobile = 2);
            return true;
        }

        /// <summary>The line in Settings, or null when there is nothing to say.</summary>
        public static string Describe()
        {
            if (_i == null) return null;
            long have = _i._shelf.Bytes, more = _i.Queue.Sum(v => v.bytes);
            if (have == 0 && more == 0 && Wanted) return null;
            if (have > 0) return Size(have) + " on this phone" + (more == 0 ? "" : _i._busy ? ", more on the way" : ", more to come");
            if (!Wanted) return "Deleted. The drawn scenes play";
            return _i._busy ? "Downloading " + Size(more) : Size(more) + (OnMobile && Mobile != 1 ? ", waiting for Wi-Fi" : ", not downloaded yet");
        }

        public static bool HasFiles => _i != null && _i._shelf.Bytes > 0;

        /// <summary>Videos are missing and nothing is going to fetch them by itself: waiting for Wi-Fi, or tried too often.</summary>
        public static bool Stuck => _i != null && !_i._busy && _i.Queue.Count > 0 && (!MayDownload || _i.Queue.All(_i.GivenUp));

        public static void Delete()
        {
            if (_i == null) return;
            Wanted = false;
            _i._shelf.Clear();
        }

        /// <summary>Asked for in Settings, so mobile data is fine too if that is what the phone is on.</summary>
        public static void Download()
        {
            Wanted = true;
            if (OnMobile) Mobile = 1;
            if (_i == null) return;
            _i._tries.Clear();
            _i._mobileTries.Clear();
            _i._now = true;
        }
    }
}
