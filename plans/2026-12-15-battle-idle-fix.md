# Sera and Silas read as legless in battle (2026-12-15)

Subarna's device verdict on the PR #117 build, two screenshots from Old
Market 1-1: Sera (both shots) and Silas read as missing their legs. Kai and
Gunho in the same frames read fine.

Diagnosis (verified from the shipped FBX, not guessed): both models HAVE
legs - Sera's Idle1 render stands on two full legs. The cause is the idle
rotation: HunterIdle cycles every hunter through all their idle variants,
and the API rig's list is {Idle1, Idle2, CombatIdle}, so a quarter of the
time they sit in CombatIdle - the Meshy Combat_Stance clip, a deep crouch.
Measured across all 31 rig hunters, everyone crouches to ~0.88-0.95 of
standing height in that clip; what makes Sera and Silas read as legless is
the combination: deep crouch + long coat (hers white, his black) covering
the thighs + dark trousers against dark ground at battle scale. Short
coats (Kai) and armour (Gunho) keep the legs visible at the same depth.

Fix: a standing-only API rig variant (idles {Idle1, Idle2}, no CombatIdle
in the rotation) for sera and silas only. Data-only change in
HunterModels; the clip stays in their FBX, just never idles into it. The
same one-line swap extends to any other hunter Subarna flags.
