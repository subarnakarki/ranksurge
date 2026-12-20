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
        public const float TeamArcDepth = 1.0f;
        /// <summary>Space between two hunters, on top of their own widths.</summary>
        public const float TeamGap = 0.45f;
        /// <summary>Height of a hunter model or card standing in the square. The Lantern Plaza is built in real
        /// metres (doors about 2.4 m), so the team stands at about a person's height, as in the renders.</summary>
        public const float TeamHeight = 1.9f;
        /// <summary>Width used for a hunter whose size can't be read.</summary>
        public const float FallbackWidth = 1.0f;

        // ---------- Camera ----------
        /// <summary>The point the camera orbits and looks at.</summary>
        public static readonly Vector3 Pivot = new Vector3(0, 2.0f, 9.5f);
        /// <summary>Distance to the pivot: close team shot, the opening shot, a wide shot. The opening shot
        /// matches Subarna's eye-level view of the Lantern Plaza: about 9 m south of the team, at the
        /// mouth of the market street, looking north at the Lantern House (plan 1.4, 2026-12-19).</summary>
        public const float CloseDistance = 5.5f, StartDistance = 11.5f, WideDistance = 22f;
        /// <summary>Downward tilt at the close and the wide distance; the opening tilt comes from here.</summary>
        public const float ClosePitch = 3f, WidePitch = 14f;
        /// <summary>How far the player can tilt the camera by dragging up or down (2026-12-15: the full
        /// 360° orbit — yaw is unbounded, and the pose distance is fitted to the square instead).</summary>
        public const float MinPitch = 2f, MaxPitch = 34f;
        /// <summary>Free room around the pivot before the camera would enter a building, in the Lantern
        /// Plaza: the Lantern House steps to the north, the notice board and the east houses, the standing
        /// stones and the stall houses to the west, and the south row at the mouth of the street.</summary>
        public const float NorthReach = 5.9f, EastReach = 4.5f, WestReach = 5.4f, SouthReach = 9f;
        /// <summary>The north corners are cut on the diagonal (x plus the distance north stays under these),
        /// for the Barracks' roof to the north east and the lantern strings to the Gatehouse in the north west.</summary>
        public const float NorthEastReach = 8f, NorthWestReach = 9.5f;
        /// <summary>The market street runs south from the square between two rows of houses: the camera
        /// may back down it while it stays within this half width of the street's middle.</summary>
        public const float StreetHalfWidth = 1.8f, StreetReach = 22f;
        public const float HFov = 58f;
        /// <summary>Seconds after the player lets go before the camera glides back to the team.</summary>
        public const float GlideDelay = 2.5f;
        /// <summary>Tap-a-hunter close-up: how far the camera sits from the hunter, the pinch range
        /// while focused, the gentle downward tilt, and the height on the hunter it frames (chest
        /// height of a TeamHeight hunter).</summary>
        public const float FocusDistance = 3.6f, FocusMin = 2.4f, FocusMax = 5.8f, FocusPitch = 8f, FocusHeight = 1.05f;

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

        /// <summary>
        /// The farthest the camera can sit from the pivot facing a given way without entering a
        /// building: a horizontal ray from the pivot along the camera's offset direction, measured
        /// against the square's free box, or down the market street while it stays in the street.
        /// </summary>
        public static float MaxDistanceAt(float yaw, float pitch)
        {
            float r = yaw * Mathf.Deg2Rad;
            float dx = -Mathf.Sin(r), dz = -Mathf.Cos(r); // pivot -> camera, horizontal
            float t = float.MaxValue;
            if (dx > 0.001f) t = Mathf.Min(t, EastReach / dx); else if (dx < -0.001f) t = Mathf.Min(t, WestReach / -dx);
            if (dz > 0.001f) t = Mathf.Min(t, NorthReach / dz); else if (dz < -0.001f) t = Mathf.Min(t, SouthReach / -dz);
            if (dz > 0.001f && dx > 0.001f) t = Mathf.Min(t, NorthEastReach / (dx + dz));
            if (dz > 0.001f && dx < -0.001f) t = Mathf.Min(t, NorthWestReach / (dz - dx));
            if (dz < -0.001f)
            {
                float street = StreetReach / -dz;
                if (Mathf.Abs(dx) > 0.001f) street = Mathf.Min(street, StreetHalfWidth / Mathf.Abs(dx));
                t = Mathf.Max(t, street);
            }
            return Mathf.Min(WideDistance, t / Mathf.Max(0.5f, Mathf.Cos(pitch * Mathf.Deg2Rad)));
        }

        /// <summary>Camera position and rotation for an orbit (yaw), tilt (pitch) and distance.
        /// The distance is fitted by MaxDistanceAt, so a full turn never enters a building.</summary>
        public static (Vector3 pos, Quaternion rot) CameraPose(float yaw, float pitch, float distance)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            return (Pivot - rot * Vector3.forward * Mathf.Min(distance, MaxDistanceAt(yaw, pitch)), rot);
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
