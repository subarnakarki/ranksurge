using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ranksurge.Core;
using Ranksurge.Game;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>
    /// Import settings and generated assets for the Meshy monster/boss models (see
    /// <see cref="MonsterModels"/>), the creature counterpart of <see cref="HunterModelSetup"/>:
    /// configures the FBX/texture importers and builds each model's AnimatorController +
    /// prefab at Resources/Models/Monsters/{key}. Two deliberate differences from hunters:
    /// the rigs import as Generic (five of the creatures are on Meshy's generic skeleton,
    /// which no humanoid avatar mapping would fit, and every model plays its own clips
    /// anyway), and there is no per-model timing table — every monster uses the standard
    /// clip set at speed 1, because battle timing never reads monster clip lengths.
    /// </summary>
    public static class MonsterModelSetup
    {
        public const string Root = "Assets/Resources/Models";
        public const string ModelRoot = "Assets/Ranksurge/Models/Monsters";
        public const string PrefabDir = Root + "/Monsters";

        public static string Dir(string key) => ModelRoot + "/" + key;
        public static string Fbx(string key) => Dir(key) + "/" + key + ".fbx";
        static string Controller(string key) => Dir(key) + "/" + key + "-controller.controller";
        public static string Prefab(string key) => PrefabDir + "/" + key + ".prefab";

        [MenuItem("Ranksurge/Set Up Monster Models")]
        public static void Apply()
        {
            int done = 0;
            foreach (var key in MonsterModels.Keys)
                if (ApplyOne(key)) done++;
            AssetDatabase.SaveAssets();
            if (done > 0) Debug.Log("Ranksurge: " + done + " monster models set up (controllers + prefabs generated).");
        }

        public static bool NeedsSetup =>
            MonsterModels.Keys.Any(k => File.Exists(Fbx(k)) && !File.Exists(Prefab(k)));

        /// <summary>The monster model whose assets live at this path, or null.</summary>
        public static string ModelAt(string assetPath)
        {
            if (!assetPath.StartsWith(ModelRoot + "/")) return null;
            foreach (var k in MonsterModels.Keys)
                if (assetPath.StartsWith(Dir(k) + "/" + k)) return k;
            return null;
        }

        static bool ApplyOne(string key)
        {
            string fbx = Fbx(key);
            if (!File.Exists(fbx)) return false;
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var clips = LoadClips(fbx);
            if (!clips.ContainsKey("Idle"))
            {
                Debug.LogWarning("Ranksurge: no Idle clip in " + fbx + "; " + key + " is skipped.");
                return false;
            }
            var controller = BuildController(key, clips);
            BuildPrefab(key, controller);
            return true;
        }

        static Dictionary<string, AnimationClip> LoadClips(string fbx)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips[HunterModelSetup.CleanName(clip.name)] = clip;
            }
            return clips;
        }

        // The controller mirrors the hunters' rig controller (idle rotation through
        // IdlePhase, one-shots back to Idle) so HunterIdle drives monsters unchanged.
        static AnimatorController BuildController(string key, Dictionary<string, AnimationClip> clips)
        {
            string path = Controller(key);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AddIdleParameters(controller);
            var sm = controller.layers[0].stateMachine;

            var idle = sm.AddState("Idle");
            idle.motion = clips["Idle"];
            idle.speedParameter = HunterModelSetup.IdleSpeed;
            idle.speedParameterActive = true;
            sm.defaultState = idle;

            foreach (var name in MonsterModels.IdlesFor(key))
            {
                if (!clips.TryGetValue(name, out var clip)) continue;
                var v = sm.AddState(name);
                v.motion = clip;
                v.speedParameter = HunterModelSetup.IdleSpeed;
                v.speedParameterActive = true;
                var back = v.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.3f;
            }

            void OneShot(string state, string clipName, float speed, bool returns, float contact = -1f)
            {
                if (clipName == null || !clips.TryGetValue(clipName, out var clip)) return;
                var st = sm.AddState(state);
                st.motion = clip;
                st.speed = speed;
                controller.AddParameter(state, AnimatorControllerParameterType.Trigger);
                var enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0, state);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = state == "Hit";
                if (!returns) return;
                ReturnToIdle(st, idle, state == "Hit" ? 0.8f : contact >= 0 ? MonsterModels.ExitTime(contact, clip.length) : 0.95f, 0.3f);
            }

            foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                OneShot(HunterModels.State(slot), MonsterModels.SlotClip(key, slot), 1f, true, MonsterModels.ImpactDelay(key, slot));
            OneShot("Hit", "HitReaction", HunterModelSetup.HitSpeed, true);
            OneShot("Death", "Dead", MonsterModels.DeathSpeed(key), false);
            OneShot("Run", "Running", 1.1f, true);
            OneShot("Walk", "Walking", 1f, true);
            OneShot("Victory", "Victory", 1f, true);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void AddIdleParameters(AnimatorController controller)
        {
            controller.AddParameter(HunterModelSetup.IdleSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(HunterModelSetup.IdlePhase, AnimatorControllerParameterType.Int);
            var ps = controller.parameters;
            foreach (var p in ps) if (p.name == HunterModelSetup.IdleSpeed) p.defaultFloat = 1f;
            controller.parameters = ps;
        }

        static void ReturnToIdle(AnimatorState from, AnimatorState idle, float exitTime, float duration)
        {
            for (int p = 0; p < HunterModelSetup.IdlePhases; p++)
            {
                var back = from.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = exitTime;
                back.duration = duration;
                back.offset = p / (float)HunterModelSetup.IdlePhases + 0.07f;
                back.AddCondition(AnimatorConditionMode.Equals, p, HunterModelSetup.IdlePhase);
            }
        }

        static void BuildPrefab(string key, RuntimeAnimatorController controller)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(key));
            if (asset == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = key;
            var rig = inst.AddComponent<MonsterRig>();
            string dir = Dir(key) + "/" + key;
            rig.model = key;
            rig.baseMap = Load<Texture2D>(dir + "-base.jpg");
            rig.normalMap = Load<Texture2D>(dir + "-normal.png");
            rig.metallicSmoothness = Load<Texture2D>(dir + "-metallic-smoothness.png");
            rig.controller = controller;
            var animator = inst.GetComponent<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
            }
            Directory.CreateDirectory(PrefabDir);
            PrefabUtility.SaveAsPrefabAsset(inst, Prefab(key));
            Object.DestroyImmediate(inst);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }

    /// <summary>Generic rig, looping idle/run/walk, and texture types for Meshy monster assets.</summary>
    public sealed class MonsterModelImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            string key = MonsterModelSetup.ModelAt(assetPath);
            if (key == null || assetPath != MonsterModelSetup.Fbx(key)) return;
            var importer = (ModelImporter)assetImporter;
            // Generic, not Human: the drake/wraith/boss-ant skeletons are Meshy's generic
            // rig, and each monster plays only its own clips, so no avatar mapping is needed.
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.isReadable = false;

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = HunterModelSetup.CleanName(clip.name);
                clip.loopTime = HunterModelSetup.RigLoopClips.Contains(clip.name);
                clip.loopPose = clip.loopTime;
                HunterModelSetup.RootSettings(clip);
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            string key = MonsterModelSetup.ModelAt(assetPath);
            if (key == null) return;
            var rt = (TextureImporter)assetImporter;
            rt.mipmapEnabled = true;
            rt.wrapMode = TextureWrapMode.Repeat;
            // 1024 on every platform, so captures show what the phone shows.
            bool detail = assetPath.EndsWith(key + "-normal.png") || assetPath.EndsWith(key + "-metallic-smoothness.png");
            rt.maxTextureSize = detail ? 512 : 1024;
            rt.textureCompression = TextureImporterCompression.CompressedHQ;
            if (!detail) ArtImporter.AndroidTexture(rt, 1024, TextureImporterFormat.ASTC_6x6);
            if (assetPath.EndsWith(key + "-normal.png")) rt.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith(key + "-metallic-smoothness.png")) rt.sRGBTexture = false;
        }
    }
}
