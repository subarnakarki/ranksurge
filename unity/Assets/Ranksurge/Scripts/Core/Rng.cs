namespace Ranksurge.Core
{
    /// <summary>
    /// Seeded PRNG (mulberry32), bit-for-bit identical to packages/battle/src/rng.ts.
    /// The rules never use UnityEngine.Random or System.Random.
    /// </summary>
    public sealed class Rng
    {
        int _a;

        public Rng(long seed) { _a = unchecked((int)seed); }

        /// <summary>Float in [0, 1).</summary>
        public double Next()
        {
            unchecked
            {
                _a = _a + 0x6D2B79F5;
                int t = (_a ^ (int)((uint)_a >> 15)) * (1 | _a);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>Integer in [0, n).</summary>
        public int Int(int n) => (int)System.Math.Floor(Next() * n);

        /// <summary>Current internal state, so a run can be saved and resumed.</summary>
        public int State => _a;
    }

    /// <summary>JavaScript-compatible rounding helpers, so C# and the TypeScript rules give identical numbers.</summary>
    public static class JsMath
    {
        /// <summary>Math.round: halves round toward +infinity.</summary>
        public static double Round(double x) => System.Math.Floor(x + 0.5);
        public static int RoundInt(double x) => (int)System.Math.Floor(x + 0.5);
        /// <summary>+x.toFixed(d) for small positive values.</summary>
        public static double Fixed(double x, int d) => System.Math.Round(x, d, System.MidpointRounding.AwayFromZero);
    }
}
