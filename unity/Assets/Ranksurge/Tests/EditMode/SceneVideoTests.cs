using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The rules around the story videos. Playing and downloading themselves need a phone.</summary>
    public class SceneVideoTests
    {
        const string Open1 = "open-old-market";
        static readonly string Sha = new string('a', 64);
        string _dir;

        [SetUp] public void Make() => _dir = Path.Combine(Path.GetTempPath(), "rs-videos-" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Drop() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        // ---------- the list ----------

        [Test]
        public void TheListIsReadLineByLine()
        {
            var list = SceneVideos.Read($"# remark\r\n{Open1} 1 31450399 {Sha.ToUpperInvariant()}\r\n\r\nend-old-market\t2 5 {Sha}\n");
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual("open-old-market.v1.mp4", list[0].File);
            Assert.AreEqual(31450399, list[0].bytes);
            Assert.AreEqual(Sha, list[0].sha256);
            Assert.AreEqual(2, list[1].version);
        }

        [Test]
        public void LinesThatMakeNoSenseAreLeftOut()
        {
            Assert.IsEmpty(SceneVideos.Read(null));
            Assert.IsEmpty(SceneVideos.Read("<html><body>404 not found</body></html>"));
            foreach (var bad in new[]
            {
                $"no-such-scene 1 5 {Sha}", $"../../save 1 5 {Sha}", $"{Open1} 0 5 {Sha}", $"{Open1} -1 5 {Sha}", $"{Open1} x 5 {Sha}", $"{Open1} 1 0 {Sha}",
                $"{Open1} 1 999999999999 {Sha}", $"{Open1} 1 5 abc", $"{Open1} 1 5 {new string('g', 64)}", $"{Open1} 1 5", $"{Open1} 1 5 {Sha} more",
                $"{Story.PrologueId} 9 5 {Sha}", // ships in the app
            })
                Assert.IsEmpty(SceneVideos.Read(bad), bad);
        }

        [Test]
        public void TheHigherVersionOfASceneCounts()
        {
            Assert.AreEqual(3, SceneVideos.Read($"{Open1} 3 5 {Sha}\n{Open1} 2 5 {Sha}").Single().version);
            Assert.AreEqual(3, SceneVideos.Read($"{Open1} 2 5 {Sha}\n{Open1} 3 5 {Sha}").Single().version);
        }

        [Test]
        public void TheNextSceneDownloadsFirstAndSeenOnesLast()
        {
            string open2 = Story.OpeningId(1), end1 = Story.EndingId(0);
            var listed = SceneVideos.Read($"{open2} 1 5 {Sha}\n{Open1} 1 5 {Sha}\n{end1} 1 5 {Sha}");
            var save = new PlayerSave { storySeen = new List<string> { Open1 } };
            CollectionAssert.AreEqual(new[] { end1, open2, Open1 }, SceneVideos.Queue(listed, new SceneVideo[0], save).Select(v => v.scene));
            CollectionAssert.AreEqual(new[] { Open1, end1, open2 }, SceneVideos.Queue(listed, new SceneVideo[0], null).Select(v => v.scene));
            CollectionAssert.AreEqual(new[] { open2, Open1 }, SceneVideos.Queue(listed, listed.Where(v => v.scene == end1), save).Select(v => v.scene));
        }

        [Test]
        public void ANewVersionIsDownloadedAgain()
        {
            var had = SceneVideos.Read($"{Open1} 1 5 {Sha}");
            Assert.IsEmpty(SceneVideos.Queue(SceneVideos.Read($"{Open1} 1 5 {Sha}"), had, null));
            Assert.AreEqual(2, SceneVideos.Queue(SceneVideos.Read($"{Open1} 2 5 {Sha}"), had, null).Single().version);
        }

        // ---------- the address ----------

        [Test]
        public void DownloadsAreOffUntilBothIdsAreFilledIn()
        {
            const string id = "00000000-0000-0000-0000-000000000001";
            foreach (var b in new[]
            {
                new VideoBucket(), new VideoBucket { project = id, badge = "latest" }, new VideoBucket { bucket = id, badge = "latest" },
                new VideoBucket { project = id, bucket = id }, new VideoBucket { project = "evil.example/x", bucket = id, badge = "latest" },
            })
            {
                Assert.IsFalse(b.On);
                Assert.IsNull(b.Url("videos.txt"));
            }
            var on = new VideoBucket { project = id, environment = "production", bucket = id, badge = "latest" };
            Assert.AreEqual($"https://{id}.client-api.unity3dusercontent.com/client_api/v1/environments/production/buckets/{id}/release_by_badge/latest/entry_by_path/content/?path=videos.txt", on.Url("videos.txt"));
        }

        // ---------- files on the phone ----------

        SceneVideo Part(VideoShelf shelf, int version, string content, string written = null)
        {
            var data = Encoding.UTF8.GetBytes(content);
            string sha;
            using (var h = SHA256.Create()) sha = string.Concat(h.ComputeHash(data).Select(b => b.ToString("x2")));
            var v = new SceneVideo { scene = Open1, version = version, bytes = data.Length, sha256 = sha };
            Directory.CreateDirectory(_dir);
            File.WriteAllText(shelf.PartOf(v), written ?? content);
            return v;
        }

        [Test]
        public void AFinishedDownloadPlaysAndIsStillThereAfterARestart()
        {
            var shelf = new VideoShelf(_dir);
            shelf.Open();
            Assert.IsNull(shelf.PathFor(Open1));
            var v = Part(shelf, 1, "video one");
            Assert.IsNull(shelf.PathFor(Open1), "not before the check");
            Assert.IsTrue(shelf.Accept(v));
            Assert.AreEqual("video one", File.ReadAllText(shelf.PathFor(Open1)));

            var again = new VideoShelf(_dir);
            again.Open();
            Assert.IsTrue(again.Ready.Single().Same(v));
            Assert.IsNotNull(again.PathFor(Open1));
            Assert.AreEqual(9, again.Bytes);
        }

        [Test]
        public void ADamagedOrPartialFileNeverPlays()
        {
            var shelf = new VideoShelf(_dir);
            foreach (var arrived in new[] { "video 0ne", "video", "" })
            {
                var v = Part(shelf, 1, "video one", arrived);
                Assert.IsFalse(shelf.Accept(v), arrived);
                Assert.IsNull(shelf.PathFor(Open1));
                Assert.IsFalse(File.Exists(shelf.PartOf(v)), "thrown away");
            }
        }

        [Test]
        public void ARestartClearsHalvesAndFilesThatChanged()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            var half = Part(shelf, 2, "video two", "vid");
            File.WriteAllText(shelf.PathFor(Open1), "video 0ne");

            var again = new VideoShelf(_dir);
            again.Open();
            Assert.IsNull(again.PathFor(Open1));
            Assert.IsFalse(File.Exists(again.PartOf(half)));
            Assert.AreEqual(1, Directory.GetFiles(_dir).Length, "only the list is left");
        }

        [Test]
        public void AFileThatVanishesOrShrinksIsNotPlayed()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            string path = shelf.PathFor(Open1);
            File.WriteAllText(path, "vid");
            Assert.IsNull(shelf.PathFor(Open1));
            File.Delete(path);
            Assert.IsNull(shelf.PathFor(Open1));
        }

        [Test]
        public void ANewVersionReplacesTheOldOneOnlyOnceItIsGood()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            Assert.IsFalse(shelf.Accept(Part(shelf, 2, "video two", "broken")));
            Assert.AreEqual("video one", File.ReadAllText(shelf.PathFor(Open1)));
            Assert.IsTrue(shelf.Accept(Part(shelf, 2, "video two")));
            Assert.AreEqual("video two", File.ReadAllText(shelf.PathFor(Open1)));
            Assert.AreEqual(1, Directory.GetFiles(_dir, "*.mp4").Length);
        }

        [Test]
        public void ClosingTheGameWhileTheListIsSwappedLosesNothing()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            string list = Path.Combine(_dir, SceneVideos.ListName);
            File.Move(list, list + ".part");

            var again = new VideoShelf(_dir);
            again.Open();
            Assert.AreEqual("video one", File.ReadAllText(again.PathFor(Open1)));
        }

        [Test]
        public void AVideoWhoseListCannotBeSavedIsNotReady()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            // A folder in the way of the new list stands in for a full phone.
            string block = Path.Combine(_dir, SceneVideos.ListName + ".part");
            Directory.CreateDirectory(block);
            var two = Part(shelf, 2, "video two");
            Assert.That(() => shelf.Accept(two), Throws.Exception);
            Assert.IsFalse(shelf.Ready.Any(two.Same), "so it is tried again");
            Assert.AreEqual("video one", File.ReadAllText(shelf.PathFor(Open1)), "the old one still plays");

            Directory.Delete(block);
            Assert.IsTrue(shelf.Accept(Part(shelf, 2, "video two")));
            var again = new VideoShelf(_dir);
            again.Open();
            Assert.AreEqual("video two", File.ReadAllText(again.PathFor(Open1)));
        }

        [Test]
        public void AFailedListSwapKeepsTheOldVideoAfterARestart()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            // A folder with something in it, where the old list is set aside, makes the swap fail after the new list is written.
            string list = Path.Combine(_dir, SceneVideos.ListName), block = list + ".old";
            Directory.CreateDirectory(Path.Combine(block, "full"));
            var two = Part(shelf, 2, "video two");
            Assert.That(() => shelf.Accept(two), Throws.Exception);
            Assert.IsFalse(File.Exists(list + ".part"), "no list may name a video that was taken away");
            Directory.Delete(block, true);

            var again = new VideoShelf(_dir);
            again.Open();
            Assert.AreEqual("video one", File.ReadAllText(again.PathFor(Open1)));
        }

        /// <summary>The files left behind when the game is closed, or nothing works any more, at each step of saving the list.</summary>
        [TestCase("list=1 part=2", true, "video one")]
        [TestCase("old=1 part=2", true, "video one")]
        [TestCase("old=1 part=2", false, "video one")]
        [TestCase("old=1", false, "video one")]
        [TestCase("list=2 old=1", true, "video two")]
        public void AStopAnywhereWhileTheListIsSavedLeavesAVideo(string lists, bool newVideo, string plays)
        {
            var shelf = new VideoShelf(_dir);
            var one = Part(shelf, 1, "video one");
            Assert.IsTrue(shelf.Accept(one));
            var two = Part(shelf, 2, "video two");
            if (newVideo) File.Move(shelf.PartOf(two), Path.Combine(_dir, two.File)); else File.Delete(shelf.PartOf(two));
            string list = Path.Combine(_dir, SceneVideos.ListName);
            File.Delete(list);
            foreach (var l in lists.Split(' '))
                File.WriteAllText(list + (l.StartsWith("list") ? "" : "." + l.Split('=')[0]), (l.EndsWith("1") ? one : two).ToString());

            for (int start = 0; start < 2; start++)
            {
                var again = new VideoShelf(_dir);
                again.Open();
                Assert.AreEqual(plays, File.ReadAllText(again.PathFor(Open1)), "start " + start);
                Assert.AreEqual(2, Directory.GetFiles(_dir).Length, "the list and one video");
            }
            // And the shelf still takes the new version.
            Assert.IsTrue(shelf.Accept(Part(shelf, 2, "video two")));
        }

        [Test]
        public void AVideoThatKeepsArrivingWrongIsGivenUpUntilTheListChanges()
        {
            var tries = new VideoTries();
            var bad = SceneVideos.Read($"{Open1} 1 5 {Sha}").Single();
            for (int i = 0; i < VideoTries.Most; i++) { Assert.IsFalse(tries.GivenUp(bad)); tries.Failed(bad); }
            Assert.IsTrue(tries.GivenUp(SceneVideos.Read($"{Open1} 1 5 {Sha}").Single()), "the same line read again");
            Assert.IsFalse(tries.GivenUp(SceneVideos.Read($"{Open1} 1 6 {Sha}").Single()), "a corrected line");
            Assert.IsFalse(tries.GivenUp(SceneVideos.Read($"{Story.EndingId(0)} 1 5 {Sha}").Single()), "another scene still downloads");
            tries.Clear();
            Assert.IsFalse(tries.GivenUp(bad));
        }

        [Test]
        public void DeletingRemovesEverything()
        {
            var shelf = new VideoShelf(_dir);
            Assert.IsTrue(shelf.Accept(Part(shelf, 1, "video one")));
            shelf.Clear();
            Assert.IsNull(shelf.PathFor(Open1));
            Assert.AreEqual(0, shelf.Bytes);
            Assert.IsEmpty(Directory.GetFiles(_dir));
        }

        // ---------- playing ----------

        [Test]
        public void OnlyThePrologueShipsInTheApp()
        {
            CollectionAssert.AreEqual(new[] { Story.PrologueId }, SceneVideos.Bundled);
            Assert.IsFalse(SceneVideos.InApp(Open1));
        }

#if UNITY_5_3_OR_NEWER
        [Test]
        public void EveryBundledVideoIsInTheBuild()
        {
            foreach (var scene in SceneVideos.Bundled)
                Assert.IsTrue(File.Exists(Path.Combine(UnityEngine.Application.streamingAssetsPath, "Cutscenes", scene + ".mp4")), scene);
        }

        [Test]
        public void ASceneWithoutAVideoIsIllustrated()
        {
            Assert.IsNotNull(Ranksurge.Game.CutsceneVideo.Find(Story.PrologueId));
            Assert.IsNull(Ranksurge.Game.CutsceneVideo.Find(Open1), "nothing is downloaded in a test");
        }
#endif

        static VideoStep Run(VideoWatch w, float seconds, Func<float, double> time, bool ended = false, bool failed = false)
        {
            for (float t = 0; t < seconds; t += 0.1f)
            {
                var step = w.Tick(0.1f, time(t), 60, ended, failed);
                if (step != VideoStep.Wait) return step;
            }
            return VideoStep.Wait;
        }

        [Test]
        public void AVideoThatEndsFinishesOnce()
        {
            var w = new VideoWatch();
            Assert.AreEqual(VideoStep.Wait, Run(w, 60, t => t));
            Assert.AreEqual(VideoStep.Finish, w.Tick(0.1f, 60, 60, true, false));
            Assert.AreEqual(VideoStep.Wait, w.Tick(0.1f, 60, 60, true, true));
            Assert.IsFalse(w.Skip());
        }

        [Test]
        public void SkippingWorksOnceAndAtAnyTime()
        {
            var early = new VideoWatch();
            Assert.IsTrue(early.Skip(), "before the first picture");
            Assert.IsFalse(early.Skip());
            Assert.AreEqual(VideoStep.Wait, early.Tick(0.1f, 0, 0, false, true));
            Assert.AreEqual(VideoStep.Wait, Run(early, 20, t => 0));
        }

        [Test]
        public void AVideoThatNeverStartsGivesWayToTheIllustratedScene()
        {
            var w = new VideoWatch();
            Assert.AreEqual(VideoStep.Wait, Run(w, VideoWatch.StartLimit - 0.5f, t => 0));
            Assert.AreEqual(VideoStep.Illustrate, Run(w, 2, t => 0));
            Assert.AreEqual(VideoStep.Illustrate, new VideoWatch().Tick(0.1f, 0, 0, false, true), "an error");
            Assert.AreEqual(VideoStep.Illustrate, new VideoWatch().Tick(0.1f, 0, 0, true, false), "over without a picture");
        }

        [Test]
        public void AVideoThatStallsGivesWayButNotAtItsVeryEnd()
        {
            var middle = new VideoWatch();
            Assert.AreEqual(VideoStep.Wait, Run(middle, 20, t => t));
            Assert.AreEqual(VideoStep.Illustrate, Run(middle, VideoWatch.StallLimit + 1, t => 20));
            var end = new VideoWatch();
            Assert.AreEqual(VideoStep.Wait, Run(end, 59, t => t));
            Assert.AreEqual(VideoStep.Finish, Run(end, VideoWatch.StallLimit + 1, t => 59.2));
        }

        [Test]
        public void TimeInAnotherAppIsNotAStall()
        {
            var w = new VideoWatch();
            Assert.AreEqual(VideoStep.Wait, w.Tick(0.1f, 10, 60, false, false));
            Assert.AreEqual(VideoStep.Wait, w.Tick(600, 10, 60, false, false));
            Assert.AreEqual(VideoStep.Wait, w.Tick(0.1f, 10.1, 60, false, false));
        }

        [Test]
        public void ThePictureFillsPhonesAndIsNeverStretched()
        {
            foreach (var (w, h) in new[] { (1080f, 1920f), (1080f, 2400f), (1080f, 2640f), (1440f, 1920f), (1080f, 3200f) })
            {
                var (pw, ph) = VideoWatch.Fit(w, h, 1080, 1920);
                Assert.AreEqual(1080f / 1920, pw / ph, 0.001f);
                Assert.LessOrEqual(ph, h + 0.01f, "the top and bottom are never cut");
                Assert.LessOrEqual(1 - w / pw, VideoWatch.MostCut + 0.001f, "not too much off the sides");
                if (h / w <= 2.35f) Assert.AreEqual(h, ph, 0.01f, "it fills the height");
            }
        }
    }
}
