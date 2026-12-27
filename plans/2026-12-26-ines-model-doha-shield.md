# Ines's new model and Doha's new shield

**Version 1.1** (2026-12-26): built, Doha's shield 1.8 times bigger, waits for a second agent's review and Subarna's look on a phone.

Subarna asked: "also ines needs legs", and "redo the shield for the big defense guy" (Doha). Part of
[Hunters match their portraits](2026-12-25-hunters-match-portraits.md).

## Ines

Her old model was half kneeling, with the legs lost in the scarf, and the staff was part of the body.

- **Body:** a new Meshy model from a full-body picture Subarna approved ([sheet](art/ines-model-doha-shield/ines-sheet.jpg)),
  reduced to 35,000 triangles.
- **Skeleton and clips: Blender, no credits**, after Subarna said Blender is fine. `tools/models/rig_from_donor.py` fits
  Kai E's 24-bone skeleton and clip library to her joints. `author_clips.py` then gives her the same staff moves as before.
- **Staff: Blender, no credits.** `agent-tools/build_ines_staff.py` makes it from the portrait: twisted roots, a leather grip,
  brass collars, a carved cage and a glowing crystal. It is a prop now, so her in-mesh weapon entry is gone.
- **Paint:** `repaint_hunter.py`, with an `ines` recipe.
- The portrait's long scarf end is left out: loose cloth fused with her legs is what broke the old model.

Meshy credits: **39 of the 130 approved**, API pool (picture 9, model 30). 395 left.

`ines.fbx.meta` stored the old kneeling skeleton, which put her feet 17% of her height below the ground. Its `human` and `skeleton`
lists were emptied, and Unity wrote them again from the new file. Do the same for any remade hunter whose rest pose changes.

## Doha

`agent-tools/build_doha_shield.py` builds the shield in the portrait: steel with gold edges, behind a dome of gold hexagons you can
see through. It keeps the dome (the 2026-12-16 decision) and the grip. 3,938 triangles, 6,000 before.

The first build kept the old size. Subarna: "the weapon is too small, it should be way bigger", so shield and dome are now **1.8 times
the old size**, about 70% of his height across. They stand a little further from the arm, so the rim clears his legs. The registered tip
moves from 0.906 to 1.430.
The gold is bright paint; it does not give off light.

## Checks, on a Mac

| Check | Result |
|---|---|
| Unity edit-mode tests | 423 of 423 |
| Core tests | 362 of 362 |
| GameCheck, UgsCheck | 0 errors |
| Ines, stretch gate | 33 (old model 387) |
| Ines, feet off the ground in idle | 0.0000 |

## Pictures

- In the engine: [before and after](art/ines-model-doha-shield/engine-before-after.jpg).
- Previews: [Ines's poses](art/ines-model-doha-shield/ines-poses.jpg), [Doha's shield from all sides](art/ines-model-doha-shield/doha-shield-sides.jpg),
  [battle scale](art/ines-model-doha-shield/battle-scale.jpg).

## Known

- In idle the staff's foot stands in front of her right boot and can touch it.
- A few skin-coloured hair tips by the jaw, seen only close up.
