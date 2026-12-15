# UI fixes: home overlaps, sky, map side buttons, locked boss, hunter text, story box

Version 1.1 · 2026-12-15

History
- 1.1 (2026-12-15): Shipped in PR #106 on Subarna's go ("merge if theres no blocking findings"). The rail step ended at 142, not 138. Review follow-ups: the map strip's quest and power lines sit above and below its centre line, Declutter rechecks after clamping a pin, and BestBand also tries band edges so it finds narrow clear gaps. The PR also fixed main's monster-model test compile and screenshot setup.
- 1.0 (2026-12-15): Subarna asked for UI improvements like the item details screen and named
  one himself: on the home screen the side buttons cover another button (his device screenshot).
  The review found eight problems; he chose "Fix them all as part of 1 PR". One PR, merged only
  on his go.

## The eight fixes, ranked

1. **Home side buttons cover place labels.** The right rail (Daily, Shop, Handbook, Settings) is
   fixed to the screen, while the place pins (Notice board, Summoning Gate, Arena hall) follow
   their buildings as the camera swings, so a pin can slide under the rail (Subarna's screenshot:
   "Notice board" behind Handbook, its badge behind Settings). Every frame, `PlaceSpots` now runs
   the projected pins through `ScreenLayout.Declutter`, which pushes any pin that overlaps the rail
   column to its left. The rail is tightened (step 150 to 142).
2. **Home place labels pile up.** Zoomed in, several buildings project to nearly the same point
   and their pins stack (the tutorial capture shows Lantern House, Barracks, Notice board and
   Summoning Gate on one spot). `Declutter` also separates overlapping pins along the shorter
   overlap, and keeps every pin between the top bar and the Next / Breach buttons. It is pure
   Core code with dotnet tests.
3. **White slab with lightning.** The rift in the sky is a quad on the opaque Arena shader, whose
   texture alpha is an emission mask, not transparency, so everything outside the tear drew as
   flat white. The rift moves to a new additive `Ranksurge/RiftGlow` shader (depth-tested, no depth
   write) that draws only the glow, still pulsed by the rift lamp through `_Emission`.
4. **Black band under the header.** On tall phones the vertical field of view reaches past the
   top of the sky quad and the camera clears to near-black. 3D arenas with a sky now set the
   camera's clear colour to the theme's sky-top colour (the colour at the quad's top edge), and
   every screen change resets it.
5. **Map side buttons cover the route.** Daily, Settings and Arena floated on the right over the
   painted path (Settings showed as a bare word), and the Rank card on the left covered it too.
   They move into one glass strip under the top bar: the Rank, daily quest and team power on the
   left, round Arena, Daily and Settings buttons on the right. `MapScreen.PadTop` grows by the
   strip's height, so the boss node fits below it.
6. **Locked boss is a black circle.** Tinting the boss portrait near-black left a plain disc. A
   locked boss now shows its portrait dimmed and grey with a lock badge, so the shape reads.
7. **Hunter page text over the portrait.** The title, weapon, type and lore print straight over
   the painted art. A dark glass panel now sits behind that block.
8. **Story box covers map stages.** The tutorial box always sat at the bottom (or a fixed top),
   so on the map Kai's line about the boss covered stage 1-1. `TutorialPrompt.Show` takes rects
   to avoid; `ScreenLayout.BestBand` picks the box height band that covers the fewest of them
   (the focused one counts most), keeping the old bottom spot when it is clear.

## Tests

- dotnet CoreTests: `ScreenLayoutTests` (rail push-out, overlap separation, bounds, BestBand).
- Capture run: the tutorial steps and map screens show the result; reviewed before asking for a merge.
