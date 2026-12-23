using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The effects of every monster's own death, timed to its Dead clip (agent-tools/monster_deaths.py has the motion).
    /// One line per monster, cues separated by |:   frame[-lastFrame] verb colour numbers [@bone]
    /// Frames are the clip's, at 30 fps. Sizes, speeds and distances are in body heights, times in seconds. A cue with a
    /// last frame keeps going, and its first number is then an amount per second.
    ///   spark glow ember smoke debris frost petal   colour count speed size life [spread: under 360 = upwards]
    ///   in      colour count radius size            motes drawn into the body
    ///   arc     colour count length                 lightning leaping off it
    ///   ring / flash   colour size seconds          facing the camera        wave   the same, flat on the ground
    ///   pillar  colour width height seconds         a shaft of light
    ///   dark    alpha seconds                       the world behind it goes dark
    ///   shake   amount        stop                  camera shake; a frozen instant
    /// Colours: c the monster's glow, w white, k dark smoke, d dust, or #hex. Bones: any in the rig, or feet; the body's middle if left out.
    /// agent-tools/build-monster-viewer.js reads this table, so the web viewer plays the same cues.
    /// </summary>
    public static partial class SkillFx
    {
        static readonly Dictionary<string, string> DeathCues = new Dictionary<string, string>
        {
            // ---- bosses: the whole screen joins in ----
            ["boss-goblin"] = "0 dark .5 2.4|2 spark w 24 2.6 .1 .4|2 flash c 1.4 .25|2 shake .4|14 ring c 1.6 .4|16-44 smoke d 34 1 .35 .8 180 @feet|16-44 debris #8a7a60 26 1.6 .07 .6 150 @feet|20-64 spark #ffd24a 90 2.4 .09 .4 @RightHand" +
                "|20-64 ember c 90 .9 .09 .7 @RightHand|24 wave c 1.8 .4 @feet|32 wave c 2.3 .4 @feet|38 wave c 2.8 .4 @feet|43 wave #ffd24a 3.4 .5 @feet|43 smoke d 22 1.2 .6 1.1 180 @feet|43 pillar c .8 3.4 .8 @feet|43 shake .7" +
                "|44-65 ember #ffd24a 260 .6 .12 .9 @feet|44-65 glow c 130 .6 .16 .6|66 stop|66 flash w 3 .3|66 flash c 5 .7|66 ring c 5 .7|66 ring #ffd24a 3.6 .6|66 ring w 2.2 .4|66 spark c 90 6 .17 .9|66 spark #ffd24a 70 4.4 .15 1|66 petal #ff5a3c 70 3.4 .1 1.6|66 petal #ffd24a 90 2.6 .1 1.9|66 shake 1.2",
            ["boss-wolf"] = "0 dark .65 2.4|2 spark #ff7a1e 20 2.4 .1 .4|10-38 ember #ff7a1e 70 .8 .06 1 60|18 ring #cfe3ff 1.4 .7 @Head|23 ring #cfe3ff 1.9 .7 @Head|28 ring #cfe3ff 2.5 .7 @Head|18 shake .4|18-34 glow #cfe3ff 40 .6 .07 1 60 @Head" +
                "|39 wave #ff7a1e 2.4 .5 @feet|39 smoke d 14 .9 .5 .9 180 @feet|39 debris #6b5a4a 18 1.8 .08 .8 140 @feet|39 shake .6|39-66 ember #ff7a1e 260 .8 .13 .9 @Hips|39-66 glow #ffb347 130 .4 .18 .5 @Hips|44-66 smoke k 24 .4 .35 .9 @Hips" +
                "|66 stop|66 flash w 2.6 .4 @Head|66 flash #ff7a1e 4 .7 @Head|66 ring #ffb347 3.6 .6 @Head|66 ring w 2.2 .4 @Head|66 ember #ff7a1e 130 3 .13 1.7 @Head|66 spark #ffe0a0 60 5 .14 .7 @Head|66 shake 1",
            ["boss-ant"] = "0 dark .45 2.3|3 ring c 1.6 .5 @Head|6 ring c 2.2 .5 @Head|20 shake .6|20 wave d 2 .4 @feet|20 debris #4c5b3a 18 1.8 .08 .7 150 @feet|20 smoke d 10 .7 .4 .8 180 @feet" +
                "|26 flash c .9 .3 @Tail2|26 spark c 14 2 .08 .4 @Tail2|37 flash c 1.3 .3 @Tail2|37 spark c 24 2.6 .1 .4 @Tail2|37 shake .4|48 flash c 1.8 .35 @Tail2|48 spark c 36 3 .1 .5 @Tail2|48 shake .5" +
                "|26-64 smoke #6f9a1c 14 .5 .25 .8 @Tail2|48-65 in c 130 1.2 .1|56-65 arc c 26 .9|58-65 shake .05" +
                "|66 stop|66 flash w 3.4 .35|66 flash c 5.5 .7|66 ring c 5 .6|66 ring w 3.2 .4|66 wave c 5 .7 @feet|66 glow c 90 2.6 .22 1|66 spark c 80 6 .16 .7|66 debris #22402a 60 4 .16 1.4|66 smoke #6f9a1c 26 1.4 .8 1.5|66 shake 1.2|68-88 glow c 50 .5 .08 .9 90",
            ["boss-golem"] = "0 dark .55 2.4|4 spark #8fdcff 22 2.4 .1 .4|4 flash #5cc8ff 1.4 .25|4 shake .4|8-44 arc #5cc8ff 24 .9|14-44 spark #ffb060 70 2 .09 .5|18-40 smoke k 18 .5 .3 1 60|18 ring #5cc8ff 1.6 .4|24 flash #5cc8ff 1.8 .3|32 flash #5cc8ff 2.2 .3|32 ring #5cc8ff 2.4 .4" +
                "|40 stop|40 shake 1|40 wave d 3.4 .5 @feet|40 wave #5cc8ff 2.6 .5 @feet|40 debris #8d8780 50 2.6 .12 1 150 @feet|40 smoke d 26 1 .6 1.2 180 @feet|44-65 in #5cc8ff 220 1.5 .1|46-65 arc #5cc8ff 30 1.1|50-65 shake .05|52 ring #5cc8ff 2.6 .5|59 ring #5cc8ff 3.4 .5" +
                "|66 stop|66 flash w 2.6 .3|66 flash #5cc8ff 5.5 .8|66 ring w 3 .4|66 ring #5cc8ff 5.5 .7|66 wave #5cc8ff 5 .8 @feet|66 pillar #5cc8ff 1.1 4 1 @feet|66 spark #8fdcff 90 5.5 .16 .8|66 debris #5a7f96 50 3.4 .15 1.4|66 smoke k 16 .7 .6 1.5 90|66 shake 1.2|69-88 smoke w 16 .5 .3 1.1 50",
            ["boss-orc"] = "0 dark .55 2.4|3 spark w 22 3 .1 .4|3 flash #ff5533 1.4 .25|3 shake .5|14 spark w 26 3 .1 .4|14 flash #ff5533 1.6 .25|14 shake .5|26 wave c 2.4 .5 @feet|26 debris #6b4a3a 20 1.8 .08 .8 150 @feet" +
                "|28 ring c 2.2 .5 @Head|33 ring c 3 .5 @Head|38 ring c 3.8 .5 @Head|43 ring c 4.6 .5 @Head|28 shake .5|33 shake .3|38 shake .3|43 shake .3|26-50 ember c 200 2.2 .1 .9 60 @feet|30 pillar c 1.1 3.4 1 @feet|28-48 smoke k 16 1 .5 .9 70 @feet" +
                "|58 stop|58 flash w 1.6 .3|58 wave c 4 .7 @feet|58 shake .8|58 smoke d 18 .8 .5 1.2 180 @feet|62-88 ember c 90 .7 .08 1.4 70|67 ring c 3.4 .7|67 flash c 3 .7|67 spark c 50 3.6 .12 .7|67 ember c 80 2.2 .1 1.6|67 shake .5",
            ["boss-demon"] = "0 dark .7 2.4|6-52 in c 120 1.5 .1|10 ring c 1.8 .5|12-60 arc c 18 1|20 pillar c .6 3.4 1.3 @feet|20-52 smoke #3a1050 20 .5 .5 .9|30 ring c 2.4 .5|30 shake .4|40 ring c 3 .5|40 shake .4|50 ring c 3.6 .5|50 shake .5" +
                "|50-65 in w 160 1.8 .08|50-65 in c 240 2.2 .13|58-65 shake .06|66 stop|66 flash w 3 .3|66 flash c 6 .8|66 ring w 3.4 .4|66 ring c 6 .7|66 wave c 5 .8 @feet|66 spark c 90 6.5 .16 .8|66 glow c 70 2.4 .2 1.2|66 debris #4a1a6a 40 3.6 .13 1.3|66 shake 1.2",
            ["boss-drake"] = "0 dark .8 2.5|11 wave d 2.8 .5 @feet|11 smoke d 18 1.2 .6 1 180 @feet|11 shake .5|25 wave d 3.2 .5 @feet|25 smoke d 16 1.2 .6 1 180 @feet|25 shake .4|30 ring #ffd9a0 1.6 .6 @Head|35 ring #ffd9a0 2.4 .6 @Head" +
                "|28 flash #ffb14a 1.6 .5|28-66 in #ffb14a 200 1.9 .1|34-66 in #8b5cf6 140 2.3 .13|36-66 arc #ffb14a 14 1.2|40 ring #ffb14a 2.2 .6|40 shake .5|46 ring #8b5cf6 3 .6|46 shake .5|52 ring #ffb14a 3.8 .6|52 shake .6|40-66 debris #2d2745 30 1.4 .08 .7" +
                "|58-66 shake .07|67 stop|67 flash w 4 .35|67 flash #ffb14a 7 .9|67 ring w 4 .45|67 ring #ffb14a 7 .8|67 ring #8b5cf6 5 1|67 wave #ffb14a 6 .8 @feet|67 pillar #ffb14a 1 4.5 .9 @feet|67 spark #ffe0a0 110 7 .18 .9|67 ember #ffb14a 120 3 .13 1.8|67 glow #8b5cf6 60 2.4 .22 1.2|67 shake 1.2",
            // ---- regulars: one idea each, so a full wave stays readable ----
            ["goblin"] = "2 spark w 12 2.4 .1 .35|4-24 smoke d 18 .6 .22 .6 180 @feet|48 smoke d 8 .6 .35 .7 180 @feet|48 debris #8a7a60 8 1.2 .06 .6 140 @feet|60 smoke d 10 .7 .35 .8 180 @feet|60 ring c 1.2 .4",
            ["wolf"] = "2 spark #ff7a1e 14 2.6 .1 .4|8-56 ember #ff7a1e 60 .8 .06 .8|32 smoke d 10 .8 .4 .8 180 @feet|32 debris #6b5a4a 8 1.4 .06 .6 140 @feet|42-58 smoke d 24 .6 .3 .7 180 @feet|60 ember #ff7a1e 24 1.2 .08 1.1",
            ["stallskulk"] = "4 glow c 14 1 .12 .7|10-56 smoke c 12 .4 .28 1 90|28 flash c 1 .4|40 smoke d 8 .5 .35 .8 180 @feet|58 glow c 22 1.2 .12 .9|58 smoke c 12 .5 .5 1.3 160 @feet",
            ["lurker"] = "4 frost c 12 1.8 .08 .6|22 frost c 22 2 .08 .8 140 @feet|22 wave c 1.6 .5 @feet|37 frost c 16 1.7 .07 .7 140 @feet|37 wave c 1.3 .5 @feet|51 frost c 9 1.2 .06 .6 140 @feet|51 wave c 1 .5 @feet|58-80 glow c 14 .3 .05 1 60",
            ["strongbox"] = "4 spark w 10 2.2 .1 .35|36 petal #ffd24a 40 2.4 .08 1.1 130|36 wave d 1.9 .4 @feet|36 smoke d 12 .8 .4 .9 180 @feet|36 shake .35|36 flash #ffd24a 1.3 .4|43 petal #ffd24a 12 1.6 .07 .9 130|51 petal #ffd24a 9 1.4 .07 .8 130|59 petal #ffd24a 6 1.2 .06 .8 130",
            ["dockfang"] = "2 spark #ff7a1e 12 2.4 .1 .4|4-38 ember #ff7a1e 90 1 .07 .7|30 ring #ff7a1e 1.3 .4|56 smoke d 12 .8 .4 .8 180 @feet|56 debris #6b5a4a 8 1.3 .06 .6 140 @feet|56 ember #ff7a1e 22 1.4 .08 1",
            ["golem"] = "6-42 debris #8d8780 26 1 .07 .7|6-42 smoke d 12 .4 .3 .8 180|44 shake .35|44 debris #8d8780 18 2 .1 .9 150 @feet|44 smoke d 12 .8 .5 1 180 @feet|60 shake .5|60 wave d 2.4 .5 @feet|60 debris #8d8780 32 2.4 .12 1.1 150 @feet|60 smoke d 18 1 .6 1.3 180 @feet|60 glow c 12 .8 .1 .9",
            ["orc"] = "4 flash #ff5533 1.4 .25|4 spark w 20 3.2 .11 .4|4 shake .25|38 shake .4|38 wave d 2 .4 @feet|38 smoke d 14 .9 .5 1 180 @feet|38 debris #6b4a3a 14 1.8 .08 .8 150 @feet|53 smoke d 7 .6 .35 .7 180 @feet|56 ember c 18 1 .08 1.1 90",
            ["demon"] = "4-46 arc c 9 .7|4-46 in c 50 .9 .07|18 ring c 1.4 .4|38 ring c 1.8 .4|50 smoke k 8 .6 .4 .8 180 @feet|64 flash c 1.6 .4|64 spark c 22 2.8 .1 .5|64 smoke #3a1050 12 .7 .45 1.1 180 @feet|64 shake .25",
            ["wraith"] = "4-60 glow c 50 .5 .07 1 70|12 ring c 1.3 .5|20-66 smoke #26324a 18 .6 .4 1 70|34-66 in c 70 1 .08|66 flash c 1.8 .5|66 ring c 1.8 .5|66 glow c 30 1.4 .12 1.1",
            ["drake"] = "9 smoke d 8 .8 .4 .8 180 @feet|14-50 ember c 200 .7 .11 .8|14-50 glow #ffd9a0 60 .3 .13 .4|50 shake .6|50 flash c 2.6 .4|50 wave c 3 .5 @feet|50 debris #5a4a44 26 2.6 .1 1 150 @feet|50 ember c 50 2.6 .1 1.2 170|50 smoke k 12 .9 .55 1.2 180 @feet",
            ["rivetling"] = "2-64 arc c 12 .7|4 spark #ffe0a0 14 2.4 .08 .4|9 flash c 1 .2|12 spark #ffe0a0 14 2.4 .08 .4|18-40 spark #ffe0a0 80 2.6 .08 .4|40 flash c 1.4 .3|40-62 smoke k 16 .5 .28 .9 70|62 smoke d 8 .6 .35 .7 180 @feet|62 spark c 18 2.4 .09 .5|70 arc c 4 .6|78 arc c 3 .5|78 smoke k 6 .4 .35 1.1 60",
            ["orrery"] = "2-52 glow c 34 .5 .06 .9|2 ring c 1.7 .8|14 ring c 1.5 .9|28 ring c 1.3 1|52 wave c 1.8 .5 @feet|52 smoke d 9 .6 .4 .8 180 @feet|56-72 petal c 14 .5 .06 1.1|70 flash c 1.8 .7|70 ring w 1.3 .6",
            ["serpent"] = "4 glow c 14 1.6 .1 .6|8-40 frost #7dd3fc 40 1.4 .06 .6|18 frost #7dd3fc 14 1.8 .08 .7|28 frost #7dd3fc 14 1.8 .08 .7|62 wave #7dd3fc 2 .5 @feet|62 frost #7dd3fc 26 2 .08 .9 140 @feet|62 smoke c 12 .5 .45 1.2 170 @feet|62 shake .2",
            ["anchorback"] = "4 spark w 12 2.4 .1 .4|46 shake .5|46 wave c 2.4 .5 @feet|46 frost c 28 2.2 .09 .9 150 @feet|46 debris #5b6b7a 14 1.8 .09 .8 150 @feet|46 smoke d 12 .8 .5 1 180 @feet|54 frost c 10 1.3 .07 .7 150 @feet|54 shake .2",
            ["broodling"] = "2-18 arc c 14 .6|8 flash c 1.2 .3|18 ring c 1.5 .4|32 smoke d 9 .6 .4 .8 180 @feet|40-70 arc c 4 .4|58 glow c 18 1.2 .09 .8|58 smoke d 7 .5 .35 .8 180 @feet",
            ["hive-soldier"] = "3 glow c 12 1.6 .1 .6|32 smoke d 10 .8 .4 .8 180 @feet|32 debris #4c5b3a 10 1.4 .06 .6 150 @feet|32 glow c 18 1.6 .11 .8|34-76 smoke c 9 .3 .22 .9 70|76 glow c 12 .8 .1 .9",
            ["emberwing"] = "14 smoke d 9 1 .4 .7 180 @feet|18-50 ember #ff7a3a 160 .8 .09 .7|18-50 arc c 8 .6|50 shake .4|50 flash #ff7a3a 2 .35|50 wave c 2.2 .5 @feet|50 debris #6b4a3a 14 2 .08 .8 150 @feet|50 ember #ff7a3a 30 2.2 .09 1 170|50 smoke k 9 .8 .45 1 180 @feet",
            ["shardling"] = "4-34 in c 110 1.1 .08|16-34 arc c 14 .7|34 shake .45|34 flash w 1.6 .25|34 flash c 2.8 .5|34 ring c 2.8 .5|34 debris c 40 3.2 .11 1.1|34 spark c 30 4 .11 .5|40-66 glow c 40 .4 .07 1|56 frost c 16 1.2 .07 .8 150 @feet",
            ["breachmaw"] = "8 glow c 14 1.4 .1 .7 90 @Head|22 glow c 20 1.8 .11 .8 90 @Head|36 ring c 1.7 .5 @Head|36 glow c 34 2.4 .13 1 80 @Head|36-60 glow c 50 1 .1 .8 @Head|36-60 smoke c 14 .6 .35 1|62 smoke c 16 .7 .5 1.3 170 @feet|62 debris #5b5a66 12 1.4 .08 .8 150 @feet|62 shake .25",
            ["whelp"] = "4-58 petal #ffd9a0 12 .3 .05 1.3|36 smoke d 8 .4 .35 .9 180 @feet|60 ember c 18 .7 .07 1.4 90|60 ring c 1.2 .7|66-88 glow #ffd9a0 24 .5 .06 1.3 50",
        };

        /// <summary>A monster with no line of its own (or none yet) still goes out with something.</summary>
        const string PlainDeath = "2 spark w 12 2.4 .1 .4|60 smoke d 10 .7 .4 .8 180 @feet|60 ember c 24 1.2 .08 1.1";

        public static bool HasDeathCues(string key) => DeathCues.ContainsKey(key);

        class Cue
        {
            public float From, To, Owed;
            public string Verb;
            public Color Color;
            public float[] N;
            public Transform At;
            public bool Feet, Done;
            public float Num(int i, float or = 0) => i < N.Length ? N[i] : or;
        }

        static Color CueColor(string s, Color glow) =>
            s == "c" ? glow : s == "w" ? Color.white : s == "k" ? new Color(0.09f, 0.08f, 0.1f, 0.65f) : s == "d" ? new Color(0.42f, 0.38f, 0.33f, 0.55f) : Palette.Hex(s);

        static List<Cue> ReadCues(string line, MonsterModel3D m, Color glow)
        {
            var list = new List<Cue>();
            foreach (var part in line.Split('|'))
            {
                var w = part.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
                var cue = new Cue();
                if (w[w.Count - 1][0] == '@')
                {
                    string bone = w[w.Count - 1].Substring(1);
                    if (bone == "feet") cue.Feet = true; else cue.At = m.Find(bone);
                    w.RemoveAt(w.Count - 1);
                }
                var f = w[0].Split('-');
                cue.From = Number(f[0]);
                cue.To = Number(f[f.Length - 1]);
                cue.Verb = w[1];
                bool plain = cue.Verb == "shake" || cue.Verb == "stop" || cue.Verb == "dark";
                cue.Color = plain ? Color.white : CueColor(w[2], glow);
                cue.N = w.Skip(plain ? 2 : 3).Select(Number).ToArray();
                list.Add(cue);
            }
            return list;
        }

        static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>Plays a monster's death effects alongside its Dead clip. h is the unit's height.</summary>
        public static IEnumerator Death(MonsterModel3D m, Color glow, float h)
        {
            var cues = ReadCues(DeathCues.TryGetValue(m.Key, out var line) ? line : PlainDeath, m, glow);
            float frame = 0, rate = 30f * MonsterModels.DeathSpeed(m.Key);
            while (cues.Any(c => !c.Done))
            {
                if (!m.Root || !m.Root.gameObject.activeInHierarchy) yield break;       // the battle was left
                foreach (var c in cues)
                {
                    if (c.Done || frame < c.From) continue;
                    var at = c.Feet ? m.Root.position : c.At ? c.At.position : m.Core;
                    if (c.To <= c.From) { c.Done = true; Fire(c, at, (int)c.Num(0), h); continue; }
                    if (frame > c.To) { c.Done = true; continue; }
                    if (c.Verb == "shake") { Fx.Rumble(c.Num(0) * Time.deltaTime * 30f); continue; }
                    c.Owed += c.Num(0) * Time.deltaTime;
                    int n = (int)c.Owed;
                    c.Owed -= n;
                    if (n > 0) Fire(c, at, n, h);
                }
                yield return null;
                frame += Time.deltaTime * rate;
            }
        }

        static void Fire(Cue c, Vector3 at, int n, float h)
        {
            switch (c.Verb)
            {
                case "in":
                    for (int i = 0; i < n; i++)
                    {
                        float a = Random.Range(0f, 360f), r = c.Num(1) * h * Random.Range(0.6f, 1f);
                        var from = at + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0) * r;
                        Fx.Burst(Fx.Kind.Ember, from, c.Color, 1, r / 0.42f, c.Num(2) * h, 0.4f, a + 180, 0, 0, 0.1f);
                    }
                    break;
                case "arc":
                    for (int i = 0; i < n; i++)
                    {
                        var to = at + (Vector3)(Random.insideUnitCircle.normalized * c.Num(1) * h * Random.Range(0.6f, 1.1f));
                        App.I.StartCoroutine(Fx.Bolt(at, to, c.Color, 0.05f * h, 0.16f, 8, 0.09f * h));
                    }
                    break;
                case "ring": Fx.Flash(Art.RingTex, at, c.Color, c.Num(0) * h * 0.12f, c.Num(0) * h, c.Num(1), 0, 2.6f); break;
                case "flash": Fx.Flash(Art.GlowTex, at, c.Color, c.Num(0) * h * 0.4f, c.Num(0) * h, c.Num(1), 0, 3f); break;
                case "wave":
                    Fx.Flash(Art.RingTex, at + Vector3.up * 0.04f, c.Color, c.Num(0) * h * 0.12f, c.Num(0) * h, c.Num(1), 0, 2.4f).transform.rotation = Quaternion.Euler(80, 0, 0);
                    break;
                case "pillar": App.I.StartCoroutine(Pillar(at, c.Color, c.Num(0) * h, c.Num(1) * h, c.Num(2))); break;
                case "dark": App.I.StartCoroutine(Darken(at, c.Num(0), c.Num(1), h)); break;
                case "shake": Fx.Rumble(c.Num(0)); break;
                case "stop":
                    Sfx.Play(Sfx.Boom, 0.8f, 0.75f);
                    App.I.StartCoroutine(Fx.HitStop(Fx.HitStopMax));
                    break;
                default:
                    var kind = (Fx.Kind)System.Enum.Parse(typeof(Fx.Kind), c.Verb, true);
                    Fx.Burst(kind, at, c.Color, n, c.Num(1) * h, c.Num(2) * h, c.Num(3), 90, c.Num(4, 360), 0.12f * h, 0.5f, kind == Fx.Kind.Debris ? 300 : 0);
                    break;
            }
        }

        static IEnumerator Pillar(Vector3 at, Color c, float width, float height, float seconds)
        {
            var light = Fx.Line(Art.BeamTex, c, width, 2, 2.6f);
            var core = Fx.Line(Art.BeamTex, Color.white, width * 0.3f, 2, 3f);
            yield return Tween.Value(seconds, k =>
            {
                if (!light || !core) return;
                float up = Mathf.Min(1, k * 4), a = 1 - k;
                foreach (var l in new[] { light, core })
                {
                    l.SetPosition(0, at);
                    l.SetPosition(1, at + Vector3.up * height * up);
                }
                light.startColor = c.WithA(a); light.endColor = c.WithA(0);
                core.startColor = Color.white.WithA(a); core.endColor = Color.white.WithA(0);
            }, Ease.OutQuad);
            if (light) Object.Destroy(light.gameObject);
            if (core) Object.Destroy(core.gameObject);
        }

        /// <summary>Night falls behind the dying boss: a soft black disc past its body, so the body and its light stand out.</summary>
        static IEnumerator Darken(Vector3 at, float alpha, float hold, float h)
        {
            var look = App.I.Cam.transform.forward;
            var sr = Fx.GlowSprite(Art.SoftDotTex, at + look * h * 1.2f, Color.black.WithA(0), h * 9f, 0, 1f, Fx.OrderBack);
            sr.transform.rotation = App.I.Cam.transform.rotation;
            var mat = new Material(Art.SpriteFx);
            if (mat.HasProperty("_Rim")) mat.SetColor("_Rim", Color.clear);
            sr.sharedMaterial = mat;
            yield return Tween.Value(0.3f, k => { if (sr) sr.color = Color.black.WithA(alpha * k); });
            yield return new WaitForSeconds(Mathf.Max(0, hold - 0.3f));
            yield return Tween.Value(0.6f, k => { if (sr) sr.color = Color.black.WithA(alpha * (1 - k)); });
            if (sr) Object.Destroy(sr.gameObject);
            Object.Destroy(mat);
        }
    }
}
