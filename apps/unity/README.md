# Unity engine test

The Unity version of the engine-test benchmark: the same 4 v 4 battle, Old Market art, ultimate
cut-ins, 60 s run and pass bar as the Phaser client (`apps/client`, bench mode), so the two engines
can be compared on the same phone.

- Everything is built from code: `Assets/Scripts/BenchGame.cs` (scene, effects, cut-in, measurement),
  `BenchBattle.cs` (port of `apps/client/src/battle/benchBattle.ts`), `BenchScore.cs` (port of
  `apps/client/src/benchScore.ts`). `Assets/Editor/BuildScript.cs` creates the materials and the one
  scene, then builds the APK.
- Art in `Assets/Resources/Art` is PNG copies of `apps/client/public/art` (Unity does not import WebP).
- CI: `.github/workflows/unity.yml` (GameCI). Needs repo secrets `UNITY_LICENSE`, `UNITY_EMAIL`,
  `UNITY_PASSWORD`. The APK is the `ranksurge-unity-apk` artifact.

## Running the test on a phone

1. Install the APK from the latest "Unity engine test" run (allow installs from unknown sources).
2. Close other apps, plug in, set the display to 60 Hz if the phone allows it.
3. Open the app, tap once, and leave the phone alone for 60 s.
4. Screenshot the result card. The bar is the same as the Phaser build: >= 45 s measured,
   average >= 57 fps, <= 2% frames over 25 ms, 1% low >= 45 fps.

Unlike the Phaser card, slow frames are split by the phone's own GPU/CPU frame timing.
