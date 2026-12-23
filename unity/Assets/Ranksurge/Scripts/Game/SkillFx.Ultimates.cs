using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// One small layer per hunter on top of the ultimates that several hunters share, so Nadia's heal
    /// is a lighthouse and Suki's is music (plans/2026-12-23-visuals-review.md, finding 7). A layer is a
    /// shape that arrives at each target from one side, with a few particles. It starts on the hit itself,
    /// so the timing of the shared effect does not change.
    /// </summary>
    public static partial class SkillFx
    {
        /// <summary>Where a layer's shape comes in from.</summary>
        public enum Entry { Rise, Fall, Sweep, Spin, Bloom }

        public readonly struct UltLayer
        {
            public readonly string Shape;
            public readonly Fx.Kind Particle;
            public readonly Entry Entry;
            /// <summary>The layer's own colour; empty uses the hunter's glow.</summary>
            public readonly string Hex;
            public UltLayer(string shape, Fx.Kind particle, Entry entry, string hex = null) { Shape = shape; Particle = particle; Entry = entry; Hex = hex; }
        }

        /// <summary>By hunter ID. Hunters with an ultimate of their own need no row.</summary>
        public static readonly Dictionary<string, UltLayer> UltLayers = new Dictionary<string, UltLayer>
        {
            // sanctuary
            ["mina"] = new UltLayer("plus", Fx.Kind.Plus, Entry.Bloom),
            ["suki"] = new UltLayer("note", Fx.Kind.Glow, Entry.Rise),
            ["anselm"] = new UltLayer("flake", Fx.Kind.Frost, Entry.Fall),
            ["amara"] = new UltLayer("heart", Fx.Kind.Petal, Entry.Spin),
            ["nadia"] = new UltLayer("beam", Fx.Kind.Glow, Entry.Sweep, "#FFE9B0"),
            ["nikolai"] = new UltLayer("door", Fx.Kind.Ember, Entry.Rise),
            // blizzard
            ["aya"] = new UltLayer("flake", Fx.Kind.Frost, Entry.Bloom),
            ["ines"] = new UltLayer("shard", Fx.Kind.Frost, Entry.Rise),
            ["pip"] = new UltLayer("flake", Fx.Kind.Smoke, Entry.Spin),
            ["silas"] = new UltLayer("slash", Fx.Kind.Frost, Entry.Sweep),
            ["coralie"] = new UltLayer("wave", Fx.Kind.Glow, Entry.Rise, "#38BDF8"),
            // titan-wall
            ["doha"] = new UltLayer("hex", Fx.Kind.Debris, Entry.Fall),
            ["tavita"] = new UltLayer("wave", Fx.Kind.Ember, Entry.Sweep, "#FB6A1E"),
            ["hollis"] = new UltLayer("bolt", Fx.Kind.Spark, Entry.Rise),
            ["brigid"] = new UltLayer("flake", Fx.Kind.Smoke, Entry.Sweep),
            // petals
            ["yuna"] = new UltLayer("slash", Fx.Kind.Petal, Entry.Fall),
            ["mirelle"] = new UltLayer("heart", Fx.Kind.Petal, Entry.Bloom),
            ["odette"] = new UltLayer("star", Fx.Kind.Petal, Entry.Spin),
            // meteor
            ["jax"] = new UltLayer("ring", Fx.Kind.Ember, Entry.Fall),
            ["haru"] = new UltLayer("star", Fx.Kind.Ember, Entry.Bloom),
            ["bao"] = new UltLayer("wave", Fx.Kind.Ember, Entry.Spin, "#FFB020"),
            // meteor-fist
            ["toma"] = new UltLayer("hex", Fx.Kind.Debris, Entry.Bloom),
            ["teo"] = new UltLayer("shard", Fx.Kind.Ember, Entry.Fall, "#FF7A30"),
            ["mags"] = new UltLayer("slash", Fx.Kind.Spark, Entry.Spin),
            ["diego"] = new UltLayer("star", Fx.Kind.Ember, Entry.Spin),
            ["wren"] = new UltLayer("web", Fx.Kind.Smoke, Entry.Fall),
            // thunder-rain, arc-storm
            ["lio"] = new UltLayer("bolt", Fx.Kind.Spark, Entry.Fall),
            ["dex"] = new UltLayer("beam", Fx.Kind.Spark, Entry.Sweep),
            ["kofi"] = new UltLayer("shard", Fx.Kind.Spark, Entry.Sweep),
            ["rin"] = new UltLayer("slash", Fx.Kind.Spark, Entry.Spin),
            ["juno"] = new UltLayer("hex", Fx.Kind.Spark, Entry.Spin),
            ["kiri"] = new UltLayer("wave", Fx.Kind.Spark, Entry.Spin),
            // acid, tether-storm (Kai's own is the original)
            ["corvin"] = new UltLayer("plus", Fx.Kind.Smoke, Entry.Fall),
            ["calla"] = new UltLayer("web", Fx.Kind.Petal, Entry.Spin),
            ["ezra"] = new UltLayer("ring", Fx.Kind.Glow, Entry.Bloom),
        };

        static Texture2D LayerTex(string shape)
        {
            switch (shape)
            {
                case "plus": return Art.PlusTex;
                case "shard": return Art.ShardTex;
                case "hex": return Art.HexTex;
                case "slash": return Art.SlashTex;
                case "beam": return Art.BeamTex;
                case "bolt": return Art.BoltTex;
                case "ring": return Art.RingTex;
                default: return Art.ShapeTex(shape);
            }
        }

        /// <summary>The hit callback with the hunter's layer added to it: the layer shows on each target as it is hit.</summary>
        public static Action<int> WithLayer(string hunterId, List<IFxUnit> targets, Color glow, Action<int> impact)
        {
            if (!UltLayers.TryGetValue(hunterId, out var layer)) return impact;
            return i =>
            {
                impact(i);
                if (i >= 0 && i < targets.Count && targets[i] != null) ShowLayer(layer, targets[i], glow);
            };
        }

        static void ShowLayer(UltLayer layer, IFxUnit t, Color glow)
        {
            var c = Color.Lerp(layer.Hex != null ? Palette.Hex(layer.Hex) : glow, Color.white, 0.25f);
            var cam = App.I.Cam.transform;
            Vector3 from, at = t.Center;
            float roll = 0, turn = 0, dir;
            switch (layer.Entry)
            {
                case Entry.Rise: from = -cam.up * 1.5f; dir = 90; break;
                case Entry.Fall: from = cam.up * 2.2f; dir = -90; break;
                case Entry.Sweep: from = cam.right * (t.IsEnemy ? -2.2f : 2.2f); dir = t.IsEnemy ? 0 : 180; break;
                case Entry.Spin: from = Vector3.zero; roll = -120; turn = 260; dir = 90; break;
                default: from = Vector3.zero; dir = 90; break;
            }
            var sr = Fx.GlowSprite(LayerTex(layer.Shape), at + from, c, 1f, roll, 2.2f, Fx.OrderFx + 1);
            var face = sr.transform.rotation;
            // The hit freezes the field for a moment, so the first frame is already readable.
            App.I.StartCoroutine(Tween.Value(0.55f, k =>
            {
                if (!sr) return;
                float arrive = Ease.OutCubic(Mathf.Clamp01(k / 0.55f));
                float s = layer.Entry == Entry.Bloom ? Mathf.Lerp(0.8f, 3f, arrive) : Mathf.Lerp(1.4f, 2.3f, arrive);
                sr.transform.position = at + Vector3.Lerp(from, Vector3.zero, arrive);
                sr.transform.rotation = face * Quaternion.Euler(0, 0, turn * arrive);
                sr.transform.localScale = new Vector3(s, s, 1);
                sr.color = c.WithA(0.9f * (1 - Mathf.Clamp01((k - 0.5f) / 0.5f)));
                if (k >= 1) UnityEngine.Object.Destroy(sr.gameObject);
            }));
            bool all = layer.Entry == Entry.Bloom || layer.Entry == Entry.Spin;
            Fx.Burst(layer.Particle, at + from * 0.6f, layer.Particle == Fx.Kind.Smoke ? c.WithA(0.45f) : c, 12, 3.2f,
                layer.Particle == Fx.Kind.Smoke ? 0.8f : 0.26f, 0.8f, dir, all ? 360 : 70, 0.5f, 0.5f, 200);
        }
    }
}
