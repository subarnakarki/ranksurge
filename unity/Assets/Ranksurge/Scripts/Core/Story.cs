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
            new StorySpeaker { id = "noodle", name = "Noodle Man", hex = "#FDBA74", voice = "An older stall owner: loud, gruff and fond of Kai." },
            new StorySpeaker { id = "young", name = "Young Sera", hex = "#7DD3FC", voice = "Sera at thirteen, far away and calling." },
            new StorySpeaker { id = "boss", name = "", hex = "#F87171", voice = "A deep growl, processed and distorted." },
        }.ToDictionary(x => x.id);

        static StoryLine S(string speaker, string text, string left, string right = null, string bg = "arena", string cam = "still", string fx = null, string show = null) =>
            new StoryLine { speaker = speaker, text = text, bg = bg, cam = cam, fx = fx, show = show, left = left, right = right };

        public static readonly StoryScene[] All = Build();

        static StoryScene[] Build()
        {
            // The lines of story v8, as the finished videos say them. Written from plans/art/story-ch3-7/v8/lines.txt by
            // agent-tools/story_scenes_cs.py; the voice clips are cut from the same takes by agent-tools/cut_voice_clips.py.
            return new[]
            {
                new StoryScene { id = PrologueId, title = "Prologue: The Night the Market Woke", kind = StoryKind.Prologue, district = 0, lines = new[]
                {
                    S("kai", "Ten years ago, the sky broke. I was nine.", null, null, "sky", "rise", "crack"),
                    S("kai", "Everybody ran. Nobody stopped.", null, null, "sky", "still"),
                    S("noodle", "That's your third bowl, kid. And you still haven't paid for the first!", "kai", null, "arena", "pan", "smoke"),
                    S("kai", "Put it on my tab. When I'm S-rank, I'll buy you the whole street!", "kai", null, "arena", "still", "smoke"),
                    S("noodle", "You're an E-rank.", "kai", null, "arena", "still", "smoke"),
                    S("kai", "So far!", "kai", null, "arena", "still", "smoke"),
                    S("kai", "...That's weird.", "kai", null, "arena", "push", "rift,shake"),
                    S("kai", "Echoes. You can kill one. Nobody can keep one.", null, null, "arena", "pan", "smoke,embers", "stallskulk"),
                    S("noodle", "Kid! The way out is over here!", "kai", null, "arena", "push", "embers", "stallskulk"),
                    S("kai", "I know!", "kai", null, "arena", "still", "embers", "stallskulk"),
                    S("kai", "Hey. Hey, look at me. I've got you. See the noodle man?", "kai", null, "arena", "still", "embers", "stallskulk"),
                    S("kai", "Run to him, and don't look back!", "kai", null, "arena", "still", "embers", "stallskulk"),
                    S("kai", "Hunters are ranked from S down to E. I'm an E.", "kai", null, "arena", "push", "embers", "stallskulk"),
                    S("kai", "That means I'm supposed to run too.", null, null, "arena", "still", "embers", "stallskulk"),
                    S("kai", "I had that one!", "kai", "sera", "arena", "still", "flash,shake", "stallskulk"),
                    S("sera", "You really didn't.", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("sera", "You're an E-rank. Most E-ranks run the first time a breach opens in front of them.", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("kai", "Most. Not all.", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("sera", "That wasn't a compliment.", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("kai", "Too late, I'm keeping it!", "kai", "sera", "arena", "still", null, "stallskulk"),
                    S("sera", "What is that chain doing?", "kai", "sera", "arena", "push", "embers", "stallskulk"),
                    S("kai", "No idea! It's never done this before! Hey! Stop that! Heel!", "kai", "sera", "arena", "still", "embers", "stallskulk"),
                    S("sera", "Then stay behind me, rookie. And try not to die.", "kai", "sera", "arena", "still", "embers", "stallskulk"),
                    S("kai", "You say that to everybody?", "kai", "sera", "arena", "still", "embers", "stallskulk"),
                    S("sera", "Only the ones I think might listen.", "kai", "sera", "arena", "still", "embers", "stallskulk"),
                    S("kai", "That was the night the market woke. And so did my chain.", "kai", "sera", "arena", "orbit", "embers", "stallskulk"),
                }},
                new StoryScene { id = OpeningId(0), title = "Chapter 1: Old Market", kind = StoryKind.Opening, district = 0, lines = new[]
                {
                    S("sera", "Six streets in one night. And look, they're not eating any of it.", "kai", "sera", "arena", "pan", "smoke", "strongbox"),
                    S("sera", "Goblins never share. So why is it all going into one pile?", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "Because somebody bigger told them to.", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "Wait. That's the noodle man's pot! I eat out of that pot!", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("sera", "Focus, rookie. We watch, we count, and we wait.", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "There are people hiding in those houses, Sera. They don't have an hour!", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("sera", "And you have one chain and no plan.", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "I've got half a plan!", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("sera", "Which half?", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "The jumping.", "kai", "sera", "arena", "still", "smoke", "strongbox"),
                    S("kai", "...Okay. That's somebody bigger.", "kai", "sera", "arena", "push", "rift,dark,embers", "goblin"),
                    S("kai", "You again? You want him? Yeah. Me too.", "kai", "sera", "arena", "still", "dark,embers", "goblin"),
                    S("kai", "Hey, Your Majesty! I want that pot back!", "kai", "sera", "arena", "still", "dark,embers", "goblin"),
                    S("sera", "That is NOT a plan!", "kai", "sera", "arena", "still", "dark,embers", "goblin"),
                }},
                new StoryScene { id = EndingId(0), title = "Chapter 1: Old Market (ending)", kind = StoryKind.Ending, district = 0, lines = new[]
                {
                    S("boss:Goblin Warlord", "Little hunter. You come to me alone? Your bones will make a fine crown!", "kai", "m:goblin", "arena", "push", "shake", "goblin"),
                    S("kai", "Find somebody else's! I'm still using mine!", "kai", "m:goblin", "arena", "still", null, "goblin"),
                    S("kai", "You're fast for a big guy! But I'm faster! Surge Hook!", "kai", "m:goblin", "arena", "push", "shake,flash", "goblin"),
                    S("kai", "And this one's for the noodle man! TETHER STORM!", "kai", "m:goblin", "arena", "still", null, "goblin"),
                    S("boss:Goblin Warlord", "On my knees... to an E-rank? No! I was promised a kingdom! She promised me!", "kai", "m:goblin", "arena", "push", "shake", "goblin"),
                    S("kai", "She? Who's she?!", "kai", "m:goblin", "arena", "still", null, "goblin"),
                    S("kai", "Oh no, you don't! Everybody says nobody can keep an Echo!", "kai", "m:goblin", "arena", "push", "shake,flash", "goblin"),
                    S("kai", "Well, nobody ever asked me! Get... IN HERE!", "kai", "m:goblin", "arena", "still", null, "goblin"),
                    S("kai", "It wanted that crown so badly. For one second, I wanted it too.", null, null, "arena", "orbit", "bind,embers"),
                    S("sera", "You... bound it? Nobody can do that. Nobody has ever done that! How did you--", "kai", "sera", "arena", "still", "embers"),
                    S("mina", "Move, move, coming through! Hold still. I'm Narae. I fix people.", "kai", "mina", "arena", "still"),
                    S("mina", "Who grabs a burning chain with his bare hand?!", "kai", "mina", "arena", "still"),
                    S("kai", "I'm fine.", "kai", "mina", "arena", "still"),
                    S("mina", "That's one.", "kai", "mina", "arena", "still"),
                    S("kai", "One what?", "kai", "mina", "arena", "still"),
                    S("mina", "Never mind. Give me the other hand.", "kai", "mina", "arena", "still"),
                    S("doha", "Gunho. I stand in front of people.", "kai", "doha", "arena", "still"),
                    S("kai", "That's it? That's the whole introduction?", "kai", "doha", "arena", "still"),
                    S("doha", "It's a big job.", "kai", "doha", "arena", "still"),
                    S("sera", "The Lantern House has a bed free. It's small, and the roof leaks.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "But there's always a light on, and nobody asks where you came from.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "What's the catch?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Narae cooks.", "kai", "sera", "arena", "still", "embers"),
                    S("mina", "I heard that!", "kai", "mina", "arena", "still", "embers"),
                    S("kai", "...Lead the way.", "kai", "mina", "arena", "still", "embers"),
                }},
                new StoryScene { id = OpeningId(1), title = "Chapter 2: Harbor 7", kind = StoryKind.Opening, district = 1, lines = new[]
                {
                    S("mina", "Let me see that hand. Does it still hurt?", "kai", "mina", "arena", "pan", "smoke"),
                    S("kai", "I'm fine.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "That's nine.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "Are you counting something?", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Nope!", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Sera isn't sleeping, you know. She sits up all night drawing that chain and asking herself how you did it.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "If she finds out, I hope she tells me.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Where did you even get it?", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "Off the street, the day the sky broke. Everybody was running, and it was just lying there.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "I guess nobody wanted either of us.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "...Well. That was stupid of them.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Kai, look! Those are breach hounds! On a leash! And the men aren't even scared!", "kai", "mina", "arena", "pan", "smoke", "dockfang"),
                    S("kai", "You can't tame an Echo. Everybody knows that. So who taught them how?", "kai", "mina", "arena", "still", "smoke", "dockfang"),
                    S("kai", "Okay. Something out there scares the monsters. You stay up here.", "kai", "mina", "arena", "push", "rift,dark"),
                    S("mina", "Excuse me? I'm your medic! I go where the bleeding is, and you bleed all the time!", "kai", "mina", "arena", "still", "dark"),
                    S("kai", "That was once!", "kai", "mina", "arena", "still", "dark"),
                    S("mina", "That was Tuesday!", "kai", "mina", "arena", "still", "dark"),
                }},
                new StoryScene { id = EndingId(1), title = "Chapter 2: Harbor 7 (ending)", kind = StoryKind.Ending, district = 1, lines = new[]
                {
                    S("kai", "Come on, then! What are you waiting for?! ...It isn't coming.", "kai", "m:wolf", "arena", "push", "shake", "wolf"),
                    S("mina", "It can barely stand. And it still won't leave those crates.", "kai", "mina", "arena", "still", "smoke", "wolf"),
                    S("kai", "You're not hunting. You're guarding.", "kai", "m:wolf", "arena", "push", "embers", "wolf"),
                    S("kai", "Somebody told you to stay... and then they never came back for you.", "kai", "m:wolf", "arena", "still", "embers", "wolf"),
                    S("kai", "Then come with me! You've waited long enough! Nobody's leaving you behind again!", "kai", "m:wolf", "arena", "still", "embers", "wolf"),
                    S("mina", "Kai, there's a mark on this one. A black sun.", "kai", "mina", "arena", "orbit", "bind,embers"),
                    S("mina", "This one too... They all have it! Somebody made these!", "kai", "mina", "arena", "still", "embers"),
                    S("kai", "Hey! What are you doing?! Let go!", "kai", "mina", "arena", "push", "shake,rift"),
                    S("mina", "Kai, your arm!", "kai", "mina", "arena", "still"),
                    S("kai", "It isn't me! It's the chain! It wants them!", "kai", "mina", "arena", "still"),
                    S("kai", "I said... NO!", "kai", "mina", "arena", "still"),
                    S("mina", "Are you all right?", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "I'm fine.", "kai", "mina", "arena", "still", "smoke"),
                    S("mina", "Fourteen.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "Forget the smugglers, Narae. Somebody left that wolf here to die for a box.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "I want to meet whoever draws that sun.", "kai", "mina", "arena", "still", "smoke"),
                    S("kai", "It's three in the morning, and it's pouring. Does that thing ever go out?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Not while I'm here.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Who is it for?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Somebody who might be lost.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Go to bed, Kai. You smell like wet wolf.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Don't tell anybody.", "kai", null, "arena", "push", "embers"),
                }},
                new StoryScene { id = OpeningId(2), title = "Chapter 3: Subway Line 9", kind = StoryKind.Opening, district = 2, lines = new[]
                {
                    S("kai", "Everyone in Kaelport knows somebody who took the train the day the sky broke and never came home.", null, null, "arena", "pan", "smoke"),
                    S("kai", "Gunho remembers all of them.", "kai", null, "arena", "still", "smoke"),
                    S("doha", "Careful. Step around that one. Please.", "kai", "doha", "arena", "still", "smoke"),
                    S("kai", "Whoa. What kind of monster bends solid iron like that?", "kai", "doha", "arena", "push", "smoke"),
                    S("doha", "A frightened one. Those are my hands, Kai.", "kai", "doha", "arena", "still", "smoke"),
                    S("doha", "I was a riot officer. They ordered me to shut this gate, and there were still people on the stairs.", "kai", "doha", "arena", "still", "smoke"),
                    S("doha", "So I held it open.", "kai", "doha", "arena", "still", "smoke"),
                    S("kai", "All by yourself?! For how long?", "kai", "doha", "arena", "still", "smoke"),
                    S("doha", "Until my arms gave out. Eleven people made it through. It wasn't long enough.", "kai", "doha", "arena", "still", "smoke"),
                    S("kai", "Tell that to the eleven, big guy.", "kai", "doha", "arena", "still", "smoke"),
                    S("kai", "Gunho... please tell me that ceiling always had eyes.", "kai", "doha", "arena", "rise", "smoke,dark", "broodling"),
                    S("doha", "Hundreds of them. Don't run. Don't even breathe.", "kai", "doha", "arena", "still", "smoke,dark", "broodling"),
                    S("kai", "Hold on. We're standing right under them, and they don't even care. What are they looking at?", "kai", "doha", "arena", "still", "smoke,dark", "broodling"),
                    S("kai", "They walked right past us! It's like rush hour down here. Every one of them is late for the same job.", "kai", "doha", "arena", "pan", "smoke", "ant"),
                    S("doha", "Then who do they work for?", "kai", "doha", "arena", "still", "smoke", "ant"),
                    S("kai", "No, no, no. Not now! Why do you always pick the worst possible time?!", "kai", "doha", "arena", "still", "smoke", "ant"),
                    S("doha", "Get behind me, Kai! This time I'll hold! I'll hold as long as it takes!", "kai", "doha", "arena", "push", "rift,shake", "ant"),
                    S("kai", "You already held that gate alone, Gunho! You've been holding it for ten years!", "kai", "doha", "arena", "still", null, "ant"),
                    S("kai", "So move over. Tonight we hold it together!", "kai", "doha", "arena", "still", null, "ant"),
                }},
                new StoryScene { id = EndingId(2), title = "Chapter 3: Subway Line 9 (ending)", kind = StoryKind.Ending, district = 2, lines = new[]
                {
                    S("boss:Hive Knight", "None... shall pass. She told me... hold this gate... until I return.", "kai", "m:ant", "arena", "push", "shake", "ant"),
                    S("kai", "Look at you! You can't even stand! She's not coming back for you!", "kai", "m:ant", "arena", "still", null, "ant"),
                    S("boss:Hive Knight", "Then I will hold it... a little longer.", "kai", "m:ant", "arena", "still", "smoke", "ant"),
                    S("kai", "...You and Gunho would have gotten along.", "kai", "m:ant", "arena", "still", "smoke", "ant"),
                    S("kai", "The Warlord wanted a crown. The wolf wanted its pack back.", null, null, "arena", "orbit", "bind,embers"),
                    S("kai", "This one only wanted somebody to say it: you did enough. You can rest now.", "kai", null, "arena", "still", "embers"),
                    S("doha", "Kai. You need to see this. It's the whole city. The market. The harbor.", "kai", "doha", "arena", "pan", "smoke"),
                    S("kai", "Every breach we ever fought.", "kai", "doha", "arena", "still", "smoke"),
                    S("doha", "And this light... this is us.", "kai", "doha", "arena", "still", "smoke"),
                    S("kai", "All on one line. They weren't accidents. Somebody planned this!", "kai", "doha", "arena", "still", "smoke"),
                    S("sera", "That lantern's crooked. She always drew it crooked. I used to tease her about it.", "kai", "sera", "arena", "push", "smoke"),
                    S("kai", "Sera... who did?", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "Veyra. I was a kid with nowhere to go, and she opened the door.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "Where is she now?", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "They said the Surge took her. I looked for a year.", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "In the end I buried an empty box, just so I'd have somewhere to bring flowers.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "But if she drew this...", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "Don't. Don't say it out loud. Not until I can.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "Uh, guys? This isn't me! My arm's moving by itself!", "kai", "doha", "arena", "push", "shake,embers"),
                    S("doha", "It's pointing at the towers. It wants you to go there.", "kai", "doha", "arena", "still", "embers"),
                    S("kai", "So now my own arm gives me orders? Fine!", "kai", "doha", "arena", "still", "embers"),
                    S("kai", "Whoever drew this map, I'm going to be standing there when they show up!", "kai", "doha", "arena", "still", "embers"),
                }},
                new StoryScene { id = OpeningId(3), title = "Chapter 4: Skyline Towers", kind = StoryKind.Opening, district = 3, lines = new[]
                {
                    S("kai", "The day after the sky broke, this city started building. Higher every year.", null, null, "arena", "rise", "smoke", "rivetling"),
                    S("kai", "I used to think that was courage. Then the buildings started moving.", "kai", null, "arena", "still", "smoke", "rivetling"),
                    S("officer", "Riftwarden Bureau! This street is closed.", "kai", null, "arena", "still", "smoke"),
                    S("officer", "Rank and registration, hunter, and don't waste my evening.", "kai", null, "arena", "still", "smoke"),
                    S("kai", "Okay, but you might want to sit down for this one.", "kai", null, "arena", "still", "smoke"),
                    S("officer", "E-rank. No... D. C? It's still climbing! B?! That's impossible!", "kai", null, "arena", "push", "embers"),
                    S("kai", "Yeah, it does that. Sorry about your scanner. Was it expensive?", "kai", null, "arena", "still", "embers"),
                    S("sera", "Get your people off this street! Now!", "kai", "sera", "arena", "still", "shake", "golem"),
                    S("officer", "On whose authority? The Bureau gives the orders here, Miss Vance!", "kai", "sera", "arena", "still", null, "golem"),
                    S("sera", "On his! Go on, ask to see his papers!", "kai", "sera", "arena", "still", null, "golem"),
                    S("kai", "I could feel it through the whole street. One giant heartbeat.", null, null, "arena", "rise", "rift,dark", "golem"),
                    S("kai", "What scared me wasn't how big it was. What scared me was that mine kept time with it.", "kai", null, "arena", "still", "dark", "golem"),
                }},
                new StoryScene { id = EndingId(3), title = "Chapter 4: Skyline Towers (ending)", kind = StoryKind.Ending, district = 3, lines = new[]
                {
                    S("kai", "There you are again. The same black sun. Somebody put that thing inside you, didn't they?", "kai", "m:golem", "arena", "push", "shake,rift", "golem"),
                    S("kai", "Then hold still, big guy. I'm taking it out! Surge Hook!", "kai", "m:golem", "arena", "still", null, "golem"),
                    S("kai", "Ngh... it's cold. Why is it so cold...?", "kai", null, "arena", "orbit", "bind,dark"),
                    S("kai", "...Ow. Did we win?", "kai", "sera", "arena", "push", "embers"),
                    S("sera", "You idiot! Your heart stopped! I was counting the seconds, and you were gone!", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Sorry. I'll try to die quieter next time.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "There is no next time! Do you hear me?!", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Wait. ...Kai, there are two.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Two what?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "Heartbeats. One of them is yours.", "kai", "sera", "arena", "still", "embers"),
                    S("officer", "I saw that. You died on this roof, and then you got back up. What in the world are you?", "kai", null, "arena", "push", "smoke"),
                    S("kai", "You first! That black sun was in the harbor, and now it's here.", "kai", null, "arena", "still", "smoke"),
                    S("kai", "Everyone else screams when they see it. So why aren't you even surprised?!", "kai", null, "arena", "still", "smoke"),
                    S("officer", "Go home. Both of you. I was never on this roof.", "kai", "sera", "arena", "still", "smoke"),
                    S("officer", "Please. My daughter still thinks we're the ones protecting this city.", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "He should have arrested us. He had every reason to.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "He wasn't angry, Sera. He was terrified. And not of me.", "kai", "sera", "arena", "still", "smoke"),
                }},
                new StoryScene { id = OpeningId(4), title = "Chapter 5: Red Spire", kind = StoryKind.Opening, district = 4, lines = new[]
                {
                    S("kai", "Six guilds came for the Red Spire. For the money, for the glory, for the front page.", null, null, "arena", "rise", "smoke,embers"),
                    S("kai", "They were so busy fighting each other that nobody asked why it was glowing.", "kai", null, "arena", "still", "smoke,embers"),
                    S("kai", "Shouldn't we help somebody?", "kai", "sera", "arena", "pan", "smoke"),
                    S("sera", "Which side?", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "I don't know, the one that's losing?", "kai", "sera", "arena", "still", "smoke"),
                    S("sera", "Look closer. They're all losing.", "kai", "sera", "arena", "still", "smoke"),
                    S("kai", "Okay, stop. You haven't yelled at me since the subway.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "I tripped over my own chain this morning and you didn't say one word. What's wrong?", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "I'm fine.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Hey, that's my line. I only say it when it isn't true.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "What if she's up there, Kai? What if she's been alive this whole time?", "kai", "sera", "arena", "push", "embers"),
                    S("sera", "Half of me wants to run up those stairs and hug her. The other half brought a sword.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "They waited for us. They let all six guilds walk right in...", "kai", "sera", "arena", "rise", "shake,embers", "emberwing"),
                    S("kai", "It wanted a crowd! Everybody get away from the tower! Move!", "kai", "sera", "arena", "still", "embers", "emberwing"),
                    S("sera", "She used to put a light in the highest window. It meant: come in, there's room for you.", "kai", "sera", "arena", "push", "rift,embers"),
                    S("sera", "Kai... that's her light.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Then let's go knock. And if it's a trap, I'll carry you out myself.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "You'd drop me.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Only once!", "kai", "sera", "arena", "still", "embers"),
                }},
                new StoryScene { id = EndingId(4), title = "Chapter 5: Red Spire (ending)", kind = StoryKind.Ending, district = 4, lines = new[]
                {
                    S("boss:Crimson Warlord", "Ha! All of you came running, for one shiny rock! She said you would!", "kai", "m:orc", "arena", "push", "shake", "orc"),
                    S("boss:Crimson Warlord", "She knows this city's greed better than you do!", "kai", "m:orc", "arena", "still", null, "orc"),
                    S("kai", "Who's she?! Who sent you?!", "kai", "m:orc", "arena", "still", null, "orc"),
                    S("boss:Crimson Warlord", "You will see, little chain! She is... No. No! I did everything you asked!", "kai", "m:orc", "arena", "still", null, "orc"),
                    S("kai", "Your war's over, big mouth! You're coming with me!", "kai", "m:orc", "arena", "orbit", "bind,embers", "orc"),
                    S("veyra", "Oh, look at you. You cut your hair. It suits you, Sera.", "kai", "veyra", "arena", "push", "rift,dark"),
                    S("sera", "Don't. Don't you dare talk like you just came back from the shops!", "kai", "sera", "arena", "still", "rift"),
                    S("sera", "I was thirteen! I slept beside that door for a year, so I'd hear you knock!", "kai", "sera", "arena", "still"),
                    S("veyra", "And you kept my lantern lit. All this time.", "kai", "veyra", "arena", "still"),
                    S("sera", "So you could find your way home!", "kai", "sera", "arena", "still", "rift,dark"),
                    S("veyra", "I know, sweetheart. I could see it.", "kai", "veyra", "arena", "still", "dark"),
                    S("sera", "You... could see it? From where?", "kai", "sera", "arena", "still", "dark"),
                    S("veyra", "From the other side. Every single night, that one little light.", "kai", "veyra", "arena", "still", "dark"),
                    S("veyra", "I could have come home whenever I liked. I'd just found something better.", "kai", "veyra", "arena", "still", "dark"),
                    S("kai", "That's enough! You don't get to smile at her like that!", "kai", "veyra", "arena", "push", "rift,shake"),
                    S("veyra", "And you must be the boy. You've taken such good care of my chain.", "kai", "veyra", "arena", "still"),
                    S("kai", "It's my chain! I've bled on every link of it!", "kai", "veyra", "arena", "still"),
                    S("veyra", "Have you? Then let's see which of us it remembers.", "kai", "veyra", "arena", "still"),
                    S("kai", "I don't care who made you! I'm the one who picked you up! So hold... ON!", "kai", "veyra", "arena", "push", "shake,embers"),
                    S("veyra", "Wonderful! Five Echoes, and still so stubborn!", "kai", "veyra", "arena", "still", "rift,dark"),
                    S("veyra", "Bring me two more, little hunter. I'll be waiting where it all began.", "kai", "veyra", "arena", "still", "dark"),
                    S("kai", "I'm not bringing you anything! I'm coming to drag you home,", "kai", "veyra", "arena", "still", "dark"),
                    S("kai", "and you're going to look her in the eye and say you're sorry!", "kai", "veyra", "arena", "still", "dark"),
                    S("sera", "She could see it, Kai. Every single night. And I never once let it go out.", "kai", "sera", "arena", "push", "embers"),
                }},
                new StoryScene { id = OpeningId(5), title = "Chapter 6: Rift Core", kind = StoryKind.Opening, district = 5, lines = new[]
                {
                    S("kai", "Ten years ago this was just a street. Somebody was hanging up laundry.", null, null, "arena", "rise", "rift,embers"),
                    S("kai", "Somebody was late for school. That one was me.", "kai", null, "arena", "still", "embers"),
                    S("kai", "Your staff's humming. Is somebody hurt?", "kai", "mina", "arena", "still", "rift"),
                    S("mina", "It's been doing that since the towers. I checked Sera. I checked Gunho. I even checked the cat!", "kai", "mina", "arena", "still"),
                    S("mina", "It only hums when I stand next to you.", "kai", "mina", "arena", "still"),
                    S("kai", "I'm fine.", "kai", "mina", "arena", "push", "rift"),
                    S("mina", "Forty-one!", "kai", "mina", "arena", "still"),
                    S("kai", "Forty-one what?", "kai", "mina", "arena", "still"),
                    S("mina", "Times you've told me you're fine! I write them down! And you know how many were true? Two!", "kai", "mina", "arena", "still"),
                    S("kai", "...You write them down?", "kai", "mina", "arena", "still"),
                    S("mina", "I'm your medic, dummy! I can't fix it if you won't tell me where it hurts!", "kai", "mina", "arena", "still"),
                    S("mina", "Kai, there must be a hundred of them. Why aren't they attacking?", "kai", "mina", "arena", "pan", "rift", "demon"),
                    S("kai", "Maybe they're shy.", "kai", "mina", "arena", "still", null, "demon"),
                    S("mina", "They're kneeling. Kai... they're kneeling to you.", "kai", "mina", "arena", "push", "rift,dark", "demon"),
                    S("kai", "Don't say it. Please don't say it.", "kai", "mina", "arena", "still", "dark", "demon"),
                    S("mina", "You leave half your dinner out for that cat, and you think nobody sees.", "kai", "mina", "arena", "still", "dark", "demon"),
                    S("mina", "No monster does that. That's what I was going to say.", "kai", "mina", "arena", "still", "dark", "demon"),
                    S("kai", "Narae. If I come out of there and I'm not me anymore...", "kai", "mina", "arena", "still", "rift,dark", "breachmaw"),
                    S("mina", "Then I'll drag you back by this sleeve and fix you! I fix people, remember?", "kai", "mina", "arena", "still", "dark", "breachmaw"),
                    S("mina", "So hold still. I'm not letting go.", "kai", "mina", "arena", "still", "dark", "breachmaw"),
                }},
                new StoryScene { id = EndingId(5), title = "Chapter 6: Rift Core (ending)", kind = StoryKind.Ending, district = 5, lines = new[]
                {
                    S("boss:Rift Sovereign", "I remember that chain, child. I was the first to walk through the door it held open.", "kai", "m:demon", "arena", "push", "shake,flash,rift", "demon"),
                    S("kai", "Then you saw who opened it. Show me!", "kai", "m:demon", "arena", "still", null, "demon"),
                    S("kai", "I've carried this thing for ten years. I've got a right to know!", "kai", "m:demon", "arena", "still", null, "demon"),
                    S("boss:Rift Sovereign", "Yes. But you will not thank me.", "kai", "m:demon", "arena", "still", null, "demon"),
                    S("veyra", "Everyone told me there was nothing behind the sky.", null, "veyra", "sky", "rise", "crack"),
                    S("veyra", "I only wanted to look. Just once. Just a little.", null, "veyra", "sky", "still"),
                    S("young", "Veyra! Come back! Please, come back!", null, null, "sky", "push", "crack,shake"),
                    S("kai", "It was her. She did this to all of us.", "kai", null, "arena", "orbit", "bind,embers"),
                    S("kai", "And the thing that held the door open... I've been wearing it since I was nine.", "kai", null, "arena", "still", "embers"),
                    S("mina", "It's closed! You did it, you really did it! Ten years, Kai! It's over!", "kai", "mina", "arena", "still", "embers"),
                    S("kai", "Ow, ow! Ribs! Medic!", "kai", "mina", "arena", "still", "embers"),
                    S("mina", "I am the medic!", "kai", "mina", "arena", "still", "embers"),
                    S("mina", "I'm sorry, I'm just so happy, I... Kai. Why is it still humming?", "kai", "mina", "arena", "still", "embers"),
                    S("sera", "That's not what a door sounds like when it closes. Kai, what did we just do?", "kai", "sera", "arena", "rise", "crack,shake,dark"),
                    S("kai", "It was never a door. It was a lock.", "kai", "sera", "arena", "still", "dark"),
                    S("kai", "Every Echo I took, every rank I climbed, I was so proud of it...", "kai", "sera", "arena", "still", "dark"),
                    S("kai", "And all that time I was turning the key for her.", "kai", "sera", "arena", "still", "dark"),
                }},
                new StoryScene { id = OpeningId(6), title = "Chapter 7: Hollow Sun", kind = StoryKind.Opening, district = 6, lines = new[]
                {
                    S("kai", "All year I wanted to be stronger. I never once asked who needed me to be.", null, null, "arena", "rise", "embers", "wraith"),
                    S("sera", "You're very loud for somebody who's sneaking out.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Go back inside, Sera. It's freezing.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "You first.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Then take it! Lock it up! I don't care!", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "She needs this chain, and I can't hold it much longer!", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "I'm not a hero, Sera! I'm just a kid who picked up the wrong thing in the street!", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "This lantern was never mine either. She left it behind, same as she left me.", "kai", "sera", "arena", "push", "embers"),
                    S("sera", "But I'm the one who lit it, every night, for ten years. That makes it mine.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "And every time somebody needed saving, you ran toward them.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "That was never the chain, Kai. That was you.", "kai", "sera", "arena", "still", "embers"),
                    S("doha", "You were going to fight without us. That hurts my feelings.", "kai", "doha", "arena", "still", "embers"),
                    S("mina", "Forty-two!", "kai", "mina", "arena", "still", "embers"),
                    S("kai", "I didn't even say it!", "kai", "mina", "arena", "still", "embers"),
                    S("mina", "You were about to! It's all over your stupid face!", "kai", "mina", "arena", "still", "embers"),
                    S("doha", "Somebody once told me to move over, and hold it together. So move over, Kai.", "kai", "doha", "arena", "still", "embers"),
                    S("sera", "Stay behind me, rookie. And try not to die.", "kai", "sera", "arena", "push", "rift,embers", "wraith"),
                    S("kai", "Not this time! When I was nine, everybody ran right past me.", "kai", "sera", "arena", "still", "embers", "wraith"),
                    S("kai", "I swore that one day I'd be the one who stands in front!", "kai", "sera", "arena", "still", "embers", "wraith"),
                    S("sera", "...Took you long enough.", "kai", "sera", "arena", "still", "embers", "wraith"),
                }},
                new StoryScene { id = EndingId(6), title = "Chapter 7: Hollow Sun (ending)", kind = StoryKind.Ending, district = 6, lines = new[]
                {
                    S("kai", "Seven Echoes. Everybody said it couldn't be done. I should have asked who was counting.", null, null, "arena", "orbit", "bind,embers", "drake"),
                    S("veyra", "They all told me nobody can keep an Echo.", "kai", "veyra", "arena", "push", "rift,dark"),
                    S("veyra", "Do you know what that makes you, little hunter?", "kai", "veyra", "arena", "still", "dark"),
                    S("kai", "Your worst mistake!", "kai", "veyra", "arena", "still", "dark"),
                    S("veyra", "My key.", "kai", "veyra", "arena", "still", "dark"),
                    S("doha", "I've got you! Not letting go! Not this time!", "kai", "doha", "arena", "push", "shake,flash"),
                    S("mina", "Kai! Don't you dare tell me you're fine!", "kai", "mina", "arena", "still"),
                    S("sera", "We've got you! Everybody, pull!", "kai", "sera", "arena", "still"),
                    S("kai", "Now I get it. You can kill an Echo, but nobody can keep one. They were never things to keep.", "kai", null, "arena", "push", "embers,flash"),
                    S("kai", "So go on! You carried me far enough! You're free!", "kai", null, "arena", "still", "embers"),
                    S("veyra", "What are you doing?! I waited ten years for that chain! They'll leave you! They always leave!", "kai", "veyra", "arena", "push", "rift,shake"),
                    S("kai", "Maybe they will! But you can't lock somebody in and call it home!", "kai", "veyra", "arena", "still"),
                    S("kai", "You leave a light on, and you let them choose!", "kai", "veyra", "arena", "still"),
                    S("kai", "They stayed... You idiots, you stayed!", "kai", null, "arena", "orbit", "embers,flash"),
                    S("kai", "Then come on! One last time, all of us together! TETHER STORM!", "kai", null, "arena", "still", "embers"),
                    S("sera", "Veyra! Take my hand! I'm angry, and I'm going to be angry for years!", "kai", "sera", "arena", "push", "rift,shake"),
                    S("sera", "But there's a bed for you! There's always been a bed! Come home!", "kai", "sera", "arena", "still"),
                    S("veyra", "Oh, Sera. You turned out so much better than me.", "kai", "veyra", "arena", "still", "rift,dark"),
                    S("veyra", "There are other cities. Other doors. I can't stop now.", "kai", "veyra", "arena", "still", "dark"),
                    S("veyra", "But leave the light on. Just in case.", "kai", "veyra", "arena", "still", "dark"),
                    S("sera", "You know, most E-ranks would have run.", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "Most. Not all.", "kai", "sera", "arena", "still", "embers"),
                    S("sera", "So? How do you feel?", "kai", "sera", "arena", "still", "embers"),
                    S("kai", "I'm fine.", "kai", "mina", "arena", "push", "embers"),
                    S("mina", "...Forty-three.", "kai", "mina", "arena", "still", "embers"),
                    S("kai", "No. I mean it this time.", "kai", "mina", "arena", "still", "embers"),
                    S("mina", "I know. That makes three.", "kai", "mina", "arena", "still", "embers"),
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
