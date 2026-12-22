import bpy
import os
import math
import time

start = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

if hasattr(bpy.types, 'RenderSettings') and 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]:
    scene.render.engine = 'BLENDER_EEVEE_NEXT'
    if hasattr(scene, 'eevee'):
        scene.eevee.taa_render_samples = 16
else:
    scene.render.engine = 'BLENDER_EEVEE'
    if hasattr(scene, 'eevee'):
        scene.eevee.taa_render_samples = 16

scene.render.resolution_x = 384
scene.render.resolution_y = 384
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'

glb_path = os.path.abspath("assets/game/models/props/Classic_Penguin_Master.glb")
bpy.ops.import_scene.gltf(filepath=glb_path)
bpy.context.view_layer.update()

out_test = os.path.abspath("tools/test_speed.png")
scene.render.filepath = out_test
bpy.ops.render.render(write_still=True)
print(f"Render time for 1 frame: {time.time() - start:.3f} s")
