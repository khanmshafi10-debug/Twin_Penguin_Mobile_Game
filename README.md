# Twin Penguin Rush

A 3D endless runner for Android, with a small open world to explore and friends to play with online. Run with one penguin, or with two at once: the left thumb steers the cyan penguin, the right thumb steers the orange one, and one crash ends the run for both.

**[Download the game](https://twin-penguin-rush.vercel.app)** (free, no account needed)

![Main menu](docs/screenshots/main-menu.jpg)

This repository holds both versions of the game:

| Version | Made with | Android | Source |
|---|---|---|---|
| **HD 2.3** | Unity 6, URP, C#, Blender | 8.0 or newer | [`hd/`](hd) |
| **1.2.2**, the first version | Flutter and three.js | 7.0 or newer | the other folders |

## Features of HD 2.3

- **Friends online (new):** a private room for up to 4 players with a 5-letter code. Race each other, walk on Penguin Island together, and stay in the room for the next round
- **Voice chat (new):** in the room, in the race and on the island, everybody at the same time. The microphone is off until you touch the button, and you can mute any friend. Voice goes live through the room server and is not stored
- **Penguin Island:** a small open world with snow on one side and jungle on the other. Walk, jump, swim, belly slide and fly a glider. There are 9 places, 6 jobs from other penguins, 11 chests, 20 golden fish and a map
- **One penguin or two:** play a single penguin with one thumb, or both penguins with two
- **Simple control:** swipe up to jump, down to slide, left or right to change lane
- **Three maps:** snowy Alpine, Jungle, and Split, with jungle on the left and snow on the right
- **A planned course of 3 km** with villages, forests, cliffs, rope swings, a canyon, rivers, a lake, two caves, two glider flights, big ramps and avalanches
- **Day, sunset and night,** with checkpoints, laps, rings to fly through and five golden fish to find in every lap
- **Progress:** 60 levels, a 60-stage Journey, six gear items, quests, chests and a daily gift
- **Six outfits,** chosen separately for each penguin
- **Three quality levels,** picked from the phone's chip and memory and adjusted while you play
- **Loading screens (new in 2.3.1)** rendered in Blender from the game's own penguins, houses and island (`hd/art/key`)
- **Works offline.** Only playing with friends needs internet

| Friends on the island | Race for 2 to 4 |
|---|---|
| ![Friends on Penguin Island](docs/screenshots/friends-island.jpg) | ![Race with friends](docs/screenshots/friends-race.jpg) |
| **Penguin Island** | **Penguin Village** |
| ![Penguin Island from the hilltop](docs/screenshots/penguin-island.jpg) | ![Penguin Village](docs/screenshots/island-village.jpg) |
| **Old ruins** | **Island map** |
| ![Old ruins](docs/screenshots/island-ruins.jpg) | ![Island map](docs/screenshots/island-map.jpg) |
| **Alpine** | **Jungle** |
| ![Alpine map](docs/screenshots/alpine-map.jpg) | ![Jungle map](docs/screenshots/jungle-map.jpg) |
| **Split** | **River** |
| ![Split map](docs/screenshots/split-map.jpg) | ![River](docs/screenshots/river.jpg) |
| **Glider jump** | **Glow caves** |
| ![Glider jump](docs/screenshots/glider.jpg) | ![Glow caves](docs/screenshots/glow-cave.jpg) |
| **Avalanche** | **Rope swing** |
| ![Avalanche](docs/screenshots/avalanche.jpg) | ![Rope swing](docs/screenshots/rope-swing.jpg) |
| **Start screen** | **On the way to the island** |
| ![Start screen](docs/screenshots/loading.jpg) | ![Loading screen of Penguin Island](docs/screenshots/loading-island.jpg) |
| **Journey** | **Room and voice chat** |
| ![Journey](docs/screenshots/journey.jpg) | ![Room with voice chat](docs/screenshots/friends-room.jpg) |

## How it works

The whole HD game is one Unity app. Three small services stand outside it: the download page, the room server for friends and voice, and Firebase for the player totals.

![System architecture](docs/diagrams/architecture.png)

## Run the HD version

1. Install Unity **6000.6.9f1** with Android Build Support.
2. In Unity Hub, add the folder `hd/game` and open it. The first import takes a while.
3. Open `Assets/Scenes/Main.unity` and press Play.

To build the APK from the command line:

```bash
Unity -batchmode -quit -projectPath hd/game -buildTarget Android -executeMethod Build.Android
```

The file is written to `hd/dist/TwinPenguinRush.apk`. For a Google Play build, add `-aab` and use your own upload key.

## Signing

Android installs an update only when it is signed with the same key as the copy on the phone. Otherwise it says "package conflicts with an existing package". Every public release is therefore signed with one permanent key, which the project owner keeps outside this repository.

- **HD:** pass its settings file with `-key path/to/key.properties`, or set `TWIN_PENGUIN_KEY` to that path.
- **1.2.2:** put `key.properties` in `android/`. Git ignores it.
- **Without the key** a build still works. It gets its own app ID (`.hd` or `.dev` at the end) and installs next to the real game. Do not share such a build as a release.
- For every release, raise `bundleVersion` and `bundleVersionCode` in `hd/game/Assets/Editor/Build.cs`.

## Run version 1.2.2

You need Flutter 3.47 or newer, the Android SDK, and a phone or emulator.

```bash
flutter pub get
flutter run --release
flutter test
```

`flutter test` runs 119 automated tests. `assets/game/assets/index-BqbgLG9U.js` is a built bundle. Change it through `tools/patch_engine.mjs`, not by hand.

## Use your own Firebase project

Create a Firebase project, turn on Anonymous sign-in and Firestore, and publish `firebase/firestore.rules`. Then put your project's values in `hd/game/Assets/Scripts/Cloud.cs` for HD, or `lib/services/firebase_config.dart` for 1.2.2.

## Project layout

| Folder | Contents |
|---|---|
| `hd/game/` | Unity project: scripts, shaders, models, textures, sounds |
| `hd/art/` | Python scripts that made the models in Blender and the sounds |
| `lib/`, `assets/`, `test/`, `tools/` | Version 1.2.2: Flutter app, three.js engine, tests and scripts |
| `server/` | Room server for races, the island and voice, used by both versions. `test_app.py` tests it |
| `firebase/` | Firestore security rules |
| `website/` | Download page |
| `docs/` | Report, proposal, slides, diagrams and screenshots |

The Blender scripts read raw scans from Poly Haven that are too large to keep here. You do not need them to open or build the game, because the finished models and textures are in `hd/game/Assets/Art`.

## Documents

- [Project report](docs/Project_Report.pdf)
- [Project proposal](docs/Project_Proposal.pdf)
- [Presentation](docs/Presentation.pdf) ([PowerPoint](docs/Presentation.pptx))
- [Documents of version 1.2.2](docs/v1.2.2)

## Known limits

- The final HD build has not been measured on a real phone yet. An earlier test build reached 49 frames per second on a Realme C63.
- In our robot test, the last 48 runs finished without a fall. The robot also finished all island jobs and opened all chests.
- The 32-bit APK is built from the same code but has not been run on a 32-bit phone yet.
- The free room server sleeps after a quiet period, so the first room can take up to a minute to open.

## Credits

Textures and scans come from [Poly Haven](https://polyhaven.com) (CC0). The fonts are Roboto and Material Icons (Apache 2.0, see [`hd/licenses`](hd/licenses)).

## Team

Muhammed Shafi, Muhammed Hassaan and Muhammed Usman

Mobile Computing project, submitted to Muhammed Rashaf Jamil. Department of Computer Science, Air University, Fall 2026.
