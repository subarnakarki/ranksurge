using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Subtle spring sway for hair, skirt and cloth (and the chest on adult female hunters).
    ///
    /// The Meshy rig has no hair, cloth or chest bones, so the sway is done in the Ranksurge/Hunter
    /// shader instead: the import painted a vertex-colour mask on each model (red chest, green hair,
    /// blue skirt and loose cloth, see plans/2026-12-13-meshy-batch-1-import.md), and this script
    /// runs three damped springs driven by how fast the chest, head and hips bones move. The shader
    /// pushes each masked vertex by its spring's offset, so the regions lag behind running,
    /// attacks and hits and settle back. Offsets are small and capped.
    /// </summary>
    public sealed class HunterSway : MonoBehaviour
    {
        static readonly int ChestId = Shader.PropertyToID("_SwayChest");
        static readonly int HairId = Shader.PropertyToID("_SwayHair");
        static readonly int ClothId = Shader.PropertyToID("_SwayCloth");

        sealed class Spring
        {
            public Transform bone;
            public Vector3 lastPos, lastVel, offset, vel;
            public float stiffness, damping, inertia, max;
            bool _primed;

            public Vector3 Step(float dt)
            {
                if (bone == null || dt <= 0f) return offset;
                var p = bone.position;
                if (!_primed) { lastPos = p; _primed = true; return offset; }
                var v = (p - lastPos) / dt;
                var a = (v - lastVel) / dt;
                lastPos = p;
                lastVel = v;
                // The region is left behind by the bone's acceleration, then springs back.
                var force = -stiffness * offset - damping * vel - a * inertia;
                vel += force * dt;
                offset += vel * dt;
                if (offset.magnitude > max) { offset = offset.normalized * max; vel *= 0.5f; }
                return offset;
            }
        }

        Material _mat;
        Spring _chest, _hair, _cloth;
        public bool Chest;

        /// <summary>Sets up the springs. Height is the model's height in world units.</summary>
        public void Init(Material mat, Transform chestBone, Transform headBone, Transform hipsBone, float height, bool chest)
        {
            _mat = mat;
            Chest = chest;
            float h = Mathf.Max(0.1f, height);
            _chest = new Spring { bone = chestBone, stiffness = 160f, damping = 11f, inertia = 0.010f, max = 0.012f * h };
            _hair = new Spring { bone = headBone, stiffness = 55f, damping = 6f, inertia = 0.016f, max = 0.030f * h };
            _cloth = new Spring { bone = hipsBone, stiffness = 80f, damping = 8f, inertia = 0.014f, max = 0.028f * h };
        }

        void LateUpdate()
        {
            if (_mat == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            var c = Chest ? _chest.Step(dt) : Vector3.zero;
            _mat.SetVector(ChestId, c);
            _mat.SetVector(HairId, _hair.Step(dt));
            _mat.SetVector(ClothId, _cloth.Step(dt));
        }
    }
}
