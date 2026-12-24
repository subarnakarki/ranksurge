using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// Where a map pin's name goes: beside the pin, on the side with more room, moved up or down a little when it would
    /// cover another pin or name. Pins sit where the paintings put them, so this is worked out for each screen shape.
    /// </summary>
    public static class MapLabels
    {
        public const float Height = 108, Gap = 12, Edge = 24;
        static readonly float[] Shifts = { 0, -30, 30, -60, 60 };

        public struct Box
        {
            public float left, bottom, right, top;
            public Box(float l, float b, float r, float t) { left = l; bottom = b; right = r; top = t; }
            public float Shared(Box o) => Math.Max(0, Math.Min(right, o.right) - Math.Max(left, o.left)) * Math.Max(0, Math.Min(top, o.top) - Math.Max(bottom, o.bottom));
        }

        public static Box Pin(float x, float y, float size) => new Box(x - size / 2, y - size / 2, x + size / 2, y + size / 2);

        /// <summary>One box per pin, in the same units as the pins (y goes up). <paramref name="low"/> and <paramref name="high"/> are the lines the bars leave free.</summary>
        public static List<Box> Place(IList<(float x, float y)> pins, IList<float> sizes, IList<float> widths, float screen, float low = float.NegativeInfinity, float high = float.PositiveInfinity)
        {
            var solid = pins.Select((p, i) => Pin(p.x, p.y, sizes[i])).ToList();
            var got = new List<Box>();
            for (int i = 0; i < pins.Count; i++)
            {
                var (x, y) = pins[i];
                Box best = default; float least = float.MaxValue;
                int inward = x > screen / 2 ? -1 : 1;
                foreach (float shift in Shifts)
                    foreach (int side in new[] { inward, -inward })
                    {
                        float near = x + side * (sizes[i] / 2 + Gap), far = near + side * widths[i];
                        var b = new Box(Math.Min(near, far), y + shift - Height / 2, Math.Max(near, far), y + shift + Height / 2);
                        float bad = got.Sum(o => o.Shared(b)) + solid.Where((_, j) => j != i).Sum(o => o.Shared(b))
                            + (Math.Max(0, Edge - b.left) + Math.Max(0, b.right - (screen - Edge))) * Height
                            + (Math.Max(0, low - b.bottom) + Math.Max(0, b.top - high)) * widths[i];
                        if (bad < least - 1) { least = bad; best = b; }
                    }
                got.Add(best);
            }
            return got;
        }
    }
}
