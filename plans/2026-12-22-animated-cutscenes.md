# Fully animated cutscenes — 2026-12-22

**Version 1.0** · history:

- 1.0 (2026-12-22): first version, on Subarna's ask: replace the cutscenes with full animation made from the repo's own art, with a unique anime-style voice for each character, trying open-source tools first.

## Step 1: the open-source test

- **Voices:** Qwen3-TTS VoiceDesign (Apache 2.0) on the CI runner: 10 characters, three takes each, from the prompts in `agent-tools/cutscenes/voices.json`.
- **Animation:** Wan 2.2 (Apache 2.0) on a free Hugging Face Space: prologue shot 12 in two 5-second clips, from the first frames in `agent-tools/cutscenes/frames`.
- The `open-cutscenes` workflow runs both and puts the results on the `cutscene-tests` branch. The Hugging Face token is the repository secret `HF_TOKEN`.

**Pass:** Subarna sees the same Kai as `kai-cutin.png` in real motion, and picks a voice take for each character.

## Step 2: only after the test passes

- The other shots and scenes, then `CutsceneScreen` plays a scene's video when one exists, with Skip and subtitles, and falls back to the current scene when it does not.

## Out of scope

No game code or story text changes. Paid tools only if the open-source test is not good enough.
