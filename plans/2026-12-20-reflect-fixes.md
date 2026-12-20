# Ranksurge: Reflect fixes

**Version 1.0** · history:

- 1.0 (2026-12-20): Subarna: "Merge and fix Reflect", after the code review on PR #179 found two older Reflect bugs.

## What changes

The Reflect gear set gives the wearer's team shields that send 30% of what they absorb back at the attacker. Two bugs, both older than Radiant and Umbral:

1. **The hit that breaks the shield sent nothing back.** The shield's reflect was cleared before the reflect check, so the last hit on a Reflect shield returned no damage. Now the breaking hit reflects too, and the reflect clears after it.
2. **An attacker killed by reflected damage kept attacking.** In an all-enemy attack (and in the shield-then-hit-everyone attack), an attacker that died to the first target's reflect still hit every other target. Now the attack stops when the attacker falls.

Battles that use the Reflect set change slightly: the shield's last hit hurts the attacker, and an all-enemy attack can end early. Battles without Reflect are unchanged.

Tests: one for each bug, both failing before the fix and passing after. Merged in PR #180.
