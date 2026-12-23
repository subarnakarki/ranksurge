# Cloud save, at a later date

Version 1.1, 2026-12-23. 1.1: the owner moved this work to a later date and keeps backup codes until then. Nothing is built yet.
Evidence: the [save safety review](2026-12-23-save-safety-review.md); findings are numbered as there.

## Decisions

- **Cloud save is worked on later, and is meant to be on in production.** This replaces the review's advice to launch with it off.
- **Backup codes stay in the game for now.** They leave the store build when cloud save ships, and no later than the first
  real-money sale. The owner's reason: people could work out
  how to make codes and unlock paid content.

## Is the worry about codes right?

Yes. A code is the whole save, compressed and base64-encoded, with no signature or encryption (`Core/SaveCode.cs`). Anyone can
decode one, change crystals or hunters, and load it back.

Removing codes closes the easy way in, not every way. The save on the phone is also plain, and cloud save uploads whatever the
phone holds, so someone with a modified phone or app could still edit it. What protects paid content is the server deciding what
a player owns.

## Work, in order

1. **Hide backup codes in the store build**, together with switching cloud save on. Remove the copy and load rows from Settings, and the code behind them, unless it
   is a development or test build. The Play bundle must not contain them; check that in the build.
2. **Safe loading** (finding 1), done earlier in the [review fixes](2026-12-23-review-fixes-build.md): an unreadable save never starts a new game silently.
3. **Sync rewrite** (7 to 10): write lock, upload ids, the losing copy kept, clear messages.
4. **Google Play Games sign-in** (11), or cloud save does not survive a reinstall. Needs the owner's Unity Cloud and Play
   Console setup.
5. **Version safety** (12): an older game never deletes newer content.
6. **Before the first real-money sale** (13, 14): crystals, summons and purchases decided on the server, with every receipt
   checked there. See [release readiness](2026-12-12-release-readiness.md).

Turn cloud save on for players only after items 2 to 5 pass a test with two phones and a reinstall. The privacy policy and the
Play data safety form must cover cloud save too.
