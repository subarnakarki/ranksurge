# Hunters repainted to match their portraits

**Version 1.0** (2026-12-25): the first ten are painted, waiting for a second agent's review and Subarna's look on a phone.

Subarna: "i want everyone to look similar to the portrait and high quality". Repainting textures costs no Meshy credits. Shapes,
skeletons, animations and weapons do not change.

## Why they looked cheap

All ten had one shine value (128) over skin, cloth, leather and metal, so everything looked like vinyl. The dark clothes were
almost black, which hid folds that are in the texture, and some skin was much paler than in the portrait.

## Steps

| Step | Hunters | Status |
|---|---|---|
| 1 | Lucien, Nadia, Corvin, Tavita, Kofi, Dex, Haru, Teo, Bao, Pip | painted |
| 2 | the others whose model already matches the portrait, and Kai D to S, about ten at a time | next |
| 3 | new models: Ines first (her lower legs are stumps), then Isolde, Jax, Lio and Mina | Ines's sheet is made, waiting for approval |

## How

`agent-tools/bake_folds.py` maps fold shadow and edges from the shipped model. `agent-tools/repaint_hunter.py` finds each
material by colour and height, moves its colour toward the portrait, paints in the folds and worn edges, and gives it its own
shine. Each hunter has a recipe in that file. Always start from the unpainted textures, which are in git before this change.

## Checks

| Check | Result |
|---|---|
| Unity edit-mode tests, on a Mac | 407 of 407 |
| Core tests, GameCheck, UgsCheck | pass, 0 errors |

In the engine, with the game's own lighting: [first five](art/hunters-match-portraits-1/engine-before-after-1.jpg),
[last five](art/hunters-match-portraits-1/engine-before-after-2.jpg). The before and after idle poses are different moments of
the same clips. Preview, not in-engine: [all ten at the same scale](art/hunters-match-portraits-1/same-scale.jpg).

## Paint cannot fix

- Bao's jacket has torn, floating pieces at the hem and cuffs. They are in the 3D shape.
- Pip smiles; the portrait is serious. Nadia's scarf is brown knit; the portrait's is blue. Corvin wears an apron the portrait lacks.
- Kofi's shoes had light stripes like a real brand's. They are painted out.
