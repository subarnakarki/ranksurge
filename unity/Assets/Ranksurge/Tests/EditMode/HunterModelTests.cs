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
            Assert.AreEqual(34 + 1 + 1, HunterModels.Ids.Count(), "34 rig hunters, Kai, and the older Ines model");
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

        // plans/2026-12-14-meshy-api-batch-import.md plus Odette from plans/2026-12-14-leg-fix-regeneration.md:
        // the 12 regenerated hunters are rig models with their weapon in the mesh.
        static readonly string[] ApiBatch = { "sera", "mina", "haru", "pip", "silas", "jax", "dex", "suki", "nadia", "anselm", "bao", "odette" };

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

        static Vector2 Project(Vector3 p, float aspect)
        {
            var fwd = (Arena.BattleCamLook - Arena.BattleCamPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right);
            var v = p - Arena.BattleCamPos;
            float z = Vector3.Dot(v, fwd);
            float tanH = Mathf.Tan(Arena.HFov * 0.5f * Mathf.Deg2Rad);
            return new Vector2(0.5f + Vector3.Dot(v, right) / (z * tanH) * 0.5f,
                               0.5f + Vector3.Dot(v, up) / (z * tanH / aspect) * 0.5f);
        }

        [Test]
        public void BattleLayoutSplitsTheField()
        {
            // The 3/4 layout (plans/2026-12-14-battle-layout-three-quarter.md), projected through the
            // battle camera at the capture aspect: allies hold the left half with their fronts to the
            // camera, enemies the right, the back pair rides higher than the front pair (the diagonal),
            // and the boss anchors the far back, tallest on its side. The old layout's rule — back-row
            // hunters below the enemy row — died with the south-axis camera that caused it.
            const float aspect = 9f / 16f;
            foreach (var s in Arena.AllySlots)
            {
                Assert.Less(Project(s, aspect).x, 0.45f, "ally slot in the enemy half");
                Assert.Less(Project(s + Vector3.up * BattleScreen.AllyHeight * Hunter3D.BodyScale, aspect).x, 0.5f, "ally head crosses the middle");
            }
            foreach (var s in Arena.EnemySlots)
                Assert.Greater(Project(s, aspect).x, 0.55f, "enemy slot in the ally half");
            Assert.Greater(Project(Arena.AllySlots[2], aspect).y, Project(Arena.AllySlots[0], aspect).y, "back pair below the front pair");
            Assert.Greater(Project(Arena.AllySlots[3], aspect).y, Project(Arena.AllySlots[1], aspect).y, "back pair below the front pair");
            var boss = Project(Arena.BossSlot, aspect);
            Assert.Greater(boss.x, 0.7f, "boss not anchored right");
            Assert.Greater(boss.y, Project(Arena.EnemySlots[0], aspect).y, "boss not in the back row");
            float bossTop = Project(Arena.BossSlot + Vector3.up * 5.3f, aspect).y;
            foreach (var s in Arena.EnemySlots)
                Assert.Greater(bossTop, Project(s + Vector3.up * BattleScreen.EnemyHeight, aspect).y, "boss not the tallest on its side");

            // The tuning (plans/2026-12-14-battle-layout-tuning.md): nothing is cropped by the
            // frame — the boss included — and the ally slots keep real daylight between them, so
            // bodies and nameplates stop piling up.
            foreach (var s in Arena.AllySlots.Concat(Arena.EnemySlots))
            {
                var f = Project(s, aspect);
                Assert.GreaterOrEqual(f.x, 0.04f, "feet cropped by the frame");
                Assert.LessOrEqual(f.x, 0.96f, "feet cropped by the frame");
            }
            Assert.LessOrEqual(Project(Arena.BossSlot + Vector3.up * 5.3f, aspect).x, 0.96f, "boss head cropped by the frame");
            for (int i = 0; i < Arena.AllySlots.Length; i++)
                for (int j = i + 1; j < Arena.AllySlots.Length; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(Project(Arena.AllySlots[i], aspect), Project(Arena.AllySlots[j], aspect)), 0.09f, "ally slots too close together");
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
