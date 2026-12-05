"""Blender (headless, tools/art/blender/decimate_glb.py): decimate the skinned meshes of a glb part by part (one part per material, so small parts such
as eyes survive), keep skeleton, weights, materials and animations.
blender -b -P decimate_glb.py -- <in.glb> <out.glb> <target_tris> [min_per_part]

The ranita (fauna-2): Quaternius "Frog" (Poly Pizza 9Z2V8fpazF, CC0), 4920 -> 475 triangles:
  /Applications/Blender.app/Contents/MacOS/Blender -b -P tools/art/blender/decimate_glb.py -- frog.glb frog-dec.glb 460
  tools/art/bake_creature.py frog-dec.glb Assets/Art/Models/Fauna/ranita.bytes \
      --clip "FrogArmature|Frog_Idle=idle@10" --clip "FrogArmature|Frog_Jump=hop@15"
"""
import bpy, sys
a = sys.argv[sys.argv.index("--") + 1:]
src, dst, target = a[0], a[1], int(a[2])
minpart = int(a[3]) if len(a) > 3 else 24
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
tris = lambda ob: sum(len(p.vertices) - 2 for p in ob.data.polygons)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
before = sum(tris(o) for o in meshes)
for ob in meshes:
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.separate(type="MATERIAL"); bpy.ops.object.mode_set(mode="OBJECT")
parts = [o for o in bpy.context.scene.objects if o.type == "MESH"]
total = sum(tris(o) for o in parts)
for ob in parts:
    n = tris(ob)
    want = max(min(n, minpart), round(n * target / total))
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    m = ob.modifiers.new("dec", "DECIMATE")
    m.decimate_type = "COLLAPSE"; m.ratio = min(1.0, want / max(1, n)); m.use_collapse_triangulate = True
    m.use_symmetry = True; m.symmetry_axis = "X"
    bpy.ops.object.modifier_move_to_index(modifier="dec", index=0)
    bpy.ops.object.modifier_apply(modifier="dec")
    print(f"PART {ob.data.materials[0].name if ob.data.materials else '?'}: {n} -> {tris(ob)}")
bpy.ops.object.select_all(action="DESELECT")
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
after = sum(tris(o) for o in bpy.context.scene.objects if o.type == "MESH")
print(f"DECIMATE {before} -> {after} triangles")
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_animations=True, export_skins=True, export_apply=False)
