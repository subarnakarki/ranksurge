# Nadia and Pip regeneration from full-body art (2026-12-15)

## Root cause

The stance audit (2026-12-15) found Nadia's shipped model malformed (seated
idle, fused coat/leg cone, oversized left arm) and Pip's mesh truncated at
mid-thigh — no knees, shins or feet in any stance. PR #125 regenerated Ines
but had to leave Nadia and Pip out: three Meshy generations each, from their
portraits, reproduced the portraits' own mid-thigh crop exactly (task ids and
review renders in `~/workspace/api-models/nadia-v2/tasks.json` history and
`pip-v2/tasks.json` history). Both portraits
(`ranksurge-art/new/hunter-nadia.png`, `hunter-pip.png`) are framed to
mid-thigh, so image-to-3D never saw legs to build.

## Fix: full-body source art first

Each portrait was extended into a full-body portrait with the image
generator: same face, hair and outfit (Nadia: braid, yellow oilskin coat,
lantern, backpack; Pip: ear-flap cap, freckles, winter jacket, backpack, ice
dagger), extended below the crop with matching trousers and boots, neutral
standing pose, house style. Verified visually against the source portraits —
identity match, legs and feet complete.

- `~/workspace/api-models/nadia-v2/portrait-fullbody.png`
- `~/workspace/api-models/pip-v2/portrait-fullbody.png`

## Meshy regeneration (API, per hunter: gen 20 cr + rig 5 cr + clips 39 cr = 64 cr)

Standard pipeline: image-to-3D (meshy-t3-preview / meshy-7, 15,000 target
polycount) → rig (unity_humanoid, 1.9 m — same as their shipped rigs) → the
standard 13 clips (action_ids [0, 4, 8, 11, 12, 17, 18, 89, 92, 105, 178,
412, 466] in 10+3 batches; Walking/Running from the rig) →
`tools/models/merge_hunter.py` (Nadia with `--chest-sway`, Pip without —
Pip is 16, no chest sway). Both merges: 28 bones, 15 clips.

| Hunter | Gen task | Rig task | Clips A | Clips B | Faces |
|---|---|---|---|---|---|
| Nadia | 01a27aec-9d5b-77c1-b702-94a5371f3e2d | 01a27aee-47c9-751c-8912-f98b5ea7b917 | 01a27aee-f6b8-7218-b917-f335f0ad78c3 | 01a27aee-f964-77e4-af5c-7108424f17ce | 17,482 |
| Pip | 01a27af2-414a-704d-8def-992c02c09e0f | 01a27af3-994f-73f5-acf4-664d56b8a288 | 01a27af3-f93f-703e-adb2-5c3f07e7353f | 01a27af3-fd38-74b2-a38e-f4a2836ee8f8 | 16,781 |

## Verification

- Unrigged GLB review renders (front + back): identity matches the portraits;
  both models have complete, separate legs and boots — the crop is gone.
- Animated clay renders of the merged FBXs (`check-Idle1/Walking/Attack.png`
  in each api-models v2 folder):
  - Nadia — Idle1 standing upright, both feet planted; Walking shows a real
    stride with forward-bending knees; Attack lunges on both legs. No seated
    idle, no fused cone, arms proportional.
  - Pip — Idle1 standing, feet planted, full legs below the jacket for the
    first time; Walking mid-stride with correct knees; Attack lunges with
    the ice dagger, legs bent naturally.
- Weapon tips re-measured on the merged FBXs with the same probe that
  reproduces the shipped values exactly on the old FBXs:
  - Nadia lantern (LeftHand): (-0.2460, 0.9751, 0.2494) → (-0.1380, 0.9766, 0.1507)
  - Pip ice knife (RightHand): (-0.0486, 0.4587, 0.2777) → (-0.1175, 0.7758, 0.1878)
  `HunterModels.cs` updated with the new tips.
- Base textures re-extracted from the new gen GLBs (`<id>-base.jpg`);
  metallic-smoothness and normal maps unchanged (same as the Ines import).

## Import

- `Models/Hunters/nadia/nadia.fbx` + `nadia-base.jpg` replaced.
- `Models/Hunters/pip/pip.fbx` + `pip-base.jpg` replaced.
- Rig table entries unchanged (standard clip set; Nadia stays ApiStanding,
  Pip stays Api).
- Local gate: CoreTests / GameCheck / UgsCheck builds, 0 errors.

This completes the work PR #125 deferred. Device verdict still owed: Nadia
and Pip in battle (legs visible in idle/walk/attack at battle scale).
