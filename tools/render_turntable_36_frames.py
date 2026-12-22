import bpy
import os
import math
import time
from mathutils import Vector, Euler

# 36 frames per 360 degree turntable (every 10 degrees)
NUM_FRAMES = 36

SKIN_MODELS = {
    'character_classic': 'Classic_Penguin_Master.glb',
    'character_scarf': 'Scarf_Penguin.glb',
    'character_cool': 'Cool_Penguin.glb',
    'character_explorer': 'Explorer_Penguin.glb',
    'character_king': 'King_Penguin.glb',
    'character_aurora': 'Aurora_Penguin.glb',
}

PROPS_DIR = os.path.abspath("assets/game/models/props")
OUTPUT_DIR = os.path.abspath("assets/game/images/skins")
os.makedirs(OUTPUT_DIR, exist_ok=True)

print(f"--- Starting 36-Frame High-Resolution Turntable Render ({len(SKIN_MODELS)} skins x {NUM_FRAMES} frames) ---")
total_start = time.time()

for skin_id, glb_name in SKIN_MODELS.items():
    glb_path = os.path.join(PROPS_DIR, glb_name)
    if not os.path.exists(glb_path):
        print(f"[ERROR] GLB not found: {glb_path}")
        continue

    skin_start = time.time()
    print(f"\n>>> Setting up turntable: {skin_id} ({glb_name})...")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene

    if hasattr(bpy.types, 'RenderSettings') and 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]:
        scene.render.engine = 'BLENDER_EEVEE_NEXT'
    else:
        scene.render.engine = 'BLENDER_EEVEE'

    scene.render.resolution_x = 440
    scene.render.resolution_y = 440
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'

    bpy.ops.import_scene.gltf(filepath=glb_path)
    bpy.context.view_layer.update()

    mesh_objs = [o for o in scene.objects if o.type == 'MESH']
    for obj in mesh_objs:
        if obj.data:
            for poly in obj.data.polygons:
                poly.use_smooth = True

    all_coords = []
    for obj in mesh_objs:
        mat = obj.matrix_world
        for b in obj.bound_box:
            world_b = mat @ Vector(b)
            all_coords.append(world_b)

    if all_coords:
        min_x = min(v.x for v in all_coords)
        max_x = max(v.x for v in all_coords)
        min_y = min(v.y for v in all_coords)
        max_y = max(v.y for v in all_coords)
        min_z = min(v.z for v in all_coords)
        max_z = max(v.z for v in all_coords)
    else:
        min_x, max_x = -0.5, 0.5
        min_y, max_y = -0.5, 0.5
        min_z, max_z = 0.0, 1.5

    center_x = (min_x + max_x) / 2.0
    center_y = (min_y + max_y) / 2.0
    center_z = (min_z + max_z) / 2.0
    height = max_z - min_z
    width = max_x - min_x
    span = max(height, width)

    # Setup Camera in front at -Y
    cam_data = bpy.data.cameras.new("Cam_Turntable")
    cam_data.lens = 65
    cam_obj = bpy.data.objects.new("Cam_Turntable", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    target = Vector((center_x, center_y, center_z))
    dist = span * 2.22
    cam_pos = Vector((center_x, center_y - dist, center_z + span * 0.12))
    cam_obj.location = cam_pos

    direction = target - cam_pos
    rot_quat = direction.to_track_quat('-Z', 'Y')
    cam_obj.rotation_euler = rot_quat.to_euler()

    # Fixed Studio 3-Point Lighting
    key_light = bpy.data.lights.new(name="KeyLight", type='SUN')
    key_light.energy = 4.5
    key_light.color = (1.0, 0.96, 0.92)
    key_obj = bpy.data.objects.new(name="KeyLight", object_data=key_light)
    key_obj.rotation_euler = Euler((math.radians(45), math.radians(-20), math.radians(30)), 'XYZ')
    scene.collection.objects.link(key_obj)

    fill_light = bpy.data.lights.new(name="FillLight", type='SUN')
    fill_light.energy = 2.4
    fill_light.color = (0.75, 0.88, 1.0)
    fill_obj = bpy.data.objects.new(name="FillLight", object_data=fill_light)
    fill_obj.rotation_euler = Euler((math.radians(35), math.radians(35), math.radians(-50)), 'XYZ')
    scene.collection.objects.link(fill_obj)

    rim_light = bpy.data.lights.new(name="RimLight", type='SUN')
    rim_light.energy = 3.6
    rim_light.color = (0.92, 0.96, 1.0)
    rim_obj = bpy.data.objects.new(name="RimLight", object_data=rim_light)
    rim_obj.rotation_euler = Euler((math.radians(-55), math.radians(5), math.radians(175)), 'XYZ')
    scene.collection.objects.link(rim_obj)

    bounce_light = bpy.data.lights.new(name="BounceLight", type='SUN')
    bounce_light.energy = 1.0
    bounce_light.color = (0.85, 0.92, 1.0)
    bounce_obj = bpy.data.objects.new(name="BounceLight", object_data=bounce_light)
    bounce_obj.rotation_euler = Euler((math.radians(85), 0, 0), 'XYZ')
    scene.collection.objects.link(bounce_obj)

    # Empty parent for turntable rotation around Z
    empty_root = bpy.data.objects.new("Turntable_Root", None)
    empty_root.location = target
    scene.collection.objects.link(empty_root)

    root_objs = [o for o in scene.objects if o.parent is None and o not in (cam_obj, key_obj, fill_obj, rim_obj, bounce_obj, empty_root)]
    for o in root_objs:
        o.parent = empty_root

    # Render 36 angles around Z
    for i in range(NUM_FRAMES):
        deg = i * (360.0 / NUM_FRAMES)
        empty_root.rotation_euler = Euler((0, 0, math.radians(-deg)), 'XYZ')
        bpy.context.view_layer.update()
        
        out_file = os.path.join(OUTPUT_DIR, f"{skin_id}_{i:02d}_raw36.png")
        scene.render.filepath = out_file
        bpy.ops.render.render(write_still=True)

    print(f"    [OK] Rendered 36 frames for {skin_id} in {time.time() - skin_start:.2f}s")

print(f"\n--- ALL 36-FRAME TURNTABLE RAW RENDERS FINISHED IN {time.time() - total_start:.2f}s ---")
