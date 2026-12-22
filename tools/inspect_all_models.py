import bpy
import os
from mathutils import Vector

models = {
    'character_classic': 'Classic_Penguin_Master.glb',
    'character_scarf': 'Scarf_Penguin.glb',
    'character_cool': 'Cool_Penguin.glb',
    'character_explorer': 'Explorer_Penguin.glb',
    'character_king': 'King_Penguin.glb',
    'character_olaf': 'Prop_Snowman.glb',
}

base_dir = os.path.abspath("assets/game/models/props")

for skin_id, glb_name in models.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    glb_path = os.path.join(base_dir, glb_name)
    if not os.path.exists(glb_path):
        print(f"NOT FOUND: {glb_path}")
        continue
    bpy.ops.import_scene.gltf(filepath=glb_path)
    bpy.context.view_layer.update()
    
    mesh_objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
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
        print(f"[{skin_id}] {glb_name}:")
        print(f"   X: ({min_x:.3f}, {max_x:.3f}), Y: ({min_y:.3f}, {max_y:.3f}), Z: ({min_z:.3f}, {max_z:.3f})")
        print(f"   Center: ({center.x:.3f}, {center.y:.3f}, {center.z:.3f}), Height: {max_z - min_z:.3f}, Width: {max_x - min_x:.3f}")
