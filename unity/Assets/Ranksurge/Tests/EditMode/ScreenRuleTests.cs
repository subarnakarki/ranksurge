using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using Ranksurge.Game;
using UnityEngine;
using UnityEngine.UI;
#endif

namespace Ranksurge.Tests
{
    /// <summary>Rules for every screen (plans/2026-12-23-ui-ux-review.md): Back closes popups, messages outlive screens, small buttons are easy to hit.</summary>
    public class ScreenRuleTests
    {
        static string GameDir()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppDomain.CurrentDomain.BaseDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                    foreach (var sub in new[] { "Assets/Ranksurge/Scripts/Game", "unity/Assets/Ranksurge/Scripts/Game" })
                        if (Directory.Exists(Path.Combine(d.FullName, sub))) return Path.Combine(d.FullName, sub);
            Assert.Fail("Scripts/Game not found");
            return null;
        }

        /// <summary>Popup.Shade answers Back by itself. A full-screen layer made by hand must say what Back does.</summary>
        [Test]
        public void EveryPopupAnswersTheBackButton()
        {
            // The summon reveal answers in RecruitScreen.Back; the tutorial line can't be backed out of; "start" and "tap" are tap layers of the title and the story scenes, which have a Back of their own.
            var allowed = new[] { "reveal", "start", "tap", "tutorial-prompt" };
            var bad = Directory.GetFiles(GameDir(), "*.cs", SearchOption.AllDirectories).SelectMany(f =>
            {
                var text = File.ReadAllText(f);
                return Regex.Matches(text, @"var (shade|hit) = Ui\.Image\((root|Root|_root|FullRoot|App\.I\.UiRoot|app\.UiFullRoot|app\.UiRoot), Art\.Pixel[^;]*""([^""]+)""\);").Cast<Match>()
                    .Where(m => !allowed.Contains(m.Groups[3].Value) && !text.Contains("OverlayBack.Set(shade.gameObject"))
                    .Select(m => Path.GetFileName(f) + ": " + m.Groups[3].Value);
            }).ToList();
            Assert.IsEmpty(bad, "use Popup.Shade: " + string.Join(", ", bad));
        }

#if UNITY_5_3_OR_NEWER
        [Test]
        public void SmallButtonsGrowToTheirNeighboursHalfway()
        {
            var me = new Rect(100, 100, 100, 60);
            Assert.AreEqual(new Vector4(22, 42, 22, 42), TapArea.Grow(me, new List<Rect> { me }, 144), "alone: 144 both ways");
            var right = new Rect(210, 100, 100, 60);
            Assert.AreEqual(5, TapArea.Grow(me, new List<Rect> { right }, 144).z, 0.01f, "half the gap of 10");
            Assert.AreEqual(5, TapArea.Grow(right, new List<Rect> { me }, 144).x, 0.01f);
            var card = new Rect(0, 0, 400, 400);
            Assert.AreEqual(42, TapArea.Grow(me, new List<Rect> { card }, 144).y, 0.01f, "the card it sits on is no neighbour");
        }

        [Test]
        public void PhonesKeepTheirWidthAndTabletsTheirHeight()
        {
            Assert.IsFalse(Ui.Wide(1080, 1920));
            Assert.IsFalse(Ui.Wide(1080, 2340));
            Assert.IsTrue(Ui.Wide(1536, 2048));
            Assert.IsTrue(Ui.Wide(1812, 2176));
        }

        [Test]
        public void LongerMessagesStayLonger()
        {
            Assert.AreEqual(1.6f, Toasts.Seconds("Locked"), 0.01f);
            Assert.Greater(Toasts.Seconds(new string('a', 90)), 3f);
            Assert.LessOrEqual(Toasts.Seconds(new string('a', 900)), 4.5f);
        }

        [Test]
        public void ARefreshedListKeepsItsPlaceButNeverPastItsEnd()
        {
            var root = new GameObject("root", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                root.sizeDelta = new Vector2(1000, 1000);
                var view = Scroll.Make(root, "list", 0, 0, 0, 0);
                view.content.sizeDelta = new Vector2(0, 3000);
                view.content.anchoredPosition = new Vector2(0, 1500);
                var at = Scroll.Read(root);
                view.content.anchoredPosition = Vector2.zero;
                Scroll.Write(root, at);
                Assert.AreEqual(1500, view.content.anchoredPosition.y, 0.5f);
                view.content.sizeDelta = new Vector2(0, 1200);
                Scroll.Write(root, at);
                Assert.AreEqual(200, view.content.anchoredPosition.y, 0.5f);
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void BackClosesTheTopPopupOnly()
        {
            var root = new GameObject("root", typeof(RectTransform)).transform;
            try
            {
                string closed = "";
                Popup.Shade(root, Color.black, "a", () => closed += "a");
                var b = Popup.Shade(root, Color.black, "b", () => closed += "b");
                Assert.IsTrue(OverlayBack.CloseTop(root));
                Assert.AreEqual("b", closed);
                UnityEngine.Object.DestroyImmediate(b.gameObject);
                Assert.IsTrue(OverlayBack.CloseTop(root));
                Assert.AreEqual("ba", closed);
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void AFadedButtonSaysWhy()
        {
            var root = new GameObject("root", typeof(RectTransform)).transform;
            try
            {
                var b = Ui.Button(root, "Train", null);
                b.SetEnabled(false, "Needs 1,200 more gold");
                Assert.AreEqual("Needs 1,200 more gold", b.GetComponent<WhyNot>().reason);
                Assert.IsFalse(b.interactable);
                b.SetEnabled(true, "Needs 1,200 more gold");
                Assert.IsNull(b.GetComponent<WhyNot>().reason);
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }
#endif
    }
}
