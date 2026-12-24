using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Real 3D hunters for the arena, generated in Meshy from the approved character sheets,
    /// auto-rigged on a Mixamo humanoid skeleton. The finished Meshy batch (2026-12-13) are rig
    /// models with the full clip library, their held weapon, hair and cloth sway and a neutral
    /// light; Kai swaps between six rank models as his license rank rises. The rest are the older
    /// three-clip models. Each plays a Basic, Skill or Ultimate clip chosen to match the move; see
    /// <see cref="HunterModels"/> and plans/2026-12-13-meshy-batch-1-import.md. Hunters without a
    /// model fight as their painted sprite cards (UnitView falls back when Has is false).
    ///
    /// Equipment plan: every hunter exposes named attachment sockets (see <see cref="Sockets"/>)
    /// - weaponR/weaponL at the hands, head, chest, back, wristL/wristR, hipL/hipR - as plain
    /// Transforms parented to the rig's bones, so they follow every animation. Weapons and gear
    /// are separate meshes parented to a socket, never fused into the body, so an equipped item
    /// can be swapped in battles by clearing the socket and attaching the new piece, at any
    /// character scale, without re-rendering the character.
    ///
    /// The AnimatorController and URP material are generated on first editor open / before CI
    /// builds by Ranksurge.EditorTools.HunterModelSetup (the repo carries scripts and art, not
    /// generated assets). At runtime the model is lit with the arena shader and base texture so
    /// hit flash, rim light and dissolve match the monsters.
    /// </summary>
    public sealed partial class Hunter3D
    {
        /// <summary>Model height as a share of the unit height (1 = same as a monster).</summary>
        public const float BodyScale = 1.0f;

        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        /// <summary>Named attachment sockets for weapons and gear, animated by the rig.</summary>
        public readonly Dictionary<string, Transform> Sockets = new Dictionary<string, Transform>();
        readonly Animator _animator;
        float _energy;
        /// <summary>Weapon/gear renderers (flash/rim apply like the body; emission is their own).</summary>
        public readonly List<Renderer> GearRenderers = new List<Renderer>();
        readonly List<Transform> _chainLinks = new List<Transform>();
        HangingChain _chain;
        Material _runeMat;
        float _attackT = 99f;
        bool _ultimate;
        readonly string _id;
        readonly string _modelId;
        readonly Texture2D _tex;
        readonly Material _bodyMat;
        Color _glow = Palette.SurgeGold;

        public static bool Has(string id)
        {
            var path = HunterModels.ResourcePath(id);
            return path != null && Resources.Load<GameObject>(path) != null;
        }

        public Hunter3D(Transform parent, string id, Color glow, float height)
        {
            Root = new GameObject("model-" + id).transform;
            Root.SetParent(parent, false);
            _id = id;
            _modelId = HunterModels.ModelId(id);
            string path = HunterModels.ResourcePath(id);

            var prefab = Resources.Load<GameObject>(path);
            var go = Object.Instantiate(prefab, Root, false);
            go.name = _modelId;
            var rig = go.GetComponent<HunterRig>();
            // No inner yaw: UnitView sets the root to Arena.StanceFacing (the 3/4 stance —
            // facing the enemy side, yawed toward the camera), and the Mixamo FBX already
            // faces local +Z, so the hunter's front reads three-quarter to the camera.
            // PR #36 added a 180-degree yaw here on the assumption arena models face -Z;
            // the first device screenshot (2026-12-11) showed Kai facing the user in idle
            // and mid-attack, so that yaw was wrong. Monsters are the opposite case: built
            // facing -Z, so StanceFacing turns them round.

            // Rig models carry their textures on the prefab; older models keep them beside the FBX.
            var tex = _tex = rig != null ? rig.baseMap : Resources.Load<Texture2D>(path + "-base");
            var normal = rig != null ? rig.normalMap : Resources.Load<Texture2D>(path + "-normal");
            var ms = rig != null ? rig.metallicSmoothness : Resources.Load<Texture2D>(path + "-metallic-smoothness");
            // One material per model, so the sway springs and skins stay per hunter. Neutral light
            // and true outfit colours (Ranksurge/Hunter), not the warm arena shader.
            var shader = Shader.Find("Ranksurge/Hunter");
            _bodyMat = shader != null ? new Material(shader) { name = "hunter-" + _modelId } : new Material(Arena.Textured(id + "-base", tex, Color.white));
            _bodyMat.mainTexture = tex;
            if (shader != null)
            {
                if (normal != null) _bodyMat.SetTexture("_BumpMap", normal);
                if (ms != null) _bodyMat.SetTexture("_MSMap", ms);
                _bodyMat.SetFloat("_UseMaps", normal != null && ms != null ? 1f : 0f);
                if (rig != null && rig.faceMap != null)
                {
                    _bodyMat.SetTexture("_FaceMap", rig.faceMap);
                    _bodyMat.SetFloat("_UseFace", 1f);
                }
                _bodyMat.SetFloat("_Sway", rig != null ? 1f : 0f);
            }
            // The material belongs to this model: it's destroyed with it, so screen changes don't pile up materials.
            go.AddComponent<OwnedMaterial>().Material = _bodyMat;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Renderers.Add(r);
                r.sharedMaterial = _bodyMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // Normalize to the unit's height whatever units Meshy exported, feet on the ground.
            var bounds = new Bounds(Root.position, Vector3.zero);
            bool first = true;
            foreach (var r in Renderers)
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            float native = Mathf.Max(0.01f, bounds.size.y);
            // The first 17 hunters are full-body 3D models (PR #56), so there are no bust cards
            // to keep up with. The old 1.85x boost made the allies about 6 units tall, nearest
            // the camera, and they hid the enemy row (device screenshot, 2026-12-12). Match the
            // monsters' unit height instead: the tops of the allies then stay below the enemies'
            // feet from the battle camera.
            // Per-model corrections from the stance audit (HunterModels.BodyScaleOf /
            // GroundOffsetOf, plans/2026-12-15-model-fixes-batch-b.md): Mina's bounds are
            // almost all body, so equal-bounds normalization leaves her 15% tall; Anselm's
            // standing-idle hem rests a hair above the bind-pose grounding.
            float bodyScale = BodyScale * HunterModels.BodyScaleOf(_modelId);
            float s = height * bodyScale / native;
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(0, (-bounds.min.y + HunterModels.GroundOffsetOf(_modelId)) * s, 0);

            HunterCloth.Attach(go, Root); // skirts and coats, while the model still stands in its bind pose
            _animator = go.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                var controller = rig != null ? rig.controller : Resources.Load<RuntimeAnimatorController>(path + "-controller");
                if (controller != null) _animator.runtimeAnimatorController = controller;
                // Root motion off: clips play in place and the root never turns, so every attack
                // ends facing the enemy (the import also leaves the root's turn out of the pose).
                _animator.applyRootMotion = false;
                _animator.gameObject.AddComponent<HunterRootLock>();
                if (controller != null)
                {
                    // No synchronized idles: each hunter starts in a random idle at a random point
                    // and speed, then HunterIdle moves between every idle clip the model has.
                    go.AddComponent<HunterIdle>().Init(_animator, rig != null ? HunterModels.RigOf(_modelId).Idles : new string[0]);
                }
            }

            AddSockets(go.transform);
            if (rig != null && shader != null)
            {
                go.AddComponent<HunterSway>().Init(_bodyMat, FindDeep(go.transform, "mixamorig:Spine2"),
                    FindDeep(go.transform, "mixamorig:Head"), FindDeep(go.transform, "mixamorig:Hips"),
                    height * bodyScale, HunterModels.ChestSway(id));
            }
            if (id == "kai") BuildKaiWeapon(height);
            else if (HunterModels.TryModeledWeapon(id, out var modeled)) BuildModeledWeaponTip(go.transform, modeled, native * s, rig != null ? rig.weaponTip : Vector3.zero);
            else if (rig != null && GameData.Hunters.TryGetValue(id, out var hd)) BuildWeapon(hd.weapon, height, glow);
            BuildSwingTrail(height, glow);
        }

        // ---------- swing trail ----------

        /// <summary>Distance from the right hand to the weapon tip in world units at 3.3 tall (the hand itself without a blade).</summary>
        float _tip = 0.15f;
        TrailRenderer _trail;
        float _swingOn = -1f, _swingOff = -1f;

        /// <summary>From the wrist to the middle of the palm, along the fingers.</summary>
        static readonly Vector3 PalmCentre = new Vector3(0, 0.15f, 0);

        /// <summary>A glowing trail at the weapon tip, off except for a melee swing's contact frames.</summary>
        void BuildSwingTrail(float height, Color glow)
        {
            if (!Sockets.ContainsKey("weaponR")) return;
            float u = height / 3.3f;
            var go = new GameObject("swing-trail");
            if (Sockets.TryGetValue("weaponTip", out var tip)) go.transform.SetParent(tip, false); // a weapon in the mesh
            else
            {
                go.transform.SetParent(Holder("weaponR"), false);
                go.transform.localPosition = HunterGrips.TryGet(_modelId, false, out var grip)
                    ? (PalmCentre + grip.Point * Mathf.Max(0f, _tip - PalmCentre.y)) * u
                    : new Vector3(0, _tip * u, 0);
            }
            _trail = go.AddComponent<TrailRenderer>();
            _trail.time = 0.16f;
            _trail.minVertexDistance = 0.04f;
            _trail.widthMultiplier = 0.5f * u;
            _trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            _trail.alignment = LineAlignment.View;
            _trail.numCapVertices = 2;
            _trail.sharedMaterial = Art.AdditiveWith(Art.BeamTex);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(glow, Color.white, 0.4f), 0), new GradientColorKey(glow, 1) },
                new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0f, 1) });
            _trail.colorGradient = g;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.sortingOrder = Fx.OrderFx;
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat("_Intensity", 2.2f);
            _trail.SetPropertyBlock(mpb);
            _trail.emitting = false;
        }

        void TickSwing()
        {
            if (_trail == null) return;
            bool on = _attackT >= _swingOn && _attackT <= _swingOff;
            if (on != _trail.emitting) _trail.emitting = on;
        }

        void AddSockets(Transform model)
        {
            // Mixamo bone names; fall back to the model root so sockets always exist.
            Socket(model, "weaponR", "mixamorig:RightHand");
            Socket(model, "weaponL", "mixamorig:LeftHand");
            Socket(model, "wristR", "mixamorig:RightForeArm");
            Socket(model, "wristL", "mixamorig:LeftForeArm");
            Socket(model, "head", "mixamorig:Head");
            Socket(model, "chest", "mixamorig:Spine2");
            Socket(model, "back", "mixamorig:Spine2");
            Socket(model, "hipR", "mixamorig:RightUpLeg");
            Socket(model, "hipL", "mixamorig:LeftUpLeg");
        }

        void Socket(Transform model, string name, string bone)
        {
            var parent = FindDeep(model, bone) ?? model;
            var go = new GameObject("socket-" + name);
            go.transform.SetParent(parent, false);
            Sockets[name] = go.transform;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }


        // ---------- Kai's chain blade (socketed; Meshy prop per rank, procedural fallback) ----------

        void BuildKaiWeapon(float height)
        {
            // Weapon dimensions are authored in world units; the holder cancels the bone/model scale.
            var root = Holder("weaponR");
            float u = height / 3.3f; // 1 at standard hunter height
            _tip = 0.92f;
            var darkSteel = Arena.Solid(Palette.Hex("#3A3F47"));
            _runeMat = new Material(Arena.Emissive(Palette.SurgeGold, Palette.SurgeGold, 0.55f));
            root.gameObject.AddComponent<OwnedMaterial>().Material = _runeMat;
            // The Meshy chain blade for Kai's current rank (plans/2026-12-15-weapon-props.md):
            // the prop is authored at u=1 with the grip at the origin and the tip at +0.92
            // along the hand bone's +Y (re-authored to the reference proportions in
            // plans/2026-12-15-kai-battle-weapon.md; the original +1.55 authoring hung a
            // near-floor-length blade down his leg in the idle), and swaps when his rank
            // changes, like his model.
            // A build whose prop prefabs were not generated falls back to the procedural blade.
            if (WeaponProp(HunterModels.KaiBladeProp, root, u) == null)
                BuildProceduralKaiBlade(root, u);
            // Link chain hung from the pommel ring (HangingChain). Each link is the sculpted Meshy
            // link prop when its prefab exists, a squashed sphere otherwise.
            var linkPrefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath("kai-chain-link"));
            var pommel = HunterGrips.TryGet(_modelId, false, out var hold) ? PalmCentre - hold.Point * 0.38f : new Vector3(0, -0.28f, 0);
            for (int i = 0; i < 14; i++)
            {
                var inst = linkPrefab != null ? WeaponProp("kai-chain-link", root, u) : null;
                _chainLinks.Add(inst != null ? inst.transform
                    : Part(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.085f, 0.13f, 0.04f) * u,
                        Vector3.zero, i % 4 == 0 ? _runeMat : darkSteel).transform);
            }
            _chain = root.gameObject.AddComponent<HangingChain>();
            if (linkPrefab != null) _chain.Rest = linkPrefab.transform.localRotation;
            _chain.Init(root, pommel * u, FindDeep(Root, "mixamorig:Hips"), _chainLinks.ToArray(), 1.25f * u, u);
            // No surge wrist wraps: the code-built bands (three stacked cylinders per
            // forearm, the middle one emissive _runeMat) were removed by owner decision
            // (2026-12-16, "Can we just remove the block?"). They were pure decoration
            // left over from the all-procedural weapon build, and their fixed offsets
            // (0.60 + i*0.085) * u overshot kai-s's forearm (which spans only 0.44 u),
            // so the emissive band floated past his fist as a glowing yellow brick —
            // the owner's device reports of 2026-12-15 and 2026-12-16. Kai's portrait
            // shows no glowing forearm bands; his model's own bracer detailing carries
            // the look. _runeMat stays: the chain-link fallback and the procedural
            // blade still use it, and Tick still pulses it.
            // plans/2026-12-16-device-fix-bossorc-kai.md.
        }

        /// <summary>The original code-built cleaver, kept as the fallback when a build has no
        /// generated prop prefab for Kai's rank (see BuildKaiWeapon).</summary>
        void BuildProceduralKaiBlade(Transform root, float u)
        {
            var steel = Arena.Solid(Palette.Hex("#8B93A1"));
            var darkSteel = Arena.Solid(Palette.Hex("#3A3F47"));
            var grip = Arena.Solid(Palette.Hex("#2B2118"));
            // Heavy single-edged cleaver along the hand bone's +Y (finger direction).
            Part(PrimitiveType.Cube, root, new Vector3(0, 0.78f, 0) * u, new Vector3(0.20f, 1.05f, 0.045f) * u, Vector3.zero, steel); // blade
            Part(PrimitiveType.Cube, root, new Vector3(0.02f, 1.38f, 0) * u, new Vector3(0.20f, 0.34f, 0.045f) * u, new Vector3(0, 0, -28), steel); // clipped tip
            Part(PrimitiveType.Cube, root, new Vector3(0.115f, 0.85f, 0) * u, new Vector3(0.035f, 1.15f, 0.05f) * u, Vector3.zero, _runeMat); // glowing edge
            for (int i = 0; i < 4; i++) // Surge runes down the flat
                Part(PrimitiveType.Cube, root, new Vector3(-0.03f, 0.5f + i * 0.24f, 0.03f) * u, new Vector3(0.07f, 0.035f, 0.012f) * u, new Vector3(0, 0, i % 2 == 0 ? 35 : -35), _runeMat);
            Part(PrimitiveType.Cube, root, new Vector3(0, 0.22f, 0) * u, new Vector3(0.34f, 0.07f, 0.10f) * u, Vector3.zero, darkSteel); // guard
            Part(PrimitiveType.Cylinder, root, new Vector3(0, 0.02f, 0) * u, new Vector3(0.075f, 0.20f, 0.075f) * u, Vector3.zero, grip); // grip
            Part(PrimitiveType.Sphere, root, new Vector3(0, -0.22f, 0) * u, Vector3.one * 0.11f * u, Vector3.zero, darkSteel); // swivel pommel
        }

        GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "part";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            GearRenderers.Add(r);
            return go;
        }

        /// <summary>Idle plays on its own; energy speeds the Animator up while the hunter acts.</summary>
        public void Tick(float t, float energy)
        {
            _energy = energy;
            if (_animator != null) _animator.speed = 1f + _energy * 0.6f;
            // Chain unspools on attack/ultimate and recalls; runes pulse with energy,
            // staying dim in idle so the model is not washed gold.
            _attackT += Time.deltaTime;
            TickSwing();
            float reach = _attackT < 0.9f ? Mathf.Sin(Mathf.Clamp01(_attackT / 0.9f) * Mathf.PI) : 0f;
            float amp = _ultimate ? 1.6f : 1f;
            if (_chain != null) _chain.Reach = 1f + reach * amp * 0.9f;
            if (_runeMat != null)
            {
                float glow = 0.45f + 0.18f * Mathf.Sin(t * 2.4f) + _energy * 1.1f + reach * amp * 1.6f;
                _runeMat.SetColor("_Emission", new Color(_glow.r, _glow.g, _glow.b, glow));
            }
        }

        /// <summary>
        /// Puts a skin on the model (null for the base look). A Palette skin tints the body texture and
        /// recolours the glow; Outfit pieces will hang on <see cref="Sockets"/> the same way gear does.
        /// </summary>
        public void Wear(SkinDef skin)
        {
            var tint = skin != null ? Palette.Hex(skin.tint) : Color.white;
            if (_bodyMat != null) _bodyMat.color = tint;
            _glow = skin != null && !string.IsNullOrEmpty(skin.glow) ? Palette.Hex(skin.glow) : Palette.SurgeGold;
            if (_runeMat != null) _runeMat.color = Color.Lerp(Color.white, _glow, 0.6f);
        }

        public void PlayAttack() => PlaySkill(SkillSlot.Basic);
        public void PlayUltimate() => PlaySkill(SkillSlot.Ultimate);

        /// <summary>
        /// Plays the clip for the skill slot: the slot's own clip, or Kai's Attack clip. A melee
        /// swing lights the weapon trail only around the contact frame (2026-12-14 polish pass).
        /// </summary>
        public void PlaySkill(SkillSlot slot, bool swing = false)
        {
            _ultimate = slot == SkillSlot.Ultimate;
            _attackT = 0f;
            Trigger(HunterModels.HasSkillClips(_modelId) ? HunterModels.State(slot) : "Attack");
            float impact = ImpactDelay(slot);
            if (swing && impact > 0f) { _swingOn = Mathf.Max(0f, impact - 0.14f); _swingOff = impact + 0.08f; }
            else _swingOn = _swingOff = -1f;
        }

        /// <summary>True when the slot's clip is a shot or a cast (bow, gun, spell), so the hunter stays put.</summary>
        public bool RangedClip(SkillSlot slot) => HunterModels.RangedClip(_modelId, slot);

        /// <summary>Seconds from <see cref="PlaySkill"/> to the clip's impact frame.</summary>
        public float ImpactDelay(SkillSlot slot) =>
            HunterModels.ImpactDelay(_modelId, slot) / (_animator != null ? Mathf.Max(0.5f, _animator.speed) : 1f);
        public void PlayHit() => Trigger("Hit");

        /// <summary>
        /// Plays the fall once. After it nothing else fires, so a last hit landing in the same moment
        /// can't stand a fallen hunter back up.
        /// </summary>
        public void PlayDeath()
        {
            if (_down) return;
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.ResetTrigger("Hit");
            Trigger("Death");
            _down = true;
        }
        bool _down;
        public void PlayRun() => Trigger("Run");
        public void PlayWalk() => Trigger("Walk");
        public void PlayVictory() => Trigger("Victory");
        /// <summary>True when the controller has a Victory clip (the older baked models don't).</summary>
        public bool CanCheer => HasTrigger("Victory");

        bool HasTrigger(string name)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return false;
            foreach (var p in _animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == name) return true;
            return false;
        }

        void Trigger(string name)
        {
            if (_down) return;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            // A move asked for while another is still waiting (quick taps in the Wardrobe) replaces it.
            foreach (var move in HunterModels.Moves) if (move != name) _animator.ResetTrigger(move);
            _animator.SetTrigger(name);
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);
    }
}
