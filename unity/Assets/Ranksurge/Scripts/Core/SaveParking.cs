using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>Things on a save this version of the game doesn't know. Kept as they are and given back once it does.</summary>
    [Serializable]
    public sealed class ParkedContent
    {
        public List<HunterProgress> hunters = new List<HunterProgress>();
        public List<EchoProgress> echoes = new List<EchoProgress>();
        public List<string> skins = new List<string>();
        public List<GearItem> gear = new List<GearItem>();
    }

    /// <summary>
    /// Keeps unknown hunters, Echoes, skins and gear instead of deleting them, applies renamed ids, and frees gear worn
    /// by a unit the save no longer has. See plans/2026-12-23-save-safety-review.md, finding 12.
    /// When an id is renamed in the game data, add old id to new id here in the same change.
    /// </summary>
    public static class SaveParking
    {
        /// <summary>"kind:old id" to new id. Kinds: hunter, monster, skin, relic, set, duo (some kinds share ids).</summary>
        public static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>();

        /// <summary>The id a released id goes by today.</summary>
        public static string Now(string kind, string id) => id != null && Renamed.TryGetValue(kind + ":" + id, out var next) ? next : id;

        static string NowKey(string key) => key != null && key.StartsWith("echo:") ? "echo:" + Now("monster", key.Substring(5)) : Now("hunter", key);
        static string NowSkin(string id) => Now("skin", id);

        static bool KnownHunter(string id) => id != "kai" && GameData.Hunters.ContainsKey(id ?? "");
        static bool KnownEcho(string id) => GameData.Monsters.ContainsKey(id ?? "");
        static bool KnownGear(GearItem g) =>
            (string.IsNullOrEmpty(g.relic) || Relics.Get(g.relic) != null) &&
            (string.IsNullOrEmpty(g.set) || GearSets.Get(g.set) != null) &&
            (string.IsNullOrEmpty(g.duo) || Resonance.Get(g.duo) != null);

        /// <summary>Runs before Migrate tidies the lists, so nothing unknown is thrown away.</summary>
        public static void Sort(PlayerSave s)
        {
            var p = s.parked = s.parked ?? new ParkedContent();
            p.hunters = p.hunters ?? new List<HunterProgress>();
            p.echoes = p.echoes ?? new List<EchoProgress>();
            p.skins = p.skins ?? new List<string>();
            p.gear = p.gear ?? new List<GearItem>();
            s.hunters = (s.hunters ?? new List<HunterProgress>()).Where(h => h != null && !string.IsNullOrEmpty(h.id)).ToList();
            s.echoes = (s.echoes ?? new List<EchoProgress>()).Where(e => e != null && !string.IsNullOrEmpty(e.id)).ToList();
            s.skins = (s.skins ?? new List<string>()).Where(x => !string.IsNullOrEmpty(x)).ToList();
            s.inventory = (s.inventory ?? new List<GearItem>()).Where(g => g != null).ToList();

            foreach (var h in s.hunters.Concat(p.hunters)) { h.id = Now("hunter", h.id); h.look = NowSkin(h.look); }
            foreach (var e in s.echoes.Concat(p.echoes)) e.id = Now("monster", e.id);
            foreach (var g in s.inventory.Concat(p.gear))
            {
                g.relic = Now("relic", g.relic); g.set = Now("set", g.set); g.duo = Now("duo", g.duo);
                g.equippedBy = NowKey(g.equippedBy);
            }
            s.skins = s.skins.Select(NowSkin).ToList();
            p.skins = p.skins.Select(NowSkin).ToList();
            if (s.kai != null) s.kai.look = NowSkin(s.kai.look);
            if (s.team != null) s.team = s.team.Select(NowKey).ToList();

            Swap(s.hunters, p.hunters, h => KnownHunter(h.id), h => h.id == "kai", (a, b) => a.id == b.id);
            Swap(s.echoes, p.echoes, e => KnownEcho(e.id), null, (a, b) => a.id == b.id);
            Swap(s.skins, p.skins, x => Skins.Get(x) != null, null, (a, b) => a == b);
            var returning = p.gear.Where(KnownGear).ToList();
            Swap(s.inventory, p.gear, KnownGear, null, (a, b) => a.id == b.id);
            // Its owner may wear something else in that slot by now: what comes back goes to the stash.
            foreach (var g in returning)
                if (g.Equipped && s.inventory.Any(o => o != g && o.equippedBy == g.equippedBy && o.slot == g.slot)) g.equippedBy = "";
        }

        /// <summary>Takes gear off units the save doesn't have, so it can be worn or salvaged again.</summary>
        public static void FreeGear(PlayerSave s)
        {
            foreach (var g in s.inventory) if (g.Equipped && !Progression.Owns(s, g.equippedBy)) g.equippedBy = "";
        }

        static void Swap<T>(List<T> live, List<T> parked, Func<T, bool> known, Func<T, bool> drop, Func<T, T, bool> same)
        {
            var back = parked.Where(known).ToList();
            foreach (var x in live.Where(x => !known(x)).ToList())
            {
                live.Remove(x);
                if ((drop == null || !drop(x)) && !parked.Any(y => same(x, y))) parked.Add(x);
            }
            foreach (var x in back)
            {
                parked.Remove(x);
                if (!live.Any(y => same(x, y))) live.Add(x);
            }
        }
    }
}
