# Track Unity's .meta files and project settings

**Version 1.0** (2026-12-25): plan and change.

Subarna, 2026-12-25, after opening the project showed 1,907 untracked files: "make the reccomended changes and push to main".
This one goes straight to main, without a pull request, on that word.

## Why

The repo carried scripts and art but almost no `.meta` files and no project settings. Every fresh clone made its own asset
IDs, settings and package versions, and every editor open left the whole set showing as untracked.

## Committed

- The `.meta` file of every tracked asset and folder.
- `ProjectSettings/` and `Packages/packages-lock.json`.
- What those settings point to by ID: the URP asset and its renderer, the URP global settings, the default volume profile and
  the empty Main scene.

## Ignored, because the setup scripts build it

- Hunter, monster and weapon prefabs, weapon materials, Animator controllers and the controller version stamp.
- `Resources/PostFx.asset`: `ProjectSetup` only makes it when it is missing, so a committed copy would hide later changes to
  `PostFx.Configure`.
- The capture pipeline assets, which only capture runs make.
- `ProjectSettings/PackageManager.policy`, an opaque file the local Package Manager writes.

No committed file refers to an ignored prefab, material or controller by ID.

## From now on

- A new, moved or deleted asset is committed together with its `.meta` file.
- Import settings still come from the importer code, which sets them on every import.
- `ProjectSetup` keeps an existing URP asset, so a change to `Pipeline()` also needs the committed asset updated.
- A local capture run points the project settings at the capture pipeline. Do not commit that change.

## Check

A clean clone of the first commit, opened in Unity 6000.3.30f1 on a Mac: all 407 edit-mode tests passed and no tracked file changed.
Unity added `ShaderGraphSettings.asset`, which is now committed too. The three C# checks did not run locally, because that Mac
has no .NET SDK; CI runs them on the push. No Android build was made locally.
