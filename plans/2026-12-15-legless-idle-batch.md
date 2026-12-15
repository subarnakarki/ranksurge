# Legless-idle batch fix (2026-12-15)

Subarna asked whether other hunters have Sera/Silas's "missing legs" issue.
Audit: rendered CombatIdle frame 25 for all 28 hunters whose idle rotation
includes it (sheets: leg-audit-sheet-1/2, renders in ~/workspace/leg-audit/).
Nobody is missing legs geometrically — it is the same read as Sera/Silas:
deep crouch + a ground-length garment hides both legs entirely.

Reads legless in CombatIdle (no legs or feet visible):
- anselm (long robe), haru (wide skirt coat), mina (long robe),
  nadia (long coat) — all on Api()
- coralie (floor-length dress) — custom rig, idles {Idle1, Idle2, Idle3, CombatIdle}

Fix, same as PR #118: anselm/haru/mina/nadia move Api() -> ApiStanding();
coralie's idle list drops "CombatIdle". Odette and Calla also show no legs
in the crouch, but their gowns read as dresses rather than missing legs —
left alone unless Subarna flags them. Everyone else's legs stay visible in
the crouch (checked one by one on the sheets).
