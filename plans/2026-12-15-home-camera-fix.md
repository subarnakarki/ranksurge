# Home camera fix — drag-orbit unreachable on device (2026-12-15)

## Symptom (Subarna, on device, build containing PR #116)

On the home screen he can pinch-zoom, but one-finger drag does NOT orbit or tilt
the camera, and there is no way to go to a specific character.

## Diagnosis — root cause with evidence

**The camera pad is raycast-invisible. It has never received a single pointer event.**

- `HomeScreen.Build()` creates the pad via `Ui.Image(FullRoot, Art.Pixel, transparent, "camera-pad")`
  and fills the screen with it (HomeScreen.cs:47–48), then adds `HomeCameraPad`.
- `Ui.Image()` sets `img.raycastTarget = false` by default (Ui.cs:111). HomeScreen never
  sets it back. A Graphic with `raycastTarget = false` is excluded from EventSystem
  raycasting, so `HomeCameraPad`'s `OnPointerDown / OnBeginDrag / OnDrag / OnPointerClick`
  never fire. There is no other reference to the pad anywhere in the codebase
  (grep for `camera-pad` / `HomeCameraPad` outside HomeScreen.cs: none).
- Every other interactive full-screen layer in the game remembers the opt-in —
  e.g. ArenaScreen.cs:147, Chrome.cs:271, Guide.cs:66, EnergySheet.cs:21 all write
  `shade.raycastTarget = true` right after `Ui.Image(...)`. The pad is the one place that forgot.
- PR #116's own diff (commit 8a3124f) shipped the pad exactly this way, and 8a3124f is an
  ancestor of current main — so the layer IS in the build he runs; it is just dead.
  HomeScreen.cs has not changed since 8a3124f.

**Why zoom works while drag doesn't** — pinch zoom and the mouse wheel are polled in
`HomeCameraPad.Update()` from `Input.touchCount` / `Input.mouseScrollDelta`, which need
no raycast at all. Drag, tilt and tap all go through the EventSystem, which never sees
the pad. `Hold` never fires either, so `_touching` is permanently false (harmless only
because the glide-back then always runs).

**Coverage check (what sits above the pad)** — the pad is the first child of `FullRoot`;
the `Root` ("Safe") sibling renders above it, but its raycast targets are only the
normal chrome: pin discs/labels, rail buttons, the Next button, the WhatNext pill,
bottom nav (the TopBar background itself is `raycastTarget = false`; the top/bottom
shade strips set it false explicitly; the `_labels` rect has no Graphic). So this is
not a "covered by a full-screen panel" problem — once the pad is raycastable, the whole
open street drags, and drags that start on a button still go to the button (drag events
bubble to ancestors; the pad is a sibling, not an ancestor, so buttons keep their
press/click behaviour untouched). The hunter card's shade stays modal while open,
exactly like every other sheet in the game.

## Fix

1. **One line:** `pad.raycastTarget = true;` in `HomeScreen.Build()`, with a comment
   saying why (Ui.Image defaults it off; the pad IS the input surface).
   This restores the shipped PR #116 behaviour as designed: drag orbits (yaw,
   unbounded) and tilts (pitch clamped by HometownLayout.MinPitch/MaxPitch), a tap
   that stays under Unity's drag threshold still counts as a tap (HomeCameraPad's
   OnPointerClick checks `e.dragging`), pinch/wheel zoom unchanged.

2. **Tap a hunter → camera glides to a close-up of that hunter** (the missing piece).
   Chosen arrangement, from the existing code: the card panel is a large bottom
   sheet (640×860) that would cover a centred close-up, so the flow is —
   tap hunter → camera glides in and frames them → their card opens once the
   camera arrives. Both stay reachable (Gear/Details live on the card, as today),
   and the close-up is seen clean during the glide.
   - New state: `_focus` (TeamMember), `_focusPivot` (hunter home + FocusHeight),
     `_focusDist`, `_focusK` (0..1 blend), `_focusCardShown`.
   - Tick generalises the pose: pivot = Lerp(HometownLayout.Pivot, _focusPivot,
     smoothstep(_focusK)); distance fitted by MaxDistanceAt until fully focused.
     At _focusK = 0 the pose is exactly today's CameraPose result. While focused,
     the idle glide targets FocusPitch/FocusDistance instead of the team shot,
     starts immediately (no GlideDelay wait), and the idle sway is off.
   - Ways back: closing the card (shade tap or ✕) also leaves focus and glides
     back to the team shot; tapping the focused hunter again (before the card
     opens) leaves focus; tapping empty street leaves focus; starting a drag
     (Swing/Tilt) takes control back and cancels focus. Pinch while focused
     zooms the close-up within the focus range instead of unfocusing.
   - New HometownLayout constants: FocusDistance 5.4, FocusMin 3.4, FocusMax 8.5,
     FocusPitch 8°, FocusHeight 1.65 (chest height of a 3.0-tall hunter).
   - Guide copy updated: "tap a hunter to step closer and see their card".

## Not changed

- Pinch/wheel zoom path, drag-threshold tap behaviour, pin/rail/nav behaviour,
  card contents, glide-back-to-team-shot after a free drag.

## Gate

Local builds: unity/ci/CoreTests, GameCheck, UgsCheck — 0 errors.
Device verdict is the visual gate (orbit feel, close-up framing), as always.
