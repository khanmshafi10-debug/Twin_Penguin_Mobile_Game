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
