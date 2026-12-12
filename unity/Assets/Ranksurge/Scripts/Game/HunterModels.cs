using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Hunters with Meshy 3D models, where their assets live, and how each skill clip is timed.
    /// Assets are Resources/Models/{Folder}/{id}.fbx plus {id}-base.jpg, {id}-normal.png and
    /// {id}-metallic-smoothness.png; the editor setup generates {id}-controller and {id}-material.
    ///
    /// Kai has one Attack clip for every skill. The other 16 hunters have one Meshy library clip
    /// per skill slot (Basic, Skill, Ultimate) chosen from their creation record in
    /// plans/hunters/, plus Idle, Hit_Reaction and Dead. Impact and length are seconds into each
    /// clip at 30 fps, measured as the frame where a hand or foot moves fastest. Long clips are
    /// sped up a little and start part-way in, so every hit lands about ImpactTarget seconds after
    /// the skill starts and the battle can time damage and effects to it.
    /// See plans/2026-12-11-hunter-3d-models.md.
    /// </summary>
    public static class HunterModels
    {
        public const float ImpactTarget = 0.5f;
        const float MaxSpeed = 1.6f;
        const float FollowThrough = 0.8f;

        public readonly struct Clip
        {
            public readonly float Impact, Length;
            public Clip(float impact, float length) { Impact = impact; Length = length; }
        }

        public sealed class Entry
        {
            public readonly string Folder;
            public readonly Clip[] Slots; // Basic, Skill, Ultimate; null for Kai
            public Entry(string folder, params Clip[] slots)
            {
                Folder = folder;
                Slots = slots != null && slots.Length == 3 ? slots : null;
            }
        }

        static Clip C(float impact, float length) => new Clip(impact, length);

        static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>
        {
            ["kai"] = new Entry("Kai"),
            ["toma"] = new Entry("Bram", C(0.5f, 2.0f), C(2.13f, 4.83f), C(1.27f, 2.67f)),
            ["lio"] = new Entry("Lio", C(1.17f, 5.0f), C(0.27f, 7.83f), C(2.8f, 3.73f)),
            ["jax"] = new Entry("Jax", C(0.6f, 2.27f), C(0.63f, 2.67f), C(1.63f, 3.0f)),
            ["mina"] = new Entry("Narae", C(1.4f, 3.5f), C(1.23f, 3.0f), C(0.87f, 4.3f)),
            ["doha"] = new Entry("Gunho", C(1.1f, 2.37f), C(1.1f, 3.47f), C(0.73f, 2.73f)),
            ["aya"] = new Entry("Aya", C(0.73f, 3.0f), C(1.03f, 3.17f), C(1.63f, 3.0f)),
            ["yuna"] = new Entry("Yuna", C(1.37f, 3.17f), C(1.17f, 2.2f), C(0.77f, 4.33f)),
            ["sera"] = new Entry("Sera", C(0.53f, 1.5f), C(1.0f, 4.33f), C(2.33f, 5.87f)),
            ["haru"] = new Entry("Haru", C(4.43f, 7.67f), C(0.9f, 2.5f), C(0.77f, 2.73f)),
            ["rin"] = new Entry("Rin", C(0.63f, 2.83f), C(0.7f, 1.17f), C(0.73f, 5.67f)),
            ["ines"] = new Entry("Ines", C(0.93f, 3.33f), C(0.5f, 2.2f), C(0.87f, 4.3f)),
            ["dex"] = new Entry("Dex", C(3.0f, 4.0f), C(1.33f, 5.33f), C(0.3f, 3.27f)),
            ["pip"] = new Entry("Pip", C(0.73f, 3.0f), C(5.07f, 9.33f), C(1.2f, 3.03f)),
            ["eira"] = new Entry("Eira", C(4.1f, 5.9f), C(0.9f, 2.5f), C(0.63f, 2.67f)),
            ["teo"] = new Entry("Teo", C(1.47f, 1.83f), C(0.93f, 1.37f), C(0.77f, 2.73f)),
            ["suki"] = new Entry("Suki", C(4.0f, 11.37f), C(1.97f, 2.93f), C(0.6f, 1.87f)),
        };

        public static IEnumerable<string> Ids => All.Keys;

        public static string Folder(string id) => id != null && All.TryGetValue(id, out var e) ? e.Folder : null;

        /// <summary>Resources path without extension, e.g. Models/Bram/toma.</summary>
        public static string ResourcePath(string id) => "Models/" + Folder(id) + "/" + id;

        /// <summary>True when the hunter has one clip per skill slot (everyone but Kai).</summary>
        public static bool HasSkillClips(string id) => id != null && All.TryGetValue(id, out var e) && e.Slots != null;

        /// <summary>Animator state and trigger for a skill slot. Relic skills use the Skill clip.</summary>
        public static string State(SkillSlot slot) => slot == SkillSlot.Basic ? "Basic" : slot == SkillSlot.Ultimate ? "Ultimate" : "Skill";

        static bool TryClip(string id, SkillSlot slot, out Clip clip)
        {
            clip = default;
            if (id == null || !All.TryGetValue(id, out var e) || e.Slots == null) return false;
            clip = e.Slots[slot == SkillSlot.Basic ? 0 : slot == SkillSlot.Ultimate ? 2 : 1];
            return clip.Length > 0;
        }

        /// <summary>Playback speed for the slot's clip.</summary>
        public static float Speed(string id, SkillSlot slot) =>
            TryClip(id, slot, out var c) ? Mathf.Clamp(c.Impact / ImpactTarget, 1f, MaxSpeed) : 1f;

        /// <summary>Normalized start time, skipping a long wind-up so the hit lands on time.</summary>
        public static float StartOffset(string id, SkillSlot slot)
        {
            if (!TryClip(id, slot, out var c)) return 0f;
            float start = Mathf.Max(0f, c.Impact - ImpactTarget * Speed(id, slot));
            return Mathf.Clamp01(start / c.Length);
        }

        /// <summary>Seconds from the skill starting to its impact frame (0 when there is no clip).</summary>
        public static float ImpactDelay(string id, SkillSlot slot)
        {
            if (!TryClip(id, slot, out var c)) return 0f;
            float start = StartOffset(id, slot) * c.Length;
            return Mathf.Max(0f, c.Impact - start) / Speed(id, slot);
        }

        /// <summary>Normalized exit time back to Idle: a short follow-through after the impact.</summary>
        public static float ExitTime(string id, SkillSlot slot)
        {
            if (!TryClip(id, slot, out var c)) return 0.85f;
            return Mathf.Clamp((c.Impact + FollowThrough * Speed(id, slot)) / c.Length, 0.3f, 0.95f);
        }
    }
}
