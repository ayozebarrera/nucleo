"""Heart of Tellur: the title's carved stone letters (design/arte/titulo.md).

Run headless (never with a window):
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 \
      -P tools/art/titulo_piedra.py -- [--preview <dir>] [--seed N]

Writes, in the game's own .obj.txt format (read at runtime by ObjLoader; one "o" per letter, "usemtl" per material):
  Assets/Art/Models/Titulo/Resources/titulo-letras.obj.txt   HEART / OF / TELLUR in three centred lines

No font is used: every letter is drawn here as a few chiselled strokes (convex polygons in a cap-height-1 cell; the
round letters an outline minus a counter), extruded with a chamfered front and fused with exact booleans, so each front
is ONE flat face (no noise, no small triangles: a flat-shaded field of triangles reads as broken glass, not stone). The
stone is in the edges: the chamfer's width varies around each letter and a few big flat chips (desconchones) are cut
out of the outer edges. Moss: only the up-facing faces near the top of each letter
("moss" material; the rest is "stone"). The game draws the letters over a blurred room of the Bosque Hundido.

Axes: built in Blender (x right, z up, the front faces -y); written as OBJ (x, z, -y), which ObjLoader turns into Unity
(x right, y up, front faces -z, towards the camera). Units: letters have cap height 1; the block is centred on the origin.
Deterministic for a given --seed. Emits files and a one-line summary per file; it never judges the result.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Models", "Titulo", "Resources")

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
SEED = int(ARGS[ARGS.index("--seed") + 1]) if "--seed" in ARGS else 7

# ---------------------------------------------------------------------------------------------------------- tuning
S = 0.28           # vertical stroke width (cap height 1): heavy, a logo rather than a typeface (2026-12-04)
SH = 0.25          # horizontal stroke height
DEPTH = 0.55       # slab depth: the stone's edge shows from the title's slightly low, turned view
CHAMFER = (0.045, 0.08)   # front chamfer, random per letter (irregular bevel)
GAP = 0.06         # letter spacing (tight: the developer asked for the letters closer, 2026-12-04)
WIDEN = 1.12       # glyph cells widened so the heavier strokes keep their counters open
OF_SCALE = 0.5     # "OF" is small and centred between the two words, no ornament
LEAD = 0.13        # gap between the lines (one compact block)
ARCH = (0.0, 0.0, 0.0)  # how much each line (HEART, OF, TELLUR) bows up in the middle: none, a straight base for all
JITTER = (1.5, 0.02, 0.03)  # per letter: tilt (degrees), vertical shift, size (share): carved by hand, never ruled
CHIPS = (1, 3)     # planar chips per letter
MOSS_UP = 0.55     # faces whose normal z passes this (with noise) are moss
DRAPE = (0.0, 0.0)        # moss hanging down the front under a top edge (min, max)
TUFTS = (0, 0)     # moss cushions per letter
MOSS_BAND = 0.16   # moss only within this of a piece's top (cap heights)


def rng(tag):
    return random.Random(f"{SEED}:{tag}")


# ---------------------------------------------------------------------------------------------------------- glyphs
def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def octagon(x0, y0, x1, y1, c):
    """Points of an octagon in the box, counter-clockwise from the bottom edge's left end."""
    c = min(c, (x1 - x0) / 2.5, (y1 - y0) / 2.5)  # a narrow box keeps a real octagon (never self-crossing)
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def glyph(ch):
    """(width, [convex polygons]) of a letter in a cap-height-1 cell."""
    if ch == "H":
        w = 0.80
        return w, [rect(0, 0, S, 1), rect(w - S, 0, w, 1), rect(S - 0.01, 0.42, w - S + 0.01, 0.42 + SH)]
    if ch == "E":
        w = 0.64
        return w, [rect(0, 0, S, 1), rect(0, 1 - SH, w, 1), rect(0, 0.42, w * 0.86, 0.42 + SH), rect(0, 0, w, SH)]
    if ch == "F":
        w = 0.62
        return w, [rect(0, 0, S, 1), rect(0, 1 - SH, w, 1), rect(0, 0.40, w * 0.84, 0.40 + SH)]
    if ch == "L":
        w = 0.60
        return w, [rect(0, 0, S, 1), rect(0, 0, w, SH)]
    if ch == "T":
        w = 0.76
        return w, [rect(0, 1 - SH, w, 1), rect(w / 2 - S / 2, 0, w / 2 + S / 2, 1)]
    if ch == "A":
        w = 0.84
        t0, t1 = w * 0.27, w * 0.73
        return w, [[(0, 0), (S * 1.08, 0), (t0 + S * 0.95, 1), (t0, 1)],
                   [(w - S * 1.08, 0), (w, 0), (t1, 1), (t1 - S * 0.95, 1)],
                   rect(t0 + 0.02, 1 - SH, t1 - 0.02, 1),
                   rect(S * 0.5, 0.30, w - S * 0.5, 0.30 + SH * 0.9)]
    if ch == "O":
        w = 0.84
        return w, [octagon(0, 0, w, 1, 0.24)], [octagon(S, SH, w - S, 1 - SH, 0.12)]
    if ch == "U":
        w = 0.78
        c = 0.24
        outer = [(c, 0), (w - c, 0), (w, c), (w, 1), (0, 1), (0, c)]
        # the counter: a rounded bottom (octagon) and the open top above it, two convex cuts
        return w, [outer], [octagon(S, SH, w - S, 0.9, 0.12), rect(S, 0.5, w - S, 1.3)]
    if ch == "R":
        w = 0.74
        bowl = octagon(0, 0.40, w, 1, 0.17)
        hole = octagon(S, 0.40 + SH * 0.92, w - S, 1 - SH * 0.92, 0.07)
        leg = [(w * 0.30, 0.48), (w * 0.30 + S * 1.05, 0.48), (w, 0), (w - S * 1.12, 0)]
        return w, [rect(0, 0, S, 1), bowl, leg], [hole]
    raise ValueError(ch)


def wide_glyph(ch):
    """glyph() widened by WIDEN (x only): the heavy strokes keep open counters. Returns (width, solids, holes): the
    round letters are a convex outline minus a convex counter (no ring of touching segments: an exact union of
    those breaks)."""
    g = glyph(ch)
    w, polys, holes = (g[0], g[1], g[2]) if len(g) == 3 else (g[0], g[1], [])
    wide = lambda ps: [[(x * WIDEN, y) for x, y in p] for p in ps]
    return w * WIDEN, wide(polys), wide(holes)


def inset(poly, d):
    """Convex polygon (counter-clockwise) offset inwards by d."""
    n = len(poly)
    lines = []
    for k in range(n):
        a, b = Vector(poly[k]), Vector(poly[(k + 1) % n])
        e = (b - a).normalized()
        nrm = Vector((-e.y, e.x))  # inward for counter-clockwise
        lines.append((a + nrm * d, e))
    out = []
    for k in range(n):
        p1, d1 = lines[k - 1]
        p2, d2 = lines[k]
        den = d1.x * d2.y - d1.y * d2.x
        if abs(den) < 1e-6:
            out.append(tuple(p2))
            continue
        t = ((p2.x - p1.x) * d2.y - (p2.y - p1.y) * d2.x) / den
        q = p1 + d1 * t
        out.append((q.x, q.y))
    return out


def ccw(poly):
    area = sum(poly[k][0] * poly[(k + 1) % len(poly)][1] - poly[(k + 1) % len(poly)][0] * poly[k][1] for k in range(len(poly)))
    return poly if area > 0 else list(reversed(poly))


def prism(bm, poly, ox, scale, lift, chamfer):
    """Extrudes a convex polygon into bm: back at y = +DEPTH/2, full outline at y = -DEPTH/2 + chamfer, front inset."""
    poly = ccw(poly)
    front = inset(poly, chamfer)
    h = DEPTH * scale / 2

    def P(p, y):
        return Vector((ox + p[0] * scale, y, lift + p[1] * scale))

    back = [bm.verts.new(P(p, h)) for p in poly]
    mid = [bm.verts.new(P(p, -h + chamfer * scale)) for p in poly]
    fr = [bm.verts.new(P(p, -h)) for p in front]
    n = len(poly)
    bm.faces.new(list(reversed(back)))
    bm.faces.new(fr)
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new([back[k], back[j], mid[j], mid[k]])
        bm.faces.new([mid[k], mid[j], fr[j], fr[k]])


# ---------------------------------------------------------------------------------------------------------- shaping
def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def apply_mod(ob, kind, **kw):
    m = ob.modifiers.new(kind.lower(), kind)
    for k, v in kw.items():
        setattr(m, k, v)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier=m.name)
    ob.select_set(False)


def edge_points(bm, rand, count, min_angle=0.7, front_only=False):
    """Random points on sharp edges (where two faces meet at more than min_angle rad), with the averaged normal."""
    cands = []
    for e in bm.edges:
        if len(e.link_faces) != 2:
            continue
        f1, f2 = e.link_faces
        ang = f1.normal.angle(f2.normal, 0)
        if ang < min_angle:
            continue
        if (f2.calc_center_median() - f1.calc_center_median()).dot(f1.normal) > 0:
            continue  # a concave edge (a socket, a crease): stone chips off ridges only
        n = (f1.normal + f2.normal).normalized()
        if front_only and n.y > -0.2:
            continue
        cands.append(((e.verts[0].co + e.verts[1].co) / 2, n))
    rand.shuffle(cands)
    out = []
    for p, n in cands:
        if all((p - q).length > 0.18 for q, _ in out):
            out.append((p.copy(), n.copy()))
        if len(out) >= count:
            break
    return out


def assign_moss(ob, seed, up=MOSS_UP, drape=DRAPE, mat_stone=0, mat_moss=1, front_axis=Vector((0, -1, 0)), min_z=-1e9):
    """Moss on faces looking up (ragged by noise) and hanging a little down the front under each top edge."""
    me = ob.data
    bvh = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    off = Vector((seed * 5.3, seed * 0.7, seed * 1.9))
    for f in me.polygons:
        c = f.center
        n = f.normal
        nz = noise.noise(c * 7.0 + off)
        moss = n.z + nz * 0.25 > up and c.z > min_z
        if not moss and n.dot(front_axis) > 0.45:
            # distance up to the top surface of this stroke, from just inside the front face
            p = c - front_axis * 0.03
            hit = bvh.ray_cast(p, Vector((0, 0, 1)), 0.5)
            if hit[0] is not None and hit[1].z > 0.5:
                hang = drape[0] + (drape[1] - drape[0]) * max(0.0, noise.noise(Vector((c.x * 9.0, 0.3, seed))) + 0.15)
                moss = hit[3] < hang
        f.material_index = mat_moss if moss else mat_stone


def tufts(bm_target_ob, rand, count, size, seed):
    """Moss cushions sitting on the up-facing moss faces: small squashed rough lumps."""
    me = bm_target_ob.data
    # centres copied first: joining reallocates the mesh, so no polygon reference may outlive a join
    tops = [f.center.copy() for f in me.polygons if f.normal.z > 0.8 and f.material_index == 1]
    mats = [me.materials[0], me.materials[1]]
    rand.shuffle(tops)
    made = []
    for c in tops:
        if len(made) >= count:
            break
        if any((c - q).length < size * 4 for q in made):
            continue
        made.append(c)
        bm = bmesh.new()
        r = size * rand.uniform(0.7, 1.3)
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
        for v in bm.verts:
            v.co.z *= 0.55
            v.co += v.co.normalized() * noise.noise(v.co * 40 + Vector((seed, len(made), 0))) * r * 0.35
            v.co.x *= rand.uniform(1.2, 1.8)
            v.co += c + Vector((0, 0, r * 0.12))
        for face in bm.faces:
            face.material_index = 1
        tmp = new_object("tuft", bm)
        tmp.data.materials.append(mats[0])
        tmp.data.materials.append(mats[1])
        join(bm_target_ob, tmp)


def join(target, other):
    bpy.ops.object.select_all(action="DESELECT")
    other.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.join()
    target.select_set(False)


def materials(ob, names):
    for n in names:
        m = bpy.data.materials.get(n) or bpy.data.materials.new(n)
        ob.data.materials.append(m)


# ---------------------------------------------------------------------------------------------------------- letters
def union(target, others):
    """Fuses others into target with an exact boolean union (coplanar fronts merge into one clean plane) and deletes
    them."""
    for o in others:
        m = target.modifiers.new("union", "BOOLEAN")
        m.operation = "UNION"
        m.solver = "EXACT"
        m.object = o
        bpy.context.view_layer.objects.active = target
        target.select_set(True)
        bpy.ops.object.modifier_apply(modifier=m.name)
        target.select_set(False)
        bpy.data.objects.remove(o, do_unlink=True)


def flatten(ob, degrees=2.0):
    """Merges near-coplanar faces into large flat faces (a front is one plane, not a field of triangles)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(degrees), verts=bm.verts, edges=bm.edges)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)  # outward, whatever the booleans left
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()


def piece(name, polys, chamfer, scale, at, tilt, mats=("stone", "moss"), holes=()):
    """An object from convex polygons (local cell, x centred on 0, base on 0): one chamfered prism per stroke, fused by
    an exact union into clean planar faces, then scaled, tilted about its base centre (degrees, in the letters' plane)
    and moved to at = (x, z)."""
    parts = []
    for i, p in enumerate(polys):
        bm = bmesh.new()
        prism(bm, p, 0.0, 1.0, 0.0, chamfer)
        parts.append(new_object(f"{name}_{i}", bm))
    ob = parts[0]
    ob.name = name
    union(ob, parts[1:])
    for i, hp in enumerate(holes):
        # the counter: a straight prism through the whole slab, cut out (exact difference)
        bm = bmesh.new()
        hp = ccw(hp)
        h = DEPTH
        back = [bm.verts.new(Vector((x, h, y))) for x, y in hp]
        front = [bm.verts.new(Vector((x, -h, y))) for x, y in hp]
        bm.faces.new(list(reversed(back)))
        bm.faces.new(front)
        n = len(hp)
        for a in range(n):
            b = (a + 1) % n
            bm.faces.new([back[a], back[b], front[b], front[a]])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        cutter = new_object(f"{name}_hole{i}", bm)
        m = ob.modifiers.new("hole", "BOOLEAN")
        m.operation = "DIFFERENCE"
        m.solver = "EXACT"
        m.object = cutter
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.object.modifier_apply(modifier=m.name)
        ob.select_set(False)
        bpy.data.objects.remove(cutter, do_unlink=True)
    ob.data.materials.clear()  # the exact booleans leave an empty slot first; stone must be slot 0 and moss slot 1
    for f in ob.data.polygons:
        f.material_index = 0
    materials(ob, list(mats))
    ob.scale = (scale, scale, scale)
    ob.rotation_euler = (0.0, math.radians(tilt), 0.0)  # about y: the front faces -y
    ob.location = (at[0], 0.0, at[1])
    bpy.context.view_layer.update()
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.select_set(False)
    return ob


def rough_bevel(ob, rand, amount):
    """An irregular bevel: the front face's vertices slide a little within the front plane (never off it), so the
    chamfer around each letter is wider here and narrower there while the front stays one flat face."""
    ys = [v.co.y for v in ob.data.vertices]
    front = min(ys)
    for v in ob.data.vertices:
        if abs(v.co.y - front) < 1e-4:
            v.co.x += rand.uniform(-amount, amount)
            v.co.z += rand.uniform(-amount, amount)
    ob.data.update()


def chisel(ob, rand, count, scale):
    """A few big desconchones on the outer edges: a tilted block cut out of the stone at an edge point (exact boolean
    difference), leaving flat chisel planes; the front stays one plane elsewhere."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.normal_update()
    pts = edge_points(bm, rand, count, min_angle=0.6)
    bm.free()
    for i, (p, n) in enumerate(pts):
        size = rand.uniform(0.10, 0.17) * scale
        cbm = bmesh.new()
        bmesh.ops.create_cube(cbm, size=size)
        cutter = new_object(f"{ob.name}_cut{i}", cbm)
        cutter.location = p + n * size * rand.uniform(0.25, 0.4)
        cutter.rotation_euler = (rand.uniform(0, 3.14), rand.uniform(0, 3.14), rand.uniform(0, 3.14))
        bpy.context.view_layer.update()
        m = ob.modifiers.new("chip", "BOOLEAN")
        m.operation = "DIFFERENCE"
        m.solver = "EXACT"
        m.object = cutter
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.object.modifier_apply(modifier=m.name)
        ob.select_set(False)
        bpy.data.objects.remove(cutter, do_unlink=True)


def arch(u, k):
    """Height and slope of a line bowed up by k in the middle; u in -1..1 across the line (half width 1)."""
    return k * (1 - u * u), -2 * k * u


def line_width(word, scale):
    return sum(wide_glyph(ch)[0] for ch in word) * scale + GAP * scale * (len(word) - 1)


def build_letters():
    """The logo: HEART / OF / TELLUR, one compact piece centred on the origin. HEART is scaled to TELLUR's width; the
    lines sit on straight bases and every letter is tilted, lifted and sized a little by hand (JITTER).
    Returns (pieces, width, height)."""
    width = line_width("TELLUR", 1.0)
    s_heart = width / line_width("HEART", 1.0)
    lines = [("HEART", s_heart, ARCH[0]), ("OF", OF_SCALE, ARCH[1]), ("TELLUR", 1.0, ARCH[2])]
    height = s_heart + LEAD + OF_SCALE + LEAD + 1.0
    pieces = []  # (object, scale, rng, k)
    k = 0
    top = height / 2
    half = width / 2
    for word, scale, bow in lines:
        lift = top - scale
        wl = line_width(word, scale)
        x = -wl / 2
        for li, ch in enumerate(word):
            if li:
                x += GAP * scale
            w, polys, holes = wide_glyph(ch)
            r = rng(f"L{k}")
            cx = x + w * scale / 2
            u = cx / half
            dz, slope = arch(u, bow * scale)
            tilt = -math.degrees(math.atan(slope / half)) * 0.9 + r.uniform(-JITTER[0], JITTER[0])
            sc = scale * (1 + r.uniform(-JITTER[2], JITTER[2]))
            z = lift + dz + r.uniform(-JITTER[1], JITTER[1]) * scale
            polys = [[(px - w / 2, py) for px, py in p] for p in polys]
            holes = [[(px - w / 2, py) for px, py in p] for p in holes]
            ch_f = r.uniform(*CHAMFER)
            pieces.append((piece(f"L{k:02d}_{ch}", polys, ch_f, sc, (cx, z), tilt, holes=holes), scale, r, k))
            x += w * scale
            k += 1
        top = lift - LEAD
    for ob, scale, r, k in pieces:
        # clean stone (developer, 2026-12-04: "en mi vida he visto piedras así"): no voxel remesh, no noise, no
        # decimation; big flat faces, the relief only in the chamfered edges and a few big chips
        flatten(ob)
        rough_bevel(ob, r, 0.018 * scale)
        chisel(ob, r, r.randint(*CHIPS), max(scale, 0.7))
        flatten(ob)
        # moss only on the top of each piece: lower ledges (the L's foot, the E's bars) stay stone, so the letters read
        top_z = max(v.co.z for v in ob.data.vertices)
        assign_moss(ob, k, min_z=top_z - MOSS_BAND * max(scale, 0.7))
        tufts(ob, r, r.randint(*TUFTS), 0.045 * scale, k)
    return [p[0] for p in pieces], width, height


# ---------------------------------------------------------------------------------------------------------- export
def write_obj(path, obs, header):
    """Triangulated OBJ in the game's axes, one 'o' per object and 'usemtl' per material."""
    lines = [f"# {header}", "# generated by tools/art/titulo_piedra.py (seed %d); do not edit by hand" % SEED]
    base = 1
    tris = 0
    for ob in obs:
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        lines.append(f"o {ob.name}")
        for v in bm.verts:
            c = ob.matrix_world @ v.co
            lines.append(f"v {c.x:.4f} {c.z:.4f} {-c.y:.4f}")
        bm.verts.index_update()
        by_mat = {}
        for f in bm.faces:
            by_mat.setdefault(f.material_index, []).append(f)
        for mi in sorted(by_mat):
            mat = ob.data.materials[mi] if mi < len(ob.data.materials) else None
            name = mat.name if mat is not None else "stone"  # a boolean cutter's empty slot: the cut is stone
            lines.append(f"usemtl {name}")
            for f in by_mat[mi]:
                lines.append("f " + " ".join(str(base + v.index) for v in f.verts))
                tris += 1
        base += len(bm.verts)
        bm.free()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")
    print(f"[titulo_piedra] {os.path.relpath(path, ROOT)}: {len(obs)} objects, {tris} triangles")


def preview(obs, name, cam_pos, target, lens):
    sc = bpy.context.scene
    cols = {"stone": (0.52, 0.48, 0.46, 1), "moss": (0.24, 0.42, 0.21, 1)}
    for m in bpy.data.materials:
        m.diffuse_color = cols.get(m.name.split(".")[0], (1, 0, 1, 1))
    for o in sc.objects:
        o.hide_render = o.type == "MESH" and o not in obs
    cam = sc.camera
    if cam is None:
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        sc.collection.objects.link(cam)
        sc.camera = cam
    cam.location = cam_pos
    cam.rotation_euler = (target - cam_pos).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "MATERIAL"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.show_cavity = True
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    sc.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    letters, width, height = build_letters()
    bpy.context.view_layer.update()  # matrix_world must be current before export
    write_obj(os.path.join(OUT_DIR, "titulo-letras.obj.txt"), letters,
              f"the title logo: HEART / OF / TELLUR (cap height 1, block {width:.3f} x "
              f"{height:.3f}, centred on the origin)")
    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        preview(letters, "letras", Vector((3.2, -16, -2.4)), Vector((0, 0, 0)), 70)


if __name__ == "__main__":  # imported by tools/art/titulo_logos.py for its helpers
    main()
