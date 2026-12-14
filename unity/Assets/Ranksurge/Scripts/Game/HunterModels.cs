using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Hunters with Meshy 3D models, where their assets live, and how each skill clip is timed.
    ///
    /// Two kinds of model live side by side:
    /// - Rig models (the finished Meshy batch, 2026-12-13): one animated FBX per model with the full
    ///   Meshy clip library, in Assets/Ranksurge/Models/Hunters/{model}/{model}.fbx plus 2K/1K
    ///   textures. The editor setup builds each one a prefab at Resources/Models/Hunters/{model}
    ///   carrying a <see cref="HunterRig"/> with its texture and controller. Kai is one hunter with six
    ///   rank models (kai-e ... kai-s) that swap as his license rank goes up. See
    ///   plans/2026-12-13-meshy-batch-1-import.md.
    /// - Older models below, under Resources/Models/{Folder}/, cut to three named skill clips.
    ///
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

        /// <summary>A rig model: native frame rate, idle variants to rotate through, and the clip
        /// that plays for each skill slot (Basic, Skill, Ultimate) with its impact timing.</summary>
        public sealed class Rig
        {
            public readonly int Fps;
            public readonly string[] Idles;
            public readonly string[] SlotClips;
            public readonly Clip[] Slots;
            public Rig(int fps, string[] idles, params (string clip, Clip timing)[] slots)
            {
                Fps = fps;
                Idles = idles;
                SlotClips = new string[3];
                Slots = new Clip[3];
                for (int i = 0; i < 3; i++) { SlotClips[i] = slots[i].clip; Slots[i] = slots[i].timing; }
            }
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
        static (string, Clip) C(string clip, float impact, float length) => (clip, new Clip(impact, length));

        /// <summary>Kai's license rank letter (E..S). App points this at the save; the model swaps with it.</summary>
        public static System.Func<string> KaiRank = () => "E";

        /// <summary>Kai's rank models, lowest first. kai-d is the Emberchain Vanguard model.</summary>
        public static readonly string[] KaiModels = { "kai-e", "kai-d", "kai-c", "kai-b", "kai-a", "kai-s" };

        // Basic, Skill and Ultimate clips per rig model. Impact and length are seconds, measured as
        // the frame where a hand or foot moves fastest. Skill2 and Skill3 in the Meshy library spin
        // the body 400-650 degrees, so no slot uses them (the brief: no spin loops, end facing the
        // enemy). Eira, Pip, Teo and Toma use the Ultimates Subarna named.
        static readonly Dictionary<string, Rig> Rigs = new Dictionary<string, Rig>
        {
            ["amara"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)),
            ["calla"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ArcheryShot", 1.17f, 5.00f), C("TripleCombo", 0.77f, 4.33f)),
            ["dex"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("WeaponCombo", 0.53f, 3.67f)),
            ["eira"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("EiraFrostGlaiveBlizzard", 1.93f, 3.97f)),
            // Batch 2 (plans/2026-12-14-meshy-batch-2-import.md). Aya's Reaping Swing and Ezra's Gravity
            // Boomerang Orbit turn the body round (336 and 209 degrees), so neither is used for a slot.
            ["anselm"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("WeaponCombo", 0.53f, 3.67f)),
            ["aya"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            ["bao"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ArcheryShot", 1.17f, 5.00f), C("TripleCombo", 0.77f, 4.33f)),
            ["brigid"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedAxeChop", 4.40f, 7.67f)),
            ["coralie"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)),
            ["corvin"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("RifleCharge", 0.33f, 0.50f), C("WeaponCombo", 0.53f, 3.67f)),
            ["diego"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("RightHandSwordSlash", 0.53f, 1.50f), C("TripleCombo", 0.77f, 4.33f)),
            ["ezra"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("Skill1", 0.43f, 1.07f), C("WeaponCombo", 1.27f, 3.67f)),
            // Batch 2, part B. Gunho plays as "doha". Mirelle's Charm Whip Heart Ultimate turns her
            // round (376 degrees) and Kofi's Sword Judgment (286), so neither fills a slot.
            ["doha"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("ShieldPushLeft", 1.10f, 2.37f)),
            ["hollis"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["ines"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("WeaponCombo", 0.53f, 3.67f)),
            ["juno"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)),
            ["kofi"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("FastLightning", 4.20f, 10.83f)),
            ["mirelle"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            ["nadia"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedSpellCast", 0.63f, 2.67f)),
            ["mina"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            ["odette"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("WeaponCombo", 0.53f, 3.67f)),
            ["rin"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("FastLightning", 4.20f, 10.83f)),
            ["sera"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("LightningSwordSkyStrike", 1.27f, 2.97f)),
            ["silas"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["suki"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ChargedSpellCast", 0.63f, 2.67f), C("TripleCombo", 0.77f, 4.33f)),
            ["tavita"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 1.50f, 4.33f)),
            ["jax"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("Skill1", 0.43f, 1.07f), C("WeaponCombo", 0.53f, 3.67f)),
            ["kai-e"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.62f, 3.00f)),
            ["kai-d"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.62f, 3.00f)),
            ["kai-c"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.62f, 3.00f)),
            ["kai-b"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("ShieldPushLeft", 1.10f, 2.37f)),
            ["kai-a"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            ["kai-s"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["lio"] = new Rig(30, new[] { "Idle1", "Idle2", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ArcheryShot", 1.17f, 5.00f), C("TripleCombo", 0.77f, 4.33f)),
            ["lucien"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("CowboyQuickDrawShooting", 2.27f, 7.30f), C("WeaponCombo", 0.53f, 3.67f)),
            ["mags"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("BasicJump", 2.33f, 5.87f)),
            ["pip"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("SwordJudgment", 1.00f, 4.33f)),
            ["teo"] = new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["toma"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("HeavyHammerSwing", 1.53f, 1.83f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["wren"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.62f, 3.00f)),
            ["yuna"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
        };

        static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>
        {
            ["haru"] = new Entry("Haru", C(4.43f, 7.67f), C(0.9f, 2.5f), C(0.77f, 2.73f)),
        };

        /// <summary>Every hunter id with a model (rig hunters, Kai once, then the older models).</summary>
        public static IEnumerable<string> Ids
        {
            get
            {
                yield return "kai";
                foreach (var m in Rigs.Keys) if (!m.StartsWith("kai-")) yield return m;
                foreach (var k in All.Keys) yield return k;
            }
        }

        /// <summary>Every rig model id, Kai's six rank models included.</summary>
        public static IEnumerable<string> RigModels => Rigs.Keys;

        /// <summary>The model a hunter shows now: Kai's follows his rank, everyone else has one.</summary>
        public static string ModelId(string id)
        {
            if (id == "kai")
            {
                string r = (KaiRank?.Invoke() ?? "E").ToLowerInvariant();
                string m = "kai-" + r;
                return Rigs.ContainsKey(m) ? m : "kai-e";
            }
            return id;
        }

        // Adult women in the hunter specs (plans/hunters/): their chest sways a little too. Everyone
        // else gets hair and cloth only. Pip is 16 with gender left open, so no chest sway.
        static readonly HashSet<string> ChestSwayIds = new HashSet<string> { "eira", "yuna", "amara", "calla", "mags", "wren", "aya", "brigid", "coralie", "ines", "juno", "mirelle", "nadia", "mina", "odette", "rin", "sera", "suki" };

        /// <summary>True when the hunter's chest region sways (adult female hunters only).</summary>
        public static bool ChestSway(string id) => id != null && ChestSwayIds.Contains(id);

        /// <summary>Rig settings for a model id (or a hunter id), or null for older models.</summary>
        public static Rig RigOf(string id) => id != null && Rigs.TryGetValue(ModelId(id), out var r) ? r : null;

        /// <summary>Older model folder under Resources/Models, or null (rig models have none).</summary>
        public static string Folder(string id) => id != null && All.TryGetValue(id, out var e) ? e.Folder : null;

        /// <summary>Resources path without extension: Models/Hunters/eira for a rig prefab, Models/Haru/haru for older models.</summary>
        public static string ResourcePath(string id)
        {
            if (RigOf(id) != null) return "Models/Hunters/" + ModelId(id);
            var f = Folder(id);
            return f == null ? null : "Models/" + f + "/" + id;
        }

        /// <summary>True when the hunter has one clip per skill slot (every model now, Kai included).</summary>
        public static bool HasSkillClips(string id) => RigOf(id) != null || (id != null && All.TryGetValue(id, out var e) && e.Slots != null);

        /// <summary>The clip a rig model plays for a skill slot, or null.</summary>
        public static string SlotClip(string id, SkillSlot slot) => RigOf(id)?.SlotClips[SlotIndex(slot)];

        static int SlotIndex(SkillSlot slot) => slot == SkillSlot.Basic ? 0 : slot == SkillSlot.Ultimate ? 2 : 1;

        // Shots and casts: the hunter stays put for these, whatever the effect (2026-12-14 polish pass).
        static readonly string[] RangedWords = { "Archery", "Shoot", "Spell", "Cast", "Lightning" };

        /// <summary>True when a rig model's clip for the slot is a shot or a cast (no lunge, no swing trail).</summary>
        public static bool RangedClip(string id, SkillSlot slot)
        {
            var clip = SlotClip(id, slot);
            if (clip == null) return false;
            foreach (var w in RangedWords) if (clip.Contains(w)) return true;
            return false;
        }

        /// <summary>Animator state and trigger for a skill slot. Relic skills use the Skill clip.</summary>
        public static string State(SkillSlot slot) => slot == SkillSlot.Basic ? "Basic" : slot == SkillSlot.Ultimate ? "Ultimate" : "Skill";

        static bool TryClip(string id, SkillSlot slot, out Clip clip)
        {
            clip = default;
            var rig = RigOf(id);
            if (rig != null) { clip = rig.Slots[SlotIndex(slot)]; return clip.Length > 0; }
            if (id == null || !All.TryGetValue(id, out var e) || e.Slots == null) return false;
            clip = e.Slots[SlotIndex(slot)];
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
