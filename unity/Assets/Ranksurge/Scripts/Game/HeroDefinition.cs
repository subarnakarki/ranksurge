using System;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Inspector view of one hunter, generated from Ranksurge.Core.GameData by Ranksurge > Export Hero Definitions.
    /// The rules read GameData so battles stay identical to the TypeScript game; these assets are for browsing
    /// the roster in the editor and for hooking up art.
    /// </summary>
    [CreateAssetMenu(menuName = "Ranksurge/Hero Definition", fileName = "Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string title;
        public string rank;
        public string weapon;
        public string role;
        public Color glow = Color.white;
        [TextArea(2, 5)] public string lore;
        public Sprite portrait;
        public Sprite body;
        public SkillEntry[] skills = Array.Empty<SkillEntry>();

        [Serializable]
        public struct SkillEntry
        {
            public string slot, name, kind, fx;
            public float multiplier;
            public int cooldown;
            [TextArea(1, 3)] public string description;
        }
    }
}
