# Visuals review: shaders, stages, effects and 2D art (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Make fighters, weapons, effects and paintings look like one picture, give each district its own air, and clear
the art problems that could embarrass the game or hold up a store release. Everything must fit a mid-range,
three-year-old Android phone.

**How this was checked.** Shaders and effect code were read. All 28 battle paintings and all portraits, monster cards,
items, maps and base textures were viewed on contact sheets. Every hunter and monster model was rendered front and back
with `agent-tools/battle-scale.js` (plain light, not the game's). Stored in-engine captures on the `captures` branch were
viewed: `manual/110` (stills and battle video) and `pr-159/119`. They date from about 2026-12-15 and 16, so models and
art changed since. Solid magenta weapons in the first set are the old capture fault, already fixed, not a finding.

- **[Code]** read in the code, or arithmetic on its constants.
- **[Measured]** computed, or seen directly in a file, render or capture; the text says how.
- **[Judgement]** needs eyes on a phone or an in-engine capture.

Code paths are under `unity/Assets/Ranksurge/Scripts/Game/` unless they say otherwise. Art is under
`unity/Assets/Resources/Art/`.

## In short

The paintings, the models and the neutral hunter light are strong. Three things are plainly wrong. Two hunters wear marks
that look like real sportswear brands. Hunters' weapons do not vanish with their bodies, so they hang in the air at the
start of a battle and after a knock-out. Most effect sprites do not face the battle camera, so hits look about 30% too
narrow and "ground" rings stand upright. After those: weapons are lit by a different system from the hands that hold them,
all six Kai portraits have a smeared edge, several monster cards have leftover background, and many hunters share an
ultimate effect.

## What exists today

- Fighters use one small shader with a neutral light fixed to the camera, plus a little district lamp colour
  (`Hunter.shader:124-147`). [Code]
- A battle stage is a still painting attached to the camera, an invisible floor that takes shadows, and three lamps
  (`Arena.cs:306-332`). [Code]
- One global set of post effects: bloom, vignette, neutral tone mapping, +8 saturation, +6 contrast
  (`PostFx.cs:37-57`). [Code]
- Effects are glowing sprites and nine shared particle emitters (`Fx.cs:27-30`). [Code]

## Findings, by player impact

### 1. Brand-like marks on two hunters (legal and store risk; fix before any public release)

**Problem.** [Measured: zoomed renders of the current models]

- **Kofi** (`Models/Hunters/kofi/kofi-base.jpg`): a white tick logo, very close to a famous sportswear mark, on the left
  leg of the shorts. Three parallel white stripes run down the jacket sleeve, another well-known mark. The portrait has
  neither the tick nor three clean stripes, so they came in with the model.
- **Mags** (`Models/Hunters/mags/mags-base.jpg`): a wavy white side stripe on both shoes, very close to a famous skate
  shoe. The portrait has a fainter version of it (`mags-cutin.png`).

**Fix.** Paint out the tick; make the sleeve one wide band, as in the portrait; replace the shoe wave with a plain panel.
These are small texture edits, not new models. Add "no real brand marks" to the model checklist.
**Effort** S. **Risk** low: the same model with a cleaner texture. Whether a mark infringes is a legal question; removing
it is cheaper than asking.

### 2. Real bug: hunters' weapons do not appear or vanish with their bodies

**Problem.** Bodies dissolve in and out; weapon props cannot, because their material ignores the dissolve value
(`Editor/WeaponPropSetup.cs:75`). Boss props are therefore hidden while the body is more than half gone, but hunters'
props only receive a value they ignore (`UnitView.cs:641-643`). [Code] Every unit starts invisible with `SetVisible(0)`
(`BattleScreen.cs:214`), which sets only the dissolve (`UnitView.cs:828-836`). A dying hunter's prop stays solid for the
whole 0.9 s dissolve, until the model is switched off (`UnitView.cs:807-819`). [Code]
The battle video shows it: at 1 s, gauntlets float on an empty street before their owner appears. [Measured: frame viewed]

**Fix.** Now: give hunter gear the same half-way switch as boss props. Kai's code-built parts are in the same list and
can use the same switch. Better: let props dissolve, which finding 4 gives for free.
**Effort** S. **Risk** low.

### 3. Real bug: most effect sprites do not face the battle camera

**Problem.** `Fx.GlowSprite` turns a sprite only around the world's Z axis (`Fx.cs:175`). The battle camera looks across
the field at about 45 degrees (`Arena.cs:44-48`), so a flat sprite is drawn about 0.71 of its true width. [Code]
It affects every `Fx.Flash`: hit flashes, impact rings, slashes and shields. Also:

- Rings meant for the ground stand upright at the feet (`SkillFx.cs:320, 338, 360, 411, 628, 669` and
  `SkillFx.Signature.cs:93, 145, 173, 331, 441`). In the battle video a pink ring hangs like a hoop below the wolf's
  paw. [Measured: frame viewed at 17.4 s]
- Bursts spray only in the world X/Y plane (`Fx.cs:111-115`), so they are also squeezed sideways.
- A flying projectile's angle uses world X and Y (`Fx.cs:257`), so its head can point the wrong way on screen.

Monster death sprites already do it right (`SkillFx.Deaths.cs:208`).

**Fix.** Start from the camera's rotation in `GlowSprite`, then apply the roll. Use the camera's right and up axes for
bursts, and the screen direction for projectiles. Add one `GroundRing` helper that lies flat on the floor, and use it for
the ring calls above. The glow shader ignores depth (`Additive.shader`), so ground rings should use the existing
behind-the-fighters order (`Fx.OrderBack`).
**Effort** S to M. **Risk** medium: every flash gets about 1.4 times wider, so sizes may need to come down and
hit numbers must stay readable. Not a new idea about floor glow: the owner rejected standing rings under hunters; these
last under a second and already exist.

### 4. Weapons are lit by a different system from the fighters

**Problem.** Bodies use the game's own shader and white key light. Weapon and boss props use the engine's standard lit
material (`Editor/WeaponPropSetup.cs:75-90`), but no script creates a light or sets ambient light, and the scene is made
empty (`Editor/ProjectSetup.cs:223`). [Code: searched all scripts] So a weapon gets only whatever default ambient
the engine supplies. The setup code already records the result: on the phone Kai's S dagger "read as a plain dark blade",
and Kai's props alone got a glow to hide it (`WeaponPropSetup.cs:91-103`). In the captures Eira's blade and Kai's sword
look flat and dull beside bright bodies. [Judgement: capture lighting is not the phone's] Props also miss the white
hit flash, for the same reason as finding 2.

**Fix.** Use `Ranksurge/Hunter` for props, keeping the base map and Kai's glow map (a small optional input). Weapons then
share the key light, district lamps, haze, hit flash and dissolve.
**Effort** M. **Risk** medium: all weapons change look, and Kai's gold was tuned by hand. Needs captures of every weapon
and the owner's phone. Do finding 2's small fix first.

### 5. Every Kai portrait has a smeared edge

**Problem.** The outer strip is edge pixels stretched sideways into flat streaks. [Measured: width where neighbouring
columns differ by under 35% of the picture's usual amount, then checked by eye]

| File | Streaked edge | Share of width |
|---|---|---|
| `kai-cutin.png` | left, 54 px | 7.5% |
| `kai-d-cutin.png` | right, 64 px | 8.9% |
| `kai-c-cutin.png` | right, 92 px | 12.8% |
| `kai-b-cutin.png` | right, 71 px | 9.8% |
| `kai-a-cutin.png` | right, 51 px | 7.1% |
| `kai-s-cutin.png` | right, 47 px | 6.5% |

It is worst on A and S, where orange chain and fire turn into bars. This is the main hero, shown at every ultimate
(`BattleScreen.cs:701`).

**Fix.** Repaint the strip from the original painting. If that is lost, crop the strip and trim the height to keep the
shape; Kai stays whole. **Effort** S. **Risk** low; check the round badge framing afterwards.

### 6. Monster cards: leftover background, two styles and one missing card

**Problem.** Cards feed the round badges in the turn strip (`Art.cs:433-459`). [Measured: files and rebuilt badges viewed]

- **Grey left inside the cut-out:** worst on `monster-lurker.png` (between the legs), then `rivetling` and `orrery`. Also
  a painted ground shadow or pale patches on `dockfang`, `stallskulk`, `strongbox` and `wraith`.
- **Not in the house style:** `ant`, `breachmaw`, `broodling`, `emberwing`, `serpent`, `shardling`, `whelp` and
  `anchorback` look like plain model previews, not dark painterly art. [Judgement]
- **Missing:** there is no `monster-wolf.png`, so a Breach Wolf uses the Moonfang Alpha boss art (`Art.cs:95-106`). In
  Harbor 7 the wolf is both a minion and the boss (`Core/GameData.cs:694`), so their badges are the same.
- **Squashed badge:** the badge crop takes fixed shares of width and height (`Art.cs:450`), whatever the card's shape.
  `monster-breachmaw.png` is 141 x 420, so its badge is pulled wide.

**Fix.** Clear the enclosed grey from the first seven cards; make the badge crop square in pixels; add a wolf card; then
repaint the eight plain cards as a set. **Effort** S for the cut-outs and crop, M for new paintings. **Risk** low.

### 7. Many hunters share one ultimate

**Problem.** [Measured: effect keys counted in `Core/GameData.cs`] 50 hunters use 27 different ultimate effects, but these are
shared:

| Effect | Hunters |
|---|---|
| `sanctuary` | Mina, Suki, Anselm, Amara, Nadia, Nikolai |
| `blizzard` | Aya, Ines, Pip, Silas, Coralie (and the normal skill of Eira, Silas, Noelle) |
| `titan-wall` | Doha, Tavita, Hollis, Brigid |
| `petals` | Yuna, Rin, Mirelle, Odette |
| `meteor` | Jax, Haru, Bao |
| `meteor-fist` | Toma, Teo, Mags |

Colour separates some, but not all: Aya, Ines, Pip and Silas are all pale blue. Three clearly contradict their names:

- **Rin's "Raijin Dance"**, a lightning move, throws **pink petals**, because the colour is fixed in code
  (`SkillFx.cs:540`). Yuna's crimson cuts are pink for the same reason.
- **Coralie's "Undertow Serenade"**, a sea song, is a snowstorm.
- **Mags's "900 Spin"**, a skateboard trick, is a meteor punch.

**Fix.** First, use the hunter's own colour in `PetalsOne` and move Rin to an existing lightning effect. Then give each
shared family one cheap signature layer: a shape, a particle kind and an entry direction. For example: notes for
Suki, snow for Anselm, a lighthouse beam for Nadia. The 13 newest hunters show the pattern (`SkillFx.Signature.cs`).
**Effort** S for the colour and Rin, M for each family. **Risk** low; keep the hit timing unchanged.

### 8. Texture flaws like the wolf boss's cheek

**Problem.** All 83 model packs were rendered front and back in their idle pose. [Measured: renders viewed; undersides
and attack poses were not] Visible flaws:

| Model | Flaw | Priority |
|---|---|---|
| `boss-wolf` | Pure white patch on the cheek. The texture has about 15 white islands, so check attack poses too | High |
| `bao` | A hard-edged black rectangle at the right hip, and square bites out of the jacket hem | High |
| `toma` | Jacket hem and lower sleeves broken into square, stepped pieces, clearest from behind | High |
| `diego` | Dark smudges on the lower front of the red jacket and over the zip | Medium |
| `calla` | A black speck on the bare thigh | Low |
| `lurker` | Brown, muddy smears around the paws | Low |

Bao and Toma may be holes in the model rather than paint, so look at the mesh first. No other pack showed a similar patch.
The white tags on newer hunters are their licence cards, and the Eclipse Wyrm's black chest disc looks deliberate.

**Fix.** Paint the wolf, Diego, Calla and lurker from neighbouring pixels. Repair Bao and Toma at the model.
**Effort** S for paint, M for the two models. **Risk** low; the usual in-engine captures apply.

### 9. Painted stages are still, and two have the wrong lamp colour

**Problem.** Nothing on a painted stage moves: the rain is paint, and `BuildPainted` adds no particles
(`Arena.cs:306-332`). [Code] All three lamps use the theme's one rift colour (`Arena.cs:329-331`), which suits five
districts but not:

- **Harbor 7:** pale cyan (`Arena.cs:1788`), while its paintings have an orange-red rift and warm lamps.
- **Skyline:** grey (`Arena.cs:1802`), while its paintings are strong blue. [Judgement on both: the lamp share is small]

Average floor brightness, 0 to 1 [Measured: middle floor band of each painting]: Red Spire **0.10 to 0.16**, most others
0.25 to 0.37, Hollow Sun **0.43 to 0.61**. On Red Spire, dark outfits and their shadows sink into the floor; in the
captures the fighters' feet are hard to find. **Plainest** [Judgement]: Harbor 7 stages 3 and 4, Subway Line 9 stage 1,
Red Spire's floors and Skyline stage 1.

**Fix.** Two cheap layers, no new paintings:

| District | Moving layer | Colour push | Lamps |
|---|---|---|---|
| Old Market | Slow lantern sparks | Slightly warm | Keep |
| Harbor 7 | Slanted rain, low sea mist | Cool shadows | Change to warm orange |
| Subway Line 9 | Rising green spores | Slightly green | Keep |
| Skyline | Fine rain, rare far flash | Blue | Change to blue |
| Red Spire | Rising embers, thin red floor haze behind the feet | Lift the darkest tones | Keep |
| Rift Core | Slow rising shards | Violet | Keep |
| Hollow Sun | Light snow, few gold motes | Cool, slightly darker floor | Keep |

Budget: one emitter, 30 to 60 small particles, one material, plus at most two large soft mist sprites, because big
see-through layers are what cost time on phones. The colour push is a change of numbers in the colour step that already
runs, so it adds no pass. Drop the far flash when Reduce flashing is on. Keep particles behind the fighters or very faint.
**Effort** M. **Risk** low to medium: measure frame time on a phone.

### 10. Records of origin and the store's AI disclosure

**Problem.** `plans/art/sources.md` does not list the 13 newest hunters, the 13 newest minion cards, the 28 battle
paintings, the 8 maps, the painted item and skill icons, or the 3D models and weapon textures. It still lists
files no longer shipped, such as `harbor-7-bg.jpg`. [Measured: names compared with the art folder]

No plan mentions declaring AI-made art. Google's help pages, read on 2026-12-23, say:

- Images and videos added for the **store listing and promotions** carry a per-item box to declare AI-made or AI-edited
  content, and declared items are labelled in the store
  ([help page](https://support.google.com/googleplay/android-developer/answer/17262077)). The game's
  screenshots, icon and banner are likely to need it. The page says "under certain circumstances" without defining them.
- The separate policy for AI apps is about apps that **generate** content for users
  ([policy](https://support.google.com/googleplay/android-developer/answer/14094294)). This game does not, so it
  appears not to apply. The pages read do not mention art inside a game.

**Fix.** Bring the record up to date, one row per batch: what, how it was made, who, when, terms. Add a store-listing step:
declare each listing image. Re-read the console's own wording on the day.
**Effort** S to M. **Risk** none to the game.

### 11. Captures cannot show the final look

**Problem.** Capture runs switch off HDR and all post effects (`Editor/ProjectSetup.cs:88-146`), for good speed reasons.
[Code] Bloom, tone, vignette and any district colour are therefore seen first on the owner's phone. White outfits (Eira,
Liv) are the ones to watch, as bloom starts at 0.95 brightness (`PostFx.cs:42`). [Judgement]

**Fix.** Add one optional job that renders a **single still** per district with the real pipeline, run by hand. At the recorded
5 seconds or more a frame, a few frames each is possible, but the start-up wait must be shortened for it.
**Effort** M. **Risk** low; keep it out of required checks.

### Small things

- **Theme colours in 3D scenes.** `Shader.SetGlobalColor` passes the raw value, with no conversion to linear colour, unlike
  a material's colour. The sun, sky, ground and fog (`Arena.cs:249-252`) therefore act lighter than their hex codes. The look was
  tuned by eye with this in place, so **do not "correct" it alone**; note it beside the code. [Code, and the engine's
  published source]
- **Wrong comment.** `Hunter.shader:124` says the key light is a little to the left; the maths puts it on the right.
  Right matches the paintings, so change the comment only. [Code]
- **Mirrored floor.** The painting is repeated upside down below its lower edge (`Arena.cs:1892-1899`). On Old Market stage 3
  the stone posts visibly mirror. The skill panel hides most of it; a short dark fade would hide the rest. [Measured: capture]

## Shader check on phones

| Check | Result |
|---|---|
| Missing variants in builds | None possible: no `multi_compile`, and all are in `Resources`, so always built. [Code] |
| Number overflow | Glow strength reaches about 5, far below the limit. [Code] |
| Precision | Positions, time and the dissolve pattern use full precision. [Code] |
| Fallback | None is set. A failed shader would show magenta, which is easier to notice than a wrong look. Leave. [Code] |
| Batching | No material buffer, and each model sets its own values, so the engine's batcher cannot group them. With about nine fighters this matters little. [Code, Judgement] |
| Per-pixel cost (`clip`, lamp loop, shadow floor) | Already in the performance review, finding 2. Not repeated. |

## Leave alone

- The battle camera, full-size fighters, no rim glow and no standing rings on hunters.
- The neutral white hunter light. It is why outfits look the same everywhere, and why gold no longer washes over them.
- Shadow direction: it falls towards the viewer in every district, matching the paintings' back light. [Code]
- The measured floor line for each painting (`Art.cs:143-152`), and the painting moving with camera shake.
- The 28 battle paintings, 7 boss cut-in scenes, 8 maps and item icons: one consistent style.
- Knees-up hunter portraits: that is the house style, not bad cropping (`plans/art/style.md`).
- The monster death effects, the Reduce flashing limit and the new texture compression.

## How to verify

1. **Weapons:** record the start of a battle and one hunter knock-out. No weapon is seen without its owner.
2. **Effects:** hit rings are round, and ground rings lie flat. Capture one hit, one slam, one shield and one projectile
   from each side, before and after.
3. **Weapon light:** captures of all weapons, idle and attack, then the owner's phone.
4. **Marks and textures:** zoomed renders with `agent-tools/battle-scale.js`, then the usual in-engine captures.
5. **Kai and cards:** view each file on a bright background, and all round badges on one sheet.
6. **Stages:** a 20 second clip per district on a mid-range phone, with frame time compared with the layer off.

## Suggested PR split

1. **Weapon hide fix** (finding 2) and the shader comment. Small, code only.
2. **Effects face the camera** (3), with Rin's effect and the petal colour (7, first step).
3. **Texture clean-up** (1, and the painted parts of 8). Must land before any public release.
4. **Kai edges, card cut-outs and badge crop** (5 and the small parts of 6).
5. **Weapons on the fighters' shader** (4), alone, because every weapon changes.
6. **District air and lamp colours** (9).
7. **Art record and store step** (10). Documents only.
8. Later: signature layers for shared ultimates (7), new monster cards (6), Bao and Toma repairs (8), full-look stills (11).

## Questions for the owner

1. Are the original, uncropped Kai paintings still available? If not, is a slightly tighter crop acceptable?
2. Should the eight plain monster cards and the missing wolf card be repainted in the house style now, or after release?
3. Can you confirm where and how the unlisted art and models were made, so the record and the store answers are true?
