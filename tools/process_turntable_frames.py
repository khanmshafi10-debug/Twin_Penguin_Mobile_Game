import os
from PIL import Image

SKIN_IDS = [
    'character_classic',
    'character_scarf',
    'character_cool',
    'character_explorer',
    'character_king',
    'character_olaf',
]
NUM_FRAMES = 16
SKINS_DIR = os.path.abspath("assets/game/images/skins")
TARGET_SIZE = 512
CONTENT_SIZE = 440

print("--- Processing & Centering All 16 Turntable Frames ---")

for skin_id in SKIN_IDS:
    # 1. First pass: find the global maximum bounding box height and width across all 16 frames of this skin
    # to guarantee 100% consistent scale and zero 'jitter' between angles
    max_w = 0
    max_h = 0
    bboxes = []
    
    for i in range(NUM_FRAMES):
        raw_file = os.path.join(SKINS_DIR, f"{skin_id}_{i:02d}_raw.png")
        if not os.path.exists(raw_file):
            bboxes.append(None)
            continue
        with Image.open(raw_file) as im:
            bbox = im.getbbox()
            bboxes.append(bbox)
            if bbox:
                w = bbox[2] - bbox[0]
                h = bbox[3] - bbox[1]
                if w > max_w: max_w = w
                if h > max_h: max_h = h

    if max_h == 0 or max_w == 0:
        continue

    scale = CONTENT_SIZE / max(max_w, max_h)

    # 2. Second pass: resize and center each frame into 512x512 transparent canvas
    for i in range(NUM_FRAMES):
        raw_file = os.path.join(SKINS_DIR, f"{skin_id}_{i:02d}_raw.png")
        final_file = os.path.join(SKINS_DIR, f"{skin_id}_{i:02d}.png")
        if not os.path.exists(raw_file):
            continue
        
        im = Image.open(raw_file).convert('RGBA')
        bbox = bboxes[i]
        if bbox:
            cropped = im.crop(bbox)
            w, h = cropped.size
            new_w = int(round(w * scale))
            new_h = int(round(h * scale))
            resized = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)
            
            canvas = Image.new('RGBA', (TARGET_SIZE, TARGET_SIZE), (0, 0, 0, 0))
            paste_x = (TARGET_SIZE - new_w) // 2
            paste_y = (TARGET_SIZE - new_h) // 2
            canvas.paste(resized, (paste_x, paste_y), resized)
            canvas.save(final_file, 'PNG', optimize=True)
        
        os.remove(raw_file)
    print(f"[OK] Processed and centered all 16 frames for {skin_id}")

print("\n--- ALL TURNTABLE FRAMES READY ---")
