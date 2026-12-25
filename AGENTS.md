# AGENTS.md — rules for every agent working in this repo

These rules are the owner's standing instructions for Rank Surge. They apply to
any AI agent (Muse, Gemini, Codex, Jules, or any other) and any human
contributor. CLAUDE.md and GEMINI.md carry the same rules for tools that read
only their own file. If a rule here conflicts with a one-off instruction in a
task, this file wins unless the owner personally says otherwise.

## Workflow

- **Plan first.** Every change starts as a dated plan doc in `plans/`
  (`plans/YYYY-MM-DD-<slug>.md`) before code or assets change.
- **PR for everything.** Branch, PR, independent review by a *different* agent
  than the author, address findings, then merge.
- **Local gate:** `unity/ci/CoreTests`, `GameCheck`, and `UgsCheck` must build
  with 0 errors. The local gate does **not** run Unity edit-mode tests — CI
  does. When a PR exists to fix a CI test, wait for that CI job to report
  before merging.
- **Descriptions sync with design (owner rule, 2026-12-16).** Any change to a
  character's design — model, weapon, outfit, proportions — must update that
  character's descriptions in the SAME PR: the design spec
  (`plans/hunters/<id>.md` or `plans/hunters/new-hunters.md`, plus the weapon
  entries in `plans/2026-12-15-weapon-props.md`) and the in-game `HunterData`
  weapon/lore/look fields in `unity/Assets/Ranksurge/Scripts/Core/GameData.cs`.
  Historical creation records are verbatim — append a dated sync addendum
  rather than rewriting them. A fix that brings the model back in line with
  the existing text needs no text edit; say so in the PR instead.
- **Standing approval:** the owner has pre-approved git clone and all
  processing of this repository. Never ask for clone permission.
- **Agent scripts go in `agent-tools/` (owner rule, 2026-12-22).** Every script
  an agent creates is added there as a reusable tool: general arguments, a
  usage line at the top, and a row in `agent-tools/README.md`. Check that
  README before writing a new script. Its tools view, measure, screenshot and
  repair models without Unity; their previews are what a model PR attaches
  (see Model & asset QA).
- **Never call a model done or perfected** on the strength of Blender renders,
  filenames, or green CI alone. The owner's device verdict is the final visual
  gate.

## Model & asset QA — previews before merge

**No previews, no merge** (owner rule, 2026-12-23; CI no longer makes in-engine
pictures). Any PR that adds or changes a model, weapon, animation, or texture
must attach **rendered previews of the shipped files** for every changed model:
idle and attack poses, front view, at battle scale, next to its portrait art,
with its weapon. Say in the PR that they are previews, not in-engine
screenshots. The game breaks models in ways only the engine shows (see rule 7),
so the owner's check on a phone is still the final gate, and in-engine
screenshots are welcome whenever Unity is at hand.

Every rule below exists because it shipped broken once (2026-12-15):

1. **Identity by game ID.** Verify each model against its portrait art by game
   ID. Never trust Meshy asset names, thumbnails, or filenames — packs have
   contained a different character's model. Canonical IDs: `mina` = Narae Seol,
   `doha` = Gunho Pyo, `toma` = Bram Okoro; Veyra is story-only.
2. **Anatomy in motion.** Check idle *and* attack/skill poses. Legs must be
   separate and visible; no fused garment masses (shipped: Odette, Anselm,
   Haru, Mina), no truncated limbs. Portraits cropped at the waist or mid-thigh
   produce cropped models (shipped: Nadia, Pip) — extend the portrait to full
   body before generating.
3. **Proportions.** Model height after `BodyScales` must sit within tolerance
   of the roster median (~1.88). Scale outliers shipped at +11% and +15%.
4. **Grounding.** Feet on the ground in idle: no floating, no sunk hems
   (shipped: Anselm, both directions at different times).
5. **Clips complete.** Every clip slotted in the rig table must exist in the
   imported pack, and the generated AnimatorController must have Basic, Skill,
   Ultimate, Hit, and Victory states. Missing clips fail *silently* — Kai
   shipped with no Skill or Ultimate at most ranks. `HunterModelTests` in CI
   is the gate; never weaken a test to make it pass.
6. **Weapon presence.** Every hunter's weapon must be visible in the previews.
   In-mesh weapons can dissolve during generation (shipped: Kofi's lightning
   spear, reduced to shards). If the weapon did not survive, build a prop.
7. **Weapon prop scale.** FBX unit declarations lie: centimetre-declared props
   import at 0.01× with a 100× compensating root scale. Verify every prop's
   size *numerically* — imported bounds × root scale against the registered
   tip reach. Kai's S-rank dagger shipped at ~1 cm (a yellow speck).
8. **Quadrupeds are high-risk.** Meshy's rigger struggles with four-legged
   models: the ant could not be rigged at all, and the wolf collapsed into a
   blob. Quadrupeds need pose renders across *all* clips before import and
   previews of the imported file after.
9. **In-game registration.** A file in Drive or a folder is not a model in the
   game. Verify the model is registered and actually renders in-engine
   (shipped: Mirelle as a flat 2D card).
10. **Attacks behave.** Attacks play once, with no spinning and no root drift,
    and return to idle. Root motion is locked by design; do not re-enable it.
11. **Know the non-defects.** The shared Attack clip dips the whole roster to
    ~66–76% of idle height; that dip alone is *not* a defect (Calla, Coralie,
    and Eira are correct). Judge by whether the anatomy is modeled and
    visible, not by the dip.
12. **One weapon per hunter, and captures must equip what the build equips.**
    A prop layered over an in-mesh weapon ships two weapons (Kai carried his
    generated dagger plus the rank prop at every rank; the S remnant was even
    weighted to a leg bone, so it wandered off the hand in poses). Remove or
    account for the in-mesh remnant when a prop replaces it. And the capture
    setup must generate every asset the build generates — when CaptureSetup
    skipped WeaponPropSetup, every capture rendered Kai's procedural fallback
    blade and sphere chain, so review screenshots showed a weapon the game
    never shipped (2026-12-15).
13. **No real brand marks.** Generated clothes and shoes can carry marks that
    look like a real company's. Zoom in on chest, sleeves, shoes and caps in
    the texture and the portrait, and paint out ticks, stripe sets, logos and
    lettering (shipped: Kofi's tick, Mags's shoe stripes).

## Art & generation

- One house style for all art: dark rich painterly anime glamour splash art,
  glossy, dramatic rim light, deep shadows, saturated jewel tones. Restyles
  preserve outfit and identity; the reference image is the spec.
- Meshy: API-first (web UI only when the API cannot do it). The API and web
  credit pools are separate — say which pool a number comes from.
- Kai's weapon is a short broad chain-dagger, not a sword. The city is
  Kaelport.

## Cutscene videos (hard rules, 2026-12-25)

1. **Crisp look.** Every character in a video and in its reference pictures is
   drawn in the crisp cinematic anime look of the Kai and Sera sheets in
   `plans/art/cutscene-refs/cinematic/`: thin sharp ink lines, hard-edged cel
   shadows, deep blacks, thin rim light, never painterly. Outfit, identity and
   skin tone match the game portrait.
2. **Reference pictures in every generation.** Every video generation, including
   short fixes, passes in the approved sheet of every character who appears in
   that clip, at the right rank, plus the place picture. A text description alone
   is never enough.
3. **One voice per character.** Every prompt uses the same voice description word
   for word, from the voice table in `plans/2026-12-24-cutscene-scripts-v6.md`.
   The owner approves each new character's voice once.
4. **Approved shots stay locked.** A fix changes only the shot the owner named;
   everything else keeps the approved take.
5. **No filming before the owner approves the script.** (Chapter 2 is the one
   exception: the owner asked for the whole chapter to be started.)
6. **Monsters match the game:** the same crisp look, a reference picture made from
   their game design, and only that district's monsters in a scene.
7. **Drafts first:** low resolution, with a credit limit set beforehand. HD and
   uploads only after the owner says yes.
8. **Already agreed:** skin tone is named for each person and checked against the
   game portrait; the chain, light and people keep their screen direction across
   cuts; one steady expression per line; natural pace, no drawn-out words; every
   scene ends on the view the next game screen opens on; scripts and prompts are
   updated with every change.
