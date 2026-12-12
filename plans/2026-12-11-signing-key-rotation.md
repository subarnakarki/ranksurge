# Signing key rotation

Version 1.0, 2026-12-11. History: 1.0 first version, written with the rotation PR.

## What happened

The repo went public on 2026-12-11 to restore GitHub Actions minutes. The dev
signing keystore at `unity/Signing/ranksurge-dev.keystore` and its password in
`BuildScript.cs` went public with it, and both remain in git history forever.
That key is compromised: anyone can sign APKs with it. It must never sign a
release build, and removing the file does not un-burn it.

## Rotation

- A new dev key was generated (RSA 2048, alias `ranksurge-dev`, long validity)
  and stored only as repository secrets: `ANDROID_KEYSTORE_BASE64`,
  `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.
  The keystore and password are not in the repo, PR, or logs.
- The old keystore file is deleted from the tree and `*.keystore` / `*.jks` are
  gitignored at the root and under `unity/`.
- `BuildScript.ApplySigning` no longer contains any password. It signs with a
  keystore passed via game-ci `androidKeystore*` inputs (CI), or a local
  gitignored `Signing/ranksurge-dev.keystore` when `RS_DEV_KEYSTORE_PASS` is
  set, or falls back to Unity's debug key with a warning.
- The workflow still needs the four `androidKeystore*` inputs wired to the
  secrets on the unity-builder step (workflow files need a token scope Zara
  does not have; Subarna applies that snippet). Until then, main APK builds
  are debug-signed and may need a reinstall each time.

## Consequences

- Android refuses an upgrade signed with a different key, so the first build
  on the new key needs an uninstall/reinstall; the local save is at risk
  (cloud save should restore it).
- After the workflow inputs land, CI builds sign with the stable secret dev
  key again and install over each other as before.
- A real release key is a separate key with its own secrets, created before
  Play submission. Never reuse this dev key or the burned one for release.
