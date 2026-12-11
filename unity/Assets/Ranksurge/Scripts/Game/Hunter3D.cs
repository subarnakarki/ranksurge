using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Real 3D hunters for the arena, built from simple shapes like <see cref="Monster3D"/>
    /// and lit by the arena's sun, lamps and fog. Built one unit tall with the face toward
    /// local -Z, then scaled to the unit's height. Each hunter has a small idle animation
    /// (breathing, swaying cloth and weapon, a pulsing glow).
    ///
    /// Kai is the first: his look follows the approved character sheet and the palette in
    /// his Creation Record - tousled dark hair with amber fringe, amber-gold eyes, the
    /// Breach Ember scarf, a weathered olive-grey jacket worn open over a charcoal base
    /// layer, cargo trousers with knee guards, strapped boots, fingerless gloves and
    /// bandaged forearms, his hunter license at his hip, and the chain blade in his right
    /// hand with the Surge Gold chain wrapped to his left wrist.
    ///
    /// Equipment plan: every hunter exposes named attachment sockets (see <see cref="Sockets"/>)
    /// - weaponR/weaponL at the hands, head, chest, back, wristL/wristR, hipL/hipR - as plain
    /// Transforms the rig animates. Weapons are built as separate attachable pieces parented to
    /// a socket, never fused into the body, so an equipped weapon can later be swapped in
    /// battles by clearing the socket and attaching the new piece. Gear-ish pieces (scarf,
    /// jacket, gloves, boots, license) are grouped under named nodes the same way, so equipped
    /// gear can later replace or tint them by rarity without touching the rig or animations.
    /// </summary>
    public sealed class Hunter3D
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        /// <summary>Named attachment sockets for weapons and gear, animated by the rig.</summary>
        public readonly Dictionary<string, Transform> Sockets = new Dictionary<string, Transform>();
        readonly List<System.Action<float, float>> _anims = new List<System.Action<float, float>>();
        readonly Color _glow;

        public static bool Has(string id) => id == "kai";

        public Hunter3D(Transform parent, string id, Color glow, float height)
        {
            _glow = glow;
            Root = new GameObject("model-" + id).transform;
            Root.SetParent(parent, false);
            Root.localScale = Vector3.one * height;
            if (id == "kai") BuildKai();
        }

        /// <summary>Plays the idle animation. <paramref name="energy"/> is 1 while the hunter is acting.</summary>
        public void Tick(float t, float energy)
        {
            for (int i = 0; i < _anims.Count; i++) _anims[i](t, energy);
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);

        // ---------- Kai: chain blade, Breach Ember scarf, the surge chain on his wrist ----------

        void BuildKai()
        {
            var hair = Arena.Solid(Palette.Hex("#2E2A26"));
            var fringe = Arena.Solid(Palette.Hex("#8A5A2B"));
            var skin = Arena.Solid(Palette.Hex("#E8C39A"));
            var eye = Arena.Emissive(Palette.Hex("#FFF1C2"), Palette.Hex("#F5B83D"), 2.6f);
            var scarf = Arena.Solid(Palette.Hex("#A8432F"));      // Breach Ember
            var jacket = Arena.Solid(Palette.Hex("#59606B"));     // weathered olive-grey canvas
            var jacketDark = Arena.Solid(Palette.Hex("#454B54"));
            var baseLayer = Arena.Solid(Palette.Hex("#1E1A17"));  // charcoal
            var trousers = Arena.Solid(Palette.Hex("#2B2D31"));
            var leather = Arena.Solid(Palette.Hex("#5A4230"));
            var boot = Arena.Solid(Palette.Hex("#3A332C"));
            var bandage = Arena.Solid(Palette.Hex("#CBB99B"));
            var steel = Arena.Solid(Palette.Hex("#9AA3AD"));
            var steelDark = Arena.Solid(Palette.Hex("#565E66"));
            var chainGlow = Arena.Emissive(Palette.Hex("#F5B83D"), Palette.Hex("#F5B83D"), 2.2f); // Surge Gold
            var tag = Arena.Emissive(Palette.Hex("#E8D9A8"), _glow, 0.7f);

            var body = Node(Root, "body", Vector3.zero);
            Sockets["chest"] = Node(body, "socket-chest", new Vector3(0, 0.72f, -0.1f));
            Sockets["back"] = Node(body, "socket-back", new Vector3(0, 0.72f, 0.12f));
            Sockets["hipL"] = Node(body, "socket-hipL", new Vector3(-0.16f, 0.52f, 0));
            Sockets["hipR"] = Node(body, "socket-hipR", new Vector3(0.16f, 0.52f, 0));

            // Legs: cargo trousers, knee guards, straps, strapped combat boots.
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = new Vector3(s * 0.075f, 0.50f, 0);
                var knee = new Vector3(s * 0.085f, 0.28f, -0.01f);
                var ankle = new Vector3(s * 0.09f, 0.09f, 0);
                Limb(body, hip, knee, 0.062f, trousers);
                Limb(body, knee, ankle, 0.048f, trousers);
                Shape(PrimitiveType.Sphere, body, knee + new Vector3(0, 0, -0.045f), new Vector3(0.11f, 0.13f, 0.05f), Vector3.zero, jacketDark); // knee guard
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.085f, 0.38f, -0.055f), new Vector3(0.13f, 0.025f, 0.02f), Vector3.zero, leather); // thigh strap
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.15f, 0.42f, 0), new Vector3(0.045f, 0.11f, 0.09f), Vector3.zero, trousers); // cargo pocket
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.09f, 0.045f, -0.015f), new Vector3(0.095f, 0.09f, 0.13f), Vector3.zero, boot);
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.09f, 0.025f, -0.095f), new Vector3(0.09f, 0.05f, 0.07f), Vector3.zero, boot); // toe
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.09f, 0.085f, -0.01f), new Vector3(0.105f, 0.022f, 0.14f), Vector3.zero, leather); // boot strap
                Shape(PrimitiveType.Cube, body, new Vector3(s * 0.145f, 0.085f, -0.01f), new Vector3(0.015f, 0.03f, 0.05f), Vector3.zero, steelDark); // boot buckle
            }

            // Hips, belts and pouches, license tag at the left hip.
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.52f, 0), new Vector3(0.24f, 0.11f, 0.15f), Vector3.zero, trousers);
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.565f, 0), new Vector3(0.255f, 0.04f, 0.165f), Vector3.zero, leather);
            Shape(PrimitiveType.Cube, body, new Vector3(0, 0.565f, -0.088f), new Vector3(0.055f, 0.032f, 0.012f), Vector3.zero, steelDark); // buckle
            Shape(PrimitiveType.Cube, body, new Vector3(0.145f, 0.52f, 0.02f), new Vector3(0.06f, 0.1f, 0.1f), Vector3.zero, leather); // pouch
            Shape(PrimitiveType.Cube, body, new Vector3(-0.145f, 0.52f, 0.03f), new Vector3(0.06f, 0.1f, 0.09f), Vector3.zero, leather);
            var license = Node(body, "license", new Vector3(-0.11f, 0.53f, -0.085f));
            Shape(PrimitiveType.Cube, license, new Vector3(0, -0.045f, 0), new Vector3(0.045f, 0.065f, 0.01f), Vector3.zero, tag);

            // Torso: charcoal base layer, the jacket worn open over it.
            var chest = Node(body, "chest", new Vector3(0, 0.56f, 0));
            Shape(PrimitiveType.Capsule, chest, new Vector3(0, 0.13f, 0), new Vector3(0.23f, 0.17f, 0.16f), Vector3.zero, baseLayer);
            Shape(PrimitiveType.Cube, chest, new Vector3(0, 0.14f, 0.075f), new Vector3(0.27f, 0.3f, 0.05f), Vector3.zero, jacket); // jacket back
            for (int s = -1; s <= 1; s += 2)
            {
                // Open front panels, angled away from the chest.
                Shape(PrimitiveType.Cube, chest, new Vector3(s * 0.105f, 0.13f, -0.055f), new Vector3(0.11f, 0.3f, 0.035f), new Vector3(0, s * -22, s * 4), jacket);
                Shape(PrimitiveType.Cube, chest, new Vector3(s * 0.13f, 0.02f, -0.04f), new Vector3(0.09f, 0.07f, 0.03f), new Vector3(0, s * -18, 0), jacketDark); // worn hem
                Shape(PrimitiveType.Sphere, chest, new Vector3(s * 0.155f, 0.255f, 0), new Vector3(0.13f, 0.09f, 0.14f), Vector3.zero, jacket); // shoulder padding
                Shape(PrimitiveType.Cube, chest, new Vector3(s * 0.12f, 0.19f, -0.078f), new Vector3(0.055f, 0.07f, 0.012f), new Vector3(0, s * -22, s * 6), jacketDark); // worn patch
            }

            // Arms: jacket sleeves rolled to the elbow, bandaged forearms, fingerless gloves.
            var arms = new List<Transform>();
            var wrists = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; // left, then right
                var arm = Node(chest, i == 0 ? "arm-l" : "arm-r", new Vector3(s * 0.17f, 0.24f, 0));
                var elbow = new Vector3(s * 0.055f, -0.17f, -0.02f);
                var wrist = new Vector3(s * 0.07f, -0.33f, -0.07f);
                Limb(arm, Vector3.zero, elbow, 0.052f, jacket);
                Shape(PrimitiveType.Sphere, arm, elbow, Vector3.one * 0.095f, Vector3.zero, jacketDark); // rolled cuff
                Limb(arm, elbow, wrist, 0.038f, bandage);
                Shape(PrimitiveType.Cube, arm, wrist + new Vector3(0, -0.045f, -0.01f), new Vector3(0.065f, 0.1f, 0.075f), new Vector3(12, 0, s * 6), baseLayer); // glove
                Shape(PrimitiveType.Cube, arm, wrist + new Vector3(s * -0.035f, -0.055f, -0.045f), new Vector3(0.03f, 0.07f, 0.035f), new Vector3(20, 0, s * -18), skin); // thumb
                wrists[i] = new Vector3(s * 0.24f, 0.47f, -0.07f);
                Sockets[i == 0 ? "wristL" : "wristR"] = Node(arm, i == 0 ? "socket-wristL" : "socket-wristR", wrist);
                Sockets[i == 0 ? "weaponL" : "weaponR"] = Node(arm, i == 0 ? "socket-weaponL" : "socket-weaponR", wrist + new Vector3(0, -0.05f, -0.01f));
                arms.Add(arm);
            }

            // Head: tousled dark hair with amber fringe, glowing amber-gold eyes.
            var head = Node(chest, "head", new Vector3(0, 0.34f, 0));
            Sockets["head"] = Node(head, "socket-head", new Vector3(0, 0.16f, 0));
            Shape(PrimitiveType.Capsule, head, new Vector3(0, -0.015f, 0), new Vector3(0.07f, 0.045f, 0.07f), Vector3.zero, skin); // neck
            Shape(PrimitiveType.Sphere, head, new Vector3(0, 0.065f, -0.005f), new Vector3(0.145f, 0.165f, 0.15f), Vector3.zero, skin);
            Shape(PrimitiveType.Sphere, head, new Vector3(0, 0.105f, 0.018f), new Vector3(0.165f, 0.15f, 0.165f), Vector3.zero, hair); // hair mass
            for (int k = -2; k <= 2; k++)
            {
                // Tousled spikes swept back, amber at the fringe tips.
                Shape(PrimitiveType.Cube, head, new Vector3(k * 0.038f, 0.175f, 0.01f - Mathf.Abs(k) * 0.012f),
                    new Vector3(0.04f, 0.1f, 0.045f), new Vector3(-28 - Mathf.Abs(k) * 6, 0, k * -16), hair);
                Shape(PrimitiveType.Cube, head, new Vector3(k * 0.04f, 0.135f, -0.068f),
                    new Vector3(0.038f, 0.075f, 0.03f), new Vector3(14, 0, k * -10), k == 0 || k == 2 ? fringe : hair);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(PrimitiveType.Sphere, head, new Vector3(s * 0.032f, 0.07f, -0.072f), new Vector3(0.026f, 0.02f, 0.014f), Vector3.zero, eye);
                Shape(PrimitiveType.Cube, head, new Vector3(s * 0.078f, 0.045f, 0.005f), new Vector3(0.035f, 0.11f, 0.06f), new Vector3(0, 0, s * 8), hair); // side hair
            }

            // Breach Ember scarf: a wrapped ring with a hanging tail that sways.
            var scarfRing = Node(chest, "scarf", new Vector3(0, 0.295f, -0.005f));
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2 / 8;
                Shape(PrimitiveType.Cube, scarfRing, new Vector3(Mathf.Sin(a) * 0.085f, Mathf.Cos(a * 2) * 0.008f, Mathf.Cos(a) * 0.075f),
                    new Vector3(0.075f, 0.055f, 0.05f), new Vector3(0, a * Mathf.Rad2Deg, 0), scarf);
            }
            var scarfTail = Node(scarfRing, "scarf-tail", new Vector3(0.055f, -0.02f, -0.075f));
            Shape(PrimitiveType.Cube, scarfTail, new Vector3(0, -0.09f, 0), new Vector3(0.075f, 0.19f, 0.025f), new Vector3(6, 0, -5), scarf);
            Shape(PrimitiveType.Cube, scarfTail, new Vector3(0.012f, -0.2f, 0.008f), new Vector3(0.065f, 0.07f, 0.022f), new Vector3(12, 0, -9), scarf);
            for (int k = -1; k <= 1; k++)
                Shape(PrimitiveType.Cube, scarfTail, new Vector3(0.012f + k * 0.022f, -0.255f, 0.012f), new Vector3(0.012f, 0.045f, 0.012f), new Vector3(16, 0, -9 + k * 7), scarf); // fringe

            // Chain blade in the right hand: a heavy single-edged cleaver, swivel ring at the pommel.
            // Separate attachable piece on the weapon socket: clear Sockets["weaponR"] and
            // attach another piece to swap the equipped weapon without touching the rig.
            var weapon = Node(Sockets["weaponR"], "chain-blade", new Vector3(0, 0.01f, -0.01f));
            Shape(PrimitiveType.Capsule, weapon, new Vector3(0, 0.01f, 0), new Vector3(0.038f, 0.07f, 0.038f), new Vector3(18, 0, -8), leather); // grip
            Shape(PrimitiveType.Cube, weapon, new Vector3(0.012f, -0.055f, -0.012f), new Vector3(0.085f, 0.02f, 0.045f), new Vector3(18, 0, -8), steelDark); // guard
            Shape(PrimitiveType.Cube, weapon, new Vector3(0.035f, -0.2f, -0.045f), new Vector3(0.085f, 0.27f, 0.018f), new Vector3(18, 0, -10), steel); // blade
            Shape(PrimitiveType.Cube, weapon, new Vector3(0.055f, -0.335f, -0.085f), new Vector3(0.07f, 0.07f, 0.016f), new Vector3(18, 0, -38), steel); // clipped tip
            Shape(PrimitiveType.Cube, weapon, new Vector3(-0.028f, -0.2f, -0.055f), new Vector3(0.014f, 0.26f, 0.02f), new Vector3(18, 0, -10), chainGlow); // surge edge
            Shape(PrimitiveType.Cube, weapon, new Vector3(0.035f, -0.2f, -0.056f), new Vector3(0.018f, 0.24f, 0.006f), new Vector3(18, 0, -10), steelDark); // fuller
            for (int k = 0; k < 3; k++)
                Shape(PrimitiveType.Cube, weapon, new Vector3(0.068f - k * 0.008f, -0.13f - k * 0.07f, -0.045f), new Vector3(0.02f, 0.012f, 0.02f), new Vector3(18, 0, -10), steelDark); // edge notches
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI * 2 / 6;
                Shape(PrimitiveType.Cube, weapon, new Vector3(Mathf.Sin(a) * 0.028f - 0.01f, 0.085f + Mathf.Cos(a) * 0.028f, 0),
                    new Vector3(0.016f, 0.016f, 0.016f), new Vector3(0, 0, a * Mathf.Rad2Deg), steelDark); // swivel ring
            }

            // The surge chain: glowing links sagging from the pommel to the left wrist, wrapped there.
            var chain = Node(body, "surge-chain", Vector3.zero);
            var from = new Vector3(0.24f, 0.47f, -0.08f);
            var to = wrists[0];
            var mid = (from + to) * 0.5f + new Vector3(0, -0.13f, -0.1f);
            var links = new List<Transform>();
            for (int k = 0; k <= 16; k++)
            {
                float u = k / 16f;
                var p = Vector3.Lerp(Vector3.Lerp(from, mid, u), Vector3.Lerp(mid, to, u), u);
                var link = Node(chain, "link", p);
                Shape(PrimitiveType.Cube, link, Vector3.zero, new Vector3(0.026f, 0.016f, 0.01f),
                    new Vector3(k % 2 == 0 ? 0 : 90, u * -50, k * 24), chainGlow);
                links.Add(link);
            }
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2 / 8;
                Shape(PrimitiveType.Cube, chain, to + new Vector3(Mathf.Sin(a) * 0.045f, Mathf.Cos(a) * 0.045f, 0),
                    new Vector3(0.02f, 0.014f, 0.014f), new Vector3(0, 0, a * Mathf.Rad2Deg), chainGlow); // wrist wrap
            }

            _anims.Add((t, e) =>
            {
                float speed = 1 + e * 0.9f;
                body.localPosition = new Vector3(0, Mathf.Sin(t * 2.1f * speed) * 0.006f, 0);
                chest.localScale = new Vector3(1 + Mathf.Sin(t * 2.1f * speed) * 0.015f, 1, 1 + Mathf.Sin(t * 2.1f * speed) * 0.02f);
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3 - e * 6, Mathf.Sin(t * 0.7f) * 7, Mathf.Sin(t * 0.9f) * 2);
                arms[0].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f * speed) * 4 - e * 10, 0, -4 - e * 6);
                arms[1].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f * speed + 1.2f) * 5 - e * 22, 0, 5 + e * 8);
                weapon.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f * speed) * (3 + e * 7), 0, Mathf.Sin(t * 1.6f) * 3);
                scarfTail.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.4f * speed) * (7 + e * 10), 0, Mathf.Sin(t * 1.9f) * 6);
                license.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.6f * speed) * 8, 0, Mathf.Sin(t * 2.1f) * 5);
                for (int k = 0; k < links.Count; k++)
                {
                    float u = k / 16f;
                    links[k].localPosition = Vector3.Lerp(Vector3.Lerp(from, mid, u), Vector3.Lerp(mid, to, u), u)
                        + new Vector3(0, Mathf.Sin(t * (2.6f + e * 2f) - u * 5f) * 0.008f * Mathf.Sin(u * Mathf.PI), 0);
                    float pulse = 1 + Mathf.Sin(t * (3.2f + e * 3f) - u * 6f) * (0.16f + e * 0.2f);
                    links[k].localScale = Vector3.one * pulse;
                }
            });
        }

        // ---------- building blocks (same as Monster3D) ----------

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
    }
}
