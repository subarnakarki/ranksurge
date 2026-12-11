using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Real 3D hunters for the arena, generated in Meshy from the approved character sheets,
    /// auto-rigged on a Mixamo humanoid skeleton, with idle/attack/hit/death/run/walk clips.
    /// Kai is first (Resources/Models/Kai/kai.fbx); the other hunters keep their painted cards
    /// until their models land. See plans/2026-12-11-hunter-3d-models.md.
    ///
    /// Equipment plan: every hunter exposes named attachment sockets (see <see cref="Sockets"/>)
    /// - weaponR/weaponL at the hands, head, chest, back, wristL/wristR, hipL/hipR - as plain
    /// Transforms parented to the rig's bones, so they follow every animation. Weapons and gear
    /// are separate meshes parented to a socket, never fused into the body, so an equipped item
    /// can be swapped in battles by clearing the socket and attaching the new piece, at any
    /// character scale, without re-rendering the character.
    ///
    /// The AnimatorController and URP material are generated on first editor open / before CI
    /// builds by Ranksurge.EditorTools.KaiModelSetup (the repo carries scripts and art, not
    /// generated assets). At runtime the model is lit with the arena shader and base texture so
    /// hit flash, rim light and dissolve match the monsters.
    /// </summary>
    public sealed class Hunter3D
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        /// <summary>Named attachment sockets for weapons and gear, animated by the rig.</summary>
        public readonly Dictionary<string, Transform> Sockets = new Dictionary<string, Transform>();
        readonly Animator _animator;
        float _energy;

        public static bool Has(string id) => id == "kai" && Resources.Load<GameObject>("Models/Kai/kai") != null;

        public Hunter3D(Transform parent, string id, Color glow, float height)
        {
            Root = new GameObject("model-" + id).transform;
            Root.SetParent(parent, false);

            var prefab = Resources.Load<GameObject>("Models/Kai/kai");
            var go = Object.Instantiate(prefab, Root, false);
            go.name = id;
            // Mixamo FBX faces +Z in Unity; arena models face local -Z and UnitView turns the root.
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);

            var tex = Resources.Load<Texture2D>("Models/Kai/kai-base");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Renderers.Add(r);
                r.sharedMaterial = Arena.Textured("kai-base", tex, Color.white);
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

            _animator = go.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                var controller = Resources.Load<RuntimeAnimatorController>("Models/Kai/kai-controller");
                if (controller != null) _animator.runtimeAnimatorController = controller;
                _animator.applyRootMotion = false;
            }

            AddSockets(go.transform);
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

        /// <summary>Idle plays on its own; energy speeds the Animator up while the hunter acts.</summary>
        public void Tick(float t, float energy)
        {
            _energy = energy;
            if (_animator != null) _animator.speed = 1f + _energy * 0.6f;
        }

        public void PlayAttack() => Trigger("Attack");
        public void PlayHit() => Trigger("Hit");
        public void PlayDeath() => Trigger("Death");
        public void PlayRun() => Trigger("Run");

        void Trigger(string name)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
                _animator.SetTrigger(name);
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);
    }
}
