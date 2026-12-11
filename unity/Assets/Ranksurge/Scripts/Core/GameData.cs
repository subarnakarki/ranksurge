using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    public sealed class HunterData
    {
        public string id, name, weapon, role, glow, title, lore;
        /// <summary>How the hunter looks, for portraits and the profile page.</summary>
        public string look = "";
        /// <summary>Null for the player hunter (Kai).</summary>
        public HunterRank? rank;
        public bool isPlayer;
        public double spd, crit = 0.12, hpMul = 1, defMul = 1;
        public StatBlock baseStats; // player only
        public SkillDef[] skills;
        public string RankLabel => isPlayer ? "B" : rank.ToString();
    }

    public sealed class MonsterData
    {
        public string id, name, glow;
        public double hp, atk, def, spd;
        public SkillDef[] skills;
    }

    public sealed class DistrictData
    {
        public string id, name, rank;
        public string[] pool;
        public string bossMonsterId, bossName;
        public string blurb;
    }

    /// <summary>
    /// Content and formulas, ported 1:1 from packages/battle/src/data.ts. Numbers are balance data.
    /// Ids are stable; display names may change after name checks, so UI shows names, never ids.
    /// Unity-side additions (status effects, descriptions, lore) are marked and switch off for parity runs.
    /// </summary>
    public static class GameData
    {
        public static readonly Dictionary<HunterRank, StatBlock> RankBase = new Dictionary<HunterRank, StatBlock>
        {
            { HunterRank.D, new StatBlock(900, 92, 40, 0, 0) },
            { HunterRank.C, new StatBlock(1050, 106, 48, 0, 0) },
            { HunterRank.B, new StatBlock(1250, 122, 56, 0, 0) },
            { HunterRank.A, new StatBlock(1500, 142, 64, 0, 0) },
            { HunterRank.S, new StatBlock(1800, 166, 72, 0, 0) },
        };

        static SkillDef S(SkillSlot slot, string name, SkillKind kind, string fx, double mult = 0, double value = 0, double shieldValue = 0,
            double push = 0, int cd = 0, bool ranged = false, string desc = "", params StatusApply[] st)
            => new SkillDef { slot = slot, name = name, kind = kind, fx = fx, mult = mult, value = value, shieldValue = shieldValue, push = push, cooldown = cd, ranged = ranged, description = desc, statuses = st ?? Array.Empty<StatusApply>() };

        const SkillSlot B = SkillSlot.Basic, K = SkillSlot.Skill, U = SkillSlot.Ultimate;

        public static readonly Dictionary<string, HunterData> Hunters = new Dictionary<string, HunterData>
        {
            // Kai, approved redesign 2026-12-10: chain blade, gold surge, ultimate Tether Storm.
            ["kai"] = new HunterData
            {
                id = "kai", name = "Kai", isPlayer = true, weapon = "Chain blade", role = "Damage dealer", glow = "#F5B83D",
                title = "Ascendant Vanguard", lore = "A B-Rank Kaelport hunter who turns surge-lit chain into cages of light.", look = "Dark hair, a gold-lit chain blade and a guild jacket worn open.",
                spd = 108, crit = 0.25, baseStats = new StatBlock(1000, 125, 50, 0, 0),
                skills = new[]
                {
                    S(B, "Chain Lash", SkillKind.Single, "chain", mult: 1, desc: "Whips the chain blade at one enemy."),
                    S(K, "Surge Hook", SkillKind.Single, "surge-hook", mult: 2.3, cd: 3, desc: "Hooks one enemy with surge chain. Lowers its defense for 2 turns.",
                        st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Tether Storm", SkillKind.All, "tether-storm", mult: 1.7, desc: "A 360° storm of molten-gold chain hits every enemy, with a 40% chance to bind (stun) each.",
                        st: new StatusApply(StatusId.Stun, 1, 0.4)),
                },
            },
            ["toma"] = new HunterData
            {
                id = "toma", name = "Bram Okoro", rank = HunterRank.D, weapon = "Gauntlets", role = "Bruiser, shields", glow = "#FB923C", spd = 100, hpMul = 1.15,
                title = "Dockside Breaker", lore = "A harbor crane operator who punched his way onto the guild roster.", look = "Broad shoulders, close-cropped hair and a grin, in a hi-vis dock jacket with iron gauntlets.",
                skills = new[]
                {
                    S(B, "Jab", SkillKind.Single, "punch", mult: 1, desc: "A quick gauntlet strike."),
                    S(K, "Iron Body", SkillKind.Shield, "shield", value: 0.14, cd: 4, desc: "Shields every ally."),
                    S(U, "Meteor Fist", SkillKind.Single, "meteor-fist", mult: 3.2, desc: "A crushing blow with a 50% chance to stun.", st: new StatusApply(StatusId.Stun, 1, 0.5)),
                },
            },
            ["lio"] = new HunterData
            {
                id = "lio", name = "Lio Hart", rank = HunterRank.C, weapon = "Bow", role = "Lightning, slows", glow = "#FACC15", spd = 112,
                title = "Rooftop Sentinel", lore = "Watches the skyline for breach flashes and is always first to fire.", look = "Messy blond hair, green eyes and goggles pushed up, in a hooded ranger coat with a longbow.",
                skills = new[]
                {
                    S(B, "Arrow", SkillKind.Single, "arrow", mult: 1, ranged: true, desc: "A precise shot."),
                    S(K, "Volt Arrow", SkillKind.Single, "volt-arrow", mult: 1.8, push: 20, cd: 3, ranged: true, desc: "A charged arrow that knocks back the turn meter by 20%."),
                    S(U, "Thunder Rain", SkillKind.All, "thunder-rain", mult: 1.3, desc: "Lightning arrows rain on every enemy."),
                },
            },
            ["jax"] = new HunterData
            {
                id = "jax", name = "Jax Rivera", rank = HunterRank.C, weapon = "Staff", role = "Fire damage", glow = "#F97316", spd = 98,
                title = "Furnace Adept", lore = "Learned to channel heat in the foundries of the industrial ward.", look = "Slicked-back hair, a soot smudge on one cheek and welding goggles around the neck, in a forge coat.",
                skills = new[]
                {
                    S(B, "Ember Shot", SkillKind.Single, "fire", mult: 1, ranged: true, desc: "A bolt of flame."),
                    S(K, "Fireball", SkillKind.All, "fireball", mult: 0.9, cd: 3, desc: "Hits every enemy and sets them burning for 2 turns.", st: new StatusApply(StatusId.Burn, 2)),
                    S(U, "Meteor", SkillKind.All, "meteor", mult: 1.9, desc: "Calls down a blazing meteor on every enemy."),
                },
            },
            ["mina"] = new HunterData
            {
                id = "mina", name = "Narae Seol", rank = HunterRank.B, weapon = "Staff", role = "Healer", glow = "#34D399", spd = 104,
                title = "Verdant Mender", lore = "A field medic whose jade staff hums when allies are hurt.", look = "Long braid, warm brown eyes and a jade-tipped staff, in a field medic's hoodie.",
                skills = new[]
                {
                    S(B, "Spirit Bolt", SkillKind.Single, "spirit", mult: 0.85, ranged: true, desc: "A bolt of jade spirit light."),
                    S(K, "Mend", SkillKind.Heal, "heal", value: 0.12, cd: 3, desc: "Heals every ally."),
                    S(U, "Sanctuary", SkillKind.Heal, "sanctuary", value: 0.3, shieldValue: 0.12, desc: "Heals and shields every ally, and raises their attack for 2 turns.",
                        st: new StatusApply(StatusId.AtkUp, 2, 1, true)),
                },
            },
            ["doha"] = new HunterData
            {
                id = "doha", name = "Gunho Pyo", rank = HunterRank.B, weapon = "Tower shield", role = "Tank, shields", glow = "#FBBF24", spd = 92, hpMul = 1.4, defMul = 1.4,
                title = "Hexwall Guardian", lore = "A former riot officer whose shield projects a wall of honeycomb light.", look = "Steady eyes behind a tower shield, in heavy guard armor.",
                skills = new[]
                {
                    S(B, "Shield Bash", SkillKind.Single, "punch", mult: 0.9, desc: "Slams one enemy with the shield."),
                    S(K, "Bulwark", SkillKind.Shield, "shield", value: 0.18, cd: 4, desc: "Shields every ally."),
                    S(U, "Titan Wall", SkillKind.Shield, "titan-wall", value: 0.3, mult: 0.8, desc: "A huge team shield, then a shockwave that hits every enemy."),
                },
            },
            ["aya"] = new HunterData
            {
                id = "aya", name = "Aya Fuyuno", rank = HunterRank.A, weapon = "Lance", role = "Ice, slows", glow = "#67E8F9", spd = 110,
                title = "Frostline Lancer", lore = "Her lance leaves frost on the air long after the thrust.", look = "Long silver-blue hair cut straight across, ice-blue eyes and a fur-collared navy coat.",
                skills = new[]
                {
                    S(B, "Frost Thrust", SkillKind.Single, "ice", mult: 1, desc: "An icy thrust."),
                    S(K, "Glacial Lance", SkillKind.Single, "ice-lance", mult: 2, push: 30, cd: 3, desc: "Pierces one enemy and knocks back its turn meter by 30%."),
                    S(U, "Absolute Zero", SkillKind.All, "blizzard", mult: 1.5, push: 25, desc: "Freezes every enemy and knocks back their turn meters by 25%."),
                },
            },
            ["yuna"] = new HunterData
            {
                id = "yuna", name = "Yuna Mori", rank = HunterRank.A, weapon = "Katana", role = "Single-target burst", glow = "#F43F5E", spd = 115, crit = 0.25,
                title = "Crimson Edge", lore = "Draws and sheathes before the echo knows it has been cut.", look = "Black high ponytail tied with a red ribbon, sharp crimson eyes and a dark coat lined in red.",
                skills = new[]
                {
                    S(B, "Draw Cut", SkillKind.Single, "slash", mult: 1.1, desc: "A lightning-fast draw cut."),
                    S(K, "Crimson Arc", SkillKind.All, "crimson-arc", mult: 1, cd: 3, desc: "A wide arc that hits every enemy and lowers defense for 1 turn.", st: new StatusApply(StatusId.DefDown, 1)),
                    S(U, "Thousand Petals", SkillKind.Single, "petals", mult: 4, desc: "A storm of crimson cuts on one enemy."),
                },
            },
            ["sera"] = new HunterData
            {
                id = "sera", name = "Sera Vance", rank = HunterRank.S, weapon = "Sword", role = "Lightning damage", glow = "#22D3EE", spd = 118, crit = 0.2,
                title = "Stormcrown Duelist", lore = "An S-Rank prodigy who calls lightning down the length of her blade.", look = "Short silver hair, pale blue eyes and a white guild coat, sword raised into the storm.",
                skills = new[]
                {
                    S(B, "Flash", SkillKind.Single, "volt", mult: 1.2, desc: "A blink-fast lightning slash."),
                    S(K, "Arc Storm", SkillKind.All, "arc-storm", mult: 1.2, cd: 3, desc: "Chain lightning jumps between every enemy."),
                    S(U, "Heaven's Verdict", SkillKind.All, "verdict", mult: 2.4, desc: "A pillar of lightning strikes every enemy, with a 25% chance to stun.", st: new StatusApply(StatusId.Stun, 1, 0.25)),
                },
            },
            // Unity-side additions (Dec 11): five new hunters for the recruit portal, one per rank.
            ["haru"] = new HunterData
            {
                id = "haru", name = "Haru Kagami", rank = HunterRank.S, weapon = "Greatsword", role = "Fire burst", glow = "#FF6B35", spd = 106, crit = 0.2,
                title = "Sunforged Blade", lore = "Carries a greatsword quenched in a breach core. The air shimmers whenever it is drawn.", look = "Wild dark red hair with ember tips, a scar under one eye and a high-collared black coat.",
                skills = new[]
                {
                    S(B, "Ember Cleave", SkillKind.Single, "slash", mult: 1.15, desc: "A heavy, burning cut."),
                    S(K, "Solar Flare", SkillKind.All, "fireball", mult: 1, cd: 3, desc: "A wave of flame hits every enemy and sets them burning for 2 turns.", st: new StatusApply(StatusId.Burn, 2)),
                    S(U, "Supernova", SkillKind.All, "meteor", mult: 2.3, desc: "The blade bursts like a star, hitting every enemy and lowering their defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                },
            },
            ["rin"] = new HunterData
            {
                id = "rin", name = "Rin Asagiri", rank = HunterRank.A, weapon = "Twin daggers", role = "Assassin", glow = "#A78BFA", spd = 122, crit = 0.3,
                title = "Static Shade", lore = "Moves between lightning flashes. Most targets never see her twice.", look = "Violet bob swept over one eye and a dark mask over the lower face, twin daggers ready.",
                skills = new[]
                {
                    S(B, "Twin Fang", SkillKind.Single, "slash", mult: 1, desc: "Two fast cuts on one enemy."),
                    S(K, "Static Step", SkillKind.Single, "volt", mult: 1.9, push: 25, cd: 3, desc: "Blinks through one enemy and knocks back its turn meter by 25%."),
                    S(U, "Raijin Dance", SkillKind.Single, "petals", mult: 3.8, desc: "A storm of crackling cuts on one enemy."),
                },
            },
            ["ines"] = new HunterData
            {
                id = "ines", name = "Ines Calder", rank = HunterRank.B, weapon = "Staff", role = "Support, shields", glow = "#93C5FD", spd = 106, hpMul = 1.1,
                title = "Rime Warden", lore = "A guild archivist who writes frost sigils in the air faster than most people talk.", look = "Hair pinned up in a bun, round glasses, a cream sweater and a long blue scarf.",
                skills = new[]
                {
                    S(B, "Frost Sigil", SkillKind.Single, "spirit", mult: 0.9, ranged: true, desc: "A sigil of cold light."),
                    S(K, "Rime Ward", SkillKind.Shield, "shield", value: 0.14, cd: 3, desc: "Shields every ally and raises their attack for 2 turns.", st: new StatusApply(StatusId.AtkUp, 2, 1, true)),
                    S(U, "Glacier Bloom", SkillKind.All, "blizzard", mult: 1.2, push: 20, desc: "Ice blooms under every enemy and knocks back their turn meters by 20%."),
                },
            },
            ["dex"] = new HunterData
            {
                id = "dex", name = "Dex Nakamura", rank = HunterRank.C, weapon = "Rail rifle", role = "Ranged, breaks armor", glow = "#38BDF8", spd = 104,
                title = "Skyline Gunner", lore = "Built his rail rifle from salvaged tram parts and tunes it by ear.", look = "Short black hair, a comms earpiece and a slate tech jacket, rail rifle on the shoulder.",
                skills = new[]
                {
                    S(B, "Railshot", SkillKind.Single, "arrow", mult: 1, ranged: true, desc: "A charged slug at one enemy."),
                    S(K, "Overcharge", SkillKind.Single, "volt-arrow", mult: 1.7, push: 15, cd: 3, ranged: true, desc: "Pierces one enemy and lowers its defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Ion Barrage", SkillKind.All, "thunder-rain", mult: 1.4, desc: "Rains charged rounds on every enemy."),
                },
            },
            ["pip"] = new HunterData
            {
                id = "pip", name = "Pip Lowell", rank = HunterRank.D, weapon = "Dagger", role = "Scout, weakens", glow = "#7DD3FC", spd = 112,
                title = "Snowline Scout", lore = "The youngest runner in the guild, and the best at finding a breach's weak spot.", look = "Ginger hair under a sky-blue knit cap, freckles and a puffer jacket two sizes too big.",
                skills = new[]
                {
                    S(B, "Quick Stab", SkillKind.Single, "slash", mult: 0.95, desc: "A quick stab."),
                    S(K, "Frostbite", SkillKind.Single, "ice", mult: 1.5, cd: 3, desc: "A freezing cut that lowers one enemy's defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Whiteout", SkillKind.All, "blizzard", mult: 1.1, push: 20, desc: "A blinding flurry hits every enemy and knocks back their turn meters by 20%."),
                },
            },
            // Unity-side additions (Dec 11, later): three hunters who arrived with the Hollow Sun.
            ["eira"] = new HunterData
            {
                id = "eira", name = "Eira Solberg", rank = HunterRank.S, weapon = "Glaive", role = "Frost, stuns", glow = "#BAE6FD", spd = 112, crit = 0.18,
                title = "Winter Corona", lore = "She walked out of the Hollow Sun's first frost and has kept the cold with her ever since.", look = "Long white hair under an ice circlet, pale blue eyes and a white robe with gold trim.",
                skills = new[]
                {
                    S(B, "Rime Arc", SkillKind.Single, "ice", mult: 1.15, desc: "A sweeping cut that leaves frost behind."),
                    S(K, "Frozen Orbit", SkillKind.All, "blizzard", mult: 1, push: 20, cd: 3, desc: "Ice circles the field, hitting every enemy and knocking back their turn meters by 20%."),
                    S(U, "Corona Freeze", SkillKind.All, "ice-lance", mult: 2.2, desc: "A ring of ice spears hits every enemy, with a 30% chance to stun each.", st: new StatusApply(StatusId.Stun, 1, 0.3)),
                },
            },
            ["teo"] = new HunterData
            {
                id = "teo", name = "Teo Marlow", rank = HunterRank.A, weapon = "Gauntlets", role = "Bruiser, breaks armor", glow = "#FB7185", spd = 98, hpMul = 1.25, defMul = 1.15,
                title = "Ember Anvil", lore = "A smith from the observatory quarter who beats breach iron into shape with his bare fists.", look = "Curly hair under a red bandana, a scar over one brow and forge-red gauntlets.",
                skills = new[]
                {
                    S(B, "Hammer Fist", SkillKind.Single, "punch", mult: 1, desc: "A heavy two-handed blow."),
                    S(K, "Fault Line", SkillKind.All, "slam", mult: 0.9, cd: 3, desc: "Splits the ground under every enemy and lowers their defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Molten Anvil", SkillKind.Single, "meteor-fist", mult: 3.4, desc: "Brings both fists down on one enemy, with a 50% chance to stun.", st: new StatusApply(StatusId.Stun, 1, 0.5)),
                },
            },
            ["suki"] = new HunterData
            {
                id = "suki", name = "Suki Amano", rank = HunterRank.B, weapon = "Staff", role = "Healer, attack up", glow = "#C4B5FD", spd = 110,
                title = "Tempest Chorus", lore = "Sings to the storms over the bay, and the storms have started singing back.", look = "Lavender twin tails, violet eyes and white headphones, with a star pin on a lilac coat.",
                skills = new[]
                {
                    S(B, "Static Note", SkillKind.Single, "volt", mult: 0.85, desc: "A crackling note at one enemy."),
                    S(K, "Rain Song", SkillKind.Heal, "heal", value: 0.11, cd: 3, desc: "Heals every ally and raises their attack for 2 turns.", st: new StatusApply(StatusId.AtkUp, 2, 1, true)),
                    S(U, "Eye of the Storm", SkillKind.Heal, "sanctuary", value: 0.26, shieldValue: 0.1, desc: "Heals and shields every ally."),
                },
            },
        };

        public static readonly Dictionary<string, MonsterData> Monsters = new Dictionary<string, MonsterData>
        {
            ["goblin"] = new MonsterData { id = "goblin", name = "Goblin", glow = "#84CC16", hp = 620, atk = 78, def = 28, spd = 96, skills = new[] { S(B, "Club", SkillKind.Single, "claw", mult: 1) } },
            ["wolf"] = new MonsterData { id = "wolf", name = "Breach Wolf", glow = "#F97316", hp = 560, atk = 88, def = 22, spd = 116, skills = new[] { S(B, "Bite", SkillKind.Single, "claw", mult: 1) } },
            ["ant"] = new MonsterData { id = "ant", name = "Hive Soldier", glow = "#A3E635", hp = 760, atk = 94, def = 46, spd = 104, skills = new[] { S(B, "Mandible", SkillKind.Single, "claw", mult: 1), S(K, "Acid Spit", SkillKind.Single, "acid", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            ["golem"] = new MonsterData { id = "golem", name = "Stone Golem", glow = "#A8A29E", hp = 1150, atk = 82, def = 80, spd = 82, skills = new[] { S(B, "Slam", SkillKind.Single, "slam", mult: 1), S(K, "Quake", SkillKind.All, "slam", mult: 0.7, cd: 3, st: new StatusApply(StatusId.Stun, 1, 0.2)) } },
            ["orc"] = new MonsterData { id = "orc", name = "Red Orc", glow = "#EF4444", hp = 1000, atk = 110, def = 58, spd = 98, skills = new[] { S(B, "Cleave", SkillKind.Single, "slash", mult: 1), S(K, "War Sweep", SkillKind.All, "slash", mult: 0.8, cd: 3) } },
            ["demon"] = new MonsterData { id = "demon", name = "Rift Imp", glow = "#C026D3", hp = 860, atk = 120, def = 48, spd = 112, skills = new[] { S(B, "Hex", SkillKind.Single, "hell", mult: 1, ranged: true), S(K, "Hellfire", SkillKind.All, "hell", mult: 0.8, cd: 3, st: new StatusApply(StatusId.Burn, 2)) } },
            // Unity-side additions: the Hollow Sun's creatures.
            ["wraith"] = new MonsterData { id = "wraith", name = "Eclipse Wraith", glow = "#93C5FD", hp = 780, atk = 106, def = 42, spd = 120, skills = new[] { S(B, "Cold Touch", SkillKind.Single, "spirit", mult: 1, ranged: true), S(K, "Frost Wail", SkillKind.All, "blizzard", mult: 0.75, push: 15, cd: 3, st: new StatusApply(StatusId.DefDown, 1)) } },
            ["drake"] = new MonsterData { id = "drake", name = "Starfall Drake", glow = "#FDBA74", hp = 1040, atk = 110, def = 54, spd = 100, skills = new[] { S(B, "Rake", SkillKind.Single, "claw", mult: 1), S(K, "Starfire Breath", SkillKind.All, "fireball", mult: 0.85, cd: 3, st: new StatusApply(StatusId.Burn, 2)) } },
        };

        /// <summary>Bosses and echoes without an all-enemy attack gain this one.</summary>
        public static readonly SkillDef Rampage = new SkillDef { slot = SkillSlot.Skill, name = "Rampage", kind = SkillKind.All, mult = 0.9, cooldown = 3, fx = "rampage", description = "Hits every enemy." };

        public static readonly DistrictData[] Districts =
        {
            new DistrictData { id = "old-market", name = "Old Market", rank = "E", pool = new[] { "goblin", "wolf" }, bossMonsterId = "goblin", bossName = "Goblin Warlord",
                blurb = "A breach tore open above the night bazaar. Goblins loot the stalls while breach wolves prowl the canals." },
            new DistrictData { id = "harbor-7", name = "Harbor 7", rank = "D", pool = new[] { "wolf", "goblin", "ant" }, bossMonsterId = "wolf", bossName = "Moonfang Alpha" },
            new DistrictData { id = "subway-9", name = "Subway Line 9", rank = "C", pool = new[] { "ant", "wolf" }, bossMonsterId = "ant", bossName = "Hive Knight" },
            new DistrictData { id = "skyline", name = "Skyline Towers", rank = "B", pool = new[] { "golem", "ant" }, bossMonsterId = "golem", bossName = "Iron Colossus" },
            new DistrictData { id = "red-spire", name = "Red Spire", rank = "A", pool = new[] { "orc", "golem" }, bossMonsterId = "orc", bossName = "Crimson Warlord" },
            new DistrictData { id = "rift-core", name = "Rift Core", rank = "S", pool = new[] { "demon", "orc" }, bossMonsterId = "demon", bossName = "Rift Sovereign" },
            // Unity-side addition: the seventh district, opened by closing the Rift Core.
            new DistrictData { id = "hollow-sun", name = "Hollow Sun", rank = "SS", pool = new[] { "wraith", "drake", "wraith" }, bossMonsterId = "drake", bossName = "Eclipse Wyrm",
                blurb = "Closing the Rift Core cracked the sky. A black sun hangs over the old observatory, and wraiths drift down from it." },
        };

        public const int BreachesPerDistrict = 4;

        /// <summary>Unity-side addition: each hunter's and monster's type. Echoes keep their monster's type.</summary>
        public static readonly Dictionary<string, Affinity> AffinityOf = new Dictionary<string, Affinity>
        {
            ["kai"] = Affinity.Surge,
            ["toma"] = Affinity.Ember, ["jax"] = Affinity.Ember, ["yuna"] = Affinity.Ember,
            ["aya"] = Affinity.Frost, ["doha"] = Affinity.Frost, ["mina"] = Affinity.Frost,
            ["lio"] = Affinity.Storm, ["sera"] = Affinity.Storm,
            ["haru"] = Affinity.Ember, ["rin"] = Affinity.Storm, ["ines"] = Affinity.Frost, ["dex"] = Affinity.Storm, ["pip"] = Affinity.Frost,
            ["eira"] = Affinity.Frost, ["teo"] = Affinity.Ember, ["suki"] = Affinity.Storm,
            ["goblin"] = Affinity.Frost, ["wolf"] = Affinity.Ember, ["ant"] = Affinity.Storm,
            ["golem"] = Affinity.Frost, ["orc"] = Affinity.Ember, ["demon"] = Affinity.Storm,
            ["wraith"] = Affinity.Frost, ["drake"] = Affinity.Ember,
        };

        /// <summary>Type of a hunter or monster id, or of a roster key ("echo:goblin").</summary>
        public static Affinity TypeOf(string id)
        {
            if (id != null && id.StartsWith("echo:")) id = id.Substring(5);
            return id != null && AffinityOf.TryGetValue(id, out var a) ? a : Affinity.Surge;
        }

        /// <summary>Hunters whose role marks them as front-liners. Enemies aim at them more often.</summary>
        public static bool IsGuard(string hunterId) =>
            Hunters.TryGetValue(hunterId, out var h) && (h.role.Contains("Tank") || h.role.Contains("Bruiser"));

        /// <summary>Player rank from level: E 1-9, D 10-19, C 20-29, B 30-39, A 40-49, S 50+.</summary>
        public static string RankOf(int level) => level >= 50 ? "S" : level >= 40 ? "A" : level >= 30 ? "B" : level >= 20 ? "C" : level >= 10 ? "D" : "E";

        public static int XpToNext(int level) => 70 + level * 65;
        public const int StatPointsPerLevel = 5;

        public static StatBlock HunterStats(string id, int level, int stars = 1, StatPoints? points = null)
        {
            if (!Hunters.TryGetValue(id, out var h)) throw new RulesException("Unknown hunter: " + id);
            if (h.isPlayer)
            {
                double k = 1 + 0.085 * (level - 1);
                var p = points ?? new StatPoints();
                var b = h.baseStats;
                return new StatBlock(
                    b.hp * k + p.vit * 42,
                    b.atk * k + p.str * 3.2,
                    b.def * k + p.vit * 1.8,
                    h.spd + Math.Floor(level / 8.0) + p.agi * 0.35,
                    h.crit + p.agi * 0.0025);
            }
            var rb = RankBase[h.rank.Value];
            double kk = (1 + 0.09 * (level - 1)) * (1 + 0.08 * (stars - 1));
            // Ascension passives (Unity-side): sturdier from 3 stars, harder-hitting once awakened at 6.
            double hpDef = stars >= Ascension.HardenedAt ? 1 + Ascension.HardenedBonus : 1;
            double atk = stars >= Ascension.AwakenAt ? 1 + Ascension.AwakenedAtkBonus : 1;
            return new StatBlock(rb.hp * kk * h.hpMul * hpDef, rb.atk * kk * atk, rb.def * kk * h.defMul * hpDef, h.spd, h.crit);
        }

        /// <summary>Enemy growth per breach level (L = level - 1). Tuned against the campaign target.</summary>
        public const double HpLin = 0.23, HpQuad = 0.01, AtkLin = 0.24, AtkQuad = 0.01, DefLin = 0.12, AtkMult = 1.25;

        public static StatBlock MonsterStats(string id, int level, bool boss = false, bool echo = false, int echoTier = 1)
        {
            if (!Monsters.TryGetValue(id, out var m)) throw new RulesException("Unknown monster: " + id);
            double L = level - 1;
            double k = echo ? (1 + 0.1 * L) * 1.25 * EchoRank.StatMult(echoTier) : 1 + HpLin * L + HpQuad * L * L;
            double ka = echo ? k : 1 + AtkLin * L + AtkQuad * L * L;
            double kd = echo ? k : 1 + DefLin * L;
            double bh = boss ? 3.2 : 1, ba = boss ? 1.3 : 1, bd = boss ? 1.15 : 1;
            return new StatBlock(
                m.hp * k * bh,
                m.atk * ka * ba * AtkMult,
                m.def * kd * bd,
                m.spd + (echo ? 0 : Math.Min(14, level * 0.6)),
                0.12);
        }

        /// <summary>Breach level used for enemy scaling: 1 for Old Market breach 1, 24 for the Rift Core boss, 28 for the Hollow Sun boss.</summary>
        public static int BreachLevel(int district, int breach) => district * BreachesPerDistrict + breach + 1;

        public static string UnitName(string key)
        {
            if (key == "kai") return Hunters["kai"].name;
            if (key.StartsWith("echo:")) { var id = key.Substring(5); return (Monsters.TryGetValue(id, out var m) ? m.name : id) + " Echo"; }
            return Hunters.TryGetValue(key, out var h) ? h.name : key;
        }
    }
}
