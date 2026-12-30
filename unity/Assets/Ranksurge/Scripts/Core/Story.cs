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
            new StorySpeaker { id = "officer", name = "Bureau Officer", hex = "#CBD5E1", voice = "Flat, dry and formal. An older man who has stopped being surprised." },
            new StorySpeaker { id = "boss", name = "", hex = "#F87171", voice = "A deep growl, processed and distorted." },
        }.ToDictionary(x => x.id);

        static StoryLine S(string speaker, string text, string left, string right = null, string bg = "arena", string cam = "still", string fx = null, string show = null) =>
            new StoryLine { speaker = speaker, text = text, bg = bg, cam = cam, fx = fx, show = show, left = left, right = right };

        static StoryLine B(string boss, string name, string text, string left = "kai", string fx = "shake") =>
            new StoryLine { speaker = "boss:" + name, text = text, bg = "arena", cam = "push", fx = fx, show = boss, left = left, right = "m:" + boss };

        public static readonly StoryScene[] All = Build();

        static StoryScene[] Build()
        {
            return new[]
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
                // Chapter 1 as approved on 2026-12-25 (plans/2026-12-24-cutscene-scripts-v6.md).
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
                // Chapters 3 to 7, filmed on 2026-12-30 from the same scripts (plans/2026-12-30-chapters-3-to-7.md).
                new StoryScene { id = OpeningId(2), title = "Chapter 3: Subway Line 9", kind = StoryKind.Opening, district = 2, lines = new[]
                {
                    S("doha", "I took this train to work.", "kai", "doha", "arena", "pan", "smoke"),
                    S("kai", "Do they always stare?", "kai", "doha", "arena", "push", "smoke", "broodling"),
                    S("doha", "They are not looking at us.", "kai", "doha", "arena", "still", "smoke", "broodling"),
                    S("kai", "They're all walking to the city center.", "kai", "doha", "arena", "pan", "smoke", "ant"),
                    S("doha", "Behind me.", "kai", "doha", "arena", "still", "rift,dark"),
                    S("kai", "Beside you.", "kai", "doha", "arena", "push", "rift,dark"),
                }},
                new StoryScene { id = EndingId(2), title = "Chapter 3: Subway Line 9 (ending)", kind = StoryKind.Ending, district = 2, lines = new[]
                {
                    B("ant", "Hive Knight", "The path... belongs... to her."),
                    S("kai", "To who?", "kai", "m:ant", "arena", "orbit", "bind,embers"),
                    S("doha", "The market. The harbor. Here.", "kai", "doha", "arena", "pan", "smoke"),
                    S("sera", "I know this hand.", "kai", "sera", "arena", "push", "smoke"),
                    S("kai", "Whose?", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "Someone who's dead.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "Then let's get ahead of the pen.", "kai", "sera", "arena", "push", "embers"),
                }},
                new StoryScene { id = OpeningId(3), title = "Chapter 4: Skyline Towers", kind = StoryKind.Opening, district = 3, lines = new[]
                {
                    S("officer", "Riftwarden Bureau. This street is closed.", "kai", null, "arena", "pan", "smoke", "rivetling"),
                    S("officer", "You're registered as an E-rank.", "kai", null, "arena", "still", "smoke"),
                    S("kai", "Your paperwork's slow.", "kai", null, "arena", "push", "smoke"),
                    S("sera", "Arrest him later.", "kai", "sera", "arena", "still", "shake", "golem"),
                    S("kai", "The city was building something. And it wasn't for us.", "kai", null, "arena", "rise", "rift,dark"),
                }},
                new StoryScene { id = EndingId(3), title = "Chapter 4: Skyline Towers (ending)", kind = StoryKind.Ending, district = 3, lines = new[]
                {
                    S("kai", "There you are again.", "kai", "m:golem", "arena", "push", "shake,rift", "golem"),
                    S("sera", "Is that yours?", "kai", "sera", "arena", "orbit", "bind,embers"),
                    S("kai", "Not all of it.", "kai", "sera", "arena", "still", "embers"),
                    S("officer", "No hunter climbs four ranks. What are you?", "kai", null, "arena", "push", "smoke"),
                    S("kai", "Ask who put that there.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "They already know.", "kai", "sera", "arena", "push", "embers"),
                }},
                new StoryScene { id = OpeningId(4), title = "Chapter 5: Red Spire", kind = StoryKind.Opening, district = 4, lines = new[]
                {
                    S("sera", "Six guilds. One tower. Not one of them is looking up.", "kai", "sera", "arena", "pan", "smoke"),
                    S("kai", "They're not fighting over the Spire. They're the bait.", "kai", "sera", "arena", "rise", "embers", "emberwing"),
                    S("kai", "Sera?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "...Nothing. I thought I knew that light.", "kai", "sera", "arena", "push", "rift,embers"),
                }},
                new StoryScene { id = EndingId(4), title = "Chapter 5: Red Spire (ending)", kind = StoryKind.Ending, district = 4, lines = new[]
                {
                    B("orc", "Crimson Warlord", "Guilds. Bureau. Hunters. You all bleed the same color."),
                    S("kai", "So stop spilling it.", "kai", "m:orc", "arena", "orbit", "bind,embers"),
                    S("veyra", "Sera. You kept my lantern lit.", "kai", "veyra", "arena", "push", "rift,dark"),
                    S("sera", "I was thirteen. I looked for you for a year.", "kai", "sera", "arena", "still", "rift"),
                    S("veyra", "I found something better.", "kai", "veyra", "arena", "still", "rift,dark"),
                    S("veyra", "Bring me my chain, little hunter. The Rift Core.", "kai", "veyra", "arena", "push", "rift,dark,shake"),
                    S("kai", "I'm not bringing you anything. I'm coming anyway.", "kai", "veyra", "arena", "push", "rift,embers"),
                }},
                new StoryScene { id = OpeningId(5), title = "Chapter 6: Rift Core", kind = StoryKind.Opening, district = 5, lines = new[]
                {
                    S("mina", "It's breathing.", "kai", "mina", "arena", "rise", "rift,embers"),
                    S("kai", "It's sleeping. Don't wake it.", "kai", "mina", "arena", "still", "rift"),
                    S("mina", "Why aren't they attacking?", "kai", "mina", "arena", "pan", "rift", "demon"),
                    S("kai", "Because they think I'm supposed to be here.", "kai", "mina", "arena", "push", "rift", "demon"),
                    S("mina", "We can still turn around.", "kai", "mina", "arena", "still", "rift,shake", "breachmaw"),
                    S("kai", "If I turn around, it's still here.", "kai", "mina", "arena", "push", "rift,dark", "breachmaw"),
                }},
                new StoryScene { id = EndingId(5), title = "Chapter 6: Rift Core (ending)", kind = StoryKind.Ending, district = 5, lines = new[]
                {
                    B("demon", "Rift Sovereign", "I remember the first door. I remember who opened it.", "kai", "shake,flash,rift"),
                    S("kai", "Veyra made the first breach. And this was hers.", "kai", "m:demon", "arena", "orbit", "bind,embers"),
                    S("mina", "It's closed. Kai, you closed it!", "kai", "mina", "arena", "still", "embers"),
                    S("sera", "That wasn't a door closing.", "kai", "sera", "arena", "rise", "crack,shake,dark"),
                    S("kai", "It was a lock. And I just opened it.", "kai", "sera", "arena", "push", "crack,rift"),
                }},
                new StoryScene { id = OpeningId(6), title = "Chapter 7: Hollow Sun", kind = StoryKind.Opening, district = 6, lines = new[]
                {
                    S("kai", "I spent all year trying to climb. I never asked what I was climbing toward.", "kai", null, "arena", "rise", "embers", "wraith"),
                    S("kai", "It's getting stronger than me. If I stay here, she can't have it.", "kai", "sera", "arena", "push", "embers"),
                    S("sera", "She made a key. You were nine, and you picked it up. It's yours.", "kai", "sera", "arena", "still", "embers"),
                    S("doha", "Beside you.", "kai", "doha", "arena", "still", "embers"),
                    S("mina", "They hate the light. Good.", "kai", "mina", "arena", "pan", "rift,embers", "wraith"),
                }},
                new StoryScene { id = EndingId(6), title = "Chapter 7: Hollow Sun (ending)", kind = StoryKind.Ending, district = 6, lines = new[]
                {
                    B("drake", "Eclipse Wyrm", "*the sun goes dark*", "kai", "shake,flash,rift"),
                    S("veyra", "Seven Echoes in one chain. Thank you, little hunter.", "kai", "veyra", "arena", "orbit", "bind,embers"),
                    S("veyra", "That is the key to the last door.", "kai", "veyra", "arena", "push", "rift,dark"),
                    S("kai", "A key turns both ways.", "kai", "veyra", "arena", "push", "embers,flash"),
                    S("veyra", "There are other cities, Sera. Other doors.", "kai", "veyra", "arena", "still", "rift,dark"),
                    S("sera", "Rest tonight.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "And tomorrow?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Tomorrow we find that crack.", "kai", "sera", "arena", "push", "embers"),
                }},
            };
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
