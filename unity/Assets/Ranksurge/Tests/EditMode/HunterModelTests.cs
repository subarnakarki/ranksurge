// Needs the Unity engine (Resources), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.Game;
using UnityEngine;

namespace Ranksurge.Tests
{
    public class HunterModelTests
    {
        [Test]
        public void AllSeventeenHuntersHaveModels()
        {
            Assert.AreEqual(17, HunterModels.Ids.Count());
            foreach (var id in HunterModels.Ids)
            {
                string path = HunterModels.ResourcePath(id);
                Assert.IsNotNull(Resources.Load<GameObject>(path), "missing model " + path);
                Assert.IsNotNull(Resources.Load<Texture2D>(path + "-base"), "missing base texture " + path);
            }
        }

        [Test]
        public void SkillClipsLandTheirHitOnTime()
        {
            foreach (var id in HunterModels.Ids.Where(HunterModels.HasSkillClips))
                foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                {
                    float delay = HunterModels.ImpactDelay(id, slot);
                    Assert.That(delay, Is.InRange(0.1f, HunterModels.ImpactTarget + 0.01f), id + " " + slot);
                    Assert.That(HunterModels.StartOffset(id, slot), Is.LessThan(HunterModels.ExitTime(id, slot)), id + " " + slot);
                }
            Assert.IsFalse(HunterModels.HasSkillClips("kai"));
            Assert.AreEqual(0f, HunterModels.ImpactDelay("kai", SkillSlot.Basic));
        }

        [Test]
        public void AlliesDoNotHideTheEnemyRow()
        {
            // From the battle camera (no roll, centre line), the top of a back-row hunter must
            // sit below an enemy's feet on screen. Device screenshot, 2026-12-12: 6-unit-tall
            // hunters hid the enemies.
            float Elevation(float y, float z) => Mathf.Atan2(y - Arena.CamPos.y, z - Arena.CamPos.z) * Mathf.Rad2Deg;
            float allyTop = Elevation(BattleScreen.AllyHeight * Hunter3D.BodyScale, Arena.AllyZ + BattleScreen.AllyBackRow);
            float enemyFeet = Elevation(0f, Arena.EnemyZ);
            Assert.Less(allyTop, enemyFeet - 1f, "hunters reach into the enemy row");
        }
    }
}
#endif
