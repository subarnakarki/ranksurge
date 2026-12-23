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
            WeaponPropSetup.Apply(); // the held weapons, so these tests don't depend on another fixture having run
        }

        [Test]
        public void EveryHunterWithAModelLoads()
        {
            Assert.AreEqual(49 + 1, HunterModels.Ids.Count(), "49 rig hunters and Kai (the 13 Dec 20 hunters joined the rigs in PR 184)");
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

        /// <summary>A painted face only shows if both its texture and the mesh's second UV set arrive (tools/models/face_map.py).</summary>
        [Test]
        public void PaintedFacesReachTheModel()
        {
            foreach (var m in new[] { "odette", "jax", "mina" })
            {
                var prefab = Resources.Load<GameObject>("Models/Hunters/" + m);
                Assert.IsNotNull(prefab, m);
                Assert.IsNotNull(prefab.GetComponent<HunterRig>().faceMap, m + " face");
                bool uv2 = false;
                foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    uv2 |= r.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1);
                Assert.IsTrue(uv2, m + " has no second UV set for its face");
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
            Assert.AreEqual("dome shield", Hunter3D.WeaponShape("doha", GameData.Hunters["doha"].weapon));
            Assert.AreEqual("war club", Hunter3D.WeaponShape("tavita", GameData.Hunters["tavita"].weapon));
            Assert.AreEqual("twin daggers", Hunter3D.WeaponShape("rin", GameData.Hunters["rin"].weapon));
        }

        // plans/2026-12-14-meshy-api-batch-import.md plus Odette from plans/2026-12-14-leg-fix-regeneration.md
        // and Ines from plans/2026-12-15-review-fixes-game.md:
        // the 13 regenerated hunters are rig models. Seven were remade weaponless on 2026-12-21
        // (plans/2026-12-21-apose-model-remakes.md) and hold a fitted prop; the rest carry the weapon in the mesh.
        static readonly string[] ApiBatch = { "sera", "mina", "haru", "pip", "silas", "jax", "dex", "suki", "nadia", "anselm", "bao", "odette", "ines" };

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
                bool inMesh = HunterModels.TryModeledWeapon(id, out var w), held = HunterModels.TryHeldProp(id, out var prop);
                Assert.IsTrue(inMesh ^ held, id + (held ? " has two weapons" : " has no weapon")); // CLAUDE.md rule 12
                if (inMesh) Assert.That(w.Tip.y, Is.InRange(0.05f, 1.05f), id + " tip height");
                else Assert.Greater(prop.Tip, 0f, id + " prop reach");
            }
            foreach (var old in new[] { "Haru", "Narae", "Sera", "Suki", "Ines" })
                Assert.IsNull(Resources.Load<GameObject>("Models/" + old + "/" + (old == "Narae" ? "mina" : old.ToLowerInvariant())), old + " older model still in Resources");
            Assert.IsFalse(HunterModels.TryModeledWeapon("eira", out _), "batch 1 weapons stay code-built");
        }

        [Test]
        public void WeaponsExistInTheirPrefabs()
        {
            foreach (var id in ApiBatch)
            {
                var prefab = Resources.Load<GameObject>(HunterModels.ResourcePath(id));
                Assert.IsNotNull(prefab, id);
                if (HunterModels.TryModeledWeapon(id, out var w))
                {
                    Assert.IsNotNull(FindChild(prefab.transform, w.Bone), id + " has no " + w.Bone);
                    continue;
                }
                Assert.IsTrue(HunterModels.TryHeldProp(id, out var prop), id + " has no weapon");
                var weapon = Resources.Load<GameObject>(HunterModels.WeaponPropPath(prop.Name));
                Assert.IsNotNull(weapon, id + " prop " + prop.Name + " was not generated");
                Assert.IsNotEmpty(weapon.GetComponentsInChildren<Renderer>(true), prop.Name + " draws nothing");
                Assert.IsNotNull(FindChild(prefab.transform, "mixamorig:RightHand"), id + " has no right hand");
                if (prop.Both) Assert.IsNotNull(FindChild(prefab.transform, "mixamorig:LeftHand"), id + " has no left hand");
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
            float tanH = Mathf.Tan(Arena.BattleHFov * 0.5f * Mathf.Deg2Rad);
            return new Vector2(0.5f + Vector3.Dot(v, right) / (z * tanH) * 0.5f,
                               0.5f + Vector3.Dot(v, up) / (z * tanH / aspect) * 0.5f);
        }

        [Test]
        public void BattleLayoutSplitsTheField()
        {
            // The 3/4 layout (plans/2026-12-14-battle-layout-three-quarter.md), projected through the
            // battle camera at the capture aspect: allies hold the left half with their fronts to the
            // camera, enemies the right, the back pair rides higher than the front pair (the diagonal).
            // The universal layout (plans/2026-12-21-universal-battle-layout.md, version 2) stands the
            // biggest enemy (the boss) right of centre, just behind the slots its adds take first, so its
            // adds stand in front of it where its wings can't cover them; framing v3 had the boss ahead of
            // its guards.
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
            Assert.Greater(boss.x, 0.65f, "boss not anchored right");
            foreach (var s in Arena.AddSlots.Take(3))
                Assert.Greater(boss.y, Project(s, aspect).y, "boss not behind the slots its adds take first");

            // Nothing is cropped by the frame — the boss included — and the ally slots keep real
            // daylight between them, so bodies and nameplates stop piling up. (Feet centres are
            // what is measured here; the outer heads ride nearer the edges and are bounded too.)
            foreach (var s in Arena.AllySlots.Concat(Arena.EnemySlots))
            {
                var f = Project(s, aspect);
                Assert.GreaterOrEqual(f.x, 0.04f, "feet cropped by the frame");
                Assert.LessOrEqual(f.x, 0.96f, "feet cropped by the frame");
            }
            Assert.LessOrEqual(Project(Arena.BossSlot + Vector3.up * BattleLayout.BossHeight, aspect).x, 0.96f, "boss head cropped by the frame");
            Assert.GreaterOrEqual(Project(Arena.AllySlots[0] + Vector3.up * BattleScreen.AllyHeight * Hunter3D.BodyScale, aspect).x, 0.01f, "front-left ally's head cropped by the frame");
            Assert.LessOrEqual(Project(Arena.EnemySlots[0] + Vector3.up * BattleScreen.EnemyHeight, aspect).x, 0.99f, "front-right enemy's head cropped by the frame");
            for (int i = 0; i < Arena.AllySlots.Length; i++)
                for (int j = i + 1; j < Arena.AllySlots.Length; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(Project(Arena.AllySlots[i], aspect), Project(Arena.AllySlots[j], aspect)), 0.10f, "ally slots too close together");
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

        [Test]
        public void StanceAuditFixesStayApplied()
        {
            // plans/2026-12-15-model-fixes-batch-b.md: Anselm's standing-idle hem needs its
            // measured nudge, and Dex's Idle1 is a one-leg stretch, not an idle. Mina's entry
            // from that batch (BodyScales 0.87, compensating her old pack — Idle1 bounds 2.163
            // vs median 1.881) was removed by the QA sweep fix
            // (plans/2026-12-15-hunter-qa-fixes.md): her PR #135 regeneration is
            // standard-proportioned (gate-measured body fraction 0.9795 vs roster median
            // 0.9809), so she has no BodyScales entry and renders at the default scale. Her
            // proportions are now guarded numerically by the QA gate's body-fraction check
            // (ModelQaTests) instead of by the compensation entry. Anselm's nudge is
            // -2.0 since plans/2026-12-15-ground-offsets-units.md: batch B's -0.02 was
            // metre-denominated, but Hunter3D adds the offset to the prefab's native
            // (~cm) bounds, so it never registered in game; -2.0 native is the same
            // measured intent in the units the consumer actually uses.
            Assert.AreEqual(1f, HunterModels.BodyScaleOf("mina"), 1e-4f);
            Assert.AreEqual(1f, HunterModels.BodyScaleOf("sera"), 1e-4f);
            // Anselm's, Ines's and Odette's offsets were for clips replaced on 2026-12-22 and only lifted their feet
            // off the floor since (plans/2026-12-23-model-tests-and-odette-stance.md). ModelQaTests measures the soles.
            foreach (var id in new[] { "anselm", "ines", "odette" }) Assert.AreEqual(0f, HunterModels.GroundOffsetOf(id), 1e-4f, id);
            Assert.AreEqual(0f, HunterModels.GroundOffsetOf("sera"), 1e-4f);
            var dex = HunterModels.RigOf("dex");
            Assert.IsFalse(dex.Idles.Contains("Idle1"), "dex idles into the leg-fold clip");
            // Updated 2026-12-15 (qa-fix-all): the original assertion pinned Idle2 as
            // dex's standing idle from still renders, but take-level measurement in the
            // qa-fix-all pass shows dex's Idle2 is the shared stretch/sway take (spine
            // pitch swings -0.40/+0.50 rad mid-take) — the same defect removed from
            // every other rig's rotation. Dex idles on his base Idle only.
            Assert.IsFalse(dex.Idles.Contains("Idle2"), "dex idles into the stretch/sway take");
            Assert.AreEqual("Attack", HunterModels.SlotClip("dex", SkillSlot.Basic), "dex slots unchanged");
            Assert.AreEqual("TripleCombo", HunterModels.SlotClip("dex", SkillSlot.Ultimate), "dex slots unchanged");
        }
    }
}
#endif
