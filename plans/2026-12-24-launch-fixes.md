# Launch fixes after #218

#218 (the dark look) was merged on 2026-12-24 at 20:04 UTC, while the second round of both reviews was still being fixed. This is the rest of that round, plus one report from playing the build. Plan of the first round: [launch polish](2026-12-24-launch-polish.md).

## From playing build 564

| Report | Fix |
|---|---|
| "Once status effect is added once, I don't think we need to show it again. There's so much overlap and it looks weird." | The card with the picture and the words shows the first time an effect lands in a fight, and never again in that fight. After that the small icon and its turns under the health bar say who has it. Poison and burn show their number with one word under it. A skipped turn says "Turn skipped". Nothing pops up when an effect ends. The card stands in the sky under the header, clear of the health bars (on a short screen a second card can briefly cover the top one), and says who has the effect: a name, or how many when one skill gives it to several. Two at once stand one below the other. Its words were cut off before; now they fit. |

| "Once a battle is over, there's just silence. Either it fades into normal music or we have separate audio for victory and defeat." | Both. The battle music steps back to half while the last one falls, then a new victory or defeat piece of about 8 seconds takes over on its first note, and the calm music comes in as it ends. Before, the battle music was cut and only a short sound played. The pieces are made in code like the other music, so there are no new files. With music at 0 the short sound still plays. |
| "Switching apps, and then going back in, music is no longer working." | On the way back the game asked Android whether other music was playing, and Android most likely counted the game's own sound. The game then muted its music until it was restarted. Coming back can now only turn the music on. The cause is read from the code, not proven on a phone. If the player's own music was on when the game started, ours still stays off, and may stay off after theirs has ended; + in Settings turns it on. |

## From the code review

| Finding | Fix |
|---|---|
| Settings can't open for an old save that kept a rarity on and every kind of gear off | Settings asks the sell rule itself. A test holds it. |
| "TURN METER" left in battle | "Turn bar down", the size of its pair. |
| Hints that say "Tap the glowing one" when any tap goes on | "Tap to continue" unless the bright thing really is a button that works. |

## From the design review

| Finding | Fix |
|---|---|
| Most suggestions of several pieces gave no reason | The new set is measured against the old one as a whole. The reason never names a stat that goes down. Two tests. |
| Health numbers too small on plates at rest | A taller bar and one size, 34 at the smallest. |
| Tutorial button dimmed under the shade | The shade leaves the button bright, and the hint names it. |
| Dark helms, boots and coats hard to see | Their pictures have lighter shadows, same drawing (`agent-tools/lift_icons.py`). The light behind them is gone: the pictures are solid, so it never showed. |
| Sell list tiles without a level | Same tiles as the stash. |
| Long enemy names before a fight | Two lines when needed, and the type is said the same way for all. |
| "On Auto" too close to Start fight | More room, and its row ends at the edge. |
| Smaller ones | White lines on Today, the type badge clear of the name, Kai's face clear of the line above it, "The first breach paid out", the "Weapon" chip fits, "Enhanced 3 of 10", a light buzz when training. |

No reward, price, odds or fight number changed.

## From the review of this change

| Finding | Fix |
|---|---|
| The tutorial hint named "Bring in the best" when the button said "Start fight" | The hint follows the button. |
| The victory piece could start again if the next music was still being made | It never restarts. Music that is ready plays until then. |
| A card could stand over the wrong unit, and a fifth one covered another | See the status cards above. |
| The first tap on a guided skill only closes the line | The hint says so. |
| "It completes more of a set" was also said of evolved, forged and relic pieces | They now say "it is further evolved" or "it has the stronger power". |
| Plates did not leave room for the whole status row | The room is measured from the row itself. |
| If a victory or defeat piece could not be made, the result was silent | The short sound plays instead. |
| Smaller ones | The Settings line about the player's own music changes at once, "Better" is said even when no single stat explains it, and the defeat piece ends inside its length. |

## Previews

[Screens](art/rift-ui/20-launch-fixes.jpg), [status cards](art/rift-ui/22-status-cards.jpg) and [gear pictures, before above after](art/rift-ui/21-gear-pictures-lifted.jpg). Previews, not in-engine screenshots. The status cards move, and the music and switching apps need the real thing, so those can only be judged on a phone. `agent-tools/sound-check` writes the new music as files to listen to.
