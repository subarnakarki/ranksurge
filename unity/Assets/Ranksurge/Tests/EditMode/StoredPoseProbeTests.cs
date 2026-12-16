// TEMPORARY diagnostic for plans/2026-12-15-stored-pose-normalization.md — NOT a gate.
// Dumps everything the model QA gate's bind quantities could be derived from, for haru and
// ezra, then fails on purpose so the dump lands in the CI job log (the NUnit failure message).
// Exists to answer one question: which FBX element does Unity derive the imported prefab's
// bone transforms from — the Model nodes' Lcl values (PR #153's assumption, falsified by CI),
// the BindPose element, or the first animation take's curves evaluated at t=0?
// Delete this file when the investigation closes; it must never merge.
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.EditorTools;
using Ranksurge.Game;
using UnityEditor;
using UnityEngine;

namespace Ranksurge.Tests
{
    public class StoredPoseProbeTests
    {
        [OneTimeSetUp]
        public void SetUp()
        {
            HunterModelSetup.Apply();
            MonsterModelSetup.Apply();
            WeaponPropSetup.Apply();
        }

        static string V(Vector3 v) => "(" + v.x.ToString("F4") + "," + v.y.ToString("F4") + "," + v.z.ToString("F4") + ")";
        static string Q(Quaternion q) => "(" + q.x.ToString("F4") + "," + q.y.ToString("F4") + "," + q.z.ToString("F4") + "," + q.w.ToString("F4") + ")";

        static void DumpHierarchy(StringBuilder sb, string tag, GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                sb.AppendLine(tag + " BONE " + t.name
                    + " lp=" + V(t.localPosition)
                    + " lq=" + Q(t.localRotation)
                    + " ls=" + V(t.localScale)
                    + " wp=" + V(t.position));
        }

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

        static void DumpQuantities(StringBuilder sb, string tag, GameObject go)
        {
            var ys = BakedHeights(go);
            ys.Sort();
            float min = ys[0], height = ys[ys.Count - 1] - ys[0];
            float span = Percentile(ys, 0.995f) - Percentile(ys, 0.005f);
            sb.AppendLine(tag + " QUANT min=" + min.ToString("F4")
                + " height=" + height.ToString("F4")
                + " spanPct=" + span.ToString("F4")
                + " frac=" + (span / height).ToString("F4"));
        }

        static AnimationClip ClipAt(string fbx, string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")
                    && HunterModelSetup.CleanName(clip.name) == name)
                    return clip;
            return null;
        }

        static void Probe(StringBuilder sb, string model)
        {
            var rig = HunterModels.RigOf(model);
            string idleName = rig.Idles.Length > 0 ? rig.Idles[0] : "Idle";
            string fbx = HunterModelSetup.RigFbx(model);
            sb.AppendLine("PROBE " + model + " gateIdle=" + idleName + " fbx=" + fbx);

            // 1. The raw imported FBX asset's hierarchy.
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            Assert.IsNotNull(asset, "no FBX asset for " + model);
            var ainst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            DumpHierarchy(sb, model + " ASSET", ainst);
            Object.DestroyImmediate(ainst);

            // 2. The generated rig prefab: hierarchy, bindposes, gate bind quantities.
            var prefab = Resources.Load<GameObject>("Models/Hunters/" + model);
            Assert.IsNotNull(prefab, "no generated prefab for " + model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            DumpHierarchy(sb, model + " PREFAB", go);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                sb.AppendLine(model + " SMR rootBone=" + (smr.rootBone != null ? smr.rootBone.name : "null")
                    + " bones=" + smr.bones.Length);
                var bindposes = smr.sharedMesh.bindposes;
                for (int i = 0; i < smr.bones.Length; i++)
                {
                    var bp = bindposes[i];
                    sb.AppendLine(model + " BINDPOSE " + (smr.bones[i] != null ? smr.bones[i].name : "null")
                        + " t=" + V(new Vector3(bp.m03, bp.m13, bp.m23))
                        + " c0=" + V(new Vector3(bp.m00, bp.m10, bp.m20))
                        + " c1=" + V(new Vector3(bp.m01, bp.m11, bp.m21)));
                }
            }
            DumpQuantities(sb, model + " BIND", go);
            Object.DestroyImmediate(go);

            // 3. Fresh instances sampled at t=0 of the first take (Attack) and of the gate's
            // idle: if the prefab's initial bone transforms equal one of these, that take's
            // curves are what Unity binds from.
            foreach (var clipName in new[] { "Attack", idleName })
            {
                var clip = ClipAt(fbx, clipName);
                Assert.IsNotNull(clip, model + " clip " + clipName + " missing");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                clip.SampleAnimation(inst, 0f);
                string tag = model + " " + clipName.ToUpperInvariant() + "0";
                DumpHierarchy(sb, tag, inst);
                DumpQuantities(sb, tag, inst);
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void ProbeHaru()
        {
            var sb = new StringBuilder();
            Probe(sb, "haru");
            Assert.Fail("PROBE DUMP haru\n" + sb);
        }

        [Test]
        public void ProbeEzra()
        {
            var sb = new StringBuilder();
            Probe(sb, "ezra");
            Assert.Fail("PROBE DUMP ezra\n" + sb);
        }
    }
}
#endif
