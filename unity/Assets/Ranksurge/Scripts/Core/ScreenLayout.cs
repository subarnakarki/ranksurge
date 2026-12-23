using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    /// <summary>
    /// Plain screen-layout maths with no engine types, so dotnet can test it: keeping floating labels
    /// clear of fixed buttons and of each other, and finding the clearest band for a dialogue box.
    /// Coordinates are reference pixels; boxes are given by their centre and full size.
    /// </summary>
    public static class ScreenLayout
    {
        public struct Box
        {
            public float x, y, w, h;
            public Box(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; }
            public float Left => x - w * 0.5f;
            public float Right => x + w * 0.5f;
            public float Bottom => y - h * 0.5f;
            public float Top => y + h * 0.5f;

            public bool Overlaps(Box o, float gap = 0) =>
                Left < o.Right + gap && o.Left < Right + gap && Bottom < o.Top + gap && o.Bottom < Top + gap;
        }

        /// <summary>
        /// How much of the screen's own sharpness the 3D view is drawn at: full up to 1080 pixels across the short
        /// side, less above it, so a 1440 pixel phone draws no more than a 1080 one. Text and buttons stay native.
        /// </summary>
        public static float RenderScale(int width, int height)
        {
            int side = Math.Min(width, height);
            return side <= MaxRenderWidth ? 1f : Math.Max(0.5f, MaxRenderWidth / (float)side);
        }
        public const int MaxRenderWidth = 1080;

        /// <summary>
        /// Moves floating labels so none sits under a fixed control and none covers another.
        /// A label that overlaps a fixed box is pushed out sideways to the box's open side (the side
        /// with more room inside <paramref name="bounds"/>); overlapping labels are pushed apart along
        /// the shorter overlap, half each. Everything stays inside <paramref name="bounds"/>.
        /// Deterministic, so labels do not jitter while the camera moves. Pass the last result as
        /// <paramref name="into"/> to write into it again instead of making a new array every frame.
        /// </summary>
        public static Box[] Declutter(IList<Box> labels, IList<Box> fixedBoxes, Box bounds, float gap = 8, int passes = 16, Box[] into = null)
        {
            var o = into != null && into.Length == labels.Count ? into : new Box[labels.Count];
            for (int i = 0; i < o.Length; i++) o[i] = labels[i];
            for (int pass = 0; pass < passes; pass++)
            {
                bool moved = false;
                for (int i = 0; i < o.Length; i++)
                    for (int j = i + 1; j < o.Length; j++)
                    {
                        if (!o[i].Overlaps(o[j])) continue;
                        float ox = Math.Min(o[i].Right, o[j].Right) - Math.Max(o[i].Left, o[j].Left);
                        float oy = Math.Min(o[i].Top, o[j].Top) - Math.Max(o[i].Bottom, o[j].Bottom);
                        // Ties (labels on the same point) split by index, so the result is stable.
                        if (oy <= ox)
                        {
                            float s = (oy + gap) * 0.5f, dir = o[i].y > o[j].y || (o[i].y == o[j].y && i < j) ? 1 : -1;
                            o[i].y += s * dir; o[j].y -= s * dir;
                        }
                        else
                        {
                            float s = (ox + gap) * 0.5f, dir = o[i].x > o[j].x || (o[i].x == o[j].x && i > j) ? 1 : -1;
                            o[i].x += s * dir; o[j].x -= s * dir;
                        }
                        moved = true;
                    }
                // Fixed boxes win: they cannot move, so a label always leaves them, after the pair pushes.
                for (int i = 0; i < o.Length; i++)
                {
                    foreach (var f in fixedBoxes)
                    {
                        if (!o[i].Overlaps(f, gap)) continue;
                        float roomLeft = f.Left - bounds.Left, roomRight = bounds.Right - f.Right;
                        o[i].x = roomLeft >= roomRight ? f.Left - gap - o[i].w * 0.5f : f.Right + gap + o[i].w * 0.5f;
                        moved = true;
                    }
                    // A clamp that moves a label can push it onto another, so it counts as a move too.
                    var c = Clamp(o[i], bounds);
                    if (c.x != o[i].x || c.y != o[i].y) moved = true;
                    o[i] = c;
                }
                if (!moved) break;
            }
            return o;
        }

        /// <summary>
        /// Keeps overhead plates from stacking (plans/2026-12-21-universal-battle-layout.md): plates that
        /// overlap are pushed apart up and down only, never sideways, so each stays over its own unit.
        /// The plate whose anchor sits higher goes up, the other down, half each; ties go by index.
        /// Every plate is then clamped inside <paramref name="bounds"/> (between the header and the
        /// skill tray). Deterministic, so plates don't jitter from frame to frame. Pass the last result as
        /// <paramref name="into"/> to write into it again.
        /// </summary>
        public static Box[] SeparateVertical(IList<Box> plates, Box bounds, float gap = 6, int passes = 24, Box[] into = null)
        {
            var o = into != null && into.Length == plates.Count ? into : new Box[plates.Count];
            for (int i = 0; i < o.Length; i++) o[i] = Clamp(plates[i], bounds);
            for (int pass = 0; pass < passes; pass++)
            {
                bool moved = false;
                for (int i = 0; i < o.Length; i++)
                    for (int j = i + 1; j < o.Length; j++)
                    {
                        // Side by side with daylight between them: nothing to do.
                        if (o[i].Left >= o[j].Right || o[j].Left >= o[i].Right) continue;
                        float over = Math.Min(o[i].Top, o[j].Top) - Math.Max(o[i].Bottom, o[j].Bottom) + gap;
                        if (over <= 0.01f) continue;
                        bool iUp = plates[i].y > plates[j].y || (plates[i].y == plates[j].y && i < j);
                        float s = over * 0.5f;
                        o[i].y += iUp ? s : -s;
                        o[j].y += iUp ? -s : s;
                        moved = true;
                    }
                for (int i = 0; i < o.Length; i++)
                {
                    var c = Clamp(o[i], bounds);
                    if (c.y != o[i].y || c.x != o[i].x) moved = true;
                    o[i] = c;
                }
                if (!moved) break;
            }
            return o;
        }

        static Box Clamp(Box b, Box bounds)
        {
            b.x = Math.Max(bounds.Left + b.w * 0.5f, Math.Min(bounds.Right - b.w * 0.5f, b.x));
            b.y = Math.Max(bounds.Bottom + b.h * 0.5f, Math.Min(bounds.Top - b.h * 0.5f, b.y));
            return b;
        }

        /// <summary>A vertical stretch of the screen to keep clear, and how much covering it costs.</summary>
        public struct Band
        {
            public float lo, hi, weight;
            public Band(float lo, float hi, float weight = 1) { this.lo = lo; this.hi = hi; this.weight = weight; }
        }

        /// <summary>
        /// Where to put a full-width box of height <paramref name="boxH"/> between <paramref name="min"/>
        /// and <paramref name="max"/> (the box's bottom edge is returned) so it covers as little of the
        /// given bands as possible, weighted. <paramref name="preferred"/> wins any tie, then the
        /// position closest to it, so a box only moves when moving actually uncovers something.
        /// </summary>
        public static float BestBand(float boxH, float min, float max, IList<Band> keepClear, float preferred, float step = 10)
        {
            float Cost(float y)
            {
                float c = 0;
                foreach (var b in keepClear)
                {
                    float over = Math.Min(y + boxH, b.hi) - Math.Max(y, b.lo);
                    if (over > 0) c += over * b.weight;
                }
                return c;
            }
            float hiY = Math.Max(min, max - boxH);
            float best = Math.Max(min, Math.Min(hiY, preferred)), bestCost = Cost(best);
            void Try(float y)
            {
                y = Math.Max(min, Math.Min(hiY, y));
                float c = Cost(y);
                if (c < bestCost - 0.01f || (Math.Abs(c - bestCost) <= 0.01f && Math.Abs(y - preferred) < Math.Abs(best - preferred)))
                { best = y; bestCost = c; }
            }
            for (float y = min; y <= hiY + 0.01f; y += step) Try(y);
            // The grid can step over a narrow clear gap, so also try sitting right on each band's edges.
            Try(min); Try(hiY);
            foreach (var b in keepClear) { Try(b.hi); Try(b.lo - boxH); }
            return best;
        }
    }
}
