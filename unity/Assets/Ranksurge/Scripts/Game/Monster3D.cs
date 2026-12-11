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
        /// <summary>The boss gear DressBoss added (crown, armour, weapon). An Echo's rank fades it in.</summary>
        public readonly List<Renderer> GearRenderers = new List<Renderer>();
        readonly List<System.Action<float, float>> _anims = new List<System.Action<float, float>>();
        readonly Color _glow;
        readonly bool _boss;
        readonly System.Random _rnd;

        public static bool Has(string id) => id == "goblin" || id == "wolf" || id == "ant" || id == "golem" || id == "orc" || id == "demon" || id == "wraith" || id == "drake";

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
                case "goblin": BuildGoblin(); break;
                case "wolf": BuildWolf(); break;
                case "ant": BuildAnt(); break;
                case "golem": BuildGolem(); break;
                case "orc": BuildOrc(); break;
                case "demon": BuildDemon(); break;
                case "wraith": BuildWraith(); break;
                case "drake": BuildDrake(); break;
            }
            if (boss)
            {
                int before = Renderers.Count;
                DressBoss(id);
                GearRenderers.AddRange(Renderers.GetRange(before, Renderers.Count - before));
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

        // ---------- Goblin: a hunched little raider with big ears, a crooked nose and a spiked club ----------

        void BuildGoblin()
        {
            var skin = Arena.Solid(_boss ? Palette.Hex("#4F6B23") : Palette.Hex("#5F8A2C"));
            var skinDark = Arena.Solid(Palette.Hex("#3D5520"));
            var cloth = Arena.Solid(Palette.Hex("#5C4630"));
            var leather = Arena.Solid(Palette.Hex("#3A2A1C"));
            var wood = Arena.Solid(Palette.Hex("#6E4B2A"));
            var bone = Arena.Solid(Palette.Hex("#E3D8BF"));
            var eye = Arena.Emissive(Palette.Hex("#FEF08A"), _glow, 3f);
            var glow = Arena.Emissive(_glow, _glow, _boss ? 3f : 2.2f);

            var body = Node(Root, "body", Vector3.zero);
            // Short bowed legs and big bare feet.
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(body, new Vector3(s * 0.08f, 0.34f, 0.02f), new Vector3(s * 0.13f, 0.18f, -0.03f), 0.05f, skin);
                Limb(body, new Vector3(s * 0.13f, 0.18f, -0.03f), new Vector3(s * 0.11f, 0.04f, 0.01f), 0.045f, skinDark);
                Shape(PrimitiveType.Sphere, Root, new Vector3(s * 0.11f, 0.03f, -0.05f), new Vector3(0.11f, 0.06f, 0.18f), Vector3.zero, skinDark);
                for (int k = -1; k <= 1; k++)
                    Shape(PrimitiveType.Sphere, Root, new Vector3(s * 0.11f + k * 0.03f, 0.025f, -0.14f), Vector3.one * 0.03f, Vector3.zero, bone);
            }
            // Ragged loincloth and belt.
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.36f, 0.01f), new Vector3(0.28f, 0.07f, 0.2f), Vector3.zero, leather);
            var flap = Node(body, "flap", new Vector3(0, 0.34f, -0.1f));
            Shape(PrimitiveType.Cube, flap, new Vector3(0, -0.08f, 0), new Vector3(0.14f, 0.16f, 0.015f), Vector3.zero, cloth);
            Shape(PrimitiveType.Sphere, body, new Vector3(0, 0.36f, -0.1f), Vector3.one * 0.045f, Vector3.zero, bone); // skull buckle

            // Hunched torso with a round belly.
            var torso = Node(body, "torso", new Vector3(0, 0.4f, 0.02f));
            Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.3f, 0.26f), new Vector3(22, 0, 0), skin);
            Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.06f, -0.06f), new Vector3(0.24f, 0.2f, 0.18f), Vector3.zero, skinDark);
            Shape(PrimitiveType.Cube, torso, new Vector3(0.02f, 0.14f, -0.1f), new Vector3(0.05f, 0.34f, 0.02f), new Vector3(20, 0, 38), leather); // strap

            // A big head pushed forward: long nose, wide ears, a toothy grin.
            var head = Node(torso, "head", new Vector3(0, 0.3f, -0.09f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.26f, 0.22f, 0.24f), Vector3.zero, skin);
            Limb(head, new Vector3(0, 0.0f, -0.1f), new Vector3(0, -0.04f, -0.2f), 0.03f, skinDark); // nose
            Shape(PrimitiveType.Cube, head, new Vector3(0, 0.045f, -0.105f), new Vector3(0.2f, 0.03f, 0.04f), new Vector3(12, 0, 0), skinDark); // brow
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.07f, -0.1f), new Vector3(0.14f, 0.025f, 0.02f), Vector3.zero, Arena.Solid(Palette.Hex("#1C140D"))); // mouth
            for (int k = -2; k <= 2; k++)
                Shape(PrimitiveType.Cube, head, new Vector3(k * 0.026f, -0.06f + (k % 2 == 0 ? 0 : -0.01f), -0.112f), new Vector3(0.016f, 0.024f, 0.012f), Vector3.zero, bone);
            var ears = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.06f, 0.01f, -0.1f), new Vector3(0.05f, 0.035f, 0.02f), new Vector3(0, 0, s * -15), eye);
                var ear = Node(head, "ear", new Vector3(s * 0.11f, 0.02f, 0));
                Shape(PrimitiveType.Cube, ear, new Vector3(s * 0.1f, 0.03f, 0.02f), new Vector3(0.2f, 0.06f, 0.012f), new Vector3(0, s * 20, s * 18), skin);
                Shape(PrimitiveType.Cube, ear, new Vector3(s * 0.19f, 0.06f, 0.04f), new Vector3(0.06f, 0.03f, 0.012f), new Vector3(0, s * 20, s * 30), skin);
                if (!_boss) Shape(PrimitiveType.Sphere, ear, new Vector3(s * 0.07f, 0.01f, 0.02f), Vector3.one * 0.02f, Vector3.zero, Arena.Solid(Palette.Hex("#B8A04A"))); // earring
                ears.Add(ear);
            }

            // Long left arm dangling, claws out.
            var left = Node(torso, "left-arm", new Vector3(-0.15f, 0.18f, -0.02f));
            Limb(left, Vector3.zero, new Vector3(-0.08f, -0.16f, -0.04f), 0.035f, skin);
            Limb(left, new Vector3(-0.08f, -0.16f, -0.04f), new Vector3(-0.07f, -0.32f, -0.1f), 0.03f, skin);
            for (int k = -1; k <= 1; k++)
                Limb(left, new Vector3(-0.07f, -0.32f, -0.1f), new Vector3(-0.07f + k * 0.02f, -0.37f, -0.13f), 0.008f, bone);

            // Right arm swings a spiked club.
            var right = Node(torso, "right-arm", new Vector3(0.15f, 0.18f, -0.02f));
            Limb(right, Vector3.zero, new Vector3(0.1f, -0.12f, -0.05f), 0.035f, skin);
            Limb(right, new Vector3(0.1f, -0.12f, -0.05f), new Vector3(0.1f, -0.04f, -0.2f), 0.03f, skin);
            var club = Node(right, "club", new Vector3(0.1f, -0.04f, -0.21f));
            club.localRotation = Quaternion.Euler(-35, 0, -15);
            Shape(PrimitiveType.Cylinder, club, new Vector3(0, 0.12f, 0), new Vector3(0.035f, 0.15f, 0.035f), Vector3.zero, wood);
            float headSize = _boss ? 0.16f : 0.12f;
            Shape(PrimitiveType.Sphere, club, new Vector3(0, 0.3f, 0), new Vector3(headSize, headSize * 1.4f, headSize), Vector3.zero, wood);
            int spikes = _boss ? 8 : 5;
            for (int k = 0; k < spikes; k++)
            {
                float a = k * Mathf.PI * 2 / spikes;
                var dir = new Vector3(Mathf.Cos(a), (k % 2) * 0.6f - 0.3f, Mathf.Sin(a)).normalized;
                Limb(club, new Vector3(0, 0.3f, 0) + dir * headSize * 0.4f, new Vector3(0, 0.3f, 0) + dir * headSize * 0.85f, 0.012f, _boss ? glow : bone);
            }

            if (_boss)
            {
                // Goblin Warlord: a bone crown, a torn cape and a fur collar.
                var crown = Node(head, "crown", new Vector3(0, 0.1f, 0.01f));
                Shape(PrimitiveType.Cylinder, crown, Vector3.zero, new Vector3(0.2f, 0.02f, 0.2f), Vector3.zero, leather);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI * 2 / 6;
                    Shape(PrimitiveType.Cube, crown, new Vector3(Mathf.Cos(a) * 0.09f, 0.05f, Mathf.Sin(a) * 0.09f), new Vector3(0.025f, 0.1f + (k % 2) * 0.05f, 0.025f), new Vector3(0, -a * Mathf.Rad2Deg, 0), k == 4 ? glow : bone);
                }
                Shape(PrimitiveType.Sphere, torso, new Vector3(0, 0.25f, 0.02f), new Vector3(0.34f, 0.1f, 0.28f), Vector3.zero, Arena.Solid(Palette.Hex("#4B3B2F")));
                var cape = Node(torso, "cape", new Vector3(0, 0.25f, 0.12f));
                Shape(PrimitiveType.Cube, cape, new Vector3(0, -0.2f, 0.02f), new Vector3(0.32f, 0.42f, 0.015f), new Vector3(-12, 0, 0), Arena.Solid(Palette.Hex("#6B1F1A")));
                Shape(PrimitiveType.Cube, cape, new Vector3(0, -0.41f, 0.06f), new Vector3(0.3f, 0.02f, 0.016f), new Vector3(-12, 0, 0), glow);
                _anims.Add((t, e) => cape.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f) * 6 + e * 10, 0, Mathf.Sin(t * 1.1f) * 3));
            }

            _anims.Add((t, e) =>
            {
                // Rocks from foot to foot, ears twitching, club raised when it acts.
                float hop = Mathf.Abs(Mathf.Sin(t * 2.6f));
                body.localPosition = new Vector3(0, hop * 0.02f, 0);
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.6f) * 3);
                torso.localRotation = Quaternion.Euler(6 + Mathf.Sin(t * 1.3f) * 3 + e * 10, Mathf.Sin(t * 0.8f) * 8, 0);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * 5, Mathf.Sin(t * 0.9f + 1) * 16, Mathf.Sin(t * 1.2f) * 6);
                for (int i = 0; i < ears.Count; i++)
                {
                    float s = i == 0 ? -1 : 1;
                    float twitch = Mathf.Max(0, Mathf.Sin(t * 0.7f + i * 2.1f) - 0.9f) * 10;
                    ears[i].localRotation = Quaternion.Euler(0, 0, s * (Mathf.Sin(t * 3 + i) * 4 + twitch * 20));
                }
                left.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.6f) * 12, 0, -Mathf.Sin(t * 1.7f) * 5);
                right.localRotation = Quaternion.Euler(-10 - e * 60 + Mathf.Sin(t * 2.2f) * 8, 0, 6);
                flap.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.6f) * 8, 0, 0);
            });
        }

        // ---------- Breach Wolf: a lean, snarling wolf with glowing rift scars, a mane and a waving tail ----------

        void BuildWolf()
        {
            var furC = _boss ? Palette.Hex("#8E949E") : Palette.Hex("#2E2B33");
            var fur = Arena.Emissive(furC, _glow, _boss ? 1.6f : 1.3f, Arena.BandTex(), true);
            var furPlain = Arena.Solid(furC);
            var furDark = Arena.Solid(_boss ? Palette.Hex("#5E636C") : Palette.Hex("#1C1A20"));
            var belly = Arena.Solid(_boss ? Palette.Hex("#C9CDD3") : Palette.Hex("#57515E"));
            var bone = Arena.Solid(Palette.Hex("#F1EADB"));
            var nose = Arena.Solid(Palette.Hex("#0E0D10"));
            var eye = Arena.Emissive(Palette.Hex("#FFF7ED"), _glow, 3.4f);
            var glow = Arena.Emissive(_glow, _glow, _boss ? 3f : 2.4f);

            // Turned a little to one side so the whole body reads from the camera.
            var turn = Node(Root, "turn", Vector3.zero);
            turn.localRotation = Quaternion.Euler(0, (_rnd.Next(2) == 0 ? -1 : 1) * 28, 0);
            var body = Node(turn, "body", Vector3.zero);

            var chest = Node(body, "chest", new Vector3(0, 0.5f, -0.14f));
            Shape(PrimitiveType.Sphere, chest, Vector3.zero, new Vector3(0.3f, 0.34f, 0.36f), Vector3.zero, fur);
            Shape(PrimitiveType.Sphere, chest, new Vector3(0, -0.08f, -0.05f), new Vector3(0.22f, 0.24f, 0.26f), Vector3.zero, belly);
            Limb(body, new Vector3(0, 0.5f, -0.1f), new Vector3(0, 0.47f, 0.24f), 0.13f, fur); // ribs and loin
            var hips = Node(body, "hips", new Vector3(0, 0.49f, 0.27f));
            Shape(PrimitiveType.Sphere, hips, Vector3.zero, new Vector3(0.24f, 0.26f, 0.3f), Vector3.zero, fur);

            // Mane: shaggy tufts round the neck, longer on the alpha.
            int tufts = _boss ? 9 : 6;
            for (int k = 0; k < tufts; k++)
            {
                float a = Mathf.Lerp(-1.6f, 1.6f, k / (float)(tufts - 1));
                var p = new Vector3(Mathf.Sin(a) * 0.14f, 0.1f + Mathf.Cos(a) * 0.08f, -0.06f);
                Shape(PrimitiveType.Sphere, chest, p, new Vector3(0.1f, _boss ? 0.2f : 0.15f, 0.12f), new Vector3(-30, 0, -a * 30), furDark);
            }
            // Spine ridge of raised fur, glowing on the alpha.
            for (int k = 0; k < 5; k++)
                Shape(PrimitiveType.Cube, body, new Vector3(0, 0.64f - k * 0.008f, -0.06f + k * 0.07f), new Vector3(0.025f, 0.07f - k * 0.008f, 0.04f), new Vector3(-35, 0, 0), _boss ? glow : furDark);

            // Neck and head, low and forward like it's about to lunge.
            var neck = Node(chest, "neck", new Vector3(0, 0.08f, -0.14f));
            Limb(neck, Vector3.zero, new Vector3(0, 0.08f, -0.12f), 0.08f, furPlain);
            var head = Node(neck, "head", new Vector3(0, 0.1f, -0.16f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.19f, 0.17f, 0.2f), Vector3.zero, furPlain);
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.02f, -0.13f), new Vector3(0.09f, 0.07f, 0.16f), new Vector3(8, 0, 0), furPlain); // muzzle
            Shape(PrimitiveType.Sphere, head, new Vector3(0, 0.0f, -0.21f), new Vector3(0.045f, 0.035f, 0.035f), Vector3.zero, nose);
            var jaw = Node(head, "jaw", new Vector3(0, -0.06f, -0.04f));
            Shape(PrimitiveType.Cube, jaw, new Vector3(0, -0.005f, -0.09f), new Vector3(0.075f, 0.025f, 0.14f), Vector3.zero, belly);
            Shape(PrimitiveType.Cube, jaw, new Vector3(0, 0.006f, -0.09f), new Vector3(0.06f, 0.01f, 0.12f), Vector3.zero, glow); // glowing throat
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.055f, 0.035f, -0.08f), new Vector3(0.04f, 0.022f, 0.02f), new Vector3(0, s * 25, s * -20), eye);
                // Ears: two thin plates angled back.
                Shape(PrimitiveType.Cube, head, new Vector3(s * 0.06f, 0.1f, 0.02f), new Vector3(0.05f, 0.1f, 0.018f), new Vector3(-20, 0, s * -18), furDark);
                // Fangs, top and bottom.
                float fang = _boss ? 0.06f : 0.045f;
                Limb(head, new Vector3(s * 0.03f, -0.045f, -0.18f), new Vector3(s * 0.028f, -0.045f - fang, -0.18f), 0.007f, bone);
                Limb(jaw, new Vector3(s * 0.028f, 0.005f, -0.14f), new Vector3(s * 0.026f, 0.005f + fang * 0.7f, -0.145f), 0.006f, bone);
                // Rift scars over the eye.
                Shape(PrimitiveType.Cube, head, new Vector3(s * 0.075f, 0.06f, -0.06f), new Vector3(0.008f, 0.06f, 0.008f), new Vector3(0, 0, s * 30), glow);
            }
            if (_boss)
            {
                // Moonfang Alpha: a crescent on the brow.
                var moon = Node(head, "moon", new Vector3(0, 0.085f, -0.07f));
                for (int k = 0; k < 5; k++)
                {
                    float a = Mathf.Lerp(-1.1f, 1.1f, k / 4f);
                    Shape(PrimitiveType.Cube, moon, new Vector3(Mathf.Sin(a) * 0.045f, Mathf.Cos(a) * 0.03f - 0.02f, 0), new Vector3(0.018f, 0.012f, 0.01f), new Vector3(-40, 0, -a * Mathf.Rad2Deg), glow);
                }
            }

            // Four legs with paws; the front pair shifts weight as it stalks.
            var legs = new List<Transform>();
            float[] zs = { -0.2f, 0.32f };
            foreach (var z in zs)
            for (int s = -1; s <= 1; s += 2)
            {
                bool front = z < 0;
                var leg = Node(body, front ? "front-leg" : "back-leg", new Vector3(s * 0.11f, 0.45f, z));
                var knee = front ? new Vector3(0, -0.22f, -0.02f) : new Vector3(0, -0.18f, 0.08f);
                var ankle = front ? new Vector3(0, -0.38f, -0.01f) : new Vector3(0, -0.34f, 0.02f);
                Limb(leg, Vector3.zero, knee, front ? 0.05f : 0.06f, front ? furPlain : fur);
                Limb(leg, knee, ankle, 0.032f, furDark);
                Limb(leg, ankle, new Vector3(0, -0.43f, -0.03f), 0.03f, furDark);
                Shape(PrimitiveType.Sphere, leg, new Vector3(0, -0.44f, -0.05f), new Vector3(0.07f, 0.035f, 0.09f), Vector3.zero, furDark);
                for (int k = -1; k <= 1; k++)
                    Shape(PrimitiveType.Sphere, leg, new Vector3(k * 0.02f, -0.445f, -0.095f), Vector3.one * 0.016f, Vector3.zero, bone);
                legs.Add(leg);
            }

            // A bushy tail of tapering tufts.
            var tail = new List<Transform>();
            Transform prev = hips;
            for (int k = 0; k < 5; k++)
            {
                var seg = Node(prev, "tail", k == 0 ? new Vector3(0, 0.06f, 0.14f) : new Vector3(0, 0.0f, 0.07f));
                Shape(PrimitiveType.Sphere, seg, new Vector3(0, 0, 0.03f), new Vector3(0.09f - k * 0.008f, 0.09f - k * 0.008f, 0.12f), Vector3.zero, k == 4 ? glow : furDark);
                tail.Add(seg);
                prev = seg;
            }

            _anims.Add((t, e) =>
            {
                float breath = Mathf.Sin(t * 2.8f);
                chest.localScale = Vector3.one * (1 + breath * 0.025f);
                body.localPosition = new Vector3(0, breath * 0.006f - e * 0.03f, -e * 0.06f);
                body.localRotation = Quaternion.Euler(e * 6, 0, 0);
                neck.localRotation = Quaternion.Euler(10 + Mathf.Sin(t * 1.1f) * 4 + e * 12, 0, 0);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 5, Mathf.Sin(t * 0.7f + 1) * 18, Mathf.Sin(t * 0.9f) * 6);
                jaw.localRotation = Quaternion.Euler(8 + Mathf.Abs(Mathf.Sin(t * 1.9f)) * 6 + e * 22, 0, 0);
                for (int i = 0; i < legs.Count; i++)
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f + i * 1.7f) * (i < 2 ? 6 : 3) + e * (i < 2 ? -14 : 10), 0, 0);
                for (int k = 0; k < tail.Count; k++)
                    tail[k].localRotation = Quaternion.Euler(-14 + Mathf.Sin(t * 1.5f - k * 0.5f) * 6, Mathf.Sin(t * 3.2f - k * 0.6f) * 16, 0);
            });
        }

        // ---------- Eclipse Wraith: a hooded spectre in a ragged robe, trailing frost ----------

        void BuildWraith()
        {
            var robe = Arena.Solid(Palette.Hex("#1B2236"));
            var robeLight = Arena.Solid(Palette.Hex("#2C3858"));
            var rag = Arena.Emissive(Palette.Hex("#1E2A44"), _glow, 0.45f);
            var hollow = Arena.Solid(Palette.Hex("#04060C"));
            var bone = Arena.Solid(Palette.Hex("#C9D6E8"));
            var eye = Arena.Emissive(Palette.Hex("#F0F9FF"), _glow, 3.6f);
            var glow = Arena.Emissive(_glow, _glow, _boss ? 3.2f : 2.4f);

            var hover = Node(Root, "hover", new Vector3(0, 0.16f, 0));
            var body = Node(hover, "body", Vector3.zero);
            // The robe narrows from a wide hem to the shoulders, stacked in tapering rings.
            for (int k = 0; k < 5; k++)
            {
                float y = 0.12f + k * 0.11f, w = 0.42f - k * 0.055f;
                Shape(PrimitiveType.Cylinder, body, new Vector3(0, y, 0.02f * k), new Vector3(w, 0.06f, w * 0.85f), Vector3.zero, k % 2 == 0 ? robe : robeLight);
            }
            // Ragged strips hanging from the hem, each drifting on its own.
            var rags = new List<Transform>();
            var ragYaw = new List<float>();
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2 / 9 + 0.2f;
                var strip = Node(body, "rag", new Vector3(Mathf.Sin(a) * 0.18f, 0.1f, Mathf.Cos(a) * 0.16f));
                Shape(PrimitiveType.Cube, strip, new Vector3(0, -0.1f, 0), new Vector3(0.07f, R(0.16f, 0.26f), 0.012f), Vector3.zero, rag);
                rags.Add(strip);
                ragYaw.Add(a * Mathf.Rad2Deg);
            }
            // Hood with a dark hollow and two cold eyes.
            var head = Node(body, "head", new Vector3(0, 0.7f, -0.02f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.24f, 0.26f, 0.26f), Vector3.zero, robe);
            Shape(PrimitiveType.Sphere, head, new Vector3(0, 0.07f, 0.03f), new Vector3(0.2f, 0.16f, 0.24f), new Vector3(-20, 0, 0), robeLight); // hood peak
            Shape(PrimitiveType.Sphere, head, new Vector3(0, -0.02f, -0.08f), new Vector3(0.16f, 0.17f, 0.12f), Vector3.zero, hollow);
            for (int s = -1; s <= 1; s += 2)
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.045f, 0.0f, -0.135f), new Vector3(0.04f, 0.022f, 0.02f), new Vector3(0, 0, s * -12), eye);
            // Long arms with bone claws reaching out of the sleeves.
            var arms = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = Node(body, "arm", new Vector3(s * 0.15f, 0.56f, -0.02f));
                Limb(arm, Vector3.zero, new Vector3(s * 0.16f, -0.1f, -0.12f), 0.05f, robeLight);
                Limb(arm, new Vector3(s * 0.16f, -0.1f, -0.12f), new Vector3(s * 0.2f, -0.04f, -0.26f), 0.022f, bone);
                for (int k = -1; k <= 1; k++)
                    Limb(arm, new Vector3(s * 0.2f, -0.04f, -0.26f), new Vector3(s * 0.2f + k * 0.03f, -0.08f, -0.38f), 0.008f, bone);
                arms.Add(arm);
            }
            // Frost shards orbiting the wraith.
            var orbit = Node(body, "orbit", new Vector3(0, 0.45f, 0));
            int shards = _boss ? 7 : 4;
            for (int k = 0; k < shards; k++)
            {
                float a = k * Mathf.PI * 2 / shards;
                Shape(PrimitiveType.Cube, orbit, new Vector3(Mathf.Cos(a) * 0.34f, R(-0.1f, 0.15f), Mathf.Sin(a) * 0.34f), new Vector3(0.04f, 0.09f, 0.04f), new Vector3(45, a * Mathf.Rad2Deg, 45), glow);
            }
            if (_boss)
            {
                // A pale halo behind the hood.
                var halo = Node(head, "halo", new Vector3(0, 0.05f, 0.12f));
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Mathf.PI * 2 / 10;
                    Shape(PrimitiveType.Cube, halo, new Vector3(Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f, 0), new Vector3(0.02f, 0.06f, 0.02f), new Vector3(0, 0, a * Mathf.Rad2Deg - 90), glow);
                }
                _anims.Add((t, e) => halo.localRotation = Quaternion.Euler(0, 0, t * 25));
            }

            _anims.Add((t, e) =>
            {
                hover.localPosition = new Vector3(0, 0.16f + Mathf.Sin(t * 1.6f) * 0.05f, 0);
                body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 4 + e * 14, Mathf.Sin(t * 0.5f) * 10, Mathf.Sin(t * 0.9f) * 4);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6, Mathf.Sin(t * 0.7f) * 14, Mathf.Sin(t * 1.9f) * 7);
                orbit.localRotation = Quaternion.Euler(0, t * (50 + e * 120), 0);
                for (int k = 0; k < rags.Count; k++)
                    rags[k].localRotation = Quaternion.Euler(0, ragYaw[k], 0) * Quaternion.Euler(Mathf.Sin(t * 2.4f + k * 1.3f) * 18, 0, Mathf.Sin(t * 1.7f + k) * 8);
                for (int k = 0; k < arms.Count; k++)
                    arms[k].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f + k * 2) * 10 - e * 35, 0, 0);
            });
        }

        // ---------- Starfall Drake: a winged drake with a glowing throat; the boss wears a black sun ----------

        void BuildDrake()
        {
            var scaleC = _boss ? Palette.Hex("#2B1A14") : Palette.Hex("#3A2418");
            var scales = Arena.Emissive(scaleC, _glow, _boss ? 1.7f : 1.3f, Arena.BandTex(), true);
            var plain = Arena.Solid(scaleC);
            var dark = Arena.Solid(Palette.Hex("#1A0F0B"));
            var belly = Arena.Solid(Palette.Hex("#8A5A3A"));
            var horn = Arena.Solid(Palette.Hex("#E7DCCB"));
            var membrane = Arena.Emissive(Palette.Hex("#4A1E12"), _glow, 0.4f);
            var eye = Arena.Emissive(Palette.Hex("#FFF7ED"), _glow, 3.6f);
            var glow = Arena.Emissive(_glow, _glow, _boss ? 3.4f : 2.6f);

            var turn = Node(Root, "turn", Vector3.zero);
            turn.localRotation = Quaternion.Euler(0, (_rnd.Next(2) == 0 ? -1 : 1) * 30, 0);
            var body = Node(turn, "body", Vector3.zero);

            // Barrel body with a pale belly and a glowing band along the spine.
            var chest = Node(body, "chest", new Vector3(0, 0.42f, -0.08f));
            Shape(PrimitiveType.Sphere, chest, Vector3.zero, new Vector3(0.32f, 0.3f, 0.36f), Vector3.zero, scales);
            Shape(PrimitiveType.Sphere, chest, new Vector3(0, -0.07f, -0.02f), new Vector3(0.24f, 0.2f, 0.3f), Vector3.zero, belly);
            Limb(body, new Vector3(0, 0.42f, -0.05f), new Vector3(0, 0.4f, 0.26f), 0.14f, plain);
            var hips = Node(body, "hips", new Vector3(0, 0.4f, 0.28f));
            Shape(PrimitiveType.Sphere, hips, Vector3.zero, new Vector3(0.26f, 0.26f, 0.28f), Vector3.zero, scales);
            for (int k = 0; k < 5; k++)
                Shape(PrimitiveType.Cube, body, new Vector3(0, 0.58f - k * 0.004f, -0.12f + k * 0.1f), new Vector3(0.03f, 0.07f, 0.05f), new Vector3(-20, 0, 0), horn); // spine ridge

            // Neck curling up and forward, then the head.
            var neck = new List<Transform>();
            Transform prev = chest;
            for (int k = 0; k < 4; k++)
            {
                var seg = Node(prev, "neck", k == 0 ? new Vector3(0, 0.12f, -0.14f) : new Vector3(0, 0.07f, -0.05f));
                Shape(PrimitiveType.Sphere, seg, Vector3.zero, Vector3.one * (0.15f - k * 0.012f), Vector3.zero, k % 2 == 0 ? scales : plain);
                neck.Add(seg);
                prev = seg;
            }
            var head = Node(prev, "head", new Vector3(0, 0.05f, -0.06f));
            Shape(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.16f, 0.13f, 0.2f), Vector3.zero, plain);
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.01f, -0.13f), new Vector3(0.1f, 0.07f, 0.14f), Vector3.zero, plain); // snout
            var jaw = Node(head, "jaw", new Vector3(0, -0.05f, -0.04f));
            Shape(PrimitiveType.Cube, jaw, new Vector3(0, -0.01f, -0.09f), new Vector3(0.09f, 0.03f, 0.15f), Vector3.zero, dark);
            Shape(PrimitiveType.Cube, head, new Vector3(0, -0.045f, -0.13f), new Vector3(0.07f, 0.012f, 0.12f), Vector3.zero, glow); // ember in the mouth
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.06f, 0.035f, -0.07f), new Vector3(0.04f, 0.025f, 0.03f), new Vector3(0, 0, s * -15), eye);
                Limb(head, new Vector3(s * 0.05f, 0.06f, 0.04f), new Vector3(s * 0.1f, 0.14f, 0.16f), 0.022f, horn);
                Limb(head, new Vector3(s * 0.1f, 0.14f, 0.16f), new Vector3(s * 0.09f, 0.18f, 0.26f), 0.012f, horn);
            }

            // Wings: bones with a glowing membrane, half folded and flexing.
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Node(chest, "wing", new Vector3(s * 0.12f, 0.14f, 0.04f));
                float span = _boss ? 0.78f : 0.6f;
                var tip = new Vector3(s * span, 0.34f, 0.18f);
                Limb(wing, Vector3.zero, tip, 0.025f, plain);
                for (int k = 0; k < 3; k++)
                {
                    var from = Vector3.Lerp(Vector3.zero, tip, 0.4f + k * 0.28f);
                    var end = new Vector3(s * span * (0.45f + k * 0.2f), -0.12f - k * 0.03f, 0.26f + k * 0.04f);
                    Limb(wing, from, end, 0.012f, plain);
                }
                Shape(PrimitiveType.Cube, wing, new Vector3(s * span * 0.52f, 0.08f, 0.2f), new Vector3(span * 0.98f, 0.36f, 0.006f), new Vector3(-10, s * -20, s * 10), membrane);
                float side = s;
                _anims.Add((t, e) =>
                {
                    float flap = Mathf.Sin(t * (2.2f + e * 4));
                    wing.localRotation = Quaternion.Euler(0, side * (-35 - flap * 18), side * (flap * 14 + e * 18));
                });
            }

            // Four clawed legs.
            var legs = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                int s = i % 2 == 0 ? -1 : 1;
                bool front = i < 2;
                var leg = Node(front ? chest : hips, "leg", new Vector3(s * 0.14f, -0.08f, front ? -0.04f : 0.02f));
                Limb(leg, Vector3.zero, new Vector3(s * 0.04f, -0.18f, front ? -0.04f : 0.06f), 0.06f, scales);
                Limb(leg, new Vector3(s * 0.04f, -0.18f, front ? -0.04f : 0.06f), new Vector3(s * 0.04f, -0.32f, -0.02f), 0.04f, plain);
                for (int k = -1; k <= 1; k++)
                    Limb(leg, new Vector3(s * 0.04f, -0.32f, -0.02f), new Vector3(s * 0.04f + k * 0.03f, -0.34f, -0.09f), 0.01f, horn);
                legs.Add(leg);
            }

            // Tail sweeping behind, ending in a glowing spade.
            var tail = new List<Transform>();
            prev = hips;
            for (int k = 0; k < 7; k++)
            {
                var seg = Node(prev, "tail", k == 0 ? new Vector3(0, 0.02f, 0.2f) : new Vector3(0, -0.012f, 0.08f));
                Shape(PrimitiveType.Sphere, seg, Vector3.zero, Vector3.one * (0.12f - k * 0.013f), Vector3.zero, k % 2 == 0 ? scales : plain);
                tail.Add(seg);
                prev = seg;
            }
            Shape(PrimitiveType.Cube, prev, new Vector3(0, 0, 0.06f), new Vector3(0.09f, 0.012f, 0.09f), new Vector3(0, 45, 0), glow);

            Transform sun = null;
            if (_boss)
            {
                // Eclipse Wyrm: a small black sun with a burning corona floats over its head.
                sun = Node(head, "black-sun", new Vector3(0, 0.3f, 0.12f));
                Shape(PrimitiveType.Sphere, sun, Vector3.zero, Vector3.one * 0.13f, Vector3.zero, Arena.Solid(Palette.Hex("#020203")));
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI * 2 / 12;
                    Shape(PrimitiveType.Cube, sun, new Vector3(Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.09f, 0.01f), new Vector3(0.018f, k % 2 == 0 ? 0.07f : 0.045f, 0.01f), new Vector3(0, 0, a * Mathf.Rad2Deg - 90), glow);
                }
            }

            _anims.Add((t, e) =>
            {
                body.localPosition = new Vector3(0, Mathf.Sin(t * 1.6f) * 0.008f, 0);
                chest.localScale = Vector3.one * (1 + Mathf.Sin(t * 1.6f) * 0.02f);
                for (int k = 0; k < neck.Count; k++)
                    neck[k].localRotation = Quaternion.Euler(-8 + Mathf.Sin(t * 1.2f - k * 0.5f) * 5 + e * 8, Mathf.Sin(t * 0.7f - k * 0.4f) * 9, 0);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * 5 - e * 10, Mathf.Sin(t * 0.8f + 1) * 12, Mathf.Sin(t * 1.1f) * 5);
                jaw.localRotation = Quaternion.Euler(6 + Mathf.Abs(Mathf.Sin(t * 1.4f)) * 6 + e * 26, 0, 0);
                for (int i = 0; i < legs.Count; i++)
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f + i * 1.7f) * 4 + e * (i < 2 ? -12 : 8), 0, 0);
                for (int k = 0; k < tail.Count; k++)
                    tail[k].localRotation = Quaternion.Euler(-6 + Mathf.Sin(t * 1.3f - k * 0.5f) * 6, Mathf.Sin(t * 2.2f - k * 0.6f) * 14, 0);
                if (sun != null) sun.localRotation = Quaternion.Euler(0, 0, t * 30);
            });
        }

        // ---------- boss gear: each boss gets its own crown, weapon and aura, not just a bigger body ----------

        /// <summary>The model's size in its own (unscaled) space, after it was built.</summary>
        Bounds LocalBounds()
        {
            var b = new Bounds(Vector3.up * 0.5f, Vector3.zero);
            bool first = true;
            foreach (var r in Renderers)
            {
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = Root.InverseTransformPoint(c);
                    if (first) { b = new Bounds(lp, Vector3.zero); first = false; } else b.Encapsulate(lp);
                }
            }
            return b;
        }

        void DressBoss(string id)
        {
            var bb = LocalBounds();
            float top = bb.max.y, w = Mathf.Max(0.3f, bb.size.x);
            var gold = Arena.Emissive(Palette.Hex("#3A2A10"), Palette.Hex("#F5B83D"), 2.6f);
            var iron = Arena.Solid(Palette.Hex("#3B3F47"));
            var glowMat = Arena.Emissive(_glow, _glow, 3.4f);
            var crownAt = new Vector3(bb.center.x, top + 0.02f, bb.center.z + bb.extents.z * 0.15f);

            // Every boss: a turning rune ring on the ground and a soft column of light.
            var aura = Node(Root, "boss-aura", new Vector3(bb.center.x, 0.012f, bb.center.z));
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f * Mathf.Deg2Rad;
                Shape(PrimitiveType.Cube, aura, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (w * 0.75f), new Vector3(0.12f, 0.01f, 0.03f), new Vector3(0, -k * 36f, 0), glowMat);
            }
            _anims.Add((t, e) => aura.localRotation = Quaternion.Euler(0, t * (20 + e * 60), 0));

            switch (id)
            {
                case "goblin": // Goblin Warlord: spiked iron crown, a planted cleaver and a war banner.
                    Crown(crownAt, 0.16f, 6, 0.09f, iron, gold);
                    Cleaver(new Vector3(bb.max.x + 0.12f, 0, bb.center.z), 0.55f, iron, glowMat);
                    Banner(new Vector3(bb.min.x - 0.1f, 0, bb.center.z + 0.1f), top + 0.25f, Palette.Hex("#7F1D1D"), gold);
                    break;
                case "wolf": // Moonfang Alpha: a glowing crescent moon behind the head and a mantle of bone spikes.
                    Halo(crownAt + new Vector3(0, -0.04f, 0.12f), 0.22f, glowMat, true);
                    for (int k = -2; k <= 2; k++)
                        Shape(PrimitiveType.Capsule, Root, new Vector3(bb.center.x + k * 0.07f, top - 0.08f, bb.center.z + 0.05f), new Vector3(0.03f, 0.11f - Mathf.Abs(k) * 0.02f, 0.03f), new Vector3(-25, 0, k * 12), Arena.Solid(Palette.Hex("#E7E0D0")));
                    break;
                case "ant": // Hive Knight: a tall queen's crest, a lance and a round chitin shield.
                    for (int k = -3; k <= 3; k++)
                        Shape(PrimitiveType.Cube, Root, crownAt + new Vector3(k * 0.035f, 0.08f - Mathf.Abs(k) * 0.02f, 0), new Vector3(0.022f, 0.2f - Mathf.Abs(k) * 0.03f, 0.022f), new Vector3(0, 0, -k * 9), gold);
                    Lance(new Vector3(bb.max.x + 0.1f, 0, bb.center.z - 0.05f), top + 0.3f, iron, glowMat);
                    Shape(PrimitiveType.Cylinder, Root, new Vector3(bb.min.x - 0.05f, bb.center.y, bb.center.z - 0.1f), new Vector3(0.32f, 0.02f, 0.32f), new Vector3(90, 0, 0), Arena.Emissive(Palette.Hex("#1F2A12"), _glow, 1.8f, Arena.BandTex(), true));
                    break;
                case "golem": // Iron Colossus: steel spikes on top and chains with glowing links circling it.
                    for (int k = 0; k < 5; k++)
                        Shape(PrimitiveType.Cube, Root, crownAt + new Vector3((k - 2) * 0.08f, 0.04f, R(-0.04f, 0.04f)), new Vector3(0.035f, 0.18f + R(0, 0.08f), 0.035f), new Vector3(R(-15, 15), 45, R(-15, 15)), iron);
                    var chains = Node(Root, "chains", new Vector3(bb.center.x, bb.center.y, bb.center.z));
                    for (int k = 0; k < 14; k++)
                    {
                        float a = k / 14f * Mathf.PI * 2;
                        Shape(PrimitiveType.Cube, chains, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (w * 0.62f), new Vector3(0.05f, 0.03f, 0.08f), new Vector3(0, -a * Mathf.Rad2Deg, k % 2 == 0 ? 0 : 90), k % 3 == 0 ? glowMat : iron);
                    }
                    _anims.Add((t, e) => chains.localRotation = Quaternion.Euler(12 * Mathf.Sin(t * 0.7f), t * 25, 8));
                    break;
                case "orc": // Crimson Warlord: a war banner and twin axes planted beside it.
                    Banner(new Vector3(bb.min.x - 0.12f, 0, bb.center.z + 0.08f), top + 0.3f, Palette.Hex("#991B1B"), glowMat);
                    Cleaver(new Vector3(bb.max.x + 0.1f, 0, bb.center.z - 0.08f), 0.5f, iron, glowMat);
                    Cleaver(new Vector3(bb.max.x + 0.22f, 0, bb.center.z + 0.06f), 0.45f, iron, glowMat);
                    break;
                case "demon": // Rift Sovereign: a crown of rift shards floating and turning over its head.
                    var shards = Node(Root, "rift-crown", crownAt + Vector3.up * 0.12f);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k / 7f * Mathf.PI * 2;
                        Shape(PrimitiveType.Cube, shards, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.14f, new Vector3(0.03f, 0.12f, 0.03f), new Vector3(0, -a * Mathf.Rad2Deg, 18), glowMat);
                    }
                    _anims.Add((t, e) => { shards.localRotation = Quaternion.Euler(0, t * 50, 0); shards.localPosition = crownAt + Vector3.up * (0.12f + Mathf.Sin(t * 2) * 0.02f); });
                    break;
                case "drake": // Eclipse Wyrm: an eclipse halo, a dark disc with a burning rim, and drifting star shards.
                    Halo(crownAt + new Vector3(0, 0.02f, 0.18f), 0.3f, glowMat, false);
                    Shape(PrimitiveType.Cylinder, Root, crownAt + new Vector3(0, 0.02f, 0.2f), new Vector3(0.5f, 0.01f, 0.5f), new Vector3(90, 0, 0), Arena.Solid(Palette.Hex("#0B0A12")));
                    var stars = Node(Root, "stars", bb.center);
                    for (int k = 0; k < 6; k++)
                        Shape(PrimitiveType.Sphere, stars, new Vector3(R(-1, 1), R(-0.4f, 0.6f), R(-1, 1)).normalized * (w * 0.7f), Vector3.one * 0.035f, Vector3.zero, gold);
                    _anims.Add((t, e) => stars.localRotation = Quaternion.Euler(0, -t * 18, 0));
                    break;
                default:
                    Crown(crownAt, 0.14f, 5, 0.08f, iron, gold);
                    break;
            }
        }

        void Crown(Vector3 at, float radius, int points, float spike, Material band, Material tips)
        {
            var c = Node(Root, "crown", at);
            Shape(PrimitiveType.Cylinder, c, Vector3.zero, new Vector3(radius * 2, 0.02f, radius * 2), Vector3.zero, band);
            for (int k = 0; k < points; k++)
            {
                float a = k / (float)points * Mathf.PI * 2;
                Shape(PrimitiveType.Cube, c, new Vector3(Mathf.Cos(a) * radius, spike * 0.5f, Mathf.Sin(a) * radius), new Vector3(0.025f, spike, 0.025f), new Vector3(0, -a * Mathf.Rad2Deg, 0), tips);
            }
        }

        void Halo(Vector3 at, float radius, Material mat, bool crescent)
        {
            var h = Node(Root, "halo", at);
            int n = 22;
            for (int k = 0; k < n; k++)
            {
                if (crescent && k > n * 0.62f) break;
                float a = k / (float)n * Mathf.PI * 2 + (crescent ? 0.6f : 0);
                Shape(PrimitiveType.Cube, h, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius, new Vector3(0.06f, 0.03f, 0.02f), new Vector3(0, 0, a * Mathf.Rad2Deg + 90), mat);
            }
            _anims.Add((t, e) => h.localRotation = Quaternion.Euler(0, 0, crescent ? Mathf.Sin(t) * 6 : t * 15));
        }

        void Cleaver(Vector3 at, float height, Material metal, Material edge)
        {
            var c = Node(Root, "cleaver", at);
            c.localRotation = Quaternion.Euler(0, 0, -8);
            Shape(PrimitiveType.Cube, c, new Vector3(0, height * 0.35f, 0), new Vector3(0.03f, height * 0.7f, 0.03f), Vector3.zero, Arena.Solid(Palette.Hex("#4A3524")));
            Shape(PrimitiveType.Cube, c, new Vector3(0.06f, height * 0.78f, 0), new Vector3(0.14f, height * 0.42f, 0.015f), Vector3.zero, metal);
            Shape(PrimitiveType.Cube, c, new Vector3(0.13f, height * 0.78f, 0), new Vector3(0.012f, height * 0.42f, 0.02f), Vector3.zero, edge);
        }

        void Lance(Vector3 at, float height, Material metal, Material tip)
        {
            var l = Node(Root, "lance", at);
            Shape(PrimitiveType.Cylinder, l, new Vector3(0, height * 0.5f, 0), new Vector3(0.03f, height * 0.5f, 0.03f), Vector3.zero, metal);
            Shape(PrimitiveType.Cube, l, new Vector3(0, height + 0.06f, 0), new Vector3(0.04f, 0.14f, 0.04f), new Vector3(0, 45, 0), tip);
        }

        void Banner(Vector3 at, float height, Color cloth, Material trim)
        {
            var b = Node(Root, "banner", at);
            Shape(PrimitiveType.Cylinder, b, new Vector3(0, height * 0.5f, 0), new Vector3(0.025f, height * 0.5f, 0.025f), Vector3.zero, Arena.Solid(Palette.Hex("#2A2118")));
            var flag = Node(b, "flag", new Vector3(0, height - 0.02f, 0));
            Shape(PrimitiveType.Cube, flag, new Vector3(0.11f, -0.14f, 0), new Vector3(0.2f, 0.28f, 0.01f), Vector3.zero, Arena.Solid(cloth));
            Shape(PrimitiveType.Cube, flag, new Vector3(0.11f, -0.14f, -0.008f), new Vector3(0.06f, 0.06f, 0.006f), new Vector3(0, 0, 45), trim);
            float ph = R(0, 6);
            _anims.Add((t, e) => flag.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 2.2f + ph) * 14, 0));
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
