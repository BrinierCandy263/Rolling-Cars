# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Rolling Cars is a 2D top-down racing game: two players on one screen, one player against AI, or 2-8 players online. Unity 6000.7.1f1, URP with the 2D renderer, legacy Input Manager, uGUI with legacy `Text`, Mirror 96 for networking.

## Commands

There is no linter and there are no project tests (the Test Framework package is installed, but only third-party code has tests).

Check that the scripts compile (exit code 0, otherwise look for `error CS` in the log):

```
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath . -logFile /tmp/rc.log
```

This fails while the Editor has the project open. In that case run it on a copy of `Assets`, `Packages`, `ProjectSettings` and `Library` (`Library/Bee` can be skipped), and copy the finished files back.

Builds: the Editor menu **Rolling Cars > Build small Mac game / Build small Windows game** (`Assets/Editor/SmallBuild.cs`). `SmallBuild.BuildMac(path)` and `BuildWindows(folder)` take an argument, so `-executeMethod` needs a small parameterless wrapper. Prefer these to the Build Profiles window: they compress the data (about 80 MB instead of 400), strip code, skip the `Level_Test*` scenes and force x64 on Windows, which Unity would otherwise build for ARM on an Apple silicon Mac.

To test online play on one machine, run several instances and use **Same network** with the address `localhost` (KCP, port 7777). On macOS, `open -n Game.app` starts another instance.

## Scenes

- `Level1`/`Level2` are Track 1 (city) by day and night, `Level3`/`Level4` are Track 2 (circuit) by day and night. Each has a separate `LevelN_Multiplayer` scene, so a change to a track usually has to be made in four scenes. Scenery is shared through `Assets/Prefabs/Scenery/CityScenery` and `CircuitScenery`.
- Scenes are loaded by name: `MenuManager.SwitchToScene(MenuName)` offline, and `$"Level{n}_Multiplayer"` in `CustomNetworkManager` online.
- `PauseMenu` and `WinMessage` are not scenes. `MenuManager` instantiates them from `Assets/Prefabs/Resources`.

Menu choices reach the race through static state: `GameMode` (single player, opponents, difficulty), `ChooseCarMenu1/2.ChoosedCar` and `TextManager` (laps, time, winner). Code also finds objects by tag: `Car1`, `Car2`, `SpawnPoint`, `SparkPool`, `DividerLine`.

## Race logic

Laps are not counted at the finish line. `RacePath` holds the route of a track as evenly spaced points, and one `RaceProgress` per car follows how far it got along the route. This is what makes shortcuts not count, and it drives off-route and wrong-way detection, the forced return to the road, places and turn directions. `FinishLineTrigger` only counts laps in scenes without a `RacePath`.

Three race controllers use this logic:

- `SinglePlayerRace`, started by `CarSpawner`, spawns the grid with `AiDriver` opponents.
- `TwoPlayerRace` runs on the same prefab (`CityRace`/`CircuitRace`) and is active when `GameMode.IsSinglePlayer` is false.
- `OnlineRace` is on `OnlineCityRace`/`OnlineCircuitRace`. These prefabs have their own copy of the `RacePath` points, so a route change must be made in both.

`CarInputHandler` and `CarInputHandler2` inherit from `TopDownCarController`. `AiDriver` only sets steering and throttle, so AI cars obey the same physics.

## Online play

Most car components exist twice: the offline `X` and a Mirror `X_Multiplayer` in `Assets/Scripts/Multiplayer/Gameplay`. Driving changes have to be made in both. `CarWheels` and `NitroBar` (through `INitro`) serve both.

- **Connection:** `CustomNetworkManager` switches between two transports at runtime, FizzySteamworks (Steam) and KCP (local network, with Mirror's discovery). It survives scene changes, and its `Awake` destroys the copy that comes with a reloaded menu scene. `offlineScene`/`onlineScene` are empty on purpose: it loads the menu itself and shows the reason through `Notice`.
- **Joining:** `OnlineAuthenticator` refuses players with a different `Application.version` or while a race is running. Builds with incompatible network code are only told apart if the version is raised.
- **Lobby:** there are no lobby player objects. The host sends the player list in `LobbyStateMessage`, and cars are spawned in `OnServerReady` once a client has loaded the track.
- **Authority:** each client simulates its own car (`NetworkRigidbodyReliable2D`, client to server), and remote cars are kinematic. The host alone decides the start time, laps, places and results, through SyncVars on `OnlineRace` and `OnlineRacer`. Effects run locally for the owner and reach others through SyncVars or RPCs.
- **No pausing:** `OnlineRaceMenu` must not touch `Time.timeScale`, unlike the offline `PauseMenu`.
- New online car prefabs go into `carPrefabs` and Mirror's spawnable prefabs on the NetworkManager in `MultiplayerMainMenu`. Check that `_assetId` in the prefab file is not 0, or the car will not spawn in builds.

## Steam

The game uses Valve's shared test app id 480. It is set in `steam_appid.txt` (the Editor, and copied next to Windows builds by `SmallBuild`) and in `SteamManager` (Mac builds). Replace all of them when the game gets its own id. `Assets/link.xml` keeps the Steam assemblies from being stripped.

## Conventions

- Third-party code is in `Assets/ETC` (Mirror, Steamworks.NET, ParrelSync). Game code is in `Assets/Scripts`, without assembly definitions.
- `UnityEditor` must not be used in `Assets/Scripts` outside `#if UNITY_EDITOR`: it compiles in the Editor but breaks builds.
- Classes start with a `/// <summary>` in the form `Name script // what it does`. Private fields are `_camelCase`, and button handlers are named `Handle...Button` or `Handle...OnClickEvent` and wired in the scene.
