import bpy
import os
import math

print("Blender script started successfully!")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

glb_path = os.path.abspath("assets/game/models/props/Classic_Penguin_Master.glb")
print(f"Importing {glb_path}...")
bpy.ops.import_scene.gltf(filepath=glb_path)

imported_objs = [o for o in scene.objects if o.type == 'MESH']
print(f"Imported {len(imported_objs)} mesh objects.")
for o in imported_objs[:5]:
    print(f"  Mesh: {o.name}, loc={o.location}, rot={o.rotation_euler}")

# Check bounding box of all meshes
all_coords = []
for o in imported_objs:
    mat = o.matrix_world
    for b in o.bound_box:
        v = mat @ bpy.context.evaluated_depsgraph_get().id_eval_get(o).matrix_world.inverted() @ o.matrix_world @ bpy.mathutils.Vector(b) if hasattr(bpy, 'mathutils') else mat @ bpy.data.objects[o.name].matrix_world.inverted() @ bpy.data.objects[o.name].matrix_world @ bpy.mathutils.Vector(b)
        all_coords.append(mat @ bpy.mathutils.Vector(b) if hasattr(bpy, 'mathutils') else mat @ o.matrix_world.inverted() @ bpy.data.objects[o.name].matrix_world @ bpy.mathutils.Vector(b))

print("Bounding check complete.")
