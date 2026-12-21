# Boss portrait finals: the six audited regenerations ship as cut-ins

**Version 1.1** · history:

- 1.0 (2026-12-21): written from Subarna's confirmation today that the six regenerated finals from the 2026-12-18 boss portrait audit are the versions he approved and are correct. This plan ships exactly those six files as the boss cut-ins. The merge is Subarna's call, as with PR #193.
- 1.1 (2026-12-21): design-match pass against the in-game art, on Subarna's direction ("make sure they all match the current in game images") after he spotted that the Eclipse Wyrm final had drifted. Each final was compared against the boss's in-game battle art (`<id>-boss.png` on main, the primary reference) and current cut-in. Five matched as-is; the drake had drifted and was regenerated from the battle art (see "Design match against the in-game art" below). Only the drake's cut-in changes in this revision.

## The situation

- The 2026-12-18 boss portrait audit (`AUDIT.md` in the review set) checked all seven boss portraits against their written descriptions in `plans/art/gemini-prompts.md` and `GameData.cs`. Six failed on identity or framing and were regenerated to the written descriptions: Moonfang Alpha (wolf), Hive Knight (ant), Iron Colossus (golem), Crimson Warlord (orc), Rift Sovereign (demon), Eclipse Wyrm (drake). The Goblin Warlord passed and was **kept** — this plan does not touch his art.
- What shipped on 2026-12-19 in PR #174 (commit fe32a01) was a different set of generations: dark painterly full-length scenes, resized to 717×956. A pixel comparison on 2026-12-21 confirms the current cut-ins are different images from the audit finals (and from the audit's candidates), so this is a real replacement, not a re-ship of the same art.
- Subarna confirmed on 2026-12-21 that the audit finals are the approved, correct versions. They supersede the boss cut-in extensions PR #174 shipped.

## The mapping

Each final replaces the boss cut-in file in place. `Art.BossCutin` loads `Art/<id>-boss-cutin` by name, so no code changes.

| Final (review set) | Boss | Replaces |
|---|---|---|
| `wolf-boss-final.png` | Moonfang Alpha | `unity/Assets/Resources/Art/wolf-boss-cutin.png` |
| `ant-boss-final.png` | Hive Knight | `unity/Assets/Resources/Art/ant-boss-cutin.png` |
| `golem-boss-final.png` | Iron Colossus | `unity/Assets/Resources/Art/golem-boss-cutin.png` |
| `orc-boss-final.png` | Crimson Warlord | `unity/Assets/Resources/Art/orc-boss-cutin.png` |
| `demon-boss-final.png` | Rift Sovereign | `unity/Assets/Resources/Art/demon-boss-cutin.png` |
| `drake-boss-final.png` | Eclipse Wyrm | `unity/Assets/Resources/Art/drake-boss-cutin.png` |

## Design match against the in-game art (1.1)

Each final was checked against the boss's standing in-game image — the battle art `<id>-boss.png` on main — for silhouette, build, proportions, colors, and signature traits, and against the audit's written-description traits. Both had to hold.

| Boss | Verdict | Notes |
|---|---|---|
| Moonfang Alpha (wolf) | MATCHES as-is | Crescent brow mark, ember-orange veins, broken chain collar, muzzle scar, amber eyes — all identical to the battle art. |
| Hive Knight (ant) | MATCHES as-is | Acid-green eyes and joint glow, crested helm, blade-claw forelimbs, spiked carapace, segmented abdomen — same design as the battle art. |
| Iron Colossus (golem) | MATCHES as-is | Steel girders, concrete, broken glass, cold blue chest core, rebar shoulders, orbiting debris crown — the battle art on main is this same design. The final's material balance leans more blue-crystal; identity and build are unchanged. |
| Crimson Warlord (orc) | MATCHES as-is | Horned iron helm, tattered back banner, chest chains, spiked cleaver-maul, war paint, ember eyes — same design as the battle art. |
| Rift Sovereign (demon) | MATCHES as-is | Four-horn crown, long violet robes with magenta flame hems, magenta fissures, rift-shard halo, no wings — same design as the battle art. |
| Eclipse Wyrm (drake) | **DRIFTED — regenerated** | The audit final was a slim, long-necked wyrm in a calm profile pose; the in-game dragon is bulky and heavily muscled, with a thick neck and a massive densely-spiked head. Regenerated with the battle art as the reference image: same bulky build, head, chest eclipse with gold corona, ember spine ridge, and starfield wings — in the battle art's own low, snarling stance (not the other finals' neutral stance; matching his in-game pose was the point of the fix), on the finals' plain light-gray background. The original final is kept in the review set as `drake-boss-final-v1.png`. One residual: at portrait scale his eyes read as a glowing orange — the same read as the battle art itself; the description's eclipse-ring eye is visible in the v1 final but not in the in-game art. |

This is a fix that brings the art back in line with the existing in-game design and text; per AGENTS.md it needs no spec or `GameData` edit.

## Dimensions and format

- Finals: 1152×1536 PNG, RGB, exactly 3:4 — except the corrected drake, generated at 864×1184. Current cut-ins: 717×956 PNG, RGB, exactly 3:4.
- The finals are resized to 717×956 to match the files they replace — the same treatment PR #174 used. Aspect is identical for the five, so nothing is cropped and no character is stretched; only resolution changes, down to the slot's established size. The corrected drake's resize carries a ~3% horizontal difference (864×1184 → 717×956), imperceptible on the figure and stated here rather than hidden.
- No `.meta` files are tracked for this art (import runs through the editor's AssetPostprocessors), so replacing the PNG in place is the whole change, as with PR #196.

## Said plainly: the background treatment changes

- The finals are neutral model-reference portraits on a plain light-gray background. The cut-ins they replace are dark painterly full-length scenes. That is a deliberate, visible change of treatment, and it is the version Subarna approved on 2026-12-21.
- The `<id>-boss.png` battle art is **not** changed by this plan. It was painted on 2026-12-19 (commit 3dcd2a7) to match the scene cut-ins. The character designs match the finals (same traits the audit restored), but the battle art's dark scene treatment will no longer match the cut-ins' plain background. Re-deriving battle art from the finals is a possible follow-up for Subarna to call, not part of this PR.
- `monster-<id>.png` files are untouched, as is every other piece of art.

## Description sync

- No text changes. The audit found the *art* failing the existing written descriptions; the finals were regenerated to match those descriptions (crescent brow mark and ember veins on the wolf, acid-green joints on the ant, steel-and-concrete with a cold blue core on the golem, horned helm and back banner on the orc, violet robes and no wings on the demon, the black sun in the drake's chest). Per AGENTS.md, a fix that brings the art back in line with the existing text needs no spec or `GameData` edit; this line is that statement.

## Evidence and gate

- Before/after contact sheet: `plans/art/boss-portrait-finals/before-after.jpg` — current cut-in beside the shipped final for each of the six, labeled.
- Local gate: `unity/ci/CoreTests`, `GameCheck`, and `UgsCheck` build with 0 errors (the gate does not run Unity edit-mode tests; CI does).
- No models, animations, or textures change, so the in-engine screenshot rule for model PRs does not apply; the contact sheet is the visual evidence. The owner's device verdict remains the final visual gate, as always.
