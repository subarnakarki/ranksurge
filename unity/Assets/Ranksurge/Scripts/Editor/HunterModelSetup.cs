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
    /// Import settings and generated assets for every Meshy hunter model (see <see cref="HunterModels"/>).
    /// The repo carries scripts and art, not generated Unity assets or .meta files, so this
    /// configures the FBX/texture importers and builds each hunter's AnimatorController + URP
    /// material on first editor open and from ProjectSetup.Apply before CI builds.
    /// See plans/2026-12-11-hunter-3d-models.md for the Meshy settings that produced the FBX files.
    /// </summary>
    public static class HunterModelSetup
    {
        public const string Root = "Assets/Resources/Models";

        public static string Dir(string id) => Root + "/" + HunterModels.Folder(id);
        public static string FbxPath(string id) => Dir(id) + "/" + id + ".fbx";
        static string ControllerPath(string id) => Dir(id) + "/" + id + "-controller.controller";
        static string MaterialPath(string id) => Dir(id) + "/" + id + "-material.mat";

        // Clip name in the FBX -> Animator state/trigger. Idle is the default state and loops;
        // the rest are one-shots that return to Idle. Death holds its last frame.
        static readonly (string clip, string state, bool loop)[] KaiClips =
        {
            ("Idle", "Idle", true),
            ("Attack", "Attack", false),
            ("Hit_Reaction", "Hit", false),
            ("Dead", "Death", false),
            ("Running", "Run", true),
            ("Walking", "Walk", true),
        };

        // Everyone else: one Meshy library clip per skill slot, matched to the move.
        static readonly (string clip, string state, bool loop)[] SkillClips =
        {
            ("Idle", "Idle", true),
            ("Basic", "Basic", false),
            ("Skill", "Skill", false),
            ("Ultimate", "Ultimate", false),
            ("Hit_Reaction", "Hit", false),
            ("Dead", "Death", false),
        };

        public static readonly HashSet<string> LoopClips = new HashSet<string> { "Idle", "Running", "Walking" };

        [MenuItem("Ranksurge/Set Up Hunter Models")]
        public static void Apply()
        {
            int done = 0;
            foreach (var id in HunterModels.Ids)
                if (ApplyOne(id)) done++;
            AssetDatabase.SaveAssets();
            if (done > 0) Debug.Log("Ranksurge: " + done + " hunter models set up (controllers + materials generated).");
        }

        public static bool NeedsSetup =>
            HunterModels.Ids.Any(id => File.Exists(FbxPath(id)) && !File.Exists(ControllerPath(id)));

        static bool ApplyOne(string id)
        {
            string fbx = FbxPath(id);
            if (!File.Exists(fbx)) return false;
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var clips = LoadClips(fbx);
            if (clips.Count == 0)
            {
                Debug.LogWarning("Ranksurge: no animation clips found in " + fbx + "; " + id + " will stand in A-pose.");
                return false;
            }
            BuildController(id, clips);
            BuildMaterial(id);
            return true;
        }

        /// <summary>Take names can arrive as "Armature|Basic"; keep the part after the last bar.</summary>
        public static string CleanName(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        static Dictionary<string, AnimationClip> LoadClips(string fbx)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips[CleanName(clip.name)] = clip;
            }
            return clips;
        }

        static void BuildController(string id, Dictionary<string, AnimationClip> clips)
        {
            string path = ControllerPath(id);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = controller.layers[0].stateMachine;
            bool perSkill = HunterModels.HasSkillClips(id);
            var table = perSkill ? SkillClips : KaiClips;

            var states = new Dictionary<string, AnimatorState>();
            foreach (var (clipName, stateName, loop) in table)
            {
                if (!clips.TryGetValue(clipName, out var clip)) continue;
                var state = sm.AddState(stateName);
                state.motion = clip;
                if (TrySlot(stateName, out var slot) && perSkill)
                {
                    // Long clips speed up a little and skip their wind-up so the hit lands on time.
                    state.speed = HunterModels.Speed(id, slot);
                    state.cycleOffset = HunterModels.StartOffset(id, slot);
                }
                else
                {
                    // Battle timing: snappy attack/hit, weighty death, run/walk at travel pace.
                    state.speed = stateName == "Attack" ? 1.15f : stateName == "Hit" ? 1.3f
                        : stateName == "Death" ? 0.9f : stateName == "Run" ? 1.1f : 1f;
                }
                states[stateName] = state;
                if (stateName != "Idle")
                    controller.AddParameter(stateName, AnimatorControllerParameterType.Trigger);
            }
            if (!states.TryGetValue("Idle", out var idle)) return;
            sm.defaultState = idle;

            foreach (var (clipName, stateName, loop) in table)
            {
                if (stateName == "Idle" || !states.TryGetValue(stateName, out var state)) continue;
                bool strike = stateName == "Hit" || stateName == "Attack" || TrySlot(stateName, out _);
                var enter = sm.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0, stateName);
                enter.hasExitTime = false;
                enter.duration = strike ? 0.04f : 0.08f;
                enter.canTransitionToSelf = false;
                if (stateName != "Death")
                {
                    var back = state.AddTransition(idle);
                    back.hasExitTime = true;
                    back.exitTime = loop ? 1f
                        : perSkill && TrySlot(stateName, out var s) ? HunterModels.ExitTime(id, s) : 0.85f;
                    back.duration = 0.15f;
                }
            }
            EditorUtility.SetDirty(controller);
        }

        static bool TrySlot(string state, out SkillSlot slot)
        {
            slot = state == "Basic" ? SkillSlot.Basic : state == "Skill" ? SkillSlot.Skill : SkillSlot.Ultimate;
            return state == "Basic" || state == "Skill" || state == "Ultimate";
        }

        static void BuildMaterial(string id)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            string path = MaterialPath(id);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            string dir = Dir(id) + "/" + id;
            mat.shader = shader;
            mat.SetTexture("_BaseMap", Load<Texture2D>(dir + "-base.jpg"));
            mat.SetTexture("_BumpMap", Load<Texture2D>(dir + "-normal.png"));
            mat.SetTexture("_MetallicGlossMap", Load<Texture2D>(dir + "-metallic-smoothness.png"));
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(mat);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        /// <summary>The hunter id whose model or textures live at this asset path, or null.</summary>
        public static string HunterAt(string assetPath)
        {
            if (!assetPath.StartsWith(Root + "/")) return null;
            foreach (var id in HunterModels.Ids)
                if (assetPath.StartsWith(Dir(id) + "/" + id)) return id;
            return null;
        }
    }

    /// <summary>Humanoid rig, looping idle/run/walk, and texture types for Meshy hunter assets.</summary>
    public sealed class HunterModelImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            string id = HunterModelSetup.HunterAt(assetPath);
            if (id == null || assetPath != HunterModelSetup.FbxPath(id)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = HunterModelSetup.CleanName(clip.name);
                clip.loopTime = HunterModelSetup.LoopClips.Contains(clip.name);
                clip.loopPose = clip.loopTime;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            string id = HunterModelSetup.HunterAt(assetPath);
            if (id == null) return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Repeat;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.EndsWith(id + "-normal.png"))
                t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith(id + "-metallic-smoothness.png"))
                t.sRGBTexture = false;
        }
    }
}
