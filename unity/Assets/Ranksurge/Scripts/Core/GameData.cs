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
        /// <summary>Kai's rank depends on the save (see Chrome.KeyRank and KaiPortraitRank); a save-free label shows his starting E.</summary>
        public string RankLabel => isPlayer ? "E" : rank.ToString();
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

        /// <summary>Sets a skill's kit extras (hits, meters, Marked bonus, chain) in place, for the 2026-12-20 hunters.</summary>
        static SkillDef X(SkillDef s, int hits = 0, double allyMeter = 0, double selfMeter = 0, double markedBonus = 0, double chainChance = 0, double chainShare = 0)
        {
            s.hits = hits; s.allyMeter = allyMeter; s.selfMeter = selfMeter; s.markedBonus = markedBonus; s.chainChance = chainChance; s.chainShare = chainShare;
            return s;
        }

        public static readonly Dictionary<string, HunterData> Hunters = new Dictionary<string, HunterData>
        {
            // Kai, approved redesign 2026-12-10: chain blade, gold surge, ultimate Tether Storm.
            // Boss-inherited rank looks, approved 2026-12-18 (plans/2026-12-19-kai-boss-inherited-ranks.md): each boss's
            // Echo leaves a visible trait on Kai's gear. The extra inherited abilities in that plan are not in the kit yet.
            ["kai"] = new HunterData
            {
                id = "kai", name = "Kai", isPlayer = true, weapon = "Chain blade", role = "Damage dealer", glow = "#F5B83D",
                title = "Ascendant Vanguard", lore = "A Kaelport rookie whose chain blade binds the Echo of every boss he beats. Each one leaves its mark on him.",
                look = "Black hair with a copper streak and amber eyes. Rank by rank, boss trophies cover his rookie jacket, up to a black-gold wyrm mantle under an eclipse.",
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
                    S(K, "Volt Arrow", SkillKind.Single, "volt-arrow", mult: 1.98, push: 20, cd: 3, ranged: true, desc: "A charged arrow that knocks back the turn meter by 20%."),
                    S(U, "Thunder Rain", SkillKind.All, "thunder-rain", mult: 1.43, desc: "Lightning arrows rain on every enemy."),
                },
            },
            ["jax"] = new HunterData
            {
                id = "jax", name = "Jax Rivera", rank = HunterRank.C, weapon = "Staff", role = "Fire damage", glow = "#F97316", spd = 98,
                title = "Furnace Adept", lore = "Learned to channel heat in the foundries of the industrial ward.", look = "Slicked-back black hair and a soot smudge on one cheek, in a heavy leather forge coat and apron.",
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
                id = "doha", name = "Gunho Pyo", rank = HunterRank.B, weapon = "Dome shield", role = "Tank, shields", glow = "#FBBF24", spd = 92, hpMul = 1.4, defMul = 1.4,
                title = "Hexwall Guardian", lore = "A former riot officer whose dome shield projects a wall of honeycomb light.", look = "Steady eyes behind a rounded dome shield, in heavy guard armor.",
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
                title = "Crimson Edge", lore = "Draws and sheathes before the echo knows it has been cut.", look = "Black high ponytail tied with a red ribbon, sharp crimson eyes and black leather armour with a red sash.",
                skills = new[]
                {
                    S(B, "Draw Cut", SkillKind.Single, "slash", mult: 1.1, desc: "A lightning-fast draw cut."),
                    S(K, "Crimson Arc", SkillKind.All, "crimson-arc", mult: 1.1, cd: 3, desc: "A wide arc that hits every enemy and lowers defense for 1 turn.", st: new StatusApply(StatusId.DefDown, 1)),
                    S(U, "Thousand Petals", SkillKind.Single, "petals", mult: 4.4, desc: "A storm of crimson cuts on one enemy."),
                },
            },
            ["sera"] = new HunterData
            {
                id = "sera", name = "Sera Vance", rank = HunterRank.S, weapon = "Sword", role = "Lightning damage", glow = "#22D3EE", spd = 118, crit = 0.2,
                title = "Stormcrown Duelist", lore = "An S-Rank prodigy who calls lightning down the length of her blade. She leads the Lantern House.", look = "Short silver hair, pale blue eyes and a white guild coat, sword raised into the storm.",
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
                title = "Static Shade", lore = "Moves between lightning flashes, her daggers wet with breach venom. Most targets never see her twice.", look = "Violet bob swept over one eye and a black hooded leather coat over a corset, twin daggers ready.",
                skills = new[]
                {
                    S(B, "Twin Fang", SkillKind.Single, "slash", mult: 1, desc: "Two fast cuts on one enemy that can poison it.", st: new StatusApply(StatusId.Poison, 2, 0.3)),
                    S(K, "Static Step", SkillKind.Single, "volt", mult: 1.9, push: 25, cd: 3, desc: "Blinks through one enemy and knocks back its turn meter by 25%."),
                    S(U, "Raijin Dance", SkillKind.Single, "arc-storm", mult: 3.8, desc: "A storm of crackling cuts on one enemy."),
                },
            },
            ["ines"] = new HunterData
            {
                id = "ines", name = "Ines Calder", rank = HunterRank.B, weapon = "Staff", role = "Support, shields", glow = "#93C5FD", spd = 106, hpMul = 1.1,
                title = "Rime Warden", lore = "A guild archivist who writes frost sigils in the air faster than most people talk.", look = "Hair pinned up in a bun, round glasses, a cream sweater and a long cream scarf.",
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
                    S(K, "Overcharge", SkillKind.Single, "volt-arrow", mult: 1.87, push: 15, cd: 3, ranged: true, desc: "Pierces one enemy and lowers its defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Ion Barrage", SkillKind.All, "thunder-rain", mult: 1.54, desc: "Rains charged rounds on every enemy."),
                },
            },
            ["pip"] = new HunterData
            {
                id = "pip", name = "Pip Lowell", rank = HunterRank.D, weapon = "Dagger", role = "Scout, weakens", glow = "#7DD3FC", spd = 112,
                title = "Snowline Scout", lore = "The youngest runner in the guild, and the best at finding a breach's weak spot.", look = "Ginger hair under a sky-blue knit cap, freckles and a puffer jacket two sizes too big.",
                skills = new[]
                {
                    S(B, "Quick Stab", SkillKind.Single, "slash", mult: 0.95, desc: "A quick stab."),
                    S(K, "Frostbite", SkillKind.Single, "ice", mult: 1.65, cd: 3, desc: "A freezing cut that lowers one enemy's defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Whiteout", SkillKind.All, "blizzard", mult: 1.21, push: 20, desc: "A blinding flurry hits every enemy and knocks back their turn meters by 20%."),
                },
            },
            // Unity-side additions (Dec 11, later): three more hunters.
            ["eira"] = new HunterData
            {
                id = "eira", name = "Eira Solberg", rank = HunterRank.S, weapon = "Glaive", role = "Frost, stuns", glow = "#BAE6FD", spd = 112, crit = 0.18,
                title = "Winter Corona", lore = "She walked out of the first breach's frost ten years ago and has kept the cold with her ever since.", look = "Long white hair under an ice circlet, pale blue eyes and a white robe with gold trim.",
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
                title = "Tempest Chorus", lore = "Sings to the storms over the bay, and the storms have started singing back. Her songs lull monsters into forgetting the fight.", look = "Lavender twin tails, violet eyes and white headphones, with a star pin on a lilac coat.",
                skills = new[]
                {
                    S(B, "Static Note", SkillKind.Single, "volt", mult: 0.85, desc: "A crackling note at one enemy that can charm it.", st: new StatusApply(StatusId.Charm, 1, 0.2)),
                    S(K, "Rain Song", SkillKind.Heal, "heal", value: 0.11, cd: 3, desc: "Heals every ally and raises their attack for 2 turns.", st: new StatusApply(StatusId.AtkUp, 2, 1, true)),
                    S(U, "Eye of the Storm", SkillKind.Heal, "sanctuary", value: 0.26, shieldValue: 0.1, desc: "Heals and shields every ally."),
                },
            },
            // The 20 hunters added with the painted card art (plans/hunters/new-hunters.md). No 3D models yet: they fight as sprite cards.
            ["diego"] = new HunterData
            {
                id = "diego", name = "Diego Salcedo", rank = HunterRank.A, weapon = "Hook swords", role = "DPS, burns", glow = "#EA580C", spd = 116, crit = 0.22,
                title = "Burnout Stuntman", lore = "A stunt driver who walked out of a burning film set with the props truck's hook swords, now very real.", look = "Olive-tan skin, dark brown eyes, cocky grin, thin scar through the left eyebrow, black undercut with a swept-back quiff.",
                skills = new[]
                {
                    S(B, "Burnout Hook", SkillKind.Single, "slash", mult: 1.1, desc: "A flaming hook at one enemy, sometimes setting it alight.", st: new StatusApply(StatusId.Burn, 1, 0.3)),
                    S(K, "Hook and Drift", SkillKind.All, "crimson-arc", mult: 1, cd: 3, desc: "A drifting arc of fire that burns every enemy.", st: new StatusApply(StatusId.Burn, 2)),
                    S(U, "Final Take", SkillKind.Single, "meteor-fist", mult: 4, desc: "A spinning stunt finish on one enemy that breaks its guard.", st: new StatusApply(StatusId.DefDown, 2)),
                },
            },
            ["tavita"] = new HunterData
            {
                id = "tavita", name = "Tavita Leota", rank = HunterRank.C, weapon = "War club", role = "Tank, team shields", glow = "#FDBA74", spd = 92, crit = 0.1, hpMul = 1.4, defMul = 1.3,
                title = "Velvet Rope Wall", lore = "The Red Spire bouncer who held a nightclub door against a Breach for forty minutes.", look = "Warm brown skin, kind dark eyes, calm half smile, black hair in a top knot, full beard, geometric tattoo bands around one forearm.",
                skills = new[]
                {
                    S(B, "Door Policy", SkillKind.Single, "slam", mult: 0.9, desc: "A club swing at one enemy. Enemies aim at him more often."),
                    S(K, "Not On the List", SkillKind.Shield, "shield", value: 0.16, cd: 4, desc: "Shields every ally."),
                    S(U, "Last Call", SkillKind.Shield, "titan-wall", mult: 0.8, value: 0.3, desc: "A huge team shield, then a fiery shockwave that burns every enemy.", st: new StatusApply(StatusId.Burn, 2)),
                },
            },
            ["lucien"] = new HunterData
            {
                id = "lucien", name = "Lucien Varga", rank = HunterRank.B, weapon = "Revolvers", role = "Support, attack up", glow = "#F59E0B", spd = 110, crit = 0.15,
                title = "Gilded Host", lore = "The Skyline Towers host whose toasts light real fires in the people he believes in.", look = "Fair skin, gray-blue eyes, lazy charming smile, platinum-blond hair with a long fringe, one gold earring.",
                skills = new[]
                {
                    S(B, "Flare Shot", SkillKind.Single, "fire", mult: 1, ranged: true, desc: "A flare round at one enemy that can crack its defense.", st: new StatusApply(StatusId.DefDown, 1, 0.5)),
                    S(K, "A Toast to You", SkillKind.Shield, "shield", value: 0, cd: 3, desc: "Raises every ally's attack for 2 turns.", st: new StatusApply(StatusId.AtkUp, 2, 1, true)),
                    S(U, "Champagne Tower", SkillKind.All, "fireball", mult: 1.76, desc: "Hits every enemy and lowers their defense, and raises every ally's attack.", st: new[] { new StatusApply(StatusId.DefDown, 2), new StatusApply(StatusId.AtkUp, 2, 1, true) }),
                },
            },
            ["bao"] = new HunterData
            {
                id = "bao", name = "Bao Wen", rank = HunterRank.D, weapon = "Rope dart", role = "Crowd control, stuns", glow = "#FB7A3C", spd = 108, crit = 0.12,
                title = "Night Market Dragon", lore = "The Old Market's fire-breather, who found a rope dart ties up a goblin as easily as it thrills a crowd.", look = "Weathered tan skin, sharp black eyes with deep laugh lines, mischievous grin, gray-streaked hair in a short ponytail, thin mustache.",
                skills = new[]
                {
                    S(B, "Spark Dart", SkillKind.Single, "fire", mult: 1, ranged: true, desc: "A spark dart at one enemy that can set it alight.", st: new StatusApply(StatusId.Burn, 1, 0.3)),
                    S(K, "Knot of Fire", SkillKind.Single, "chain", mult: 1.4, cd: 3, desc: "Binds one enemy in a burning knot: stuns and burns it.", st: new[] { new StatusApply(StatusId.Stun, 1), new StatusApply(StatusId.Burn, 2) }),
                    S(U, "Dragon Dance", SkillKind.All, "meteor", mult: 2, desc: "A dragon of flame through every enemy that can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.4)),
                },
            },
            ["anselm"] = new HunterData
            {
                id = "anselm", name = "Anselm Novak", rank = HunterRank.B, weapon = "Censer", role = "Healer, shields", glow = "#A5F3FC", spd = 102, crit = 0.1, hpMul = 1.1,
                title = "Snowbell Monk", lore = "Caretaker of the cliff chapel above Harbor 7, whose incense carries the cold of a frozen bell.", look = "Pale skin with ruddy cheeks, pale gray eyes, warm patient look, shaved head, thick gray-brown beard with one braid.",
                skills = new[]
                {
                    S(B, "Censer Swing", SkillKind.Single, "slam", mult: 0.9, desc: "A censer swing at one enemy."),
                    S(K, "Snowfall Prayer", SkillKind.Heal, "heal", value: 0.12, cd: 3, desc: "Heals every ally."),
                    S(U, "Vigil of Still Snow", SkillKind.Heal, "sanctuary", value: 0.28, shieldValue: 0.12, desc: "Heals and shields every ally."),
                },
            },
            ["silas"] = new HunterData
            {
                id = "silas", name = "Silas Crane", rank = HunterRank.A, weapon = "Scythe", role = "Debuffer, breaks armor", glow = "#E0F2FE", spd = 104, crit = 0.15,
                title = "Frostgrave Undertaker", lore = "The undertaker of the cemetery that sank into Rift Core, who now buries what comes out of it.", look = "Very pale skin, ice-gray eyes with dark circles, quiet sad half smile, chin-length black hair with one white streak.",
                skills = new[]
                {
                    S(B, "Grave Chill", SkillKind.Single, "ice", mult: 1, desc: "A chilling cut at one enemy that can crack its defense.", st: new StatusApply(StatusId.DefDown, 1, 0.4)),
                    S(K, "Last Rites", SkillKind.All, "blizzard", mult: 1.1, cd: 3, desc: "Hits every enemy and lowers their defense.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Frozen Wake", SkillKind.All, "blizzard", mult: 2.53, desc: "A frozen wake over every enemy: lowers defense and can freeze them solid.", st: new[] { new StatusApply(StatusId.DefDown, 2), new StatusApply(StatusId.Stun, 1, 0.3) }),
                },
            },
            ["kofi"] = new HunterData
            {
                id = "kofi", name = "Kofi Mensah", rank = HunterRank.C, weapon = "Javelins", role = "DPS, stuns", glow = "#8B5CF6", spd = 120, crit = 0.2,
                title = "Thunder Javelin", lore = "A javelin thrower who was mid-throw when a Breach opened over the stadium, and the javelin came down as lightning.", look = "Dark brown skin, bright brown eyes, wide confident grin, short twists dyed violet at the tips.",
                skills = new[]
                {
                    S(B, "Spark Throw", SkillKind.Single, "volt-arrow", mult: 1.1, ranged: true, desc: "A spark javelin at one enemy."),
                    S(K, "Thunderclap Throw", SkillKind.Single, "volt", mult: 1.9, cd: 3, ranged: true, desc: "A thunderclap javelin at one enemy that can stun it.", st: new StatusApply(StatusId.Stun, 1, 0.4)),
                    S(U, "Triple Strike", SkillKind.Single, "thunder-rain", mult: 3.8, ranged: true, desc: "Three javelins at one enemy, stunning it.", st: new StatusApply(StatusId.Stun, 1)),
                },
            },
            ["hollis"] = new HunterData
            {
                id = "hollis", name = "Hollis Grange", rank = HunterRank.A, weapon = "Sledgehammer", role = "Tank, team shields", glow = "#818CF8", spd = 94, crit = 0.1, hpMul = 1.4, defMul = 1.4,
                title = "Third Rail Engineer", lore = "Forty years on the Line 9 tracks, and he knows every tunnel the Breach crawled into.", look = "Weathered light-brown skin, deep-set hazel eyes, stern face that cracks into a grin, white buzz cut, thick white walrus mustache.",
                skills = new[]
                {
                    S(B, "Spike Tap", SkillKind.Single, "slam", mult: 0.9, desc: "A spike tap at one enemy. Enemies aim at him more often."),
                    S(K, "Mind the Gap", SkillKind.Shield, "shield", value: 0.18, cd: 4, desc: "Shields every ally."),
                    S(U, "Third Rail", SkillKind.Shield, "titan-wall", mult: 1, value: 0.3, desc: "A huge team shield, then a current wave that can stun every enemy.", st: new StatusApply(StatusId.Stun, 1, 0.4)),
                },
            },
            ["ezra"] = new HunterData
            {
                id = "ezra", name = "Ezra Vale", rank = HunterRank.S, weapon = "Boomerang", role = "Crowd control, stuns", glow = "#FDE68A", spd = 122, crit = 0.18,
                title = "Gravity Arc", lore = "The Rift Core lab intern who was standing inside the first Surge, and walked out with gravity on a string.", look = "Light skin with freckles, pale gold eyes that glow faintly, distracted, curious expression, messy silver-white hair.",
                skills = new[]
                {
                    S(B, "Arc Toss", SkillKind.Single, "surge-hook", mult: 1, ranged: true, desc: "A bending boomerang throw at one enemy."),
                    S(K, "Gravity Well", SkillKind.All, "tether-storm", mult: 1, cd: 3, desc: "A gravity well over every enemy that can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.5)),
                    S(U, "Event Horizon", SkillKind.All, "tether-storm", mult: 2.4, desc: "Crushes every enemy: stuns them and lowers their defense.", st: new[] { new StatusApply(StatusId.Stun, 1), new StatusApply(StatusId.DefDown, 2) }),
                },
            },
            ["corvin"] = new HunterData
            {
                id = "corvin", name = "Corvin Hale", rank = HunterRank.C, weapon = "Flask launcher", role = "Debuffer, poison", glow = "#65A30D", spd = 100, crit = 0.12,
                title = "Plague Alchemist", lore = "The harbor's quarantine doctor, who learned that the cure and the poison come from the same Breach blood.", look = "Sallow pale skin, sharp green eyes behind round dark lenses, thin knowing smile, shoulder-length black hair tied back, short stubble.",
                skills = new[]
                {
                    S(B, "Dose", SkillKind.Single, "acid", mult: 1, ranged: true, desc: "A flask at one enemy that can poison it.", st: new StatusApply(StatusId.Poison, 2, 0.5)),
                    S(K, "Miasma", SkillKind.All, "acid", mult: 0.9, cd: 3, desc: "A cloud that poisons every enemy.", st: new StatusApply(StatusId.Poison, 3)),
                    S(U, "Black Remedy", SkillKind.All, "acid", mult: 2.2, desc: "Two stacks of Poison on every enemy, and lowers their defense.", st: new[] { new StatusApply(StatusId.Poison, 3, stacks: 2), new StatusApply(StatusId.DefDown, 2) }),
                },
            },
            ["mirelle"] = new HunterData
            {
                id = "mirelle", name = "Mirelle Noctis", rank = HunterRank.S, weapon = "Whip", role = "Debuffer, charm", glow = "#E11D48", spd = 114, crit = 0.2,
                title = "Crimson Temptress", lore = "A Breach-born succubus who chose the guild over the Breach, and runs the Red Spire's most exclusive lounge.", look = "Fair porcelain skin, crimson eyes with long lashes, half-lidded gaze, dark red lips, waist-length wavy black hair with crimson tips, small curved black horns and a slim heart-tipped tail.",
                skills = new[]
                {
                    S(B, "Velvet Lash", SkillKind.Single, "crimson-arc", mult: 1, desc: "A velvet lash at one enemy that can crack its defense.", st: new StatusApply(StatusId.DefDown, 1, 0.3)),
                    S(K, "Heart's Command", SkillKind.Single, "petals", mult: 1.6, cd: 3, desc: "Charms one enemy and lowers its defense.", st: new[] { new StatusApply(StatusId.Charm, 1), new StatusApply(StatusId.DefDown, 2) }),
                    S(U, "Crimson Rapture", SkillKind.All, "petals", mult: 2.3, desc: "Hits every enemy, can charm them, and lowers their defense.", st: new[] { new StatusApply(StatusId.Charm, 1, 0.4), new StatusApply(StatusId.DefDown, 2) }),
                },
            },
            ["odette"] = new HunterData
            {
                id = "odette", name = "Odette Lavigne", rank = HunterRank.S, weapon = "Fans", role = "DPS, charm", glow = "#F9A8D4", spd = 118, crit = 0.28,
                title = "Winter Burlesque", lore = "The headliner of a rooftop cabaret that froze over in a breach, and kept dancing.", look = "Light skin with rosy cheeks, pale blue eyes, very long wavy blonde hair with a purple feather fascinator, in a royal-purple corset and garter shorts with a violet feather train.",
                skills = new[]
                {
                    S(B, "Fan Flick", SkillKind.Single, "slash", mult: 1.1, desc: "A razor fan flick at one enemy."),
                    S(K, "Feather Veil", SkillKind.Single, "petals", mult: 2, cd: 3, desc: "A veil of feathers at one enemy that can charm it.", st: new StatusApply(StatusId.Charm, 1, 0.3)),
                    S(U, "Grand Finale", SkillKind.All, "petals", mult: 2.4, desc: "A grand finale over every enemy that can charm them.", st: new StatusApply(StatusId.Charm, 1, 0.3)),
                },
            },
            ["coralie"] = new HunterData
            {
                id = "coralie", name = "Coralie Vane", rank = HunterRank.A, weapon = "Harp", role = "Crowd control, charm", glow = "#F0ABFC", spd = 112, crit = 0.15,
                title = "Harbor Siren", lore = "A siren who surfaced at the Harbor 7 piers after the Breach opened over the bay, and sings the monsters away from the boats.", look = "Light olive skin with a faint pearly sheen, sea-green eyes, inviting gaze, lips parted as if singing, long wet wavy aqua hair with small shells woven in.",
                skills = new[]
                {
                    S(B, "Pearl Note", SkillKind.Single, "spirit", mult: 1, ranged: true, desc: "A pearl note at one enemy."),
                    S(K, "Siren Song", SkillKind.All, "spirit", mult: 1, cd: 3, desc: "A siren song over every enemy that can charm them.", st: new StatusApply(StatusId.Charm, 1, 0.4)),
                    S(U, "Undertow Serenade", SkillKind.All, "blizzard", mult: 2.2, desc: "An undertow over every enemy: likely charms them and lowers their defense.", st: new[] { new StatusApply(StatusId.Charm, 1, 0.6), new StatusApply(StatusId.DefDown, 2) }),
                },
            },
            ["amara"] = new HunterData
            {
                id = "amara", name = "Amara Delacroix", rank = HunterRank.B, weapon = "Atomizer", role = "Healer, charm", glow = "#F472B6", spd = 104, crit = 0.1, hpMul = 1.1,
                title = "Love Philter Perfumer", lore = "The Old Market perfumer whose love philters turned out to heal wounds and turn monsters' heads.", look = "Deep brown skin with a warm glow, amber eyes, warm sultry smile, voluminous dark curls pinned up with a gold comb, gold hoop earrings.",
                skills = new[]
                {
                    S(B, "Scent Mist", SkillKind.Single, "petals", mult: 0.9, ranged: true, desc: "A scented mist at one enemy."),
                    S(K, "Rose Philter", SkillKind.Heal, "heal", value: 0.12, cd: 3, desc: "Heals every ally."),
                    S(U, "Heartstring Philter", SkillKind.Heal, "sanctuary", value: 0.28, shieldValue: 0.1, desc: "Heals and shields every ally, and can charm every enemy.", st: new StatusApply(StatusId.Charm, 1, 0.3)),
                },
            },
            ["calla"] = new HunterData
            {
                id = "calla", name = "Calla Moreau", rank = HunterRank.A, weapon = "Needles", role = "Crowd control, poison", glow = "#A3E635", spd = 116, crit = 0.22,
                title = "Venom Kiss Courtesan", lore = "The most sought-after courtesan of the Red Spire masquerades, whose kiss carries Breach venom.", look = "Pale skin, heavy-lidded green eyes, venom-green lipstick, sleek black hair in an elaborate updo pierced with jade needles.",
                skills = new[]
                {
                    S(B, "Needle Kiss", SkillKind.Single, "arrow", mult: 1, ranged: true, desc: "A jade needle at one enemy that can poison it.", st: new StatusApply(StatusId.Poison, 2, 0.5)),
                    S(K, "Venom Kiss", SkillKind.Single, "acid", mult: 1.6, cd: 3, desc: "Two stacks of Poison on one enemy, and can charm it.", st: new[] { new StatusApply(StatusId.Poison, 3, stacks: 2), new StatusApply(StatusId.Charm, 1, 0.5) }),
                    S(U, "Last Dance", SkillKind.All, "acid", mult: 2.2, desc: "Two stacks of Poison on every enemy, and can charm them.", st: new[] { new StatusApply(StatusId.Poison, 3, stacks: 2), new StatusApply(StatusId.Charm, 1, 0.25) }),
                },
            },
            ["brigid"] = new HunterData
            {
                id = "brigid", name = "Brigid Haverty", rank = HunterRank.C, weapon = "Foam cannon", role = "Tank, team shields", glow = "#60A5FA", spd = 94, crit = 0.1, hpMul = 1.35, defMul = 1.3,
                title = "Frostfoam Captain", lore = "The fire captain who found that breach fire goes out under frost, and rebuilt her hose to prove it.", look = "Freckled fair skin, steady blue eyes, soot on one cheek, determined set jaw, short copper-red hair under a pushed-back helmet.",
                skills = new[]
                {
                    S(B, "Foam Burst", SkillKind.Single, "ice", mult: 0.9, desc: "A foam burst at one enemy. Enemies aim at her more often."),
                    S(K, "Firebreak", SkillKind.Shield, "shield", value: 0.16, cd: 4, desc: "Shields every ally."),
                    S(U, "Total Freeze-Out", SkillKind.Shield, "titan-wall", mult: 0.8, value: 0.3, desc: "A huge team shield, then a freezing wave that lowers every enemy's defense.", st: new StatusApply(StatusId.DefDown, 2)),
                },
            },
            ["nadia"] = new HunterData
            {
                id = "nadia", name = "Nadia Haddad", rank = HunterRank.B, weapon = "Lantern", role = "Healer, shields", glow = "#DDD6FE", spd = 100, crit = 0.1, hpMul = 1.1,
                title = "Stormlight Keeper", lore = "Keeper of the Harbor 7 lighthouse, who took the lamp from Oren. Its storm-struck light now mends the hunters it guides back.", look = "Olive skin, warm dark eyes with crow's feet, calm patient smile, long dark hair with gray streaks in a thick braid, small gold hoop in one ear.",
                skills = new[]
                {
                    S(B, "Signal Flash", SkillKind.Single, "volt", mult: 0.9, ranged: true, desc: "A signal flash at one enemy."),
                    S(K, "Harbor Light", SkillKind.Heal, "heal", value: 0.11, cd: 3, desc: "Heals every ally."),
                    S(U, "Beacon Home", SkillKind.Heal, "sanctuary", value: 0.3, shieldValue: 0.1, desc: "Heals and shields every ally."),
                },
            },
            ["juno"] = new HunterData
            {
                id = "juno", name = "Juno Okafor", rank = HunterRank.B, weapon = "Drones", role = "Crowd control, stuns", glow = "#C084FC", spd = 112, crit = 0.15,
                title = "Swarm Mechanic", lore = "A rail yard mechanic who rebuilt broken inspection drones into a storm-charged swarm.", look = "Dark brown skin, sharp brown eyes, focused smirk, a nose stud, short natural hair in two puffs with a headset over them.",
                skills = new[]
                {
                    S(B, "Drone Zap", SkillKind.Single, "volt", mult: 1, ranged: true, desc: "A drone zap at one enemy."),
                    S(K, "Swarm Lock", SkillKind.Single, "arc-storm", mult: 1.6, cd: 3, desc: "Locks the swarm on one enemy, stunning it.", st: new StatusApply(StatusId.Stun, 1)),
                    S(U, "Overclock", SkillKind.All, "arc-storm", mult: 2.2, desc: "Overclocked drones hit every enemy and can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.5)),
                },
            },
            ["mags"] = new HunterData
            {
                id = "mags", name = "Mags Delaney", rank = HunterRank.D, weapon = "Skateboard", role = "DPS", glow = "#EAB308", spd = 122, crit = 0.22,
                title = "Gold Grind", lore = "A skater who grinded straight through a Surge flare under the Line 9 overpass, and came out the other side glowing.", look = "Pale skin with a sunburned nose and a plaster on one cheek, bright hazel eyes, gap-toothed grin, choppy bleached-blonde bob with black roots.",
                skills = new[]
                {
                    S(B, "Kickflip", SkillKind.Single, "punch", mult: 1.1, desc: "A kickflip into one enemy."),
                    S(K, "Rail Grind", SkillKind.All, "slash", mult: 1.1, cd: 3, desc: "A rail grind through every enemy."),
                    S(U, "900 Spin", SkillKind.Single, "meteor-fist", mult: 3.9, desc: "A 900 spin into one enemy, stunning it.", st: new StatusApply(StatusId.Stun, 1)),
                },
            },
            ["wren"] = new HunterData
            {
                id = "wren", name = "Wren Halloway", rank = HunterRank.B, weapon = "Climbing picks", role = "DPS, poison", glow = "#22C55E", spd = 118, crit = 0.22,
                title = "Skyline Widow", lore = "A skyscraper window cleaner who was bitten by a breach spider forty floors up, and now hunts like one.", look = "Tanned skin, narrow green eyes, cool unsmiling focus, dark brown hair in a tight high ponytail, faint green web-shaped marks on both forearms.",
                skills = new[]
                {
                    S(B, "Bite", SkillKind.Single, "claw", mult: 1.1, desc: "A pick bite at one enemy that can poison it.", st: new StatusApply(StatusId.Poison, 2, 0.4)),
                    S(K, "Web Drop", SkillKind.Single, "acid", mult: 1.8, cd: 3, desc: "Three stacks of Poison on one enemy.", st: new StatusApply(StatusId.Poison, 3, stacks: 3)),
                    S(U, "Widow's Descent", SkillKind.Single, "meteor-fist", mult: 3.9, desc: "Two stacks of Poison on one enemy, and lowers its defense.", st: new[] { new StatusApply(StatusId.Poison, 3, stacks: 2), new StatusApply(StatusId.DefDown, 2) }),
                },
            },

            // ---- The 2026-12-20 hunters: Radiant, Umbral and the winter set (plans/hunters/radiant-umbral-hunters.md,
            // plans/hunters/noelle.md). Kits follow the specs; see plans/2026-12-20-new-hunters-join.md for the two renames.
            ["liv"] = new HunterData
            {
                id = "liv", name = "Liv Sandell", rank = HunterRank.S, weapon = "Candelabra staff", role = "Healer, cleanses", glow = "#FEF3C7", spd = 108, crit = 0.12, hpMul = 1.1,
                title = "Lucia Lightbearer", lore = "Old Market's choir leader. On the longest night a Breach tried to swallow the Lucia procession, and her candles kept burning in the dark.",
                look = "Fair skin, grey-blue eyes and long white-blonde hair under a crown of candles and lingonberry leaves, in a silver breastplate, a white gown with a crimson sash and a fur-lined crimson cape.",
                skills = new[]
                {
                    S(B, "Candle Hymn", SkillKind.Single, "candle-hymn", mult: 1, ranged: true, desc: "A ray of candlelight at one enemy that can blind it.", st: new StatusApply(StatusId.Blind, 1, 0.3)),
                    S(K, "Saint's Procession", SkillKind.Heal, "saints-procession", value: 0.22, cd: 4, desc: "Heals every ally and removes one bad status from each."),
                    S(U, "Longest Night's Dawn", SkillKind.Heal, "longest-dawn", value: 0.3, shieldValue: 0.15, desc: "Heals and shields every ally, then blinds every enemy for 2 turns.", st: new StatusApply(StatusId.Blind, 2)),
                },
            },
            ["estelle"] = new HunterData
            {
                id = "estelle", name = "Estelle Marchetti", rank = HunterRank.A, weapon = "Star spear", role = "DPS, blinds", glow = "#FDE68A", spd = 118, crit = 0.24,
                title = "Treetop Star", lore = "She ran rooftop holiday light shows above Skyline Towers until a Breach dimmed the whole skyline. Her star spear lit it back up.",
                look = "Warm olive skin, amber eyes and long wavy dark brown hair with a gold star pin, in an emerald-green fur-trimmed capelet coat over a gold corset, with white-and-gold boots.",
                skills = new[]
                {
                    S(B, "Star Thrust", SkillKind.Single, "star-thrust", mult: 1.1, desc: "A star-tipped thrust at one enemy."),
                    S(K, "Tinsel Flash", SkillKind.All, "tinsel-flash", mult: 0.9, cd: 3, desc: "A burst of tinsel light over every enemy that blinds them.", st: new StatusApply(StatusId.Blind, 2)),
                    S(U, "Topper Nova", SkillKind.Single, "topper-nova", mult: 3.8, desc: "Her star spear goes nova on one enemy and blinds it.", st: new StatusApply(StatusId.Blind, 2)),
                },
            },
            ["nikolai"] = new HunterData
            {
                id = "nikolai", name = "Nikolai Volkov", rank = HunterRank.B, weapon = "Gilded crook", role = "Support, attack up", glow = "#FCD34D", spd = 106, crit = 0.10, hpMul = 1.15,
                title = "Midnight Gift-Runner", lore = "A Harbor 7 dock courier who delivers presents to families the Breaches left homeless. Every winter, the presents always arrive.",
                look = "Fair skin, blue eyes, tousled brown hair and stubble, in a long crimson coat with white fur collar and cuffs, a brown leather belt with pouches and fur-topped boots.",
                skills = new[]
                {
                    S(B, "Crook Swing", SkillKind.Single, "slash", mult: 1, desc: "A swing of the gilded crook at one enemy."),
                    X(S(K, "Open the Sack", SkillKind.Shield, "gift-sack", value: 0, cd: 4, desc: "Gives every ally Attack up for 2 turns and fills 15% of their turn meters.",
                        st: new StatusApply(StatusId.AtkUp, 2, 1) { onAllies = true }), allyMeter: 15),
                    S(U, "Every Door, One Night", SkillKind.Heal, "sanctuary", value: 0.18, desc: "Heals every ally, removes one bad status from each and gives Attack up for 2 turns.",
                        st: new StatusApply(StatusId.AtkUp, 2, 1) { onAllies = true }),
                },
            },
            ["oren"] = new HunterData
            {
                id = "oren", name = "Oren Adeyemi", rank = HunterRank.C, weapon = "Lens shield", role = "Tank, blinds", glow = "#FEF9C3", spd = 92, crit = 0.08, hpMul = 1.4, defMul = 1.35,
                title = "Harbor Warden", lore = "He kept the Harbor 7 lighthouse burning through the night of the first Breaches and guided forty boats home. He gave the lamp to Nadia and took up a lens shield.",
                look = "Deep brown skin, dark eyes, close-cropped hair and a grey-flecked beard, in a navy oilskin coat with a mustard scarf, a brass pauldron and a round brass lens shield.",
                skills = new[]
                {
                    S(B, "Lens Bash", SkillKind.Single, "punch", mult: 0.9, desc: "A shield bash at one enemy."),
                    S(K, "Harbor Beacon", SkillKind.Shield, "titan-wall", value: 0.15, cd: 4, desc: "Shields every ally and blinds one enemy for 2 turns.",
                        st: new StatusApply(StatusId.Blind, 2) { oneFoe = true }),
                    S(U, "Full Beam", SkillKind.Shield, "full-beam", value: 0.2, mult: 1.2, desc: "Shields every ally, then sweeps the lens beam over every enemy: it can blind them.",
                        st: new StatusApply(StatusId.Blind, 2, 0.5)),
                },
            },
            ["tamsin"] = new HunterData
            {
                id = "tamsin", name = "Tamsin Reyes", rank = HunterRank.D, weapon = "Flash camera", role = "DPS, blinds", glow = "#FFFBEB", spd = 120, crit = 0.20,
                title = "Flashbulb", lore = "She snuck into Subway Line 9 to photograph a Breach and found out her flash made the Echoes flinch.",
                look = "Light brown skin, amber eyes and a short messy dark bob with a gold clip, in a khaki field jacket, olive cargo trousers and laced brown boots, with a vintage flash camera.",
                skills = new[]
                {
                    S(B, "Snapshot", SkillKind.Single, "flash", mult: 1.1, ranged: true, desc: "A flash shot at one enemy that can blind it.", st: new StatusApply(StatusId.Blind, 1, 0.25)),
                    X(S(K, "Burst Mode", SkillKind.Single, "flash", mult: 0.6, cd: 3, ranged: true, desc: "Three quick flashes at one enemy, then it is blinded for 2 turns.", st: new StatusApply(StatusId.Blind, 2)), hits: 3),
                    S(U, "Front Page", SkillKind.All, "flash", mult: 2.2, ranged: true, desc: "A blinding flash over every enemy: likely blinds them.", st: new StatusApply(StatusId.Blind, 2, 0.6)),
                },
            },
            ["isolde"] = new HunterData
            {
                id = "isolde", name = "Isolde Perchtwald", rank = HunterRank.S, weapon = "Spindle staff", role = "Debuffer, marks", glow = "#6366F1", spd = 114, crit = 0.20,
                title = "Yule Witch", lore = "In old Kaelport tales, Frau Perchta visits in the twelve nights after Christmas. Isolde took the name when she started hunting the Echoes that walk those nights.",
                look = "Pale skin, violet eyes and very long raven-black hair with a silver streak under a crown of winter twigs and berries, in a deep-indigo velvet gown, lace gloves and a fur-collared black cape.",
                skills = new[]
                {
                    S(B, "Spindle Prick", SkillKind.Single, "spindle-prick", mult: 1.1, ranged: true, desc: "A prick of indigo thread at one enemy that can mark it.", st: new StatusApply(StatusId.Mark, 2, 0.3)),
                    S(K, "Twelve Nights' Ledger", SkillKind.All, "twelve-nights", mult: 0.9, cd: 3, desc: "Writes every enemy into her ledger: hits them and marks them for 2 turns.", st: new StatusApply(StatusId.Mark, 2)),
                    S(U, "Spinning the Year Shut", SkillKind.All, "year-shut", mult: 2.6, desc: "Spins the year shut over every enemy: marks them and lowers their defense for 2 turns.",
                        st: new[] { new StatusApply(StatusId.Mark, 2), new StatusApply(StatusId.DefDown, 2) }),
                },
            },
            ["anton"] = new HunterData
            {
                id = "anton", name = "Anton Belzer", rank = HunterRank.A, weapon = "Birch-chain flail", role = "Bruiser, marks", glow = "#818CF8", spd = 100, crit = 0.15, hpMul = 1.25, defMul = 1.15,
                title = "Belsnickel", lore = "He plays the Belsnickel at Red Spire's winter fair, the furred visitor who asks if you've been good. When Echoes crashed the fair, the switches turned out to be real iron.",
                look = "Weathered pale skin, grey eyes, a dark beard and a scowl under a fur trapper hat, in a long fur-trimmed black leather coat with iron pauldrons, belts and small bells.",
                skills = new[]
                {
                    S(B, "Switch Lash", SkillKind.Single, "slash", mult: 1.1, desc: "A lash of the birch-chain flail at one enemy."),
                    S(K, "Naughty Mark", SkillKind.Single, "umbral-mark", mult: 1.6, cd: 3, desc: "Marks one bad child of the Breach for 2 turns.", st: new StatusApply(StatusId.Mark, 2)),
                    S(U, "Coal and Iron", SkillKind.Single, "coal-iron", mult: 3.4, desc: "A crushing iron lash at one enemy. A Marked target is also stunned for 1 turn.",
                        st: new StatusApply(StatusId.Stun, 1) { ifMarked = true }),
                },
            },
            ["jola"] = new HunterData
            {
                id = "jola", name = "Jola Kettering", rank = HunterRank.B, weapon = "Claw gauntlets", role = "Assassin, marks", glow = "#A5B4FC", spd = 124, crit = 0.28,
                title = "Yule Cat", lore = "Named for the Yule Cat that hunts anyone without new clothes at Christmas. Jola knits scarves for the homeless of Kaelport, and stalks whatever preys on them.",
                look = "Fair skin, violet eyes and a black shaggy bob with black cat ears, in a black leather coat with a plum lining and fur collar, black boots and clawed black gauntlets.",
                skills = new[]
                {
                    S(B, "Pounce", SkillKind.Single, "claw", mult: 1.2, desc: "A pouncing claw strike at one enemy."),
                    S(K, "Stalk the Cold", SkillKind.Single, "claw", mult: 1.5, cd: 3, desc: "Claws one enemy and marks it for 2 turns.", st: new StatusApply(StatusId.Mark, 2)),
                    X(S(U, "Nine Lives Rend", SkillKind.Single, "nine-lives", mult: 4, desc: "Rends one enemy. Deals 50% more to a Marked target."), markedBonus: 0.5),
                },
            },
            ["malik"] = new HunterData
            {
                id = "malik", name = "Malik Osei", rank = HunterRank.C, weapon = "Kusarigama", role = "DPS, marks", glow = "#7C83F7", spd = 112, crit = 0.20,
                title = "Dusk Collector", lore = "A Subway Line 9 debt collector who signed a contract with a dusk Echo and now hunts the others to pay it off.",
                look = "Dark brown skin, dark eyes and a short high-top fade, in a long black hooded coat with an indigo shoulder cape, black trousers and laced boots, with an indigo-lit kusarigama.",
                skills = new[]
                {
                    S(B, "Chain Hook", SkillKind.Single, "chain", mult: 1.1, desc: "Hooks one enemy with the sickle chain. It can mark it.", st: new StatusApply(StatusId.Mark, 2, 0.25)),
                    S(K, "Overdue", SkillKind.All, "umbral-mark", mult: 0.8, cd: 3, desc: "Calls in every enemy's debt: hits and marks them for 1 turn.", st: new StatusApply(StatusId.Mark, 1)),
                    S(U, "Final Notice", SkillKind.Single, "chain", mult: 3.6, desc: "A final sickle strike at one enemy that marks it for 2 turns.", st: new StatusApply(StatusId.Mark, 2)),
                },
            },
            ["rowan"] = new HunterData
            {
                id = "rowan", name = "Rowan Ashdown", rank = HunterRank.D, weapon = "Grave spade", role = "Debuffer, marks", glow = "#94A3F8", spd = 104, crit = 0.12,
                title = "Night Shift", lore = "The night groundskeeper of Old Market's cemetery. When the dead started walking out of a Breach, he dug them back in.",
                look = "Pale skin, tired grey eyes, messy dark hair and stubble, in a worn brown leather coat over a grey turtleneck, a tool apron and dark jeans, with a rune-scratched spade.",
                skills = new[]
                {
                    S(B, "Spade Swing", SkillKind.Single, "slam", mult: 1, desc: "A swing of the grave spade at one enemy."),
                    S(K, "Grave Mark", SkillKind.Single, "umbral-mark", mult: 1.32, cd: 3, desc: "Marks one enemy for the grave and lowers its defense for 2 turns.",
                        st: new[] { new StatusApply(StatusId.Mark, 2), new StatusApply(StatusId.DefDown, 2) }),
                    S(U, "Six Feet Under", SkillKind.All, "slam", mult: 2.2, desc: "Splits the ground under every enemy and marks them for 2 turns.", st: new StatusApply(StatusId.Mark, 2)),
                },
            },
            ["brix"] = new HunterData
            {
                id = "brix", name = "Brix Halvorsen", rank = HunterRank.A, weapon = "Sleigh-runner blades", role = "DPS, chains", glow = "#A78BFA", spd = 122, crit = 0.22,
                title = "Blitzen Courier", lore = "Kaelport's fastest storm-sled courier. He rode a lightning sleigh straight through a Breach on Christmas Eve to deliver medicine across the city.",
                look = "Fair skin, electric blue eyes and spiky silver hair, in a blue-and-black fur-hooded courier jacket with a red knit scarf, belts and pouches, with twin lightning blades.",
                skills = new[]
                {
                    X(S(B, "Runner Slash", SkillKind.Single, "volt", mult: 1.1, desc: "A runner-blade slash at one enemy. It can arc to a second enemy."), chainChance: 0.25, chainShare: 0.4),
                    S(K, "Sleigh Drift", SkillKind.All, "arc-storm", mult: 1, cd: 3, desc: "Drifts through every enemy in a lightning arc that can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.3)),
                    X(S(U, "Christmas Eve Express", SkillKind.All, "eve-express", mult: 2.4, desc: "Rides a lightning sleigh through every enemy and fills 30% of his own turn meter."), selfMeter: 30),
                },
            },
            ["kiri"] = new HunterData
            {
                id = "kiri", name = "Kiri Tanaka-Wells", rank = HunterRank.B, weapon = "Storm kite", role = "Crowd control, stuns", glow = "#C4B5FD", spd = 116, crit = 0.15,
                title = "Stormkite", lore = "A Harbor 7 kite-surf champion whose kite caught a lightning bolt during a Breach storm and kept it.",
                look = "Tan skin, blue eyes and a long black ponytail tied with a teal ribbon, in a black-and-teal armored bodysuit with a harness and belt pouches, with a storm-painted fighting kite.",
                skills = new[]
                {
                    S(B, "Line Cut", SkillKind.Single, "volt", mult: 1, ranged: true, desc: "A cut of the charged kite line at one enemy."),
                    S(K, "Downdraft", SkillKind.All, "thunder-rain", mult: 0.8, cd: 3, desc: "A downdraft of lightning over every enemy that can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.4)),
                    S(U, "Kite Cyclone", SkillKind.All, "arc-storm", mult: 2, desc: "A lightning cyclone over every enemy that stuns them for 1 turn (bosses: 50% chance).",
                        st: new StatusApply(StatusId.Stun, 1, 1) { bossChance = 0.5 }),
                },
            },
            ["noelle"] = new HunterData
            {
                id = "noelle", name = "Noelle Vintermark", rank = HunterRank.A, weapon = "Birchbane sickles", role = "DPS", glow = "#9AD8F5", spd = 114, crit = 0.22,
                title = "Krampus Hunter", lore = "Raised over her family's Old Market toy shop, she watched a winter Breach take the block one December night. Now the Krampus Echoes fear the sound of her bells.",
                look = "Fair skin, ice-blue eyes and long platinum-white waves with crimson tips and a holly sprig, in a fur-trimmed crimson corset coat with sleigh bells, black tights and crimson laced boots.",
                skills = new[]
                {
                    S(B, "Bellchime Cut", SkillKind.Single, "ice", mult: 1.1, desc: "A bell-chiming sickle cut at one enemy that can stun it.", st: new StatusApply(StatusId.Stun, 1, 0.25)),
                    S(K, "Naughty List", SkillKind.All, "blizzard", mult: 0.9, cd: 3, desc: "Cuts across every enemy on her list and lowers their defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)),
                    S(U, "Silent Night", SkillKind.All, "silent-night", mult: 2.8, desc: "She vanishes in snow and reappears behind the enemy line, cutting every enemy: it can stun them.", st: new StatusApply(StatusId.Stun, 1, 0.5)),
                },
            },
        };

        public static readonly Dictionary<string, MonsterData> Monsters = new Dictionary<string, MonsterData>
        {
            ["goblin"] = new MonsterData { id = "goblin", name = "Goblin", glow = "#84CC16", hp = 620, atk = 78, def = 28, spd = 96, skills = new[] { S(B, "Club", SkillKind.Single, "claw", mult: 1) } },
            ["wolf"] = new MonsterData { id = "wolf", name = "Breach Wolf", glow = "#F97316", hp = 560, atk = 88, def = 22, spd = 116, skills = new[] { S(B, "Bite", SkillKind.Single, "claw", mult: 1) } },
            // Old Market locals (per-stage monsters pilot, plans/2026-12-21-monster-ch1-pilot.md).
            // Stats are copied from this chapter's existing regulars of the same role — no new difficulty numbers.
            ["stallskulk"] = new MonsterData { id = "stallskulk", name = "Stallskulk", glow = "#16A34A", hp = 560, atk = 88, def = 22, spd = 116, skills = new[] { S(B, "Rusty Shiv", SkillKind.Single, "slash", mult: 1), S(K, "Venom Nick", SkillKind.Single, "acid", mult: 1.5, cd: 3, st: new StatusApply(StatusId.Poison, 2)) } },
            ["lurker"] = new MonsterData { id = "lurker", name = "Canal Lurker", glow = "#7DD3FC", hp = 620, atk = 78, def = 28, spd = 96, skills = new[] { S(B, "Frost Spit", SkillKind.Single, "ice", mult: 1, ranged: true), S(K, "Freezing Jet", SkillKind.Single, "blizzard", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            ["strongbox"] = new MonsterData { id = "strongbox", name = "Strongbox Brute", glow = "#FBBF24", hp = 620, atk = 78, def = 28, spd = 96, skills = new[] { S(B, "Iron Lid", SkillKind.Single, "slam", mult: 1), S(K, "Vault Slam", SkillKind.All, "slam", mult: 0.7, cd: 3, st: new StatusApply(StatusId.Stun, 1, 0.2)) } },
            // Harbor 7 local (per-stage monsters Ch 2, plans/2026-12-21-monster-ch2-batch.md). Stats copied from the wolf — no new difficulty numbers.
            ["dockfang"] = new MonsterData { id = "dockfang", name = "Dockfang Hound", glow = "#F97316", hp = 560, atk = 88, def = 22, spd = 116, skills = new[] { S(B, "Maul", SkillKind.Single, "claw", mult: 1) } },
            // Skyline Towers local (per-stage monsters Ch 4, plans/2026-12-21-monster-ch4-batch.md). Stats copied from the ant — no new difficulty numbers.
            ["rivetling"] = new MonsterData { id = "rivetling", name = "Rivetling", glow = "#38BDF8", hp = 760, atk = 94, def = 46, spd = 104, skills = new[] { S(B, "Rivet Jab", SkillKind.Single, "claw", mult: 1), S(K, "Swarm Sparks", SkillKind.All, "spark", mult: 0.7, cd: 3) } },
            ["ant"] = new MonsterData { id = "ant", name = "Hive Soldier", glow = "#A3E635", hp = 760, atk = 94, def = 46, spd = 104, skills = new[] { S(B, "Mandible", SkillKind.Single, "claw", mult: 1), S(K, "Acid Spit", SkillKind.Single, "acid", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            ["golem"] = new MonsterData { id = "golem", name = "Tower Golem", glow = "#A8A29E", hp = 1150, atk = 82, def = 80, spd = 82, skills = new[] { S(B, "Slam", SkillKind.Single, "slam", mult: 1), S(K, "Quake", SkillKind.All, "slam", mult: 0.7, cd: 3, st: new StatusApply(StatusId.Stun, 1, 0.2)) } },
            ["orc"] = new MonsterData { id = "orc", name = "Red Orc", glow = "#EF4444", hp = 1000, atk = 110, def = 58, spd = 98, skills = new[] { S(B, "Cleave", SkillKind.Single, "slash", mult: 1), S(K, "War Sweep", SkillKind.All, "slash", mult: 0.8, cd: 3) } },
            ["demon"] = new MonsterData { id = "demon", name = "Rift Imp", glow = "#C026D3", hp = 860, atk = 120, def = 48, spd = 112, skills = new[] { S(B, "Hex", SkillKind.Single, "hell", mult: 1, ranged: true), S(K, "Hellfire", SkillKind.All, "hell", mult: 0.8, cd: 3, st: new StatusApply(StatusId.Burn, 2)) } },
            // Unity-side additions: the Hollow Sun's creatures.
            ["wraith"] = new MonsterData { id = "wraith", name = "Eclipse Wraith", glow = "#93C5FD", hp = 780, atk = 106, def = 42, spd = 120, skills = new[] { S(B, "Cold Touch", SkillKind.Single, "spirit", mult: 1, ranged: true), S(K, "Frost Wail", SkillKind.All, "blizzard", mult: 0.75, push: 15, cd: 3, st: new StatusApply(StatusId.DefDown, 1)) } },
            ["drake"] = new MonsterData { id = "drake", name = "Starfall Drake", glow = "#FDBA74", hp = 1040, atk = 110, def = 54, spd = 100, skills = new[] { S(B, "Rake", SkillKind.Single, "claw", mult: 1), S(K, "Starfire Breath", SkillKind.All, "fireball", mult: 0.85, cd: 3, st: new StatusApply(StatusId.Burn, 2)) } },
            // Hollow Sun local (per-stage monsters Ch 7, plans/2026-12-21-monster-ch7-batch.md). Stats copied from the drake — no new difficulty numbers.
            ["orrery"] = new MonsterData { id = "orrery", name = "Orrery Sentinel", glow = "#FACC15", hp = 1040, atk = 110, def = 54, spd = 100, skills = new[] { S(B, "Stone Fist", SkillKind.Single, "slam", mult: 1), S(K, "Radiant Bolt", SkillKind.Single, "spark", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            // The hand-rigged locals (plans/2026-12-22-custom-rigged-monsters.md): the bodies Meshy's rigger refused.
            // Stats are copied from each one's donor in its chapter plan — no new difficulty numbers.
            ["serpent"] = new MonsterData { id = "serpent", name = "Bilge Serpent", glow = "#16A34A", hp = 560, atk = 88, def = 22, spd = 116, skills = new[] { S(B, "Venom Spit", SkillKind.Single, "acid", mult: 1, ranged: true), S(K, "Bilge Jet", SkillKind.Single, "acid", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.Poison, 2)) } },
            ["anchorback"] = new MonsterData { id = "anchorback", name = "Anchorback Crab", glow = "#7DD3FC", hp = 620, atk = 78, def = 28, spd = 96, skills = new[] { S(B, "Claw Slam", SkillKind.Single, "slam", mult: 1), S(K, "Anchor Drop", SkillKind.All, "slam", mult: 0.7, cd: 3, st: new StatusApply(StatusId.Stun, 1, 0.2)) } },
            ["broodling"] = new MonsterData { id = "broodling", name = "Tunnel Broodling", glow = "#22D3EE", hp = 760, atk = 94, def = 46, spd = 104, skills = new[] { S(B, "Mandible Snap", SkillKind.Single, "claw", mult: 1), S(K, "Swarm Surge", SkillKind.All, "claw", mult: 0.7, cd: 3) } },
            ["emberwing"] = new MonsterData { id = "emberwing", name = "Spire Emberwing", glow = "#FACC15", hp = 1000, atk = 110, def = 58, spd = 98, skills = new[] { S(B, "Spark Spit", SkillKind.Single, "spark", mult: 1, ranged: true), S(K, "Crackling Spit", SkillKind.Single, "spark", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            ["shardling"] = new MonsterData { id = "shardling", name = "Rift Shardling", glow = "#A855F7", hp = 860, atk = 120, def = 48, spd = 112, skills = new[] { S(B, "Shard Bolt", SkillKind.Single, "spark", mult: 1, ranged: true), S(K, "Rift Storm", SkillKind.All, "spark", mult: 0.8, cd: 3) } },
            ["breachmaw"] = new MonsterData { id = "breachmaw", name = "Breach Maw", glow = "#16A34A", hp = 860, atk = 120, def = 48, spd = 112, skills = new[] { S(B, "Venom Spit", SkillKind.Single, "acid", mult: 1, ranged: true), S(K, "Festering Spit", SkillKind.Single, "acid", mult: 1.5, cd: 3, ranged: true, st: new StatusApply(StatusId.DefDown, 2)) } },
            ["whelp"] = new MonsterData { id = "whelp", name = "Starfall Whelp", glow = "#FB923C", hp = 1040, atk = 110, def = 54, spd = 100, skills = new[] { S(B, "Whelp Rake", SkillKind.Single, "claw", mult: 1), S(K, "Ember Breath", SkillKind.All, "fireball", mult: 0.85, cd: 3, st: new StatusApply(StatusId.Burn, 2)) } },
        };

        /// <summary>Bosses and echoes without an all-enemy attack gain this one.</summary>
        public static readonly SkillDef Rampage = new SkillDef { slot = SkillSlot.Skill, name = "Rampage", kind = SkillKind.All, mult = 0.9, cooldown = 3, fx = "rampage", description = "Hits every enemy." };

        public static readonly DistrictData[] Districts =
        {
            new DistrictData { id = "old-market", name = "Old Market", rank = "E", pool = new[] { "goblin", "wolf", "stallskulk", "lurker", "strongbox" }, bossMonsterId = "goblin", bossName = "Goblin Warlord",
                blurb = "A breach tore open above the night bazaar. Goblins loot the stalls while breach wolves prowl the canals." },
            new DistrictData { id = "harbor-7", name = "Harbor 7", rank = "D", pool = new[] { "wolf", "goblin", "ant", "dockfang", "serpent", "anchorback" }, bossMonsterId = "wolf", bossName = "Moonfang Alpha" },
            new DistrictData { id = "subway-9", name = "Subway Line 9", rank = "C", pool = new[] { "ant", "wolf", "broodling" }, bossMonsterId = "ant", bossName = "Hive Knight" },
            new DistrictData { id = "skyline", name = "Skyline Towers", rank = "B", pool = new[] { "golem", "ant", "rivetling" }, bossMonsterId = "golem", bossName = "Iron Colossus" },
            new DistrictData { id = "red-spire", name = "Red Spire", rank = "A", pool = new[] { "orc", "golem", "emberwing" }, bossMonsterId = "orc", bossName = "Crimson Warlord" },
            new DistrictData { id = "rift-core", name = "Rift Core", rank = "S", pool = new[] { "demon", "orc", "shardling", "breachmaw" }, bossMonsterId = "demon", bossName = "Rift Sovereign" },
            // Unity-side addition: the seventh district, opened by closing the Rift Core.
            new DistrictData { id = "hollow-sun", name = "Hollow Sun", rank = "SS", pool = new[] { "wraith", "drake", "wraith", "orrery", "whelp" }, bossMonsterId = "drake", bossName = "Eclipse Wyrm",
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
            ["haru"] = Affinity.Ember, ["rin"] = Affinity.Venom, ["ines"] = Affinity.Frost, ["dex"] = Affinity.Storm, ["pip"] = Affinity.Frost,
            ["eira"] = Affinity.Frost, ["teo"] = Affinity.Ember, ["suki"] = Affinity.Charm,
            // The 20 painted-card hunters
            ["diego"] = Affinity.Ember, ["tavita"] = Affinity.Ember, ["lucien"] = Affinity.Ember, ["bao"] = Affinity.Ember,
            ["anselm"] = Affinity.Frost, ["silas"] = Affinity.Frost, ["kofi"] = Affinity.Storm, ["hollis"] = Affinity.Storm,
            ["ezra"] = Affinity.Surge, ["corvin"] = Affinity.Venom, ["mirelle"] = Affinity.Charm, ["odette"] = Affinity.Charm,
            ["coralie"] = Affinity.Charm, ["amara"] = Affinity.Charm, ["calla"] = Affinity.Venom, ["brigid"] = Affinity.Frost,
            ["nadia"] = Affinity.Storm, ["juno"] = Affinity.Storm, ["mags"] = Affinity.Surge, ["wren"] = Affinity.Venom,
            // The 2026-12-20 hunters
            ["liv"] = Affinity.Radiant, ["estelle"] = Affinity.Radiant, ["nikolai"] = Affinity.Radiant, ["oren"] = Affinity.Radiant, ["tamsin"] = Affinity.Radiant,
            ["isolde"] = Affinity.Umbral, ["anton"] = Affinity.Umbral, ["jola"] = Affinity.Umbral, ["malik"] = Affinity.Umbral, ["rowan"] = Affinity.Umbral,
            ["brix"] = Affinity.Storm, ["kiri"] = Affinity.Storm, ["noelle"] = Affinity.Frost,
            ["goblin"] = Affinity.Frost, ["wolf"] = Affinity.Ember, ["ant"] = Affinity.Storm,
            ["golem"] = Affinity.Frost, ["orc"] = Affinity.Ember, ["demon"] = Affinity.Storm,
            ["wraith"] = Affinity.Umbral, ["drake"] = Affinity.Ember,
            ["stallskulk"] = Affinity.Venom, ["lurker"] = Affinity.Frost, ["strongbox"] = Affinity.Surge,
            ["dockfang"] = Affinity.Ember,
            ["rivetling"] = Affinity.Storm,
            ["orrery"] = Affinity.Radiant,
            ["serpent"] = Affinity.Venom, ["anchorback"] = Affinity.Frost, ["broodling"] = Affinity.Storm,
            ["emberwing"] = Affinity.Storm, ["shardling"] = Affinity.Storm, ["breachmaw"] = Affinity.Venom,
            ["whelp"] = Affinity.Ember,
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

        /// <summary>
        /// Kai's portrait rank: his level rank, held back until he has beaten the boss that rank's look inherits
        /// from (plans/2026-12-19-kai-boss-inherited-ranks.md). D needs the Goblin Warlord (Old Market), C the
        /// Moonfang Alpha (Harbor 7), B the Hive Knight (Subway Line 9), A the Iron Colossus (Skyline Towers) and
        /// S the Eclipse Wyrm (Hollow Sun). The tutorial's rank-up to D comes before the Goblin Warlord, so his
        /// card stays on the E look until that boss falls. <paramref name="cleared"/> is <c>PlayerSave.cleared</c>.
        /// </summary>
        public static string KaiPortraitRank(int level, int cleared)
        {
            string[] order = { "E", "D", "C", "B", "A", "S" };
            // District whose boss must be beaten for each rank (index into order), Hollow Sun is district 7 (index 6).
            int[] bossDistrict = { -1, 0, 1, 2, 3, 6 };
            int byLevel = Array.IndexOf(order, RankOf(level));
            int allowed = 0;
            for (int r = 1; r < order.Length; r++)
                if (cleared >= (bossDistrict[r] + 1) * BreachesPerDistrict) allowed = r;
            return order[Math.Min(byLevel, allowed)];
        }

        public static int XpToNext(int level) => 70 + level * 65 + 3 * level * level;
        public const int StatPointsPerLevel = 5;
        /// <summary>What one of Kai's points adds. Set so that no single stat is the only good choice (measured with agent-tools/balance-sim).</summary>
        public const double VitHp = 20, VitDef = 1.0, StrAtk = 6, AgiSpd = 0.55, AgiCrit = 0.0025;

        public static StatBlock HunterStats(string id, int level, int stars = 1, StatPoints? points = null)
        {
            if (!Hunters.TryGetValue(id, out var h)) throw new RulesException("Unknown hunter: " + id);
            if (h.isPlayer)
            {
                double k = 1 + 0.085 * (level - 1);
                var p = points ?? new StatPoints();
                var b = h.baseStats;
                return new StatBlock(
                    b.hp * k + p.vit * VitHp,
                    b.atk * k + p.str * StrAtk,
                    b.def * k + p.vit * VitDef,
                    h.spd + Math.Floor(level / 8.0) + p.agi * AgiSpd,
                    h.crit + p.agi * AgiCrit);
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
