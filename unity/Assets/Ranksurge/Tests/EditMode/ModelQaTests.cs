// Needs the Unity engine and editor (Resources, model importers, animation sampling), so the
// plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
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
    /// <summary>
    /// The model QA gate (plans/2026-12-15-model-qa-gate.md), implementing the numeric half of
    /// AGENTS.md's Model QA rules against the imported assets — the numbers the built player
    /// actually ships, not Blender's reading of the FBX. Poses are measured by instantiating the
    /// generated prefab, sampling a clip with AnimationClip.SampleAnimation and baking the
    /// skinned meshes, the same bounds the runtime normalization (Hunter3D / MonsterModel3D)
    /// sees. Identity and garment anatomy stay visual: they are gated by the in-engine
    /// screenshots the capture workflow produces (CaptureTests.ModelQaShots), not by a number.
    /// </summary>
    public class ModelQaTests
    {
        // Calibration (plan §Calibration): the runtime normalizes every model to the same bounds
        // height (Hunter3D: s = height x BodyScale / native bounds), so what differs on screen
        // is the body fraction — percentile body span over full bounds span. Measured on the
        // shipped prefabs — the stored pose Unity loads, NOT the armature rest pose a Blender
        // sweep reads (the two differ per pack; the sweep's rest-pose cluster was -4.8%..+1.1%
        // around 0.981) — the roster's body fractions cluster within -6.9%..+2.0% of the 0.967
        // median. Mina's stale 0.87 BodyScales (tuned for her old all-body pack, kept after her
        // standard-proportioned regen) puts her at -13.2%. Haru reads -14.2% the same way: her
        // pack's stored pose is folded (percentile span -11.7% vs her own rest pose, where the
        // roster's stored poses sit -1.4..-4.0 points from rest) — a stored-pose irregularity
        // in the shipped pack, flagged for a model-side fix; her full span (1.890) and rest
        // proportions (0.934, the roster's lowest passer) are normal, and Hunter3D normalizes
        // by full span, so she is not mis-sized on screen.
        const float HeightBand = 0.08f;
        // Grounding, as a fraction of bind height — never in raw units. The prefabs measure
        // ~100x the metre scale the geometry is authored at (metre vertices under x100 node
        // scales, UnitScaleFactor 1; Unity keeps the x100, Blender's importer cancels it), so
        // the plan's original +-0.03 absolute band — calibrated on one model's Blender reading
        // — is ~100x too tight in-engine: Amara's CI residual of -1.888 native units is -0.011
        // of her height, mid-roster. The residual is referenced to the stored pose's lowest
        // point, the ground Hunter3D itself grounds by (the fresh instance's bounds). On that
        // quantity the roster's idle settle clusters within -0.0275..+0.0196 of height (long
        // hems dip in idle across the roster; that is the normal look), and the band sits in
        // the empty space beyond the cluster: Silas's leg-weighted hem swings to -0.0428, and
        // Ezra's lunging stored pose (a toe planted 0.076 m below his idle ground, so the game
        // grounds him by the toe and his idle feet hover) leaves him at +0.0316. Recalibrated
        // for the in-engine quantity from the measured roster distribution (plan §Calibration,
        // reconciliation note) — the rest-pose sweep's grounding failures (Calla, Ines) do not
        // reproduce on this quantity: their stored-pose residuals are -0.0023 and +0.0004.
        const float GroundBand = 0.030f; // of bind height
        // This fixture measures in the prefab's native frame (BakeMesh x localToWorld),
        // which is 100x the runtime metres HunterModels.GroundOffsetOf returns - the
        // packs store geometry at 0.01x under a x100 node scale, and Hunter3D's
        // Renderer.bounds reads true world metres. Convert the offset into this frame
        // before adding it; the residual is then the runtime's own residual. See
        // plans/2026-12-17-ground-offset-units-fix.md.
        const float NativePerMetre = 100f;
        // AGENTS rule 11: the shared Attack clip dips the roster in motion. Sampled at 55% of the
        // clip (the stance audit's sample), the current roster reads 0.61-0.87 of idle height;
        // the band adds headroom both ways and still fails a pose that cannot articulate
        // (~1.0, the fused-mass read) or collapses (~0.5 and below, the wolf read).
        const float DipMin = 0.55f, DipMax = 0.92f;
        // A standing foot bone sits at ankle height (~4-8% of span); Ines's folded shins held
        // hers at ~45%, and Pip's truncated mesh has no feet near the ground at all.
        const float FootBand = 0.15f;
        // Modeled-weapon tips were measured on the imported FBX when registered; a dissolved
        // weapon (Kofi's spear class) falls far short of its registered reach.
        const float TipBand = 0.10f;
        // The band every prop's measured tip must land in, around its registered reach.
        const float BladeBand = 0.10f;
        // Kai's rank blades were re-authored to the reference proportions on 2026-12-15
        // (plans/2026-12-15-kai-battle-weapon.md): registered tip +0.92 from the grip
        // (Hunter3D.BuildKaiWeapon), down from the original +1.55 authoring. The other
        // hunters' props carry their own registered tips in the PropTips table below.
        const float KaiBladeReach = 0.92f;
        // Monsters: a pose must not throw the mesh far off its bind ground or inflate its span —
        // the breach wolf's idle sinks 0.93 units (46% of its height) below its bind ground and
        // blows its span out to 1.73x. Sane monsters stay far inside both bands.
        const float MonsterGroundBand = 0.10f; // of bind height
        const float MonsterSpanBand = 0.25f;

        static readonly string[] FixedClips = { "Idle", "HitReaction", "Dead", "Running", "Walking", "Victory" };
        static readonly string[] OneShotStates = { "Basic", "Skill", "Ultimate", "Hit", "Death", "Run", "Walk", "Victory" };

        sealed class Measure
        {
            // Set when the model could not be measured at all (prefab or clip missing, bake
            // failed). Measurement never asserts: a broken pack is recorded here and the check
            // tests fail it by name, so one bad pack cannot abort OneTimeSetUp and mask the
            // rest of the gate in the same run.
            public string Error;
            public float BindMinY, BindHeight, BindSpanPct;
            public float IdleMinY, IdleMidMinY, IdleSpanPct, IdleSpanFull;
            public float AttackSpanFull;
            public float FootL, FootR;
            public bool HasFootL, HasFootR;
        }

        static readonly Dictionary<string, Measure> HunterMeasures = new Dictionary<string, Measure>();
        static readonly Dictionary<string, Measure> MonsterMeasures = new Dictionary<string, Measure>();

        [OneTimeSetUp]
        public void BuildAndMeasure()
        {
            // The repo carries the FBX files and textures; controllers and rig prefabs are generated.
            HunterModelSetup.Apply();
            MonsterModelSetup.Apply();
            WeaponPropSetup.Apply();
            foreach (var m in HunterModels.RigModels)
            {
                var rig = HunterModels.RigOf(m);
                string idle = rig.Idles.Length > 0 ? rig.Idles[0] : "Idle";
                HunterMeasures[m] = MeasureModel(
                    Resources.Load<GameObject>("Models/Hunters/" + m),
                    ClipAt(HunterModelSetup.RigFbx(m), idle),
                    ClipAt(HunterModelSetup.RigFbx(m), HunterModels.SlotClip(m, SkillSlot.Basic)));
            }
            foreach (var key in MonsterModels.Keys)
            {
                var clips = ClipNames(MonsterModelSetup.Fbx(key));
                string idle = clips.Contains("Idle1") ? "Idle1" : "Idle";
                MonsterMeasures[key] = MeasureModel(
                    Resources.Load<GameObject>(MonsterModels.ResourcePath(key)),
                    ClipAt(MonsterModelSetup.Fbx(key), idle),
                    ClipAt(MonsterModelSetup.Fbx(key), "Attack"));
            }
        }

        static AnimationClip ClipAt(string fbx, string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")
                    && HunterModelSetup.CleanName(clip.name) == name)
                    return clip;
            return null;
        }

        static HashSet<string> ClipNames(string fbx)
        {
            var names = new HashSet<string>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    names.Add(HunterModelSetup.CleanName(clip.name));
            return names;
        }

        /// <summary>All baked vertex heights of the instance's skinned meshes, in instance space.</summary>
        static List<float> BakedHeights(GameObject go)
        {
            var ys = new List<float>();
            var mesh = new Mesh();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.BakeMesh(mesh);
                var verts = mesh.vertices;
                var m = smr.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++) ys.Add(m.MultiplyPoint3x4(verts[i]).y);
            }
            Object.DestroyImmediate(mesh);
            return ys;
        }

        static float Percentile(List<float> sorted, float p) =>
            sorted[Mathf.Clamp(Mathf.RoundToInt(p * (sorted.Count - 1)), 0, sorted.Count - 1)];

        static Measure MeasureModel(GameObject prefab, AnimationClip idleClip, AnimationClip attackClip)
        {
            // No asserts in here: this runs inside OneTimeSetUp, where one assert would fail
            // the whole fixture and hide every other model's results. A model that cannot be
            // measured gets its reason recorded on the Measure instead; the check tests turn
            // it into a named failure via NeedMeasure.
            var m = new Measure();
            if (prefab == null) { m.Error = "prefab not generated"; return m; }
            if (idleClip == null) { m.Error = "idle clip missing"; return m; }
            if (attackClip == null) { m.Error = "attack clip missing"; return m; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            HunterCloth.Attach(go, go.transform); // the game hangs skirts and coats on their own bones
            try
            {
                var bind = BakedHeights(go);
                bind.Sort();
                m.BindMinY = bind[0];
                m.BindHeight = bind[bind.Count - 1] - bind[0];
                m.BindSpanPct = Percentile(bind, 0.995f) - Percentile(bind, 0.005f);

                // Standing idle: grounding is the worst (lowest) sample, span and feet at mid-clip.
                m.IdleMinY = float.MaxValue;
                foreach (var frac in new[] { 0f, 0.5f, 1f })
                {
                    idleClip.SampleAnimation(go, frac * idleClip.length);
                    HunterCloth.PoseNow(go);
                    var ys = BakedHeights(go);
                    m.IdleMinY = Mathf.Min(m.IdleMinY, ys.Min());
                    if (frac == 0.5f)
                    {
                        ys.Sort();
                        m.IdleMidMinY = ys[0];
                        m.IdleSpanFull = ys[ys.Count - 1] - ys[0];
                        m.IdleSpanPct = Percentile(ys, 0.995f) - Percentile(ys, 0.005f);
                        foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.EndsWith("LeftFoot")) { m.FootL = t.position.y; m.HasFootL = true; }
                            if (t.name.EndsWith("RightFoot")) { m.FootR = t.position.y; m.HasFootR = true; }
                        }
                    }
                }

                // The shared Attack pose at mid-clip (the stance audit's 55% sample).
                attackClip.SampleAnimation(go, 0.55f * attackClip.length);
                HunterCloth.PoseNow(go);
                var atk = BakedHeights(go);
                m.AttackSpanFull = atk.Max() - atk.Min();
                return m;
            }
            catch (System.Exception e) // fully qualified: a plain "using System" would make Object ambiguous in this file
            {
                m.Error = "measurement failed: " + e.GetType().Name + ": " + e.Message;
                return m;
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Fails, naming the model, when its measurement could not be taken.</summary>
        static Measure NeedMeasure(Dictionary<string, Measure> measures, string id)
        {
            var q = measures[id];
            Assert.IsNull(q.Error, id + " could not be measured: " + q.Error);
            return q;
        }

        static AnimatorController ControllerOf(GameObject prefab)
        {
            var rig = prefab.GetComponent<HunterRig>();
            if (rig != null) return (AnimatorController)rig.controller;
            return (AnimatorController)prefab.GetComponent<MonsterRig>().controller;
        }

        static Dictionary<string, AnimatorState> States(AnimatorController controller)
        {
            var map = new Dictionary<string, AnimatorState>();
            foreach (var s in controller.layers[0].stateMachine.states) map[s.state.name] = s.state;
            return map;
        }

        static string MotionName(AnimatorState state) =>
            state.motion is AnimationClip clip ? HunterModelSetup.CleanName(clip.name) : null;

        [Test]
        public void HunterClipsCompleteAndSlotted()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var rig = HunterModels.RigOf(m);
                var clips = ClipNames(HunterModelSetup.RigFbx(m));
                foreach (var name in rig.SlotClips.Concat(rig.Idles).Concat(FixedClips))
                    Assert.IsTrue(clips.Contains(name), m + " pack is missing clip " + name);
                var states = States(ControllerOf(Resources.Load<GameObject>("Models/Hunters/" + m)));
                foreach (var name in new[] { "Idle" }.Concat(OneShotStates).Concat(rig.Idles))
                    Assert.IsTrue(states.ContainsKey(name), m + " controller has no " + name + " state");
                var slots = new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate };
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(rig.SlotClips[i], MotionName(states[HunterModels.State(slots[i])]),
                        m + " slot " + slots[i] + " holds the wrong clip");
            }
        }

        [Test]
        public void MonsterClipsCompleteAndSlotted()
        {
            var required = new[] { "Idle", "Attack", "DoubleCombo", "TripleCombo" }.Concat(FixedClips).Concat(MonsterModels.Idles);
            foreach (var key in MonsterModels.Keys)
            {
                var clips = ClipNames(MonsterModelSetup.Fbx(key));
                foreach (var name in required)
                    Assert.IsTrue(clips.Contains(name), key + " pack is missing clip " + name);
                var states = States(ControllerOf(Resources.Load<GameObject>(MonsterModels.ResourcePath(key))));
                foreach (var name in new[] { "Idle" }.Concat(OneShotStates).Concat(MonsterModels.IdlesFor(key)))
                    Assert.IsTrue(states.ContainsKey(name), key + " controller has no " + name + " state");
                Assert.AreEqual("Attack", MotionName(states["Basic"]), key + " Basic");
                Assert.AreEqual("DoubleCombo", MotionName(states["Skill"]), key + " Skill");
                Assert.AreEqual("TripleCombo", MotionName(states["Ultimate"]), key + " Ultimate");
            }
        }

        [Test]
        public void HunterHeightsSitWithTheRoster()
        {
            // Hunter3D scales every model so its full bounds hit the unit height, so a model's
            // on-screen body size is its body fraction (percentile span over full span) times
            // its BodyScales entry. A pack whose proportions change under a stale compensation
            // (Mina) drifts from the roster even though its raw height looks normal.
            var scaled = HunterModels.RigModels
                .Where(m => HunterMeasures[m].Error == null)
                .Select(m => HunterMeasures[m].BindSpanPct / HunterMeasures[m].BindHeight * HunterModels.BodyScaleOf(m))
                .OrderBy(v => v).ToList();
            float median = scaled[scaled.Count / 2];
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                float v = q.BindSpanPct / q.BindHeight * HunterModels.BodyScaleOf(m);
                Assert.That(v / median - 1f, Is.InRange(-HeightBand, HeightBand),
                    m + " body fraction " + v.ToString("0.000") + " vs roster median " + median.ToString("0.000"));
            }
        }

        [Test]
        public void HuntersStandOnTheGround()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                // Unit-free (see GroundBand): the offset is added first, converted into
                // this fixture's native frame (NativePerMetre) - Hunter3D adds the metre
                // value to its world-space bounds, which is the same nudge - then the
                // whole residual is divided by the bind height so the band means the
                // same thing at any import scale.
                float residual = ((q.IdleMinY - q.BindMinY) + HunterModels.GroundOffsetOf(m) * NativePerMetre) / q.BindHeight;
                Assert.That(residual, Is.InRange(-GroundBand, GroundBand),
                    m + " idle feet sit " + residual.ToString("0.000") + " of its height off the ground");
            }
        }

        [Test]
        public void AttacksDipLikeTheSharedClip()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                float dip = q.AttackSpanFull / q.IdleSpanFull;
                Assert.That(dip, Is.InRange(DipMin, DipMax), m + " attack height ratio " + dip.ToString("0.000"));
            }
        }

        [Test]
        public void FeetReachTheGroundInIdle()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                Assert.IsTrue(q.HasFootL && q.HasFootR, m + " foot bones not found");
                Assert.LessOrEqual((q.FootL - q.IdleMidMinY) / q.IdleSpanPct, FootBand, m + " left foot held up");
                Assert.LessOrEqual((q.FootR - q.IdleMidMinY) / q.IdleSpanPct, FootBand, m + " right foot held up");
            }
        }

        [Test]
        public void ModeledWeaponsReachTheirRegisteredTips()
        {
            // Fault-tolerant like the Measure pipeline: every hunter is measured and all
            // failures are reported by name at the end. The previous version asserted inline
            // and aborted at the first failure, so a single bad reading masked the other 12.
            var failures = new List<string>();
            foreach (var m in HunterModels.RigModels)
            {
                if (!HunterModels.TryModeledWeapon(m, out var w)) continue;
                var prefab = Resources.Load<GameObject>("Models/Hunters/" + m);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                try
                {
                    // The registered tip lives in the model's authored frame (HunterModels: the
                    // tip "at bind pose in the model's own frame (right, up, forward) as a
                    // fraction of the model's height, feet at 0"; the bao/dex entries define the
                    // reach as the farthest point the weapon bone carries from the ground
                    // origin), so the reach is measured in that same frame: the shared mesh's
                    // raw vertices, with that frame's own floor and height.
                    //
                    // The authored frame is the file's stored frame, and every pack stores its
                    // geometry Z-up: up is the stored Z (Anselm's height is his stored Z extent,
                    // 1.900000), stored Y is front-to-back depth, and the -90 deg X rotation
                    // that stands the model up in the scene lives on the node transforms,
                    // which Unity applies to the GameObject, not the verts. A previous version
                    // of this check read the verts as Y-up — floor and height from v.y — so it
                    // graded Anselm on his depth (0.987) as his height and his back face as
                    // his ground: reach 1.384 against a registered 0.696, a hard fail on a
                    // correct model. In the authored frame his reach is 1.38174 against a
                    // registered 1.33992 (diff 0.0418, tolerance 0.190), and all 13
                    // modeled-weapon hunters pass with the registered values (bao/dex diffs
                    // ~0.0000 — PR #143's re-registrations were measured in this same frame).
                    // plans/2026-12-15-gate-frame-fixes.md has the full table.
                    var renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    float ground = float.MaxValue, top = float.MinValue;
                    foreach (var smr in renderers)
                        foreach (var v in smr.sharedMesh.vertices)
                        {
                            ground = Mathf.Min(ground, v.z);
                            top = Mathf.Max(top, v.z);
                        }
                    float height = top - ground;
                    float reach = 0f;
                    foreach (var smr in renderers)
                    {
                        int boneIndex = -1;
                        for (int i = 0; i < smr.bones.Length; i++)
                            if (smr.bones[i] != null && smr.bones[i].name == w.Bone) boneIndex = i;
                        if (boneIndex < 0) continue;
                        var weights = smr.sharedMesh.boneWeights;
                        var verts = smr.sharedMesh.vertices;
                        for (int i = 0; i < weights.Length; i++)
                        {
                            var bw = weights[i];
                            bool carries = (bw.boneIndex0 == boneIndex && bw.weight0 >= 0.5f)
                                || (bw.boneIndex1 == boneIndex && bw.weight1 >= 0.5f)
                                || (bw.boneIndex2 == boneIndex && bw.weight2 >= 0.5f)
                                || (bw.boneIndex3 == boneIndex && bw.weight3 >= 0.5f);
                            if (!carries) continue;
                            var p = verts[i];
                            reach = Mathf.Max(reach, new Vector3(p.x, p.y, p.z - ground).magnitude);
                        }
                    }
                    if (reach <= 0f)
                        failures.Add(m + " weapon bone " + w.Bone + " carries no vertices");
                    else
                    {
                        float registered = w.Tip.magnitude * height;
                        if (Mathf.Abs(reach - registered) > TipBand * height)
                            failures.Add(m + " weapon reaches " + reach.ToString("0.000")
                                + ", registered " + registered.ToString("0.000"));
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // Per-prop registered tips for WeaponPropsMeasureAtTheirRegisteredReach: the value
        // bounds.max.y must read for each prop, +/- BladeBand. Source: the verified-lengths
        // table in plans/2026-12-15-weapon-props.md (PR #140). Props are stored with the grip
        // at the origin and the length axis on stored Z, which the importer's node rotation
        // maps to world Y at net scale 1 (proven on Kai's blades; Toma's CI reading of
        // 0.400007784 against a stored +0.4000), so where the plan gives a grip split the
        // registered tip is the split's + side. Where the plan gives a size rather than a tip
        // extent, the entry is derived from what bounds.max.y actually measures and the
        // derivation is noted inline (full table: plans/2026-12-15-gate-frame-fixes.md).
        // teo-gauntlets, lucien-revolvers, ezra-boomerang, corvin-rifle and brigid-foamcannon
        // entries removed 2026-12-17 with their props (model regen,
        // plans/2026-12-17-model-regen-14.md): those hunters' weapons are in-mesh now and
        // measured by the ModeledWeapons reach test instead.
        static readonly Dictionary<string, float> PropTips = new Dictionary<string, float>
        {
            ["kofi-spear"] = 1.920f,          // split -0.60 / +1.92
            ["toma-gauntlets"] = 0.40f,      // fist cap, split -0.02 / +0.40
            ["lio-bow"] = 0.058f,            // size, not a tip: span 2.41 along the limb axis (stored Y); bounds.max.y reads the out-of-plane thickness, stored Z max +0.058 after the 2026-12-22 resize to a longbow (tools/models/reshape_prop.py)
            ["doha-shield"] = 0.906f,        // dome height 1.31 as split -0.406 / +0.906 on stored Z: the + side, not the total
            ["aya-lance"] = 2.30f,           // split -0.85 / +2.30
            ["yuna-katana"] = 1.37f,         // split -0.14 / +1.37
            ["rin-daggers"] = 0.71f,         // split -0.14 / +0.71
            ["eira-glaive"] = 2.03f,         // split -0.87 / +2.03
            ["diego-hookswords"] = 1.10f,    // split -0.20 / +1.10
            ["hollis-sledgehammer"] = 1.42f, // split -0.12 / +1.42
            ["mirelle-whip"] = 1.05f,        // verified outcome split -0.10 / +1.05 (the target table's ~0.50 was the coil size)
            ["coralie-harp"] = 0.85f,        // frame height as split -0.05 / +0.85
            ["amara-atomizer"] = 0.35f,      // split -0.03 / +0.35
            ["calla-needles"] = 0.783f,       // split -0.05 / +0.78
            ["juno-drone"] = 0.043f,         // size, not a tip: rotor span 0.30 in the stored XY plane; bounds.max.y reads the body height, stored Z max +0.043
            ["mags-skateboard"] = 0.55f,     // deck 1.10 as split -0.55 / +0.55 along the deck axis, stored on Z: the + half
            ["wren-picks"] = 0.55f,          // split -0.03 / +0.55
            // The Dec 20 hunters, fitted by tools/models/fit_prop.py to these tips (plans/2026-12-20-new-hunters-join.md).
            ["liv-candelabra"] = 2.0f,
            ["estelle-starspear"] = 2.2f,
            ["nikolai-crook"] = 2.0f,
            ["oren-shield"] = 0.6f,
            ["tamsin-camera"] = 0.45f,
            ["isolde-spindle"] = 2.0f,
            ["anton-flail"] = 1.4f,
            ["jola-claws"] = 0.4f,
            ["malik-kusarigama"] = 1.200f,
            ["rowan-spade"] = 1.9f,
            ["brix-blades"] = 1.0f,
            ["kiri-kite"] = 1.740f,
            ["noelle-sickles"] = 1.120f,
            // The 2026-12-21 A-pose remake props (plans/2026-12-21-apose-model-remakes.md):
            // tavita-club, brigid-foamcannon and corvin-rifle return at their historical
            // verified tips (plans/2026-12-15-weapon-props.md); the rest are new
            // fit_prop.py fits of the hunters' generated weapons.
            ["tavita-club"] = 1.40f,         // split -0.10 / +1.40
            ["brigid-foamcannon"] = 1.00f,   // split -0.05 / +1.00
            ["corvin-rifle"] = 1.495f,        // split -0.07 / +1.50
            ["dex-rifle"] = 1.70f,           // split -0.73 / +1.70
            ["haru-greatsword"] = 2.50f,     // split -0.44 / +2.50
            ["jax-staff"] = 2.20f,           // split -1.35 / +2.20
            ["mina-staff"] = 2.060f,          // split -1.62 / +2.06
            ["nadia-lantern"] = 0.950f,       // split -0.01 / +0.95
            ["odette-fan"] = 0.900f,          // split -0.05 / +0.90
            ["pip-dagger"] = 0.70f,          // split -0.14 / +0.70
        };

        [Test]
        public void WeaponPropsMeasureAtTheirRegisteredReach()
        {
            // Fault-tolerant: every prop is measured and all failures are reported by name.
            var failures = new List<string>();
            foreach (var name in HunterModels.WeaponProps)
            {
                var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(name));
                if (prefab == null) { failures.Add(name + " prefab not generated"); continue; }
                var go = Object.Instantiate(prefab);
                try
                {
                    var bounds = new Bounds(go.transform.position, Vector3.zero);
                    bool first = true;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        if (first) { bounds = r.bounds; first = false; }
                        else bounds.Encapsulate(r.bounds);
                    }
                    // Bounds of the instance already carry the prefab root's unit compensation:
                    // this is the 1 cm dagger test (PR #133 measured 0.0155 before the fix).
                    if (name == "kai-chain-link")
                    {
                        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        if (size < 0.05f || size > 0.30f)
                            failures.Add(name + " measures " + size.ToString("0.000"));
                    }
                    else if (name.StartsWith("kai-blade-"))
                    {
                        // KaiBladeReach is Kai's blades' registered tip (Hunter3D.BuildKaiWeapon)
                        // — it applies to his blades only. A previous version asserted the old
                        // 1.55 against every prop and failed Toma's fist cap for measuring exactly
                        // its registered +0.40 (CI read 0.400007784). The blades were re-authored
                        // to the reference proportions on 2026-12-15
                        // (plans/2026-12-15-kai-battle-weapon.md): registered tip +0.92.
                        if (bounds.max.y < KaiBladeReach * (1f - BladeBand) || bounds.max.y > KaiBladeReach * (1f + BladeBand))
                            failures.Add(name + " tip at " + bounds.max.y.ToString("0.000") + ", registered " + KaiBladeReach);
                        if (bounds.min.y < -0.65f)
                            failures.Add(name + " pommel hangs at " + bounds.min.y.ToString("0.000"));
                    }
                    else if (PropTips.TryGetValue(name, out var tip))
                    {
                        if (bounds.max.y < tip * (1f - BladeBand) || bounds.max.y > tip * (1f + BladeBand))
                            failures.Add(name + " tip at " + bounds.max.y.ToString("0.000") + ", registered " + tip);
                    }
                    else failures.Add(name + " has no registered tip in the gate's table");
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void BaseTexturesArePresentAndNonTrivial()
        {
            foreach (var m in HunterModels.RigModels)
            {
                var rig = Resources.Load<GameObject>("Models/Hunters/" + m).GetComponent<HunterRig>();
                Assert.IsNotNull(rig.baseMap, m + " base");
                Assert.GreaterOrEqual(rig.baseMap.width, 512, m + " base width");
                Assert.GreaterOrEqual(rig.baseMap.height, 512, m + " base height");
            }
            foreach (var key in MonsterModels.Keys)
            {
                var rig = Resources.Load<GameObject>(MonsterModels.ResourcePath(key)).GetComponent<MonsterRig>();
                Assert.IsNotNull(rig.baseMap, key + " base");
                Assert.GreaterOrEqual(rig.baseMap.width, 512, key + " base width");
                Assert.GreaterOrEqual(rig.baseMap.height, 512, key + " base height");
            }
        }

        [Test]
        public void MonstersStayGroundedAndArticulated()
        {
            foreach (var key in MonsterModels.Keys)
            {
                var q = NeedMeasure(MonsterMeasures, key);
                float drift = (q.IdleMinY - q.BindMinY) / q.BindHeight;
                Assert.That(drift, Is.InRange(-MonsterGroundBand, MonsterGroundBand),
                    key + " idle sinks/floats " + drift.ToString("0.000") + " of its height");
                float inflation = q.IdleSpanFull / q.BindHeight - 1f;
                Assert.That(inflation, Is.InRange(-MonsterSpanBand, MonsterSpanBand),
                    key + " idle span is " + (inflation + 1f).ToString("0.000") + "x its bind span");
                float dip = q.AttackSpanFull / q.IdleSpanFull;
                Assert.That(dip, Is.InRange(0.5f, 1.1f), key + " attack height ratio " + dip.ToString("0.000"));
            }
        }
    }
}
#endif
