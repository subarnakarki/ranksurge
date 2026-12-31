using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using Ranksurge.Core;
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

        /// <summary>
        /// Every battle ends on a page with the battle report (owner, 2026-12-26: all battle types, also ones not built yet). The places
        /// where a fight can end are written down here, so a new one fails this test. Give its page a BattleReportPage.Button, then add it.
        /// </summary>
        [Test]
        public void EveryBattleEndsWithAReport()
        {
            var game = Directory.GetFiles(GameDir(), "*.cs", SearchOption.AllDirectories).ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
            var core = Directory.GetFiles(Path.Combine(GameDir(), "../Core"), "*.cs", SearchOption.AllDirectories).ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
            string[] With(System.Collections.Generic.Dictionary<string, string> files, string code) =>
                files.SelectMany(f => Regex.Matches(f.Value, code).Cast<Match>().Select(_ => f.Key)).OrderBy(x => x).ToArray();

            // Fights on screen: one place builds them (the hunter card only reads a skill list from one), and it ends in three ways.
            CollectionAssert.AreEqual(new[] { "BattleScreen.cs", "BattleScreen.cs", "HunterPeek.cs" }, With(game, @"\bnew Battle\("), "a new battle screen needs a Report button on its last page");
            var finish = game["BattleScreen.cs"].Substring(game["BattleScreen.cs"].IndexOf("IEnumerator Finish()"));
            finish = finish.Substring(0, finish.IndexOf("\n        }\n"));
            StringAssert.DoesNotContain("yield break", finish, "a fight can end early, without its report");
            var ends = Regex.Replace(finish.Substring(finish.LastIndexOf("if (_prologue != null)")), @"\s+", " ");
            StringAssert.IsMatch(@"^if \(_prologue != null\) TutorialPrompt\.Show\([^;]*\); else if \(_rival != null\) ArenaResult\.Open\([^;]*, _review\); else new ResultPanel\([^;]*, _review\)\.Open\(\);\s*$", ends, "a new way for a fight to end");

            // Fights that are only worked out: repeats are the one kind, run from one place.
            // FightProof.cs has two that no player sees: the server playing a finished fight again, and the server test in Settings.
            CollectionAssert.AreEqual(new[] { "Battle.cs", "FightProof.cs", "FightProof.cs" }, With(core, @"\bnew Battle\("), "only Battle.Run and the server's replay");
            CollectionAssert.AreEqual(new[] { "Save.cs" }, With(core, @"\bBattle\.Run\("), "a new mode runs fights in Core");
            CollectionAssert.IsEmpty(With(game, @"\bBattle\.Run\("));
            CollectionAssert.AreEqual(new[] { "MapScreen.cs" }, With(game, @"\.RepeatBreach\("));
            StringAssert.Contains("RepeatResult.Open(", game["MapScreen.cs"]);

            foreach (var page in new[] { "ResultPanel", "ArenaResult", "RepeatResult" })
            {
                var file = game.Values.First(x => Regex.IsMatch(x, @"class " + page + @"\b"));
                StringAssert.Contains("BattleReportPage.Button(", file.Substring(Regex.Match(file, @"class " + page + @"\b").Index), page + " has no Report button");
            }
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

        /// <summary>The panel once measured its words before it had a width, came out many screens tall and showed nothing (2026-12-26).</summary>
        [TestCase(0, 1)]
        [TestCase(3, 1)]
        [TestCase(40, 1)]
        [TestCase(40, 50)]
        public void TheRepeatResultStaysOnTheScreen(int pieces, int levelUps)
        {
            var root = new GameObject("root", typeof(RectTransform)).GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(1080, 1920); // the shortest phone
            try
            {
                var r = new RepeatOutcome { runs = 10, wins = 10, gold = 2600, xp = 990, energySpent = 80, kaiLevelsGained = 1, statPointsGained = 5, stones = 10, echoShards = 5, echoShardsFor = "wolf", dailyQuestCrystals = 300, autoSalvaged = 4, autoGold = 90, overflow = 3, overflowGold = 60, cores = new[] { 2, 4, 4, 1 } };
                r.leveledUp.AddRange(GameData.Hunters.Keys.Take(levelUps));
                for (int i = 0; i < pieces; i++) r.loot.Add(new GearItem { id = "g" + i, name = "Worn Chain Blade", slot = GearSlot.Weapon, itemLevel = 1 });
                RepeatResult.Open(root, new PlayerSave(), 1, 3, 10, new List<OathId>(), r);

                var panel = (RectTransform)root.Find("repeat-result/panel");
                Assert.LessOrEqual(panel.rect.height, root.rect.height, "taller than the screen");
                Rect Box(RectTransform x) { var c = new Vector3[4]; x.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
                var screen = Box(root);
                var buttons = panel.GetComponentsInChildren<Button>().Where(b => b.GetComponentsInChildren<Text>().Any(t => t.text == "Done" || t.text == "10 more" || t.text == "Report")).ToList();
                Assert.AreEqual(3, buttons.Count);
                foreach (var b in buttons)
                {
                    var box = Box((RectTransform)b.transform);
                    Assert.IsTrue(box.yMin >= screen.yMin && box.yMax <= screen.yMax, "a button is off the screen");
                }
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
