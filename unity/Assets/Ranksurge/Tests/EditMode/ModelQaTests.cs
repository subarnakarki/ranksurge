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
        // Kai's blades are registered with the tip at +1.55 from the grip (Hunter3D.BuildKaiWeapon).
        const float BladeReach = 1.55f, BladeBand = 0.10f;
        // Kai's own rank blades were re-authored to the reference proportions on 2026-12-15
        // (plans/2026-12-15-kai-battle-weapon.md): registered tip +0.92 from the grip. The
        // roster-wide BladeReach above still covers the other hunters' props.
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
                foreach (var name in new[] { "Idle" }.Concat(OneShotStates).Concat(MonsterModels.Idles))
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
                // Unit-free (see GroundBand): the offset is added first, in native units,
                // exactly as Hunter3D adds it, then the whole residual is divided by the
                // bind height so the band means the same thing at any import scale.
                float residual = ((q.IdleMinY - q.BindMinY) + HunterModels.GroundOffsetOf(m)) / q.BindHeight;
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
            foreach (var m in HunterModels.RigModels)
            {
                if (!HunterModels.TryModeledWeapon(m, out var w)) continue;
                var prefab = Resources.Load<GameObject>("Models/Hunters/" + m);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                try
                {
                    // The registered tip lives in the model's authored frame (HunterModels: the
                    // tip "at bind pose in the model's own frame ... as a fraction of the model's
                    // height"; Hunter3D.BuildModeledWeaponTip places the socket from the fraction
                    // x the model's height), so the reach is measured in that same frame: the
                    // shared mesh's raw vertices, with that frame's own floor and height. An
                    // earlier version mixed frames — raw verts pushed through the renderer's
                    // world matrix (which carries the prefab's x100 node scales) against a
                    // floor and height taken from the baked instance — and read Anselm's censer
                    // at 3.059 against a registered 121.650, where the authored-frame reach is
                    // 1.382 against a registered 1.340 (diff 0.042, inside tolerance).
                    float reach = 0f, height = 0f;
                    foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        int boneIndex = -1;
                        for (int i = 0; i < smr.bones.Length; i++)
                            if (smr.bones[i] != null && smr.bones[i].name == w.Bone) boneIndex = i;
                        if (boneIndex < 0) continue;
                        var weights = smr.sharedMesh.boneWeights;
                        var verts = smr.sharedMesh.vertices;
                        float groundY = float.MaxValue, topY = float.MinValue;
                        foreach (var v in verts)
                        {
                            groundY = Mathf.Min(groundY, v.y);
                            topY = Mathf.Max(topY, v.y);
                        }
                        height = topY - groundY;
                        for (int i = 0; i < weights.Length; i++)
                        {
                            var bw = weights[i];
                            bool carries = (bw.boneIndex0 == boneIndex && bw.weight0 >= 0.5f)
                                || (bw.boneIndex1 == boneIndex && bw.weight1 >= 0.5f)
                                || (bw.boneIndex2 == boneIndex && bw.weight2 >= 0.5f)
                                || (bw.boneIndex3 == boneIndex && bw.weight3 >= 0.5f);
                            if (!carries) continue;
                            var p = verts[i];
                            reach = Mathf.Max(reach, new Vector3(p.x, p.y - groundY, p.z).magnitude);
                        }
                    }
                    Assert.Greater(reach, 0f, m + " weapon bone " + w.Bone + " carries no vertices");
                    float registered = w.Tip.magnitude * height;
                    Assert.That(Mathf.Abs(reach - registered), Is.LessThanOrEqualTo(TipBand * height),
                        m + " weapon reaches " + reach.ToString("0.000") + ", registered " + registered.ToString("0.000"));
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void WeaponPropsMeasureAtTheirRegisteredReach()
        {
            foreach (var name in HunterModels.WeaponProps)
            {
                var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(name));
                Assert.IsNotNull(prefab, name + " prefab not generated");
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
                    if (name == "kai-chain-link")
                    {
                        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        Assert.That(size, Is.InRange(0.05f, 0.30f), name + " measures " + size.ToString("0.000"));
                    }
                    else if (name.StartsWith("kai-blade-"))
                    {
                        Assert.That(bounds.max.y, Is.InRange(KaiBladeReach * (1f - BladeBand), KaiBladeReach * (1f + BladeBand)),
                            name + " tip at " + bounds.max.y.ToString("0.000") + ", registered " + KaiBladeReach);
                        Assert.GreaterOrEqual(bounds.min.y, -0.65f, name + " pommel hangs at " + bounds.min.y.ToString("0.000"));
                    }
                    else
                    {
                        // Bounds of the instance already carry the prefab root's unit compensation:
                        // this is the 1 cm dagger test (PR #133 measured 0.0155 before the fix).
                        Assert.That(bounds.max.y, Is.InRange(BladeReach * (1f - BladeBand), BladeReach * (1f + BladeBand)),
                            name + " tip at " + bounds.max.y.ToString("0.000") + ", registered " + BladeReach);
                        Assert.GreaterOrEqual(bounds.min.y, -0.65f, name + " pommel hangs at " + bounds.min.y.ToString("0.000"));
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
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
