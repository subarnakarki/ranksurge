# UI fixes: skill-card text overlap, fourth skill unreachable, Auto button wrap

2026-12-14, from Subarna's device screenshots (Haru's and Mirelle's skill tabs,
a Hive Throne battle):

1. **Skill descriptions print over the "Next level" line.** In
   `RosterScreen.Skills` the description's box was `Fill(170, 80, 20, 140)` — its
   glyphs start at the box top (160) and flow down through the next-level line's
   band (96–140), so any description longer than one line collided (Solar Flare,
   Supernova, Crimson Rapture in the shots; one-line Ember Cleave was clean,
   which is the tell). The box now sits between the title and the next-level
   line, `Fill(170, 146, 20, 62)`, with best-fit shrink (20–27) for the longest
   descriptions.
2. **The fourth skill can't be scrolled into view.** Skills was the only list
   that set its content height to exactly the rows' height (`y`, where Stats
   and the roster add padding). On a tall phone the viewport nearly equals the
   content, leaving almost no scroll range with the fourth card (a relic skill,
   e.g. Warden's Ward) stuck below the fold. Content is now `y + 120`, giving
   the scroll real range and lifting the last card fully into view.
3. **The battle Auto button wraps to "Aut/o".** `Ui.Button` insets its label
   24px a side; at 120 wide and font 32 that leaves 72px, and "Auto" is wider
   than "Skip", so only Auto wrapped. The battle top bar's labels (speed, Auto,
   Skip, pause) are now set to never wrap.
