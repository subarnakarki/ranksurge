# Team and gear screens: the build

- Status: 1.1, built. Checked outside Unity only; waiting for Subarna's look on a phone
- Asked for by Subarna, 2026-12-24: "yes to all three, start building the team and gear screens."
- Designs: [team and gear review](2026-12-24-team-and-gear-review.md), pictures 8, 9 and 10 in `art/rift-ui/`

## Decided

1. Item ranks go in: S from 85%, A from 68%, B from 50%, C from 32%, D below. About 1 Legendary drop in 25 is an S.
2. Weapons only add stats. The 3D weapon stays the hunter's own, and the screen says so.
3. "Suggested power" stays on the fight sheet. No screen shows a chance of winning.

## Rules (Core, with tests)

- `ItemRank`: how high a piece's extra stats landed between the worst and best they could roll. Commons have no extra stats, so no rank; selling counts them with D.
- `GearFit`: what one piece is worth to one hunter, in the same points auto-equip uses (item scores and set bonuses), so "Better" and "Wear better gear" agree.
- `Selling`: a rule (which rarities, up to which rank, keep each hunter's best upgrade, keep the best rolls of chosen stats), what it would take, selling, and undo. Worn, kept safe, Relic, forged, duo, evolved and infused gear is never taken.
- New drops can follow the same rule. It reuses the auto-salvage settings and adds a rank limit and kept stats. Saves from before read as "any rank", which is what they did.
- `TeamHelp`: who shields and who heals, read from each hunter's own skills, so new hunters need no extra data.
- One undo for anything that moves gear between hunters.

## Screens (Game)

- **Team** (`TeamScreen`): the one place a team is changed, opened from the fight, the hunter list and a hunter's page. Back returns there, with the oaths still picked.
- **Hunters** (`RosterScreen`): stays the collection. Its team strip opens the team screen instead of having a second way to swap.
- **Gear** (`GearScreen`): the hunter's live 3D model to turn and zoom, seven slots, five stats, set progress, "Wear better gear" with a preview, undo.
- **Pick, improve, stash, sell**: opened over the gear screen. The bulk and auto-salvage sheets go; "Sell" replaces "Salvage" and "Keep safe" replaces "Lock".
- Look: the mocks' cut corners, torn edge, orange button and Big Shoulders headlines (SIL Open Font License), in `Rift.cs`. Shapes are drawn in code, and new hunters need no new art.

- **Oaths**: the three pictures now show what is lost (a crossed-out heal, a crossed-out burst, half a heart), per Subarna ("the icons for oats dont really make sense"). Drawn by `agent-tools/oath-icons.js`, used in the game and the mocks. The rest of the breach screen is unchanged.

## Found while checking

"Better" comes from the game's own auto-equip points, which count +1% attack the same at level 1 and level 72. In 220 offers per level on made-up stashes, following it lowered a hunter's power in 3% of offers at level 12 and 15% at level 72 (on average it still raised power by 7% there). The screen shows every stat that would drop before anything is worn. Changing the points changes auto-equip and "keep each hunter's best upgrade", so it waits for Subarna.

## How it is checked

- Edit-mode tests for every rule above, the local gate at 0 errors, and `stash-sim` run on the new rules must match the numbers in the review.
- `agent-tools/ui-preview` runs the real screen code outside Unity against a small stand-in for Unity's layout and draws it in a browser. It shows layout, words and what taps do, not the 3D or the engine's own drawing.
- Previews of the real code (not in-engine screenshots): [team and gear](art/rift-ui/11-built-team-and-gear.jpg), [pick, improve, stash, sell](art/rift-ui/12-built-pick-improve-stash-sell.jpg).
- **Not checked here:** the engine and a phone. Subarna's phone is the final check.

## Left for later

The other redesigned screens, including the breach screen with its oaths, wait for a pick.
