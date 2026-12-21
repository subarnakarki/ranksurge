using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Fits the battle camera to the fighters actually on the field (plans/2026-12-21-universal-battle-layout.md,
    /// version 2): the tuned battle pose, slid sideways so the field sits evenly between the edges, and
    /// backed off a little (at most BattleLayout.MaxPullBack) only when a fighter's body would leave the
    /// frame or reach under the header. The boxes it gets are each fighter's core column
    /// (UnitView.CoreBounds), not its whole model box. No per-stage numbers.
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
        public static void Fit(Camera cam, Vector3 basePos, Vector3 baseLook, IList<Column> boxes, out Vector3 pos, out Vector3 look)
        {
            StartPose(basePos, baseLook, out var dir, out var dist);
            float d0 = (basePos - baseLook).magnitude;
            look = baseLook;
            pos = look + dir * dist;
            if (cam == null || boxes == null || boxes.Count == 0) return;
            var t = cam.transform;
            var savedPos = t.position; var savedRot = t.rotation;
            try
            {
                for (int iter = 0; iter < 12; iter++)
                {
                    pos = look + dir * dist;
                    var rot = Quaternion.LookRotation(-dir, Vector3.up);
                    t.SetPositionAndRotation(pos, rot);
                    if (!Union(cam, boxes, out float l, out float r, out float fb, out float top)) break;
                    var step = BattleLayout.FitStep(l, r, fb, top);
                    bool fits = step.scale <= 1.002f;
                    if ((fits || dist >= d0 * BattleLayout.MaxPullBack - 0.001f) && Mathf.Abs(step.dx) < 0.002f && Mathf.Abs(step.dy) < 0.002f) break;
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

        /// <summary>A fighter's body for framing: where its feet stand, its core radius and its height.</summary>
        public struct Column
        {
            public Vector3 feet; public float radius, height;
            public Column(Vector3 feet, float radius, float height) { this.feet = feet; this.radius = radius; this.height = height; }
        }

        /// <summary>
        /// Projects every fighter's column as the camera sees it: feet and head, each widened by the core
        /// radius along the camera's own right (a world-aligned box would be measured corner to corner on
        /// the 3/4 diagonal, 1.4x too wide). Out: the side-to-side extent, the lowest feet and the highest
        /// head. Points behind the camera are skipped.
        /// </summary>
        static bool Union(Camera cam, IList<Column> cols, out float l, out float r, out float feet, out float top)
        {
            l = feet = float.MaxValue; r = top = float.MinValue;
            bool any = false;
            var right = cam.transform.right; right.y = 0; right = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
            foreach (var c in cols)
            {
                var head = c.feet + Vector3.up * c.height;
                for (int i = 0; i < 4; i++)
                {
                    var p = (i < 2 ? c.feet : head) + right * (i % 2 == 0 ? -c.radius : c.radius);
                    var v = cam.WorldToViewportPoint(p);
                    if (v.z <= 0.01f) continue;
                    any = true;
                    l = Mathf.Min(l, v.x); r = Mathf.Max(r, v.x);
                    if (i < 2) feet = Mathf.Min(feet, v.y); else top = Mathf.Max(top, v.y);
                }
            }
            return any;
        }
    }
}
