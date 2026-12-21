# Boss cut-in scenes: painted backgrounds for the six approved designs

**Version 1.0** · history:

- 1.0 (2026-12-21): written from Subarna's device test of PR #198's cut-ins the same day. His words: "why are the boss cards looking like this now? I like it better with a background."

## The situation

- PR #198 shipped the six approved boss finals (wolf, ant, golem, orc, demon, drake) as the boss cut-ins. Those finals are model-reference portraits on a plain light-gray background — right for approving a design, wrong for the full-screen cut-in slot, where the light rectangle reads as pasted over the dark battle scene behind it.
- Subarna wants the cut-ins to have painted scene backgrounds again, like the pre-#198 versions — but with the CURRENT approved character designs from #198, not the old scene generations' drifted designs.
- The Goblin Warlord's cut-in already has a full painted scene background (night market street) and is **not touched** by this plan.

## Method

- For each boss, generate a new cut-in with Gemini using the approved final (`<id>-boss-final.png` in the 2026-12-18 audit review set; for the drake, the corrected in-game-matching final) as the reference image. The prompt demands the exact same character — identical design, colors, build, signature traits — standing in a full painted scene themed to its district, full-bleed, no plain backdrop, no text.
- District scenes: wolf — Harbor 7 docks at night; ant — Subway Line 9 tunnels; golem — Skyline Towers heights; orc — Red Spire war camp; demon — Rift Core void rift; drake — Hollow Sun eclipse sky over the Wyrm's Nest.
- QA rule: every generation is compared against its approved final for silhouette/build, colors, and the signature traits listed in the audit (wolf: crescent brow mark, ember veins, broken chain collar, muzzle scar; ant: acid-green eyes/joints, crested helm, blade-claw forelimbs; golem: steel/concrete/glass, cold blue chest core, rebar shoulders, debris crown; orc: horned iron helm, back banner, ember-orange eyes, war paint; demon: four-horn crown, violet robes with magenta flame hems, magenta fissures, rift ring, no wings; drake: bulky build, chest eclipse with gold corona, ember spines, starfield wings). Up to 3 rolls per boss. A boss whose design will not hold in a scene after 3 rolls keeps its plain #198 cut-in and is reported as held — a drifted design is never shipped.
- Output is resized/cropped to exactly 717×956 (3:4, the cut-in slot) without distorting the character, and replaces the cut-in file in place. `Art.BossCutin` loads `Art/<id>-boss-cutin` by name, so no code changes.
- A verification sheet (approved final beside the new scene cut-in, per boss) is embedded in the PR.
- Merge gates are waived for this round on Subarna's instruction ("get them all in main so I can do the testing"); his device verdict remains the final visual check.

## As built (2026-12-21)

All six scene versions passed QA on the **first roll** — no re-rolls needed, no boss held at plain:

| Boss | Scene | QA against the approved final |
|---|---|---|
| Moonfang Alpha (wolf) | Moonlit Harbor 7 dockyard, ships and lanterns | Crescent brow mark, ember veins, broken chain collar, muzzle scar all present |
| Hive Knight (ant) | Subway Line 9 tunnel, derelict train, green emergency lights | Acid-green eyes/joints, crested helm, blade-claw forelimbs, abdomen all present (one wall sign carries illegible texture marks, no readable text) |
| Iron Colossus (golem) | Skyline Towers rooftops at dusk, clouds below | Steel/concrete/glass build, cold blue chest core, rebar shoulders, orbiting debris crown all present |
| Crimson Warlord (orc) | Red Spire war camp, bonfires and tents | Horned iron helm, back banner, ember-orange eyes, war paint, cleaver-maul all present |
| Rift Sovereign (demon) | Rift Core void, floating platform before the rift | Four-horn crown, violet robes with magenta flame hems, magenta fissures, rift shards, no wings |
| Eclipse Wyrm (drake) | Wyrm's Nest under the Hollow Sun eclipse, aurora sky | Bulky build, chest eclipse with gold corona (kept in the chest, with the sky's black sun behind as the district lore describes), ember spines, starfield wings |

Generations came back 864×1184 and were center-cropped to 3:4 and resized to 717×956 — no character distortion. The verification sheet is `plans/art/boss-cutin-scenes/before-after.jpg`. No character design changed in this PR — the same approved designs in scene settings — so per the description-sync rule's exception, no design text changes; the descriptions already describe these characters.
