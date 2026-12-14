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

        [Test]
        public void MapPlacementKeepsSpotsBetweenTheBars()
        {
            // A 9:16 phone and a tall 9:19.5 phone with a notch and a home bar.
            foreach (var (W, H, sb, st) in new[] { (1080f, 1920f, 0f, 0f), (1080f, 2340f, 50f, 90f) })
                foreach (var kv in MapScreen.Rings)
                {
                    float yMin = 1, yMax = 0;
                    foreach (var r in kv.Value) { yMin = Mathf.Min(yMin, r.y); yMax = Mathf.Max(yMax, r.y); }
                    var p = PaintedMap.Place(W, H, sb, st, yMin, yMax, PaintedMap.NavBar + MapScreen.NodeSize * 0.5f + 70, PaintedMap.TopBar + MapScreen.BossSize * 0.5f + 20);
                    Assert.GreaterOrEqual(p.x, W - 0.5f, kv.Key + " covers the width");
                    Assert.LessOrEqual(p.z, sb + PaintedMap.NavBar + 0.5f, kv.Key + " bottom edge stays under the nav");
                    Assert.GreaterOrEqual(p.z + p.y, H - st - PaintedMap.TopBar - 0.5f, kv.Key + " top edge stays under the top bar");
                    foreach (var r in kv.Value)
                    {
                        float y = p.z + (1 - r.y) * p.y;
                        Assert.Greater(y - MapScreen.BossSize * 0.5f, sb + PaintedMap.NavBar - 30, kv.Key + " node above the nav");
                        Assert.Less(y + MapScreen.BossSize * 0.5f, H - st - PaintedMap.TopBar + 30, kv.Key + " node below the top bar");
                    }
                }
        }
    }
}
#endif
