using System.Collections.Generic;
using Ranksurge.Core;

namespace Ranksurge.Game
{
    /// <summary>
    /// The real 3D monster and boss models (Meshy API batch, 2026-12-14;
    /// plans/2026-12-14-monster-model-import.md). Keys are model folder names under
    /// Assets/Ranksurge/Models/Monsters/: regular monsters use their GameData id,
    /// bosses use "boss-" + id. Every model carries the same standard clip library
    /// as the hunters (Attack / DoubleCombo / TripleCombo in the skill slots), so
    /// there is no per-model rig table — a model is either in the set or it isn't.
    ///
    /// Coverage: regulars demon, drake, goblin, golem, orc, wolf, wraith plus the
    /// Old Market locals stallskulk, lurker, strongbox and the Harbor 7 local
    /// dockfang and the Skyline Towers local rivetling and the Hollow Sun local
    /// orrery; bosses
    /// boss-ant, boss-demon, boss-drake, boss-goblin, boss-golem, boss-orc,
    /// boss-wolf (the minions batch, 2026-12-15; plans/2026-12-15-monster-minions-import.md).
    /// The per-stage monsters pilot (2026-12-21; plans/2026-12-21-monster-ch1-pilot.md)
    /// added the three locals — the lurker is the first model rigged through the
    /// MCP server's quadruped route.
    /// Eight bodies Meshy's rigger refused are rigged and animated by hand
    /// (agent-tools/custom_rigs.py; plans/2026-12-22-custom-rigged-monsters.md):
    /// serpent, anchorback, broodling, emberwing, shardling, breachmaw, whelp and
    /// hive-soldier, which is the regular ant's model.
    /// Every model's Dead clip is its own (agent-tools/monster_deaths.py).
    /// </summary>
    public static class MonsterModels
    {
        static readonly HashSet<string> Models = new HashSet<string>
        {
            "demon", "drake", "goblin", "golem", "orc", "wolf", "wraith",
            "stallskulk", "lurker", "strongbox", "dockfang", "rivetling", "orrery",
            "serpent", "anchorback", "broodling", "hive-soldier", "emberwing", "shardling", "breachmaw", "whelp",
            "boss-ant", "boss-demon", "boss-drake", "boss-goblin", "boss-golem", "boss-orc", "boss-wolf",
        };

        public static IEnumerable<string> Keys => Models;

        public static bool Has(string key) => key != null && Models.Contains(key);

        public static bool IsBossKey(string key) => key != null && key.StartsWith("boss-");

        /// <summary>
        /// How fast the Dead clip plays. A boss gets its whole death at the speed it was animated; everything else is
        /// hurried along so waves keep moving. The body is down, or gone, by frame 67 of 89 (agent-tools/author_deaths.py).
        /// </summary>
        public static float DeathSpeed(string key) => IsBossKey(key) ? 1f : 1.6f;

        /// <summary>Seconds the Dead clip plays before the dissolve starts.</summary>
        public static float DeathFall(string key) => 67f / 30f / DeathSpeed(key);

        /// <summary>The model key for a unit: the boss model when this is a boss (or an
        /// Echo of one) and one exists, else the regular model (the regular ant's is the
        /// hive soldier), else the boss model as a fallback, else null.</summary>
        public static string KeyFor(string id, bool boss)
        {
            if (boss && Models.Contains("boss-" + id)) return "boss-" + id;
            if (id == "ant") return "hive-soldier";     // its GameData name; saves and Echoes keep the id
            if (Models.Contains(id)) return id;
            return Models.Contains("boss-" + id) ? "boss-" + id : null;
        }

        /// <summary>How tall the model with this key stands in battle (BattleLayout), for captures and size checks.</summary>
        public static float HeightFor(string key)
        {
            string id = key == "hive-soldier" ? "ant" : IsBossKey(key) ? key.Substring(5) : key;
            return BattleLayout.HeightOf(new UnitState { side = Side.Enemy, kind = UnitKind.Monster, boss = IsBossKey(key), defId = id });
        }

        public static string ResourcePath(string key) => "Models/Monsters/" + key;

        /// <summary>A weapon prop a boss model carries: the prop's name (a Models/Weapons source, set
        /// up by WeaponPropSetup like the hunters' props), the bone it rides on, whether it is worn on
        /// the back (upright, behind that bone, aligned to the model) instead of held, and its registered
        /// tip (the prop's farthest point along +Y at u = 1, measured by tools/models/make_boss_props.py).</summary>
        public readonly struct Prop
        {
            public readonly string Name, Bone;
            public readonly bool Back;
            public readonly float Tip;
            public Prop(string name, string bone, bool back, float tip) { Name = name; Bone = bone; Back = back; Tip = tip; }
        }

        /// <summary>Boss weapon props (plans/2026-12-19-meshy-models-new-art.md). Meshy's A-pose
        /// generation dropped the Goblin Warlord's cleaver and the Crimson Warlord's mace and banner,
        /// so they ride on bones as props: a prop on one bone cannot bend or stretch, unlike a weapon
        /// skinned into the mesh (CLAUDE.md rules 6 and 12). All three are Meshy generations from the bosses'
        /// art, fitted by tools/models/fit_prop.py (they replaced the low-poly make_boss_props.py builds). Bones are the boss rigs' own names
        /// (merge_monster.py keeps Meshy's names; on the 24-bone rig "Spine" is the chest).
        /// One regular monster carries a prop too: the Strongbox Brute's round shield, which his generated
        /// model lacks, on his left forearm (agent-tools/make_strongbox_shield.py).</summary>
        public static readonly Dictionary<string, Prop[]> Props = new Dictionary<string, Prop[]>
        {
            ["boss-goblin"] = new[] { new Prop("goblin-cleaver", "RightHand", false, 1.74f) },
            ["boss-orc"] = new[] { new Prop("orc-mace", "RightHand", false, 1.88f), new Prop("orc-banner", "Spine", true, 2.92f) },
            ["strongbox"] = new[] { new Prop("strongbox-shield", "LeftLowerArm", false, 0.894f) },
        };

        /// <summary>Every boss prop name, for WeaponPropSetup.</summary>
        public static IEnumerable<string> PropNames
        {
            get { foreach (var list in Props.Values) foreach (var p in list) yield return p.Name; }
        }

        public static Prop[] PropsOf(string key) => key != null && Props.TryGetValue(key, out var p) ? p : new Prop[0];

        /// <summary>Idle variants every monster model ships (Idle_02 / Idle_03 / Combat_Stance
        /// in the library), rotated by HunterIdle like the hunters'. Idle2 is NOT in the
        /// rotation: it is the same shared library take the hunters use, and on the biped
        /// monsters it shows the same back-arch stretch signature (measured height
        /// excursions, e.g. golem 2.34-&gt;2.99, boss-orc dipping 2.73-&gt;2.18);
        /// Idle1 and CombatIdle were verified stable-height and grounded for all 14
        /// monster models in Blender — plans/2026-12-15-qa-fix-all-idle2.md.</summary>
        public static readonly string[] Idles = { "Idle1", "CombatIdle" };

        /// <summary>The idle variants one model actually rotates in battle. boss-orc is
        /// the exception: the shared Idle1 take crushes THIS model to 2.13–2.25 against
        /// his CombatIdle's 2.76–2.80 (−24%), a hunched head-down pose the owner read as
        /// deformed on device (Red Spire 5-4, 2026-12-16), while the same take stays
        /// within ±7% on orc/boss-golem/demon/boss-drake. He rotates Idle + CombatIdle
        /// only (2.66 vs 2.76–2.80). The Idle1 clip stays in his pack; it is simply not
        /// slotted. Measured in plans/2026-12-16-device-fix-bossorc-kai.md.</summary>
        public static string[] IdlesFor(string key) => key == "boss-orc" ? BossOrcIdles : Idles;

        static readonly string[] BossOrcIdles = { "CombatIdle" };

        /// <summary>The clip in each skill slot. Every monster uses the standard set, except the Canal Lurker: his
        /// Attack take is a pounce of more than two body lengths, and his basic is a ranged spit, so he roars on the
        /// spot (plans/2026-12-23-model-tests-and-odette-stance.md).</summary>
        public static string SlotClip(string key, SkillSlot slot) =>
            key == "lurker" && slot == SkillSlot.Basic ? "Skill1" :
            slot == SkillSlot.Basic ? "Attack" : slot == SkillSlot.Ultimate ? "TripleCombo" : "DoubleCombo";

        /// <summary>Measured impact frames (seconds) of the standard slot clips — the same Meshy library
        /// clips, with the same measured values, as the hunters' shared API rig (HunterModels.Api).</summary>
        public static float ImpactDelay(SkillSlot slot) =>
            slot == SkillSlot.Basic ? 1.07f : slot == SkillSlot.Ultimate ? 0.77f : 0.63f;
    }
}
