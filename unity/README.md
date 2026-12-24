# Ranksurge (Unity)

The Unity 6 version of Ranksurge: a portrait mobile hunter RPG with turn-based battles, a hunter roster,
gear and a Summoning Gate. Everything here is original to Ranksurge.

## Open it

1. Install Unity **6000.3.30f1 (Unity 6.3 LTS, covered by a free Personal license)** with Android Build Support (Unity Hub > Installs).
2. Open the `unity` folder as a project.
3. On first open, the project sets itself up (URP with bloom, portrait Android settings, the Main scene).
   You can run it again from **Ranksurge > Set Up Project**.
4. Open `Assets/Ranksurge/Scenes/Main.unity` and press Play. A 1080x1920 Game view looks closest to a phone.

To build an APK on your own machine: **Ranksurge > Build Android APK** (writes `Builds/Android/Ranksurge.apk`).

## How it's put together

| Folder | What's in it |
| --- | --- |
| `Scripts/Core` | The game rules in plain C#: battle, turn meter, skills, statuses, gear, recruiting, saves. No Unity code, ported 1:1 from `packages/battle` so battles match the TypeScript game exactly. |
| `Scripts/Game` | Everything you see: screens, battle presentation, skill effects, UI built in code. |
| `Scripts/Game/Cloud` | Cloud save: `CloudSync` signs in, picks which copy to keep and uploads changes. Works with no service built in (the save stays on the phone). |
| `Scripts/CloudUgs` | The Unity Gaming Services adapter. Compiles only once the Cloud Save package is in the project. |
| `Scripts/Editor` | Project setup, the build script and the hero definition exporter. |
| `Resources/Art` | Painted art from the web client. Effect textures (glows, slashes, bolts, runes) are generated in code. |
| `Resources/Shaders` | Additive glow and the unit shader (hit flash, rim light, dissolve on death). |
| `Tests/EditMode` | NUnit tests for the rules. |
| `ci` | Projects that run the rules tests and compile-check the game code with plain `dotnet`, no Unity license needed. |

Screens: Title, Map (Old Market and five more districts, four breaches each with a boss), Breach briefing
with oaths, Battle, Results with echo binding, Hunters, Hunter detail (stats, skills, gear) and the Summoning Gate.

## Cloud save

Saves carry a revision, the time, the phone and the account (`Core/SaveSync.cs`). When the game starts it signs in
as a guest, compares the two copies and keeps the one that moved on. If both moved on (two phones played offline) the
player picks one. Changes upload a few seconds later and when the app is paused; offline play catches up later.

To turn it on:

1. Create a free project in the Unity Cloud dashboard and turn on Authentication and Cloud Save.
2. In the Unity editor, link the project (Edit > Project Settings > Services) so `ProjectSettings` gets its cloud project id.
3. Add `com.unity.services.authentication` and `com.unity.services.cloudsave` with the Package Manager. The
   `Ranksurge.CloudUgs` assembly then compiles and plugs itself in. Settings shows the status and a Sync now button.

## CI

`.github/workflows/unity.yml` runs the rules tests and the compile check whenever the game changes. The Unity edit-mode tests and the
Android APK build run once these repository secrets exist:

- `UNITY_LICENSE`: the contents of your Unity license file (`.ulf`)
- `UNITY_EMAIL` and `UNITY_PASSWORD`: your Unity account

A Personal license works. See [game-ci activation](https://game.ci/docs/github/activation). Each push to `main` then
publishes the APK to the `unity-latest` prerelease on GitHub, and every run attaches it as an artifact.
The label "build" on a pull request builds an APK of it. "Ready to merge" is the one check to require on `main`.
The version players see is set in `Assets/Ranksurge/Scripts/Core/GameVersion.cs`.

## Check the rules without Unity

```
dotnet test unity/ci/CoreTests/CoreTests.csproj
dotnet build unity/ci/GameCheck/GameCheck.csproj
```
