# Goblin art import (2026-12-15)

Subarna's device screenshot (Old Market map, Medium): the Goblin Warlord boss
node shows the green crystal creature instead of the Warlord, and the boss
cut-in ("his ultimate") shows the same default.

Root cause: goblin is the only monster whose painted art was never imported.
Art.MonsterBody/MonsterRound/BossCutin look for goblin-boss.png,
monster-goblin.png and their -round/-cutin variants in Resources/Art; none
exist, so every goblin image falls back to Art.MakeCrystalMonster (the
procedural crystal). The paintings exist in ~/workspace/monster-art/
(monster-goblin.png, boss-goblin.png) — they just never ran through
tools/art/import_art.py. (The wolf regular having no painting is by design:
Art.cs documents it borrows the boss art.)

Fix: run the importer for both goblin paintings.
    python3 tools/art/import_art.py monster goblin <monster-goblin.png>
    python3 tools/art/import_art.py boss goblin <boss-goblin.png>
Writes monster-goblin.png + monster-goblin-round.png and goblin-boss.png +
goblin-boss-round.png into Resources/Art. BossCutin falls back to the boss
body (no scene painting exists for the goblin cut-in), which is the Warlord
himself instead of the crystal. Note the sources in plans/art/sources.md.
