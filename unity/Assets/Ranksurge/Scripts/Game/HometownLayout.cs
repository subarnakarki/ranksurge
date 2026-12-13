using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Where Hero Square puts the team and the camera, in one place. The hometown art and the hunter
    /// models are swapped by changing this table and the scene builder, never the home screen code:
    /// team spacing comes from each model's own size, and pins follow the scene's named spots.
    /// </summary>
    public static class HometownLayout
    {
        // ---------- Team ----------
        /// <summary>Middle of the team arc on the ground, in front of the hall.</summary>
        public static readonly Vector3 TeamCenter = new Vector3(0, 0, 7.2f);
        /// <summary>How far the ends of the arc curve back toward the hall.</summary>
        public const float TeamArcDepth = 1.6f;
        /// <summary>Space between two hunters, on top of their own widths.</summary>
        public const float TeamGap = 0.7f;
        /// <summary>Height of a hunter model or card standing in the square.</summary>
        public const float TeamHeight = 3.0f;
        /// <summary>Width used for a hunter whose size can't be read.</summary>
        public const float FallbackWidth = 1.6f;

        // ---------- Camera ----------
        /// <summary>The point the camera orbits and looks at.</summary>
        public static readonly Vector3 Pivot = new Vector3(0, 3.2f, 9.5f);
        /// <summary>Distance to the pivot: close team shot, the opening shot, a wide street shot.</summary>
        public const float CloseDistance = 10f, StartDistance = 20f, WideDistance = 28f;
        /// <summary>Downward tilt at the close and the wide distance.</summary>
        public const float ClosePitch = 3f, WidePitch = 14f;
        /// <summary>How far the player can swing the camera each way, close and wide (wide is tighter so the houses stay off the lens).</summary>
        public const float MaxYawClose = 40f, MaxYawWide = 28f;
        public const float HFov = 58f;
        /// <summary>Seconds after the player lets go before the camera glides back to the team.</summary>
        public const float GlideDelay = 2.5f;

        /// <summary>The icon on each building's pin, by the scene's spot key.</summary>
        public static string PinIcon(string spot) => spot switch
        {
            "gate" => "sys-breach",
            "summon" => "sys-summon",
            "barracks" => "sys-team",
            "board" => "nav-missions",
            "arena" => "sys-arena",
            "house" => "sys-expeditions",
            _ => "sys-guild",
        };

        public static float Zoom01(float distance) => Mathf.InverseLerp(CloseDistance, WideDistance, distance);
        public static float PitchAt(float distance) => Mathf.Lerp(ClosePitch, WidePitch, Zoom01(distance));
        public static float MaxYawAt(float distance) => Mathf.Lerp(MaxYawClose, MaxYawWide, Zoom01(distance));

        /// <summary>Camera position and rotation for a swing (yaw) and distance.</summary>
        public static (Vector3 pos, Quaternion rot) CameraPose(float yaw, float distance)
        {
            var rot = Quaternion.Euler(PitchAt(distance), yaw, 0);
            return (Pivot - rot * Vector3.forward * distance, rot);
        }

        /// <summary>
        /// Ground spots for the team along a shallow arc, from each hunter's width. Index 0 (the leader)
        /// stands in the middle; the others fill out to both sides.
        /// </summary>
        public static Vector3[] TeamSpots(float[] widths)
        {
            int n = widths.Length;
            var order = SlotOrder(n);
            float total = 0;
            for (int i = 0; i < n; i++) total += widths[i] + (i > 0 ? TeamGap : 0);
            var spots = new Vector3[n];
            float half = Mathf.Max(0.01f, total * 0.5f), x = -total * 0.5f;
            foreach (int i in order)
            {
                float cx = x + widths[i] * 0.5f;
                float k = cx / half;
                spots[i] = TeamCenter + new Vector3(cx, 0, TeamArcDepth * k * k);
                x += widths[i] + TeamGap;
            }
            return spots;
        }

        /// <summary>Left to right, which team index stands where, with the leader in the middle.</summary>
        static int[] SlotOrder(int n) => n switch
        {
            1 => new[] { 0 },
            2 => new[] { 0, 1 },
            3 => new[] { 1, 0, 2 },
            _ => new[] { 2, 0, 1, 3 },
        };
    }
}
