using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>
    /// Import settings and generated assets for Meshy hunter models (Kai first).
    /// The repo carries scripts and art, not generated Unity assets or .meta files, so this
    /// configures the FBX/texture importers and builds the AnimatorController + URP material
    /// on first editor open and from ProjectSetup.Apply before CI builds.
    /// See plans/2026-12-11-hunter-3d-models.md for the Meshy settings that produced the FBX.
    /// </summary>
    public static class KaiModelSetup
    {
        public const string Dir = "Assets/Resources/Models/Kai";
        public const string FbxPath = Dir + "/kai.fbx";
        public const string ControllerPath = Dir + "/kai-controller.controller";
        public const string MaterialPath = Dir + "/kai-material.mat";

        // Meshy clip name -> Animator state/trigger. Idle is the default state and loops;
        // the rest are one-shots that return to Idle. Death holds its last frame.
        static readonly (string clip, string state, bool loop)[] Clips =
        {
            ("Idle", "Idle", true),
            ("Attack", "Attack", false),
            ("Hit_Reaction", "Hit", false),
            ("Dead", "Death", false),
            ("Running", "Run", true),
            ("Walking", "Walk", true),
        };

        [MenuItem("Ranksurge/Set Up Kai Model")]
        public static void Apply()
        {
            if (!File.Exists(FbxPath)) return;
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            var clips = LoadClips();
            if (clips.Count == 0)
            {
                Debug.LogWarning("Ranksurge: no animation clips found in " + FbxPath + "; Kai will stand in A-pose.");
                return;
            }
            BuildController(clips);
            BuildMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log("Ranksurge: Kai model set up (" + clips.Count + " clips, controller + material generated).");
        }

        public static bool NeedsSetup => File.Exists(FbxPath) && !File.Exists(ControllerPath);

        static Dictionary<string, AnimationClip> LoadClips()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips[clip.name] = clip;
            }
            return clips;
        }

        static void BuildController(Dictionary<string, AnimationClip> clips)
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = controller.layers[0].stateMachine;

            var states = new Dictionary<string, AnimatorState>();
            foreach (var (clipName, stateName, loop) in Clips)
            {
                if (!clips.TryGetValue(clipName, out var clip)) continue;
                var state = sm.AddState(stateName);
                state.motion = clip;
                // Battle timing: snappy attack/hit, weighty death, run/walk at travel pace.
                state.speed = stateName == "Attack" ? 1.15f : stateName == "Hit" ? 1.3f
                    : stateName == "Death" ? 0.9f : stateName == "Run" ? 1.1f : 1f;
                states[stateName] = state;
                if (stateName != "Idle")
                    controller.AddParameter(stateName, AnimatorControllerParameterType.Trigger);
            }
            if (!states.TryGetValue("Idle", out var idle)) return;
            sm.defaultState = idle;

            foreach (var (clipName, stateName, loop) in Clips)
            {
                if (stateName == "Idle" || !states.TryGetValue(stateName, out var state)) continue;
                var enter = sm.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0, stateName);
                enter.hasExitTime = false;
                enter.duration = stateName == "Attack" || stateName == "Hit" ? 0.04f : 0.08f;
                enter.canTransitionToSelf = false;
                if (stateName != "Death")
                {
                    var back = state.AddTransition(idle);
                    back.hasExitTime = true;
                    back.exitTime = loop ? 1f : 0.85f;
                    back.duration = 0.15f;
                }
            }
            EditorUtility.SetDirty(controller);
        }

        static void BuildMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", Load<Texture2D>(Dir + "/kai-base.jpg"));
            mat.SetTexture("_BumpMap", Load<Texture2D>(Dir + "/kai-normal.png"));
            mat.SetTexture("_MetallicGlossMap", Load<Texture2D>(Dir + "/kai-metallic-smoothness.png"));
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(mat);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }

    /// <summary>Humanoid rig, looping idle/run/walk, and texture types for Meshy hunter assets.</summary>
    public sealed class KaiModelImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (assetPath != KaiModelSetup.FbxPath) return;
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
                clip.loopTime = clip.name == "Idle" || clip.name == "Running" || clip.name == "Walking";
                clip.loopPose = clip.loopTime;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(KaiModelSetup.Dir + "/")) return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Repeat;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.EndsWith("kai-normal.png"))
                t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith("kai-metallic-smoothness.png"))
                t.sRGBTexture = false;
        }
    }
}
