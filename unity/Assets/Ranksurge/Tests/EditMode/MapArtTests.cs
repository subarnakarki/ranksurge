// Needs the Unity engine and editor (Resources, texture importers), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.Game;
using UnityEditor;
using UnityEngine;

namespace Ranksurge.Tests
{
    /// <summary>The painted maps and stage backdrops (plans/2026-12-14-maps-backdrops.md).</summary>
    public class MapArtTests
    {
        [Test]
        public void EveryStageHasItsBackdrop()
        {
            var missing = new List<string>();
            foreach (var d in GameData.Districts)
                for (int b = 0; b < GameData.BreachesPerDistrict; b++)
                {
                    var name = Art.StageBackdrop(d.id, b);
                    Assert.AreEqual("Backdrops/backdrop-" + d.id + "-" + (b + 1), name);
                    if (Art.Tex(name) == null) missing.Add(name);
                }
            Assert.IsEmpty(missing, "Missing stage backdrops: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryDistrictHasARouteMapWithFourRings()
        {
            Assert.IsNotNull(Art.Tex(Art.MapArt("kaelport")), "Kaelport world map");
            Assert.AreEqual(GameData.Districts.Length, WorldMapScreen.Pins.Length, "one world map pin per district");
            foreach (var d in GameData.Districts)
            {
                Assert.IsNotNull(Art.Tex(Art.MapArt(d.id)), d.id + " route map");
                Assert.IsTrue(MapScreen.Rings.TryGetValue(d.id, out var rings), d.id + " ring spots");
                Assert.AreEqual(GameData.BreachesPerDistrict, rings.Length, d.id);
                foreach (var r in rings) Assert.That(r.x > 0 && r.x < 1 && r.y > 0 && r.y < 1, d.id + " ring inside the painting");
            }
        }

        [Test]
        public void PaintingsImportAsCappedSprites()
        {
            foreach (var path in new[] { "Assets/Resources/Art/Maps/map-kaelport.jpg", "Assets/Resources/Art/Backdrops/backdrop-old-market-4.jpg" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.IsNotNull(imp, path);
                Assert.AreEqual(TextureImporterType.Sprite, imp.textureType, path);
                Assert.LessOrEqual(imp.maxTextureSize, 2048, path);
                var android = imp.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden, path + " Android override");
                Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format, path);
            }
        }

        [Test]
        public void MenusUseTheStageOnePaintings()
        {
            var s = Progression.NewSave();
            Assert.AreEqual("Backdrops/backdrop-old-market-1", Art.MenuBackdrop(s));
            s.cleared = 2 * GameData.BreachesPerDistrict;
            Assert.AreEqual(Art.StageBackdrop(GameData.Districts[2].id, 0), Art.MenuBackdrop(s));
        }

        // Canvas sizes are in reference pixels (width always 1080): a 9:16 phone with and without a notch
        // and home bar, a 9:19.5 phone, a tall 9:20 phone with big insets, and a 3:4 tablet.
        static readonly (float W, float H, float sb, float st)[] Screens =
        {
            (1080f, 1920f, 0f, 0f), (1080f, 1920f, 50f, 90f), (1080f, 2340f, 50f, 90f), (1080f, 2400f, 80f, 120f), (1080f, 1440f, 0f, 0f),
        };

        /// <summary>
        /// Checks every spot sits between the button and the headline and inside the screen's width, and that every name beside
        /// a spot, at its widest, stays on the screen, clears the bars and covers no other spot or name. (On a 3:4 tablet the
        /// city's names may touch when all are at their widest, which none is.)
        /// </summary>
        static void AssertBetweenBars(string name, IList<Vector2> spots, System.Func<int, float> size, float padBottom, float padTop)
        {
            float yMin = 1, yMax = 0;
            foreach (var r in spots) { yMin = Mathf.Min(yMin, r.y); yMax = Mathf.Max(yMax, r.y); }
            foreach (var (W, H, sb, st) in Screens)
            {
                var p = PaintedMap.Place(W, H, sb, st, yMin, yMax, padBottom, padTop);
                string at = $"{name} on {W}x{H} (insets {sb}/{st})";
                Assert.Greater(p.y, 0, at + " has a painting");
                if (p.y >= H - 0.5f && p.x >= W - 0.5f)
                {
                    Assert.LessOrEqual(p.z, sb + PaintedMap.NavBar + 0.5f, at + ": bottom edge stays under the nav");
                    Assert.GreaterOrEqual(p.z + p.y, H - st - PaintedMap.TopBar - 0.5f, at + ": top edge stays under the top bar");
                }
                var at2 = spots.Select(q => (x: W * 0.5f + (q.x - 0.5f) * p.x, y: p.z + (1 - q.y) * p.y)).ToList();
                var sizes = spots.Select((_, i) => size(i)).ToList();
                var names = MapLabels.Place(at2, sizes, spots.Select(_ => MapPins.NameWidth).ToList(), W);
                float low = sb + PaintedMap.NavBar + MapPins.Ticket, high = H - st - PaintedMap.TopBar - MapPins.HeadStrip;
                for (int i = 0; i < spots.Count; i++)
                {
                    float s = sizes[i];
                    Assert.GreaterOrEqual(at2[i].x - s * 0.5f, -0.5f, at + $": spot {i} stays on screen at the left");
                    Assert.LessOrEqual(at2[i].x + s * 0.5f, W + 0.5f, at + $": spot {i} stays on screen at the right");
                    Assert.GreaterOrEqual(at2[i].y - s * 0.5f, low - 0.5f, at + $": spot {i} clears the button and the nav");
                    Assert.LessOrEqual(at2[i].y + s * 0.5f, high + 0.5f, at + $": spot {i} clears the headline");
                    Assert.GreaterOrEqual(names[i].left, -0.5f, at + $": name {i} stays on screen at the left");
                    Assert.LessOrEqual(names[i].right, W + 0.5f, at + $": name {i} stays on screen at the right");
                    Assert.GreaterOrEqual(names[i].bottom, low - 0.5f - 60, at + $": name {i} clears the button");
                    Assert.LessOrEqual(names[i].top, high + 0.5f + 60, at + $": name {i} clears the headline");
                    if (H < 1500 && spots.Count > 4) continue;
                    for (int j = 0; j < spots.Count; j++)
                    {
                        if (j == i) continue;
                        Assert.Less(names[i].Shared(MapLabels.Pin(at2[j].x, at2[j].y, sizes[j])), 1.5f, at + $": name {i} covers spot {j}");
                        Assert.Less(names[i].Shared(names[j]), 1.5f, at + $": names {i} and {j} overlap");
                    }
                }
            }
        }

        [Test]
        public void MapPlacementKeepsSpotsBetweenTheBars()
        {
            foreach (var kv in MapScreen.Rings)
                AssertBetweenBars(kv.Key, kv.Value, i => i == GameData.BreachesPerDistrict - 1 ? MapScreen.BossSize : MapScreen.NodeSize,
                    MapScreen.PadBottom, MapScreen.PadTop);
        }

        [Test]
        public void WorldMapKeepsPinsBetweenTheBars()
        {
            AssertBetweenBars("kaelport", WorldMapScreen.Pins, i => WorldMapScreen.PinSize, WorldMapScreen.PadBottom, WorldMapScreen.PadTop);
        }

        [Test]
        public void EveryFighterStandsOnThePaintedFloor()
        {
            // The farthest feet (the highest on screen of every ally, enemy and boss slot) projected
            // through the painted battle camera (plans/2026-12-15-battle-floor-fit.md).
            float FeetY(float aspect)
            {
                var fwd = (Arena.BattlePaintedCamLook - Arena.BattleCamPos).normalized;
                var right = Vector3.Cross(Vector3.up, fwd).normalized;
                var up = Vector3.Cross(fwd, right);
                float tanH = Mathf.Tan(Arena.BattleHFov * 0.5f * Mathf.Deg2Rad);
                float best = 0;
                foreach (var point in CameraBackdrop.FeetPoints)
                {
                    var v = point - Arena.BattleCamPos;
                    float z = Vector3.Dot(v, fwd);
                    best = Mathf.Max(best, 0.5f + Vector3.Dot(v, up) / (z * tanH / aspect) * 0.5f);
                }
                return best;
            }
            foreach (var d in GameData.Districts)
                for (int b = 0; b < GameData.BreachesPerDistrict; b++)
                {
                    var name = Art.StageBackdrop(d.id, b);
                    Assert.IsTrue(Art.HasBackdropFloor(name), name + " has a measured floor line");
                    float f = Art.BackdropFloor(name);
                    var tex = Art.Tex(name);
                    float pa = tex != null ? (float)tex.width / tex.height : 9f / 16f;
                    foreach (var aspect in new[] { 9f / 16f, 9f / 19.5f, 9f / 20f, 3f / 4f })
                    {
                        float feet = FeetY(aspect);
                        var p = CameraBackdrop.Place(aspect, pa, f, feet);
                        string at = name + " at " + aspect.ToString("0.000");
                        Assert.GreaterOrEqual(p.y + p.x * (1 - f), feet + CameraBackdrop.FloorMargin - 1e-3f, at + ": floor line above the farthest fighter's feet");
                        Assert.GreaterOrEqual(p.y + p.x, 1f - 1e-4f, at + ": painting covers the top");
                        Assert.GreaterOrEqual(p.x * pa / aspect, 1f - 1e-4f, at + ": painting covers the width");
                        Assert.LessOrEqual(p.y, CameraBackdrop.MaxLift + 1e-4f, at + ": lift within the limit");
                        Assert.LessOrEqual(p.x, Mathf.Max(CameraBackdrop.MaxZoom, aspect / pa) + 1e-4f, at + ": zoom within the limit");
                    }
                }
        }
    }
}
#endif
