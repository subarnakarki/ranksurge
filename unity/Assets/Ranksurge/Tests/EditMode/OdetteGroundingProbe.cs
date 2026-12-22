// Needs the Unity engine and editor (Resources, model importers, animation sampling), so the
// plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ranksurge.EditorTools;
using Ranksurge.Game;
using UnityEditor;
using UnityEngine;

namespace Ranksurge.Tests
{
    /// <summary>
    /// The in-engine probe for Odette's grounding divergence
    /// (plans/2026-12-16-odette-grounding-probe.md, following the PR #162 diagnosis in
    /// plans/2026-12-16-blender-session-fixes.md). The shipped FBX is file-side clean —
    /// clusters == BindPose, weights clean, a validated Blender-side LBS evaluator never
    /// moves her Idle1 minimum off -0.0045 m — yet Unity's bake reads her Idle1 lowest
    /// vertex -9.4228 native below bind at every sampled frac: a fixed offset on a vertex
    /// subset inside Unity's evaluation. This probe names that subset inside the engine:
    /// per take it reports the lowest baked vertex (renderer, vertex index, height), its
    /// dominant bone and full weight set, its bind-pose height, and a CPU LBS
    /// re-evaluation of the same vertex from the live bone transforms and bindposes —
    /// the baked-vs-CPU delta separates "the baked data is offset" from "a bone pose is
    /// offset". The full table goes to the test output; the test asserts the gate's own
    /// residual math for odette (ModelQaTests.HuntersStandOnTheGround, band +-0.030 of
    /// height, not bent), so it fails with the table attached until the fix lands and
    /// then stands as the regression test.
    /// </summary>
    public class OdetteGroundingProbe
    {
        const string Id = "odette";
        // Same band as ModelQaTests.GroundBand — referenced, never widened.
        const float GroundBand = 0.030f;
        // A vert baked more than this far (native units) below the bind minimum counts
        // as part of the offset subset in the inventory below.
        const float SubsetDepth = 2.0f;

        GameObject _go;
        readonly List<SkinnedMeshRenderer> _smrs = new List<SkinnedMeshRenderer>();

        [OneTimeSetUp]
        public void Setup()
        {
            HunterModelSetup.Apply();
            var prefab = Resources.Load<GameObject>("Models/Hunters/" + Id);
            Assert.IsNotNull(prefab, Id + " prefab not generated");
            _go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            HunterCloth.Attach(_go, _go.transform); // the game hangs skirts and coats on their own bones
            _smrs.AddRange(_go.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            Assert.IsNotEmpty(_smrs, Id + " prefab has no SkinnedMeshRenderer");
        }

        [OneTimeTearDown]
        public void Teardown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        /// <summary>Baked vertex positions of one renderer, in instance space (the gate's frame).</summary>
        static Vector3[] BakeWorld(SkinnedMeshRenderer smr)
        {
            var mesh = new Mesh();
            smr.BakeMesh(mesh);
            var verts = mesh.vertices;
            var m = smr.localToWorldMatrix;
            var world = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) world[i] = m.MultiplyPoint3x4(verts[i]);
            Object.DestroyImmediate(mesh);
            return world;
        }

        static string BoneName(Transform[] bones, int idx) =>
            idx < 0 || idx >= bones.Length ? "idx" + idx + " OUT OF RANGE"
            : bones[idx] == null ? "idx" + idx + " NULL BONE"
            : bones[idx].name;

        static void AddWeight(StringBuilder sb, Mesh mesh, Transform[] bones, int idx, float w)
        {
            if (w <= 0f) return;
            sb.Append(" ").Append(BoneName(bones, idx)).Append("=").Append(w.ToString("0.000"));
        }

        static string WeightsOf(Mesh mesh, Transform[] bones, int vert)
        {
            var bw = mesh.boneWeights[vert];
            var sb = new StringBuilder();
            AddWeight(sb, mesh, bones, bw.boneIndex0, bw.weight0);
            AddWeight(sb, mesh, bones, bw.boneIndex1, bw.weight1);
            AddWeight(sb, mesh, bones, bw.boneIndex2, bw.weight2);
            AddWeight(sb, mesh, bones, bw.boneIndex3, bw.weight3);
            return sb.Length == 0 ? " (no weights)" : sb.ToString();
        }

        static int DominantBone(Mesh mesh, int vert)
        {
            var bw = mesh.boneWeights[vert];
            int idx = bw.boneIndex0; float best = bw.weight0;
            if (bw.weight1 > best) { best = bw.weight1; idx = bw.boneIndex1; }
            if (bw.weight2 > best) { best = bw.weight2; idx = bw.boneIndex2; }
            if (bw.weight3 > best) { best = bw.weight3; idx = bw.boneIndex3; }
            return idx;
        }

        /// <summary>CPU linear-blend skinning of one vertex from the live bone transforms.</summary>
        static Vector3 CpuSkin(Mesh mesh, Transform[] bones, int vert, out bool missingBone)
        {
            missingBone = false;
            var v = mesh.vertices[vert];
            var bw = mesh.boneWeights[vert];
            var sum = Vector3.zero;
            sum += Term(mesh, bones, v, bw.boneIndex0, bw.weight0, ref missingBone);
            sum += Term(mesh, bones, v, bw.boneIndex1, bw.weight1, ref missingBone);
            sum += Term(mesh, bones, v, bw.boneIndex2, bw.weight2, ref missingBone);
            sum += Term(mesh, bones, v, bw.boneIndex3, bw.weight3, ref missingBone);
            return sum;
        }

        static Vector3 Term(Mesh mesh, Transform[] bones, Vector3 v, int idx, float w, ref bool missingBone)
        {
            if (w <= 0f) return Vector3.zero;
            if (idx < 0 || idx >= bones.Length || bones[idx] == null || idx >= mesh.bindposes.Length)
            {
                missingBone = true;
                return Vector3.zero;
            }
            var mat = bones[idx].localToWorldMatrix * mesh.bindposes[idx];
            return w * mat.MultiplyPoint3x4(v);
        }

        sealed class LowVert
        {
            public int Renderer, Vert;
            public float Y;
        }

        List<LowVert> Lowest(Vector3[][] bakes, int count)
        {
            var all = new List<LowVert>();
            for (int ri = 0; ri < bakes.Length; ri++)
                for (int vi = 0; vi < bakes[ri].Length; vi++)
                    all.Add(new LowVert { Renderer = ri, Vert = vi, Y = bakes[ri][vi].y });
            all.Sort((a, b) => a.Y.CompareTo(b.Y));
            return all.Take(count).ToList();
        }

        [Test]
        public void OdetteGroundingProbeReport()
        {
            var r = new StringBuilder();
            r.AppendLine("=== ODETTE GROUNDING PROBE (in-engine, prefab instance space, native units) ===");

            // ---- Structural inventory ----------------------------------------------
            for (int ri = 0; ri < _smrs.Count; ri++)
            {
                var smr = _smrs[ri];
                var mesh = smr.sharedMesh;
                var bones = smr.bones;
                int nullBones = bones.Count(b => b == null);
                var dupes = bones.Where(b => b != null).GroupBy(b => b.name)
                    .Where(g => g.Count() > 1).Select(g => g.Key + " x" + g.Count()).ToList();
                int maxIdx = -1, zeroSum = 0;
                foreach (var bw in mesh.boneWeights)
                {
                    maxIdx = Mathf.Max(maxIdx, bw.boneIndex0, bw.boneIndex1, bw.boneIndex2, bw.boneIndex3);
                    if (bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3 <= 0f) zeroSum++;
                }
                r.AppendLine("renderer[" + ri + "] '" + smr.name + "': verts=" + mesh.vertexCount
                    + " bindposes=" + mesh.bindposes.Length + " bones=" + bones.Length
                    + " nullBones=" + nullBones + " blendShapes=" + mesh.blendShapeCount
                    + " maxWeightBoneIdx=" + maxIdx + " zeroWeightVerts=" + zeroSum
                    + " rootBone=" + (smr.rootBone != null ? smr.rootBone.name : "null"));
                if (dupes.Count > 0) r.AppendLine("  duplicate bone names: " + string.Join(", ", dupes));
            }

            // ---- Bind (stored pose, fresh instance — the gate's BindMinY) ----------
            var bindBakes = _smrs.Select(BakeWorld).ToArray();
            float bindMin = bindBakes.SelectMany(b => b).Min(v => v.y);
            float bindMax = bindBakes.SelectMany(b => b).Max(v => v.y);
            float bindHeight = bindMax - bindMin;
            var bindLow = Lowest(bindBakes, 1)[0];
            r.AppendLine("bind: minY=" + bindMin.ToString("0.0000") + " height=" + bindHeight.ToString("0.0000")
                + " lowest vert = renderer " + bindLow.Renderer + " vert " + bindLow.Vert
                + " weights:" + WeightsOf(_smrs[bindLow.Renderer].sharedMesh, _smrs[bindLow.Renderer].bones, bindLow.Vert));

            // ---- Per-take sampling ---------------------------------------------------
            string fbx = HunterModelSetup.RigFbx(Id);
            var clips = new List<AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips.Add(clip);
            clips.Sort((a, b) => string.CompareOrdinal(HunterModelSetup.CleanName(a.name), HunterModelSetup.CleanName(b.name)));
            string idleName = HunterModels.RigOf(Id).Idles[0];
            var fracs = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
            float idleMinGate = float.MaxValue;

            foreach (var clip in clips)
            {
                string take = HunterModelSetup.CleanName(clip.name);
                float takeMin = float.MaxValue;
                LowVert takeLow = null;
                Vector3[][] takeBakes = null;
                foreach (var frac in fracs)
                {
                    clip.SampleAnimation(_go, frac * clip.length);
                    HunterCloth.PoseNow(_go);
                    var bakes = _smrs.Select(BakeWorld).ToArray();
                    var low = Lowest(bakes, 1)[0];
                    if (low.Y < takeMin) { takeMin = low.Y; takeLow = low; takeBakes = bakes; }
                    if (take == idleName && (frac == 0f || frac == 0.5f || frac == 1f))
                        idleMinGate = Mathf.Min(idleMinGate, low.Y);
                }
                var lowMesh = _smrs[takeLow.Renderer].sharedMesh;
                var lowBones = _smrs[takeLow.Renderer].bones;
                int subset = 0;
                foreach (var bake in takeBakes) subset += bake.Count(v => v.y < bindMin - SubsetDepth);
                r.AppendLine("take " + take + ": minY=" + takeMin.ToString("0.0000")
                    + " (bind-relative " + (takeMin - bindMin).ToString("0.0000") + ")"
                    + " lowest = renderer " + takeLow.Renderer + " vert " + takeLow.Vert
                    + " dominant=" + BoneName(lowBones, DominantBone(lowMesh, takeLow.Vert))
                    + " subsetVertsBelowBind-" + SubsetDepth.ToString("0") + "=" + subset);

                if (take != idleName) continue;

                // ---- Idle deep-dive: lowest verts at the gate's fracs, with CPU check.
                foreach (var frac in new[] { 0f, 0.5f, 1f })
                {
                    clip.SampleAnimation(_go, frac * clip.length);
                    HunterCloth.PoseNow(_go);
                    var bakes = _smrs.Select(BakeWorld).ToArray();
                    r.AppendLine(" idle frac " + frac.ToString("0.00") + " lowest 6:");
                    foreach (var lv in Lowest(bakes, 6))
                    {
                        var mesh = _smrs[lv.Renderer].sharedMesh;
                        var bones = _smrs[lv.Renderer].bones;
                        var cpu = CpuSkin(mesh, bones, lv.Vert, out bool missing);
                        r.AppendLine("   vert " + lv.Vert + " bakedY=" + lv.Y.ToString("0.0000")
                            + " bindY=" + bindBakes[lv.Renderer][lv.Vert].y.ToString("0.0000")
                            + " cpuY=" + cpu.y.ToString("0.0000")
                            + " baked-cpu=" + (lv.Y - cpu.y).ToString("0.0000")
                            + (missing ? " MISSING-BONE" : "")
                            + " weights:" + WeightsOf(mesh, bones, lv.Vert));
                    }
                }

                // ---- Offset subset inventory at idle mid-clip.
                clip.SampleAnimation(_go, 0.5f * clip.length);
                HunterCloth.PoseNow(_go);
                var midBakes = _smrs.Select(BakeWorld).ToArray();
                var groups = new Dictionary<string, List<float>>();
                int subsetTotal = 0;
                for (int ri = 0; ri < midBakes.Length; ri++)
                {
                    var mesh = _smrs[ri].sharedMesh;
                    var bones = _smrs[ri].bones;
                    for (int vi = 0; vi < midBakes[ri].Length; vi++)
                    {
                        if (midBakes[ri][vi].y >= bindMin - SubsetDepth) continue;
                        subsetTotal++;
                        string key = "renderer " + ri + " / " + BoneName(bones, DominantBone(mesh, vi));
                        var cpu = CpuSkin(mesh, bones, vi, out bool _);
                        if (!groups.TryGetValue(key, out var deltas)) groups[key] = deltas = new List<float>();
                        deltas.Add(midBakes[ri][vi].y - cpu.y);
                    }
                }
                r.AppendLine(" idle frac 0.50 offset subset (baked < bindMin - " + SubsetDepth.ToString("0") + "): "
                    + subsetTotal + " verts");
                foreach (var kv in groups.OrderByDescending(kv => kv.Value.Count))
                    r.AppendLine("   " + kv.Key + ": " + kv.Value.Count + " verts, baked-cpu delta min "
                        + kv.Value.Min().ToString("0.0000") + " max " + kv.Value.Max().ToString("0.0000"));
            }

            // ---- Gate math ------------------------------------------------------------
            // This probe measures in the native frame; GroundOffsetOf is runtime metres
            // since 2026-12-17, so convert x100 (the packs' node scale) before adding.
            // See plans/2026-12-17-ground-offset-units-fix.md.
            float offset = HunterModels.GroundOffsetOf(Id) * 100f;
            float residual = ((idleMinGate - bindMin) + offset) / bindHeight;
            r.AppendLine("gate math: idleMinY(gate fracs)=" + idleMinGate.ToString("0.0000")
                + " bindMinY=" + bindMin.ToString("0.0000") + " bindHeight=" + bindHeight.ToString("0.0000")
                + " groundOffset=" + offset.ToString("0.00")
                + " residual=" + residual.ToString("0.0000") + " band=+-" + GroundBand.ToString("0.000"));

            string report = r.ToString();
            TestContext.Out.WriteLine(report);
            Debug.Log(report);
            Assert.That(residual, Is.InRange(-GroundBand, GroundBand),
                "odette idle feet sit " + residual.ToString("0.000") + " of her height off the ground\n" + report);
        }

        /// <summary>
        /// Context probe for the failure the odette fix unmasked: with odette's assert no
        /// longer aborting HuntersStandOnTheGround's loop, the gate reached silas and read
        /// +0.073 (run 49965230245) — a pre-existing condition on main that odette's
        /// earlier-in-the-table failure had hidden (run 49963552607 aborted at odette).
        /// Nothing in this branch's odette fix touches his assets. It prints his
        /// bind/idle lowest verts with weights and CPU cross-checks (the record the
        /// measured GroundOffsets entry for him stands on, plans/2026-12-16-odette-
        /// grounding-probe.md) and asserts his residual on the same terms as the
        /// odette probe above.
        /// </summary>
        [Test]
        public void SilasGroundingContext()
        {
            const string id = "silas";
            var prefab = Resources.Load<GameObject>("Models/Hunters/" + id);
            Assert.IsNotNull(prefab, id + " prefab not generated");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            HunterCloth.Attach(go, go.transform); // the game hangs skirts and coats on their own bones
            try
            {
                var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var r = new StringBuilder();
                r.AppendLine("=== SILAS GROUNDING CONTEXT (in-engine, prefab instance space, native units) ===");
                var bindBakes = smrs.Select(BakeWorld).ToArray();
                float bindMin = bindBakes.SelectMany(b => b).Min(v => v.y);
                float bindMax = bindBakes.SelectMany(b => b).Max(v => v.y);
                float bindHeight = bindMax - bindMin;
                var bindLow = Lowest(bindBakes, 1)[0];
                var bindMesh = smrs[bindLow.Renderer].sharedMesh;
                var bindBones = smrs[bindLow.Renderer].bones;
                var bindPos = bindMesh.vertices[bindLow.Vert];
                r.AppendLine("bind: minY=" + bindMin.ToString("0.0000") + " height=" + bindHeight.ToString("0.0000")
                    + " lowest vert = renderer " + bindLow.Renderer + " vert " + bindLow.Vert
                    + " meshPos=(" + bindPos.x.ToString("0.000") + ", " + bindPos.y.ToString("0.000") + ", " + bindPos.z.ToString("0.000") + ")"
                    + " weights:" + WeightsOf(bindMesh, bindBones, bindLow.Vert));

                string fbx = HunterModelSetup.RigFbx(id);
                AnimationClip idleClip = null;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")
                        && HunterModelSetup.CleanName(clip.name) == HunterModels.RigOf(id).Idles[0])
                        idleClip = clip;
                Assert.IsNotNull(idleClip, id + " idle clip missing");
                float idleMin = float.MaxValue;
                foreach (var frac in new[] { 0f, 0.5f, 1f })
                {
                    idleClip.SampleAnimation(go, frac * idleClip.length);
                    HunterCloth.PoseNow(go);
                    var bakes = smrs.Select(BakeWorld).ToArray();
                    var low = Lowest(bakes, 1)[0];
                    idleMin = Mathf.Min(idleMin, low.Y);
                    var mesh = smrs[low.Renderer].sharedMesh;
                    var bones = smrs[low.Renderer].bones;
                    var cpu = CpuSkin(mesh, bones, low.Vert, out bool missing);
                    r.AppendLine(" idle frac " + frac.ToString("0.00") + ": minY=" + low.Y.ToString("0.0000")
                        + " vert " + low.Vert + " cpuY=" + cpu.y.ToString("0.0000")
                        + " baked-cpu=" + (low.Y - cpu.y).ToString("0.0000") + (missing ? " MISSING-BONE" : "")
                        + " weights:" + WeightsOf(mesh, bones, low.Vert));
                }
                float offset = HunterModels.GroundOffsetOf(id) * 100f; // native frame; see the odette gate math above
                float residual = ((idleMin - bindMin) + offset) / bindHeight;
                r.AppendLine("gate math: idleMinY=" + idleMin.ToString("0.0000") + " bindMinY=" + bindMin.ToString("0.0000")
                    + " bindHeight=" + bindHeight.ToString("0.0000") + " groundOffset=" + offset.ToString("0.00")
                    + " residual=" + residual.ToString("0.0000")
                    + " measuredOffsetToZero=" + (-(idleMin - bindMin)).ToString("0.0000"));
                string report = r.ToString();
                TestContext.Out.WriteLine(report);
                Debug.Log(report);
                Assert.That(residual, Is.InRange(-GroundBand, GroundBand),
                    "silas idle feet sit " + residual.ToString("0.000") + " of his height off the ground\n" + report);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
