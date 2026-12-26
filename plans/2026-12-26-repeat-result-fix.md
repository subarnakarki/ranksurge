# Repeat runs: the result popup that filled the screen

**Version 1.0** (2026-12-26). **Status:** fixed, waiting for Subarna's check on a phone.

**Report:** Subarna repeated Moonfang Alpha ×10 and got an empty dark screen, with two screenshots.

**Cause.** `RepeatResult` measured its summary (levels, stones, cores, daily quest) before giving the panel its width. A new panel is 100 wide, so
the words had 8 to wrap in, went one letter to a line, and the panel came out many screens tall. Its words and buttons were all off the screen.
It happened at ×3 and ×5 too, whenever a run paid any of those. The rewards were saved before the popup opened, so nothing was lost.

**Fix.**

1. The panel gets its width first, then the words are measured.
2. The panel is never taller than the screen. If the summary would push it past, the summary shrinks to the room left.
3. A test opens the popup with everything it can say, on the shortest phone, and checks that the panel and both buttons are on the screen.
4. `agent-tools/ui-preview` gets a `repeat` step, which shows the fault before the fix and the popup after it. The tool did not build any more,
   because its stand-in lacked `VideoDownloads.Stuck`; that is added.

The other popups that size themselves to their words were read: each sets its width before measuring.
