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
    /// bg: "sky" (the night the Surge split the sky), "key" (key art), "arena" (the scene's district in 3D), "dark".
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
                new StoryScene { id = PrologueId, title = "Prologue: The Night of the Surge", kind = StoryKind.Prologue, district = 0, lines = new[]
                {
                    N("Ten years ago, the sky over Kaelport split open.", "sky", "rise", "crack"),
                    N("We called it the Surge. Gold light poured through the crack, and the streets began to tear.", "sky", "push", "crack,shake,flash,embers"),
                    N("Breaches opened in the markets, the harbor and the tunnels. Things came out of them.", "arena", "pan", "smoke,rift", "goblin"),
                    N("We called them Echoes. You could kill one. Nobody could keep one.", "arena", "push", "smoke,rift", "goblin"),
                    N("Some of us drank in the Surge and woke up stronger. They called us hunters, ranked from E up, by how much light we could hold.", "key", "push", "embers"),
                    N("Most E ranks quit in their first year.", "key", "still"),
                    S("kai", "Most. Not all.", "kai", null, "key", "push"),
                    S("sera", "You're the E rank who keeps signing up for the Old Market? That breach eats hunters.", "kai", "sera", "arena", "pan", "rift"),
                    S("kai", "Then it's hungry. So am I.", "kai", "sera", "arena", "still", "rift"),
                    N("That night the Old Market breach woke up. And Kai's chain blade did something no hunter's weapon had ever done.", "arena", "orbit", "crack,embers,rift", "goblin"),
                    S("sera", "Stay behind me, rookie. And try not to die.", "kai", "sera", "arena", "push", "rift,embers"),
                }},
            };

            // One opening and one ending per district, in map order.
            string[][] open =
            {
                new[] { "sera", "The Old Market breach is wide open. Goblins have taken the stalls, and something big is giving the orders." },
                new[] { "mina", "Smugglers are selling breach cores at Harbor 7. Someone is buying all of them, and paying with gold that doesn't exist." },
                new[] { "doha", "Subway Line 9. The tunnels hum. Every tunnel points to the city centre." },
                new[] { "sera", "The Skyline Towers are bending. The steel is moving on its own, and the Association has sealed off the streets." },
                new[] { "kai", "Every guild in Kaelport is fighting over the Red Spire. Nobody's watching what's climbing out of it." },
                new[] { "mina", "The Rift Core. This is where the first breach opened ten years ago. I can feel it breathing." },
                new[] { "sera", "The Hollow Sun is rising over the city. If it opens all the way, there won't be a Kaelport to save." },
            };
            // An optional narrator line after the opening speaker, per district (null: none).
            string[] openExtra =
            {
                null, null, null, null,
                "The Spire never sleeps. Its clubs stayed open even after the breach climbed out of the basement.",
                null,
                "The wraiths fear one thing. Light.",
            };
            string[][] bossLine =
            {
                new[] { "goblin", "Goblin Warlord", "Little hunter. Your bones will make a fine crown." },
                new[] { "wolf", "Moonfang Alpha", "*a howl that shakes the cranes*" },
                new[] { "ant", "Hive Knight", "The hive guards the path. The path belongs to her." },
                new[] { "golem", "Iron Colossus", "*steel screams as the towers rise to their feet*" },
                new[] { "orc", "Crimson Warlord", "Guilds, Association, hunters. All of you bleed the same colour." },
                new[] { "demon", "Rift Sovereign", "I remember the first door. I remember who opened it." },
                new[] { "drake", "Eclipse Wyrm", "*the sun goes dark*" },
            };
            string[][][] end =
            {
                new[] { new[] { "narrator", "The Warlord fell, and Kai's chain blade drank in its Echo. No hunter had ever bound one." },
                        new[] { "narrator", "Goblin iron crept onto his shoulder as a spiked pauldron, and his chain learned the Warlord's sweep." },
                        new[] { "sera", "You just did the impossible, rookie. Welcome to the Lantern House." },
                        new[] { "doha", "Gunho Pyo. Tank. Welcome." },
                        new[] { "mina", "Narae Seol. I patch people up. Try not to need me too often." } },
                new[] { new[] { "narrator", "The Alpha's Echo settled on Kai's shoulders as a black pelt laced with embers. His blade curved like a fang." },
                        new[] { "narrator", "The shipment was full of breach cores, every one marked with the same black sun." },
                        new[] { "mina", "Someone powerful wanted these. Someone who knew we'd come." },
                        new[] { "kai", "Then we keep following the cores." } },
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

            for (int d = 0; d < open.Length; d++)
            {
                string dName = GameData.Districts[d].name, boss = bossLine[d][0];
                var opening = new List<StoryLine>
                {
                    N($"{dName}.", "arena", "rise", d >= 5 ? "rift,embers" : "smoke"),
                    S(open[d][0], open[d][1], "kai", open[d][0] == "kai" ? "sera" : open[d][0], "arena", "pan", "rift"),
                };
                if (openExtra[d] != null) opening.Add(N(openExtra[d], "arena", "pan", d >= 5 ? "rift,embers" : "smoke"));
                opening.Add(N("Somewhere at the end of the breach, it waits.", "arena", "push", "rift,dark", boss));
                list.Add(new StoryScene { id = OpeningId(d), title = $"Chapter {d + 1}: {dName}", kind = StoryKind.Opening, district = d, lines = opening.ToArray() });

                var ending = new List<StoryLine> { B(boss, bossLine[d][1], bossLine[d][2], "kai", d >= 5 ? "shake,flash,rift" : "shake") };
                foreach (var l in end[d])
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
