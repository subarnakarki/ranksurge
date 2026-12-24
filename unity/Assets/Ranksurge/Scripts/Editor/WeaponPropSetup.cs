using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ranksurge.Game;
using UnityEditor;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>
    /// Import settings and generated assets for the standalone Meshy weapon props
    /// (plans/2026-12-15-weapon-props.md). Like the hunter models, the repo carries scripts
    /// and art, not generated Unity assets: each prop's source FBX and base texture live in
    /// Assets/Ranksurge/Models/Weapons, and this builds a material and a prefab per
    /// prop at Resources/Models/Weapons, which Hunter3D loads by name. Meshy weapon exports
    /// carry only a base-colour texture (their materials read metallic 0, roughness 0.8), so
    /// the material takes the map plus a fixed highlight. It uses the hunters' own shader, so a weapon shares its
    /// owner's light, haze, hit flash and dissolve.
    /// </summary>
    public static class WeaponPropSetup
    {
        public const string SourceDir = "Assets/Ranksurge/Models/Weapons";
        public const string PrefabDir = "Assets/Resources/Models/Weapons";

        /// <summary>Every prop to set up: the hunters' and the bosses' (MonsterModels.Props).</summary>
        public static IEnumerable<string> AllProps => HunterModels.WeaponProps.Concat(MonsterModels.PropNames).Distinct();

        public static string SourceFbx(string name) => SourceDir + "/" + name + ".fbx";
        public static string PrefabPath(string name) => PrefabDir + "/" + name + ".prefab";
        static string MaterialPath(string name) => PrefabDir + "/" + name + "-material.mat";
        static string BaseMapPath(string name) => SourceDir + "/" + name + "-base.jpg";

        /// <summary>The weapon prop whose FBX or texture lives at this asset path, or null.</summary>
        public static string PropAt(string assetPath)
        {
            if (!assetPath.StartsWith(SourceDir + "/")) return null;
            foreach (var n in AllProps)
                if (assetPath.StartsWith(SourceDir + "/" + n)) return n;
            return null;
        }

        /// <summary>The fighters' shader, so a weapon is lit, flashes and dissolves with its owner.</summary>
        public const string PropShader = "Ranksurge/Hunter";

        public static bool NeedsSetup =>
            AllProps.Any(n => File.Exists(SourceFbx(n)) && (!File.Exists(PrefabPath(n)) || !UsesPropShader(n)));

        /// <summary>False for a material made before the props moved to the fighters' shader.</summary>
        static bool UsesPropShader(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(name));
            return mat != null && mat.shader != null && mat.shader.name == PropShader;
        }

        [MenuItem("Ranksurge/Set Up Weapon Props")]
        public static void Apply()
        {
            int done = 0;
            foreach (var name in AllProps)
                if (ApplyOne(name)) done++;
            if (done > 0) Debug.Log("Ranksurge: " + done + " weapon props set up (prefabs + materials generated).");
        }

        static bool ApplyOne(string name)
        {
            string fbx = SourceFbx(name);
            if (!File.Exists(fbx)) return false;
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (asset == null) return false;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = name;
            var mat = BuildMaterial(name);
            if (mat != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mat;
            PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath(name));
            Object.DestroyImmediate(inst);
            return true;
        }

        static Material BuildMaterial(string name)
        {
            var shader = Shader.Find(PropShader);
            if (shader == null) return null;
            string path = MaterialPath(name);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseMapPath(name)));
            // The shading is baked into the Meshy map; a soft highlight keeps the steel reading as steel.
            mat.SetFloat("_Gloss", 0.22f);
            // Kai's rank blades and chain link carry their gold in the base map (runes, guard, chain
            // wrap), and under a flat light the S dagger read as a plain dark blade
            // (plans/2026-12-15-kai-battle-weapon.md). The gold texels glow; the near-black ones stay dark.
            mat.SetColor("_Glow", name.StartsWith("kai-blade-") || name == "kai-chain-link"
                ? new Color(1.0f, 0.78f, 0.34f) * 1.15f : Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }

    /// <summary>Weapon props are rigid meshes: no animation, no imported materials, game textures.</summary>
    public sealed class WeaponPropImporter : AssetPostprocessor
    {
        /// <summary>Raised whenever these settings change, so a cached Library re-imports. 1: textures at 1024, ASTC 6x6.</summary>
        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (WeaponPropSetup.PropAt(assetPath) == null || !assetPath.EndsWith(".fbx")) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;
        }

        void OnPreprocessTexture()
        {
            if (WeaponPropSetup.PropAt(assetPath) == null) return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Repeat;
            // A hand weapon covers little of the screen. 1024 on every platform, so captures show what the phone shows.
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            ArtImporter.AndroidTexture(t, 1024, TextureImporterFormat.ASTC_6x6);
        }
    }
}
