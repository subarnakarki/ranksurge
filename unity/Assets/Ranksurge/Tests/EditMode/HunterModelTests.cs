// Needs the Unity engine and editor (Resources, model importers), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.EditorTools;
using Ranksurge.Game;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranksurge.Tests
{
    public class HunterModelTests
    {
        [OneTimeSetUp]
        public void BuildGeneratedAssets()
        {
            // The repo carries the FBX files and textures; controllers and rig prefabs are generated.
            HunterModelSetup.Apply();
        }

        [Test]
        public void EveryHunterWithAModelLoads()
        {
            Assert.AreEqual(19 - 6 + 1 + 8, HunterModels.Ids.Count(), "13 rig hunters, Kai, and 8 older models");
            foreach (var id in HunterModels.Ids)
            {
                string path = HunterModels.ResourcePath(id);
                Assert.IsNotNull(Resources.Load<GameObject>(path), "missing model " + path);
                Assert.IsTrue(Hunter3D.Has(id), id);
            }
        }

        [Test]
        public void RigPrefabsCarryTexturesAndController()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var prefab = Resources.Load<GameObject>("Models/Hunters/" + m);
                Assert.IsNotNull(prefab, m);
                var rig = prefab.GetComponent<HunterRig>();
                Assert.IsNotNull(rig, m);
                Assert.IsNotNull(rig.baseMap, m + " base");
                Assert.IsNotNull(rig.normalMap, m + " normal");
                Assert.IsNotNull(rig.metallicSmoothness, m + " metallic");
                Assert.IsNotNull(rig.controller, m + " controller");
                Assert.LessOrEqual(rig.baseMap.width, 2048, m);
            }
        }

        [Test]
        public void AttacksPlayOnceWithoutSpinningAndReturnToIdle()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(HunterModelSetup.RigFbx(m));
                foreach (var clip in importer.clipAnimations)
                {
                    bool loops = clip.name == "Idle" || clip.name == "Running" || clip.name == "Walking";
                    Assert.AreEqual(loops, clip.loopTime, m + " " + clip.name + " loop");
                    // The root's turn is left out of the pose, so nothing spins the hunter round.
                    Assert.IsFalse(clip.lockRootRotation, m + " " + clip.name + " root turn baked in");
                }
                var controller = (AnimatorController)Resources.Load<GameObject>("Models/Hunters/" + m).GetComponent<HunterRig>().controller;
                var sm = controller.layers[0].stateMachine;
                foreach (var name in new[] { "Basic", "Skill", "Ultimate", "Hit", "Victory" })
                {
                    var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
                    Assert.IsNotNull(state, m + " " + name);
                    Assert.IsTrue(state.transitions.Any(t => t.destinationState.name == "Idle" && t.hasExitTime), m + " " + name + " goes back to Idle");
                    Assert.IsFalse(((AnimationClip)state.motion).isLooping, m + " " + name + " loops");
                }
            }
        }

        [Test]
        public void SkillClipsLandTheirHitOnTime()
        {
            foreach (var id in HunterModels.Ids.Concat(HunterModels.RigModels))
                foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                {
                    Assert.IsTrue(HunterModels.HasSkillClips(id), id);
                    float delay = HunterModels.ImpactDelay(id, slot);
                    Assert.That(delay, Is.InRange(0.1f, HunterModels.ImpactTarget + 0.01f), id + " " + slot);
                    Assert.That(HunterModels.StartOffset(id, slot), Is.LessThan(HunterModels.ExitTime(id, slot)), id + " " + slot);
                }
        }

        [Test]
        public void KaiSwapsModelWithHisRank()
        {
            var before = HunterModels.KaiRank;
            try
            {
                foreach (var (rank, model) in new[] { ("E", "kai-e"), ("D", "kai-d"), ("C", "kai-c"), ("B", "kai-b"), ("A", "kai-a"), ("S", "kai-s") })
                {
                    HunterModels.KaiRank = () => rank;
                    Assert.AreEqual(model, HunterModels.ModelId("kai"));
                    Assert.AreEqual("Models/Hunters/" + model, HunterModels.ResourcePath("kai"));
                }
                Assert.AreEqual("eira", HunterModels.ModelId("eira"));
            }
            finally { HunterModels.KaiRank = before; }
        }

        [Test]
        public void ChestSwayOnlyForAdultWomen()
        {
            Assert.IsTrue(HunterModels.ChestSway("eira"));
            Assert.IsFalse(HunterModels.ChestSway("pip"));
            Assert.IsFalse(HunterModels.ChestSway("kai"));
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
