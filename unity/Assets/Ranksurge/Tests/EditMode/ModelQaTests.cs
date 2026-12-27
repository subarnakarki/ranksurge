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
        // The soles alone, against the floor the game puts the model on. The check above takes the lowest point of
        // everything, so a hem or a staff tip below the feet hid Ines hovering 3% of her height. Measured
        // 2026-12-23: within 0.021 for the whole roster (agent-tools/measure_models.py).
        const float SoleBand = 0.025f;
        // Every hunter has an attack of their own since 2026-12-22 (tools/models/author_clips.py), all upright, so the
        // old 0.55-0.92 band for the shared crouching clip is gone. At 55% of the clip the roster reads 0.907-1.071 of
        // idle height, and the busiest tenth of the body is 0.086-0.38 of the hunter's height from where it stands in
        // idle. A collapsed pose fails the first; one that never leaves idle fails the second. SwingMin
        // compares moments of the attack with each other, so a clip frozen in a striking pose fails too: it reads 0, and
        // the least a hunter moves is Brigid's 0.044. It looks at the busiest 2%, because some attacks swing only an arm.
        const float AttackMin = 0.80f, AttackMax = 1.15f, AttackMove = 0.05f, SwingMin = 0.03f;
        // A standing foot bone sits at ankle height (~4-8% of span); Ines's folded shins held
        // hers at ~45%, and Pip's truncated mesh has no feet near the ground at all.
        const float FootBand = 0.15f;
        // Modeled-weapon tips were measured on the imported FBX when registered; a dissolved
        // weapon (Kofi's spear class) falls far short of its registered reach.
        const float TipBand = 0.10f;
        // The registered tip is a point of the weapon itself, so some vertex the weapon's bone carries sits on it.
        const float OnWeapon = 0.03f;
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
            public float AttackSpanFull, AttackTravel, AttackSwing;
            public float SoleMinY = float.MaxValue; // over the idle; MaxValue when no vertex belongs to a foot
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
                    ClipAt(MonsterModelSetup.Fbx(key), MonsterModels.SlotClip(key, SkillSlot.Basic)));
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
        static List<float> BakedHeights(GameObject go) => BakedPoints(go).Select(p => p.y).ToList();

        /// <summary>For each vertex, in BakedPoints order: does it belong mostly to a foot or toe bone?</summary>
        static List<bool> Soles(GameObject go)
        {
            var on = new List<bool>();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var foot = smr.bones.Select(b => b != null && (b.name.Contains("Foot") || b.name.Contains("Toe"))).ToArray();
                foreach (var w in smr.sharedMesh.boneWeights) on.Add(foot[w.boneIndex0]); // the heaviest comes first
            }
            return on;
        }

        static List<Vector3> BakedPoints(GameObject go)
        {
            var ys = new List<Vector3>();
            var mesh = new Mesh();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.BakeMesh(mesh);
                var verts = mesh.vertices;
                var m = smr.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++) ys.Add(m.MultiplyPoint3x4(verts[i]));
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
                var soles = Soles(go);
                List<Vector3> standing = null;
                foreach (var frac in new[] { 0f, 0.5f, 1f })
                {
                    idleClip.SampleAnimation(go, frac * idleClip.length);
                    HunterCloth.PoseNow(go);
                    var points = BakedPoints(go);
                    var ys = points.Select(p => p.y).ToList();
                    m.IdleMinY = Mathf.Min(m.IdleMinY, ys.Min());
                    for (int i = 0; i < ys.Count; i++) if (soles[i]) m.SoleMinY = Mathf.Min(m.SoleMinY, ys[i]);
                    if (frac == 0.5f)
                    {
                        standing = points;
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

                // The basic attack at 55% of its clip (the stance audit's sample), then how far the body gets from that
                // pose at other moments of the same clip, so a clip frozen in any pose reads as no swing.
                attackClip.SampleAnimation(go, 0.55f * attackClip.length);
                HunterCloth.PoseNow(go);
                var struck = BakedPoints(go);
                m.AttackSpanFull = struck.Max(p => p.y) - struck.Min(p => p.y);
                var travel = struck.Select((p, i) => Vector3.Distance(p, standing[i])).ToList();
                travel.Sort();
                m.AttackTravel = Percentile(travel, 0.90f) / m.BindHeight;
                foreach (var frac in new[] { 0f, 0.25f, 0.8f })
                {
                    attackClip.SampleAnimation(go, frac * attackClip.length);
                    HunterCloth.PoseNow(go);
                    var swing = BakedPoints(go).Select((p, i) => Vector3.Distance(p, struck[i])).ToList();
                    swing.Sort();
                    m.AttackSwing = Mathf.Max(m.AttackSwing, Percentile(swing, 0.98f) / m.BindHeight);
                }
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
                // Two Attack takes are a long pounce: the Canal Lurker spits from where he stands, and the Dockfang Hound
                // mauls with his short lunge (plans/2026-12-23-animation-camera-review.md, finding 2).
                Assert.AreEqual(key == "lurker" ? "Skill1" : key == "dockfang" ? "DoubleCombo" : "Attack", MotionName(states["Basic"]), key + " Basic");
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
        public void SolesStandOnTheGround()
        {
            var failures = new List<string>();
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                if (q.SoleMinY == float.MaxValue) { failures.Add(m + " has no vertex on a foot bone"); continue; }
                float off = ((q.SoleMinY - q.BindMinY) + HunterModels.GroundOffsetOf(m) * NativePerMetre) / q.BindHeight;
                if (Mathf.Abs(off) > SoleBand) failures.Add(m + " soles stand " + off.ToString("0.000") + " of its height off the ground");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void AttacksMoveTheBodyWithoutCollapsing()
        {
            var failures = new List<string>();
            foreach (var m in HunterModels.RigModels)
            {
                var q = NeedMeasure(HunterMeasures, m);
                float tall = q.AttackSpanFull / q.IdleSpanFull;
                if (tall < AttackMin || tall > AttackMax) failures.Add(m + " attack height ratio " + tall.ToString("0.000"));
                if (q.AttackTravel < AttackMove) failures.Add(m + " barely moves in its attack: " + q.AttackTravel.ToString("0.000") + " of its height");
                if (q.AttackSwing < SwingMin) failures.Add(m + " attack is frozen in one pose: " + q.AttackSwing.ToString("0.000") + " of its height");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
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
                    // Which stored axis is up differs by file: most packs are Z-up and Teo's remake is Y-up
                    // (plans/2026-12-15-gate-frame-fixes.md, plans/2026-12-23-model-tests-and-odette-stance.md), so it
                    // is read from the skeleton, as the stored axis running from the hips to the head.
                    var renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    int up = UpAxis(renderers);
                    float ground = float.MaxValue, top = float.MinValue;
                    foreach (var smr in renderers)
                        foreach (var v in smr.sharedMesh.vertices)
                        {
                            ground = Mathf.Min(ground, v[up]);
                            top = Mathf.Max(top, v[up]);
                        }
                    float height = top - ground;
                    float reach = 0f, nearest = float.MaxValue;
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
                            p[up] -= ground;
                            reach = Mathf.Max(reach, p.magnitude);
                            nearest = Mathf.Min(nearest, Vector3.Distance(p, StoredPoint(w.Tip * height, up)));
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
                        if (nearest > OnWeapon * height)
                            failures.Add(m + " registered tip is " + (nearest / height).ToString("0.000") + " of its height away from the weapon");
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>The stored axis (1 = Y, 2 = Z) that runs from the hips to the head in the bind pose.</summary>
        static int UpAxis(SkinnedMeshRenderer[] renderers)
        {
            foreach (var smr in renderers)
            {
                int hips = System.Array.FindIndex(smr.bones, b => b != null && b.name == "mixamorig:Hips");
                int head = System.Array.FindIndex(smr.bones, b => b != null && b.name == "mixamorig:Head");
                if (hips < 0 || head < 0) continue;
                var bind = smr.sharedMesh.bindposes; // mesh to bone, so the inverse's last column is the bone in the mesh
                Vector3 spine = bind[head].inverse.GetColumn(3) - bind[hips].inverse.GetColumn(3);
                return Mathf.Abs(spine.y) > Mathf.Abs(spine.z) ? 1 : 2;
            }
            return 2;
        }

        /// <summary>A (right, up, forward) point as the file stores it: forward is -Y in a Z-up file.</summary>
        static Vector3 StoredPoint(Vector3 p, int up) => up == 1 ? p : new Vector3(p.x, -p.z, p.y);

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
            ["ines-staff"] = 2.00f,          // split -1.56 / +2.00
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

        /// <summary>A weapon in a hand is a finger wide on the phone, yet some carried as many triangles as their
        /// hunter (up to 31,524). Thin a new one with agent-tools/lighten_prop.py. Eira's glaive (16,610) is the
        /// one left dense: its texture is cut in too many pieces to thin cleanly.</summary>
        [Test]
        public void WeaponPropsAreLightEnough()
        {
            var failures = new List<string>();
            foreach (var name in HunterModels.WeaponProps)
            {
                var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(name));
                if (prefab == null) continue; // reported by WeaponPropsMeasureAtTheirRegisteredReach
                long tris = 0;
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                    for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tris += f.sharedMesh.GetIndexCount(i) / 3;
                if (tris > (name == "eira-glaive" ? 17000 : 10000)) failures.Add(name + " has " + tris + " triangles");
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

        /// <summary>Every monster attack starts where the monster stands: within 0.3 m of its idle, on the ground plane.
        /// The shared DoubleCombo take used to start 2 to 4 m behind, so the body jumped back before it struck
        /// (plans/2026-12-23-animation-camera-review.md; fixed in the files by agent-tools/plant_attacks.py).</summary>
        [Test]
        public void MonsterAttacksStartWhereTheMonsterStands()
        {
            var failures = new List<string>();
            foreach (var key in MonsterModels.Keys)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>(MonsterModels.ResourcePath(key)));
                try
                {
                    var heights = BakedHeights(go);
                    float metres = MonsterModels.HeightFor(key) / (heights.Max() - heights.Min());
                    var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                    // The hips, by any name: the skeleton's topmost bone.
                    var hips = smr.bones.First(b => b != null && !smr.bones.Contains(b.parent));
                    Vector3 At(string clip)
                    {
                        ClipAt(MonsterModelSetup.Fbx(key), clip).SampleAnimation(go, 0f);
                        return hips.position;
                    }
                    var home = At("Idle");
                    foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                    {
                        var off = At(MonsterModels.SlotClip(key, slot)) - home;
                        off.y = 0;
                        if (off.magnitude * metres > 0.3f)
                            failures.Add(key + " " + slot + " starts " + (off.magnitude * metres).ToString("0.00") + " m from its idle");
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void MonstersStayGroundedAndArticulated()
        {
            var failures = new List<string>();
            foreach (var key in MonsterModels.Keys)
            {
                var q = NeedMeasure(MonsterMeasures, key);
                float drift = (q.IdleMinY - q.BindMinY) / q.BindHeight;
                if (Mathf.Abs(drift) > MonsterGroundBand)
                    failures.Add(key + " idle sinks/floats " + drift.ToString("0.000") + " of its height");
                float inflation = q.IdleSpanFull / q.BindHeight - 1f;
                if (Mathf.Abs(inflation) > MonsterSpanBand)
                    failures.Add(key + " idle span is " + (inflation + 1f).ToString("0.000") + "x its bind span");
                float dip = q.AttackSpanFull / q.IdleSpanFull;
                if (dip < 0.5f) failures.Add(key + " attack collapses to " + dip.ToString("0.000") + " of its idle height");
                // Against the taller of idle and stored stance: Dockfang crouches in idle and stands up to strike.
                float rise = q.AttackSpanFull / Mathf.Max(q.IdleSpanFull, q.BindHeight);
                if (rise > 1.1f) failures.Add(key + " attack stretches to " + rise.ToString("0.000") + " of its standing height");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
#endif
