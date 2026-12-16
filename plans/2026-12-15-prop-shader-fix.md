# Prop magenta fix: captures render without the render pipeline (2026-12-15)

Every weapon-prop strip in the model-QA captures is a solid magenta silhouette
(30/30), and ~35 of 42 hunter strips show a magenta weapon — yet the same props
render with their real materials in the Android build (on device, Kai's blade
reads dark steel/gold, never magenta). The prop geometry, materials and
textures are all correct. The captures are lying: they render in the wrong
render pipeline. This PR fixes the capture setup so the captures render the
game the way the game actually renders. No material, shader, model or prop
file changes.

## Root cause

Three facts combine:

1. **Weapon props are the only 3D assets on URP Lit.**
   `WeaponPropSetup.BuildMaterial` builds each prop's material with
   `Shader.Find("Universal Render Pipeline/Lit")`. Every hunter and monster
   body instead renders with the custom `Ranksurge/Hunter` shader — plain CG
   with an untagged pass, which renders under any pipeline. The legacy hunter
   materials (`HunterModelSetup.BuildMaterial`, also URP Lit) are dead weight:
   bodies always get the runtime `Ranksurge/Hunter` material from `Hunter3D`.

2. **URP is only switched on by `ProjectSetup`.** It creates
   `Assets/Ranksurge/Settings/Ranksurge-URP.asset` and assigns it as
   `GraphicsSettings.defaultRenderPipeline` (and per quality level). The repo
   carries no `ProjectSettings` beyond `ProjectVersion.txt`, so a fresh
   checkout has no pipeline asset assigned at all — the default is the
   Built-in Render Pipeline.

3. **The capture path never runs `ProjectSetup`.** Its auto-run is
   interactive-editor only (`Application.isBatchMode` returns early), and
   builds call it explicitly (`BuildScript.Build`). The playmode captures'
   prebuild step, `CaptureSetup`, hand-picks only `HunterModelSetup` and
   `MonsterModelSetup` (the kai-battle-weapon branch added `WeaponPropSetup`,
   which is why the props generate at all in recent capture runs) — never the
   pipeline assignment.

So every capture renders Built-in. Under Built-in, URP Lit has no usable pass,
and Unity silently substitutes the magenta error shader — no compile error is
logged, because the shader is never compiled for that pipeline. Bodies render
fine because their shader doesn't care which pipeline is active. That is the
whole defect: one cherry-picked setup list, one missing assignment.

### Evidence (capture run 49706621016, the manual/110 model-QA set)

From that run's editor log (`capture-logs/playmode.log` in the artifact):

- `Ranksurge-URP` occurs **0 times** — the pipeline asset was never created in
  the capture session; `ProjectSetup`'s "project set up" line is absent.
- The only setup lines are the three cherry-picked ones: "42 hunter models set
  up", "14 monster models set up", "30 weapon props set up" — the last via
  `CaptureSetup.Setup()` → `WeaponPropSetup.Apply` (stack trace in the log).
- **Zero** shader errors in 1.25 MB of log — consistent with silent error-
  shader substitution, not a compile failure. The graphics device
  (llvmpipe/OpenGLCore) is a red herring: bodies render correctly on it.

## Where the failure does and does not reach

- **Captures / test-runner runs: BROKEN** (this PR fixes them). Any
  environment that runs the playmode captures without a prior full
  `ProjectSetup` renders every URP Lit material magenta.
- **Android builds: NOT affected.** `BuildScript.Build` calls
  `ProjectSetup.Apply()` before every build, so the pipeline is assigned and
  URP Lit compiles and renders normally — matching the on-device evidence.
- **Interactive editor: NOT affected once setup has run.** Opening the project
  runs `ProjectSetup` and assigns the pipeline. (An editor whose first-open
  setup never completed shows the same magenta in Test Runner captures; after
  this PR the capture prebuild runs the full setup itself, so captures
  self-heal either way.)

## The fix

`CaptureSetup.Setup()` now calls `ProjectSetup.Apply()` — by reflection, the
same pattern it already uses, keeping the test assembly runtime-only — instead
of the cherry-picked `HunterModelSetup`/`MonsterModelSetup` list.
`ProjectSetup.Apply` already runs those two plus `WeaponPropSetup` itself, so
nothing is lost; what is gained is the pipeline asset + assignment, the PostFx
profile, and the player/scene setup — exactly the state an editor open or a
build runs in. The doc comment on `CaptureSetup` is rewritten to say why: a
partial setup silently renders the wrong pipeline, and every URP material
turns magenta while the custom-shader bodies look fine.

Side effect, intended: **all** capture parts (battle video, roster, screens,
layout, tutorial) now render under the production pipeline, bloom included, so
captures finally match the shipped game instead of a Built-in approximation.

## Out of scope (confirmed geometry, stays on the list)

These three are visible in the magenta silhouettes themselves, so they persist
under any material — geometry/framing defects, not shader:

- **kai-blade-s** — blade visibly detached from the grip (gap in the
  silhouette between blade and handle).
- **eira-glaive** — pommel is a separate diamond floating below the grip.
- **lio-bow** — silhouette is an amorphous blob with no bow outline; the
  shape/framing is wrong independent of colour (the post-fix capture will
  make it fully judgeable).

Also untouched, per the battle-equip investigation's ownership: `Hunter3D`
weapon equip logic, sockets, and Kai's chain assembly rendering.

## Proof

The PR's capture run, model-qa part: prop strips (tavita-club, coralie-harp,
teo-gauntlets, kai-blade-s among them) and the kai-s / tavita / coralie / teo
hunter strips, before (manual/110) and after, in the PR body. Props must show
their real Meshy textures; the three geometry cases above are expected to
remain visibly wrong-shaped — in colour.
