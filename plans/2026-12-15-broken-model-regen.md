
## Outcome (2026-12-15)

- **ines — DONE.** Gen `01a27adc-8d11` (16,191 faces) verified full-body
  against the portrait; rig `01a27ae0-be65` (unity_humanoid, 1.7 m); clips
  `01a27ae2-84c3` / `01a27ae2-843a`; merged 28 bones / 15 clips / 29,597 tris.
  Joint probes on the merged FBX prove the defect is gone: in Idle1, Walking
  and Victory both knees bend forward and the toes reach z 0.007–0.072 (the old
  pack's feet never left knee height, pointing backward). Staff tip
  re-measured (0.3828, 0.9888, 0.0476) and `HunterModels.cs` updated. Pack:
  `~/workspace/api-models/ines-v2/`.
- **nadia — BLOCKED.** Three generations (`01a27adc-8c01`, `01a27ae0-c201`,
  `01a27ae3-405d`) all reproduce the portrait's mid-thigh crop: identity is
  excellent (face, braid, lantern, oilskin coat) but no generation has knees,
  shins or feet. Not rigged, not imported. Unblock: a full-body Nadia source
  image, then rerun this plan.
- **pip — BLOCKED.** Three generations (`01a27adc-8dc5`, `01a27ae0-c20c`,
  `01a27ae3-41f3`) all reproduce the portrait's mid-thigh crop — the same
  failure the shipped pack has, from the same portrait. Identity is excellent
  (cap, freckles, ice dagger, backpack). Not rigged, not imported. Unblock: a
  full-body Pip source image, then rerun this plan.

Credits spent: ines 64 (20 gen + 5 rig + 39 clips); nadia 60 (3 gens);
pip 60 (3 gens). Total 184. Pool after: ~1,461.
