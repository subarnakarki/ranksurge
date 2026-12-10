# Ranksurge client: engine test

One portrait battle (Kai, Sera Vance, Narae Seol, Gunho Pyo vs 2 goblins, a breach wolf and the Goblin Warlord) in **Phaser 4**, wrapped with **Capacitor 8**, to check the engine-test pass bar on real phones:

- a steady 60 fps on a mid-range Android phone with 8 units, effects and an ultimate cut-in
- cold start under 5 seconds, taps that respond without lag
- builds for both platforms from CI

Art is placeholder shapes; the load is real: 8 animated units, always-on ember particles, hit sparks, chain "tether" lines, floating damage numbers, camera shake/flash, and a full-screen ultimate cut-in with a glow filter and speed-line particles.

The app opens on a **title screen** (Kai's key art). On a first run, tapping it shows a short System intro and drops straight into Breach 1, with one-time hints for targeting, skills, ultimates and Auto, then Hunters and Oaths on the map. Hints are tracked in localStorage `ranksurge.tutorial` and logged as `tutorial` events. Later runs go from the title to the **Old Market map**: four breaches that open in order, the last is the Goblin Warlord. Winning applies rewards, xp, loot and rank-ups through `@ranksurge/battle`'s `finishBreach`; beating the Warlord offers the echo bind. Progress is saved locally (`src/game/store.ts`), and a playtest event log (session_start, tutorial, breach_start, breach_end, breach_quit, echo_bind, progress) is kept in localStorage under `ranksurge.events`. **Reset save** on the map (tap twice) starts over, tutorial included.

Art in `public/art/` is Kai's approved Gemini set from Drive (placeholder art for the playtest; final store art gets an artist rework, per the art brief).

Two battle modes:

- **Play** (from the map): the real rules from `@ranksurge/battle`, using the saved strike team (Kai, Sera Vance, Narae Seol, Gunho Pyo) at their saved levels. Tap an enemy, then a skill. Buttons show each hunter's skill names and cooldowns. `?auto=1` starts on Auto.
- **Benchmark** (Run 60s test or `?bench=1`): `src/battle/benchBattle.ts`, a fixed 4 v 4 stress battle (8 units, as the bar asks; real breaches have at most 3 enemies) that forces an ultimate cut-in about every 6 seconds. It emits the same event shapes as the real module but is not the game's rules.

`npm run build` builds `@ranksurge/battle` first (the client imports its `dist/`).

## On the phone

- Top-left meter: live fps, worst frame, detected display Hz, first battle frame (ms since the WebView started) and median tap response.
- **Run 60s test**: restarts the battle on Auto at 2×, forces an ultimate cut-in about every 6 seconds, and after 60 seconds shows PASS or MISS with the numbers. Screenshot that card.
- PASS means, over at least 45 s of real drawing: average fps at or above 95% of min(60, display Hz), at most 2% of frames over 25 ms (a dropped frame at 60 fps), and 1% lows above 45 fps. Frame gaps over 1 s (app backgrounded, screen off) are excluded and shown as pauses; if they eat too much of the run it says RERUN. Scoring lives in `src/benchScore.ts` with unit tests in `scripts/benchScore.test.ts`.
- Cold start: the meter's "first frame" covers only the web part. Also time it from tapping the app icon to seeing the battle (force-close the app first).

## Run locally

```sh
npm install              # at the repo root
npm run client:dev       # http://localhost:5173, ?bench=1 starts the test, ?secs=N shortens it
npm run client:smoke     # headless smoke test used by CI
```

## Install on Android

1. Open the latest green **client** run in GitHub Actions and download the `ranksurge-engine-test-apk` artifact (a zip with `app-debug.apk`).
2. Copy the APK to the phone (or download it on the phone), open it, and allow installing from that source.
3. Open **Ranksurge Test**, tap **Run 60s test**, and screenshot the result.

Or with a cable: `adb install -r app-debug.apk`. Chrome on your computer can inspect the WebView at `chrome://inspect` (debugging is on in this test build).

## Install on iPhone

CI proves the iOS project compiles but can't sign it. To put it on your phone you need a Mac with Xcode:

1. `npm install && npm run client:build && cd apps/client && npx cap sync ios && npx cap open ios`
2. In Xcode: select the **App** target, Signing & Capabilities, choose your Apple ID team (a free personal team works for 7 days), and change the bundle id if Xcode asks.
3. Plug in the iPhone, enable Developer Mode on it (Settings, Privacy & Security), pick it as the run target and press Run.
4. Run the 60s test and screenshot the result.

Once the Apple Developer account exists, CI can upload signed builds to TestFlight instead.
