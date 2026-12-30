# One hunter page, with the team always on it

- Status: 1.0, built. Checked outside Unity only; waits for review and a phone check
- Asked for by Subarna, 2026-12-30: "the user navigation is very difficult with multiple screens and the user needs to click a
  lot to get around... team is always shown in hunter page and clicking a hunter allows you to do multiple things in one page such as
  gears and skill upgrades. We need to heavily reduce the amount of clicks"

## What costs the taps today

Reviewed with the game UI and design critique skills, from the code and from previews of the real screens.

1. **A hunter is spread over four places.** The list, the hunter page, a Skills page over it and a separate Gear screen. Going from one
   hunter's gear to another's skills means backing out of two of them.
2. **The team is on a different screen from the hunters.** The list only marks who is in it.
3. **Teammates can't be reached from each other** except by the arrows on the Gear screen. Everywhere else it is Back, then find the card.
4. **Better gear takes two taps and a preview** per hunter, though it is free and can be undone.
5. **Back forgets.** The hunter page always goes back to the list, even when opened from Home, and the list starts at the top again.

What works and stays: the look, the live model, stat changes shown before training, Undo on everything that moves gear or hunters.

## The change

**Hunters (the list).** The four are pinned at the top and no longer repeated in the grid below. Tap one to open their page. The
"+" on any other hunter puts them in; a full team asks who they replace, right there. "Dress the team" puts the best free gear on all
four, with Undo. Shown only when it would change something.

**The hunter page.** Everything about one hunter, with the same four pinned at the top:

| Part | What a tap does |
|---|---|
| The four | Shows that hunter instead, on the same page |
| Seven gear places around the model | Opens the pieces for that place, as before |
| Best gear | Puts it on at once, with Undo |
| Three skills | The button upgrades it; the row opens the full text and skill books |
| Level bar and Train | As before |
| Stars, Stash, Story, Art | As before |
| Join team | A full team asks who makes room, on the strip at the top |

The Gear screen goes: every way into it opens this page. Today's "enhance" mission opens straight on Kai's weapon upgrades.
Back returns to where the page was opened, and the list keeps its place.

**Before a fight** the team screen stays, because there it shows who is good against that fight.

## Taps, counted from Home

Both versions were tapped through in `ui-preview` with the same save.

| Job | Before | After |
|---|---|---|
| Best gear on all four | 14 | 2 |
| Best gear, one skill and one level for one teammate | 9 | 5 |
| One skill each for two teammates | 9 | 5 |
| Swap a hunter into a full team | 4 | 3 |

Previews of the real code, not in-engine screenshots: [before](art/one-hunter-page/1-before.jpg),
[after](art/one-hunter-page/2-after.jpg), [after on the shortest phone](art/one-hunter-page/3-after-short-phone.jpg).

## Our choices, open to change

- Best gear goes on without a preview first, because it is free and Undo takes it back.
- One tap on a skill's button spends the gold, as it did on the Skills page.
- On the shortest phones the gear places show pictures without their names.
- The turn and zoom buttons are gone from this page to make room for the gear; dragging and pinching still work.

## How it is checked

- `Progression.DressTeam` is a Core rule with tests.
- The local gate at 0 errors, and `agent-tools/ui-preview` on a tall phone and on the shortest (9:16), where every tap count below is
  really tapped (`steps-one-page.txt`).
- Looking for better gear for all four in a full stash of 600 takes 9 ms on a Mac, once per visit to the list.
- **Not checked here:** the engine and a phone. Subarna's phone is the final check.
