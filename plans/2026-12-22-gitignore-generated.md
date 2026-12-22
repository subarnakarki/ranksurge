# Ignore captures and generated Unity assets

Opening the project in Unity or running captures locally leaves well over a thousand untracked
files, which bury real changes and are easy to commit by accident.

- Root `.gitignore`: `/capture/`, `/capture-logs/`, `/build/`.
- `unity/.gitignore`: `.meta` files, the controllers, materials, prefabs, scene and pipeline assets
  that the editor setup scripts rebuild, and `ProjectSettings` apart from `ProjectVersion.txt`.

This follows the existing convention: the repo carries scripts and art, not generated assets.
Tracked files are unaffected, including `TutorialPacingAsset.cs.meta`. Patterns name generated
paths, so a new hand-made `.asset` still shows up in `git status`.

Also commits `unity/Packages/packages-lock.json`, so every machine and CI resolve the same package
versions, and the editor revision line Unity added to `ProjectVersion.txt`. Both feed the CI Library
cache key, so the first run after this is slower.

Also untracks two `.pyc` files in `tools/portraits/__pycache__/` that were committed by mistake.

Check: `git status --short -uall` lists only real changes, and every tracked file that matches an
ignore pattern stays tracked.
