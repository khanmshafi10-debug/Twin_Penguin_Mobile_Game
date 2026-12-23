# Twin Penguin Rush HD: design notes

Remake of Twin Penguin Rush in Unity 6 (URP). Same theme as the original. Penguins only, no human characters.

- **Heroes:** two penguins run side by side. Left = cyan, right = orange. Left thumb steers left, right thumb steers right. One crash ends the run (a shield can save it).
- **Outfits kept from the original:** Classic, Cozy Scarf, Cool Shades, Arctic Explorer, Glacier Monarch, Aurora Glow.
- **Maps kept:** Alpine (snow), Jungle, Split (jungle left, snow right). 1 km course, river swim, rope swing.
- **New RPG layer:** XP and levels, gear with stats, skills, quests, daily reward, chests, boss chase.
- **Look:** realistic light, PBR textures, feathers with fur shells, real physics on scarves, snow and debris. Not cartoon.
- **Devices:** 3 quality tiers (Low, Medium, High) picked automatically, then adaptive resolution.

Art source: `art/blender/*.py` (all models are scripted). Textures: Poly Haven CC0.
