# Kai full-length regeneration: all ranks E–S (2026-12-15)

## Why

The portrait audit found every Kai portrait (base + E, D, C, B, A, S) is a
knee-crop: the figure ends at the knees, so Meshy has to guess the shins and
boots — the same failure that truncated Pip's shipped model. Subarna's order:
"Generate new portrait for anyone that doesn't have a full length and then
generate models" — and, for Kai specifically, "Regen his also."

Note: `hunter-kai.png` (base) is byte-identical to `hunter-kai-e.png`, and the
game resolves base Kai to the rank models (`KaiModels = kai-e … kai-s`), so
there are six models to regenerate, fed by six distinct full-length portraits
(the base portrait shares the E extension).

## Fix

Per rank, the same API pipeline as the Ines regen (PR #125):

1. Full-length portrait: extend the rank portrait to a complete standing
   full-body image (same face, hair, outfit per rank; Kai's weapon stays a
   SHORT broad chain-dagger, blade ≈ 2× grip, chain at the guard/wrist —
   never a longsword). Saved to `~/workspace/api-models/kai-<rank>-v2/`.
2. Image-to-3D: `meshy-t3-preview` + `meshy-7`, target 15,000 quads (20 cr).
3. Render-verify the unrigged model against the rank portrait before spending
   more credits: identity, complete legs with boots, dagger reads short.
   Regenerate on a wrong result (max 2 tries per rank).
4. Rig: `unity_humanoid`, height 1.8 m (5 cr; includes Walking/Running).
5. Animations: the standard 13 action_ids in two requests (clips-a:
   0, 4, 8, 11, 12, 17, 18, 89, 92, 105; clips-b: 178, 412, 466), 3 cr each.
6. Merge with `tools/models/merge_hunter.py` (28 bones, 15 clips expected;
   no `--chest-sway` — Kai is not in `ChestSwayIds`).
7. Render-verify animated poses on the merged FBX: Idle1 standing (feet
   planted), Walking (strides, not glides), Attack (dagger + chain read).
8. Replace `Models/Hunters/kai-<rank>/kai-<rank>.fbx` and
   `kai-<rank>-base.jpg` (2K base colour from the new GLB). The flat normal
   and neutral metallic-smoothness maps are placeholders and stay. Kai has no
   `ModeledWeapons` entry (his chain-dagger is the code-built prop system),
   so no `HunterModels.cs` changes are expected.

New packs land in `~/workspace/api-models/kai-<rank>-v2/` with a `tasks.json`
recording gen/rig/clips task ids; the old packs stay untouched as fallback.

## Cost

64 cr per model (20 gen + 5 rig + 39 clips), 384 cr for the six, plus any
regeneration retries. API pool balance at start: 3,905 cr (after Subarna's
2026-12-15 top-up).

## Gate

Local builds: CoreTests, GameCheck, UgsCheck (0 errors). PR for separate
review; not merged by the author.

## Portraits (done, all verified by eye against the rank originals)

- **e (= base)** — PASS. Patched olive jacket, tattered rust-orange scarf,
  patched cargo pants, metal kneepads, worn boots fully in frame; short rusty
  dagger with chain at the right wrist.
- **d** — PASS. Worn dark leather jacket, brown strap harness, thigh straps
  and pouches, kneepads, armored boots in frame; chain on the left forearm.
  The blade reads as a broad machete-dagger (as in the source portrait).
- **c** — PASS. Polished dark pauldrons with gold rune cracks, glowing rune
  dagger, chains, kneepads, boots in frame.
- **b** — PASS. Dark plate cuirass and layered pauldrons with gold lava
  cracks, glowing rune dagger, gold forearm chains, armored boots in frame.
- **a** — PASS. Black long coat with gold trim and rune-etched pauldrons,
  gold chains swirling, short rune dagger, boots in frame.
- **s** — PASS. Ornate black-and-gold armor and long coat, gold chain halo,
  studded gauntlets, ornate armored boots in frame; dagger on the long side
  of short, still a one-handed chain-dagger, not a longsword.

## Outcome (2026-12-15) — all six ranks DONE

Every rank: unrigged render verified against its full-length portrait
(identity, complete legs with boots), merged pack = 28 bones / 15 clips,
animated Idle1 / Walking / Attack clay renders verified (feet planted,
real stride, no floating geometry). Rig height 1.8 m for all ranks.
Packs: `~/workspace/api-models/kai-<rank>-v2/` (tasks.json in each).

- **kai-e (= base)** — gen `01a27af7-8636` (17,723 faces), rig
  `01a27afa-8e6f`, clips `01a27afb-5f10` / `01a27afb-62be`; merged 31,821
  tris. The cleanest of the set: short rusty dagger in hand, chain wrapped
  on the wrist, kneepads and boots exactly as the portrait.
- **kai-d** — gen `01a27b00-5f9a` (15,840 faces), rig `01a27b01-0ea2`,
  clips `01a27b01-a35d` / `01a27b03-9507`; merged 28,104 tris. Note: the
  in-mesh blade reads as a broad machete-dagger — the longest of the set —
  but it is faithful to the D source portrait and is not a longsword.
- **kai-c** — gen `01a27b04-6103`, rig `01a27b05-43f7`, clips
  `01a27b05-d714` / `01a27b07-a490`; merged 28,319 tris. Gold rune cracks
  on the pauldrons and the rune dagger both carried over.
- **kai-b** — gen `01a27b08-82b8`, rig `01a27b09-3c38`, clips
  `01a27b09-daf3` / `01a27b0b-b060`; merged 29,585 tris. Plate cuirass,
  gold chains on the forearm, chain at the dagger guard.
- **kai-a** — gen `01a27b0c-7fcc`, rig `01a27b0d-2e6b`, clips
  `01a27b0d-cb28` / `01a27b0f-9352`; merged 31,752 tris. Long coat with
  gold trim; the portrait's swirling gold chain is baked across the shins
  and follows the legs. The in-mesh dagger is a small curved blade partly
  tangled in its chain — the weakest weapon read of the set, but short.
- **kai-s** — accepted gen `01a27b1a-fd44`, rig `01a27b1b-e681`, clips
  `01a27b1c-7790` / `01a27b1e-a336`; merged 29,395 tris. **Three attempts
  needed**: gens `01a27b10-62e5` and `01a27b16-2b9b` both displaced the
  dagger blade into a flat bar floating across the shins (rejected;
  renders kept in the pack). The accepted third gen has a clean body,
  outfit, legs and a properly modelled chain, but Meshy reduced the
  in-mesh dagger to a small gold grip fragment in the right hand. That is
  acceptable in game: Kai's chain-blade is built procedurally at the hand
  socket (`Hunter3D.BuildKaiWeapon`), so the fragment reads as the
  guard/pommel under the real blade. Flagged for the device check.

Credits: 512 spent on Kai (6 ranks × 64, plus 2 rejected S pipelines at
64 each). Pool after: 2,635 cr (shared with the parallel batches).

No `HunterModels.cs` changes: Kai has no `ModeledWeapons` entry and is not
in `ChestSwayIds`; rig clip slots are unchanged (same 13 actions).
