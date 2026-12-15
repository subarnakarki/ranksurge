# Kai's weapon props missing in the built player — diagnosis and fix

Subarna, on the latest APK (Red Spire 5-3): Kai holds no visible dagger; a small
yellow block floats near his hip. PR #129 added the weapon-prop system (six rank
blades + sculpted chain link). This plan records why the props render at ~1 cm in
the built player and the one-line runtime fix.

## Which build he has

The current `unity-latest` release APK (465,374,669 bytes, published
2026-12-15T19:46:47Z) comes from run **49625854713**, head **9c9c722** (PRs #129,
#130, #131 included; its Android APK job succeeded — the run's overall "failure"
is one unrelated edit-mode test, `AttacksPlayOnceWithoutSpinningAndReturnToIdle`).
That exact release file was downloaded and inspected for this diagnosis, and the
defect below is in it. The previously delivered APK (run 49593523712, head
b96ce1b) predates PR #129 entirely — it has no weapon FBXs and Kai there holds
the procedural cleaver — so it is not the build in the screenshot (new kai-s
model, no cleaver).

## What is NOT the problem

- **Prefabs are generated in CI.** No prefabs are committed (`git ls-tree
  origin/main` shows nothing under `Assets/Resources/Models/` — by design, for
  hunters and monsters too). The CI build
  (`.github/workflows/unity.yml`: `buildMethod:
  Ranksurge.EditorTools.BuildScript.BuildAndroid`) calls
  `BuildScript.Build()` → `ProjectSetup.Apply()` → `WeaponPropSetup.Apply()`.
  Run 49625854713's Android job log: "Ranksurge: 7 weapon props set up (prefabs +
  materials generated)", followed by PrefabImporter lines for all seven prefabs.
- **The prefabs are in the APK.** The same job's build report lists
  `Assets/Resources/Models/Weapons/kai-blade-s.prefab` (0.3 kb), the FBX
  (995.0 kb), the base texture (2.7 mb) and the material for every prop.
- **The runtime reaches the prop path.** `UnitView` builds Kai as
  `new Hunter3D(Root, DefId="kai", ...)`; `BuildKaiWeapon` runs, `KaiRank()`
  returns "S" (his model swapped to kai-s in the same screenshot), and
  `Resources.Load` succeeds — proven indirectly: the procedural fallback blade
  is *not* in his hand either, and the fallback only runs when the load fails.

## Root cause (measured in the shipped APK with UnityPy)

The Blender-processed weapon FBXs store metre-scale vertices (Blender probe of
`kai-blade-s.fbx`: single mesh, object scale 1, local verts z −0.388…1.550) but
declare FBX centimetre units. Unity's importer therefore scales the geometry
**0.01×** and compensates with a **100× scale on the imported root transform**.
Serialized in run 49625854713's APK, for all seven props:

| mesh | full size in player | prefab root localScale |
|---|---|---|
| kai-blade-e/d/c/b/a/s | ≈ (0.003, 0.002, 0.019–0.020) | (100, 100, 100) |
| kai-chain-link | (0.0009, 0.0004, 0.0013) | (100, 100, 100) |

Renderers are enabled; in the editor the prefab looks correct because
0.0194 × 100 ≈ 1.94 (the authored length).

`Hunter3D.WeaponProp()` then does:

```csharp
inst.transform.localScale = Vector3.one * u;   // u ≈ 0.57 in battle
```

— **overwriting the compensating 100× root scale**. Net world length of the
S blade: 0.0194 × 0.57 ≈ **0.011 units** — a ~1 cm speck at Kai's hand, which
hangs by his hip in idle: the "small yellow block" (the S blade's gold
guard/runes). The chain links shrink the same way (0.0013 × 0.57), so no chain
renders either; the sphere fallback is skipped because the prefab loads.

Why hunters/monsters never hit this: Meshy's FBXs declare units consistently
(their imported roots carry scale 1), and `Hunter3D` normalizes hunter models
from *measured renderer bounds*, absorbing any internal scaling. The weapon
path is the only one that overwrites a generated prefab's root scale with a
bare factor. Blender masked the defect during PR #129's verification: it reads
the FBX values at face value, so the FBX renders full-size there while Unity
applies the declared centimetre units.

## Fix

One line in `Hunter3D.WeaponProp` (`Hunter3D.Weapons.cs`): scale **relative to
the prefab's authored root scale** instead of replacing it —

```csharp
inst.transform.localScale = prefab.transform.localScale * u;
```

For the current props that restores 0.0194 × 100 × u ≈ 1.55·u tip reach,
matching the procedural blade's registration (`_tip` unchanged). For any future
prop whose FBX declares units correctly (root scale 1) it reduces to today's
behaviour. The procedural fallback (prefab missing → `WeaponProp` returns null
→ `BuildProceduralKaiBlade`, sphere chain links) is untouched, as is all
hunter/monster loading.

Alternatives considered:

- *Importer fix* (`WeaponPropImporter`: `importer.useFileScale = false`) —
  would make these seven FBXs import at root scale 1, but breaks 100× the
  other way if a future prop FBX (e.g. straight from Meshy) declares its units
  correctly. Kept out; the runtime fix is correct for both.
- *Re-exporting the FBXs with corrected units* — binary churn, and Blender's
  own import view is what hid the problem in the first place.
- *Loading the FBXs directly at runtime* (the original suspicion, when it
  looked like prefabs might be missing) — unnecessary: generation, inclusion
  and loading are all proven working above.

## Verification

- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors.
- Device check still owed after merge + a fresh build: Kai at S rank in battle
  holds the ornate dagger at full size with the sculpted chain draped from the
  pommel; rank changes swap the blade (E…S); grip seating/orientation remain
  Subarna's call, as recorded in PR #129.
