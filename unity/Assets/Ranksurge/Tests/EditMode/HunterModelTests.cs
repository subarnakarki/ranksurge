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
            Assert.AreEqual(32 + 1 + 1, HunterModels.Ids.Count(), "32 rig hunters, Kai, and the older Ines model");
            Assert.AreEqual(HunterModels.Ids.Count(), HunterModels.Ids.Distinct().Count(), "a hunter listed twice");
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
        public void BatchTwoWeaponsFollowTheBrief()
        {
            // Bao's Archery Shot and Corvin's Rifle Charge call for a bow and a rifle; GameData keeps its text.
            Assert.AreEqual("bow", Hunter3D.WeaponShape("bao", GameData.Hunters["bao"].weapon));
            Assert.AreEqual("rifle", Hunter3D.WeaponShape("corvin", GameData.Hunters["corvin"].weapon));
            Assert.AreEqual("Rope dart", GameData.Hunters["bao"].weapon);
            Assert.AreEqual("censer", Hunter3D.WeaponShape("anselm", GameData.Hunters["anselm"].weapon));
            Assert.AreEqual("tower shield", Hunter3D.WeaponShape("doha", GameData.Hunters["doha"].weapon));
            Assert.AreEqual("war club", Hunter3D.WeaponShape("tavita", GameData.Hunters["tavita"].weapon));
            Assert.AreEqual("twin daggers", Hunter3D.WeaponShape("rin", GameData.Hunters["rin"].weapon));
        }

        // plans/2026-12-14-meshy-api-batch-import.md: the 11 regenerated hunters are rig models with their weapon in the mesh.
        static readonly string[] ApiBatch = { "sera", "mina", "haru", "pip", "silas", "jax", "dex", "suki", "nadia", "anselm", "bao" };

        [Test]
        public void ApiBatchReplacesEveryOlderModel()
        {
            foreach (var id in ApiBatch)
            {
                Assert.IsNotNull(HunterModels.RigOf(id), id + " is a rig model");
                Assert.AreEqual("Models/Hunters/" + id, HunterModels.ResourcePath(id), id);
                Assert.IsNull(HunterModels.Folder(id), id + " still has an older model");
                Assert.AreEqual("Attack", HunterModels.SlotClip(id, SkillSlot.Basic), id);
                Assert.AreEqual("DoubleCombo", HunterModels.SlotClip(id, SkillSlot.Skill), id);
                Assert.AreEqual("TripleCombo", HunterModels.SlotClip(id, SkillSlot.Ultimate), id);
                Assert.IsTrue(HunterModels.TryModeledWeapon(id, out var w), id + " weapon in the mesh");
                Assert.That(w.Tip.y, Is.InRange(0.05f, 1.05f), id + " tip height");
            }
            foreach (var old in new[] { "Haru", "Narae", "Sera", "Suki" })
                Assert.IsNull(Resources.Load<GameObject>("Models/" + old + "/" + (old == "Narae" ? "mina" : old.ToLowerInvariant())), old + " older model still in Resources");
            Assert.IsFalse(HunterModels.TryModeledWeapon("eira", out _), "batch 1 weapons stay code-built");
        }

        [Test]
        public void ModeledWeaponBonesExistInTheirPrefabs()
        {
            foreach (var id in ApiBatch)
            {
                Assert.IsTrue(HunterModels.TryModeledWeapon(id, out var w), id);
                var prefab = Resources.Load<GameObject>(HunterModels.ResourcePath(id));
                Assert.IsNotNull(prefab, id);
                Assert.IsNotNull(FindChild(prefab.transform, w.Bone), id + " has no " + w.Bone);
            }
        }

        static Transform FindChild(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var f = FindChild(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        [Test]
        public void ChestSwayOnlyForAdultWomen()
        {
            Assert.IsTrue(HunterModels.ChestSway("eira"));
            Assert.IsFalse(HunterModels.ChestSway("pip"));
            Assert.IsTrue(HunterModels.ChestSway("brigid"));
            Assert.IsFalse(HunterModels.ChestSway("anselm"));
            Assert.IsTrue(HunterModels.ChestSway("mirelle"));
            Assert.IsFalse(HunterModels.ChestSway("hollis"));
            Assert.IsTrue(HunterModels.ChestSway("rin"));
            Assert.IsFalse(HunterModels.ChestSway("tavita"));
            Assert.IsFalse(HunterModels.ChestSway("kai"));
            Assert.IsTrue(HunterModels.ChestSway("sera"));
            Assert.IsTrue(HunterModels.ChestSway("suki"));
            Assert.IsFalse(HunterModels.ChestSway("silas"));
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

        [Test]
        public void ClipsKeepHuntersFacingTheEnemyAndFeetPlanted()
        {
            // 2026-12-14 clip audit: Skill and Ultimate clips turned hunters round, and attack combos
            // slid them off their spot. The turn is never applied, and attack steps stay in the pose.
            foreach (var m in HunterModels.RigModels)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(HunterModelSetup.RigFbx(m));
                foreach (var clip in importer.clipAnimations)
                {
                    string at = m + " " + clip.name;
                    Assert.IsFalse(clip.lockRootRotation, at + " turn baked into the pose");
                    Assert.IsTrue(clip.lockRootHeightY, at + " height");
                    Assert.AreEqual(!HunterModelSetup.RootMotionClips.Contains(clip.name), clip.lockRootPositionXZ, at + " steps");
                }
                var prefab = Resources.Load<GameObject>("Models/Hunters/" + m);
                Assert.IsFalse(prefab.GetComponentInChildren<Animator>(true)?.applyRootMotion ?? false, m + " root motion on");
            }
        }

        [Test]
        public void IdlesTakeTurnsOutOfStep()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var controller = (AnimatorController)Resources.Load<GameObject>("Models/Hunters/" + m).GetComponent<HunterRig>().controller;
                Assert.IsTrue(controller.parameters.Any(p => p.name == HunterModelSetup.IdleSpeed), m + " idle speed");
                Assert.IsTrue(controller.parameters.Any(p => p.name == HunterModelSetup.IdlePhase), m + " idle phase");
                var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToList();
                var importer = (ModelImporter)AssetImporter.GetAtPath(HunterModelSetup.RigFbx(m));
                var clipNames = importer.clipAnimations.Select(c => c.name).ToList();
                foreach (var name in HunterModels.RigOf(m).Idles.Where(clipNames.Contains).Prepend("Idle"))
                {
                    var st = states.FirstOrDefault(s => s.name == name);
                    Assert.IsNotNull(st, m + " " + name);
                    Assert.AreEqual(HunterModelSetup.IdleSpeed, st.speedParameter, m + " " + name);
                    Assert.IsTrue(st.speedParameterActive, m + " " + name);
                    if (name != "Idle") Assert.IsTrue(st.transitions.Any(t => t.destinationState.name == "Idle"), m + " " + name + " never ends");
                }
                // One-shots land back in Idle at one of several points, so a team doesn't settle in step.
                var basic = states.First(s => s.name == "Basic");
                Assert.AreEqual(HunterModelSetup.IdlePhases, basic.transitions.Count(t => t.destinationState.name == "Idle"), m);
            }
        }

        [Test]
        public void HitsRestartAndDeathFallsBeforeTheDissolve()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var controller = (AnimatorController)Resources.Load<GameObject>("Models/Hunters/" + m).GetComponent<HunterRig>().controller;
                var sm = controller.layers[0].stateMachine;
                var hit = sm.anyStateTransitions.First(t => t.destinationState.name == "Hit");
                Assert.IsTrue(hit.canTransitionToSelf, m + " a second hit restarts the reaction");
                Assert.AreEqual(HunterModelSetup.HitSpeed, hit.destinationState.speed, m);
                var death = sm.anyStateTransitions.First(t => t.destinationState.name == "Death").destinationState;
                float fall = ((AnimationClip)death.motion).length * 62f / 89f / death.speed;
                Assert.LessOrEqual(fall, UnitView.DeathFall, m + " still falling when the dissolve starts");
            }
        }

        [Test]
        public void HitStopStaysShort()
        {
            Assert.AreEqual(0.06f, Fx.HitStopMin, 1e-4f);
            Assert.AreEqual(0.09f, Fx.HitStopMax, 1e-4f);
            Assert.That(BattleScreen.HitStop, Is.InRange(Fx.HitStopMin, Fx.HitStopMax));
        }

        [Test]
        public void HuntersStandWithTheGolems()
        {
            // 2026-12-14 playtest: hunters read small next to the golems. Scale them 15-20% up.
            float k = BattleScreen.AllyHeight * Hunter3D.BodyScale / BattleScreen.EnemyHeight;
            Assert.That(k, Is.InRange(1.15f, 1.2f));
        }
    }
}
#endif
