using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The four of the team in a row, pinned at the top of the hunter list and of every hunter's page
    /// (plans/2026-12-30-one-hunter-page.md).
    /// </summary>
    public static class TeamStrip
    {
        const float Gap = 14, Inset = 32;

        /// <param name="on">The hunter being looked at, or null.</param>
        /// <param name="lit">A slot waiting for somebody, or -1.</param>
        /// <param name="ask">True while the page asks who makes room: all four light up.</param>
        /// <param name="note">A line under the name, or null for none.</param>
        public static void Draw(Transform parent, PlayerSave s, float y, float h, string on, int lit, bool ask, Action<int> tap, Func<string, (string text, Color tone)> note = null)
        {
            float w = (1080 - 2 * Inset - Gap * (Progression.TeamSize - 1)) / Progression.TeamSize, words = note != null ? 98 : 52;
            for (int i = 0; i < Progression.TeamSize; i++)
            {
                int slot = i;
                var key = s.team[i];
                bool empty = string.IsNullOrEmpty(key);
                var cell = Rift.Panel(parent, Rift.Ink.WithA(0.9f), "team" + i);
                cell.rectTransform.At(0, 1, Inset + i * (w + Gap), -y, w, h);
                cell.Tappable(() => tap(slot));
                if (empty)
                {
                    Rift.Head(cell.transform, "+", 96, Rift.Text, TextAnchor.MiddleCenter).rectTransform.Fill(0, 44, 0, 0);
                    Rift.Words(cell.transform, "Add", 36, Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Strip(false, 4, 48, 6);
                }
                else
                {
                    Rift.Portrait(cell.transform, key, w, h - words);
                    var type = Icons.TypeBadgeFor(cell.transform, key);
                    if (type) type.rectTransform.At(0, 1, 8, -8, 50, 50);
                    Rift.Words(cell.transform, $"{Rift.First(key)}, {Progression.LevelOf(s, key)}", 38, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, words - 50, 48, 6);
                    if (note != null)
                    {
                        var (text, tone) = note(key);
                        Rift.Words(cell.transform, text, Rift.Small, tone, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 4, 44, 6);
                    }
                }
                if (ask || lit == i) Rift.Outline(cell.transform, Rift.Ask);
                else if (!empty && key == on) Rift.Outline(cell.transform, Rift.Text);
            }
        }

        /// <summary>Puts a hunter in a slot, or empties it with "". Returns how to take it back, or null when the rules refused.</summary>
        public static Action Put(PlayerSave s, string key, int slot)
        {
            var was = s.team.ToList();
            var now = s.team.ToList();
            if (key == "" && now.Count(k => !string.IsNullOrEmpty(k)) == 1) { Chrome.Toast("Keep at least one hunter"); return null; }
            now[slot] = key;
            if (!Chrome.Try(() => Progression.SetTeam(s, now))) return null;
            Sfx.Play(Sfx.Shield, 0.5f, 1.3f);
            return () => Progression.SetTeam(s, was);
        }

        /// <summary>"Gunho is in for Bram".</summary>
        public static string InFor(string key, string was) => string.IsNullOrEmpty(was) ? $"{Rift.First(key)} is in" : $"{Rift.First(key)} is in for {Rift.First(was)}";
    }
}
