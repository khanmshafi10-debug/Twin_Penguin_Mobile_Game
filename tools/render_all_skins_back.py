import bpy
import os
import math
from mathutils import Vector, Euler

SKIN_MODELS = {
    'character_classic': 'Classic_Penguin_Master.glb',
    'character_scarf': 'Scarf_Penguin.glb',
    'character_cool': 'Cool_Penguin.glb',
    'character_explorer': 'Explorer_Penguin.glb',
    'character_king': 'King_Penguin.glb',
    'character_olaf': 'Prop_Snowman.glb',
}

PROPS_DIR = os.path.abspath("assets/game/models/props")
OUTPUT_DIR = os.path.abspath("assets/game/images/skins")

print(f"--- Starting Studio 3D Back View Batch Render with Blender {bpy.app.version_string} ---")

for skin_id, glb_name in SKIN_MODELS.items():
    glb_path = os.path.join(PROPS_DIR, glb_name)
    if not os.path.exists(glb_path):
        continue

    print(f"\n>>> Setting up Back View: {skin_id} ({glb_name})...")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene

    if hasattr(bpy.types, 'RenderSettings') and 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]:
        scene.render.engine = 'BLENDER_EEVEE_NEXT'
    else:
        scene.render.engine = 'BLENDER_EEVEE'

    scene.render.resolution_x = 512
    scene.render.resolution_y = 512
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

    # Camera at +Y (behind the penguin looking forward at its back)
    cam_data = bpy.data.cameras.new(f"Cam_{skin_id}_Back")
    cam_data.lens = 65
    cam_obj = bpy.data.objects.new(f"Cam_{skin_id}_Back", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    target = Vector((center_x, center_y, center_z))
    dist = span * 2.22
    cam_pos = Vector((center_x, center_y + dist, center_z + span * 0.12))
    cam_obj.location = cam_pos

    direction = target - cam_pos
    rot_quat = direction.to_track_quat('-Z', 'Y')
    cam_obj.rotation_euler = rot_quat.to_euler()

    # Studio Lighting for Back View
    key_light = bpy.data.lights.new(name="KeyLight", type='SUN')
    key_light.energy = 4.5
    key_light.color = (1.0, 0.96, 0.92)
    key_obj = bpy.data.objects.new(name="KeyLight", object_data=key_light)
    key_obj.rotation_euler = Euler((math.radians(45), math.radians(-20), math.radians(-150)), 'XYZ')
    scene.collection.objects.link(key_obj)

    fill_light = bpy.data.lights.new(name="FillLight", type='SUN')
    fill_light.energy = 2.4
    fill_light.color = (0.75, 0.88, 1.0)
    fill_obj = bpy.data.objects.new(name="FillLight", object_data=fill_light)
    fill_obj.rotation_euler = Euler((math.radians(35), math.radians(35), math.radians(130)), 'XYZ')
    scene.collection.objects.link(fill_obj)

    rim_light = bpy.data.lights.new(name="RimLight", type='SUN')
    rim_light.energy = 3.6
    rim_light.color = (0.92, 0.96, 1.0)
    rim_obj = bpy.data.objects.new(name="RimLight", object_data=rim_light)
    rim_obj.rotation_euler = Euler((math.radians(-55), math.radians(5), math.radians(-5)), 'XYZ')
    scene.collection.objects.link(rim_obj)

    bounce_light = bpy.data.lights.new(name="BounceLight", type='SUN')
    bounce_light.energy = 1.0
    bounce_light.color = (0.85, 0.92, 1.0)
    bounce_obj = bpy.data.objects.new(name="BounceLight", object_data=bounce_light)
    bounce_obj.rotation_euler = Euler((math.radians(85), 0, 0), 'XYZ')
    scene.collection.objects.link(bounce_obj)

    raw_out_file = os.path.join(OUTPUT_DIR, f"{skin_id}_back_raw.png")
    scene.render.filepath = raw_out_file
    bpy.ops.render.render(write_still=True)
    print(f"    Raw back render: {raw_out_file}")

print("\n--- ALL BACK VIEWS RENDERED ---")
