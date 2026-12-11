using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Real 3D creatures for the arena, built from simple shapes and lit by the arena's sun, lamps and fog.
    /// Built one unit tall with the face toward local -Z, then scaled to the unit's height.
    /// Each creature has a small idle animation (breathing, swaying limbs, flapping, floating rocks).
    /// </summary>
    public sealed class Monster3D
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly List<System.Action<float, float>> _anims = new List<System.Action<float, float>>();
        readonly Color _glow;
        readonly bool _boss;
        readonly System.Random _rnd;

        public static bool Has(string id) => id == "ant" || id == "golem" || id == "orc" || id == "demon";

        public Monster3D(Transform parent, string id, bool boss, Color glow, float height)
        {
            _glow = glow;
            _boss = boss;
            _rnd = new System.Random(id.GetHashCode() ^ (boss ? 77 : 0));
            Root = new GameObject("model-" + id).transform;
            Root.SetParent(parent, false);
            Root.localScale = Vector3.one * height;
            switch (id)
            {
                case "ant": BuildAnt(); break;
                case "golem": BuildGolem(); break;
                case "orc": BuildOrc(); break;
                case "demon": BuildDemon(); break;
            }
        }

        /// <summary>Plays the idle animation. <paramref name="energy"/> is 1 while the creature is acting.</summary>
        public void Tick(float t, float energy)
        {
            for (int i = 0; i < _anims.Count; i++) _anims[i](t, energy);
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);

        // ---------- Hive Soldier: an upright armoured ant with blade arms ----------

        void BuildAnt()
        {
            var chitin = Palette.Hex("#232B17");
            var joint = Palette.Hex("#3B4A22");
            var bands = Arena.Emissive(Palette.Hex("#2E3A1C"), _glow, _boss ? 2.2f : 1.6f, Arena.BandTex(), true);
            var eye = Arena.Emissive(_glow, _glow, 2.5f);

            var body = Node(Root, "body", new Vector3(0, 0, 0));
            // Abdomen hangs behind, glowing bands running round it.
            var abdomen = Node(body, "abdomen", new Vector3(0, 0.34f, 0.3f));
            Shape(PrimitiveType.Sphere, abdomen, Vector3.zero, new Vector3(0.4f, 0.55f, 0.36f), new Vector3(90, 0, 0), bands);
            Shape(PrimitiveType.Sphere, body, new Vector3(0, 0.44f, 0.07f), Vector3.one * 0.13f, Vector3.zero, Arena.Solid(joint));

            var thorax = Node(body, "thorax", new Vector3(0, 0.55f, -0.02f));
            Shape(PrimitiveType.Capsule, thorax, Vector3.zero, new Vector3(0.2f, 0.15f, 0.2f), new Vector3(-18, 0, 0), Arena.Solid(chitin));
            // Carapace plates.
            Shape(PrimitiveType.Cube, thorax, new Vector3(0, 0.05f, 0.06f), new Vector3(0.22f, 0.14f, 0.06f), new Vector3(-30, 0, 0), Arena.Solid(joint));

            var head = Node(thorax, "head", new Vector3(0, 0.22f, -0.1f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.24f, 0.19f, 0.26f), Vector3.zero, Arena.Solid(chitin));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.08f, 0.02f, -0.09f), new Vector3(0.07f, 0.06f, 0.06f), Vector3.zero, eye);
                // Mandibles snap open and shut.
                var mand = Node(head, "mandible", new Vector3(s * 0.05f, -0.06f, -0.1f));
                Shape(PrimitiveType.Cube, mand, new Vector3(0, 0, -0.07f), new Vector3(0.03f, 0.03f, 0.15f), Vector3.zero, Arena.Solid(joint));
                Shape(PrimitiveType.Cube, mand, new Vector3(-s * 0.03f, 0, -0.14f), new Vector3(0.06f, 0.025f, 0.03f), new Vector3(0, s * 30, 0), Arena.Solid(joint));
                float side = s;
                _anims.Add((t, e) => mand.localRotation = Quaternion.Euler(0, side * (18 + 14 * Mathf.Abs(Mathf.Sin(t * (3 + e * 6)))), 0));
                // Antennae sway.
                var ant = Node(head, "antenna", new Vector3(s * 0.05f, 0.08f, -0.08f));
                Limb(ant, Vector3.zero, new Vector3(s * 0.06f, 0.14f, -0.1f), 0.012f, Arena.Solid(joint));
                Limb(ant, new Vector3(s * 0.06f, 0.14f, -0.1f), new Vector3(s * 0.12f, 0.2f, -0.2f), 0.01f, Arena.Solid(joint));
                Shape(PrimitiveType.Sphere, ant, new Vector3(s * 0.12f, 0.2f, -0.2f), Vector3.one * 0.03f, Vector3.zero, eye);
                float ph = s * 1.3f;
                _anims.Add((t, e) => ant.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f + ph) * 10, 0, Mathf.Sin(t * 1.7f + ph) * 8));

                // Raised blade arms, the soldier's weapons.
                var arm = Node(thorax, "blade-arm", new Vector3(s * 0.11f, 0.06f, -0.06f));
                Limb(arm, Vector3.zero, new Vector3(s * 0.1f, 0.12f, -0.18f), 0.025f, Arena.Solid(joint));
                var blade = Node(arm, "blade", new Vector3(s * 0.1f, 0.12f, -0.18f));
                Shape(PrimitiveType.Cube, blade, new Vector3(0, -0.15f, -0.05f), new Vector3(0.025f, 0.32f, 0.07f), new Vector3(-20, 0, 0), Arena.Solid(chitin));
                Shape(PrimitiveType.Cube, blade, new Vector3(0, -0.15f, -0.095f), new Vector3(0.015f, 0.3f, 0.015f), new Vector3(-20, 0, 0), eye);
                _anims.Add((t, e) => arm.localRotation = Quaternion.Euler(-10 - e * 35 + Mathf.Sin(t * 1.9f + side) * 6, 0, side * Mathf.Sin(t * 1.4f) * 4));
            }

            // Four walking legs.
            float[] zs = { -0.04f, 0.1f };
            foreach (var z in zs)
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = new Vector3(s * 0.08f, 0.5f, z);
                var knee = new Vector3(s * 0.34f, 0.6f, z * 1.8f);
                var foot = new Vector3(s * 0.42f, 0.0f, z * 2.4f - 0.02f);
                Limb(Root, hip, knee, 0.025f, Arena.Solid(joint));
                Limb(Root, knee, foot, 0.02f, Arena.Solid(chitin));
                Shape(PrimitiveType.Sphere, Root, knee, Vector3.one * 0.05f, Vector3.zero, Arena.Solid(joint));
            }

            if (_boss)
            {
                // Hive Knight: a glowing crest and spines down the back.
                for (int k = 0; k < 3; k++)
                    Shape(PrimitiveType.Cube, head, new Vector3(0, 0.1f + k * 0.02f, 0.02f + k * 0.06f), new Vector3(0.02f, 0.14f - k * 0.03f, 0.05f), new Vector3(-30 - k * 10, 0, 0), eye);
                for (int k = 0; k < 4; k++)
                    Shape(PrimitiveType.Cube, abdomen, new Vector3(0, 0.16f, -0.12f + k * 0.09f), new Vector3(0.03f, 0.1f, 0.03f), new Vector3(-20, 45, 0), eye);
            }

            _anims.Add((t, e) =>
            {
                body.localPosition = new Vector3(0, Mathf.Sin(t * 2.4f) * 0.012f, 0);
                thorax.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.2f) * 3 - e * 8, Mathf.Sin(t * 0.7f) * 5, 0);
                abdomen.localScale = Vector3.one * (1 + Mathf.Sin(t * 2.4f) * 0.03f);
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.9f + 1) * 12, Mathf.Sin(t * 1.3f) * 4);
            });
        }

        // ---------- Stone Golem: a hulking rock body with glowing cracks and orbiting stones ----------

        void BuildGolem()
        {
            var stoneColor = _boss ? Palette.Hex("#5E6168") : Palette.Hex("#7A746C");
            var crackGlow = Color.Lerp(_glow, Palette.Hex("#FDBA74"), 0.65f);
            var stone = Arena.Emissive(stoneColor, crackGlow, _boss ? 2.4f : 1.8f, Arena.StoneTex(), true);
            var dark = Arena.Solid(Palette.Hex("#4A4641"));
            var core = Arena.Emissive(crackGlow, crackGlow, 3f);

            var body = Node(Root, "body", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.15f, 0.2f, 0.02f), new Vector3(0.18f, 0.26f, 0.2f), new Vector3(0, s * 8, s * 4), stone);
                Shape(PrimitiveType.Cube, Root, new Vector3(s * 0.17f, 0.05f, -0.03f), new Vector3(0.24f, 0.1f, 0.3f), new Vector3(0, s * 6, 0), dark);
            }
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.36f, 0.02f), new Vector3(0.42f, 0.14f, 0.28f), Vector3.zero, dark);

            var torso = Node(body, "torso", new Vector3(0, 0.58f, 0.02f));
            Shape(PrimitiveType.Cube, torso, Vector3.zero, new Vector3(0.62f, 0.36f, 0.42f), new Vector3(8, 0, 0), stone);
            Shape(PrimitiveType.Cube, torso, new Vector3(0, 0.12f, 0.12f), new Vector3(0.5f, 0.2f, 0.3f), new Vector3(20, 0, 0), stone);
            var heart = Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.02f, -0.2f), Vector3.one * 0.13f, Vector3.zero, core).transform;

            var head = Node(torso, "head", new Vector3(0, 0.23f, -0.13f));
            Shape(PrimitiveType.Cube, head, Vector3.zero, new Vector3(0.18f, 0.15f, 0.18f), new Vector3(0, 0, 0), stone);
            Shape(PrimitiveType.Cube, head, new Vector3(0, 0.02f, -0.09f), new Vector3(0.13f, 0.025f, 0.02f), Vector3.zero, core);

            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = Node(torso, "shoulder", new Vector3(s * 0.36f, 0.12f, 0));
                Shape(PrimitiveType.Sphere, shoulder, Vector3.zero, new Vector3(0.3f, 0.26f, 0.28f), new Vector3(R(0, 40), R(0, 40), 0), stone);
                Shape(PrimitiveType.Cube, shoulder, new Vector3(s * 0.06f, -0.2f, -0.03f), new Vector3(0.15f, 0.24f, 0.16f), new Vector3(0, 0, s * 8), stone);
                Shape(PrimitiveType.Cube, shoulder, new Vector3(s * 0.08f, -0.42f, -0.07f), new Vector3(0.27f, 0.25f, 0.28f), new Vector3(R(-10, 10), R(0, 30), R(-10, 10)), stone);
                if (_boss)
                    for (int k = 0; k < 2; k++)
                        Shape(PrimitiveType.Cube, shoulder, new Vector3(s * 0.04f, 0.14f, -0.05f + k * 0.1f), new Vector3(0.05f, 0.16f, 0.05f), new Vector3(0, 45, s * -20), core);
                float side = s;
                _anims.Add((t, e) => shoulder.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f + side) * 5 - e * 25, 0, side * (Mathf.Sin(t * 1.1f) * 2)));
            }

            // Stones circle the golem, held by the same force.
            int stones = _boss ? 5 : 3;
            for (int k = 0; k < stones; k++)
            {
                var orbit = Node(Root, "orbit", new Vector3(0, 0.62f, 0));
                var rock = Shape(PrimitiveType.Cube, orbit, new Vector3(0.6f, 0, 0), Vector3.one * R(0.05f, 0.09f), new Vector3(R(0, 90), R(0, 90), R(0, 90)), stone).transform;
                float off = k * 360f / stones, tilt = R(-25, 25), speed = R(25, 45);
                _anims.Add((t, e) =>
                {
                    orbit.localRotation = Quaternion.Euler(tilt, off + t * speed * (1 + e), 0);
                    rock.Rotate(30 * Time.deltaTime, 50 * Time.deltaTime, 0, Space.Self);
                });
            }

            _anims.Add((t, e) =>
            {
                float b = Mathf.Sin(t * 1.3f);
                torso.localPosition = new Vector3(0, 0.58f + b * 0.008f, 0.02f);
                torso.localRotation = Quaternion.Euler(-e * 6, Mathf.Sin(t * 0.6f) * 4, 0);
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.8f + 2) * 10, 0);
                heart.localScale = Vector3.one * 0.13f * (1 + 0.12f * Mathf.Sin(t * 3) + e * 0.25f);
            });
        }

        // ---------- Red Orc: a hunched brute with tusks, spiked pauldrons and a glowing cleaver ----------

        void BuildOrc()
        {
            var skin = Arena.Solid(Palette.Hex("#7C2F24"));
            var skinDark = Arena.Solid(Palette.Hex("#5A2019"));
            var iron = Arena.Solid(Palette.Hex("#2D2826"));
            var leather = Arena.Solid(Palette.Hex("#4A3426"));
            var bone = Arena.Solid(Palette.Hex("#E7DCC4"));
            var eye = Arena.Emissive(Palette.Hex("#FDE68A"), Palette.Hex("#FBBF24"), 3f);
            var edge = Arena.Emissive(_glow, _glow, _boss ? 3.2f : 2.4f);

            var body = Node(Root, "body", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(body, new Vector3(s * 0.12f, 0.38f, 0.02f), new Vector3(s * 0.14f, 0.18f, -0.02f), 0.075f, skinDark);
                Limb(body, new Vector3(s * 0.14f, 0.18f, -0.02f), new Vector3(s * 0.14f, 0.05f, 0), 0.065f, leather);
                Shape(PrimitiveType.Cube, Root, new Vector3(s * 0.14f, 0.035f, -0.04f), new Vector3(0.13f, 0.07f, 0.2f), Vector3.zero, iron);
            }
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.38f, 0.02f), new Vector3(0.36f, 0.1f, 0.24f), Vector3.zero, leather);
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.33f, -0.11f), new Vector3(0.16f, 0.18f, 0.02f), new Vector3(8, 0, 0), iron);

            var torso = Node(body, "torso", new Vector3(0, 0.45f, 0.02f));
            Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.13f, 0), new Vector3(0.48f, 0.34f, 0.34f), new Vector3(14, 0, 0), skin);
            Shape(PrimitiveType.Cube, torso, new Vector3(0, 0.1f, -0.13f), new Vector3(0.34f, 0.04f, 0.1f), new Vector3(-30, 0, 35), leather); // strap

            var head = Node(torso, "head", new Vector3(0, 0.32f, -0.12f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.18f, 0.18f, 0.19f), Vector3.zero, skin);
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.06f, -0.06f), new Vector3(0.16f, 0.08f, 0.12f), Vector3.zero, skinDark); // jaw
            Shape(PrimitiveType.Cube, head, new Vector3(0, 0.04f, -0.08f), new Vector3(0.17f, 0.035f, 0.04f), new Vector3(10, 0, 0), skinDark); // brow
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.045f, 0.015f, -0.09f), new Vector3(0.04f, 0.025f, 0.02f), Vector3.zero, eye);
                Limb(head, new Vector3(s * 0.05f, -0.06f, -0.11f), new Vector3(s * 0.065f, 0.02f, -0.13f), 0.014f, bone); // tusks
                if (_boss) Limb(head, new Vector3(s * 0.07f, 0.06f, 0), new Vector3(s * 0.2f, 0.2f, 0.06f), 0.025f, bone); // horns
            }
            if (_boss) Shape(PrimitiveType.Cube, head, new Vector3(0, 0.08f, 0.01f), new Vector3(0.2f, 0.05f, 0.2f), Vector3.zero, iron);

            // Pauldrons with spikes.
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, torso, new Vector3(s * 0.25f, 0.24f, 0.01f), new Vector3(0.22f, 0.15f, 0.22f), new Vector3(0, 0, s * -15), iron);
                for (int k = 0; k < (_boss ? 3 : 2); k++)
                    Shape(PrimitiveType.Cube, torso, new Vector3(s * (0.27f + k * 0.02f), 0.31f, -0.05f + k * 0.07f), new Vector3(0.03f, 0.09f, 0.03f), new Vector3(0, 45, s * -25), bone);
            }

            // Left arm hangs, fist clenched.
            var left = Node(torso, "left-arm", new Vector3(-0.27f, 0.18f, 0));
            Limb(left, Vector3.zero, new Vector3(-0.08f, -0.2f, -0.02f), 0.06f, skin);
            Limb(left, new Vector3(-0.08f, -0.2f, -0.02f), new Vector3(-0.06f, -0.38f, -0.08f), 0.055f, skin);
            Shape(PrimitiveType.Sphere, left, new Vector3(-0.06f, -0.42f, -0.09f), Vector3.one * 0.1f, Vector3.zero, skinDark);
            Shape(PrimitiveType.Cylinder, left, new Vector3(-0.07f, -0.3f, -0.05f), new Vector3(0.12f, 0.05f, 0.12f), new Vector3(10, 0, 0), leather); // bracer

            // Right arm holds the cleaver up.
            var right = Node(torso, "right-arm", new Vector3(0.27f, 0.18f, 0));
            Limb(right, Vector3.zero, new Vector3(0.1f, -0.18f, -0.04f), 0.06f, skin);
            Limb(right, new Vector3(0.1f, -0.18f, -0.04f), new Vector3(0.1f, -0.1f, -0.22f), 0.055f, skin);
            var hand = Node(right, "hand", new Vector3(0.1f, -0.1f, -0.24f));
            Shape(PrimitiveType.Sphere, hand, Vector3.zero, Vector3.one * 0.095f, Vector3.zero, skinDark);
            var weapon = Node(hand, "cleaver", Vector3.zero);
            weapon.localRotation = Quaternion.Euler(-25, 0, -10);
            Shape(PrimitiveType.Cylinder, weapon, new Vector3(0, 0.02f, 0), new Vector3(0.03f, 0.12f, 0.03f), Vector3.zero, leather);
            float bladeLen = _boss ? 0.5f : 0.4f;
            Shape(PrimitiveType.Cube, weapon, new Vector3(0, 0.14f + bladeLen * 0.5f, -0.04f), new Vector3(0.02f, bladeLen, 0.16f), Vector3.zero, iron);
            Shape(PrimitiveType.Cube, weapon, new Vector3(0, 0.14f + bladeLen * 0.5f, -0.125f), new Vector3(0.025f, bladeLen, 0.018f), Vector3.zero, edge);

            _anims.Add((t, e) =>
            {
                float b = Mathf.Sin(t * 2f);
                torso.localPosition = new Vector3(0, 0.45f + b * 0.008f, 0.02f);
                torso.localRotation = Quaternion.Euler(8 + b * 2 + e * 10, Mathf.Sin(t * 0.7f) * 6 - e * 12, 0);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 4, Mathf.Sin(t * 0.8f + 2) * 12, 0);
                left.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6, 0, -4 + Mathf.Sin(t * 2f) * 2);
                right.localRotation = Quaternion.Euler(-8 - e * 45 + Mathf.Sin(t * 1.5f) * 5, 0, 4);
            });
        }

        // ---------- Rift Imp: a floating horned imp with bat wings, a glowing core and a long tail ----------

        void BuildDemon()
        {
            var skin = Arena.Solid(Palette.Hex("#2E1236"));
            var skinLight = Arena.Solid(Palette.Hex("#4A1D57"));
            var horn = Arena.Solid(Palette.Hex("#D9C9B8"));
            var membrane = Arena.Emissive(Palette.Hex("#3B0F45"), _glow, 0.35f);
            var glow = Arena.Emissive(_glow, _glow, _boss ? 3.4f : 2.6f);
            var eye = Arena.Emissive(Palette.Hex("#FDF4FF"), Palette.Hex("#F0ABFC"), 3.2f);

            var hover = Node(Root, "hover", new Vector3(0, 0.12f, 0));
            var torso = Node(hover, "torso", new Vector3(0, 0.5f, 0));
            Shape(PrimitiveType.Sphere, torso, Vector3.zero, new Vector3(0.28f, 0.34f, 0.24f), new Vector3(10, 0, 0), skin);
            var heart = Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.02f, -0.1f), Vector3.one * 0.09f, Vector3.zero, glow).transform;
            Shape(PrimitiveType.Sphere, torso, new Vector3(0, -0.15f, 0.02f), new Vector3(0.2f, 0.14f, 0.18f), Vector3.zero, skinLight);

            var head = Node(torso, "head", new Vector3(0, 0.27f, -0.04f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.23f, 0.21f, 0.22f), Vector3.zero, skin);
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.05f, -0.1f), new Vector3(0.1f, 0.012f, 0.02f), new Vector3(0, 0, 0), glow); // grin
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.055f, 0.02f, -0.095f), new Vector3(0.05f, 0.035f, 0.02f), new Vector3(0, 0, s * -20), eye);
                Limb(head, new Vector3(s * 0.07f, 0.08f, 0), new Vector3(s * 0.14f, 0.18f, 0.06f), 0.03f, horn);
                Limb(head, new Vector3(s * 0.14f, 0.18f, 0.06f), new Vector3(s * 0.12f, 0.3f, 0.14f), 0.018f, horn);
                Shape(PrimitiveType.Cube, head, new Vector3(s * 0.12f, 0.0f, 0.0f), new Vector3(0.02f, 0.08f, 0.05f), new Vector3(0, 0, s * -50), skinLight); // pointed ears
            }

            // Wings: three bones with a glowing membrane, flapping.
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Node(torso, "wing", new Vector3(s * 0.08f, 0.1f, 0.1f));
                float span = _boss ? 0.62f : 0.48f;
                var tip = new Vector3(s * span, 0.22f, 0.12f);
                Limb(wing, Vector3.zero, tip, 0.02f, skinLight);
                for (int k = 0; k < 3; k++)
                {
                    var end = new Vector3(s * span * (0.5f + k * 0.22f), -0.16f - k * 0.04f, 0.14f);
                    var from = Vector3.Lerp(Vector3.zero, tip, 0.35f + k * 0.3f);
                    Limb(wing, from, end, 0.01f, skinLight);
                }
                var mem = Shape(PrimitiveType.Cube, wing, new Vector3(s * span * 0.5f, 0.0f, 0.13f), new Vector3(span * 0.95f, 0.34f, 0.006f), new Vector3(0, 0, s * 8), membrane);
                float side = s;
                _anims.Add((t, e) =>
                {
                    float flap = Mathf.Sin(t * (5 + e * 5));
                    wing.localRotation = Quaternion.Euler(0, side * (-25 - flap * 30), side * (flap * 12));
                });
            }

            // Thin clawed arms reaching forward.
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = Node(torso, "arm", new Vector3(s * 0.13f, 0.08f, -0.02f));
                Limb(arm, Vector3.zero, new Vector3(s * 0.1f, -0.12f, -0.08f), 0.03f, skin);
                Limb(arm, new Vector3(s * 0.1f, -0.12f, -0.08f), new Vector3(s * 0.08f, -0.04f, -0.22f), 0.025f, skin);
                for (int k = -1; k <= 1; k++)
                    Limb(arm, new Vector3(s * 0.08f, -0.04f, -0.22f), new Vector3(s * 0.08f + k * 0.025f, -0.02f, -0.3f), 0.008f, glow);
                float side = s;
                _anims.Add((t, e) => arm.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f + side) * 10 - e * 30, 0, 0));
            }

            // Short legs tucked under while it floats.
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(torso, new Vector3(s * 0.08f, -0.2f, 0), new Vector3(s * 0.1f, -0.33f, -0.06f), 0.035f, skin);
                Limb(torso, new Vector3(s * 0.1f, -0.33f, -0.06f), new Vector3(s * 0.09f, -0.42f, 0.04f), 0.028f, skin);
            }

            // A tail of beads curling behind, ending in a glowing barb.
            var tail = new List<Transform>();
            Transform prev = torso;
            for (int k = 0; k < 6; k++)
            {
                var seg = Node(prev, "tail", k == 0 ? new Vector3(0, -0.18f, 0.1f) : new Vector3(0, -0.02f, 0.07f));
                Shape(PrimitiveType.Sphere, seg, Vector3.zero, Vector3.one * (0.06f - k * 0.007f), Vector3.zero, k == 5 ? glow : skin);
                tail.Add(seg);
                prev = seg;
            }
            Shape(PrimitiveType.Cube, prev, new Vector3(0, 0.0f, 0.05f), new Vector3(0.05f, 0.012f, 0.07f), new Vector3(0, 45, 0), glow);

            if (_boss)
            {
                // Rift Sovereign: a crown of shards turning above its head.
                var crown = Node(head, "crown", new Vector3(0, 0.22f, 0));
                for (int k = 0; k < 5; k++)
                {
                    float a = k * Mathf.PI * 2 / 5;
                    Shape(PrimitiveType.Cube, crown, new Vector3(Mathf.Cos(a) * 0.13f, 0, Mathf.Sin(a) * 0.13f), new Vector3(0.03f, 0.1f, 0.03f), new Vector3(0, -a * Mathf.Rad2Deg, 15), glow);
                }
                _anims.Add((t, e) => crown.localRotation = Quaternion.Euler(0, t * 60, 0));
            }

            _anims.Add((t, e) =>
            {
                hover.localPosition = new Vector3(0, 0.12f + Mathf.Sin(t * 2.2f) * 0.035f, 0);
                torso.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 4 + e * 12, Mathf.Sin(t * 0.6f) * 8, Mathf.Sin(t * 1.1f) * 3);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 6, Mathf.Sin(t * 0.9f) * 15, Mathf.Sin(t * 1.3f) * 8);
                heart.localScale = Vector3.one * 0.09f * (1 + 0.18f * Mathf.Sin(t * 4) + e * 0.3f);
                for (int k = 0; k < tail.Count; k++)
                    tail[k].localRotation = Quaternion.Euler(-12 + Mathf.Sin(t * 2.5f - k * 0.6f) * 8, Mathf.Sin(t * 1.8f - k * 0.7f) * 18, 0);
            });
        }

        // ---------- building blocks ----------

        static Transform Node(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        Renderer Shape(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Renderers.Add(r);
            return r;
        }

        /// <summary>A round limb from <paramref name="a"/> to <paramref name="b"/> with a ball at the joint end.</summary>
        void Limb(Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
        {
            var d = b - a;
            float len = Mathf.Max(0.001f, d.magnitude);
            var r = Shape(PrimitiveType.Capsule, parent, (a + b) * 0.5f, new Vector3(radius * 2, len * 0.5f + radius, radius * 2), Vector3.zero, mat);
            r.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d / len);
        }

        float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);
    }
}
