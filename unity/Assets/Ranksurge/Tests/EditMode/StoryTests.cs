using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    public class StoryTests
    {
        [Test]
        public void EveryDistrictHasAnOpeningAndAnEnding()
        {
            Assert.IsNotNull(Story.Get(Story.PrologueId));
            for (int d = 0; d < GameData.Districts.Length; d++)
            {
                var open = Story.Get(Story.OpeningId(d));
                var end = Story.Get(Story.EndingId(d));
                Assert.IsNotNull(open, GameData.Districts[d].id);
                Assert.IsNotNull(end, GameData.Districts[d].id);
                Assert.AreEqual(d, open.district);
                Assert.AreEqual(StoryKind.Ending, end.kind);
            }
            Assert.AreEqual(Story.All.Length, Story.All.Select(s => s.id).Distinct().Count(), "scene ids are unique");
        }

        [Test]
        public void EveryLineHasTextAndAKnownSpeaker()
        {
            foreach (var sc in Story.All)
                for (int i = 0; i < sc.lines.Length; i++)
                {
                    var l = sc.lines[i];
                    Assert.IsFalse(string.IsNullOrWhiteSpace(l.text), $"{sc.id} line {i}");
                    Assert.IsTrue(l.speaker.StartsWith("boss:") || Story.Speakers.ContainsKey(l.speaker), $"{sc.id} line {i}: {l.speaker}");
                    Assert.IsTrue(Story.ReadSeconds(l.text) >= 2);
                }
        }

        /// <summary>The subtitle box holds three rows of about 45 letters.</summary>
        [Test]
        public void EveryLineFitsTheSubtitleBox()
        {
            foreach (var sc in Story.All)
                foreach (var l in sc.lines) Assert.LessOrEqual(l.text.Length, 125, $"{sc.id}: {l.text}");
        }

        [Test]
        public void VoiceClipsHaveStableNames()
        {
            Assert.AreEqual("prologue-03", Story.VoiceKey(Story.PrologueId, 3));
            Assert.AreEqual(Story.OpeningId(0) + "-00", Story.VoiceKey(Story.OpeningId(0), 0));
        }

        [Test]
        public void SeenScenesAreSavedOnceAndUnlockForReplay()
        {
            var s = Progression.NewSave();
            var first = Story.Unlocked(s).Select(x => x.id).ToList();
            CollectionAssert.Contains(first, Story.PrologueId);
            CollectionAssert.Contains(first, Story.OpeningId(0));
            CollectionAssert.DoesNotContain(first, Story.EndingId(0));

            Story.MarkSeen(s, Story.PrologueId);
            Story.MarkSeen(s, Story.PrologueId);
            Assert.AreEqual(1, s.storySeen.Count);

            s.cleared = GameData.BreachesPerDistrict;
            CollectionAssert.Contains(Story.Unlocked(s).Select(x => x.id).ToList(), Story.EndingId(0));
        }

        /// <summary>
        /// A new player once went from the tutorial's team page straight into Old Market 1 and never saw chapter 1 open.
        /// Every button that starts a breach asks Story.BeforeFight (CutsceneScreen.ToFight), so this is the rule for all of them.
        /// </summary>
        [Test]
        public void ANewPlayerSeesEachOpeningOnceBeforeADistrictsFirstFight()
        {
            var s = Progression.NewSave(storyStart: true);
            while (Tutorial.Step(s) != TutorialStep.Stage1) Tutorial.Advance(s, Tutorial.Step(s));
            Assert.AreEqual(Story.OpeningId(0), Story.BeforeFight(s, 0, 0), "the tutorial's first breach");
            // Closed in the middle of the scene: it is not marked seen, so it plays again.
            Assert.AreEqual(Story.OpeningId(0), Story.BeforeFight(s, 0, 0));
            // Watched to the end or skipped.
            Story.MarkSeen(s, Story.OpeningId(0));
            Assert.IsNull(Story.BeforeFight(s, 0, 0), "once only, a lost fight goes straight back in");
            Assert.AreEqual(TutorialStep.Stage1, Tutorial.Step(s), "the scene does not move the guide on");

            for (int d = 1; d < GameData.Districts.Length; d++)
                Assert.AreEqual(Story.OpeningId(d), Story.BeforeFight(s, d, 0), GameData.Districts[d].id);
        }

        [Test]
        public void OnlyTheFirstBreachOnNormalHasAnOpening()
        {
            var s = Progression.NewSave(storyStart: true);
            for (int b = 1; b < GameData.BreachesPerDistrict; b++) Assert.IsNull(Story.BeforeFight(s, 0, b));
            Assert.IsNull(Story.BeforeFight(s, 0, 0, Difficulty.Medium));
            Assert.IsNull(Story.BeforeFight(s, 0, 0, Difficulty.Hard));
        }

        /// <summary>The lines of story v8 as the finished videos say them (plans/art/story-ch3-7/v8/lines.txt), word for word and in order.</summary>
        [Test]
        public void TheApprovedScenesSayTheApprovedLines()
        {
            void Says(string id, params string[] lines) =>
                CollectionAssert.AreEqual(lines, Story.Get(id).lines.Select(l => Story.SpeakerOf(l).name + ": " + l.text).ToArray(), id);
            Says(Story.PrologueId,
                "Kai: Ten years ago, the sky broke. I was nine.",
                "Kai: Everybody ran. Nobody stopped.",
                "Noodle Man: That's your third bowl, kid. And you still haven't paid for the first!",
                "Kai: Put it on my tab. When I'm S-rank, I'll buy you the whole street!",
                "Noodle Man: You're an E-rank.",
                "Kai: So far!",
                "Kai: ...That's weird.",
                "Kai: Echoes. You can kill one. Nobody can keep one.",
                "Noodle Man: Kid! The way out is over here!",
                "Kai: I know!",
                "Kai: Hey. Hey, look at me. I've got you. See the noodle man?",
                "Kai: Run to him, and don't look back!",
                "Kai: Hunters are ranked from S down to E. I'm an E.",
                "Kai: That means I'm supposed to run too.",
                "Kai: I had that one!",
                "Sera Vance: You really didn't.",
                "Sera Vance: You're an E-rank. Most E-ranks run the first time a breach opens in front of them.",
                "Kai: Most. Not all.",
                "Sera Vance: That wasn't a compliment.",
                "Kai: Too late, I'm keeping it!",
                "Sera Vance: What is that chain doing?",
                "Kai: No idea! It's never done this before! Hey! Stop that! Heel!",
                "Sera Vance: Then stay behind me, rookie. And try not to die.",
                "Kai: You say that to everybody?",
                "Sera Vance: Only the ones I think might listen.",
                "Kai: That was the night the market woke. And so did my chain.");
            Says(Story.OpeningId(0),
                "Sera Vance: Six streets in one night. And look, they're not eating any of it.",
                "Sera Vance: Goblins never share. So why is it all going into one pile?",
                "Kai: Because somebody bigger told them to.",
                "Kai: Wait. That's the noodle man's pot! I eat out of that pot!",
                "Sera Vance: Focus, rookie. We watch, we count, and we wait.",
                "Kai: There are people hiding in those houses, Sera. They don't have an hour!",
                "Sera Vance: And you have one chain and no plan.",
                "Kai: I've got half a plan!",
                "Sera Vance: Which half?",
                "Kai: The jumping.",
                "Kai: ...Okay. That's somebody bigger.",
                "Kai: You again? You want him? Yeah. Me too.",
                "Kai: Hey, Your Majesty! I want that pot back!",
                "Sera Vance: That is NOT a plan!");
            Says(Story.EndingId(0),
                "Goblin Warlord: Little hunter. You come to me alone? Your bones will make a fine crown!",
                "Kai: Find somebody else's! I'm still using mine!",
                "Kai: You're fast for a big guy! But I'm faster! Surge Hook!",
                "Kai: And this one's for the noodle man! TETHER STORM!",
                "Goblin Warlord: On my knees... to an E-rank? No! I was promised a kingdom! She promised me!",
                "Kai: She? Who's she?!",
                "Kai: Oh no, you don't! Everybody says nobody can keep an Echo!",
                "Kai: Well, nobody ever asked me! Get... IN HERE!",
                "Kai: It wanted that crown so badly. For one second, I wanted it too.",
                "Sera Vance: You... bound it? Nobody can do that. Nobody has ever done that! How did you--",
                "Narae Seol: Move, move, coming through! Hold still. I'm Narae. I fix people.",
                "Narae Seol: Who grabs a burning chain with his bare hand?!",
                "Kai: I'm fine.",
                "Narae Seol: That's one.",
                "Kai: One what?",
                "Narae Seol: Never mind. Give me the other hand.",
                "Gunho Pyo: Gunho. I stand in front of people.",
                "Kai: That's it? That's the whole introduction?",
                "Gunho Pyo: It's a big job.",
                "Sera Vance: The Lantern House has a bed free. It's small, and the roof leaks.",
                "Sera Vance: But there's always a light on, and nobody asks where you came from.",
                "Kai: What's the catch?",
                "Sera Vance: Narae cooks.",
                "Narae Seol: I heard that!",
                "Kai: ...Lead the way.");
            Says(Story.OpeningId(1),
                "Narae Seol: Let me see that hand. Does it still hurt?",
                "Kai: I'm fine.",
                "Narae Seol: That's nine.",
                "Kai: Are you counting something?",
                "Narae Seol: Nope!",
                "Narae Seol: Sera isn't sleeping, you know. She sits up all night drawing that chain and asking herself how you did it.",
                "Kai: If she finds out, I hope she tells me.",
                "Narae Seol: Where did you even get it?",
                "Kai: Off the street, the day the sky broke. Everybody was running, and it was just lying there.",
                "Kai: I guess nobody wanted either of us.",
                "Narae Seol: ...Well. That was stupid of them.",
                "Narae Seol: Kai, look! Those are breach hounds! On a leash! And the men aren't even scared!",
                "Kai: You can't tame an Echo. Everybody knows that. So who taught them how?",
                "Kai: Okay. Something out there scares the monsters. You stay up here.",
                "Narae Seol: Excuse me? I'm your medic! I go where the bleeding is, and you bleed all the time!",
                "Kai: That was once!",
                "Narae Seol: That was Tuesday!");
            Says(Story.EndingId(1),
                "Kai: Come on, then! What are you waiting for?! ...It isn't coming.",
                "Narae Seol: It can barely stand. And it still won't leave those crates.",
                "Kai: You're not hunting. You're guarding.",
                "Kai: Somebody told you to stay... and then they never came back for you.",
                "Kai: Then come with me! You've waited long enough! Nobody's leaving you behind again!",
                "Narae Seol: Kai, there's a mark on this one. A black sun.",
                "Narae Seol: This one too... They all have it! Somebody made these!",
                "Kai: Hey! What are you doing?! Let go!",
                "Narae Seol: Kai, your arm!",
                "Kai: It isn't me! It's the chain! It wants them!",
                "Kai: I said... NO!",
                "Narae Seol: Are you all right?",
                "Kai: I'm fine.",
                "Narae Seol: Fourteen.",
                "Kai: Forget the smugglers, Narae. Somebody left that wolf here to die for a box.",
                "Kai: I want to meet whoever draws that sun.",
                "Kai: It's three in the morning, and it's pouring. Does that thing ever go out?",
                "Sera Vance: Not while I'm here.",
                "Kai: Who is it for?",
                "Sera Vance: Somebody who might be lost.",
                "Sera Vance: Go to bed, Kai. You smell like wet wolf.",
                "Kai: Don't tell anybody.");
            Says(Story.OpeningId(2),
                "Kai: Everyone in Kaelport knows somebody who took the train the day the sky broke and never came home.",
                "Kai: Gunho remembers all of them.",
                "Gunho Pyo: Careful. Step around that one. Please.",
                "Kai: Whoa. What kind of monster bends solid iron like that?",
                "Gunho Pyo: A frightened one. Those are my hands, Kai.",
                "Gunho Pyo: I was a riot officer. They ordered me to shut this gate, and there were still people on the stairs.",
                "Gunho Pyo: So I held it open.",
                "Kai: All by yourself?! For how long?",
                "Gunho Pyo: Until my arms gave out. Eleven people made it through. It wasn't long enough.",
                "Kai: Tell that to the eleven, big guy.",
                "Kai: Gunho... please tell me that ceiling always had eyes.",
                "Gunho Pyo: Hundreds of them. Don't run. Don't even breathe.",
                "Kai: Hold on. We're standing right under them, and they don't even care. What are they looking at?",
                "Kai: They walked right past us! It's like rush hour down here. Every one of them is late for the same job.",
                "Gunho Pyo: Then who do they work for?",
                "Kai: No, no, no. Not now! Why do you always pick the worst possible time?!",
                "Gunho Pyo: Get behind me, Kai! This time I'll hold! I'll hold as long as it takes!",
                "Kai: You already held that gate alone, Gunho! You've been holding it for ten years!",
                "Kai: So move over. Tonight we hold it together!");
            Says(Story.EndingId(2),
                "Hive Knight: None... shall pass. She told me... hold this gate... until I return.",
                "Kai: Look at you! You can't even stand! She's not coming back for you!",
                "Hive Knight: Then I will hold it... a little longer.",
                "Kai: ...You and Gunho would have gotten along.",
                "Kai: The Warlord wanted a crown. The wolf wanted its pack back.",
                "Kai: This one only wanted somebody to say it: you did enough. You can rest now.",
                "Gunho Pyo: Kai. You need to see this. It's the whole city. The market. The harbor.",
                "Kai: Every breach we ever fought.",
                "Gunho Pyo: And this light... this is us.",
                "Kai: All on one line. They weren't accidents. Somebody planned this!",
                "Sera Vance: That lantern's crooked. She always drew it crooked. I used to tease her about it.",
                "Kai: Sera... who did?",
                "Sera Vance: Veyra. I was a kid with nowhere to go, and she opened the door.",
                "Kai: Where is she now?",
                "Sera Vance: They said the Surge took her. I looked for a year.",
                "Sera Vance: In the end I buried an empty box, just so I'd have somewhere to bring flowers.",
                "Kai: But if she drew this...",
                "Sera Vance: Don't. Don't say it out loud. Not until I can.",
                "Kai: Uh, guys? This isn't me! My arm's moving by itself!",
                "Gunho Pyo: It's pointing at the towers. It wants you to go there.",
                "Kai: So now my own arm gives me orders? Fine!",
                "Kai: Whoever drew this map, I'm going to be standing there when they show up!");
            Says(Story.OpeningId(3),
                "Kai: The day after the sky broke, this city started building. Higher every year.",
                "Kai: I used to think that was courage. Then the buildings started moving.",
                "Bureau Officer: Riftwarden Bureau! This street is closed.",
                "Bureau Officer: Rank and registration, hunter, and don't waste my evening.",
                "Kai: Okay, but you might want to sit down for this one.",
                "Bureau Officer: E-rank. No... D. C? It's still climbing! B?! That's impossible!",
                "Kai: Yeah, it does that. Sorry about your scanner. Was it expensive?",
                "Sera Vance: Get your people off this street! Now!",
                "Bureau Officer: On whose authority? The Bureau gives the orders here, Miss Vance!",
                "Sera Vance: On his! Go on, ask to see his papers!",
                "Kai: I could feel it through the whole street. One giant heartbeat.",
                "Kai: What scared me wasn't how big it was. What scared me was that mine kept time with it.");
            Says(Story.EndingId(3),
                "Kai: There you are again. The same black sun. Somebody put that thing inside you, didn't they?",
                "Kai: Then hold still, big guy. I'm taking it out! Surge Hook!",
                "Kai: Ngh... it's cold. Why is it so cold...?",
                "Kai: ...Ow. Did we win?",
                "Sera Vance: You idiot! Your heart stopped! I was counting the seconds, and you were gone!",
                "Kai: Sorry. I'll try to die quieter next time.",
                "Sera Vance: There is no next time! Do you hear me?!",
                "Sera Vance: Wait. ...Kai, there are two.",
                "Kai: Two what?",
                "Sera Vance: Heartbeats. One of them is yours.",
                "Bureau Officer: I saw that. You died on this roof, and then you got back up. What in the world are you?",
                "Kai: You first! That black sun was in the harbor, and now it's here.",
                "Kai: Everyone else screams when they see it. So why aren't you even surprised?!",
                "Bureau Officer: Go home. Both of you. I was never on this roof.",
                "Bureau Officer: Please. My daughter still thinks we're the ones protecting this city.",
                "Sera Vance: He should have arrested us. He had every reason to.",
                "Kai: He wasn't angry, Sera. He was terrified. And not of me.");
            Says(Story.OpeningId(4),
                "Kai: Six guilds came for the Red Spire. For the money, for the glory, for the front page.",
                "Kai: They were so busy fighting each other that nobody asked why it was glowing.",
                "Kai: Shouldn't we help somebody?",
                "Sera Vance: Which side?",
                "Kai: I don't know, the one that's losing?",
                "Sera Vance: Look closer. They're all losing.",
                "Kai: Okay, stop. You haven't yelled at me since the subway.",
                "Kai: I tripped over my own chain this morning and you didn't say one word. What's wrong?",
                "Sera Vance: I'm fine.",
                "Kai: Hey, that's my line. I only say it when it isn't true.",
                "Sera Vance: What if she's up there, Kai? What if she's been alive this whole time?",
                "Sera Vance: Half of me wants to run up those stairs and hug her. The other half brought a sword.",
                "Kai: They waited for us. They let all six guilds walk right in...",
                "Kai: It wanted a crowd! Everybody get away from the tower! Move!",
                "Sera Vance: She used to put a light in the highest window. It meant: come in, there's room for you.",
                "Sera Vance: Kai... that's her light.",
                "Kai: Then let's go knock. And if it's a trap, I'll carry you out myself.",
                "Sera Vance: You'd drop me.",
                "Kai: Only once!");
            Says(Story.EndingId(4),
                "Crimson Warlord: Ha! All of you came running, for one shiny rock! She said you would!",
                "Crimson Warlord: She knows this city's greed better than you do!",
                "Kai: Who's she?! Who sent you?!",
                "Crimson Warlord: You will see, little chain! She is... No. No! I did everything you asked!",
                "Kai: Your war's over, big mouth! You're coming with me!",
                "Veyra: Oh, look at you. You cut your hair. It suits you, Sera.",
                "Sera Vance: Don't. Don't you dare talk like you just came back from the shops!",
                "Sera Vance: I was thirteen! I slept beside that door for a year, so I'd hear you knock!",
                "Veyra: And you kept my lantern lit. All this time.",
                "Sera Vance: So you could find your way home!",
                "Veyra: I know, sweetheart. I could see it.",
                "Sera Vance: You... could see it? From where?",
                "Veyra: From the other side. Every single night, that one little light.",
                "Veyra: I could have come home whenever I liked. I'd just found something better.",
                "Kai: That's enough! You don't get to smile at her like that!",
                "Veyra: And you must be the boy. You've taken such good care of my chain.",
                "Kai: It's my chain! I've bled on every link of it!",
                "Veyra: Have you? Then let's see which of us it remembers.",
                "Kai: I don't care who made you! I'm the one who picked you up! So hold... ON!",
                "Veyra: Wonderful! Five Echoes, and still so stubborn!",
                "Veyra: Bring me two more, little hunter. I'll be waiting where it all began.",
                "Kai: I'm not bringing you anything! I'm coming to drag you home,",
                "Kai: and you're going to look her in the eye and say you're sorry!",
                "Sera Vance: She could see it, Kai. Every single night. And I never once let it go out.");
            Says(Story.OpeningId(5),
                "Kai: Ten years ago this was just a street. Somebody was hanging up laundry.",
                "Kai: Somebody was late for school. That one was me.",
                "Kai: Your staff's humming. Is somebody hurt?",
                "Narae Seol: It's been doing that since the towers. I checked Sera. I checked Gunho. I even checked the cat!",
                "Narae Seol: It only hums when I stand next to you.",
                "Kai: I'm fine.",
                "Narae Seol: Forty-one!",
                "Kai: Forty-one what?",
                "Narae Seol: Times you've told me you're fine! I write them down! And you know how many were true? Two!",
                "Kai: ...You write them down?",
                "Narae Seol: I'm your medic, dummy! I can't fix it if you won't tell me where it hurts!",
                "Narae Seol: Kai, there must be a hundred of them. Why aren't they attacking?",
                "Kai: Maybe they're shy.",
                "Narae Seol: They're kneeling. Kai... they're kneeling to you.",
                "Kai: Don't say it. Please don't say it.",
                "Narae Seol: You leave half your dinner out for that cat, and you think nobody sees.",
                "Narae Seol: No monster does that. That's what I was going to say.",
                "Kai: Narae. If I come out of there and I'm not me anymore...",
                "Narae Seol: Then I'll drag you back by this sleeve and fix you! I fix people, remember?",
                "Narae Seol: So hold still. I'm not letting go.");
            Says(Story.EndingId(5),
                "Rift Sovereign: I remember that chain, child. I was the first to walk through the door it held open.",
                "Kai: Then you saw who opened it. Show me!",
                "Kai: I've carried this thing for ten years. I've got a right to know!",
                "Rift Sovereign: Yes. But you will not thank me.",
                "Veyra: Everyone told me there was nothing behind the sky.",
                "Veyra: I only wanted to look. Just once. Just a little.",
                "Young Sera: Veyra! Come back! Please, come back!",
                "Kai: It was her. She did this to all of us.",
                "Kai: And the thing that held the door open... I've been wearing it since I was nine.",
                "Narae Seol: It's closed! You did it, you really did it! Ten years, Kai! It's over!",
                "Kai: Ow, ow! Ribs! Medic!",
                "Narae Seol: I am the medic!",
                "Narae Seol: I'm sorry, I'm just so happy, I... Kai. Why is it still humming?",
                "Sera Vance: That's not what a door sounds like when it closes. Kai, what did we just do?",
                "Kai: It was never a door. It was a lock.",
                "Kai: Every Echo I took, every rank I climbed, I was so proud of it...",
                "Kai: And all that time I was turning the key for her.");
            Says(Story.OpeningId(6),
                "Kai: All year I wanted to be stronger. I never once asked who needed me to be.",
                "Sera Vance: You're very loud for somebody who's sneaking out.",
                "Kai: Go back inside, Sera. It's freezing.",
                "Sera Vance: You first.",
                "Kai: Then take it! Lock it up! I don't care!",
                "Kai: She needs this chain, and I can't hold it much longer!",
                "Kai: I'm not a hero, Sera! I'm just a kid who picked up the wrong thing in the street!",
                "Sera Vance: This lantern was never mine either. She left it behind, same as she left me.",
                "Sera Vance: But I'm the one who lit it, every night, for ten years. That makes it mine.",
                "Sera Vance: And every time somebody needed saving, you ran toward them.",
                "Sera Vance: That was never the chain, Kai. That was you.",
                "Gunho Pyo: You were going to fight without us. That hurts my feelings.",
                "Narae Seol: Forty-two!",
                "Kai: I didn't even say it!",
                "Narae Seol: You were about to! It's all over your stupid face!",
                "Gunho Pyo: Somebody once told me to move over, and hold it together. So move over, Kai.",
                "Sera Vance: Stay behind me, rookie. And try not to die.",
                "Kai: Not this time! When I was nine, everybody ran right past me.",
                "Kai: I swore that one day I'd be the one who stands in front!",
                "Sera Vance: ...Took you long enough.");
            Says(Story.EndingId(6),
                "Kai: Seven Echoes. Everybody said it couldn't be done. I should have asked who was counting.",
                "Veyra: They all told me nobody can keep an Echo.",
                "Veyra: Do you know what that makes you, little hunter?",
                "Kai: Your worst mistake!",
                "Veyra: My key.",
                "Gunho Pyo: I've got you! Not letting go! Not this time!",
                "Narae Seol: Kai! Don't you dare tell me you're fine!",
                "Sera Vance: We've got you! Everybody, pull!",
                "Kai: Now I get it. You can kill an Echo, but nobody can keep one. They were never things to keep.",
                "Kai: So go on! You carried me far enough! You're free!",
                "Veyra: What are you doing?! I waited ten years for that chain! They'll leave you! They always leave!",
                "Kai: Maybe they will! But you can't lock somebody in and call it home!",
                "Kai: You leave a light on, and you let them choose!",
                "Kai: They stayed... You idiots, you stayed!",
                "Kai: Then come on! One last time, all of us together! TETHER STORM!",
                "Sera Vance: Veyra! Take my hand! I'm angry, and I'm going to be angry for years!",
                "Sera Vance: But there's a bed for you! There's always been a bed! Come home!",
                "Veyra: Oh, Sera. You turned out so much better than me.",
                "Veyra: There are other cities. Other doors. I can't stop now.",
                "Veyra: But leave the light on. Just in case.",
                "Sera Vance: You know, most E-ranks would have run.",
                "Kai: Most. Not all.",
                "Sera Vance: So? How do you feel?",
                "Kai: I'm fine.",
                "Narae Seol: ...Forty-three.",
                "Kai: No. I mean it this time.",
                "Narae Seol: I know. That makes three.");
        }

        [Test]
        public void MigrateTidiesTheSeenList()
        {
            var s = Progression.NewSave();
            s.storySeen = null;
            Progression.Migrate(s);
            Assert.IsNotNull(s.storySeen);
            s.storySeen = new List<string> { "prologue", "", "prologue", null };
            Progression.Migrate(s);
            CollectionAssert.AreEqual(new[] { "prologue" }, s.storySeen);
        }
    }
}
