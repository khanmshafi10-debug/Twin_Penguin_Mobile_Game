import bpy
import os
import math
from mathutils import Vector, Euler

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

if hasattr(bpy.types, 'RenderSettings') and 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]:
    scene.render.engine = 'BLENDER_EEVEE_NEXT'
else:
    scene.render.engine = 'BLENDER_EEVEE'

scene.render.resolution_x = 384
scene.render.resolution_y = 384
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'

glb_path = os.path.abspath("assets/game/models/props/Classic_Penguin_Master.glb")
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

min_x = min(v.x for v in all_coords)
max_x = max(v.x for v in all_coords)
min_y = min(v.y for v in all_coords)
max_y = max(v.y for v in all_coords)
min_z = min(v.z for v in all_coords)
max_z = max(v.z for v in all_coords)

center_x = (min_x + max_x) / 2.0
center_y = (min_y + max_y) / 2.0
center_z = (min_z + max_z) / 2.0
height = max_z - min_z
span = max(height, max_x - min_x)

# Setup Camera (Fixed in front at -Y)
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

# Fixed Studio 3-Point Lights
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

# Create an empty parent at center to rotate the whole character
empty_root = bpy.data.objects.new("Turntable_Root", None)
empty_root.location = target
scene.collection.objects.link(empty_root)

# Parent all imported root objects to empty_root
root_objs = [o for o in scene.objects if o.parent is None and o not in (cam_obj, key_obj, fill_obj, rim_obj, bounce_obj, empty_root)]
for o in root_objs:
    o.parent = empty_root

test_dir = os.path.abspath("tools/turntable_test_fixed_light")
os.makedirs(test_dir, exist_ok=True)

# Test 4 key angles: 0 deg (Front), 90 deg (Side Profile), 180 deg (Back), 270 deg (Other Side)
angles = [0, 90, 180, 270]
for deg in angles:
    # Rotate around Z
    empty_root.rotation_euler = Euler((0, 0, math.radians(-deg)), 'XYZ')
    bpy.context.view_layer.update()
    out_file = os.path.join(test_dir, f"angle_{deg:03d}.png")
    scene.render.filepath = out_file
    bpy.ops.render.render(write_still=True)
    print(f"Rendered angle {deg}° -> {out_file}")

print("Fixed lighting angle test complete!")
