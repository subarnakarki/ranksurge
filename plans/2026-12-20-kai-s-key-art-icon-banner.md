# Kai-S key art, app icon and title banner — 2026-12-20

Owner direction (2026-12-20): the shipped key art predates the boss-inherited
rank evolution (plans/2026-12-19-kai-boss-inherited-ranks.md). Replace it with
the evolved Kai-S, and update every place the old image is used — key art, app
icon, and the start/title screen — with NEW images generated for each use from
the approved Kai-S design reference (`kai-s-evolved.png`, the post-fix
size-normalized S splash from the evolution set: eclipse halo — black sun disc
ringed by gold chains; black eclipse core in the chest plate; black-gold
wyrm-scale mantle over the left shoulder; spiked goblin-iron pauldron; full
gold short dagger and gold chains). Not crops of the splash: each image is
composed natively for its slot. This completes the "Key art and icon are
unchanged" next step left open in the 2026-12-19 evolution plan.

## What changes

- `unity/Assets/Resources/Art/kai-key.jpg` (1080×1920 JPEG) — new generated
  Kai-S key art, composed natively in 9:16. Used as the full-screen backdrop
  by `StoryScreen` (Chrome.UiBackdrop) and `CutsceneScreen`
  (Chrome.WorldBackdrop), cover-fit.
- `unity/Assets/Resources/Art/loading-banner.png` (1184×2096 PNG) — new
  generated title screen: evolved Kai-S dominant over Kaelport, the Eclipse
  Wyrm coiled around the eclipse above, KAELPORT station sign below (the old
  banner's layout). Used by `TitleScreen` (Chrome.WorldBackdrop).
- `unity/Assets/Ranksurge/Icon/` (app-icon.png 1024, app-icon-round.png 1024,
  app-icon-back.png 432, app-icon-fore.png 432) — rebuilt with the project's
  own `tools/icons/make_app_icon.py` from the new generated Kai-S icon art
  (square face composition, halo behind the head), so the medallion, S badge
  and adaptive layers keep the shipped icon system. Wired into the player
  settings by `ProjectSetup.cs`.
- `apps/client/public/art/kai-key.webp` (1080×1920) and
  `apps/client/public/art/kai-icon.webp` (512×512) — derived copies of the
  same artwork/icon in the deprecated Phaser client, replaced so no copy of
  the old art remains in the repo.
- `plans/hunters/kai.md` — dated addendum with Kai's full boss-inherited kit
  (the latest "how he works" from the evolution design), flagged design-only
  vs shipped.
- `plans/art/sources.md` — source rows for the three assets updated/added.

## Verified already in sync (no change in this PR)

- `Story.cs`: all seven boss endings already carry the inheritance lines
  (pauldron + Warlord's sweep; pelt + fang blade; chitin arm; Colossus core +
  steel gauntlet; banner sash + skull clasp; rift light + striking through
  rifts; black-gold scale, dark sun, gold chains). Checked line by line
  against the evolution design — nothing to add.
- `GameData.cs` Kai entry: lore ("binds the Echo of every boss he beats.
  Each one leaves its mark on him") and look ("…black-gold wyrm mantle under
  an eclipse") already describe the evolution; the kit stays the shipped
  three (Chain Lash / Surge Hook / Tether Storm) with the code comment
  flagging the inherited abilities as not yet implemented. Implementing the
  extra abilities is combat-engine work (extra skill slots, passives,
  rank-gated kits, FX, one icon per ability) and stays a separate step, as
  recorded in the 2026-12-19 plan.
- `plans/2026-12-12-hunter-designs.md` is a superseded historical record and
  is deliberately left verbatim.

## Evidence

Before/after composites for all three images are linked in the PR
description (captures branch). These are 2D art swaps — no model, weapon or
animation changes — so the model-QA screenshot rules do not apply; the
owner's review of the PR images is the visual gate, and nothing merges
before it.

## Gate

Local gate (`unity/ci/CoreTests`, `GameCheck`, `UgsCheck`) builds run for
this branch; results in the PR description. No code changes in this PR.
