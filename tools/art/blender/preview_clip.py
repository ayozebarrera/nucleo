"""Blender (headless): renders frames of an animation of a glb to one PNG strip, to check a clip by eye before baking.
blender -b -P tools/art/blender/preview_clip.py -- <in.glb> <action substring> <out.png> [frames=8] [yaw=140] [size=260]

The camera looks as the game's does at El Ahogado (tools/art/blender/frog_clips.py): orthographic, from the front of the
hall, the model turned three-quarters (yaw, degrees, about up). Workbench, flat studio light, so the silhouette and the
pose read. Only for review: the game bakes the clip with tools/art/bake_creature.py.
"""
import bpy, sys, math
import numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
src, want, out = a[0], a[1], a[2]
n = int(a[3]) if len(a) > 3 else 8
yaw = float(a[4]) if len(a) > 4 else 140.0
size = int(a[5]) if len(a) > 5 else 260
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
sc = bpy.context.scene
for o in list(sc.objects):
    if o.type == "MESH" and o.parent is None: bpy.data.objects.remove(o)  # stray helper meshes (an icosphere)
arm = [o for o in sc.objects if o.type == "ARMATURE"][0]
root = arm.parent or arm
root.rotation_mode = "XYZ"; root.rotation_euler = (0, 0, math.radians(yaw))
act = [x for x in bpy.data.actions if want in x.name][0]
arm.animation_data_create(); arm.animation_data.action = act
f0, f1 = act.frame_range
cam_d = bpy.data.cameras.new("c"); cam_d.type = "ORTHO"; cam_d.ortho_scale = 6.5
cam = bpy.data.objects.new("c", cam_d); sc.collection.objects.link(cam)
cam.location = (0, -12, 1.7); cam.rotation_euler = (math.radians(90), 0, 0)  # from the front (-y), looking +y
sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"
sc.display.shading.show_shadows = False
sc.render.resolution_x = sc.render.resolution_y = size
sc.render.film_transparent = False
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.12, 0.16, 0.2)
tiles = []
tmp = bpy.app.tempdir + "f.png"
for i in range(n):
    f = f0 + (f1 - f0) * i / max(1, n - 1)
    sc.frame_set(int(f), subframe=f - int(f))
    sc.render.filepath = tmp
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(tmp)
    px = np.array(im.pixels[:]).reshape(size, size, 4)
    tiles.append(px.copy()); bpy.data.images.remove(im)
strip = np.concatenate(tiles, axis=1)
img = bpy.data.images.new("strip", strip.shape[1], strip.shape[0])
img.pixels = strip.ravel(); img.filepath_raw = out; img.file_format = "PNG"; img.save()
print("PREVIEW", act.name, f0, f1, "->", out)
