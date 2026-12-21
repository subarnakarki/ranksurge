using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Fits the battle camera to the units actually on the field (plans/2026-12-21-universal-battle-layout.md):
    /// every unit's renderer bounds must sit inside the viewport safe box (BattleLayout), whatever the
    /// phone's shape or however wide the boss. The camera starts a little farther back and steeper than
    /// the old fixed pose, pulls back further only as far as the field needs, and slides so the field
    /// sits in the middle of the box. No per-stage numbers.
    /// </summary>
    public static class BattleFraming
    {
        /// <summary>The starting pose: the old battle pose pulled back BattleLayout.CameraPullBack along its
        /// line of sight and raised BattleLayout.CameraPitchLift degrees, around the same look point.</summary>
        public static void StartPose(Vector3 basePos, Vector3 baseLook, out Vector3 dir, out float dist)
        {
            var d = basePos - baseLook;
            float d0 = d.magnitude;
            d /= Mathf.Max(0.001f, d0);
            var flat = new Vector3(d.x, 0, d.z).normalized;
            float elev = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) + BattleLayout.CameraPitchLift * Mathf.Deg2Rad;
            dir = flat * Mathf.Cos(elev) + Vector3.up * Mathf.Sin(elev);
            dist = d0 * BattleLayout.CameraPullBack;
        }

        /// <summary>
        /// Solves the camera for the given unit boxes. Uses the camera's current field of view and
        /// aspect (set for the phone), moves it only while solving and puts it back. Returns the pose.
        /// </summary>
        public static void Fit(Camera cam, Vector3 basePos, Vector3 baseLook, IList<Bounds> boxes, out Vector3 pos, out Vector3 look)
        {
            StartPose(basePos, baseLook, out var dir, out var dist);
            float d0 = (basePos - baseLook).magnitude;
            look = baseLook;
            pos = look + dir * dist;
            if (cam == null || boxes == null || boxes.Count == 0) return;
            var t = cam.transform;
            var savedPos = t.position; var savedRot = t.rotation;
            var corners = new Vector3[8];
            try
            {
                for (int iter = 0; iter < 12; iter++)
                {
                    pos = look + dir * dist;
                    var rot = Quaternion.LookRotation(-dir, Vector3.up);
                    t.SetPositionAndRotation(pos, rot);
                    if (!Union(cam, boxes, corners, out float l, out float r, out float fb, out float ft, out float top)) break;
                    var step = BattleLayout.FitStep(l, r, fb, ft, top);
                    bool fits = step.scale <= 1.002f;
                    if (fits && Mathf.Abs(step.dx) < 0.002f && Mathf.Abs(step.dy) < 0.002f) break;
                    if (!fits) dist = Mathf.Min(dist * step.scale, d0 * BattleLayout.MaxPullBack);
                    // Slide the look point (and the camera with it) so the field's middle lands in the
                    // middle of the box: the frustum's size at the look distance turns viewport units
                    // into world units. Content moves opposite to the camera.
                    float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), w = h * cam.aspect;
                    look -= (rot * Vector3.right) * (step.dx * w) + (rot * Vector3.up) * (step.dy * h);
                }
                pos = look + dir * dist;
            }
            finally { t.SetPositionAndRotation(savedPos, savedRot); }
        }

        /// <summary>
        /// Projects every unit box: the side-to-side extent of all corners, the lowest and highest of the
        /// footprint corners (the box's bottom face, on the ground) and the highest corner of all.
        /// Corners behind the camera are skipped.
        /// </summary>
        static bool Union(Camera cam, IList<Bounds> boxes, Vector3[] c, out float l, out float r, out float fb, out float ft, out float top)
        {
            l = fb = float.MaxValue; r = ft = top = float.MinValue;
            bool any = false;
            foreach (var box in boxes)
            {
                var mn = box.min; var mx = box.max;
                c[0] = new Vector3(mn.x, mn.y, mn.z); c[1] = new Vector3(mx.x, mn.y, mn.z);
                c[2] = new Vector3(mn.x, mn.y, mx.z); c[3] = new Vector3(mx.x, mn.y, mx.z);
                c[4] = new Vector3(mn.x, mx.y, mn.z); c[5] = new Vector3(mx.x, mx.y, mn.z);
                c[6] = new Vector3(mn.x, mx.y, mx.z); c[7] = new Vector3(mx.x, mx.y, mx.z);
                for (int i = 0; i < 8; i++)
                {
                    var v = cam.WorldToViewportPoint(c[i]);
                    if (v.z <= 0.01f) continue;
                    any = true;
                    l = Mathf.Min(l, v.x); r = Mathf.Max(r, v.x); top = Mathf.Max(top, v.y);
                    if (i < 4) { fb = Mathf.Min(fb, v.y); ft = Mathf.Max(ft, v.y); }
                }
            }
            return any;
        }

        /// <summary>The viewport box of one unit box under the camera as it stands now.</summary>
        public static Rect Viewport(Camera cam, Bounds box)
        {
            var c = new Vector3[8];
            Union(cam, new[] { box }, c, out float l, out float r, out float fb, out float ft, out float t);
            return Rect.MinMaxRect(l, fb, r, t);
        }
    }
}
