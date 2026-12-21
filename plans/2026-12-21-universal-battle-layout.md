# Universal battle layout and visibility (2026-12-21)

**Status** (2026-12-21): merged by Subarna in PR #197. The in-engine capture runs hung in CI, so the first look at it running is his phone.

**Version 1.1** (2026-12-21): how the box applies up and down, measured before building. Fitting whole bodies inside the box's height (Y 0.24–0.62 is 38% of the screen, and one front hunter is 34% tall today) would shrink every unit to about half its size. So side to side the whole bounds (wings included) sit in the box, and up and down the footprints sit in the box while body tops stay under a line at Y 0.72, which leaves the plates room under the turn bar and boss card. The slot table's side-to-side spread is pulled in 20%, so the camera backs off less. Expected size of the front hunter on a 9:16 phone: about 65% of today in a normal wave, about 50% against the bigger Eclipse Wyrm. A wide boss grows straight back from its corner, not back and right, so its wings stay in frame.

**Version 1.0** (2026-12-21): first version. Subarna asked for "a universal, bounds-driven Battle Layout & Visibility system ... so every stage (standard 3+ enemy waves, solo giant bosses, and boss + adds) stays clean, readable, and non-overlapping without per-stage manual tuning", with a Hollow Sun 7-4 screenshot (the Eclipse Wyrm's wings over both Eclipse adds, the boss's HP shown twice, Kai near the left edge, stacked nameplates, the stats hint over the header art) and a safe-box diagram. He then added: "Also the final dragon boss should be bigger."

## What is wrong today

- **Fixed slots, fixed camera.** Every battle uses the same slot table (`Arena.AllySlots`, `EnemySlots`, `BossSlot`) and the same camera pose, whatever stands in the slots. A wide model (the wyrm's wings) covers whatever stands behind it.
- **Boss in front of its adds.** Framing v3 put the boss front-centre with its guards behind it, so a big boss hides them (7-4).
- **Team order is the save's order,** so a healer can stand in front and a tank at the back.
- **Lunges stop a fixed 3.2 from the target's feet,** so a hunter walks into a big boss's body, and a big boss lunging at the team shoves past the front row.
- **HUD:** the boss's overhead plate repeats the boss card; plates can stack; the Lv prefix crowds every plate; numbers pop at chest height over faces; a knocked-out unit's portrait stays lit in the turn bar until the next turn; long stage titles run under the buttons; the "Hold a unit" hint sits bare over the painted header.

## The rules (one system, no per-stage coordinates)

All numbers live in `Core/BattleLayout.cs` (engine-free, tested with dotnet); the Unity side is `Game/BattleFraming.cs` plus small changes in `BattleScreen` and `UnitView`.

### 1. Safe box and camera fit

- **Safe box** (viewport, 0 = bottom-left): X 0.10–0.90, Y 0.24–0.62, between the turn bar / boss card and the skill tray.
- **Padding:** 9% of the box, split between the two sides of each axis. The allies' left edge also clears **X 0.15** (the spec's 15–20% left margin), measured on each hunter's real `Renderer.bounds`.
- **Up and down:** footprints (each bounds' bottom face, on the ground) sit inside the box's height; body tops stay below **Y 0.72** (see version 1.1). Side to side, the whole bounds sit inside the box.
- **Spread:** the slot table's side-to-side offsets are pulled in to 80%.
- **Fit:** at wave start the camera starts **13% farther back** along its own line of sight, **2.5° steeper**, then a short solver (up to 10 steps) projects every unit's combined renderer bounds, pulls the camera back until the union fits the padded box, and slides it sideways and up/down to centre the field in the box. It never zooms in past the starting pose and never pulls back past 1.8x. It re-runs when the phone's aspect or the field changes (a death does not move it). The painted backdrop already follows the camera and keys its floor to the actual farthest feet.

### 2. Placement

- **Allies, staggered 2x2:** the existing four slots (Subarna's marks, 2026-12-15) stay. **Role-based fill:** melee hunters (and, if there are fewer than two, the highest-health ones) take the two front slots, the highest-health melee in the front slot nearest the enemy; healers, supports and ranged hunters take the back pair, healers and supports in the back corner. Ranged means a ranged weapon (bow, staff, rifle, revolvers, javelins, drones, cannon and the like) or a role that says healer, support or ranged.
- **Enemies, bounds-aware packing:** each enemy's footprint is its renderer bounds' half-width on the ground. The wave is sorted by footprint; the largest (the boss, when there is one) takes the **back-right anchor**, sized by its own radius. Each smaller unit then takes the first open slot in a forward / lower-centre-right preference list whose footprint clears every unit already placed (allies included) by a 0.4 m gap; if none clears, it slides toward the camera until it does. So a boss can never stand over its adds or the team's front row.
- **Depth:** back-row units (ally back pair, and adds that end up past the field's middle) are drawn **10% smaller**. Sprite sorting (painted cards, contact shadows, rings) follows each unit's on-screen foot height. Every unit gets a soft dark oval contact shadow sized from its footprint.
- **Lunges** stop at the target's edge plus the attacker's own radius and a short reach, never nearer than the old 3.2 m, and return to the slot anchor as before.
- **The Eclipse Wyrm is 30% bigger** (boss height 6.9 instead of 5.3); the fit and packing keep it and its adds on screen.

### 3. Target ring, type badges, HUD

- **Ground target ring:** a glowing ring flat under the focused enemy's feet with a faint upward glow, and briefly under each target an attack is aimed at. It replaces the Focus tag above the plate.
- **Type badges:** the shared `Icons.TypeBadge` (already on the turn bar, nameplates, skill-tray portrait and Hunters cards, plans/2026-12-21-type-ui.md) gains an outer glow in the type's colour. A sheet of all eight at phone scale is part of the capture.
- **Boss plate:** while the boss card is up, the boss's own overhead name and HP bar hide (statuses stay).
- **Overhead plates:** idle plates are drawn at **85%** and show the name without "Lv"; the acting unit, targetable enemies and the focus show full size with the level. Plates are clamped between the header and the skill tray and pushed apart vertically every frame (`ScreenLayout.SeparateVertical`), so none stack.
- **Combat text** pops from the head, not the chest.
- **Turn bar:** a knocked-out unit's portrait dims and greys at once and leaves the bar at the next turn.
- **Header:** the stage title shrinks to stay on one line before the buttons; the "Hold a unit for its full stats" hint sits in a dark translucent pill under the buttons and stops showing after the first three battles.

## Checks

- dotnet tests for the maths: safe box, fit scale, role order, packing (no overlaps, boss back-right, adds forward), lunge stop, vertical plate separation.
- Edit-mode `BattleLayoutSplitsTheField` updated to the new rule (boss back-right behind its adds, instead of ahead of them).
- The `BattleLayout` capture (`layout/`) shoots the five acceptance cases: Harbor 7 2-2, Harbor 7 2-4 with a knocked-out ally, Hollow Sun 7-4 on Medium with a focused add, 3:4 / 9:19.5 / 9:21 phones, and the longest names with all eight type badges (a battle, the Hunters screen, a badge sheet). Before shots come from the same test on main.

## Not in scope

The skill tray's own layout (PR #195 is adding Kai's inherited skill buttons there), model rigs, and the stage paintings.
