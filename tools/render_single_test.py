import bpy
import os
import math
from mathutils import Vector, Euler

# 1. Clear everything
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# 2. Configure Render settings
scene.render.engine = 'BLENDER_EEVEE_NEXT' if hasattr(bpy.types, 'RenderSettings') and 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
scene.render.resolution_x = 512
scene.render.resolution_y = 512
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'

# 3. Import GLB
glb_path = os.path.abspath("assets/game/models/props/Classic_Penguin_Master.glb")
print(f"Loading {glb_path}...")
bpy.ops.import_scene.gltf(filepath=glb_path)

# Update depsgraph so object transforms are fully evaluated
bpy.context.view_layer.update()

# Set all meshes to smooth shading
mesh_objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for obj in mesh_objs:
    if obj.data:
        for poly in obj.data.polygons:
            poly.use_smooth = True

# Inspect all mesh bounds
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
    center = Vector(((min_x + max_x)/2, (min_y + max_y)/2, (min_z + max_z)/2))
    size_x = max_x - min_x
    size_y = max_y - min_y
    size_z = max_z - min_z
    max_size = max(size_x, size_y, size_z)
    print(f"Mesh bounds: X=({min_x:.2f}, {max_x:.2f}), Y=({min_y:.2f}, {max_y:.2f}), Z=({min_z:.2f}, {max_z:.2f})")
    print(f"Center={center}, max_size={max_size:.2f}")
else:
    center = Vector((0, 0, 0.5))
    max_size = 1.0

# 4. Set up Camera
cam_data = bpy.data.cameras.new("RenderCam")
cam_data.lens = 70
cam_obj = bpy.data.objects.new("RenderCam", cam_data)
scene.collection.objects.link(cam_obj)
scene.camera = cam_obj

# Camera positioning: in front on -Y axis, slightly above, tilted down
cam_dist = max_size * 2.1
cam_obj.location = Vector((center.x, center.y - cam_dist, center.z + max_size * 0.15))

# Aim camera at center
direction = center - cam_obj.location
rot_quat = direction.to_track_quat('-Z', 'Y')
cam_obj.rotation_euler = rot_quat.to_euler()

# 5. Set up 3-Point Studio Lighting
# Key light (Warm key)
key_light = bpy.data.lights.new(name="KeyLight", type='SUN')
key_light.energy = 4.5
key_light.color = (1.0, 0.96, 0.92)
key_obj = bpy.data.objects.new(name="KeyLight", object_data=key_light)
key_obj.rotation_euler = Euler((math.radians(50), math.radians(-25), math.radians(35)), 'XYZ')
scene.collection.objects.link(key_obj)

# Fill light (Cool fill)
fill_light = bpy.data.lights.new(name="FillLight", type='SUN')
fill_light.energy = 2.5
fill_light.color = (0.75, 0.88, 1.0)
fill_obj = bpy.data.objects.new(name="FillLight", object_data=fill_light)
fill_obj.rotation_euler = Euler((math.radians(40), math.radians(35), math.radians(-50)), 'XYZ')
scene.collection.objects.link(fill_obj)

# Rim light (Backlight for edge pop)
rim_light = bpy.data.lights.new(name="RimLight", type='SUN')
rim_light.energy = 3.5
rim_light.color = (0.9, 0.95, 1.0)
rim_obj = bpy.data.objects.new(name="RimLight", object_data=rim_light)
rim_obj.rotation_euler = Euler((math.radians(-60), math.radians(10), math.radians(170)), 'XYZ')
scene.collection.objects.link(rim_obj)

# 6. Render
out_path = os.path.abspath("tools/test_render.png")
scene.render.filepath = out_path
print(f"Rendering test image to {out_path}...")
bpy.ops.render.render(write_still=True)
print("Render complete!")
