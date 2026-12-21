using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Held weapons for the rig hunters. Meshy dropped most held weapons from the finished models
    /// (Eira's glaive, Jax's staff, Lio's bow and the rest), so every hunter gets their weapon from
    /// GameData built from simple parts and parented to the hand (and back) sockets, like Kai's
    /// chain blade. Parts follow Kai's convention: the hand bone's +Y runs along the fingers.
    /// Only the weapon's edge or core glows; the body has no emission.
    /// </summary>
    public sealed partial class Hunter3D
    {
        // Shape overrides from the batch 2 brief, where the model's own moves call for another
        // weapon than the GameData text: Bao shoots a bow (Archery Shot) and Corvin a rifle
        // (Rifle Charge). GameData, stats and UI text stay as they are.
        static readonly System.Collections.Generic.Dictionary<string, string> ShapeOverrides =
            new System.Collections.Generic.Dictionary<string, string> { ["bao"] = "bow", ["corvin"] = "rifle" };

        /// <summary>The weapon shape built for a hunter: the GameData weapon unless the brief overrides it.</summary>
        public static string WeaponShape(string id, string weapon) =>
            id != null && ShapeOverrides.TryGetValue(id, out var w) ? w : (weapon ?? "").ToLowerInvariant();

        /// <summary>
        /// A weapon that is part of the model's mesh (Meshy API batch): no code-built weapon, just a weaponTip
        /// socket at its measured tip on the bone that carries it, for the swing trail and hit effects.
        /// Narae's staff is modeled without its crystal and vines, so those two are built here.
        /// The prefab is still in its bind pose, feet at the model's origin, facing its own +Z.
        /// </summary>
        void BuildModeledWeaponTip(Transform model, HunterModels.ModeledWeapon weapon, float tall)
        {
            var bone = FindDeep(model, weapon.Bone);
            if (bone == null) return;
            var tip = new GameObject("socket-weaponTip").transform;
            tip.SetParent(bone, false);
            tip.position = ModelPoint(model, weapon.Tip, tall);
            Sockets["weaponTip"] = tip;
            if (_id == "mina") BuildNaraeStaffTop(model, bone, tall);
        }

        static Vector3 ModelPoint(Transform model, Vector3 frac, float tall) =>
            model.position + model.right * (frac.x * tall) + model.up * (frac.y * tall) + model.forward * (frac.z * tall);

        // Narae's staff shaft at bind pose, as fractions of her height: the end in her hand and the top.
        // Re-measured 2026-12-17 after the owner-directed staff lengthening on the regenerated FBX
        // (plans/2026-12-17-model-regen-14.md): the intake staff read short and leant back, so its
        // tight-tube staff-surface verts were scaled 2.2x along the staff axis about the grip — the
        // top now reaches 0.9967 of her height, with the code-built crystal above it (the mesh
        // carries no below-grip shaft segment, so the staff's lower end is the grip itself).
        // Base is her LeftHand bone head (unchanged); top is the shaft's topmost vert.
        // (Intake regen: top (-0.0931, 0.8256, -0.0745). Old pack: base (-0.1704, 0.6985, 0.0918),
        // top (-0.1930, 0.8959, 0.1390).)
        static readonly Vector3 NaraeShaftBase = new Vector3(-0.1400f, 0.7047f, -0.0737f);
        static readonly Vector3 NaraeShaftTop = new Vector3(-0.0233f, 0.9967f, -0.0758f);

        /// <summary>Narae's pale green crystal at the top of her staff and a green vine wrapped down the shaft (plans/hunters/mina.md).</summary>
        void BuildNaraeStaffTop(Transform model, Transform hand, float tall)
        {
            Vector3 a = ModelPoint(model, NaraeShaftBase, tall), b = ModelPoint(model, NaraeShaftTop, tall);
            var holder = new GameObject("narae-staff-top").transform;
            holder.SetParent(hand, false);
            var ls = hand.lossyScale;
            holder.localScale = new Vector3(1f / Mathf.Max(0.0001f, ls.x), 1f / Mathf.Max(0.0001f, ls.y), 1f / Mathf.Max(0.0001f, ls.z));
            holder.position = a;
            holder.rotation = Quaternion.LookRotation(model.up, b - a); // +Y runs up the shaft
            float len = Vector3.Distance(a, b), u = tall / 1.9f; // u: one metre of a 1.9 m model
            var jade = Arena.Emissive(Palette.Hex("#9FE8C0"), Palette.Hex("#7CF2B0"), 0.8f);
            var leaf = Arena.Solid(Palette.Hex("#3E8E4A"));
            // Crystal: two stacked points held at the top of the shaft.
            Part(PrimitiveType.Cube, holder, new Vector3(0, len + 0.05f * u, 0), new Vector3(0.045f, 0.045f, 0.045f) * u, new Vector3(45, 0, 45), jade);
            Part(PrimitiveType.Sphere, holder, new Vector3(0, len + 0.085f * u, 0), new Vector3(0.035f, 0.075f, 0.035f) * u, Vector3.zero, jade);
            // Vine: small leaves spiralling down the shaft.
            for (int i = 0; i < 7; i++)
            {
                float k = i / 6f, ang = k * Mathf.PI * 3f;
                var pos = new Vector3(Mathf.Cos(ang) * 0.016f * u, Mathf.Lerp(0.08f, 1.02f, k) * len, Mathf.Sin(ang) * 0.016f * u);
                Part(PrimitiveType.Sphere, holder, pos, new Vector3(0.022f, 0.012f, 0.034f) * u, new Vector3(0, -ang * Mathf.Rad2Deg, 30), leaf);
            }
        }

        void BuildWeapon(string weapon, float height, Color glow)
        {
            float u = height / 3.3f;
            var steel = Arena.Solid(Palette.Hex("#8B93A1"));
            var dark = Arena.Solid(Palette.Hex("#3A3F47"));
            var wood = Arena.Solid(Palette.Hex("#5A3E2B"));
            var grip = Arena.Solid(Palette.Hex("#2B2118"));
            var edge = Arena.Emissive(glow, glow, 0.45f);
            if (HunterModels.TryHeldProp(_id, out var held))
            {
                _tip = held.Tip;
                if (WeaponProp(held.Name, Holder("weaponR"), u) != null)
                {
                    if (held.Both) WeaponProp(held.Name, Holder("weaponL"), u);
                    return;
                }
            }
            switch (WeaponShape(_id, weapon))
            {
                case "glaive":
                {
                    _tip = 1.95f;
                    var r = Holder("weaponR");
                    if (WeaponProp("eira-glaive", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.35f, 0) * u, new Vector3(0.06f, 1.15f, 0.06f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0.05f, 1.72f, 0) * u, new Vector3(0.16f, 0.62f, 0.03f) * u, new Vector3(0, 0, -12), steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0.12f, 1.75f, 0) * u, new Vector3(0.03f, 0.6f, 0.035f) * u, new Vector3(0, 0, -12), edge);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, -0.82f, 0) * u, Vector3.one * 0.09f * u, Vector3.zero, steel);
                    break;
                }
                case "staff":
                {
                    _tip = 1.3f;
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.2f, 0) * u, new Vector3(0.065f, 1.05f, 0.065f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 1.22f, 0) * u, new Vector3(0.085f, 0.07f, 0.085f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, -0.82f, 0) * u, new Vector3(0.085f, 0.07f, 0.085f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 1.3f, 0) * u, Vector3.one * 0.09f * u, Vector3.zero, edge);
                    break;
                }
                case "katana":
                {
                    _tip = 1.35f;
                    var r = Holder("weaponR");
                    if (WeaponProp("yuna-katana", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.05f, 0) * u, new Vector3(0.055f, 0.17f, 0.055f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.24f, 0) * u, new Vector3(0.14f, 0.012f, 0.14f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.82f, 0) * u, new Vector3(0.06f, 1.1f, 0.018f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0.03f, 0.84f, 0) * u, new Vector3(0.012f, 1.04f, 0.02f) * u, Vector3.zero, edge);
                    break;
                }
                case "rail rifle":
                {
                    // Held along the forearm: stock at the hand, long barrel forward, a glowing rail on top.
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.32f, 0.03f) * u, new Vector3(0.15f, 0.82f, 0.17f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0, -0.12f, 0.03f) * u, new Vector3(0.12f, 0.26f, 0.2f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 1.02f, 0.03f) * u, new Vector3(0.075f, 0.42f, 0.075f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.42f, 0.15f) * u, new Vector3(0.05f, 0.14f, 0.05f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.62f, 0.12f) * u, new Vector3(0.035f, 0.9f, 0.025f) * u, Vector3.zero, edge);
                    break;
                }
                case "dagger":
                {
                    _tip = 0.78f;
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.06f, 0) * u, new Vector3(0.055f, 0.11f, 0.055f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.2f, 0) * u, new Vector3(0.16f, 0.035f, 0.05f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.5f, 0) * u, new Vector3(0.08f, 0.56f, 0.02f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0.035f, 0.5f, 0) * u, new Vector3(0.014f, 0.52f, 0.024f) * u, Vector3.zero, edge);
                    break;
                }
                case "gauntlets":
                    _tip = 0.25f;
                    if (WeaponProp(_id + "-gauntlets", Holder("weaponR"), u) != null)
                    {
                        WeaponProp(_id + "-gauntlets", Holder("weaponL"), u);
                        break;
                    }
                    foreach (var s in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(s);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.1f, 0) * u, new Vector3(0.2f, 0.26f, 0.17f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.22f, 0.07f) * u, new Vector3(0.18f, 0.05f, 0.05f) * u, Vector3.zero, edge);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, -0.1f, 0) * u, new Vector3(0.17f, 0.07f, 0.17f) * u, Vector3.zero, dark);
                    }
                    break;
                case "bow":
                {
                    var l = Holder("weaponL");
                    if (WeaponProp("lio-bow", l, u) == null)
                    {
                        Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.05f, 0) * u, new Vector3(0.05f, 0.1f, 0.05f) * u, Vector3.zero, grip);
                        for (int i = -4; i <= 4; i++)
                        {
                            if (i == 0) continue;
                            float k = i / 4f;
                            var p = new Vector3(0, 0.05f, 0) * u + new Vector3(0, 0, 0) + new Vector3(-0.18f * k * k, 0.05f, 0) * u + new Vector3(0, 0, 0.62f * k) * u;
                            Part(PrimitiveType.Cube, l, p, new Vector3(0.04f, 0.04f, 0.16f) * u, new Vector3(0, k * 30f, 0), wood);
                        }
                        Part(PrimitiveType.Cube, l, new Vector3(-0.18f, 0.1f, 0) * u, new Vector3(0.006f, 0.006f, 1.24f) * u, Vector3.zero, edge);
                    }
                    var q = BackHolder(0.2f * u);
                    Part(PrimitiveType.Cylinder, q, new Vector3(0.1f, 0.05f, 0) * u, new Vector3(0.13f, 0.32f, 0.13f) * u, new Vector3(0, 0, 18), wood);
                    break;
                }
                case "revolvers":
                    if (WeaponProp("lucien-revolvers", Holder("weaponR"), u) != null)
                    {
                        WeaponProp("lucien-revolvers", Holder("weaponL"), u);
                        break;
                    }
                    foreach (var s in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(s);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.06f, 0) * u, new Vector3(0.06f, 0.16f, 0.09f) * u, new Vector3(-15, 0, 0), grip);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, 0.17f, 0.06f) * u, new Vector3(0.07f, 0.05f, 0.07f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.3f, 0.06f) * u, new Vector3(0.04f, 0.26f, 0.04f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.3f, 0.085f) * u, new Vector3(0.012f, 0.22f, 0.012f) * u, Vector3.zero, edge);
                    }
                    break;
                case "atomizer":
                {
                    var l = Holder("weaponL");
                    if (WeaponProp("amara-atomizer", l, u) != null) break;
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.14f, 0.06f) * u, new Vector3(0.13f, 0.11f, 0.13f) * u, Vector3.zero, edge);
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.28f, 0.06f) * u, new Vector3(0.04f, 0.04f, 0.04f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Sphere, l, new Vector3(0, 0.0f, 0.06f) * u, Vector3.one * 0.09f * u, Vector3.zero, dark);
                    break;
                }
                case "needles":
                {
                    // A fan of four long needles between the fingers, tips glowing.
                    var r = Holder("weaponR");
                    if (WeaponProp("calla-needles", r, u) != null) break;
                    for (int i = 0; i < 4; i++)
                    {
                        float k = i - 1.5f;
                        Part(PrimitiveType.Cylinder, r, new Vector3(k * 0.05f, 0.3f, 0.03f) * u, new Vector3(0.022f, 0.24f, 0.022f) * u, new Vector3(0, 0, k * -9f), steel);
                        Part(PrimitiveType.Sphere, r, new Vector3(k * 0.09f, 0.55f, 0.03f) * u, Vector3.one * 0.035f * u, Vector3.zero, edge);
                    }
                    break;
                }
                case "skateboard":
                {
                    var b = BackHolder(0.16f * u);
                    var board = WeaponProp("mags-skateboard", b, u);
                    if (board != null)
                    {
                        // Compose the 12-degree tilt with the prefab's authored root
                        // rotation, never replace it: the authored rotation is the FBX
                        // importer's axis conversion that stands the deck upright on the
                        // back. Replacing it (the rotational twin of the root-scale
                        // overwrite WeaponProp guards against) laid the deck along the
                        // holder's forward axis, so it speared through her torso and
                        // its front end poked out of her chest — the QA strips' missing
                        // skateboard and magenta chest patch
                        // (plans/2026-12-15-qa-fix-all-props.md).
                        board.transform.localRotation = board.transform.localRotation * Quaternion.Euler(0, 0, 12);
                        break;
                    }
                    Part(PrimitiveType.Cube, b, new Vector3(0, 0.05f, 0) * u, new Vector3(0.32f, 1.1f, 0.035f) * u, new Vector3(0, 0, 12), Arena.Solid(Palette.Hex("#EAB308")));
                    Part(PrimitiveType.Cube, b, new Vector3(0, 0.05f, -0.02f) * u, new Vector3(0.05f, 0.9f, 0.01f) * u, new Vector3(0, 0, 12), edge);
                    foreach (var y in new[] { -0.38f, 0.48f })
                        foreach (var x in new[] { -0.11f, 0.11f })
                            Part(PrimitiveType.Sphere, b, new Vector3(x + y * 0.2f, y, 0.06f) * u, Vector3.one * 0.06f * u, Vector3.zero, dark);
                    break;
                }
                case "censer":
                {
                    // A short chain from the fist to an open steel cage with a glowing ember inside:
                    // six bars between a top and a bottom cap, so the ember shows between them.
                    _tip = 0.7f;
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.08f, 0) * u, new Vector3(0.05f, 0.1f, 0.05f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.36f, 0) * u, new Vector3(0.018f, 0.2f, 0.018f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 0.56f, 0) * u, new Vector3(0.12f, 0.05f, 0.12f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 0.77f, 0) * u, new Vector3(0.12f, 0.05f, 0.12f) * u, Vector3.zero, steel);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Part(PrimitiveType.Cylinder, r, new Vector3(Mathf.Sin(a) * 0.115f, 0.665f, Mathf.Cos(a) * 0.115f) * u,
                            new Vector3(0.018f, 0.105f, 0.018f) * u, Vector3.zero, steel);
                    }
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 0.665f, 0) * u, Vector3.one * 0.17f * u, Vector3.zero, edge);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.79f, 0) * u, new Vector3(0.1f, 0.025f, 0.1f) * u, Vector3.zero, dark);
                    break;
                }
                case "lance":
                {
                    _tip = 2.3f;
                    var r = Holder("weaponR");
                    if (WeaponProp("aya-lance", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.55f, 0) * u, new Vector3(0.06f, 1.3f, 0.06f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.3f, 0) * u, new Vector3(0.22f, 0.03f, 0.22f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 2.05f, 0) * u, new Vector3(0.1f, 0.42f, 0.1f) * u, Vector3.zero, edge);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, -0.78f, 0) * u, Vector3.one * 0.08f * u, Vector3.zero, dark);
                    break;
                }
                case "foam cannon":
                {
                    // A hose nozzle cannon along the forearm, with a tank on the back.
                    // Since the 2026-12-21 A-pose remake (plans/2026-12-21-apose-model-remakes.md)
                    // her model carries its own back tank, so when the fitted prop equips, the
                    // code-built tank below is skipped — one tank, not two stacked on her back.
                    var r = Holder("weaponR");
                    if (WeaponProp("brigid-foamcannon", r, u) != null) break;
                    {
                        Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.3f, 0.04f) * u, new Vector3(0.17f, 0.4f, 0.17f) * u, Vector3.zero, Arena.Solid(Palette.Hex("#B91C1C")));
                        Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.82f, 0.04f) * u, new Vector3(0.1f, 0.14f, 0.1f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.97f, 0.04f) * u, new Vector3(0.13f, 0.02f, 0.13f) * u, Vector3.zero, edge);
                        Part(PrimitiveType.Cube, r, new Vector3(0, 0.12f, 0.15f) * u, new Vector3(0.05f, 0.14f, 0.06f) * u, Vector3.zero, dark);
                    }
                    var b = BackHolder(0.2f * u);
                    Part(PrimitiveType.Cylinder, b, new Vector3(0, 0.05f, 0) * u, new Vector3(0.24f, 0.32f, 0.24f) * u, Vector3.zero, Arena.Solid(Palette.Hex("#B91C1C")));
                    Part(PrimitiveType.Sphere, b, new Vector3(0, 0.38f, 0) * u, Vector3.one * 0.08f * u, Vector3.zero, steel);
                    break;
                }
                case "harp":
                {
                    // A small hand harp in the left hand: a curved frame and glowing strings.
                    var l = Holder("weaponL");
                    if (WeaponProp("coralie-harp", l, u) != null) break;
                    Part(PrimitiveType.Cube, l, new Vector3(0, 0.2f, 0.06f) * u, new Vector3(0.05f, 0.5f, 0.05f) * u, Vector3.zero, Arena.Solid(Palette.Hex("#C9A227")));
                    for (int i = 0; i < 5; i++)
                    {
                        float k = i / 4f;
                        Part(PrimitiveType.Cube, l, new Vector3(0, 0.45f + 0.04f * Mathf.Sin(k * 3.1f), 0.06f + 0.36f * k) * u, new Vector3(0.045f, 0.045f, 0.1f) * u, new Vector3(-20f + 40f * k, 0, 0), Arena.Solid(Palette.Hex("#C9A227")));
                    }
                    Part(PrimitiveType.Cube, l, new Vector3(0, -0.05f, 0.25f) * u, new Vector3(0.04f, 0.04f, 0.42f) * u, new Vector3(-8, 0, 0), Arena.Solid(Palette.Hex("#C9A227")));
                    for (int i = 1; i < 5; i++)
                        Part(PrimitiveType.Cube, l, new Vector3(0, 0.2f, 0.06f + 0.085f * i) * u, new Vector3(0.006f, 0.48f - 0.05f * i, 0.006f) * u, Vector3.zero, edge);
                    break;
                }
                case "rifle":
                {
                    // Held along the forearm: wooden stock at the hand, steel barrel forward, a glowing sight.
                    var r = Holder("weaponR");
                    if (WeaponProp("corvin-rifle", r, u) != null) break;
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.05f, 0.03f) * u, new Vector3(0.1f, 0.42f, 0.16f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.42f, 0.03f) * u, new Vector3(0.11f, 0.36f, 0.12f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.95f, 0.05f) * u, new Vector3(0.05f, 0.4f, 0.05f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.62f, 0.02f) * u, new Vector3(0.09f, 0.3f, 0.1f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.45f, 0.12f) * u, new Vector3(0.035f, 0.07f, 0.035f) * u, Vector3.zero, edge);
                    break;
                }
                case "hook swords":
                    _tip = 1.1f;
                    if (WeaponProp("diego-hookswords", Holder("weaponR"), u) != null)
                    {
                        WeaponProp("diego-hookswords", Holder("weaponL"), u);
                        break;
                    }
                    foreach (var s in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(s);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, 0.04f, 0) * u, new Vector3(0.05f, 0.12f, 0.05f) * u, Vector3.zero, grip);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.2f, 0.07f) * u, new Vector3(0.03f, 0.05f, 0.24f) * u, new Vector3(20, 0, 0), steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.64f, 0) * u, new Vector3(0.05f, 0.82f, 0.016f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 1.08f, -0.08f) * u, new Vector3(0.05f, 0.05f, 0.2f) * u, new Vector3(-35, 0, 0), steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.66f, 0.022f) * u, new Vector3(0.012f, 0.78f, 0.012f) * u, Vector3.zero, edge);
                    }
                    break;
                case "boomerang":
                {
                    // Two flat arms in a wide V, held by one arm, glowing along the edges.
                    _tip = 0.6f;
                    var r = Holder("weaponR");
                    if (WeaponProp("ezra-boomerang", r, u) != null) break;
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.22f, 0.02f) * u, new Vector3(0.1f, 0.5f, 0.025f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cube, r, new Vector3(0.2f, 0.5f, 0.02f) * u, new Vector3(0.1f, 0.5f, 0.025f) * u, new Vector3(0, 0, -70), wood);
                    Part(PrimitiveType.Cube, r, new Vector3(-0.04f, 0.22f, 0.02f) * u, new Vector3(0.015f, 0.48f, 0.03f) * u, Vector3.zero, edge);
                    Part(PrimitiveType.Cube, r, new Vector3(0.2f, 0.56f, 0.02f) * u, new Vector3(0.015f, 0.48f, 0.03f) * u, new Vector3(0, 0, -70), edge);
                    break;
                }
                case "dome shield":
                {
                    // Fallback for the shield on the left forearm (the shipped design is the
                    // in-mesh dome, kept by owner decision 2026-12-16; GameData's text and
                    // this case were renamed from "tower shield" to match — PR #160 renamed
                    // the text only and left this case and the brief test stale).
                    // The right hand stays empty (plans/hunters/doha.md: empty outside the Ultimate,
                    // and his Ultimate clip is shield-only), so the swing trail stays at the hand.
                    var l = Holder("weaponL");
                    var shield = WeaponProp("doha-shield", l, u);
                    if (shield != null)
                    {
                        shield.transform.localPosition = new Vector3(0, 0, 0.12f) * u;
                        break;
                    }
                    Part(PrimitiveType.Cube, l, new Vector3(0, 0.2f, 0.14f) * u, new Vector3(0.62f, 1.05f, 0.07f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, l, new Vector3(0, 0.2f, 0.18f) * u, new Vector3(0.66f, 0.06f, 0.03f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, l, new Vector3(0, 0.2f, 0.18f) * u, new Vector3(0.06f, 1.08f, 0.03f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Sphere, l, new Vector3(0, 0.2f, 0.2f) * u, Vector3.one * 0.14f * u, Vector3.zero, edge);
                    break;
                }
                case "sledgehammer":
                {
                    // A long wooden haft with a heavy steel head, its striking face glowing.
                    _tip = 1.35f;
                    var r = Holder("weaponR");
                    if (WeaponProp("hollis-sledgehammer", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.5f, 0) * u, new Vector3(0.06f, 0.75f, 0.06f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 1.3f, 0) * u, new Vector3(0.22f, 0.24f, 0.5f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 1.3f, 0.26f) * u, new Vector3(0.2f, 0.22f, 0.02f) * u, Vector3.zero, edge);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, -0.06f, 0) * u, new Vector3(0.075f, 0.06f, 0.075f) * u, Vector3.zero, grip);
                    break;
                }
                case "drones":
                {
                    // Two small drones hovering over the shoulders, with a remote in the right hand.
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.14f, 0.03f) * u, new Vector3(0.09f, 0.18f, 0.04f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 0.19f, 0.055f) * u, Vector3.one * 0.03f * u, Vector3.zero, edge);
                    var b = BackHolder(0.1f * u);
                    var drone = WeaponProp("juno-drone", b, u);
                    if (drone != null)
                    {
                        drone.transform.localPosition = new Vector3(-0.45f, 0.55f, -0.05f) * u;
                        drone.transform.localRotation = Quaternion.Euler(0, 45, 0);
                        var drone2 = WeaponProp("juno-drone", b, u);
                        if (drone2 != null)
                        {
                            drone2.transform.localPosition = new Vector3(0.45f, 0.55f, -0.05f) * u;
                            drone2.transform.localRotation = Quaternion.Euler(0, 45, 0);
                        }
                        break;
                    }
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var c = new Vector3(0.45f * side, 0.55f, -0.05f) * u;
                        Part(PrimitiveType.Cube, b, c, new Vector3(0.2f, 0.06f, 0.2f) * u, new Vector3(0, 45, 0), dark);
                        Part(PrimitiveType.Sphere, b, c + new Vector3(0, -0.04f, 0) * u, Vector3.one * 0.08f * u, Vector3.zero, edge);
                        foreach (var k in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) })
                            Part(PrimitiveType.Cylinder, b, c + new Vector3(0.11f * k.x, 0.04f, 0.11f * k.y) * u, new Vector3(0.09f, 0.005f, 0.09f) * u, Vector3.zero, steel);
                    }
                    break;
                }
                case "javelins":
                {
                    // One javelin in the hand and two more in a quiver on the back. Kofi's
                    // Meshy lightning spear (plans/2026-12-15-weapon-props.md) replaces the
                    // set when its prefab exists: one in his hand, one spare on his back.
                    _tip = 1.6f;
                    var r = Holder("weaponR");
                    if (_id == "kofi" && WeaponProp("kofi-spear", r, u) != null)
                    {
                        var spare = WeaponProp("kofi-spear", BackHolder(0.18f * u), u);
                        // Compose, never replace — same authored-rotation bug as the mags
                        // skateboard case above (plans/2026-12-15-qa-fix-all-props.md).
                        if (spare != null) spare.transform.localRotation = spare.transform.localRotation * Quaternion.Euler(0, 0, 12);
                        break;
                    }
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.45f, 0) * u, new Vector3(0.035f, 1.05f, 0.035f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 1.58f, 0) * u, new Vector3(0.07f, 0.18f, 0.02f) * u, new Vector3(0, 0, 45), edge);
                    var b = BackHolder(0.18f * u);
                    Part(PrimitiveType.Cylinder, b, new Vector3(0, 0.05f, 0) * u, new Vector3(0.13f, 0.28f, 0.13f) * u, new Vector3(0, 0, 12), dark);
                    foreach (var x in new[] { -0.03f, 0.04f })
                    {
                        Part(PrimitiveType.Cylinder, b, new Vector3(x - 0.08f, 0.45f, 0) * u, new Vector3(0.03f, 0.55f, 0.03f) * u, new Vector3(0, 0, 12), wood);
                        Part(PrimitiveType.Cube, b, new Vector3(x - 0.3f, 1.02f, 0) * u, new Vector3(0.06f, 0.14f, 0.02f) * u, new Vector3(0, 0, 57), edge);
                    }
                    break;
                }
                case "whip":
                {
                    // A short handle and a whip that hangs in a loose S, its tip glowing.
                    _tip = 1.1f;
                    var r = Holder("weaponR");
                    if (WeaponProp("mirelle-whip", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.12f, 0) * u, new Vector3(0.045f, 0.16f, 0.045f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 0.29f, 0) * u, Vector3.one * 0.06f * u, Vector3.zero, Arena.Solid(Palette.Hex("#9F1239")));
                    for (int i = 0; i < 8; i++)
                    {
                        float k = i / 7f;
                        var pos = new Vector3(0, 0.36f + 0.11f * i, 0.09f * Mathf.Sin(k * 6.3f)) * u;
                        Part(PrimitiveType.Cylinder, r, pos, new Vector3(0.026f - 0.014f * k, 0.06f, 0.026f - 0.014f * k) * u, new Vector3(25f * Mathf.Cos(k * 6.3f), 0, 0), Arena.Solid(Palette.Hex("#4C0519")));
                    }
                    Part(PrimitiveType.Sphere, r, new Vector3(0, 1.22f, 0.0f) * u, Vector3.one * 0.05f * u, Vector3.zero, edge);
                    break;
                }
                case "lantern":
                {
                    // A lantern hanging from the left hand, its glass glowing.
                    var l = Holder("weaponL");
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.12f, 0) * u, new Vector3(0.12f, 0.012f, 0.12f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.26f, 0) * u, new Vector3(0.15f, 0.12f, 0.15f) * u, Vector3.zero, edge);
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.4f, 0) * u, new Vector3(0.17f, 0.02f, 0.17f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cylinder, l, new Vector3(0, 0.12f, 0) * u, new Vector3(0.17f, 0.02f, 0.17f) * u, Vector3.zero, dark);
                    foreach (var a in new[] { 0f, 90f, 180f, 270f })
                    {
                        var d = Quaternion.Euler(0, a, 0) * new Vector3(0.075f, 0.26f, 0);
                        Part(PrimitiveType.Cube, l, d * u, new Vector3(0.015f, 0.28f, 0.015f) * u, Vector3.zero, dark);
                    }
                    Part(PrimitiveType.Sphere, l, new Vector3(0, 0.46f, 0) * u, new Vector3(0.06f, 0.05f, 0.06f) * u, Vector3.zero, steel);
                    break;
                }
                case "twin daggers":
                    // One short blade in each hand, edges glowing.
                    _tip = 0.78f;
                    if (WeaponProp("rin-daggers", Holder("weaponR"), u) != null)
                    {
                        WeaponProp("rin-daggers", Holder("weaponL"), u);
                        break;
                    }
                    foreach (var side in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(side);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, 0.06f, 0) * u, new Vector3(0.05f, 0.1f, 0.05f) * u, Vector3.zero, grip);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.19f, 0) * u, new Vector3(0.14f, 0.03f, 0.05f) * u, Vector3.zero, dark);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.46f, 0) * u, new Vector3(0.07f, 0.5f, 0.018f) * u, Vector3.zero, steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0.03f, 0.46f, 0) * u, new Vector3(0.012f, 0.46f, 0.022f) * u, Vector3.zero, edge);
                    }
                    break;
                case "fans":
                    // A folding war fan in each hand: dark ribs spread in a half circle, a glowing rim.
                    _tip = 0.6f;
                    foreach (var side in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(side);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, 0.05f, 0) * u, new Vector3(0.04f, 0.08f, 0.04f) * u, Vector3.zero, dark);
                        for (int i = 0; i < 7; i++)
                        {
                            float ang = -60f + i * 20f;
                            var dir = Quaternion.Euler(0, 0, ang) * Vector3.up;
                            Part(PrimitiveType.Cube, h, (new Vector3(0, 0.1f, 0) + dir * 0.22f) * u, new Vector3(0.09f, 0.44f, 0.012f) * u, new Vector3(0, 0, ang), steel);
                            Part(PrimitiveType.Cube, h, (new Vector3(0, 0.1f, 0) + dir * 0.43f) * u, new Vector3(0.1f, 0.03f, 0.016f) * u, new Vector3(0, 0, ang), edge);
                        }
                    }
                    break;
                case "sword":
                {
                    // A straight double-edged sword with a cross guard, the blade's core glowing.
                    _tip = 1.25f;
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.06f, 0) * u, new Vector3(0.055f, 0.14f, 0.055f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Sphere, r, new Vector3(0, -0.1f, 0) * u, Vector3.one * 0.07f * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.22f, 0) * u, new Vector3(0.3f, 0.04f, 0.06f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.76f, 0) * u, new Vector3(0.09f, 1.0f, 0.02f) * u, Vector3.zero, steel);
                    Part(PrimitiveType.Cube, r, new Vector3(0, 0.78f, 0) * u, new Vector3(0.02f, 0.94f, 0.024f) * u, Vector3.zero, edge);
                    break;
                }
                case "scythe":
                {
                    // A long dark shaft with a curved blade swept back from the top, its edge glowing.
                    _tip = 1.9f;
                    var r = Holder("weaponR");
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.4f, 0) * u, new Vector3(0.055f, 1.15f, 0.055f) * u, Vector3.zero, dark);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, -0.72f, 0) * u, new Vector3(0.07f, 0.05f, 0.07f) * u, Vector3.zero, steel);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = 70f + i * 12f;
                        var pos = new Vector3(0, 1.5f - i * 0.05f, -0.1f - i * 0.17f);
                        Part(PrimitiveType.Cube, r, pos * u, new Vector3(0.02f, 0.1f, 0.2f) * u, new Vector3(ang - 70f, 0, 0), steel);
                        Part(PrimitiveType.Cube, r, (pos + new Vector3(0, -0.06f, 0)) * u, new Vector3(0.024f, 0.02f, 0.2f) * u, new Vector3(ang - 70f, 0, 0), edge);
                    }
                    break;
                }
                case "war club":
                {
                    // Tavita's large wooden war club: a thick haft widening to a heavy head ringed with
                    // spikes, the spike tips glowing.
                    _tip = 1.4f;
                    var r = Holder("weaponR");
                    if (WeaponProp("tavita-club", r, u) != null) break;
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.08f, 0) * u, new Vector3(0.075f, 0.16f, 0.075f) * u, Vector3.zero, grip);
                    Part(PrimitiveType.Cylinder, r, new Vector3(0, 0.6f, 0) * u, new Vector3(0.1f, 0.42f, 0.1f) * u, Vector3.zero, wood);
                    Part(PrimitiveType.Capsule, r, new Vector3(0, 1.2f, 0) * u, new Vector3(0.26f, 0.34f, 0.26f) * u, Vector3.zero, wood);
                    for (int ring = 0; ring < 3; ring++)
                        for (int i = 0; i < 6; i++)
                        {
                            float yaw = i * 60f + ring * 30f;
                            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                            var pos = new Vector3(0, 1.0f + ring * 0.2f, 0) + dir * 0.14f;
                            var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(90, 0, 0);
                            Part(PrimitiveType.Cube, r, pos * u, new Vector3(0.035f, 0.12f, 0.035f) * u, rot.eulerAngles, dark);
                            Part(PrimitiveType.Cube, r, (pos + dir * 0.07f) * u, new Vector3(0.02f, 0.03f, 0.02f) * u, rot.eulerAngles, edge);
                        }
                    break;
                }
                case "climbing picks":
                    _tip = 0.5f;
                    if (WeaponProp("wren-picks", Holder("weaponR"), u) != null)
                    {
                        WeaponProp("wren-picks", Holder("weaponL"), u);
                        break;
                    }
                    foreach (var s in new[] { "weaponR", "weaponL" })
                    {
                        var h = Holder(s);
                        Part(PrimitiveType.Cylinder, h, new Vector3(0, 0.18f, 0) * u, new Vector3(0.04f, 0.3f, 0.04f) * u, Vector3.zero, dark);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.48f, 0.08f) * u, new Vector3(0.035f, 0.05f, 0.3f) * u, new Vector3(-12, 0, 0), steel);
                        Part(PrimitiveType.Cube, h, new Vector3(0, 0.47f, 0.22f) * u, new Vector3(0.02f, 0.03f, 0.06f) * u, Vector3.zero, edge);
                    }
                    break;
            }
        }

        /// <summary>A holder on a hand socket that cancels the bone/model scale, so parts are in world units.</summary>
        /// <summary>
        /// Instantiates a Meshy weapon prop prefab (HunterModels.WeaponProps, authored at u=1:
        /// grip at the origin, length along the hand bone's +Y) under a weapon holder, scaled by
        /// u relative to the prefab's authored root scale, with its renderers registered as
        /// gear. Returns the instance, or null when the prefab was not generated into the
        /// build, so callers keep a code-built fallback.
        /// </summary>
        GameObject WeaponProp(string name, Transform holder, float u)
        {
            var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(name));
            if (prefab == null) return null;
            var inst = Object.Instantiate(prefab, holder, false);
            inst.name = name;
            // Scale relative to the authored root scale, never overwrite it: the generated
            // prefab's root carries the FBX importer's unit compensation (the Blender-processed
            // weapon FBXs declare centimetre units over metre-scale vertices, so Unity stores
            // the geometry at 0.01x and the root at 100x). Replacing the root scale with u alone
            // shrank Kai's blades and chain links to ~1 cm in the built player
            // (plans/2026-12-15-kai-weapon-visibility.md).
            inst.transform.localScale = prefab.transform.localScale * u;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                GearRenderers.Add(r);
            }
            return inst;
        }

        Transform Holder(string socket)
        {
            var s = Sockets[socket];
            var t = new GameObject("weapon-" + socket).transform;
            t.SetParent(s, false);
            var ls = s.lossyScale;
            t.localScale = new Vector3(1f / Mathf.Max(0.0001f, ls.x), 1f / Mathf.Max(0.0001f, ls.y), 1f / Mathf.Max(0.0001f, ls.z));
            return t;
        }

        /// <summary>A holder on the back socket, upright and facing the way the model faces, set behind the chest.</summary>
        Transform BackHolder(float behind)
        {
            var s = Sockets["back"];
            var t = Holder("back");
            // The prefab is still in its bind pose here, so align to the model root, not to the bone's own axes.
            var model = Root;
            t.rotation = Quaternion.LookRotation(model.forward, model.up);
            t.position = s.position - model.forward * behind;
            return t;
        }
    }
}
