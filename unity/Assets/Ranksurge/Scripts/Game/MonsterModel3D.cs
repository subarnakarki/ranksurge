using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// A real Meshy monster/boss model in the arena: the model-side counterpart of
    /// <see cref="Hunter3D"/>, minus skins and sway (creatures have none); weapons only as the
    /// boss props in MonsterModels.Props.
    /// Loads the prefab <see cref="MonsterModelSetup"/> generated, plays the model's
    /// own clip library through its Animator, and normalizes the model to the unit's
    /// height like the hunters. UnitView drives it exactly where it used to drive
    /// only hunters: attack/skill clips when the unit acts, hit and death clips.
    /// UnitView also asks ImpactDelay for the clip's hit frame, so a monster's damage
    /// lands with its strike and BattleScreen stages it like a hunter (2026-12-15
    /// review — damage used to fire at the wind-up, about a second early).
    /// </summary>
    public sealed class MonsterModel3D
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        /// <summary>Always empty: real boss models wear no code-built gear (Monster3D's
        /// DressBoss crowns belong to the primitive bodies). Kept for UnitView parity.</summary>
        public readonly List<Renderer> GearRenderers = new List<Renderer>();
        /// <summary>The boss props' renderers (AttachProps). They dissolve with their own copy of the shader, and
        /// UnitView shows them only while the body is more than half formed: they do not float in the air
        /// before the boss forms in, or stay solid through its death dissolve.</summary>
        public readonly List<Renderer> PropRenderers = new List<Renderer>();
        public readonly string Key;
        /// <summary>Seconds this model's Dead clip plays before the dissolve starts.</summary>
        public readonly float DeathFall;
        /// <summary>The middle of the body wherever its clip has taken it. (Root stays at the feet's spot.)</summary>
        public Vector3 Core => _core != null ? _core.position : Root.position;
        readonly Transform _core;
        /// <summary>A bone by name, or null.</summary>
        public Transform Find(string bone) => FindDeep(Root, bone);
        readonly Animator _animator;
        readonly Material _bodyMat;
        bool _down;

        public MonsterModel3D(Transform parent, string key, Color glow, float height)
        {
            Root = new GameObject("model-" + key).transform;
            Root.SetParent(parent, false);
            Key = key;
            DeathFall = MonsterModels.DeathFall(key);

            string path = MonsterModels.ResourcePath(key);
            var prefab = Resources.Load<GameObject>(path);
            var go = Object.Instantiate(prefab, Root, false);
            go.name = key;
            var rig = go.GetComponent<MonsterRig>();

            // Same body shader as the hunters (neutral light, true colours), no sway.
            var tex = rig != null ? rig.baseMap : null;
            var normal = rig != null ? rig.normalMap : null;
            var ms = rig != null ? rig.metallicSmoothness : null;
            var shader = Shader.Find("Ranksurge/Hunter");
            _bodyMat = shader != null ? new Material(shader) { name = "monster-" + key } : new Material(Arena.Textured(key + "-base", tex, Color.white));
            _bodyMat.mainTexture = tex;
            if (shader != null)
            {
                if (normal != null) _bodyMat.SetTexture("_BumpMap", normal);
                if (ms != null) _bodyMat.SetTexture("_MSMap", ms);
                _bodyMat.SetFloat("_UseMaps", normal != null && ms != null ? 1f : 0f);
                _bodyMat.SetFloat("_Sway", 0f);
            }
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
            float s = height / native;
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(0, -bounds.min.y * s, 0);

            // Boss weapon props (MonsterModels.Props), attached while the model is still in its bind pose.
            AttachProps(go.transform, key, height);

            _core = FindDeep(go.transform, "Chest") ?? FindDeep(go.transform, "Spine");
            _animator = go.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                if (rig != null && rig.controller != null) _animator.runtimeAnimatorController = rig.controller;
                _animator.applyRootMotion = false;
                _animator.gameObject.AddComponent<HunterRootLock>();
                if (_animator.runtimeAnimatorController != null)
                    go.AddComponent<HunterIdle>().Init(_animator, MonsterModels.IdlesFor(key));
            }
        }

        /// <summary>
        /// Puts each of this boss's weapon props on its bone, the hunters' way (Hunter3D.WeaponProp):
        /// a holder cancels the bone/model scale so the prop is in world units, and the prefab is scaled
        /// by u = height / 3.3 relative to its authored root scale (which carries the FBX importer's unit
        /// compensation). Held props keep the hand bone's axes (grip at the origin, length along +Y);
        /// back props stand upright behind the bone, aligned to the model. A prop whose prefab was not
        /// generated into the build is skipped. Props are not gear: an Echo of the boss keeps its weapon.
        /// </summary>
        void AttachProps(Transform model, string key, float height)
        {
            float u = height / 3.3f;
            foreach (var p in MonsterModels.PropsOf(key))
            {
                var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(p.Name));
                var bone = FindDeep(model, p.Bone);
                if (prefab == null || bone == null) continue;
                var holder = new GameObject("prop-" + p.Name).transform;
                holder.SetParent(bone, false);
                var ls = bone.lossyScale;
                holder.localScale = new Vector3(1f / Mathf.Max(0.0001f, ls.x), 1f / Mathf.Max(0.0001f, ls.y), 1f / Mathf.Max(0.0001f, ls.z));
                if (p.Back)
                {
                    holder.rotation = Quaternion.LookRotation(Root.forward, Root.up);
                    holder.position = bone.position - Root.forward * 0.28f * u + Vector3.down * 0.9f * u;
                }
                var inst = Object.Instantiate(prefab, holder, false);
                inst.name = p.Name;
                inst.transform.localScale = prefab.transform.localScale * u;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    PropRenderers.Add(r);
                }
            }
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

        /// <summary>Idle plays on its own; energy speeds the Animator up while the unit acts.</summary>
        public void Tick(float t, float energy)
        {
            if (_animator != null) _animator.speed = 1f + energy * 0.6f;
        }

        /// <summary>Seconds until the playing clip's hit lands (the shared library's measured impact
        /// frames), so effects and damage wait for the strike instead of firing at the wind-up.</summary>
        public float ImpactDelay(SkillSlot slot) =>
            MonsterModels.ImpactDelay(Key, slot) / (_animator != null ? Mathf.Max(0.5f, _animator.speed) : 1f);

        public void PlayAttack() => PlaySkill(SkillSlot.Basic);
        public void PlayUltimate() => PlaySkill(SkillSlot.Ultimate);
        public void PlaySkill(SkillSlot slot) => Trigger(HunterModels.State(slot));
        public void PlayHit() => Trigger("Hit");

        /// <summary>Plays the fall once; nothing else fires after it.</summary>
        public void PlayDeath()
        {
            if (_down) return;
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.ResetTrigger("Hit");
            Trigger("Death");
            _down = true;
        }

        public void PlayRun() => Trigger("Run");
        public void PlayWalk() => Trigger("Walk");
        public void PlayVictory() => Trigger("Victory");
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
            foreach (var move in HunterModels.Moves) if (move != name) _animator.ResetTrigger(move);
            _animator.SetTrigger(name);
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);
    }
}
