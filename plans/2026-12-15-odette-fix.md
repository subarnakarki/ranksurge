# Odette fix: legs-visible regeneration (2026-12-15)

## Why

Subarna's device screenshot (Skyline Towers 4-3, Hard) shows Odette seated on the
ground mid-battle in her pink feather gown, reading as broken. The stance audit
(`~/workspace/your_files/hunter-stance-audit.md`) flagged her as GARMENT/SCALE,
device-confirmed. She was not regenerated in the 2026-12-15 full-length batches
(her portrait is full-length), so this PR is her dedicated fix.

## Diagnosis (which clips seat her)

Her rig entry is `["odette"] = Api()`: idles {Idle1, Idle2, CombatIdle}, slots
Basic = Attack (1.07/2.80), Skill = DoubleCombo (0.63/2.83), Ultimate =
TripleCombo (0.77/4.33) at 30 fps. The battle controller triggers the animator
states Basic/Skill/Ultimate, fed by those SlotClips. The pack also ships the
library clips Skill1/Skill2, but **no slot references them** — the seated look
in battle does not come from the clip named Skill1.

Measured on the shipped FBX (Blender bounds height, idle reference 2.00):

| Clip | Slot | Mid-frame height | Read |
|---|---|---|---|
| Idle1 | idle | 2.00 | standing, but skirt is a solid mass — no legs |
| Attack | Basic | **1.46** (73% of idle) | shared clip's pelvis drop; on the solid gown it reads as seated on the ground |
| DoubleCombo | Skill | kneeling dip, pelvis near ground | hidden legs + solid skirt = seated read |
| Skill1 | *(not slotted)* | 1.40 | a literal seated ground split — ships in the pack, never played |

Three compounding causes:

1. **Mesh**: the feather skirt is one solid mass from waist to ground in all 16
   clips. Her legs exist but are never visible, so every pelvis drop reads as
   "sitting in a dress" instead of a lunge or kneel.
2. **Shared clips**: the shared Attack bottoms out at ~67–73% of standing
   height roster-wide, and DoubleCombo kneels. On pants/armor models these read
   as lunges; on a solid gown they read as sitting.
3. **Scale/bulk**: idle bounds 2.02 vs roster median 1.881 (Kai-S 1.82) — the
   tallest read on the roster, and the gown's width inflates her further,
   worst in a front slot. CombatIdle (the Combat_Stance crouch, in her idle
   rotation) keeps her low and legless-looking even at rest.

## Fix

1. **Variant portrait** (`~/workspace/api-models/odette-v2/portrait-legs.png`):
   same character (face, blonde updo, feather hairpiece, pink sequined corset,
   both fans, garter razor) but the feathers form a hip sash + train behind and
   at her sides — the front is open, both legs fully visible in stockings with
   pink heels, full body head-to-heels. The original portrait is untouched.
   Note the original portrait already showed her legs (burlesque outfit,
   feather train at the sides); Meshy fused the train + legs into a cone on the
   shipped model. The variant makes the open front and separate legs
   unambiguous for the generator.
2. **Regenerate via Meshy API** from the variant: image-to-3d
   (meshy-t3-preview / meshy-7, 15,000 target), rig unity_humanoid at 1.9 m
   (roster standard; the game normalizes scale at runtime), the standard 13
   actions in two batches — her slot set is the standard Api() set, so no
   custom slot clips exist to preserve. Merge with `merge_hunter.py
   --chest-sway` (she is in ChestSwayIds), 28 bones / 15 clips expected.
3. **Import**: replace `Models/Hunters/odette/odette.fbx` + `odette-base.jpg`
   (flat normal / metallic-smoothness placeholders stay, same as the other API
   imports). Re-measure the fan tip (`ModeledWeapon` RightHand) on the new
   FBX and update HunterModels.cs if it moved.

## Shared-clip verdict for gown models

The seated read is primarily a **mesh problem amplifying a shared-clip
trait**, not a wrong clip choice: calla and coralie play the same shared
Attack and read as lunging because their slit dresses show legs. With legs
visible, Odette's Attack drop should read the same way. A standing library
action does exist (SpellCast, amara's Skill slot, 0.60/2.27), but swapping
Odette's Skill slot from DoubleCombo to SpellCast would change her skill's
animation identity and timing to treat a symptom the mesh fix addresses — not
justified. **No rig-table change in this PR** beyond the fan-tip re-measure;
the after-renders below are the check.

## Outcome

**Variant art**: `portrait-legs.png` verified — identity holds (face, updo,
hairpiece, corset, both fans, garter razor), front fully open, both legs and
pink heels in frame, feathers as hip sash + train behind/at the sides.

**Meshy** (API pool; this fix spent **64 credits**: gen 20 + rig 5 + clips
30 + 9; pool was 2,635 when checked before generation and is shared with
the parallel Kai batch):

| Step | Task id |
|---|---|
| Gen | `01a27b8b-6223-7077-b6b2-f331725f692d` |
| Rig | `01a27b8d-5f80-73ba-8109-901b00f832f8` |
| Clips A (10 actions) | `01a27b8e-aeaf-77fe-ab6c-77fbbc9d2f27` |
| Clips B (3 actions) | `01a27b90-9511-72ae-8bc7-6bd5dd9f3864` |

First generation accepted: unrigged render shows both legs as separate
geometry in front of the train — not a cone. Merged pack: 28 bones, 15 clips,
16,061 verts / 25,600 tris. Sway mask matches the shipped pack's pattern
(chest channel 0 — the "Odette pattern"; hair 1,630 and cloth 6,854 verts
painted).

**Heights, before → after** (same Blender bounds method; idle = reference):

| Clip | Before | After | Note |
|---|---|---|---|
| Idle1 | 2.00 | **1.88** | now exactly the roster median (1.881) — the +11%-over-Kai read is gone |
| Attack mid (Basic slot) | 1.46 | 1.33 | 73% → 71% of idle: the shared clip's pelvis drop is unchanged, as expected |
| Skill1 mid (unslotted) | 1.40 | 1.43 | still ships, still unplayed |

**The difference is the read, not the drop.** Animated renders of the new
pack (in `~/workspace/api-models/odette-v2/check-*.png`): Idle1 stands with a
full leg visible in front of the train; Attack's low frame is a wide lunge
with both legs extended; DoubleCombo's mid-frame is a dance-like strike with
one leg planted, one extended; Walking strides with feet visible. The seated
read is gone because the legs are visible — confirming the shared-clip
verdict above, so no rig-table swap was made.

**Fan tip** re-measured with the standard probe (reproduces the shipped
value exactly on the old FBX): (0.3549, 0.8471, 0.1243) → **(0.0681, 0.9453,
0.1644)** — the fan now sits higher, beside her head, as in the variant
portrait. Updated in HunterModels.cs.

Still owed: Subarna's device verdict (Odette in battle, especially the front
slot at Skyline) — clay renders verify geometry and poses, not the in-game
read at battle scale.
