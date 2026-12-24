# Every review finding: the build

Version 1.2, 2026-12-23. The owner asked for every finding from every skill review to be fixed in one new pull request, after
#212 is merged. All nine groups are built. Numbers are the finding numbers in each review; the reviews hold the evidence and fixes.
One pull request, one commit per group below, so each part can be reviewed and undone alone.

Reviews: [save](2026-12-23-save-safety-review.md), [screens](2026-12-23-ui-ux-review.md), [sound](2026-12-23-audio-review.md),
[animation](2026-12-23-animation-camera-review.md), [visuals](2026-12-23-visuals-review.md), [balance](2026-12-23-balance-review.md),
[code](2026-12-23-code-build-review.md), and what was left of [feel](2026-12-23-battle-feel-review.md),
[size](2026-12-23-build-size-review.md) and [performance](2026-12-23-performance-review.md).

## In this pull request

| Group | Findings |
|---|---|
| 1. Saves and dates | save 1 to 6; save 12 (unknown content kept, version raised); code 10 (order slip) |
| 2. Screens | screens 1 to 5 and 7 to 12, tablets and foldables included (10); code 6 (tap after a hold) |
| 3. Balance | balance 1 to 12, following the [agreed pacing, rewards and sigils](2026-12-23-story-pacing-and-mode-rewards.md) |
| 4. Sound | sound 1 to 10; feel, Sound section |
| 5. Animation and camera | animation 1 to 8, Dockfang and Brigid's near-still attack included; swing trails that start away from the weapon |
| 6. Visuals | visuals 1 to 5, 7 to 9 and small things; card backgrounds in 6 |
| 7. Battle feel leftovers | feel 4, 5, 8 to 11: whatever #211 did not already do, checked against the code first |
| 8. Speed and size leftovers | performance 2 to 11 and size 6, 7, 9: the same |
| 9. Build and CI | code 1 (capture setup, for runs by hand only), 3, 5, 7 to 10; a check that lets documents-only pull requests pass once `main` is protected |

### Group 5 as built

- 14 monsters' attack takes moved in their files so they start where the monster stands (`agent-tools/plant_attacks.py`);
  poses are untouched. All 28 now start within 0.02 of their height from the idle.
- Dockfang's basic uses his short lunge instead of the long pounce, which turned him round in mid-air. The review suggested
  removing the pounce's travel; that would have left the turn on the spot in front of the target.
- Brigid's shot now braces and kicks her back (body movement 0.05 to 0.09 of her height). Only her Attack take changed.
- Swing trails: the tip goes through the mesh's bind matrix when the prefab is made. Gap to the weapon, as a share of height:
  Sera 0.46, Teo 0.36, Silas 0.22 and Ines 0.13 before; 0.014 at most now.
- Previews, not in-engine: [skill clips](art/review-fixes-2026-12-23/monster-skill-clips.jpg), [Brigid](art/review-fixes-2026-12-23/brigid-attack.jpg).

### Group 6 as built

- **Marks and texture flaws:** Kofi's tick and Mags's shoe stripes are gone. The wolf boss's white cheek, Diego's smudges, Calla's speck and the
  Lurker's brown paws are painted out. Bao's and Toma's jackets had lost their sides where the arms were cut free; the cloth now goes round with a straight hem.
- **Weapons** use the hunters' own shader, so they are lit alike, and appear and dissolve with their owner. Kai's blade has a gold glow.
- **Effects** face the camera; rings lie on the ground. They look about 1.4 times wider than before as a result.
- **Ultimates:** each hunter's has a layer of its own (shape, motion, colour) over the shared strike; timing is unchanged.
- **Stages:** light weather and mist per district, a colour push, corrected Harbor 7 and Skyline lamps, a fade over the mirrored floor.
- **Portraits:** the E card is the owner's whole painting. The other five sent paintings end at the same edge or show another outfit, so the shipped ones
  keep their art and the smeared strip is filled.
- **Cards:** leftover background cleared from eight. [Prompts](art/monster-card-repaint-prompts.md) for the eight plain ones and a wolf are ready for the owner.
- **Records:** gaps listed in [sources](art/sources.md), with the store's AI declaration step. The three rule files gain a check for brand marks.
- Previews, not in-engine: [textures](art/review-fixes-2026-12-23/texture-repairs.jpg), and before above after for [Kai](art/review-fixes-2026-12-23/kai-portraits.jpg)
  and the [cards](art/review-fixes-2026-12-23/monster-cards.jpg). Weapon light, weather, layers and rings can only be judged on a phone.

### Group 7 as built

- Findings 5, 8 and 10 were already done in #211. Ezra's basic was the one left from 8: his throw now knocks the target instead of pulling it.
- Kai's chain moves, and everyone's group slams, start early enough to land on the contact frame (4).
- A miss shows no spark, thud, shake or freeze; a swing is heard and the target steps aside (9).
- A cut-in plays in full (1.29 s) the first time a move is used in a battle, then in 0.6 s (11, the review's recommendation).

### Group 8 as built

- **Sharpness:** the 3D view is drawn at most 1080 pixels wide; text and buttons stay native. An untouched Home drops to 30 frames a second after 20 seconds.
- **Drawing:** dissolving is a shader variant of its own, lamp and shadow loops stop at what the stage has, and lamps skip the plaza's outer
  town, which none of them reach.
- **Opening screens:** the plaza is read in the background at start, effects and boss art load before the first strike, and round portraits are cut on
  the graphics chip. The Hunters list makes the cards in view first.
- **Battle screen:** the turn bar, damage numbers and plates are reused and only redrawn when they change. In Gear, a tap redraws only what changed.
- **Memory:** painted art no longer in use is let go after every fourth battle and when the phone says it is short.
- **Weapons:** 17 props went from 14,000 to 31,500 triangles down to 6,000. Sizes moved by at most 0.34% (Coralie's harp). Eira's glaive stays at
  16,610: its texture is cut in too many pieces. A test now holds the limit. Previews, not in-engine:
  [before and after](art/review-fixes-2026-12-23/lighter-weapons.jpg), [in hand](art/review-fixes-2026-12-23/lighter-weapons-in-hand.jpg).
- **Left, with the reason:** cloth physics (performance 8), unused run and walk clips (size 7), code stripping (size 9), dense hunter bodies, a graphics
  setting and pipeline warm-up. Each needs a phone measurement first, or could break something only the engine shows.

### Group 9 as built

- **By-hand captures** (code 1): the project setup is split. Captures call only the assets half, which leaves the open scene alone, and stop at once
  if the scene was replaced. No capture job returns to CI, by the owner's decision. Nobody has run one yet.
- **Merging** (2): one check, "Ready to merge", always reports. It passes documents-only pull requests in seconds. Require this one when protecting `main`.
- **Publishing** (3): only `main` replaces `unity-latest`; a hand run on a branch gets its own release. The new file is up before the old one goes, failed Unity
  tests are named in the notes, and builds on `main` are not cancelled. The label "build" on a pull request makes an APK of it.
- **Errors** (4, step 1): the last 20 errors stay on the phone, with "Copy" under About in Settings. A screen that fails to open goes to home, or to the title if
  home is the one that failed. Symbols are kept with each build. A crash service still waits for the owner.
- **Version** (5): always 0.2.0, from `Core/GameVersion.cs`.
- **Finished file** (7, 8): `agent-tools/check_android_build.py` runs after every build. Tried on build 543 it found exactly the two known faults, version 1.0 and
  the older Android target; vibration, 16 KB pages and the signing key are right. A missing key now stops a build on GitHub.
- **Target** (9): the test APK targets Android 16 too.
- **Smaller** (10): an upload no longer writes an old save back, actions are pinned, only the publishing job can write, and only `main` saves Unity's library.
- Every job has a time limit, except the old web client's, which is being retired.

### After the independent review

Another agent reviewed #214 and found no blocker. Its twelve findings, fixed in a follow-up:

- **Saves:** restoring one damaged save keeps the others. When a damaged save can't be kept aside, the new game dialog says it will be erased. Gear that
  comes back goes to the stash if its slot is taken. If the save trouble screen itself breaks, the player can try again.
- **Dates:** moving the date three days or more back and forth pays again, as moving it forward always has. Only a server's clock can stop either, so the
  comment now says so.
- **CI:** moving a file out of `unity/` counts as a game change, "Ready to merge" waits for the hunter model checks, a store build can't be dropped by a
  push, and other labels don't cancel tests.
- **Unity build on `main`:** #214 was merged before its Unity checks finished, and they failed. Two balance tests used internal members of the
  rules, which Unity builds as an assembly of their own. The two methods are public now, and `unity/ci/Rules` gives the quick checks the same split, so
  this fails in two minutes and not only in Unity.
- **First full Unity run (build 549):** 328 of 329 tests passed. `MonsterClipsCompleteAndSlotted` still expected the Dockfang Hound's old pounce as his
  basic; it now names his short lunge, beside the Canal Lurker's exception.
- **Small:** build output removed from `agent-tools/sound-check`, a flood of errors no longer writes the file every frame, one old comment.

## Needs something from the owner first

| Finding | What is needed | Until then |
|---|---|---|
| code 2 | Billing page checked, and `main` protected with the check "Ready to merge", by the owner | The CI part is done |
| code 4, crash reports | Choice of a service, and its data safety entry | Done: errors kept on the phone, and a broken screen returns home |
| visuals 5 | Nothing more: the owner sent them | Done in group 6 |
| visuals 6 | Eight repainted monster cards and a wolf card | Backgrounds cleaned; prompts written |
| visuals 10 | How the unlisted art and models were made | The list of gaps |

## Later, by the owner's decision

- Cloud save, save 7 to 11 and screens 6: a later date. Backup codes stay for now; they leave the store build when cloud save ships.
- Save 13 and 14, purchase records on the server: before the first real-money sale.
- The endless tower in balance 2, and Play Asset Delivery (size 10): after launch.

Where a review asked the owner a question that is still open, its recommendation is used and named in the pull request.

## Checks

- A finding is ticked only after it is confirmed in the current code. One that turns out wrong is listed as such with the reason.
- Local gate with 0 errors, new tests for each bug, balance targets in `agent-tools/balance-sim`, Unity tests in CI.
- Rendered previews for every model, weapon, texture and animation touched. Phone items are listed for the owner.
- Review by a different agent before merge.
