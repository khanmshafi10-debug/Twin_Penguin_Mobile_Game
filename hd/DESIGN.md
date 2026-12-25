# Twin Penguin Rush HD: design notes

Remake of Twin Penguin Rush in Unity 6 (URP). Same theme as the original. Penguins only, no human characters.

- **Heroes:** one penguin alone, or two penguins side by side. Left = cyan, right = orange. Left thumb steers left, right thumb steers right. One crash ends the run (a shield can save it).
- **Outfits kept from the original:** Classic, Cozy Scarf, Cool Shades, Arctic Explorer, Glacier Monarch, Aurora Glow.
- **Maps kept:** Alpine (snow), Jungle, Split (jungle left, snow right). 3 km course (60 pieces of 50 m), river swim, rope swing, lake, two caves, two glider flights, ramps. With one penguin the Split map changes from jungle to snow inside the caves.
- **Penguin Island (2.2):** open world, about 270 m wide, no game over. 9 places, 6 jobs, 11 chests, 20 golden fish, three arches that start the runs, day turns into evening and night. Coins, XP and outfits are shared with the runs.
- **New RPG layer:** XP and levels, gear with stats, skills, quests, daily reward, chests, boss chase.
- **Look:** realistic light, PBR textures, feathers with fur shells, real physics on scarves, snow and debris. Not cartoon.
- **Devices:** 3 quality tiers (Low, Medium, High) picked automatically, then adaptive resolution.

Art source: `art/blender/*.py` (all models are scripted). `kit.py`, `kit2.py` and `kit3.py` (island) make the props, then `far.py` makes the clean simple copies that are seen from far away and on Low. Textures: Poly Haven CC0.

Course pieces are made on other processor cores. A piece that comes back late or damaged is made again on the main core (the `made again` count in the test log should stay 0), and memory clean-up waits until the pieces are ready. Test: `-test pieces -max 9 -runs 4`.

Island code: `Land.cs` (heights, places, what is solid), `Island.cs` (what you see), `Walker.cs` (walking and camera), `Isle.cs` (jobs, chests, saving), `UiIsland.cs` (buttons and map), `Editor/IslandMaker.cs` (writes `Resources/Island.bytes`; run it again after moving anything in `Land.cs`). Tests: `-test islebot` walks the whole island by itself, `-test islecam` checks that the camera never loses the penguin.

**Friends online (2.3):** a private room for up to 4 players with a 5-letter code. The room stays open between races and island walks. When the player who made it leaves, the next one takes over. The server is `server/app.py` in the repository; it only passes things on and stores nothing. `Net.cs` (connection, room, positions), `Friends.cs` (friends on the track and on the island), `UiFriends.cs` (screens).

**Voice (2.3):** `Voice.cs` (microphone and permission), `VoiceMic.java` (Android microphone in call mode), `VoiceCodec.cs` (own small codec, about 19 kbit/s), `VoiceWork.cs` (echo remover, noise cleaner, smooth playing on a shaky line). Everybody can talk at the same time. All voice work runs beside the game on another core.

**Camera on the island:** besides the solid things there are "skins" in `Land.cs`: shapes only the camera goes around (roofs, banners, tents, rocks, chests). Ferns shrink when the camera comes into them (`TPAside` in `TP.hlsl`).

More tests: `-test host` and `-test join` (friends, see `NetTest.cs`), `-test islenear` draws what is less than a metre in front of the camera from every spot of the island, `-test isletour -leg walk` prints how calm the camera is. Run `-test isletouch` alone: it needs the window focus.

**Loading screens (2.3.1):** `UiCover.cs` shows one full picture, a thin line that follows the real work, then a soft change into the game (first the world, then the buttons). No fake bar: at the start the line follows the pieces of the course (`World.Part`), on the way to the island the pieces of the island (`Game.MakeIsle`, 12 ms of work per frame, so nothing stands still). The start picture is also the one Android shows from the tap on the icon, cropped the same way, so there is no jump. The pictures are made from the game's own penguins, houses, trees and the real island: `art/key/make.sh` renders them again (Blender, about 4 minutes); the name of the game is drawn by `art/key/word.py`, no font. Keep important things between 17% and 83% of the width (4:3 screens show only that) and away from the top and bottom 8% (21:9 screens). Test: `tools/cover.sh folder width height` (`-test cover`), on the phone `tools/film.sh`.
