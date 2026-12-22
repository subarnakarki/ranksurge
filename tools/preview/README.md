# Hunter animation check

The page that previews every hunter, clip and attack effect in a browser. It is a
quick check, not a Unity render: in-engine captures still decide (see CLAUDE.md).

- `index.html` the page. `cloth()` in it, `Scripts/Game/HunterCloth.cs` and
  `tools/models/cloth_sim.py` run the same cloth steps: change all three together.
- `hunters.json` the roster, weapon placement, clip timing and the was/now notes.
- `fx_port.mjs` turns `SkillFx.cs` and `SkillFx.Signature.cs` into `fx_game.js`, and
  lists each hunter's effects. Run it after changing an effect. `fx_runtime.js`
  stands in for Unity (particles, lines, bloom, hit-stop).
- `build.sh <site> <ids>` bakes hunters into a site folder; `textures.py` makes the
  textures and portraits; `slim_glb.mjs` makes the smaller "before" copies;
  `gzip_site.py` packs `site/` into `pub/` for upload.
- Checks, run from a folder with `node_modules/three@0.147` and the site served on a
  local port: `clip_sheet.js` (clips from four sides), `fx_sheet.js` (effects by
  moment), `smoke.js` (the page loads and plays), `weapon_sheet.js` (each weapon beside
  the portrait), `hand_sheet.js` (does the hand close on the handle), `weapon_ground.js`
  (does a weapon go through the floor), `face_sheet.js`
  (portrait, old face, new face).
- Weapons and hands live in `tools/models`: `reshape_prop.py` gives a prop its portrait's
  proportions, `curl_hand.py` bends the fingers round the handle (run it on the open-handed
  mesh, before `author_clips.py` and `skirt_bones.py`), `grips_cs.py` writes the grips.
- Faces: `face_map.py` paints the portrait's face as a separate texture (last step, on the
  untouched base colour). `hair_weights.py` takes long hair and the waist off the arm bones.
- Looking at models: `cloth_view.py` (what counts as cloth or leg), `leg_slices.py`
  (are the leg bones inside the legs), `weapon_view.py` (props and their pivots).

Model repairs are in `tools/models`: `skirt_bones.py` (cloth bones), `leg_fit.py`
(move leg joints), `author_clips.py` (clips and grips), `grips_cs.py` (writes
`HunterGrips.cs`), `stretch_check.py` (the gate).
