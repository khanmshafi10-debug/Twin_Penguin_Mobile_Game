# Twin Penguin Rush

A 3D endless runner for Android that you play with both thumbs. The left thumb steers the cyan penguin, the right thumb steers the orange one, and one crash ends the run for both.

**[Download the game](https://twin-penguin-rush.vercel.app)** (Android 7.0 or newer, free, no account needed)

![Main menu](docs/screenshots/home.jpg)

## Features

- **Two-thumb control:** swipe up to jump, down to slide, left or right to change lane, on each half of the screen
- **Three maps:** snowy Alpine, Jungle, and Split, with jungle on one half and snow on the other
- **Rivers and rope swings** between ordinary stretches of track
- **Online races** for two friends in a private room with a 5-letter code
- **Wardrobe** with six outfits, chosen separately for each penguin
- **Cloud stats** saved to Firebase under an anonymous guest ID
- **Adaptive quality** that lowers the resolution when a phone cannot keep up

| Alpine | Jungle |
|---|---|
| ![Alpine](docs/screenshots/alpine.jpg) | ![Jungle](docs/screenshots/jungle.jpg) |
| **River swim** | **Rope swing** |
| ![River](docs/screenshots/river.jpg) | ![Rope swing](docs/screenshots/rope.jpg) |
| **Wardrobe** | **Online race** |
| ![Wardrobe](docs/screenshots/wardrobe.jpg) | ![Online race](docs/screenshots/online.jpg) |

## How it works

Flutter draws the screens, reads touch input and handles storage and networking. A three.js engine runs in a WebView and draws the 3D world. The two sides exchange JSON messages through a bridge. Solo play works offline.

![System architecture](docs/diagrams/architecture.png)

## Run it

You need Flutter 3.47 or newer, the Android SDK, and a phone or emulator.

```bash
flutter pub get
flutter run --release
flutter test
flutter build apk --release --split-per-abi
```

`flutter test` runs 119 automated tests.

To run your own copy with cloud stats, create a Firebase project, turn on Anonymous sign-in and Firestore, publish `firebase/firestore.rules`, and put your project's values in `lib/services/firebase_config.dart`.

## Project layout

| Folder | Contents |
|---|---|
| `lib/` | Flutter app: screens, touch controls, game bridge, player cloud |
| `assets/game/` | 3D engine, models and textures |
| `server/` | Room relay for online races (Dart and Python versions) |
| `firebase/` | Firestore security rules |
| `tools/` | Engine patch script and Blender scripts |
| `test/` | Automated tests |
| `website/` | Download page |
| `docs/` | Report, proposal, slides, diagrams and screenshots |

`assets/game/assets/index-BqbgLG9U.js` is a built bundle. Change it through `tools/patch_engine.mjs`, not by hand.

## Documents

- [Project report](docs/Project_Report.pdf)
- [Project proposal](docs/Project_Proposal.pdf)
- [Presentation](docs/Presentation.pptx)

## Team

Muhammed Shafi, Muhammed Hassaan and Muhammed Usman

Mobile Computing project, submitted to Muhammed Rashaf Jamil. Department of Computer Science, Air University, Fall 2026.
