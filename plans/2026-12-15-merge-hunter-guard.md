# Merge-hunter absent-bone guard (2026-12-15)

## Background

PR #144 (`plans/2026-12-15-monster-clip-completion.md`) found why five monster
packs shipped with missing clips: Blender 4.2's FBX exporter
(`fbx_animations` → `validate_actions`) silently drops any non-active action
whose fcurve paths do not all resolve on the armature, and the Meshy clip
files carry curves for leaf "End" bones the rigged exports don't have.
`merge_monster.py` was fixed to drop fcurves whose bone is absent from the
rig when gathering a clip, and to record them in the summary's
`missing_bones`.

`merge_hunter.py` has the same latent trap. Its clip normalization (section
4) drops non-`pose.bones` curves but keeps `pose.bones` curves for bones the
rig does not have, so a hunter pack whose clips carry End-bone curves for a
rig that lacks them would lose whole actions at export, silently, the same
way. No hunter pack is currently affected — the model QA sweep (PR #142)
found the roster clip-complete — but any future hunter re-merge (a regen, a
rig fix) could trip it. This change ports the guard before that happens.

## Change

One file: `tools/models/merge_hunter.py`, section 4 (normalize clips), plus
the printed summary. Adapted to the hunter tool's structure:

- The hunter tool renames bones and action fcurve paths to the mixamorig
  names (section 3) *before* normalizing clips, so the guard runs in section
  4 against the post-rename rig bone set (`{b.name for b in arm.data.bones}`)
  — those are the names the exporter must resolve. In the same cleanup loop
  that already drops non-`pose.bones` curves, also drop a `pose.bones`
  curve whose bone is not in the rig; such a curve could never bind.
- Record the dropped bones per game clip in the summary as `missing_bones`,
  mirroring `merge_monster.py`'s field, so a future merge that sheds curves
  says so in its summary instead of staying silent.

No other behaviour changes: no game code, no models, no `.meta`, no tests.

## Verification

- **No behaviour change on current packs:** re-merge the sera-v2 source pack
  (`~/workspace/api-models/sera-v2/` — its rigged mesh matches the shipped
  model exactly: 30,443 tris, 15,564 verts) with the patched tool into a
  scratch file and compare against the shipped
  `unity/Assets/Ranksurge/Models/Hunters/sera/sera.fbx` inventory: same
  action list (the standard 15), same frame ranges, same tri count. The
  shipped pack is not overwritten. (Kai's packs are not used for this proof:
  the shipped Kai FBXs carry the extra `ChargedGroundSlam` clip restored by
  PR #134 outside this tool, so a stock re-merge cannot reproduce them.)
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors (no code
  impact expected — this is a Python tool only).

## Merge gate

Tool-only change; no model, weapon, animation, or texture is added or
changed, so the AGENTS.md screenshot rule does not apply. Independent review
per the usual workflow; the owner's device verdict is not needed for a
pipeline-tool guard whose proof is output equivalence.

## Outcome (2026-12-15)

Done as planned. The guard is in section 4 of `merge_hunter.py`, with
`missing_bones` added to the summary.

Equivalence proof — the sera-v2 pack re-merged with the patched tool into
scratch, inventoried from the exported FBX (Blender import: action names,
frame ranges, tri/vert counts), against the shipped model and two controls:

| file | actions | frame ranges | tris | verts |
|---|---|---|---|---|
| shipped `Hunters/sera/sera.fbx` | 15 (standard set) | — | 30,443 | 15,564 |
| patched re-merge | 15, identical | identical per action | 30,443 | 15,564 |
| unpatched re-merge (control) | 15, identical | identical per action | 30,443 | 15,564 |
| pack's own `sera-merged.fbx` (control) | 15, identical | identical per action | 30,443 | 15,564 |

Frame ranges (all four files): Attack 1–85, CombatIdle 1–51, Dead 1–90,
DoubleCombo 1–86, HitReaction 1–50, Idle 1–121, Idle1 1–57, Idle2 1–129,
RegularJump 1–57, Running 1–20, Skill1 1–33, Skill2 1–40, TripleCombo
1–131, Victory 1–257, Walking 1–32. The shipped pack was not overwritten;
the re-merges live in scratch only.

Why the trap is latent for hunters, confirmed by the same run: the hunter
rig keeps its leaf End bones (`HeadEnd`, `LeftMiddleDistalEnd`,
`LeftToesEnd`, `RightMiddleDistalEnd`, `RightToesEnd` — present in the
merged bone list, unrenamed because `BONE_MAP` has no entry for them), so
the clip files' End-bone curves resolve today and the patched merge's
`missing_bones` came back `{}` for sera. The guard only fires the day a rig
ships without one of those bones — which is exactly the monster case, where
the rigged exports lacked them.

