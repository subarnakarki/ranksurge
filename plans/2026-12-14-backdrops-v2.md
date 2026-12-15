# Battle backdrops v2 — recomposed for the new battle layout

Subarna, after PRs #97/#99: "Lets remake the backgrounds for all the maps based on the new
changes." The 28 stage paintings were composed for the old framing — fighters landed on
market stalls, and busy detail sat exactly where the models stand. The v2 set is composed
for the tuned layout (PR #99):

## Composition spec (every painting)

- One continuous open floor across the lower half; its back edge runs straight across the
  whole width, target ~55% down from the top, so the spread 2+2 formation stands on open
  ground anywhere.
- The middle band stays calm and empty — nothing painted where the bigger models and their
  (now above-head) nameplates sit.
- Detail lives in the top third and the bottom foreground corners only.
- Stage 4 (boss) paintings put their focal dressing at the back right, matching the new
  boss slot: Warlord's Den's horned throne, Moonfang's wolf den, the Hive Throne,
  Colossus Forge's forge gate, Warlord's Pit's horned gate, Sovereign's crystal throne,
  Wyrm's bone nest.
- Same dark painterly style as the v1 set; each district keeps its identity and its map's
  look, stage names unchanged.

## Floor lines

(Superseded by the v3 section at the bottom of this doc — the values discussed here are
the v2 set's and no longer ship.)

`Art._floors` re-measured for the new paintings (generation-review estimates, verified by
`MapArtTests.EveryFighterStandsOnThePaintedFloor`, which checks `CameraBackdrop.Place` can
satisfy the floor contract for each value at four aspects). Most land at 0.47–0.59. Five sit
higher (more open floor): harbor-7-1 (0.38), skyline-4 (0.40), rift-core-2 (0.41),
harbor-7-4 (0.44), red-spire-1 (0.45) — each was regenerated once for exactly this and the
retry came out worse or no better, so the originals ship; the placement system adapts per
painting.

## Also in this PR (review follow-ups)

- `plans/2026-12-14-battle-layout-tuning.md`: corrected the painted-floor claim (the
  PR #99 review showed boss painted feet Y is 0.441 before and after, not eased).
- `plans/2026-12-14-leg-fix-regeneration.md`: v1.1 note recording that Odette's chest-sway
  red channel came out empty (the PR #98 review nit).
- `CaptureTests.cs`: the BatchTeams comment now names Odette and Dex as the regenerated
  hunters (PR #98 review nit).

The visual gate is Subarna's: the capture run's battle screens on the new paintings, then
his verdict on device.

## v3 replacement (2026-12-14, later the same evening) — supersedes the set above

Subarna redirected the remake twice: first "based on the original map and scenes" (the v2
set above invented new places; he wanted each stage's actual scene), then "need images
that players can stand on, so you can slightly adjust for the new placements". The set in
this PR is now the v3 paintings:

- Each painting is a repaint OF its original (the pre-#100 in-game painting), with the
  district map as a second reference, so every stage keeps its identity — same bridge,
  same den, same forge.
- Ground rule, verified per painting: one continuous open floor across the FULL width
  from the floor line down; the strip at the back edge and everything below it is plain
  standable ground — no stalls, water, stairs, walls or props under any feet; detail
  only above the back edge or in the bottom foreground corners; no mist band. Boss
  dressing sits fully above the floor's back edge.
- Verification: every painting passed a placement overlay — the battle formation's real
  slot projections (framing-v3 camera, PR #101) drawn over the painting exactly as
  CameraBackdrop.Place puts it on screen; a painting shipped only when every feet
  ellipse sat on open ground. The stage-3 bridge/stair scenes (Void Bridge, Spire
  Bridge, Eclipse Stair) each failed twice before their compositions gave up the
  central staircase.
- Warlord's Den (old-market-4): at Subarna's note, the hall is lightning-struck and
  broken — bolt scar, collapsed scorched roof — as in the original scene.
- Known look caveat: rift-core-4's floor reads very glossy (polished obsidian). It
  passes the stand-on check; a matte redo is a look call, not a correctness one.

Floor values are the overlay-verified ones in the table this PR ships in Art._floors
(old-market 0.50/0.61/0.66/0.64; harbor-7 0.66/0.48/0.49/0.50; subway-9 0.57/0.64/0.72/
0.68; skyline 0.70/0.66/0.72/0.72; red-spire 0.55/0.67/0.51/0.62; rift-core 0.72/0.69/
0.51/0.66; hollow-sun 0.51/0.565/0.59/0.615). Merge PR #101 (framing v3) first: these
floors were verified under its camera, and the boss slot it ships is the one the
overlays used.
