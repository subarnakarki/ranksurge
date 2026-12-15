# Missing-hunters import — mirelle and ezra (web packs), hollis to follow

2026-12-14 evening. Subarna found Mirelle fighting as a flat portrait card on device
and asked why. Audit against the canonical roster
(plans/2026-12-14-character-id-roster.md): exactly three hunters had no 3D model —
`mirelle`, `ezra`, `hollis`. Their batch 2 packs held other hunters' models, the
corrected exports were made on 2026-12-14, and the imports never ran: the API batch
(#95/#96) and the leg fix (#98) covered other hunters. A hunter with no model falls
back to the portrait card, which is how the gap presented.

## This PR: mirelle + ezra from their verified Drive packs

- Sources: Drive `model-parts` packs hunter-mirelle (18 parts) and hunter-ezra
  (11 parts) — the portrait-verified exports of 2026-12-14. Each is one animated
  FBX (30 fps, ~55k tris, 28-bone mixamorig rig) plus base/normal/metallic/roughness
  maps.
- Processing: new `tools/models/merge_web_hunter.py` — merge_hunter.py's sibling
  for single-file web packs. Same strip, clip normalization (CLIP_MAP plus the
  web-only Skill_03 → Skill3), capsule sway mask into the "jiggle" layer, and the
  same FBX export settings. No decimation: both sit under the 61k threshold.
- Verified before shipping: Blender stills of the merged FBXs with the game
  textures — Mirelle (horns, black hair, red-black outfit, tail) and Ezra (silver
  hair, white lab coat) both match their portraits.
- Textures built like the shipped models: base 2K JPG, normal 1K PNG,
  metallic-smoothness 1K PNG (metallic in R, smoothness = inverted roughness in A).
- Sway masks (verts clear of the body capsules): mirelle chest 59 (small — her
  outfit hugs the torso capsule; the Odette pattern, documented not hidden), hair
  1,561, cloth 8,084; ezra hair 276, cloth 10,366, no chest (not passed the flag).
- Rig entries (HunterModels): ezra takes the standard library slots (Attack /
  DoubleCombo / TripleCombo, idles Idle1, Idle2, CombatIdle); mirelle Attack /
  DoubleCombo / CharmWhipHeartUltimate at the timing recorded for her in batch 2
  (2.40 / 2.97 — the clip measures 90 frames at 30 fps, 2.97 s). Both weapons are
  code-built already (whip, boomerang), so no weapon work is in this PR.
- The two batch 2 comments that said these hunters "wait for new exports" are
  updated to point here.

## Hollis: follows separately

No Drive pack exists for hollis (his batch 2 pack held toma's model). He is being
regenerated from his portrait through the Meshy API (image-to-3D task
01a277be-5700-7659-8707-6399c6bb458f, started 2026-12-14) and lands as his own PR
through the API pipeline (merge_hunter.py, Api() rig entry) once the rig and clips
complete — the same treatment as the 11 API hunters.

**Landed 2026-12-15 (Hollis import PR).** The first generation came out at half
density (7,986 faces; the task ran at a 7,500 target instead of 15,000). Subarna
chose to regenerate at the full target: image-to-3D task
01a27820-24ae-7120-a959-ed1bf7d3ec15 (15,545 faces), rig task
01a27820-c6ab-72cc-a477-dbbbd0cb71b5 (unity_humanoid, 1.9 m), animation tasks
01a27821-5aa0-706b-a025-015db3ec3dde and 01a27821-5d9f-7499-a198-8150a30e5b8d
(the standard 13 actions; Walking/Running came with the rig). Merged with
merge_hunter.py: 28 bones, 15 clips, 28,908 tris, render-verified in his Idle
pose before import. Like Bao, he was generated mid-stance with his sledgehammer
fused to both hands, so his in-engine rig check is still owed. With Hollis in,
every one of the 37 hunters has a real 3D model.
