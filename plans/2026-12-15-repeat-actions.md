# Repeat actions: Next/Redo after a battle, Again after a summon (2026-12-15)

Subarna's asks: after clearing a level, the post-battle screen should offer going
straight to the next one or redoing the same one; and after a summon, an option to
do the same 1× or 10× call again without going back.

## Post-battle (ResultPanel)
Today a victory offers Map plus one context button: the district ending's Continue,
"Next breach" (only within the same district), or Hunters. There is no way to replay
the breach just beaten, and "next" stops at the district boundary.

- **Redo** joins every victory row (Map · Redo · context button): it re-enters the
  same breach on the same tier, through the same energy gate as the map
  (`BreachSheet.EnoughForReplay`, which opens the energy sheet when short).
- **Next breach** becomes a real successor: the next breach in the district, else
  the next district's first breach on this tier, else — after sealing a tier — the
  next tier's first breach once unlocked. A district's first breach on Normal goes
  through `CutsceneScreen.PlayOnce`, exactly like entering from the map, so an
  unseen opening scene still plays. The district ending's Continue keeps priority
  over Next, as today. Defeat is unchanged (Retry is already its redo).

## Summon (RecruitScreen)
The reveal's exits are Continue and View hunters; repeating a call means going back
to the gate panel. The reveal now knows the size of the call that produced it
(crystal calls only — the S-ticket and tutorial reveals pass no repeat):

- **Again ×1 / ×10** (with its crystal cost) appears as the primary exit when the
  player can afford the same call again; it tears down the current reveal and runs
  `Call` with the same count, so the rift reveal plays fresh. When crystals fall
  short the button is disabled, mirroring the gate panel. Continue and View hunters
  stay, shifted to make room.
