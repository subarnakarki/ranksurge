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
    ///
    /// Rig models (the finished Meshy batch, plans/2026-12-13-meshy-batch-1-import.md) live in
    /// Assets/Ranksurge/Models/Hunters/{model}/ with the full clip library. For each one this builds
    /// an Animator controller (idle rotation, one-shot attacks that blend back to Idle, hit, death,
    /// run, walk, victory) and a prefab at Resources/Models/Hunters/{model} that the game loads.
    /// </summary>
    public static class HunterModelSetup
    {
        public const string Root = "Assets/Resources/Models";
        public const string RigRoot = "Assets/Ranksurge/Models/Hunters";
        public const string RigPrefabDir = Root + "/Hunters";

        public static string RigDir(string model) => RigRoot + "/" + model;
        public static string RigFbx(string model) => RigDir(model) + "/" + model + ".fbx";
        static string RigController(string model) => RigDir(model) + "/" + model + "-controller.controller";
        public static string RigPrefab(string model) => RigPrefabDir + "/" + model + ".prefab";

        /// <summary>Clips that loop in a rig model. Everything else, attacks above all, plays once.</summary>
        public static readonly HashSet<string> RigLoopClips = new HashSet<string> { "Idle", "Running", "Walking" };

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
                if (HunterModels.Folder(id) != null && ApplyOne(id)) done++;
            foreach (var model in HunterModels.RigModels)
                if (ApplyRig(model)) done++;
            AssetDatabase.SaveAssets();
            if (done > 0) Debug.Log("Ranksurge: " + done + " hunter models set up (controllers + materials generated).");
        }

        public static bool NeedsSetup =>
            HunterModels.Ids.Any(id => HunterModels.Folder(id) != null && File.Exists(FbxPath(id)) && !File.Exists(ControllerPath(id)))
            || HunterModels.RigModels.Any(m => File.Exists(RigFbx(m)) && !File.Exists(RigPrefab(m)));

        // ---------- Rig models ----------

        static bool ApplyRig(string model)
        {
            string fbx = RigFbx(model);
            if (!File.Exists(fbx)) return false;
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var clips = LoadClips(fbx);
            if (!clips.ContainsKey("Idle"))
            {
                Debug.LogWarning("Ranksurge: no Idle clip in " + fbx + "; " + model + " is skipped.");
                return false;
            }
            var controller = BuildRigController(model, clips);
            BuildRigPrefab(model, controller);
            return true;
        }

        static AnimatorController BuildRigController(string model, Dictionary<string, AnimationClip> clips)
        {
            string path = RigController(model);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = "IdleSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter("IdleVariant", AnimatorControllerParameterType.Int);
            var sm = controller.layers[0].stateMachine;
            var rig = HunterModels.RigOf(model);

            var idle = sm.AddState("Idle");
            idle.motion = clips["Idle"];
            idle.speedParameter = "IdleSpeed";
            idle.speedParameterActive = true;
            sm.defaultState = idle;

            // Idle rotation: at the end of an Idle loop, play the chosen variant once and come back.
            for (int i = 0; i < rig.Idles.Length; i++)
            {
                if (!clips.TryGetValue(rig.Idles[i], out var clip)) continue;
                var v = sm.AddState(rig.Idles[i]);
                v.motion = clip;
                var go = idle.AddTransition(v);
                go.hasExitTime = true;
                go.exitTime = 0.95f;
                go.duration = 0.25f;
                go.AddCondition(AnimatorConditionMode.Equals, i + 1, "IdleVariant");
                var back = v.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.92f;
                back.duration = 0.25f;
            }

            // One-shots: each fires from any state on its trigger, plays once, and blends back to Idle.
            void OneShot(string state, string clipName, float speed, float cycleOffset, float exitTime, bool strike, bool returns)
            {
                if (clipName == null || !clips.TryGetValue(clipName, out var clip)) return;
                var st = sm.AddState(state);
                st.motion = clip;
                st.speed = speed;
                controller.AddParameter(state, AnimatorControllerParameterType.Trigger);
                var enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0, state);
                enter.hasExitTime = false;
                enter.duration = strike ? 0.05f : 0.1f;
                enter.canTransitionToSelf = false;
                // Start partway in through the entering transition: Unity ignores a state's cycle
                // offset when the clip doesn't loop, and attacks never loop.
                enter.offset = cycleOffset;
                if (!returns) return;
                var back = st.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = exitTime;
                back.duration = 0.2f;
            }

            foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                OneShot(HunterModels.State(slot), HunterModels.SlotClip(model, slot), HunterModels.Speed(model, slot),
                    HunterModels.StartOffset(model, slot), HunterModels.ExitTime(model, slot), true, true);
            OneShot("Hit", "HitReaction", 1.3f, 0f, 0.85f, true, true);
            OneShot("Death", "Dead", 0.9f, 0f, 1f, false, false);
            OneShot("Run", "Running", 1.1f, 0f, 1f, false, true);
            OneShot("Walk", "Walking", 1f, 0f, 1f, false, true);
            OneShot("Victory", "Victory", 1f, 0f, 0.95f, false, true);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void BuildRigPrefab(string model, RuntimeAnimatorController controller)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(RigFbx(model));
            if (asset == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = model;
            var rig = inst.AddComponent<HunterRig>();
            string dir = RigDir(model) + "/" + model;
            rig.model = model;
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
            Directory.CreateDirectory(RigPrefabDir);
            PrefabUtility.SaveAsPrefabAsset(inst, RigPrefab(model));
            Object.DestroyImmediate(inst);
        }

        /// <summary>The rig model whose FBX or textures live at this asset path, or null.</summary>
        public static string RigModelAt(string assetPath)
        {
            if (!assetPath.StartsWith(RigRoot + "/")) return null;
            foreach (var m in HunterModels.RigModels)
                if (assetPath.StartsWith(RigDir(m) + "/" + m)) return m;
            return null;
        }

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
                // Skip the wind-up through the entering transition (a state's cycle offset does nothing on a clip that doesn't loop).
                if (perSkill && TrySlot(stateName, out var sl)) enter.offset = HunterModels.StartOffset(id, sl);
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
                if (HunterModels.Folder(id) != null && assetPath.StartsWith(Dir(id) + "/" + id)) return id;
            return null;
        }
    }

    /// <summary>Humanoid rig, looping idle/run/walk, and texture types for Meshy hunter assets.</summary>
    public sealed class HunterModelImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            string model = HunterModelSetup.RigModelAt(assetPath);
            if (model != null && assetPath == HunterModelSetup.RigFbx(model)) { RigModel(); return; }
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

        void RigModel()
        {
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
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
                // Only Idle, Running and Walking loop. Attacks, skills and ultimates play once.
                clip.loopTime = HunterModelSetup.RigLoopClips.Contains(clip.name);
                clip.loopPose = clip.loopTime;
                // The root's turn goes to root motion, which the game never applies (applyRootMotion
                // is off), so no clip can spin the hunter round or leave them facing away: every
                // attack ends facing the enemy. Up-and-down motion stays in the pose (jumps, slams);
                // forward steps stay in place.
                clip.lockRootRotation = false;
                clip.keepOriginalOrientation = false;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.heightFromFeet = false;
                clip.lockRootPositionXZ = false;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            string rigModel = HunterModelSetup.RigModelAt(assetPath);
            if (rigModel != null)
            {
                var rt = (TextureImporter)assetImporter;
                rt.mipmapEnabled = true;
                rt.wrapMode = TextureWrapMode.Repeat;
                rt.maxTextureSize = 2048;
                rt.textureCompression = TextureImporterCompression.CompressedHQ;
                if (assetPath.EndsWith(rigModel + "-normal.png")) rt.textureType = TextureImporterType.NormalMap;
                else if (assetPath.EndsWith(rigModel + "-metallic-smoothness.png")) rt.sRGBTexture = false;
                return;
            }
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
