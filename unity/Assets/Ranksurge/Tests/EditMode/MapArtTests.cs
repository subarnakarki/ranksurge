// Needs the Unity engine and editor (Resources, texture importers), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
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

        /// <summary>Checks every spot, from its label's bottom to its top edge, sits between the bars and inside the screen's width.</summary>
        static void AssertBetweenBars(string name, IList<Vector2> spots, System.Func<int, float> size, float labelDrop, float labelWidth, float padBottom, float padTop, float underTop = 0)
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
                for (int i = 0; i < spots.Count; i++)
                {
                    // The painting is centred across the screen and may be wider than it (its sides are cropped),
                    // so each spot and its label must still land inside the screen's width.
                    float x = W * 0.5f + (spots[i].x - 0.5f) * p.x, half = Mathf.Max(size(i), labelWidth) * 0.5f;
                    Assert.GreaterOrEqual(x - half, -0.5f, at + $": spot {i} and its label stay on screen at the left");
                    Assert.LessOrEqual(x + half, W + 0.5f, at + $": spot {i} and its label stay on screen at the right");
                    float y = p.z + (1 - spots[i].y) * p.y, s = size(i);
                    Assert.GreaterOrEqual(y - s * 0.5f - labelDrop, sb + PaintedMap.NavBar - 0.5f, at + $": spot {i} and its label clear the nav");
                    Assert.LessOrEqual(y + s * 0.5f, H - st - PaintedMap.TopBar - underTop + 0.5f, at + $": spot {i} clears the top bar" + (underTop > 0 ? " and the strip under it" : ""));
                }
            }
        }

        [Test]
        public void MapPlacementKeepsSpotsBetweenTheBars()
        {
            foreach (var kv in MapScreen.Rings)
                AssertBetweenBars(kv.Key, kv.Value, i => i == GameData.BreachesPerDistrict - 1 ? MapScreen.BossSize : MapScreen.NodeSize,
                    MapScreen.LabelDrop, MapScreen.LabelWidth, MapScreen.PadBottom, MapScreen.PadTop);
        }

        [Test]
        public void WorldMapKeepsPinsBetweenTheBars()
        {
            AssertBetweenBars("kaelport", WorldMapScreen.Pins, i => WorldMapScreen.PinSize,
                WorldMapScreen.LabelDrop, WorldMapScreen.LabelWidth, WorldMapScreen.PadBottom, WorldMapScreen.PadTop,
                WorldMapScreen.TierStrip);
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
