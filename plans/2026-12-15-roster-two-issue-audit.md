# Roster audit: the Odette issue and the Kai weapon issue, roster-wide

**Date:** 2026-12-15 · **Trigger:** Subarna's device screenshots — Odette seated on the
ground mid-battle in a solid feather-skirt mass (issue A), and Kai's weapon not
showing in the latest APK (issue B). Odette and Kai themselves are handled by
parallel work (PR for Odette's legs-visible regen; Kai weapon diagnosis) and are
excluded here. **Question:** who else has either issue?

**Scope:** every hunter NOT regenerated on 2026-12-15 — amara, anselm, aya,
calla, coralie, eira, haru, juno, lio, mags, mina, mirelle, silas, suki, wren —
plus kofi for issue B only (he was regenerated today; his spear is the known
data point). Sources: the full stance audit
(`~/workspace/your_files/hunter-stance-audit.md`, 611 renders), fresh Blender
bounds measurements on the shipped FBXs (Idle1 frame 1 vs Attack / skill-slot
mid-clip), audit contact sheets re-inspected per hunter, and the weapon code
paths (`HunterModels.ModeledWeapons`, `Hunter3D.BuildWeapon` dispatch).

## Issue A — solid garment mass + seated Attack/Skill1

Definition used: the lower body is one fused garment mass (legs never visible
in any stance, Idle1 included) **and** the attack/skill clips seat the hunter.
Every hunter dips in the shared Attack clip (roster-wide trait, 66–76% of idle
height at mid-clip); that alone is **not** issue A — the fused, legless lower
body is what makes the dip read as sitting on the floor.

| Hunter | Idle1 h | Attack mid h | Skill read | Legs in Idle1 | Issue A |
|---|---|---|---|---|---|
| anselm | 2.250 | 1.653 (73%) | Skill1 seated split; Attack reads lying/crawling | **never visible** — robe is a solid cone in all 15 clips | **YES** |
| haru | 2.233* | 1.688 (76%) | Skill1 seated split; Attack reads fallen beside his sword | **never visible** — bell coat reaches the ground in every stance | **YES** |
| mina | 2.163 | 1.570 (73%) | Skill1 seated on the ground; Attack kneels over her spread robe | **never visible** — full-length robe, no slit; Walking glides | **YES** |
| calla | 1.943 | 1.320 (68%) | Skill1 (ArcheryShot slot) stands, 1.878 | visible — high gown slit, legs in all idles | no — shared-clip dip only |
| coralie | 1.866 | 1.254 (67%) | SpellCast stands, 1.859 | visible — through the dress slit | no — shared-clip dip only |
| eira | 1.892 | 1.248 (66%) | DoubleCombo 2.019 (leap) | visible — boots/legs clear in Idle1/Idle3/Walking | no — shared-clip dip only |
| suki | 1.819 | 1.360 (75%) | DoubleCombo 2.133 | visible in all idles | no |
| amara | 1.894 | 1.291 (68%) | — | visible through dress slit | no |
| silas | 2.200* | 1.450 (66%) | — | visible — boots step clear of the coat (post-PR #118) | no |
| aya, juno, lio, mags, mirelle, wren | — | — | — | visible (audit: clean in every stance) | no |

\* idle height includes the raised weapon (haru's greatsword tip, silas's scythe arc).

**Confirmed issue A: anselm, haru, mina** — exactly the audit's "garment hides
legs in all stances" group besides Odette. Calla, coralie and eira dip as deep
in Attack but their legs are modeled and visible; their read is the roster-wide
shared-clip trait (a clip-set fix, out of scope here), not the Odette defect.

## Issue B — weapon does not show

Weapon paths checked per hunter: in-mesh (`ModeledWeapons` entry — geometry
render-verified in the shipped FBX) or code-built (`BuildWeapon` case exists
for the hunter's `GameData.weapon` shape and the dispatch reaches it).

| Hunter | Weapon | Path | Present? |
|---|---|---|---|
| amara | Atomizer | code-built (`atomizer`) | yes |
| anselm | Censer | in-mesh | yes — censer + chains render in the FBX |
| aya | Lance | code-built (`lance`) | yes |
| calla | Needles | code-built (`needles`) | yes |
| coralie | Harp | code-built (`harp`) | yes |
| eira | Glaive | code-built (`glaive`) | yes |
| haru | Greatsword | in-mesh | yes — blade renders in the FBX |
| juno | Drones | code-built (`drones`) | yes |
| lio | Bow | code-built (`bow`) | yes — bow also modeled on his back in the FBX |
| mags | Skateboard | code-built (`skateboard`) | yes |
| mina | Staff | in-mesh shaft + code-built crystal/vine top (`BuildNaraeStaffTop`) | yes — shaft renders in the FBX |
| mirelle | Whip | code-built (`whip`) | yes — whip also reads in the FBX |
| silas | Scythe | in-mesh | yes — blade renders in the FBX |
| suki | Ring staff | in-mesh | yes — ring staff renders in the FBX |
| wren | Climbing picks | code-built (`climbing picks`) | yes |
| **kofi** | **Lightning spear / Javelins** | **none in-mesh; code-built (`javelins`)** | **NO spear — issue B** |

**Kofi:** his portrait's lightning spear mostly dissolved during the batch-1
regeneration — a few shards ride near his hand, and the pre-regen pack had no
spear geometry either (audit sheet: empty hands in every stance). What renders
in game today is the generic code-built javelin set. **Recommendation (not
fixed here, per scope):** a solid Meshy spear prop through the weapon-props
queue, like Kai's rank daggers — a real spear mesh parented to his hand would
replace both the shards and the generic javelins. He is the only issue-B case
on the checked roster.

## Fixes applied (issue A only)

Same recipe as the Odette fix, per hunter: legs-visible variant portrait
(media image edit of the original portrait — same identity/outfit, garment
opened so both legs + footwear are visible, standing, house style; originals
untouched, variants in `~/workspace/api-models/<id>-v2/portrait-legs.png`) →
Meshy image-to-3d (20 cr) → render-verify (legs separate, no cone) → rig
1.9 m unity_humanoid (5 cr — same as their shipped rigs) → standard 13 actions
in two batches (30 + 9 cr; their rigs are `ApiStanding()` — Attack /
DoubleCombo / TripleCombo slots, unchanged) → `merge_hunter.py`
(`--chest-sway` for mina, as her current pack) → import FBX + re-extracted
base texture (flat normal/metallic placeholders untouched, as in PRs
#125/#127) → weapon tip re-measured on the new pack → animated verification
(Idle1 legs visible; Attack/Skill1 heights re-measured).

Meshy pool at start: 2,571 cr (shared). Expected spend: 64 cr per hunter.

### Outcome

All three confirmed cases fixed first try (one generation each), imported,
and verified in Blender (unrigged render + animated Idle1/Attack renders +
bounds measures). Credits: **192 cr total** (64 per hunter: gen 20 + rig 5 +
clips 30 + 9). Pool 2,571 at audit start → 2,358 after (the extra ~21 cr of
movement is the parallel Odette/Kai threads sharing the pool).

| Hunter | Meshy tasks (gen / rig / clips a+b) | Post-fix Idle1 h | Post-fix Attack mid | Verdict |
|---|---|---|---|---|
| anselm | 01a27b92… / 01a27b96… / 01a27b97… + 01a27b98… | 1.926 (hem now at ground, was −0.21 under) | 1.420 (74%) | legs + boots clearly separate in Idle1 and in the Attack lunge; robe panels fall to the sides; censer in hand |
| haru | 01a27b93… / 01a27b99… / 01a27b9a… + 01a27b9c… | 2.288 (incl. raised sword) | 1.900 (83%) | legs in strapped trousers + boots visible in Idle1/Attack; coat swept back, no bell; greatsword in hand |
| mina | 01a27b94… / 01a27b9d… / 01a27b9e… + 01a27b9f… | 1.889 | 1.319 (70%) | leg + boot step out of the robe slit in Idle1; Attack reads as a lunge over articulated legs; staff in hand |

The remaining Attack/Skill1 mid-clip dip is the shared library-clip trait the
whole roster has — with legs now modeled, it reads as a lunge instead of a
seated cone. Device verdict is still the visual gate, as with every regen.

Weapon data re-measured on the new packs (probe validated by reproducing the
shipped values exactly on the old FBXs):

- **anselm** censer tip → (0.3520, 0.5638, 0.2357), bone unchanged (RightHand).
- **haru** greatsword point → (0.1321, 0.8359, 0.1610), bone unchanged
  (RightArm). Note: in the new rig the blade is hand-weighted, so the tip was
  taken as the topmost hand-weighted vertex cluster (the sword point) rather
  than the farthest RightArm vertex, which now lands on his forearm.
- **mina** staff moved hands in the regen: it is now a tall staff in her
  **left** hand. ModeledWeapons bone RightHand → LeftHand, tip →
  (−0.1930, 0.8959, 0.1390), and `NaraeShaftBase/Top` in
  `Hunter3D.Weapons.cs` re-measured to match (grip at the left-hand head
  (−0.1704, 0.6985, 0.0918) → staff top) so the code-built crystal/vine top
  still sits on the real shaft. Mina's `BodyScales` 0.87 (PR #123) and
  anselm's `GroundOffsets` −0.02 are untouched — still correct for the new
  packs (both measure 1.900 native, same as before).

Files touched: the three hunters' `<id>.fbx` + `<id>-base.jpg` (2048² base
texture re-extracted from each generation GLB; the flat normal/metallic
placeholders are unchanged), the three ModeledWeapons lines, the two
NaraeShaft lines, and this plan. Local gate: CoreTests, GameCheck and
UgsCheck all **build with 0 errors**; the CoreTests test *runner* cannot
start its testhost on this VM (vstest aborts before executing any test —
reproduced via both `dotnet test` and `dotnet vstest` with a 300 s connect
timeout), so the suite itself was not executed locally; the changes are
model binaries + float constants, so compile is the meaningful local check
and CI should run the suite.
