import bpy
import os
import math
import time
from mathutils import Vector, Euler

start_time = time.time()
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
# True visual center of the penguin body is Z ~ 0.45
center_z = (min_z + max_z) / 2.0
height = max_z - min_z
span = max(height, max_x - min_x)

# Setup Camera
cam_data = bpy.data.cameras.new("Cam_Turntable")
cam_data.lens = 65
cam_obj = bpy.data.objects.new("Cam_Turntable", cam_data)
scene.collection.objects.link(cam_obj)
scene.camera = cam_obj

target = Vector((center_x, center_y, center_z))
dist = span * 2.22

# Studio Lighting setup on an empty parent rig or fixed world lights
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

# Create output test directory
test_dir = os.path.abspath("tools/turntable_test")
os.makedirs(test_dir, exist_ok=True)

# Find root object or armature to rotate
root_objs = [o for o in scene.objects if o.parent is None and o.type in ('ARMATURE', 'EMPTY', 'MESH') and o not in (cam_obj, key_obj, fill_obj, rim_obj, bounce_obj)]
print(f"Root objects to rotate: {[o.name for o in root_objs]}")

# 24 frames test (every 15 degrees)
num_frames = 24
for i in range(num_frames):
    angle_rad = i * (2.0 * math.pi / num_frames)
    # Orbit camera around target at distance dist
    # at angle 0: camera is at (center_x, center_y - dist, center_z + span * 0.12)
    cam_x = center_x + dist * math.sin(angle_rad)
    cam_y = center_y - dist * math.cos(angle_rad)
    cam_z = center_z + span * 0.12
    cam_obj.location = Vector((cam_x, cam_y, cam_z))
    
    # Point camera at target
    direction = target - cam_obj.location
    rot_quat = direction.to_track_quat('-Z', 'Y')
    cam_obj.rotation_euler = rot_quat.to_euler()
    
    scene.render.filepath = os.path.join(test_dir, f"frame_{i:02d}.png")
    bpy.ops.render.render(write_still=True)

total_time = time.time() - start_time
print(f"Rendered {num_frames} frames in {total_time:.2f} seconds ({total_time/num_frames:.3f} s/frame)!")
