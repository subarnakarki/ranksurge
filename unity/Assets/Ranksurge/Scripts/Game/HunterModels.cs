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

        // Standalone Meshy weapon props (plans/2026-12-15-weapon-props.md): source FBX + base
        // texture under Assets/Ranksurge/Models/Weapons, prefabs generated at
        // Resources/Models/Weapons by WeaponPropSetup. Kai's six rank blades swap with his
        // rank like his models do; the chain link is instanced along his chain.
        /// <summary>Every weapon prop name: Kai's six blades, the chain link, and the 22 hunter props.
        /// "tavita-club" was removed 2026-12-15 (QA fix-all CLOTH class,
        /// plans/2026-12-15-qa-fix-all-cloth.md): Tavita's model carries a complete
        /// in-mesh spiked club (weights repaired in PR #151), so the PR #140 prop
        /// club layered a SECOND club on him — together they read as a huge black
        /// slab across his body plus a thin rod. He now carries exactly one club:
        /// the in-mesh one. CONFIRMED by the owner 2026-12-16: drop the PR #140 prop,
        /// keep the in-mesh club. The prop asset (Models/Weapons/tavita-club.fbx +
        /// tavita-club-base.jpg) and its ModelQaTests PropTips entry were removed the
        /// same day; the asset is recoverable from git history before zara/qa-fix-all.</summary>
        public static readonly string[] WeaponProps = { "kai-blade-e", "kai-blade-d", "kai-blade-c", "kai-blade-b", "kai-blade-a", "kai-blade-s", "kai-chain-link",
            "kofi-spear", "toma-gauntlets", "lio-bow", "doha-shield", "aya-lance", "yuna-katana", "rin-daggers",
            "eira-glaive", "diego-hookswords", "hollis-sledgehammer",
            "mirelle-whip", "coralie-harp", "amara-atomizer", "calla-needles",
            "juno-drone", "mags-skateboard", "wren-picks",
            "liv-candelabra", "estelle-starspear", "nikolai-crook", "oren-shield", "tamsin-camera", "isolde-spindle", "anton-flail", "jola-claws", "malik-kusarigama", "rowan-spade", "brix-blades", "kiri-kite", "noelle-sickles" };
        // teo-gauntlets, lucien-revolvers, ezra-boomerang, corvin-rifle and brigid-foamcannon
        // came out 2026-12-17 (model regen, plans/2026-12-17-model-regen-14.md): their hunters'
        // regenerated models carry the weapon in the mesh and are registered in ModeledWeapons
        // below, so the props would layer a second weapon (AGENTS.md rule 12). The prop assets
        // and their ModelQaTests PropTips entries were removed in the same change; the assets
        // are recoverable from git history before this PR.

        /// <summary>A hunter's own weapon prop: its prefab name, its tip in prop units (u = 1 for a 3.3-unit
        /// hunter) and whether a copy goes in each hand.</summary>
        public readonly struct HeldProp
        {
            public readonly string Name;
            public readonly float Tip;
            public readonly bool Both;
            public HeldProp(string name, float tip, bool both = false) { Name = name; Tip = tip; Both = both; }
        }

        // The Dec 20 hunters' weapons (plans/2026-12-20-new-hunters-join.md): their models were generated
        // weaponless, and each weapon was generated on its own and fitted by tools/models/fit_prop.py
        // (grip at the origin, length along +Y, tip at the registered reach). One weapon per hunter, so no
        // code-built fallback stacks on these (AGENTS.md rule 12).
        static readonly Dictionary<string, HeldProp> HeldProps = new Dictionary<string, HeldProp>
        {
            ["liv"] = new HeldProp("liv-candelabra", 2.0f),
            ["estelle"] = new HeldProp("estelle-starspear", 2.2f),
            ["nikolai"] = new HeldProp("nikolai-crook", 2.0f),
            ["oren"] = new HeldProp("oren-shield", 0.6f),
            ["tamsin"] = new HeldProp("tamsin-camera", 0.45f),
            ["isolde"] = new HeldProp("isolde-spindle", 2.0f),
            ["anton"] = new HeldProp("anton-flail", 1.4f),
            ["jola"] = new HeldProp("jola-claws", 0.4f, both: true),
            ["malik"] = new HeldProp("malik-kusarigama", 0.75f),
            ["rowan"] = new HeldProp("rowan-spade", 1.7f),
            ["brix"] = new HeldProp("brix-blades", 1.0f, both: true),
            ["kiri"] = new HeldProp("kiri-kite", 1.2f),
            ["noelle"] = new HeldProp("noelle-sickles", 0.7f, both: true),
        };

        /// <summary>The hunter's own fitted weapon prop, if they have one.</summary>
        public static bool TryHeldProp(string id, out HeldProp prop)
        {
            prop = default;
            return id != null && HeldProps.TryGetValue(id, out prop);
        }

        /// <summary>Resources path of a weapon prop prefab: Models/Weapons/kai-blade-s.</summary>
        public static string WeaponPropPath(string name) => "Models/Weapons/" + name;

        /// <summary>The chain blade prop Kai holds at his current rank: kai-blade-e ... kai-blade-s.</summary>
        public static string KaiBladeProp => "kai-blade-" + (KaiRank?.Invoke() ?? "E").ToLowerInvariant();

        // Basic, Skill and Ultimate clips per rig model. Impact and length are seconds, measured as
        // the frame where a hand or foot moves fastest. Skill2 and Skill3 in the Meshy library spin
        // the body 400-650 degrees, so no slot uses them (the brief: no spin loops, end facing the
        // enemy). Eira, Pip, Teo and Toma use the Ultimates Subarna named.
        static readonly Dictionary<string, Rig> Rigs = new Dictionary<string, Rig>
        {
            ["amara"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["calla"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ArcheryShot", 1.17f, 5.00f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["eira"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("EiraFrostGlaiveBlizzard", 1.93f, 3.97f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // Batch 2 (plans/2026-12-14-meshy-batch-2-import.md). Aya's Reaping Swing turns the body round
            // (336 degrees), so it is not used for a slot. Bao's, Ezra's and Anselm's Drive packs held Lio's,
            // Teo's and Hollis's models; Bao and Anselm landed via the API batch below, and Ezra's own
            // verified export lands in the missing-hunters import
            // (plans/2026-12-14-missing-hunters-import.md).
            ["aya"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // Full-length regeneration batch 1 (plans/2026-12-15-fullbody-batch-1.md): brigid, corvin,
            // dex, ezra, kofi, lucien and teo were regenerated through the API from new full-length
            // portraits (their old portraits were cropped at the waist or mid-thigh, and the old web
            // packs carried the crop). They run the standard API clip set, so the web packs' custom
            // clip names (ChargedAxeChop, RifleCharge, FastLightning, CowboyQuickDrawShooting,
            // WeaponCombo, Idle3) no longer exist for them. Teo's ultimate slot takes TripleCombo:
            // his named ChargedGroundSlam is a web-library clip the API library cannot produce.
            ["brigid"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["coralie"] = new Rig(30, new[] { "Idle1", "Idle3" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["corvin"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["diego"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("RightHandSwordSlash", 0.53f, 1.50f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // Batch 2, part B. Gunho plays as "doha". Kofi's Sword Judgment turns him round (286 degrees),
            // so it fills no slot. Hollis's, Ines's, Mirelle's and Nadia's Drive packs held Bram's, Odette's,
            // Amara's and Mags's models; Nadia landed via the API batch below, Ines kept her older model
            // until the 2026-12-15 review import regenerated her through the API like the rest,
            // and Mirelle's own verified export lands in the missing-hunters import
            // (plans/2026-12-14-missing-hunters-import.md) with her Charm Whip Heart Ultimate as her
            // ultimate (Subarna, 2026-12-14: the spin is fine), timed
            // C("CharmWhipHeartUltimate", 2.40f, 2.97f). Hollis's own model lands in the Hollis
            // import (plans/2026-12-14-missing-hunters-import.md): regenerated through the API
            // at the full 15,000 target after the first generation came out at half density
            // (Subarna's call, 2026-12-15).
            ["doha"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("ShieldPushLeft", 1.10f, 2.37f)),
            // Juno's rotation drops Idle2 (QA fix-all idle class, plans/2026-12-15-qa-fix-all-idle.md):
            // the shared library's Idle2 is a back-arch stretch (arms flung, head thrown back at
            // frames ~32-90) that reads as a falling/death pose in any still. The clip stays in
            // the pack; it just never idles into it.
            ["juno"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("SpellCast", 0.60f, 2.27f), C("TripleCombo", 0.77f, 4.33f)),
            ["kofi"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // Batch 2, part C. Narae's, Sera's, Suki's and Silas's Drive packs hold Eira's, Yuna's, Aya's and
            // S-rank Kai's models, so those four wait for new exports; Narae, Sera and Suki keep their older
            // models meanwhile.
            // Rin and Tavita drop Idle2 for the same reason as Juno above: the shared Idle2
            // back-arch stretch is not an idle pose in a still (QA fix-all idle class).
            ["rin"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("FastLightning", 4.20f, 10.83f)),
            ["tavita"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 1.50f, 4.33f)),
            // Kai's six rank models were regenerated from the boss-inherited portraits on 2026-12-19
            // (plans/2026-12-19-meshy-models-new-art.md) and carry the standard 13-action library at 30 fps,
            // so every rank uses its Attack / DoubleCombo / TripleCombo. The older per-rank takes
            // (ChargedGroundSlam, WeaponCombo, ShieldPushLeft) are not in the new packs. Kai still idles on
            // the base Idle take alone.
            ["kai-e"] = KaiRankRig(),
            ["kai-d"] = KaiRankRig(),
            ["kai-c"] = KaiRankRig(),
            ["kai-b"] = KaiRankRig(),
            ["kai-a"] = KaiRankRig(),
            ["kai-s"] = KaiRankRig(),
            ["lio"] = new Rig(30, new[] { "Idle1", "Idle3", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("ArcheryShot", 1.17f, 5.00f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["lucien"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["mags"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("WeaponCombo", 0.53f, 3.67f), C("BasicJump", 2.33f, 5.87f)),
            ["teo"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["toma"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("HeavyHammerSwing", 1.53f, 1.83f), C("ChargedGroundSlam", 1.63f, 3.00f)),
            ["wren"] = new Rig(60, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("ChargedGroundSlam", 1.62f, 3.00f)),
            ["yuna"] = new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            // Meshy API batch (plans/2026-12-14-meshy-api-batch-import.md): regenerated from the approved
            // portraits, one shared clip library. Skill2 turns the body about 650 degrees, so no slot uses it.
            // These replace the batch 1 Dex, Jax and Pip models (and their clips) and the older Haru,
            // Narae, Sera and Suki models. Anselm and Bao complete the batch (plan v1.3). Odette joins
            // the batch and Dex's model is regenerated in the leg-fix regeneration
            // (plans/2026-12-14-leg-fix-regeneration.md): hers replaces her batch 2 web model, his
            // replaces the batch's first Dex, whose portrait was waist-up.
            ["anselm"] = ApiIdle1Only(),
            // Bao (QA fix-all idle class extension, plans/2026-12-15-qa-fix-all-cloth.md):
            // like Tavita/Rin on the idle branch, his rotation drops Idle2 — the shared
            // library's Idle2 is a back-arch stretch (his take spans 1.766-2.377 against a
            // 1.900 rest span, arms flung/head back mid-take), and HunterIdle's random
            // 0-0.6 start lands squarely in the arch. Idle1 is his verified standing idle
            // (span 1.859-1.871, minz -0.005..-0.002 over 13 samples); CombatIdle stays
            // as the combat stance. The clip stays in the pack.
            ["bao"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)),
            // Missing-hunters import (plans/2026-12-14-missing-hunters-import.md): the two verified
            // web exports that never landed. Ezra takes the standard library slots; Mirelle's
            // ultimate is her Charm Whip spin, timed from the clip map kept above. Both models'
            // sway masks came out of the standard capsule pass (Mirelle's chest channel is small:
            // 59 verts clear of the torso capsule, the Odette pattern).
            ["ezra"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["mirelle"] = new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("CharmWhipHeartUltimate", 2.40f, 2.97f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["dex"] = ApiNoVariants(), // base Idle only: Idle1 folds his legs (stance audit) and Idle2 is the shared stretch/sway take (spine pitch swings -0.40/+0.50 rad mid-take, measured 2026-12-15) — plans/2026-12-15-qa-fix-all.md
            ["haru"] = new Rig(30, new[] { "Idle1" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["hollis"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // Ines idles on the base Idle only (QA fix-all idle class,
            // plans/2026-12-15-qa-fix-all-idle.md): her Idle1/Idle2 takes are root-lifted
            // (+0.043..+0.052 m at every frame, so she floats), Idle2 is the shared back-arch
            // stretch, and her CombatIdle is a kneel with the legs tucked under (reads as
            // sitting on air). The base Idle is grounded (-0.011 m) and standing throughout.
            // The clips stay in the pack; they just never idle into them.
            ["ines"] = ApiNoVariants(),
            ["jax"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["mina"] = ApiIdle1Only(),
            ["nadia"] = ApiIdle1Only(),
            ["odette"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["pip"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["sera"] = new Rig(30, new[] { "Idle1" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["silas"] = new Rig(30, new[] { "Idle1" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f)), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            ["suki"] = ApiNoIdle2(), // Idle2 dropped (back-arch stretch take, not an idle); remaining takes verified standing/grounded — plans/2026-12-15-qa-fix-all-idle2.md
            // The Dec 20 hunters (plans/2026-12-20-new-hunters-join.md, PR 3): weaponless A-pose Meshy models,
            // 30k triangles, the 24-bone rig and the standard 13-action library at 30 fps. Like the rest of the
            // API batch they use Attack / DoubleCombo / TripleCombo and skip the shared Idle2 stretch take.
            ["liv"] = ApiNoIdle2(),
            ["estelle"] = ApiNoIdle2(),
            ["nikolai"] = ApiNoIdle2(),
            ["oren"] = ApiNoIdle2(),
            ["tamsin"] = ApiNoIdle2(),
            ["isolde"] = ApiNoIdle2(),
            ["anton"] = ApiNoIdle2(),
            ["jola"] = ApiNoIdle2(),
            ["malik"] = ApiNoIdle2(),
            ["rowan"] = ApiNoIdle2(),
            ["brix"] = ApiNoIdle2(),
            ["kiri"] = ApiNoIdle2(),
            ["noelle"] = ApiNoIdle2(),
        };

        /// <summary>The Meshy API batch's shared slots: Attack, DoubleCombo and TripleCombo, idles Idle1, Idle2 and CombatIdle.</summary>
        static Rig KaiRankRig() => new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        static Rig Api() => new Rig(30, new[] { "Idle1", "Idle2", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        // Idle2 closure, roster-wide (plans/2026-12-15-qa-fix-all-idle2.md): the shared
        // library's Idle2 is a back-arch stretch (frames ~32-90), not an idle, so it leaves
        // every rotation it was still in. Idle1 and CombatIdle were verified standing and
        // grounded per model in Blender before this helper was applied; Api() itself is
        // unchanged because bao (cloth section) and ines (idle section) still resolve
        // through it on their own sections' terms.
        static Rig ApiNoIdle2() => new Rig(30, new[] { "Idle1", "CombatIdle" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        // Sera and Silas (Subarna's device verdict, 2026-12-15): the Combat_Stance crouch plus
        // their long coats hides their legs at battle scale - they read as legless. Their idle
        // rotation skips CombatIdle; the clip stays in the model, just never idles into it.
        // plans/2026-12-15-battle-idle-fix.md
        static Rig ApiStanding() => new Rig(30, new[] { "Idle1", "Idle2" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        // Anselm, Mina and Nadia (QA fix-all idle class, plans/2026-12-15-qa-fix-all-idle.md):
        // like ApiStanding, but the rotation also drops Idle2 — the shared library's Idle2 is
        // a back-arch stretch (arms flung wide, head thrown back through frames ~32-90 of 129)
        // that reads as a falling/death pose in any still, which is exactly what the manual/110
        // QA strips caught for all three. Idle1 is a grounded standing idle for each of them
        // (measured min -0.008..+0.014 m over the take). The clip stays in the pack.
        static Rig ApiIdle1Only() => new Rig(30, new[] { "Idle1" }, C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        // Ines (same plan): no idle variants at all — see her entry above for the per-clip
        // measurements. She idles on the base Idle take alone, like Doha and the Kai ranks.
        static Rig ApiNoVariants() => new Rig(30, new string[0], C("Attack", 1.07f, 2.80f), C("DoubleCombo", 0.63f, 2.83f), C("TripleCombo", 0.77f, 4.33f));

        // Dex (stance audit, 2026-12-15): his Idle1 stands on one leg with the other folded up
        // at knee height, held by his hand - a leg-grab stretch, not an idle. His rotation drops
        // Idle1; the clip stays in the model, just never idles into it.
        // plans/2026-12-15-model-fixes-batch-b.md
        // QA fix-all idle class extension (plans/2026-12-15-qa-fix-all-cloth.md): the
        // rotation ALSO drops Idle2 (the shared back-arch stretch; Dex's take spans
        // 1.722-2.306 against a 1.900 rest span) and CombatIdle (a crouch at span
        // 1.702-1.771 with minz -0.041..-0.038 — as his only remaining variant it would
        // leave him permanently crouched). That leaves no variant standing/grounded, so
        // like Ines on the idle branch he idles on the base Idle take alone (measured
        // standing at span 1.822-1.861, minz -0.009..+0.002 over 13 samples).

        // Empty since Ines moved to the API rig in the 2026-12-15 review import: every hunter is a
        // rig model now. The table stays so Folder/ResourcePath keep their older-model fallback shape.
        static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>
        {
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

        // Adult women in the hunter specs (plans/hunters/): their chest sways a little too. Narae's robe and
        // Nadia's coat leave no chest region in their sway mask, so for them it is hair and cloth in practice. Everyone
        // else gets hair and cloth only. Pip is 16 with gender left open, so no chest sway.
        static readonly HashSet<string> ChestSwayIds = new HashSet<string> { "eira", "yuna", "amara", "calla", "mags", "wren", "aya", "brigid", "coralie", "juno", "ines", "mina", "mirelle", "nadia", "odette", "rin", "sera", "suki" };

        /// <summary>A weapon that is part of the model's mesh: the bone it is skinned to, and its tip at bind pose
        /// in the model's own frame (right, up, forward) as a fraction of the model's height, feet at 0.</summary>
        public readonly struct ModeledWeapon
        {
            public readonly string Bone;
            public readonly Vector3 Tip;
            public ModeledWeapon(string bone, float right, float up, float forward) { Bone = bone; Tip = new Vector3(right, up, forward); }
        }

        // The Meshy API batch carries its weapons in the mesh (no code-built weapon). Tips are the farthest
        // point each weapon bone carries, measured on the imported FBX. Haru's greatsword is bound to his
        // right upper arm by the import (it was skinned to his head and shoulder and stayed put in swings).
        static readonly Dictionary<string, ModeledWeapon> ModeledWeapons = new Dictionary<string, ModeledWeapon>
        {
            ["anselm"] = new ModeledWeapon("mixamorig:RightHand", 0.3036f, 0.6444f, 0.2108f), // golden censer (re-measured on the 2026-12-17 regen FBX, plans/2026-12-17-model-regen-14.md; the censer and chain islands were rigidified to RightHand at intake)
            ["bao"] = new ModeledWeapon("mixamorig:RightHand", 0.1982f, 0.5078f, 0.0853f),   // rope dart coil (QA sweep fix, plans/2026-12-15-hunter-qa-fixes.md: the farthest point the hand bone carries from the ground origin is the coil at his fist — the dart hangs below it, nearer the origin; the old entry was the farthest-from-hand point and failed the gate's reach check by +0.270)
            ["dex"] = new ModeledWeapon("mixamorig:LeftHand", -0.0899f, 0.6346f, 0.1451f), // rifle body at the support hand (re-measured on the 2026-12-17 regen FBX, plans/2026-12-17-model-regen-14.md; LeftHand-dominant verts beyond 0.15 of height from the hand were rigidified at intake)
            ["haru"] = new ModeledWeapon("mixamorig:RightArm", 0.1321f, 0.8359f, 0.1610f), // greatsword point (re-measured on the legs-visible regen, roster audit 2026-12-15)
            ["ines"] = new ModeledWeapon("mixamorig:RightHand", 0.3828f, 0.9888f, 0.0476f),   // twisted staff crystal (re-measured on the 2026-12-15 regen FBX)
            ["jax"] = new ModeledWeapon("mixamorig:LeftHand", -0.2318f, 0.9785f, 0.1683f),   // torch-mace head
            ["doha"] = new ModeledWeapon("mixamorig:LeftForeArm", -0.2494f, 0.9047f, 0.1331f), // in-mesh round shield top rim (QA fix-all props, plans/2026-12-15-qa-fix-all-props.md: registered 2026-12-15 so the doha-shield prop is no longer layered over it; farthest point the forearm bone carries from the ground origin, the gate's convention)
            ["hollis"] = new ModeledWeapon("mixamorig:RightHand", 0.1551f, 0.6312f, -0.0647f), // in-mesh sledgehammer (QA fix-all props: registered 2026-12-15 so the hollis-sledgehammer prop is no longer layered over it, and the hammer island's foot weights were moved to the hand; re-measured 2026-12-16 on the PR #161 rigidified FBX — the whole island is hand-carried now, so the farthest carried point is the hammer head's true top; farthest point the hand bone carries from the ground origin, the gate's convention)
            ["mina"] = new ModeledWeapon("mixamorig:LeftHand", -0.0233f, 0.9967f, -0.0758f), // staff top (crystal and vines are code-built; re-measured 2026-12-17 after the owner-directed staff lengthening on the regen FBX — the intake staff read short, so its 52 tight-tube staff-surface verts were scaled 2.2x along the staff axis about the grip, raising the top to 0.9967 of height, then the tube was re-rigidified to LeftHand, plans/2026-12-17-model-regen-14.md)
            ["nadia"] = new ModeledWeapon("mixamorig:LeftHand", -0.1395f, 1.0000f, 0.1043f), // lantern hook top (re-measured on the 2026-12-17 regen FBX; LeftHand-dominant verts beyond 0.15 of height from the hand were rigidified at intake)
            ["odette"] = new ModeledWeapon("mixamorig:LeftHand", -0.3256f, 0.5535f, 0.2723f), // lower fan tip in bind, carried by her left hand (re-registered 2026-12-20, plans/2026-12-20-eira-odette-rerig.md: the old RightHand entry measured her feather skirt, because the rigger fitted her right arm bones hanging at her hip while the modelled arm is raised; the repair moved that phantom hand's weight to the legs and upper arm, so RightHand carries no mesh now)
            ["pip"] = new ModeledWeapon("mixamorig:RightHand", -0.0203f, 0.6952f, 0.2509f),  // ice knife point (re-measured on the 2026-12-17 owner-directed re-regeneration FBX; the dagger island (840 verts) was rigidified to RightHand at intake)
            ["sera"] = new ModeledWeapon("mixamorig:RightHand", -0.2440f, 0.9731f, 0.1781f), // lightning greatsword point (re-measured 2026-12-16 on the PR #161 rigidified FBX: with the blade fully hand-carried, the farthest carried point is the blade's true point beside her head; the old entry measured only the verts the hand happened to carry at >= 0.5 before the headfront split was removed)
            ["silas"] = new ModeledWeapon("mixamorig:LeftHand", -0.0892f, 0.9971f, 0.0393f), // scythe blade (re-measured on the 2026-12-17 regen FBX; the scythe island was rigidified to LeftHand at intake)
            ["suki"] = new ModeledWeapon("mixamorig:RightHand", 0.2479f, 1.0000f, 0.2064f),  // ring staff top
            // Tavita (QA fix-all CLOTH class, 2026-12-15): his spiked club is in the mesh —
            // a separate 1,768-vert component skinned entirely to the Head bone (it rests
            // over his shoulder at bind, the Haru pattern). Registering it here is what
            // stops Hunter3D building the code/prop club on top of it (one weapon per
            // hunter, AGENTS.md rule 12); "tavita-club" also came out of WeaponProps
            // above. On the OLD pack the tip measured (farthest point the bone carries
            // from the ground origin) was the club's top spike at stored
            // (-0.197, 0.315, 1.562) on a 1.600 height — an entry of magnitude 1.0037
            // against the gate's 0.9848 Head-bone reach reading. Re-measured
            // 2026-12-17 on the regenerated FBX (plans/2026-12-17-model-regen-14.md):
            // the club is still Head-carried (island 53.9% Head) and the entry below
            // is its new farthest carried point, magnitude ~0.9850.
            ["tavita"] = new ModeledWeapon("mixamorig:LeftHand", 0.1766f, 0.9985f, -0.1722f), // in-mesh spiked club top (over his shoulder at bind; re-measured 2026-12-17 after the owner-directed re-weight — the club island (1,927 verts) was carried on Head (53.9%) at intake and was rigidified to LeftHand (island now 100% LeftHand), so the club tracks his gripping hand/shoulder instead of his head, plans/2026-12-17-model-regen-14.md)
            // Registered 2026-12-17 (model regen, plans/2026-12-17-model-regen-14.md): these five
            // hunters' regenerated models carry their weapons in the mesh, so their props were
            // retired above (one weapon per hunter, AGENTS.md rule 12). Tips are the farthest
            // point the carrying bone carries from the ground origin on the shipped FBX.
            ["brigid"] = new ModeledWeapon("mixamorig:LeftHand", -0.0613f, 0.5975f, 0.0809f), // in-mesh foam cannon (its separate islands already measure 100% / 99.7% LeftHand — no rigidify needed)
            ["corvin"] = new ModeledWeapon("mixamorig:RightHand", 0.1072f, 0.6429f, 0.0867f), // in-mesh chem-rifle (rifle island rigidified to RightHand at intake: was 81.5% RightHand / 8.6% RightForeArm / 8.6% LeftHand)
            ["ezra"] = new ModeledWeapon("mixamorig:LeftHand", 0.1464f, 0.8622f, 0.1884f),   // in-mesh cross boomerang (boomerang island rigidified to LeftHand at intake: 20.4% of its weight sat on the headfront helper bone)
            ["lucien"] = new ModeledWeapon("mixamorig:RightHand", 0.0349f, 0.6615f, 0.0823f), // in-mesh revolvers (right registered; the pair measure 97.1% RightHand / 94.0% LeftHand — near-rigid as generated, no rigidify)
            ["teo"] = new ModeledWeapon("mixamorig:LeftHand", -0.0703f, 0.6510f, 0.0728f),    // in-mesh forge gauntlets (worn, so the forearm blend is natural and stays; a 592-vert floating disc artifact from the generation was deleted from his mesh at intake)
        };

        /// <summary>The weapon in the hunter's mesh, if its model carries one.</summary>
        public static bool TryModeledWeapon(string id, out ModeledWeapon weapon)
        {
            weapon = default;
            return id != null && ModeledWeapons.TryGetValue(ModelId(id), out weapon);
        }

        /// <summary>True when the hunter's chest region sways (adult female hunters only).</summary>
        public static bool ChestSway(string id) => id != null && ChestSwayIds.Contains(id);

        // Per-model presentation fixes from the 2026-12-15 stance audit
        // (plans/2026-12-15-model-fixes-batch-b.md). Hunter3D normalizes every model to the
        // unit height by its full bounds, weapons and hems included, so a model whose bounds
        // are almost all body stands taller than the roster; and it grounds by the bind-pose
        // lowest point, which a long robe can sit a hair off in the standing idles. These two
        // tables are the per-model corrections; unlisted models keep 1 and 0.
        static readonly Dictionary<string, float> BodyScales = new Dictionary<string, float>
        {
            // Empty since the QA sweep fix (plans/2026-12-15-hunter-qa-fixes.md): Mina's 0.87
            // entry compensated her old all-body pack; her PR #135 pack measures a standard
            // body fraction (0.9795 vs roster median 0.9809), so the stale entry left her
            // rendering 13.1% short and it was removed. The table stays for the next outlier.
            // Silas was that outlier (2026-12-16, PR #161): rigidifying his scythe onto
            // LeftHand changed his in-engine stored-pose bake, and the gate read his body
            // fraction 0.867 against the roster median 0.976, so a 1.13 entry restored
            // roster parity for his body size. Removed 2026-12-17 (model regen,
            // plans/2026-12-17-model-regen-14.md): his regenerated FBX measures a standard
            // body fraction in Blender (0.9595 vs roster median ~0.976), so the entry would
            // oversize him; if the in-engine bake of the new pack diverges again, the fix
            // is re-derived from the gate's own numbers, not carried over blind.
        };

        // Values in this table are in RUNTIME metres - the frame of the bounds Hunter3D
        // actually measures (Renderer.bounds is world-space: a 1.73 m hunter spans ~1.73
        // there). The edit-mode gate and the grounding probe measure in a different frame
        // (BakeMesh x localToWorldMatrix, the "prefab native" frame, ~100x larger because
        // the packs store geometry at 0.01x under a x100 node scale), and they convert
        // this value x100 at their point of use. The 2026-12-15 units plan
        // (plans/2026-12-15-ground-offsets-units.md) concluded the table should be
        // denominated in the native frame because that is "the units the consumer uses";
        // that premise was wrong - the consumer is Hunter3D's Renderer.bounds, in metres.
        // Native-denominated entries (anselm +6.5, ines +5.0, odette +9.1) therefore
        // lifted those models ~10-18 m above their slots in the built player while every
        // gate check passed (owner device report 2026-12-17: ines and odette invisible
        // in battle, nameplates showing). The values below are the same measured intent
        // divided by 100; see plans/2026-12-17-ground-offset-units-fix.md.
        static readonly Dictionary<string, float> GroundOffsets = new Dictionary<string, float>
        {
            // Anselm's -2.0 entry (batch B, verified 2026-12-15 against his old pack's
            // +0.0196 in-engine residual) is replaced 2026-12-17 by the regenerated
            // model's own measurement (plans/2026-12-17-model-regen-14.md): the new
            // FBX's Idle1 minimum sits -0.0342 of height below its bind minimum in
            // Blender (the robe hem dips mid-take), so +0.065 m runtime (+6.5 in the
            // gate's native frame, ~+0.034 of his 190 native height) centres it.
            // Blender-derived; the CI gate's in-engine reading is the arbiter, as
            // with every entry in this table. Converted from +6.5 native to metres
            // 2026-12-17 (plans/2026-12-17-ground-offset-units-fix.md).
            ["anselm"] = 0.065f,
            // Ines (2026-12-16, PR #161): dead centre (+0.0004) on the original pack, but
            // the staff-rigidify re-export shifted her in-engine idle bake to a -0.0347
            // residual — just outside the +/-0.030 band — while every Blender-side bake
            // (bind, stored pose, all three idle takes) is bit-identical between the two
            // files: the Odette-family engine divergence again. +0.05 m runtime is
            // ~+0.029 of her height (+5.0 in the gate's native frame against her ~170
            // native height), landing the gate residual near -0.005; Hunter3D applies
            // the same offset at runtime, so her idle's lowest point rests on the
            // floor instead of sinking through it. Converted from +5.0 native to
            // metres 2026-12-17 (plans/2026-12-17-ground-offset-units-fix.md) - at
            // +5.0 the runtime added five metres and she never appeared in battle.
            ["ines"] = 0.05f,
            // Odette (2026-12-16, PR #164): the Odette-family engine divergence in its
            // purest form. Her FBX is file-side clean (PR #162: clusters == BindPose,
            // weights clean, Blender-side LBS min -0.0045 m), and the in-engine probe
            // (OdetteGroundingProbe, plans/2026-12-16-odette-grounding-probe.md) shows
            // the prefab's own bone transforms + bindposes reproducing the true pose
            // on CPU (culprit verts at -0.094 native) while Unity's skinned bake drops
            // a 166-vert mixamorig:RightLeg-dominant subset (worst family verts
            // 386-446, weights RightLeg 0.645 / RightFoot 0.355) up to 9.33 native
            // below its CPU positions, pinning her Idle1 minimum at -9.4228 at every
            // frac. No FBX edit repairs a bake that disagrees with its own inputs, so
            // the measured offset compensates: +9.42 native zeroes the gate residual
            // (-0.0496 -> ~0.000, band untouched); Hunter3D applies the same offset at
            // runtime, so her idle's lowest point rests on the floor instead of
            // sinking through it.
            // Replaced 2026-12-17 (model regen, plans/2026-12-17-model-regen-14.md):
            // the +9.42 above compensated the OLD pack's bake-dropped hem subset. Her
            // regenerated FBX (the royal-purple redesign) measures -0.0478 of height
            // in Blender (her feather train dips in Idle1), so +0.091 m runtime
            // (+9.1 in the gate's native frame, ~+0.048 of her 190 native height)
            // centres it. The new pack's in-engine bake is a different mesh; CI's
            // gate reading arbitrates, as with every entry here. Converted from +9.1
            // native to metres the same day (plans/2026-12-17-ground-offset-units-fix.md)
            // - at +9.1 the runtime added nine metres and she never appeared in battle.
            ["odette"] = 0.091f,
            // Silas's -13.88 entry (2026-12-16, PR #164) is removed 2026-12-17 (model
            // regen, plans/2026-12-17-model-regen-14.md): it compensated his OLD FBX's
            // stored-pose bake dropping an origin vert to -13.0905. His regenerated
            // FBX measures -0.0007 of height in Blender — no phantom vert, nothing to
            // compensate. If the new pack's in-engine bake diverges, the replacement
            // entry is derived from the gate's own residual, not this history.
            // Ines (-0.043) and Calla (+0.02) entries removed 2026-12-15: they were added
            // from the Blender rest-pose sweep, but in-engine (stored pose - the quantity
            // the game and the gate ground by) both sit dead centre with no offset at all
            // (Ines +0.0004, Calla -0.0023 of height vs the +/-0.030 band). The entries
            // were metre-scale no-ops fixing non-defects; see the units plan above.
        };

        /// <summary>Per-model multiplier on Hunter3D's normalized scale (1 when unlisted).</summary>
        public static float BodyScaleOf(string id) => id != null && BodyScales.TryGetValue(ModelId(id), out var s) ? s : 1f;

        /// <summary>Per-model ground nudge in runtime metres (the frame of Hunter3D's Renderer.bounds; 0 when unlisted). The gate/probe native frame is 100x this - they convert at their point of use.</summary>
        public static float GroundOffsetOf(string id) => id != null && GroundOffsets.TryGetValue(ModelId(id), out var y) ? y : 0f;

        /// <summary>Rig settings for a model id (or a hunter id), or null for older models.</summary>
        public static Rig RigOf(string id) => id != null && Rigs.TryGetValue(ModelId(id), out var r) ? r : null;

        /// <summary>Older model folder under Resources/Models, or null (rig models have none).</summary>
        public static string Folder(string id) => id != null && All.TryGetValue(id, out var e) ? e.Folder : null;

        /// <summary>Resources path without extension: Models/Hunters/eira for a rig prefab (every hunter is one now).</summary>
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
