import os
from PIL import Image

skins = ['character_classic', 'character_scarf', 'character_cool', 'character_explorer', 'character_king', 'character_olaf']
target_size = 512
content_size = 440  # 86% of canvas, leaving 36px border for soft lighting/glow

for name in skins:
    path = os.path.join('assets/game/images/skins', f'{name}.png')
    im = Image.open(path).convert('RGBA')
    bbox = im.getbbox()
    if not bbox:
        continue
    
    # Crop to tight non-empty bounds
    cropped = im.crop(bbox)
    w, h = cropped.size
    
    # Calculate scale to fit within content_size x content_size while preserving aspect ratio
    scale = content_size / max(w, h)
    new_w = int(round(w * scale))
    new_h = int(round(h * scale))
    
    # Resize with high quality Lanczos resampling
    resized = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)
    
    # Create new 512x512 transparent canvas and paste centered
    canvas = Image.new('RGBA', (target_size, target_size), (0, 0, 0, 0))
    paste_x = (target_size - new_w) // 2
    paste_y = (target_size - new_h) // 2
    canvas.paste(resized, (paste_x, paste_y), resized)
    
    # Save back
    canvas.save(path, 'PNG', optimize=True)
    print(f"Centered and framed {name}: original bbox {bbox} -> resized ({new_w}x{new_h}) centered in 512x512")

print("All skin previews successfully centered and scaled!")
