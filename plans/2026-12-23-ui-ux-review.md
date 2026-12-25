# UI and menus review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Every screen can be read and tapped on a real phone, every action says what it did, Back always does the
expected thing, and nobody spends crystals or loses gear by accident.

**How this was checked.** By reading the code of every screen and popup, using the `game-ui-ux` guide. Unity cannot run
here, so nothing was seen on a phone. Two of the older before/after pictures of 2026-12-17 (since deleted) were
looked at; they are older than the current build. Every claim is marked:

- **[Code]** read in the code, or arithmetic on its constants.
- **[Measured]** computed here: text wrapped with the game's own font files (outside Unity, so within about a line),
  contrast from the standard web formula, sizes from the canvas setting.
- **[Judgement]** needs eyes or a phone.

Paths are under `unity/Assets/Ranksurge/Scripts/Game/` unless they start with `Core/` or `Editor/`.

The [UI polish plan](2026-12-17-ui-polish.md) already proposes new looks for home, battle, loot and team, a 28 px text
floor, 120 px tap targets and one Back button. It was replaced on 2026-12-24 by the
[Rift UI redesign](2026-12-24-rift-ui-redesign.md). This review does not repeat its
designs. It adds real phone sizes and faults that exist whichever look is picked.

## In short

The base is good: notches are handled, locked things mostly explain themselves, and types and ranks never rely on colour
alone. The biggest problems are **behaviour, not looks**:

1. Most "it worked" messages are deleted before the player can see them. **Bug.**
2. Back ignores almost every popup and leaves the screen behind it. **Bug.**
3. Tapping a stash item puts it on at once, and can take it off another hunter without a visible word.
4. Summons spend up to 900 crystals on one tap, with the repeat button live before it can be seen.
5. Two texts run under their own buttons: the first home card every new player sees, and the "Load backup" warning.
   **Bug.**

After that come small buttons and text, disabled buttons that do not say why, and short screens.

## What exists today

**Scale [Code].** The canvas is 1080 units wide on every device; height follows the screen (`Ui.cs:43-46`).

| Screen | Canvas height |
|---|---|
| 9:16 phone | 1920 |
| 19.5:9 phone | 2340 |
| 3:4 tablet, upright | 1440 |
| Opened foldable, nearly square | about 1260 |

**Real sizes [Measured].** On a common 360 dp wide phone, 1 unit is 0.33 dp, about 0.063 mm on a 68 mm wide screen.
Android advises 48 dp for anything tapped, which is **144 units** (126 on a wide 412 dp phone).

| Units | On a 360 dp phone | Where |
|---|---|---|
| text 14 | 4.7 dp | smallest size gear slot labels and home pin lines may shrink to |
| text 19 to 22 | 6.3 to 7.3 dp | health numbers, side rail labels, turn counts |
| text 26 | 8.7 dp | skill description in battle |
| text 36 | 12 dp | dialog text |
| button 52 | 17 dp, 3.3 mm | Swap and Remove on the team |
| button 76 | 25 dp, 4.8 mm | Auto, speed, Skip and II in battle |
| button 170 | 57 dp, 10.7 mm | bottom nav |

**Order of things.** `App.Show` stops every running animation and deletes all UI before building the next screen
(`App.cs:217-233`). Screens refresh by calling it on themselves. Findings 1 and 8 come from this.

## Findings, by player impact

### 1. Success messages are deleted before they are seen (bug)

**Problem [Code].** `Chrome.Toast` puts its message on the same root that `App.Show` clears (`Chrome.cs:246`, `253`;
`App.cs:219`, `226`). These places show the message and then rebuild the screen in the same tap, so it never appears:

- Hunters: added to or removed from the team, trained, Echo ranked up (`RosterScreen.cs:121`, `177`, `467`, `519`).
- Gear: evolved, locked, infused, taken off, and **"Moved X from Y"** (`GearUi.cs:323`, `380`, `436`, `567-568`).
- Rewards: every mission, chest and daily login claim (`MissionsScreen.cs:149`, `Guide.cs:206`).
- Expeditions: sent out, and **the full list of what came back** (`ExpeditionsScreen.cs:164`, `211`).
- "New game started" (`SettingsScreen.cs:259`).

The expedition case hurts most: the player waits up to 8 hours, taps Collect, and never sees the rewards.
The rank-up message (`TeamUpScreen.cs:175-178`) and the gear page's bulk salvage total (`StashSheets.cs:72-73`) go the
same way.

**Fix.** Put messages on their own canvas that `Show` does not clear, run by something `StopAllCoroutines` does not reach,
one at a time. That repairs every place at once. Expedition rewards should also get a small result card, because a
1.6 second message is too short for a list. **Effort S** (card: M). **Risk** low; a message may now stay over the next
screen, which is the aim.

### 2. Back ignores nearly every popup (bug)

**Problem [Code].** Back closes a popup only if it registered itself (`App.cs:198`, `OverlayBack.cs`). Only two did: item
details and the item list (`ItemDetail.cs:33`, `120`). With any other popup open, Back leaves the whole screen:

- the standard dialog (`Chrome.cs:269`), energy (`EnergySheet.cs:19`), infuse (`GearUi.cs:394`), bulk and auto-salvage
  (`StashSheets.cs:20`, `93`), stat compare (`StatSheet.cs:42`), breach sheet (`MapScreen.cs:301`), shop picker
  (`ShardShopScreen.cs:84`), guide cards and daily login (`Guide.cs:64`, `129`), the home hunter card
  (`HomeScreen.cs:269`), repeat results (`RepeatResult.cs:17`), and the hunter view (`HunterPeek.cs:26`), which sits on a
  root the Back code does not search.

Other Back faults:

- In battle each press stacks one more "Retreat?" dialog (`BattleScreen.cs:145-152`). On the result it does nothing.
- During a paid summon reveal it jumps home (`RecruitScreen.cs:89`). The hunters are saved, but the player never sees
  what they got.
- Home goes to the title, and the title has no Back, so Back never leaves the game (`HomeScreen.cs:111`,
  `TitleScreen.cs`).

**Fix.** Register each popup's own Close, with Cancel as the dialog's Back. During a reveal, Back should do what a tap
does (show all cards), then Continue. On the result, Back means Map. On home, ask "Leave the game?". Add an edit-mode test
that opens each popup and presses Back. **Effort M. Risk** low; a guide card's Back must run its "done" step.

**Check on a phone.** Store builds target Android 16 (`.github/workflows/unity.yml:261`). Google says apps with that
target no longer get the old Back key event on Android 16 unless they opt out or use the new system
([Android 16 changes](https://developer.android.com/about/versions/16/behavior-changes-16)). Unity has a setting for this
that `Editor/ProjectSetup.cs` does not set, and Unity's page does not say what happens to the key the game reads. Press
Back in a store build on Android 16 before launch.

### 3. Tapping a stash item equips it at once

**Problem [Code].** A tap on any stash tile calls `Tap`, which equips it (`GearUi.cs:542`, `559-571`).

- The player cannot look at an item without wearing it. The tip says "Compare stats shows what changes before you equip"
  (`Core/Tips.cs:30`), but from the stash the comparison only opens after the item is on.
- If another hunter wears the item, it is taken off them with no question, and the message saying so is lost (finding 1).
- To salvage or lock one item: tap (it goes on and the old piece comes off, `Core/Save.cs:616`), then Take off (the slot
  is now empty), then Salvage, confirm, then find and put back the old piece.

**Fix.** First tap selects and fills the detail panel, which already has Equip, Compare, Lock and Salvage. Equip then
needs a second tap, on the button. Ask first when the item comes off another hunter. **Effort S. Risk** low, but
equipping now takes two taps, so it is a question for the owner.

### 4. Summons spend crystals on one tap

**Problem [Code].** Call ×1 (100), Call ×10 (900) and "Again ×10" spend straight away (`RecruitScreen.cs:65-70`,
`125-134`, `194-200`; prices `Core/Recruit.cs:32`). Energy refills, arena tickets, shard buys and early returns all ask
first. The reveal's buttons take taps before their quarter-second fade in (`RecruitScreen.cs:262-263`), and players tap
quickly to skip the reveal. A tap at the bottom left at that moment buys another ten.

**Fix.** Turn the exits on after the fade plus a short wait (0.4 s). Ask before a ×10, with a "don't ask again today" box
if the owner wants it. The S-rank ticket (`RecruitScreen.cs:101`) should ask too: there is usually only one.
**Effort S. Risk** none for the delay; the question adds a tap.

### 5. Text runs under its own buttons (bug)

**Problem [Measured].** These boxes have a fixed height and let long text spill:

| Text | Needs | Free room above the button |
|---|---|---|
| "Welcome to the Lantern House" (`HomeScreen.cs:444`) | 6 lines, about 284 | 164 |
| "Load this backup?" (`SettingsScreen.cs:244`) | 7 to 8 lines, about 350 to 400 | 345 |
| "Choose a save" (`Cloud/CloudSync.cs:109-111`), save with Medium and Hard progress | 9 lines, about 450 | 345 |

The home card's last two lines run behind "Got it" and reach the card's bottom edge (`Guide.cs:69-92`, card 380 tall).
Every new player sees it, because the tutorial marks the other first cards as covered but not this one
(`TutorialFlow.cs:85`). The other two are the most serious choices in the game: which progress to erase.

**Fix.** Size the card and the dialog from their text, as `ResultPanel` already does from its rows. Cut the home card to
two short sentences. **Effort S. Risk** low. Check with a capture.

### 6. The "which save to keep" question can be lost

**Problem [Code].** The question is a normal dialog on the current screen (`Cloud/CloudSync.cs:98-126`). It can arrive
late, because sign-in also retries every 60 seconds after being offline (`CloudSync.cs:127`, `146`). If the screen changes
or the player presses Back, it is gone. The state stays "Waiting", and nothing uploads in that state (`CloudSync.cs:148`).
Only Settings, Sync now brings it back. So the cloud save can stop with no sign outside Settings.

The late answer can also be "use the cloud copy", which opens home at once, even in the middle of a fight
(`CloudSync.cs:86-96`, `App.cs:208-214`).

**Fix.** Hold both until home or the title is open, ask again on each home visit while waiting, and put a dot on the
Settings button. **Effort S. Risk** low; needs the save tests plus one new test for the waiting state.

### 7. Disabled buttons do not say why

**Problem [Code].** A disabled button fades to 45% and ignores the tap (`Ui.cs:204-209`). No reason is shown for:

- Train when gold is short (`RosterScreen.cs:472`) and Enhance (`GearUi.cs:366`).
- Evolve and Infuse, where the reason is already worked out but only used to grey the button (`GearUi.cs:326-327`,
  `439-441`).
- Salvage on a worn or locked item (`GearUi.cs:375`).
- Call ×10 with 100 to 899 crystals; the "how to earn" line only shows below 100 (`RecruitScreen.cs:70-75`).

Faded text also drops to about 2.4:1 contrast on gold buttons, so the price is hard to read **[Measured]**.

**Fix.** Give `SetEnabled` an optional reason: a tap on the faded button then shows it ("Needs 1,200 more gold"). Fade to
about 65%. The skill upgrade row already shows its reason in words (`RosterScreen.cs:676-680`); follow it.
**Effort S. Risk** low.

### 8. Lists jump back to the top after each action

**Problem [Code].** Refreshing rebuilds the screen, and only "Show more" keeps the place (`GearUi.cs:549-555`). Equipping
from deep in the stash, upgrading a lower skill or claiming a lower achievement throws the player back up.

**Fix.** Keep the scroll position when a screen shows itself again, in one place. **Effort S. Risk** low.

### 9. Buttons and text are too small on a real phone

**Problem [Code, Measured].** Against 144 units (48 dp), the worst are:

| Control | Height | dp |
|---|---|---|
| Swap / Remove, right on a card that opens the hunter (`RosterScreen.cs:127-128`) | 52 | 17 |
| Cancel a swap (`RosterScreen.cs:54`) | 54 | 18 |
| Lock, Evolve, Infuse row (`GearUi.cs:388`) | 56 | 19 |
| Stash filters (`GearUi.cs:479`) | 62 | 21 |
| Equip, Enhance, Salvage side by side (`GearUi.cs:360-374`) | 64 | 21 |
| "Next" line on home (`HomeScreen.cs:421`) | 64 | 21 |
| Battle speed, Auto, Skip, II, about 16 apart (`BattleScreen.cs:283-293`) | 76 | 25 |
| Back (`Chrome.cs:126`) | 92 | 31 |

A missed Swap opens the hunter's page instead. A missed Equip can land on Enhance, which spends gold without asking.

Text that carries needed facts is under 9 dp: the skill description (26), hunter names on battle plates (26, may shrink to
16) and health numbers (19) (`BattleScreen.cs:454`, `UnitView.cs:355-370`). The phone's own font size setting has no
effect, and the game has none of its own.

**Fix.** First, make the tap area bigger than the drawing: an invisible margin on every small button, stopping halfway to
its neighbour. That changes no layout. Then raise the text floor to 28, as the UI polish plan says, starting with battle
and gear. A "Larger text" setting can follow. **Effort S** for tap areas, **M** for text. **Risk** medium for text: rows
are fixed height, so each screen needs a capture.

### 10. Short and square screens lose content

**Problem [Code].** The width is fixed, so a squat screen loses height. Fixed headers leave little for the lists:

| Part | 1920 | 2340 | 1440 tablet | 1260 foldable |
|---|---|---|---|---|
| Hunter stats and skills list (`RosterScreen.cs:294-295`) | 790 | 1210 | 310 | 130 |
| Gear stash (`RosterScreen.cs:321`, `GearUi.cs:486`) | 584 | 1004 | 104 | none |

Those are before notch insets. A stash tile row does not fit in 104, so gear cannot be managed by hand on a tablet. The
victory panel starts 430 down and may be 1460 tall (`ResultPanel.cs:48-50`): on a tablet, a big win can push Next, Redo
and Map off the bottom. With Back dead there (finding 2), the player would be stuck. The breach sheet is 1320 tall
(`MapScreen.cs:308`), taller than an opened foldable.

The game stays upright on tablets if its Android app category is Game, which Unity's manual gives as the default for new
projects. The repo does not set or check it.

**Fix.** On screens wider than 9:16, scale by height so the canvas is never shorter than 1920, with the UI centred and
the art filling the sides. It is one rule in `Ui.MakeCanvas` and the safe-area code. Set the app category in
`Editor/ProjectSetup.cs`. **Effort M. Risk** medium: battle plates, painted maps and home pins use the same canvas, so
each needs a tablet capture.

### 11. "II" looks like pause but is not

**Problem [Code].** "II" opens the "Retreat?" dialog (`BattleScreen.cs:292`, `145-152`). Time keeps running, so on Auto the
fight goes on behind it. Shake, flash, vibration and sound cannot be changed during a fight.

**Fix.** A real pause sheet: time stopped, Resume, sound and feel settings, Retreat. **Effort M. Risk** low; stop time in
one place so it does not clash with hit-stop and speed.

### 12. Smaller items

- **Erase is gold.** Dialogs always paint the action button gold (`Chrome.cs:279`), so "Erase" and "Salvage" look like
  the recommended choice. Use the red style. Erase wipes phone and cloud after one dialog (`SettingsScreen.cs:256`); offer
  "Copy backup code" in it. **[Code]** Effort S.
- **"Unity MVP build"** shows on the title screen (`TitleScreen.cs:26`). Show the version number. **[Code]** Effort S.
- **Dailies are claimed one by one** (`MissionsScreen.cs:79`). Add "Claim all", as expeditions have. **[Code]** Effort S.
- **Faint text [Measured].** Locked ascension and Echo rank marks are 2.4:1 on a card (`RosterScreen.cs:507`, `537`,
  `544`) and inactive set bonuses 3.8:1 (`GearUi.cs:459-460`). The usual floor is 4.5:1. The claim count on the red dot is
  about 2.4:1 (`Chrome.cs:231-234`). Use the dim text colour and dark numbers. Effort S.

## Leave alone

- Safe areas: re-applied when they change, and copied by the summon reveal (`App.cs:189`, `RecruitScreen.cs:162-164`).
- The summon reveal and hunter view already shrink to fit short screens.
- Type badges, rank letters, plus and minus signs and words back up every colour. No colour-only information was found
  that a player needs, apart from small "something is waiting" dots.
- Locked breaches, districts and tiers say what opens them; blocked skills in battle say why.
- Energy, ticket, shard and early-return purchases name the price and ask. Bulk salvage keeps special gear.
- Odds and the S-rank guarantee are on the summon screen. The game plays on offline and says so in Settings.
- Main text is 15:1 and dim text 7.7:1 on cards **[Measured]**. Bottom nav and skill buttons are a good size.
- The tutorial teaches one thing at a time and resumes after a restart. The next breach is one tap from home.

## How to verify

1. **Tests.** Open every popup and press Back; toast then `Show`, and the message is still there; the exits ignore taps
   until visible; the cloud question returns on the next home visit.
2. **Captures** at 1080x1920, 1080x2340 and 1536x2048: home with the welcome card, gear, hunter stats, a five-drop win,
   the Load backup dialog.
3. **On the owner's phone:** the smallest text at arm's length, Swap and Equip with a thumb, Back on every popup, and
   Back in a store build on Android 16.

## Suggested PR split

1. **Messages, Back and the cloud question** (1, 2, 6). Bugs, no change in look.
2. **Safe spending and gear** (3, 4, red Erase from 12).
3. **Text that fits and buttons that explain** (5, 7, 8, rest of 12).
4. **Bigger tap areas, then text sizes** (9), together with the UI polish plan if picked.
5. **Tablets and foldables** (10).
6. **Real pause** (11).

PRs 1 to 3 are worth doing before launch. PR 5 can wait if tablets and foldables are left out of the store listing.

## Questions for the owner

1. **Gear:** should a stash tap select first and equip on the button? Suggested: yes.
2. **Summons:** ask before every ×10, or only fix the early button? Suggested: ask, with "don't ask again today".
3. **Tablets and foldables:** support them at launch, or leave them out of the store listing for now?
