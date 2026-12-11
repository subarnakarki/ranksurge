using System.IO;
using System.Linq;
using Ranksurge.Core;
using Ranksurge.Game;
using UnityEditor;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    public static class HeroExport
    {
        const string Dir = "Assets/Ranksurge/Heroes";

        [MenuItem("Ranksurge/Export Hero Definitions")]
        public static void Export()
        {
            Directory.CreateDirectory(Dir);
            foreach (var h in GameData.Hunters.Values)
            {
                string path = $"{Dir}/{h.id}.asset";
                var def = AssetDatabase.LoadAssetAtPath<HeroDefinition>(path);
                bool isNew = def == null;
                if (isNew) def = ScriptableObject.CreateInstance<HeroDefinition>();
                def.id = h.id;
                def.displayName = h.name;
                def.title = h.title;
                def.rank = h.RankLabel;
                def.weapon = h.weapon;
                def.role = h.role;
                def.lore = h.lore;
                def.glow = Palette.Hex(h.glow);
                def.skills = h.skills.Select(s => new HeroDefinition.SkillEntry
                {
                    slot = s.slot.ToString(), name = s.name, kind = s.kind.ToString(), fx = s.fx,
                    multiplier = (float)s.mult, cooldown = s.cooldown, description = s.description,
                }).ToArray();
                if (isNew) AssetDatabase.CreateAsset(def, path); else EditorUtility.SetDirty(def);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranksurge: exported {GameData.Hunters.Count} hero definitions to {Dir}");
        }
    }
}
