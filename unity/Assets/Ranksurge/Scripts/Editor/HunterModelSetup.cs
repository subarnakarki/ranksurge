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
    /// The repo carries scripts, art and .meta files, not the assets generated here, so this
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
            Directory.CreateDirectory(Root);
            File.WriteAllText(StampPath, ControllerVersion.ToString());
        }

        /// <summary>Bump when the generated controllers change shape (parameters, states, speeds),
        /// so an editor that already has controllers rebuilds them on open.</summary>
        public const int ControllerVersion = 3;
        static string StampPath => Root + "/.controllers-version";

        static bool StampCurrent =>
            File.Exists(StampPath) && File.ReadAllText(StampPath).Trim() == ControllerVersion.ToString();

        static bool AnyModel =>
            HunterModels.Ids.Any(id => HunterModels.Folder(id) != null && File.Exists(FbxPath(id)))
            || HunterModels.RigModels.Any(m => File.Exists(RigFbx(m)));

        public static bool NeedsSetup =>
            HunterModels.Ids.Any(id => HunterModels.Folder(id) != null && File.Exists(FbxPath(id)) && !File.Exists(ControllerPath(id)))
            || HunterModels.RigModels.Any(m => File.Exists(RigFbx(m)) && !File.Exists(RigPrefab(m)))
            || (AnyModel && !StampCurrent);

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
            AddIdleParameters(controller);
            var sm = controller.layers[0].stateMachine;
            var rig = HunterModels.RigOf(model);

            var idle = sm.AddState("Idle");
            idle.motion = clips["Idle"];
            idle.speedParameter = IdleSpeed;
            idle.speedParameterActive = true;
            sm.defaultState = idle;

            // Every idle the model has is a state of its own. HunterIdle moves each hunter between
            // them at random moments with a short blend; the variants don't loop, so each one also
            // has its own way back to Idle and can never freeze on its last frame.
            foreach (var name in rig.Idles)
            {
                if (!clips.TryGetValue(name, out var clip)) continue;
                var v = sm.AddState(name);
                v.motion = clip;
                v.speedParameter = IdleSpeed;
                v.speedParameterActive = true;
                var back = v.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.3f;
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
                // A new hit restarts the hit reaction; everything else plays through.
                enter.canTransitionToSelf = state == "Hit";
                // Start partway in through the entering transition: Unity ignores a state's cycle
                // offset when the clip doesn't loop, and attacks never loop.
                enter.offset = cycleOffset;
                if (!returns) return;
                // Back to Idle at a random point (IdlePhase), so a team hit by one sweep doesn't
                // settle back in step. A slightly longer blend hides the step home.
                ReturnToIdle(st, idle, exitTime, 0.3f);
            }

            foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                OneShot(HunterModels.State(slot), HunterModels.SlotClip(model, slot), HunterModels.Speed(model, slot),
                    HunterModels.StartOffset(model, slot), HunterModels.ExitTime(model, slot), true, true);
            // Hit reaction at full speed so it reads (2026-12-14 playtest: barely visible at 1.3x).
            OneShot("Hit", "HitReaction", HitSpeed, 0f, 0.8f, true, true);
            // Death plays faster so the hunter is down before the dissolve (UnitView.Die waits for it).
            OneShot("Death", "Dead", DeathSpeed, 0f, 1f, false, false);
            OneShot("Run", "Running", 1.1f, 0f, 1f, false, true);
            OneShot("Walk", "Walking", 1f, 0f, 1f, false, true);
            OneShot("Victory", "Victory", 1f, 0f, 0.95f, false, true);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>Clips that keep their steps out of the pose: the battle moves the unit for these.</summary>
        public static readonly HashSet<string> RootMotionClips = new HashSet<string> { "Running", "Walking", "HitReaction", "Hit_Reaction" };

        /// <summary>
        /// Root settings for every hunter clip, rig and older models alike (2026-12-14 clip audit,
        /// plans/2026-12-14-animation-polish.md):
        /// - The body's turn goes to root motion, which is never applied (applyRootMotion is off and
        ///   HunterRootLock swallows it), so no clip can spin a hunter round or leave them facing
        ///   away. Pip's Sword Judgment, Eira's Blizzard and Toma's hammer swing keep their clips locked.
        /// - Up-and-down motion stays in the pose (jumps, slams, falls).
        /// - Steps stay in the pose too (root XZ baked), so feet plant where they land instead of
        ///   sliding; only Running, Walking and the hit reaction leave theirs out, because the battle
        ///   moves the unit for those.
        /// </summary>
        public static void RootSettings(ModelImporterClipAnimation clip)
        {
            clip.lockRootRotation = false;
            clip.keepOriginalOrientation = false;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.heightFromFeet = false;
            clip.lockRootPositionXZ = !RootMotionClips.Contains(clip.name);
            clip.keepOriginalPositionXZ = false;
        }

        /// <summary>Idle speed (random per hunter) and the point of Idle a one-shot returns to.</summary>
        public const string IdleSpeed = "IdleSpeed", IdlePhase = "IdlePhase";
        /// <summary>How many evenly spread points of Idle a one-shot can return to.</summary>
        public const int IdlePhases = 4;
        public const float HitSpeed = 1f, DeathSpeed = 1.6f;

        static void AddIdleParameters(AnimatorController controller)
        {
            controller.AddParameter(IdleSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(IdlePhase, AnimatorControllerParameterType.Int);
            // Idles play at normal speed until HunterIdle gives each hunter its own.
            var ps = controller.parameters;
            foreach (var p in ps) if (p.name == IdleSpeed) p.defaultFloat = 1f;
            controller.parameters = ps;
        }

        /// <summary>One exit to Idle per phase; HunterIdle picks the phase at random, so each return lands somewhere else in the loop.</summary>
        static void ReturnToIdle(AnimatorState from, AnimatorState idle, float exitTime, float duration)
        {
            for (int p = 0; p < IdlePhases; p++)
            {
                var back = from.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = exitTime;
                back.duration = duration;
                back.offset = p / (float)IdlePhases + 0.07f;
                back.AddCondition(AnimatorConditionMode.Equals, p, IdlePhase);
            }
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
            // Only some hunters have a painted face yet, so a missing one is not an error.
            rig.faceMap = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "-face.png");
            rig.controller = controller;
            if (HunterModels.TryModeledWeapon(model, out var weapon)) rig.weaponTip = TipOnBone(inst, weapon);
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

        /// <summary>
        /// A mesh weapon's registered tip in its bone's own space. The tip is a share of the height in the bind pose, so
        /// it goes through the mesh's bind matrix; the pose the file stands in is a different one (Sera's trail used to
        /// start half her height away from her sword).
        /// </summary>
        static Vector3 TipOnBone(GameObject inst, HunterModels.ModeledWeapon weapon)
        {
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int At(string name) => System.Array.FindIndex(smr.bones, b => b != null && b.name == name);
                int bone = At(weapon.Bone), hips = At("mixamorig:Hips"), head = At("mixamorig:Head");
                if (bone < 0 || hips < 0 || head < 0) continue;
                var bind = smr.sharedMesh.bindposes;
                // Some files stand along Y and some along Z: up is the axis from the hips to the head.
                Vector3 spine = bind[head].inverse.GetColumn(3) - bind[hips].inverse.GetColumn(3);
                bool y = Mathf.Abs(spine.y) > Mathf.Abs(spine.z);
                float floor = float.MaxValue, top = float.MinValue;
                foreach (var v in smr.sharedMesh.vertices)
                {
                    floor = Mathf.Min(floor, y ? v.y : v.z);
                    top = Mathf.Max(top, y ? v.y : v.z);
                }
                var t = weapon.Tip * (top - floor);
                return bind[bone].MultiplyPoint3x4(y ? new Vector3(t.x, t.y + floor, t.z) : new Vector3(t.x, -t.z, t.y + floor));
            }
            return Vector3.zero;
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
            AddIdleParameters(controller);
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
                    state.speed = stateName == "Attack" ? 1.15f : stateName == "Hit" ? HitSpeed
                        : stateName == "Death" ? DeathSpeed : stateName == "Run" ? 1.1f : 1f;
                }
                if (stateName == "Idle") { state.speedParameter = IdleSpeed; state.speedParameterActive = true; }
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
                enter.canTransitionToSelf = stateName == "Hit";
                // Skip the wind-up through the entering transition (a state's cycle offset does nothing on a clip that doesn't loop).
                if (perSkill && TrySlot(stateName, out var sl)) enter.offset = HunterModels.StartOffset(id, sl);
                if (stateName != "Death")
                    ReturnToIdle(state, idle, loop ? 1f
                        : perSkill && TrySlot(stateName, out var s) ? HunterModels.ExitTime(id, s) : 0.8f, 0.3f);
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
        /// <summary>
        /// Raised whenever the import settings below change, so Unity re-imports the hunter models
        /// even from a cached Library. 2: root turn and attack steps kept out (2026-12-14 polish pass).
        /// 3: painted face textures clamp at their edges. 4: base maps ASTC 8x8, metallic and normal maps at 512
        /// (plans/2026-12-23-battle-feel-and-size-build.md).
        /// </summary>
        public override uint GetVersion() => 4;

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
                // The older models' Skill and Ultimate takes spin (Rin, Haru, Sera, Doha) and have no
                // other take to swap in, so their turn is locked out of the pose like the rig models'.
                HunterModelSetup.RootSettings(clip);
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
                HunterModelSetup.RootSettings(clip);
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
                ShipSize(rt, rigModel);
                if (assetPath.EndsWith(rigModel + "-normal.png")) rt.textureType = TextureImporterType.NormalMap;
                else if (assetPath.EndsWith(rigModel + "-metallic-smoothness.png")) rt.sRGBTexture = false;
                else if (assetPath.EndsWith(rigModel + "-face.png")) rt.wrapMode = TextureWrapMode.Clamp;
                return;
            }
            string id = HunterModelSetup.HunterAt(assetPath);
            if (id == null) return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Repeat;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            ShipSize(t, id);
            if (assetPath.EndsWith(id + "-normal.png"))
                t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith(id + "-metallic-smoothness.png"))
                t.sRGBTexture = false;
        }

        /// <summary>
        /// Base and face maps keep their full 2048 in lighter 8x8 blocks (6x6 at 2048 would make the app larger,
        /// not smaller). Metallic and normal maps are nearly flat, so they ship at 512 on every platform, which
        /// lets captures show the same detail as the phone.
        /// </summary>
        void ShipSize(TextureImporter t, string model)
        {
            if (assetPath.EndsWith(model + "-normal.png") || assetPath.EndsWith(model + "-metallic-smoothness.png")) t.maxTextureSize = 512;
            else ArtImporter.AndroidTexture(t, 2048, TextureImporterFormat.ASTC_8x8);
        }
    }
}
