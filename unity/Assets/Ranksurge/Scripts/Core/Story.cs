using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>Someone who speaks in the story: name, nameplate colour and how their voice should sound.</summary>
    public sealed class StorySpeaker
    {
        public string id, name, hex, voice;
    }

    /// <summary>
    /// One line of a scene: who speaks, the subtitle, and how the shot looks.
    /// bg: "sky" (the night the Surge split the sky), "key" (key art), "arena" (the district's painted stage), "dark".
    /// cam: "push", "pan", "rise", "orbit", "still". fx: comma list of crack, embers, smoke, shake, flash, bind, rain, rift.
    /// left/right: portraits (a hunter id, "veyra", or "m:&lt;monster id&gt;" for a boss). show: a monster stood in the 3D arena.
    /// </summary>
    public sealed class StoryLine
    {
        public string speaker, text, bg, cam, left, right, fx, show;
        public bool Has(string effect) => !string.IsNullOrEmpty(fx) && fx.Split(',').Contains(effect);
    }

    public enum StoryKind { Prologue, Opening, Ending }

    public sealed class StoryScene
    {
        public string id, title;
        public StoryKind kind;
        /// <summary>District whose arena the scene uses (the prologue uses Old Market).</summary>
        public int district;
        public StoryLine[] lines;
    }

    /// <summary>
    /// Season 1 of the story: a prologue on first launch, and an opening and ending scene for each of the seven districts.
    /// Later seasons add scenes here; nothing else needs to change. Voice clips plug in by <see cref="VoiceKey"/>
    /// (Resources/Voice/&lt;key&gt;), and a line with no clip plays with its subtitle alone.
    /// </summary>
    public static class Story
    {
        public const string PrologueId = "prologue";
        public const int Season = 1;

        public static readonly Dictionary<string, StorySpeaker> Speakers = new[]
        {
            new StorySpeaker { id = "narrator", name = "", hex = "#E8DCC4", voice = "Calm, low and weary, like someone retelling a disaster they lived through." },
            new StorySpeaker { id = "kai", name = "Kai", hex = "#F5B83D", voice = "Young and quick, with dry humour that hides nerves." },
            new StorySpeaker { id = "sera", name = "Sera Vance", hex = "#7DD3FC", voice = "Confident and warm, the guild leader. Goes cold when Veyra comes up." },
            new StorySpeaker { id = "mina", name = "Narae Seol", hex = "#86EFAC", voice = "Gentle and careful, the healer who notices everything." },
            new StorySpeaker { id = "doha", name = "Gunho Pyo", hex = "#FCA5A5", voice = "Big, slow and kind. Short sentences." },
            new StorySpeaker { id = "veyra", name = "Veyra", hex = "#C4B5FD", voice = "Soft and almost kind, with an echo on the voice." },
            new StorySpeaker { id = "boss", name = "", hex = "#F87171", voice = "A deep growl, processed and distorted." },
        }.ToDictionary(x => x.id);

        static StoryLine N(string text, string bg = "arena", string cam = "pan", string fx = null, string show = null, string left = null, string right = null) =>
            new StoryLine { speaker = "narrator", text = text, bg = bg, cam = cam, fx = fx, show = show, left = left, right = right };

        static StoryLine S(string speaker, string text, string left, string right = null, string bg = "arena", string cam = "still", string fx = null, string show = null) =>
            new StoryLine { speaker = speaker, text = text, bg = bg, cam = cam, fx = fx, show = show, left = left, right = right };

        static StoryLine B(string boss, string name, string text, string left = "kai", string fx = "shake") =>
            new StoryLine { speaker = "boss:" + name, text = text, bg = "arena", cam = "push", fx = fx, show = boss, left = left, right = "m:" + boss };

        public static readonly StoryScene[] All = Build();

        static StoryScene[] Build()
        {
            var list = new List<StoryScene>
            {
                new StoryScene { id = PrologueId, title = "Prologue: The Night the Market Woke", kind = StoryKind.Prologue, district = 0, lines = new[]
                {
                    S("kai", "Ten years ago, the sky broke. I was nine.", null, null, "sky", "rise", "crack"),
                    S("kai", "We called it the Surge. Monsters came through the cracks.", null, null, "sky", "push", "rift,shake"),
                    S("kai", "That's weird.", "kai", null, "arena", "push", "rift,shake"),
                    S("kai", "Echoes. You can kill one. Nobody can keep one.", "kai", null, "arena", "pan", "smoke,embers", "stallskulk"),
                    S("kai", "Hunters are ranked from S down to E. I'm an E.", "kai", null, "arena", "push", "embers", "stallskulk"),
                    S("sera", "Most E-ranks run the first time a breach opens in front of them.", "kai", "sera", "arena", "still", "flash,shake", "stallskulk"),
                    S("kai", "Most. Not all.", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("sera", "What is that chain doing?", "kai", "sera", "arena", "push", "embers", "stallskulk"),
                    S("kai", "No idea.", "kai", "sera", "arena", "still", "embers", "stallskulk"),
                    S("sera", "Then stay behind me, rookie. And try not to die.", "kai", "sera", "arena", "push", "rift,embers", "stallskulk"),
                    S("kai", "That was the night the market woke. And so did my chain.", "kai", "sera", "arena", "orbit", "embers", "stallskulk"),
                }},
                // Chapter 1 as approved on 2026-12-25 (plans/2026-12-24-cutscene-scripts-v6.md). What is not written out here comes from
                // the tables below until its script is approved.
                new StoryScene { id = OpeningId(0), title = "Chapter 1: Old Market", kind = StoryKind.Opening, district = 0, lines = new[]
                {
                    S("sera", "Goblins don't share. So why is it all going into one pile?", "kai", "sera", "arena", "pan", "smoke", "strongbox"),
                    S("kai", "Because somebody bigger told them to.", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "Then I'll talk to somebody bigger.", "kai", null, "arena", "push", "rift,dark,embers"),
                }},
                new StoryScene { id = EndingId(0), title = "Chapter 1: Old Market (ending)", kind = StoryKind.Ending, district = 0, lines = new[]
                {
                    B("goblin", "Goblin Warlord", "Little hunter. Your bones will make a fine crown."),
                    S("kai", "Find another one.", "kai", "m:goblin", "arena", "push", "shake,flash", "goblin"),
                    B("goblin", "Goblin Warlord", "Beaten... by an E-rank?"),
                    S("sera", "You... bound it? How did you--", "kai", "sera", "arena", "orbit", "bind,embers"),
                    S("mina", "Hold still. I'm Narae. I fix people.", "kai", "mina"),
                    S("doha", "Gunho. I stand in front of them.", "kai", "doha"),
                    S("sera", "The Lantern House has a bed free.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Lead the way.", "kai", "sera", "arena", "push", "embers"),
                }},
                // Approved on 2026-12-30 (plans/2026-12-29-cutscene-scripts-v7-draft.md).
                new StoryScene { id = OpeningId(1), title = "Chapter 2: Harbor 7", kind = StoryKind.Opening, district = 1, lines = new[]
                {
                    S("mina", "Sera keeps asking how you did it.", "kai", "mina", "arena", "pan", "smoke"),
                    S("kai", "So do I.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Where did you get that thing?", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "Off the street. The day the sky broke.", "kai", "mina", "arena", "push", "smoke"),
                    S("mina", "They're keeping breach hounds on a leash.", "kai", "mina", "arena", "pan", "smoke", "dockfang"),
                    S("kai", "Who taught them that?", "kai", "mina", "arena", "still", "smoke", "dockfang"),
                    S("kai", "Stay up here.", "kai", "mina", "arena", "push", "rift,dark"),
                    S("mina", "I'm your medic. I go where the bleeding is.", "kai", "mina", "arena", "still", "smoke"),
                }},
                new StoryScene { id = EndingId(1), title = "Chapter 2: Harbor 7 (ending)", kind = StoryKind.Ending, district = 1, lines = new[]
                {
                    B("wolf", "Moonfang Alpha", "*a howl that shakes the cranes*"),
                    S("kai", "You're not hunting. You're guarding.", "kai", "m:wolf", "arena", "push", "embers", "wolf"),
                    S("mina", "Every one. The same black sun.", "kai", "mina", "arena", "orbit", "bind,embers"),
                    S("kai", "Then we don't chase smugglers anymore. We chase that.", "kai", "mina", "arena", "push", "embers"),
                    S("kai", "Does it ever go out?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Not while I'm here.", "kai", "sera", "arena", "push", "embers"),
                }},
            };

            // One opening and one ending per district from the second on, in map order (null: written out above).
            string[][] open =
            {
                null,
                new[] { "doha", "Subway Line 9. The tunnels hum. Every tunnel points to the city centre." },
                new[] { "sera", "The Skyline Towers are bending. The steel is moving on its own, and the Association has sealed off the streets." },
                new[] { "kai", "Every guild in Kaelport is fighting over the Red Spire. Nobody's watching what's climbing out of it." },
                new[] { "mina", "The Rift Core. This is where the first breach opened ten years ago. I can feel it breathing." },
                new[] { "sera", "The Hollow Sun is rising over the city. If it opens all the way, there won't be a Kaelport to save." },
            };
            // An optional narrator line after the opening speaker, per district (null: none).
            string[] openExtra =
            {
                null, null, null,
                "The Spire never sleeps. Its clubs stayed open even after the breach climbed out of the basement.",
                null,
                "The wraiths fear one thing. Light.",
            };
            string[][] bossLine =
            {
                null,
                new[] { "ant", "Hive Knight", "The hive guards the path. The path belongs to her." },
                new[] { "golem", "Iron Colossus", "*steel screams as the towers rise to their feet*" },
                new[] { "orc", "Crimson Warlord", "Guilds, Association, hunters. All of you bleed the same colour." },
                new[] { "demon", "Rift Sovereign", "I remember the first door. I remember who opened it." },
                new[] { "drake", "Eclipse Wyrm", "*the sun goes dark*" },
            };
            string[][][] end =
            {
                null,
                new[] { new[] { "narrator", "The Hive Knight's Echo grew over Kai's left arm as living chitin, breathing green light." },
                        new[] { "narrator", "Deep in the tunnels, the hive's walls were carved with a map of Kaelport. Every breach was drawn on it, joined by one line." },
                        new[] { "doha", "They're connected. All of them." },
                        new[] { "sera", "Then someone is joining them on purpose." } },
                new[] { new[] { "narrator", "Kai bound the Colossus. Its blue core burned into his chest, and his right gauntlet came back riveted steel." },
                        new[] { "narrator", "The Colossus came apart in the wind. The Association arrived an hour later and asked how last spring's E rank had done it." },
                        new[] { "kai", "I'm not an E rank any more." },
                        new[] { "sera", "Careful. They don't like hunters they can't measure." } },
                new[] { new[] { "narrator", "The Crimson Warlord's banner tore free and knotted itself at Kai's waist, a skull for a clasp." },
                        new[] { "narrator", "At the top of the Spire, someone was waiting." },
                        new[] { "veyra", "Sera. You kept the lantern lit. How sweet." },
                        new[] { "sera", "Veyra. You died in the first breach." },
                        new[] { "veyra", "I found something better on the other side. Bring the boy to the Rift Core, and you'll see it too." } },
                new[] { new[] { "narrator", "Kai bound the Sovereign. Rift light threaded violet through his coat, and his chain learned to strike through rifts." },
                        new[] { "narrator", "Its memories poured in: Veyra, ten years ago, opening the first door on purpose." },
                        new[] { "kai", "Veyra didn't die in the first breach. Veyra made it." },
                        new[] { "mina", "And every breach since has been feeding something. The Hollow Sun." } },
                new[] { new[] { "narrator", "The Wyrm was the last Echo. Black-gold scale closed over Kai's shoulders, a dark sun rose behind him, and every chain turned gold." },
                        new[] { "narrator", "Kai turned every bound Echo against the Hollow Sun and closed it, one chain at a time." },
                        new[] { "veyra", "You've only closed a door, little hunter. There are other cities, and other doors." },
                        new[] { "narrator", "Veyra slipped through the last crack before it sealed. Kaelport slept under a quiet sky for the first time in ten years." },
                        new[] { "sera", "Rest tonight. Tomorrow we find out where that crack leads." } },
            };

            for (int i = 0; i < open.Length; i++)
            {
                int d = i + 1;
                string dName = GameData.Districts[d].name, boss = bossLine[i]?[0];
                if (open[i] != null)
                {
                    var opening = new List<StoryLine>
                    {
                        N($"{dName}.", "arena", "rise", d >= 5 ? "rift,embers" : "smoke"),
                        S(open[i][0], open[i][1], "kai", open[i][0] == "kai" ? "sera" : open[i][0], "arena", "pan", "rift"),
                    };
                    if (openExtra[i] != null) opening.Add(N(openExtra[i], "arena", "pan", d >= 5 ? "rift,embers" : "smoke"));
                    opening.Add(N("Somewhere at the end of the breach, it waits.", "arena", "push", "rift,dark", boss));
                    list.Add(new StoryScene { id = OpeningId(d), title = $"Chapter {d + 1}: {dName}", kind = StoryKind.Opening, district = d, lines = opening.ToArray() });
                }

                if (end[i] == null) continue;
                var ending = new List<StoryLine> { B(boss, bossLine[i][1], bossLine[i][2], "kai", d >= 5 ? "shake,flash,rift" : "shake") };
                foreach (var l in end[i])
                {
                    string who = l[0];
                    if (who == "narrator") ending.Add(N(l[1], "arena", "orbit", ending.Count == 1 ? "bind,embers" : "embers"));
                    else ending.Add(S(who, l[1], "kai", who == "kai" ? "sera" : who, "arena", "still", who == "veyra" ? "rift,dark" : null));
                }
                list.Add(new StoryScene { id = EndingId(d), title = $"Chapter {d + 1}: {dName} (ending)", kind = StoryKind.Ending, district = d, lines = ending.ToArray() });
            }
            return list.ToArray();
        }

        public static string OpeningId(int district) => "open-" + GameData.Districts[district].id;
        public static string EndingId(int district) => "end-" + GameData.Districts[district].id;

        /// <summary>
        /// The scene to play before a fight: a district's opening, the first time its first breach is fought on Normal.
        /// Null when the fight starts straight away. Every way into a breach asks this, so none can skip the story.
        /// </summary>
        public static string BeforeFight(PlayerSave s, int district, int breach, Difficulty tier = Difficulty.Normal)
        {
            if (breach != 0 || tier != Difficulty.Normal) return null;
            string id = OpeningId(district);
            return Seen(s, id) ? null : id;
        }

        public static StoryScene Get(string id) => All.FirstOrDefault(s => s.id == id);

        public static bool Seen(PlayerSave s, string id) => s.storySeen != null && s.storySeen.Contains(id);

        public static void MarkSeen(PlayerSave s, string id)
        {
            if (s.storySeen == null) s.storySeen = new List<string>();
            if (!s.storySeen.Contains(id)) s.storySeen.Add(id);
        }

        /// <summary>Scenes the player can replay: the prologue, then openings of districts reached and endings of districts cleared.</summary>
        public static IEnumerable<StoryScene> Unlocked(PlayerSave s) => All.Where(sc => Seen(s, sc.id) || sc.kind == StoryKind.Prologue
            || (sc.kind == StoryKind.Opening && Progression.IsBreachOpen(s, sc.district, 0))
            || (sc.kind == StoryKind.Ending && s.cleared >= (sc.district + 1) * GameData.BreachesPerDistrict));

        /// <summary>Resource name of a line's voice clip: "prologue-03", "end-old-market-01".</summary>
        public static string VoiceKey(string sceneId, int line) => sceneId + "-" + line.ToString("00");

        /// <summary>Who a line belongs to, for the nameplate: a speaker, or "boss:Name" for a boss.</summary>
        public static StorySpeaker SpeakerOf(StoryLine l)
        {
            if (l.speaker != null && l.speaker.StartsWith("boss:")) return new StorySpeaker { id = "boss", name = l.speaker.Substring(5), hex = Speakers["boss"].hex, voice = Speakers["boss"].voice };
            return Speakers.TryGetValue(l.speaker ?? "", out var sp) ? sp : Speakers["narrator"];
        }

        /// <summary>How long a line stays up with no voice clip: time to read it, at least two seconds.</summary>
        public static double ReadSeconds(string text) => Math.Max(2.0, 1.0 + (text ?? "").Length / 16.0);
    }
}
