# Portrait update, 14 hunters to the approved final images (2026-12-17)

**Version 1.0** (2026-12-17): first version, from Subarna's instruction on
2026-12-17 (07:12 ET, after installing the APK built from main `c25eff7`):
"all the hunters portraits need to be updated to use the new images that we
generated yesterday." PR #166 regenerated the 14 models from the approved
final portraits but did not touch the portrait art, so the game still shows
the old paintings. This PR updates the portraits only — no models, no code.

## Where portraits live and how they are keyed

- `unity/Assets/Resources/Art/<id>-cutin.png` — 765×956 (4:5), the half-body
  art `Art.HeroBody` serves on the detail screen, battlefield and cut-ins.
- `unity/Assets/Resources/Art/<id>-round.png` — 256×256 circular head crop,
  `Art.HeroRound` for roster cards and the battle top-bar icons.
- `unity/Assets/Resources/Art/<id>-awakened-cutin.png` and
  `<id>-awakened-round.png` — the 6-star gold look, **derived** from the two
  assets above by `tools/portraits/awaken.py` (gold rays/frame/sparkles
  finish on the cut-in; gold ring + warm grade on the round). They are
  regenerated from the new base art here, never edited separately.
- Portraits are **not** derived from the model base textures
  (`<id>-base.jpg` in `Models/Hunters`, shipped by PR #166) and share no
  asset with them; the model textures are untouched by this PR.
- Import settings come from the `ArtImporter` AssetPostprocessor in
  `ProjectSetup.cs` (Default type, no mipmaps, alphaIsTransparency, max
  2048, CompressedHQ), so replacing the files in place keeps the setup.

## Pipeline (the established art route)

For each of the 14, from the approved final in
`~/workspace/your_files/hunter-image-regen/`:

1. `tools/art/import_art.py hunter <id> <final>` — cover-crops the painting
   to the 765×956 cut-in (top-anchored, head kept in frame) and writes a
   provisional round. All 14 are already in `tools/art/painted.txt`.
2. Re-measure the eye midpoint and chin in the NEW cut-in and update
   `tools/art/framing.json` (the old entries were measured on the old
   paintings; the new finals are full-length, so the face sits differently).
3. `tools/art/frame_rounds.py <id>` — cuts the round to the house card
   framing (plans/art/style.md, Card framing): eyes 35% from the top,
   eye-to-chin 18% of the circle's width, same head size/zoom for everyone;
   also rebuilds the awakened round from the new round.
4. `tools/portraits/awaken.py <id>` — rebuilds the awakened cut-in from the
   new cut-in and re-rings the (new) round, so base and gold looks agree.

Sources are noted in `plans/art/sources.md` (dated addendum rows for the 14).

## The 14 and their finals

| Hunter | Source | Hunter | Source |
|---|---|---|---|
| anselm | `anselm-v2.png` | mina | `mina-v3.png` |
| brigid | `brigid-v2.png` | nadia | `nadia-v3.png` |
| corvin | `corvin-v3.png` | odette | `odette-v2.jpg` |
| dex | `dex-v2.png` | pip | `pip-v3.png` |
| ezra | `ezra-v4.png` | silas | `silas-v2.png` |
| kofi | `kofi-v3.png` | tavita | `tavita-v2.png` |
| lucien | `lucien-v2.png` | teo | `teo-v2.png` |

Out of scope: the other 23 hunters (no new image — their portraits stay),
Kai's rank portraits, monsters/bosses, and the Ines/Odette model-load defect
being diagnosed separately.

## Evidence and gate

- The PR description carries a before/after contact sheet of all 14
  (old round + old cut-in vs new round + new cut-in, labelled), plus the
  `frame_rounds.py --sheet` roster check with the 35% eye line marked.
- Local gate: `unity/ci/CoreTests`, `GameCheck`, `UgsCheck` build with
  0 errors. CI's roster captures show the new portraits in-engine.
- Per the owner's preview gate this PR is **not** merged by the author; it
  waits for his verdict on the contact sheet.
