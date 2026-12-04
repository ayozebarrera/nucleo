"""Heart of Tellur: the title's carved stone letters and the golem's close-up head (design/arte/titulo.md).

Run headless (never with a window):
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 \
      -P tools/art/titulo_piedra.py -- [--preview <dir>] [--seed N]

Writes, in the game's own .obj.txt format (read at runtime by ObjLoader; one "o" per piece, "usemtl" per material):
  Assets/Art/Models/Titulo/Resources/titulo-ladera.obj.txt   HEART OF TELLUR sunk in a grassy slope, with grass tufts
                                                             ("sway_*", one object each), flowers and the game's golem

No font is used: every letter is drawn here as a few chiselled strokes (convex polygons in a cap-height-1 cell), extruded
with a chamfered front, fused with a voxel remesh, roughened with noise, chipped with flat planar cuts (desconchones) and
decimated into flat facets. Moss: faces looking up, a ragged drape down the front under each top edge, and a few moss
cushions on the tops ("moss" material). The letters stand on the crest of a steep grassy slope ("grass", "grass_dark")
with tufts and flowers, and the game's golem (CC-BY 3.0, Darwin Yamamoto, see Assets/Art/CREDITS.md), mesh unchanged,
small on the slope with its back to the camera ("golem").

Axes: built in Blender (x right, z up, the front faces -y); written as OBJ (x, z, -y), which ObjLoader turns into Unity
(x right, y up, front faces -z, towards the camera). Units: letters have cap height 1.
Deterministic for a given --seed. Emits files and a one-line summary per file; it never judges the result.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Models", "Titulo", "Resources")
GOLEM = os.path.join(ROOT, "Assets", "Art", "Models", "Golem", "Golem.obj.txt")

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
SEED = int(ARGS[ARGS.index("--seed") + 1]) if "--seed" in ARGS else 7

# ---------------------------------------------------------------------------------------------------------- tuning
S = 0.23           # vertical stroke width (cap height 1)
SH = 0.20          # horizontal stroke height
DEPTH = 0.34       # slab depth
CHAMFER = (0.045, 0.08)   # front chamfer, random per letter (irregular bevel)
GAP = 0.07         # letter spacing (tight: the developer asked for the letters closer, 2026-12-04)
WORD = 0.34        # word spacing
OF_SCALE = 0.56    # "OF" is small, raised to the middle of the line
VOXEL = 0.018      # remesh voxel (fuses the strokes, keeps the chamfers)
ROUGH = 0.011      # surface noise amplitude
CHIPS = (5, 9)     # planar chips per letter
DECIMATE = 0.06    # share of faces kept: flat chiselled facets
MOSS_UP = 0.55     # faces whose normal z passes this (with noise) are moss
DRAPE = (0.05, 0.16)      # moss hanging down the front under a top edge (min, max)
TUFTS = (2, 5)     # moss cushions per letter


def rng(tag):
    return random.Random(f"{SEED}:{tag}")


# ---------------------------------------------------------------------------------------------------------- glyphs
def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def octagon(x0, y0, x1, y1, c):
    """Points of an octagon in the box, counter-clockwise from the bottom edge's left end."""
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def ring(x0, y0, x1, y1, c, tx, ty, skip=()):
    """An octagonal ring as convex quads (segment k joins outer points k, k+1); skip leaves segments out."""
    outer = octagon(x0, y0, x1, y1, c)
    ci = max(0.02, c - 0.4 * min(tx, ty))
    inner = octagon(x0 + tx, y0 + ty, x1 - tx, y1 - ty, ci)
    quads = []
    for k in range(8):
        if k in skip:
            continue
        a, b = k, (k + 1) % 8
        quads.append([outer[a], outer[b], inner[b], inner[a]])
    return quads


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
        return w, ring(0, 0, w, 1, 0.24, S, SH)
    if ch == "U":
        w = 0.78
        # the octagon without its top three segments, sides carried up to the cap line
        return w, ring(0, 0, w, 1.0, 0.24, S, SH, skip=(3, 4, 5)) + [rect(0, 0.70, S, 1), rect(w - S, 0.70, w, 1)]
    if ch == "R":
        w = 0.74
        bowl = ring(0, 0.40, w, 1, 0.17, S, SH * 0.92, skip=(6, 7))  # the stem closes the bowl's left side
        leg = [(w * 0.30, 0.48), (w * 0.30 + S * 1.05, 0.48), (w, 0), (w - S * 1.12, 0)]
        return w, [rect(0, 0, S, 1)] + bowl + [leg]
    raise ValueError(ch)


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


def roughen(ob, amp, freq, seed):
    """Pushes every vertex along its normal by fractal noise: the stone is never flat."""
    off = Vector((seed * 3.1, seed * 1.7, seed * 2.3))
    me = ob.data
    for v in me.vertices:
        n = noise.fractal(v.co * freq + off, 0.6, 2.2, 3)
        v.co += v.normal * n * amp


def chip(bm, center, normal, depth, radius):
    """A flat desconchón: vertices within radius of center and outside the plane depth below the surface are pressed
    onto that plane (stone breaks along flat facets)."""
    plane = center - normal * depth
    for v in bm.verts:
        d = v.co - center
        if d.length > radius:
            continue
        s = (v.co - plane).dot(normal)
        if s > 0:
            v.co -= normal * s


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
def build_letters():
    words = [("HEART", 1.0, 0.0), ("OF", OF_SCALE, (1 - OF_SCALE) * 0.5), ("TELLUR", 1.0, 0.0)]
    pieces = []
    x = 0.0
    k = 0
    for wi, (word, scale, lift) in enumerate(words):
        if wi:
            x += WORD * (0.7 if scale < 1 or words[wi - 1][1] < 1 else 1.0)
        for li, ch in enumerate(word):
            if li:
                x += GAP * scale
            w, polys = glyph(ch)
            r = rng(f"L{k}")
            bm = bmesh.new()
            ch_f = r.uniform(*CHAMFER)
            for p in polys:
                prism(bm, p, x, scale, lift, ch_f)
            ob = new_object(f"L{k:02d}_{ch}", bm)
            materials(ob, ["stone", "moss"])
            pieces.append((ob, scale, r, k))
            x += w * scale
            k += 1
    total = x
    for ob, scale, r, k in pieces:
        ob.location.x -= total / 2  # centred on x = 0
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.object.transform_apply(location=True)
        ob.select_set(False)
        apply_mod(ob, "REMESH", mode="VOXEL", voxel_size=VOXEL * scale, use_smooth_shade=False)
        roughen(ob, ROUGH * scale, 9.0 / scale, k)
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.normal_update()
        n_chips = r.randint(*CHIPS)
        for p, n in edge_points(bm, r, n_chips):
            chip(bm, p, n, r.uniform(0.03, 0.07) * scale, r.uniform(0.08, 0.16) * scale)
        bm.to_mesh(ob.data)
        bm.free()
        apply_mod(ob, "DECIMATE", decimate_type="COLLAPSE", ratio=DECIMATE)
        ob.data.update()
        assign_moss(ob, k)
        tufts(ob, r, r.randint(*TUFTS), 0.045 * scale, k)
    return [p[0] for p in pieces], total


# ---------------------------------------------------------------------------------------------------------- the hill
# The letters stand on the crest of a steep grassy slope facing the camera (y = 0 is the letters' plane, the slope comes
# down towards the camera, -y); grass tufts with flowers, and the game's golem, small, standing on the slope with its back
# to the camera, looking out past the letters.
HILL_X = 6.6                 # half width of the hill (letters' units: cap height 1)
HILL_FRONT = -4.2            # y of the slope's foot (towards the camera)
HILL_BACK = 0.9              # y where the crest has fallen away behind the letters
HILL_DROP = 5.6              # height of the slope, crest to foot
SINK = 0.07                  # the letters' bases sunk below the crest
CELL = 0.22                  # heightfield cell
TUFT_COUNT = 420             # grass tufts (each a separate object, so it sways from its own base in the game)
FLOWER_SHARE = 0.35          # tufts with a flower
GOLEM_AT = (3.9, -1.5)       # x, y of the golem's feet on the slope
GOLEM_H = 0.8                # the golem's height (letters' cap height 1)
GOLEM_TURN = 200.0           # degrees about z: its back to the camera, turned a little so the snout shows


def hill_z(x, y, crest_left, crest_right):
    """Height of the hill: a flat crest under the letters falling to the sides, a steep slope down to the camera."""
    side = 0.0
    if x < crest_left:
        side = (crest_left - x) ** 1.4 * 0.35
    elif x > crest_right:
        side = (x - crest_right) ** 1.4 * 0.35
    z = -side
    if y < 0:
        t = min(1.0, -y / -HILL_FRONT)
        z -= HILL_DROP * (t ** 1.35)
    else:
        z -= 1.2 * (y / HILL_BACK) ** 2
    # rolling turf: low swells (they catch the sun in bands) and a little roughness
    z += noise.noise(Vector((x * 0.32, y * 0.45, 7.0))) * 0.45 * min(1.0, max(0.0, -y) / 1.2)
    z += noise.fractal(Vector((x * 0.7, y * 0.7, 3.0)), 0.5, 2.0, 3) * 0.03
    return z


def build_hill(total):
    cl, cr = -total / 2 - 0.2, total / 2 + 0.2
    nx = int(2 * HILL_X / CELL) + 1
    ny = int((HILL_BACK - HILL_FRONT) / CELL) + 1
    bm = bmesh.new()
    grid = []
    for j in range(ny):
        y = HILL_FRONT + j * (HILL_BACK - HILL_FRONT) / (ny - 1)
        row = []
        for i in range(nx):
            x = -HILL_X + i * 2 * HILL_X / (nx - 1)
            row.append(bm.verts.new(Vector((x, y, hill_z(x, y, cl, cr)))))
        grid.append(row)
    for j in range(ny - 1):
        for i in range(nx - 1):
            # front faces look at the camera (-y) and up: counter-clockwise seen from above-front
            bm.faces.new([grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]])
    ob = new_object("hill", bm)
    materials(ob, ["grass", "grass_dark"])
    # darker patches: a slow noise picks the cells of the second grass ramp
    for f in ob.data.polygons:
        c = f.center
        f.material_index = 1 if noise.noise(Vector((c.x * 0.3, c.y * 0.6, 11.0))) > 0.3 else 0
    return ob, (cl, cr)


def build_tufts(crest):
    r = rng("tufts")
    obs = []
    cl, cr = crest
    for k in range(TUFT_COUNT):
        # more along the crest, in front of the letters' bases: they look set into the turf
        if k < TUFT_COUNT * 0.4:
            x, y = r.uniform(cl, cr), r.uniform(-0.6, -0.15)
        else:
            x, y = r.uniform(-HILL_X + 0.3, HILL_X - 0.3), r.uniform(HILL_FRONT + 0.2, 0.2)
        if abs(x - GOLEM_AT[0]) < 0.35 and abs(y - GOLEM_AT[1]) < 0.35:
            continue
        base = Vector((x, y, hill_z(x, y, cl, cr) - 0.02))
        bm = bmesh.new()
        h = r.uniform(0.1, 0.2) if y > -0.7 else r.uniform(0.18, 0.4)  # short on the crest: the letters read
        for b in range(r.randint(5, 8)):
            a = r.uniform(0, math.tau)
            off = Vector((math.cos(a), math.sin(a), 0)) * r.uniform(0.0, 0.07)
            lean = Vector((r.uniform(-0.09, 0.09), r.uniform(-0.05, 0.05), 0))
            w = r.uniform(0.022, 0.04)
            p0 = base + off + Vector((-w, 0, 0)); p1 = base + off + Vector((w, 0, 0))
            tip = base + off + lean + Vector((0, 0, h * r.uniform(0.6, 1.0)))
            f = bm.faces.new([bm.verts.new(p0), bm.verts.new(p1), bm.verts.new(tip)])
            f.material_index = 0
        mats = ["tuft"]
        if r.random() < FLOWER_SHARE:
            kind = "flower_a" if r.random() < 0.55 else "flower_b"
            mats.append(kind)
            res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r.uniform(0.045, 0.065))
            top = base + Vector((r.uniform(-0.04, 0.04), 0, h * 1.02))
            for v in res["verts"]:
                v.co = Vector((v.co.x, v.co.y, v.co.z * 0.7)) + top
            for f in {f for v in res["verts"] for f in v.link_faces}:
                f.material_index = 1
        ob = new_object(f"sway_{k:03d}", bm)
        materials(ob, mats)
        obs.append(ob)
    return obs


# ---------------------------------------------------------------------------------------------------------- golem
# The game's golem, its mesh unchanged: the parts StoneGiant uses (Golem.obj.txt, CC-BY 3.0, Darwin Yamamoto), the free
# arm mirrored for the other side as the game does, only scaled uniformly and turned.
GOLEM_DROPPED = {"part29", "part39", "part30", "part32", "part15", "part17", "part18", "part19", "part20", "part21",
                 "part22", "part23", "part24", "part25", "part26", "part27"}
GOLEM_ARM = {"part02", "part08", "part01", "part09", "part31", "part10"}


def load_golem():
    allv, faces, cur = [], [], None
    for line in open(GOLEM, encoding="utf-8"):
        t = line.split()
        if not t:
            continue
        if t[0] == "o":
            cur = t[1]
        elif t[0] == "v":
            allv.append(Vector((float(t[1]), float(t[2]), float(t[3]))))
        elif t[0] == "f" and cur not in GOLEM_DROPPED:
            faces.append((cur, [int(q.split("/")[0]) - 1 for q in t[1:]]))
    bm = bmesh.new()

    def add(idx, mirror):
        vs = []
        for i in idx:
            p = allv[i]
            # file (x, y, z), faces -x  ->  Blender (z, x, y): faces -y, up z (a rotation; the winding is kept)
            q = Vector((p.z if not mirror else -p.z, p.x, p.y))
            vs.append(bm.verts.new(q))
        if mirror:
            vs.reverse()
        try:
            bm.faces.new(vs)
        except ValueError:
            pass
    for name, idx in faces:
        add(idx, False)
        if name in GOLEM_ARM:
            add(idx, True)
    zs = [v.co.z for v in bm.verts]
    s = GOLEM_H / (max(zs) - min(zs))
    rot = Matrix.Rotation(math.radians(GOLEM_TURN), 4, "Z")
    for v in bm.verts:
        v.co = rot @ ((v.co - Vector((0, 0, min(zs)))) * s)
    ob = new_object("golem", bm)
    materials(ob, ["golem"])
    return ob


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
            name = ob.data.materials[mi].name if mi < len(ob.data.materials) else "stone"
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
    cols = {"stone": (0.52, 0.48, 0.46, 1), "moss": (0.24, 0.42, 0.21, 1), "grass": (0.3, 0.6, 0.2, 1), "grass_dark": (0.2, 0.45, 0.18, 1), "tuft": (0.45, 0.75, 0.25, 1), "flower_a": (0.9, 0.5, 0.6, 1), "flower_b": (0.95, 0.85, 0.4, 1), "golem": (0.45, 0.42, 0.44, 1)}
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
    letters, total = build_letters()
    for ob in letters:
        ob.location.z -= SINK
    hill, crest = build_hill(total)
    tufts_ = build_tufts(crest)
    golem = load_golem()
    gx, gy = GOLEM_AT
    golem.location = Vector((gx, gy, hill_z(gx, gy, *crest) - 0.03))
    obs = letters + [hill, golem] + tufts_
    bpy.context.view_layer.update()  # matrix_world must carry the locations set above before export
    write_obj(os.path.join(OUT_DIR, "titulo-ladera.obj.txt"), obs,
              f"the title: HEART OF TELLUR (cap height 1, width {total:.3f}) sunk in a grassy slope, tufts and the golem; "
              "golem from Golem.obj.txt (\"Golem\" by Darwin Yamamoto, CC-BY 3.0)")
    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        preview(obs, "ladera", Vector((0, -17, -2.2)), Vector((0, 0, -2.4)), 70)


main()
