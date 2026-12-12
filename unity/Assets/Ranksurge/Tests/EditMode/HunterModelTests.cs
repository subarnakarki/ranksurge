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
    }
}
#endif
