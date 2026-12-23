## Plan
<!-- Link the plan doc in plans/ that this PR implements. -->

## What changed
<!-- By file / game ID, not in bulk terms. -->

## Model & asset QA (required for any model/weapon/animation/texture change)
- [ ] Rendered previews of the shipped files attached for every changed model: idle + attack, front view, battle scale, with its weapon, beside its portrait art — **no previews, no merge**. The owner's phone check is the final gate
- [ ] Identity verified against portrait art by game ID (never by Meshy name/filename)
- [ ] Anatomy checked in idle and attack poses: legs separate and visible, no fused masses, no truncated limbs
- [ ] Height within tolerance of roster median after BodyScales; feet grounded in idle
- [ ] Every slotted clip exists in the pack; controller has Basic/Skill/Ultimate/Hit/Victory
- [ ] Weapon visible in the previews; prop sizes verified numerically (bounds x root scale vs registered tip reach)
- [ ] Quadrupeds: pose renders across all clips checked

## Gates
- [ ] Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
- [ ] CI edit-mode tests green (or this PR is the fix and its job is the confirmation)
