using System;

namespace Ranksurge.Core
{
    /// <summary>How strongly the phone vibrates for a hit.</summary>
    public enum Buzz { None, Light, Medium, Heavy }

    /// <summary>
    /// How heavy a hit feels, set by what happened and not by which effect it used
    /// (plans/2026-12-23-battle-feel-review.md, finding 5). Also how long combat text stays up at each speed.
    /// </summary>
    public static class BattleFeel
    {
        public readonly struct Weight
        {
            /// <summary>Freeze on contact in real seconds, always 60-90 ms (DECISIONS 2026-12-14).</summary>
            public readonly float Stop;
            /// <summary>Camera trauma (Fx.Shake).</summary>
            public readonly float Shake;
            /// <summary>How far a 3D body is pushed, in metres.</summary>
            public readonly float Knock;
            public readonly Buzz Buzz;
            public Weight(float stop, float shake, float knock, Buzz buzz) { Stop = stop; Shake = shake; Knock = knock; Buzz = buzz; }

            /// <summary>The stronger of the two in every part. Weights are never added up.</summary>
            public Weight Or(Weight o) => new Weight(Math.Max(Stop, o.Stop), Math.Max(Shake, o.Shake), Math.Max(Knock, o.Knock), Buzz > o.Buzz ? Buzz : o.Buzz);
        }

        public static readonly Weight Basic = new Weight(0.060f, 0.35f, 0.48f, Buzz.None);
        public static readonly Weight Strong = new Weight(0.075f, 0.45f, 0.60f, Buzz.Light);
        public static readonly Weight Critical = new Weight(0.090f, 0.60f, 0.80f, Buzz.Medium);
        public static readonly Weight Ultimate = new Weight(0.090f, 0.80f, 0.80f, Buzz.Medium);
        public static readonly Weight KnockOut = new Weight(0.090f, 0.60f, 0.80f, Buzz.Heavy);

        /// <summary>The weight of one landed hit: the strongest of everything that applies to it.</summary>
        public static Weight Of(bool basic, bool strongType, bool crit, bool ult, bool knockOut)
        {
            var w = basic && !strongType ? Basic : Strong;
            if (crit) w = w.Or(Critical);
            if (ult) w = w.Or(Ultimate);
            if (knockOut) w = w.Or(KnockOut);
            return w;
        }

        /// <summary>
        /// Seconds before the clip's contact frame that an effect starts, when its own build-up is part of the move: the
        /// chain is thrown during the swing, so it lands on the contact frame and not after it.
        /// </summary>
        public static float Lead(string fx, SkillKind kind)
        {
            switch (fx)
            {
                case "chain": case "surge-hook": return ChainFlight;
                case "slam": return kind == SkillKind.All ? QuakeSpread : 0f;
                case "tether-storm": return 0.15f;
                default: return 0f;
            }
        }

        /// <summary>Seconds a thrown chain needs to reach its target, and a ground slam's wave to reach the group.</summary>
        public const float ChainFlight = 0.16f, QuakeSpread = 0.15f;

        /// <summary>How long a cut-in takes to open, hold and close: in full the first time a unit uses a move in a
        /// battle, then short.</summary>
        public static (float open, float hold, float close) Cutin(bool first) => first ? (0.18f, 0.95f, 0.16f) : (0.12f, 0.36f, 0.12f);

        /// <summary>Seconds after the attacker is home before the next turn, while a regular unit is still falling.</summary>
        public const float KnockOutGap = 0.5f;

        /// <summary>Real seconds a damage number and a status pill last at 1x, and how long the pill waits for the number.</summary>
        public const float NumberSeconds = 0.9f, PillSeconds = 1.5f, PillEndedSeconds = 1.1f, PillDelay = 0.35f;

        /// <summary>Combat text at a battle speed: shorter when faster, but by the square root, so it can still be read.</summary>
        public static float TextSeconds(float atOne, float speed) => atOne / (float)Math.Sqrt(Math.Max(1f, speed));
    }
}
