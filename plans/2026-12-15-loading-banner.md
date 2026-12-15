# Loading screen banner (2026-12-15)

Subarna approved the vertical key-art banner (Kai front with his chain dagger,
the story cast, the Rift Sovereign / Eclipse Wyrm / Crimson Warlord looming,
Kaelport's districts below and the KAELPORT station sign at the bottom) as the
game's loading screen. Final approved version: v7, generated 2026-12-15 after
his dagger corrections (the blade is copied from the Meshy S-rank dagger
reference, `~/workspace/weapon-refs/kai-blade-s.png`).

## Where the loading/boot screen lives

There is no separate loading scene or async loader. `App.Awake()`
(`unity/Assets/Ranksurge/Scripts/Game/App.cs`) builds the camera, UI canvas,
audio and save synchronously, then `Show()`s the first screen — `TitleScreen`
(`unity/Assets/Ranksurge/Scripts/Game/TitleScreen.cs`) for returning players,
or the tutorial route for a new install. The title screen is therefore what is
on screen from the first frame of the session until the player taps to start,
i.e. it is the game's loading/boot face. (A brand-new install routes to the
prologue cutscene instead; its key art is untouched by this change.)

The title screen paints its background in world space with
`Chrome.WorldBackdrop(World, "kai-key", 0, 0.0f)`, which loads
`Resources/Art/kai-key` through `Art.Painted` and cover-fits it
(scale = max(screen/art) × 1.02, so no stretching on any phone shape), and
lays a soft dark gradient band along the bottom so the controls stay readable.

## Change

- `unity/Assets/Resources/Art/loading-banner.png` — the approved banner,
  converted from the delivered WebP (1184×2096, ~9:16) to PNG, dropped next to
  `kai-key.jpg` in `Resources/Art` so `Art.Painted("loading-banner")` loads it
  by the same convention as every other painting. No `.meta` is checked in,
  matching the rest of `Resources/Art` (Unity generates it on import).
- `TitleScreen.Build()` now calls
  `Chrome.WorldBackdrop(World, "loading-banner", 0, 0.0f)` instead of
  `"kai-key"`. Everything else on the screen is unchanged: logo, tagline,
  "Tap to start", version line, Settings button, ember sparks, and the
  backdrop's own bottom shade band. Dim stays 0.0f — the approved art is shown
  as approved, and readability comes from the existing shade band plus the
  logo's outline/shadow, the same treatment `kai-key` had.
- `kai-key` itself is not removed: `StoryScreen` and `CutsceneScreen` still
  use it as their key art.
- Provenance line added to `plans/art/sources.md`.

## Fallback if the texture is missing

`Art.Painted` returns null for a missing texture and `WorldBackdrop` already
null-checks the sprite before scaling, so a missing `loading-banner.png`
leaves the title screen on the camera's clear colour (`Palette.Ink`) with the
logo, tagline and tap prompt fully visible and tappable — the game still boots
and plays; only the painting is absent. No code path throws.

## Verification

Local gate: `CoreTests`, `GameCheck`, `UgsCheck` builds at 0 errors.
Device/capture check still owed by Subarna: title screen framing of the
banner (cover-fit crops the sides slightly on narrower phones) and logo
contrast over the banner's bright middle band.
