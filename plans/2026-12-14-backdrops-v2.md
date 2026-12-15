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
