"""Packs textures for mobile: _a = colour + smoothness (or cut-out alpha), _n = normal. 1K each."""
import os, glob, shutil, numpy as np
from PIL import Image
from concurrent.futures import ThreadPoolExecutor
A = os.path.dirname(os.path.abspath(__file__)) + '/../'; O = A + '../game/Assets/Art/Tex/'
def save(name, d, n, s, al=None, size=1024, ao=None):
    if os.path.exists(O + name + '_a.png') and os.path.exists(O + name + '_n.jpg'): return
    d = Image.open(d).convert('RGB').resize((size,) * 2, Image.LANCZOS); a = np.asarray(d, np.float32)
    r = np.asarray(Image.open(s).convert('RGB').resize((size,) * 2, Image.LANCZOS), np.float32) if s else None
    if r is not None and ao: a = a * (.55 + .45 * r[..., :1] / 255)
    if al: x = np.asarray(Image.open(al).convert('L').resize((size,) * 2, Image.LANCZOS), np.float32)
    elif r is not None: x = 255 - r[..., 1]
    else: x = np.full((size, size), 40, np.float32)
    Image.fromarray(np.dstack([a, x]).clip(0, 255).astype(np.uint8), 'RGBA').save(O + name + '_a.png', compress_level=2)
    if n: Image.open(n).convert('RGB').resize((size,) * 2, Image.LANCZOS).save(O + name + '_n.jpg', quality=93)
T = {'SnowT': 'snow_02', 'RockT': 'rock_face_03', 'CliffT': 'cliff_side', 'MudT': 'brown_mud_leaves_01', 'ForestT': 'forrest_ground_01', 'GrassT': 'leafy_grass', 'MossRockT': 'mossy_rock', 'LeavesT': 'forest_leaves_03', 'CobbleT': 'mossy_cobblestone', 'TrailT': 'rocky_trail', 'GravelT': 'rocks_ground_02', 'PineBark': 'pine_bark', 'JBark': 'bark_brown_02', 'Planks': 'weathered_planks', 'OldPlanks': 'old_planks_02', 'WoodDark': 'rough_wood', 'Stone': 'medieval_blocks_05', 'MossStone': 'castle_wall_slates', 'Metal': 'rusty_metal_02', 'Cloth': 'hessian_230', 'PeakT': 'aerial_rocks_02'}
S = {'RockMossA': 'rock_moss_set_01', 'RockMossB': 'rock_moss_set_02', 'BoulderM': 'boulder_01', 'DeadTrunk': 'dead_tree_trunk_02', 'StumpM': 'tree_stump_01', 'ChestM': 'treasure_chest', 'CrateM': 'wooden_crate_01', 'LanternM': 'wooden_lantern_01', 'RootsM': 'root_cluster_01', 'Fern': 'fern_02', 'Sorrel': 'shrub_sorrel_01'}
J = [(k, A + f'textures/{v}_diff.jpg', A + f'textures/{v}_nor.jpg', A + f'textures/{v}_arm.jpg', None, 1024, True) for k, v in T.items()]
for k, v in S.items():
    f = glob.glob(A + f'models/{v}/textures/*'); g = lambda *w: next((x for x in f if any(q in os.path.basename(x).lower() for q in w)), None); al = g('alpha', 'opacity') if k in ('Fern', 'Sorrel') else None; d = g('_diff')
    if k in ('Fern', 'Sorrel') and not al and d and Image.open(d).mode == 'RGBA': al = d
    print(k, os.path.basename(d or '-'), os.path.basename(g('_nor') or '-'), os.path.basename(g('_arm', '_rough') or '-'), os.path.basename(al or '-')); J.append((k, d, g('_nor'), g('_arm', '_rough'), al, 1024, '_arm' in (g('_arm') or '')))
with ThreadPoolExecutor(6) as ex: list(ex.map(lambda j: save(*j), J))
for k, n in (('pine', 'PineLeaf'), ('leaf', 'JungleLeaf'), ('palm', 'Palm')): shutil.copy(A + f'export/world/{k}.png', O + n + '_a.png')
P = A + 'export/penguin/'; M = A + '../game/Assets/Art/Models/'
for f in ('penguin_col.png', 'penguin_nor.png', 'penguin_mask.png', 'gear_col.png', 'gear_nor.png', 'gear_mask.png'): shutil.copy(P + f, O + f)
shutil.copy(P + 'penguin.fbx', M); shutil.copy(A + 'export/world/kit.fbx', M)
for a, b in (('kloofendal_48d_partly_cloudy_puresky_4k', 'SkyDay'), ('belfast_sunset_puresky_4k', 'SkySunset')): shutil.copy(A + f'textures/{a}.hdr', A + f'../game/Assets/Art/Sky/{b}.hdr')
print(len(os.listdir(O)), 'files', round(sum(os.path.getsize(O + f) for f in os.listdir(O)) / 1e6), 'MB')
# grade a few sets for this game: clean bright snow, cool grey cliffs
def grade(name, f):
    p = O + name + '_a.png'; im = np.asarray(Image.open(A + f'textures/{T[name]}_diff.jpg').convert('RGB').resize((1024, 1024), Image.LANCZOS), np.float32) / 255; r = np.asarray(Image.open(A + f'textures/{T[name]}_arm.jpg').convert('RGB').resize((1024, 1024), Image.LANCZOS), np.float32) / 255
    Image.fromarray((np.dstack([f(im, r), 1 - r[..., 1]]).clip(0, 1) * 255).astype(np.uint8), 'RGBA').save(p, compress_level=2)
def snow(c, r):
    l = c.mean(-1); l = (l - l.mean()) / (l.std() + 1e-6); l = np.clip(l, -1.3, 2.2); return np.dstack([.875 + .030 * l, .905 + .026 * l, .945 + .020 * l]) * (.80 + .20 * r[..., :1])
def cliff(c, r):
    l = c.mean(-1, keepdims=True); g = l + (c - l) * .22; return g * np.array([.98, 1.0, 1.05]) * (.6 + .4 * r[..., :1])
grade('SnowT', snow); grade('CliffT', cliff); print('graded')
