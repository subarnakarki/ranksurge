using System;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// One hunter standing in the 3D world, to be turned and looked at: their live model, or their painting for an Echo or a
    /// hunter without a model. Used by Home and the hunter page, so a new hunter shows up on both with nothing added.
    /// </summary>
    public sealed class HunterStage
    {
        public readonly string Key;
        public readonly Transform Root;
        /// <summary>How far the player has turned them, in degrees. 0 faces the camera.</summary>
        public float Turned;
        readonly Hunter3D _model;
        readonly float _phase;

        /// <param name="widest">A painting is made smaller when it would be wider than this, in metres.</param>
        public HunterStage(Transform world, string key, float height, Vector3 at, float phase = 0, float widest = 2f)
        {
            Key = key; _phase = phase;
            Root = new GameObject("hunter-" + key).transform;
            Root.SetParent(world, false);
            Root.position = at;
            if (!key.StartsWith("echo:") && Hunter3D.Has(key))
            {
                _model = new Hunter3D(Root, key, Chrome.KeyColor(key), height);
                var skin = Skins.Get(Art.LookOf(key));
                if (skin != null) _model.Wear(skin);
            }
            else
            {
                var sr = Root.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = Chrome.KeyBody(key);
                var size = sr.sprite != null ? sr.sprite.bounds.size : Vector3.one;
                Root.localScale = Vector3.one * Mathf.Min(height / Mathf.Max(0.01f, size.y), widest / Mathf.Max(0.01f, size.x));
            }
            Face();
        }

        public void Cheer() => _model?.PlayVictory();

        // A model faces +z and the camera stands at -z; a painting already faces the camera and has no back.
        void Face() => Root.rotation = Quaternion.Euler(0, _model != null ? 180 + Turned : Mathf.Clamp(Turned, -30, 30), 0);

        public void Tick(float t) { _model?.Tick(t + _phase, 0); if (Root) Face(); }

        public void Remove() { if (Root) UnityEngine.Object.Destroy(Root.gameObject); }

        /// <summary>
        /// Where the camera stands to show one hunter in the free part of the screen: between <paramref name="below"/> and
        /// <paramref name="above"/> canvas units from the bottom and top. Closer means a look at the face and chest, not the belt.
        /// </summary>
        /// <param name="near">1 shows all of them; smaller is closer.</param>
        /// <param name="side">Canvas units to the right of the middle.</param>
        public static (Vector3 pos, Quaternion rot) Look(float height, float tall, float below, float above, float near, float hFov, float side = 0)
        {
            const float pitch = 4f;
            float room = Mathf.Max(400, tall - below - above), tan = Mathf.Tan(hFov * 0.5f * Mathf.Deg2Rad);
            float away = height * 1.12f / room * 1080 / 2 / tan * near;
            float unit = 2 * away * tan / 1080, up = below + room / 2 - tall / 2;
            float at = Mathf.Lerp(height * 0.8f, height * 0.5f, Mathf.InverseLerp(0.45f, 1f, near));
            var rot = Quaternion.Euler(pitch, 0, 0);
            return (new Vector3(-side * unit, at - up * unit, 0) - rot * Vector3.forward * away, rot);
        }
    }
}
