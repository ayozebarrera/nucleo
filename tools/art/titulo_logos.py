"""Heart of Tellur: five alternative logo builds for the trailer's closing card (design/arte/titulo.md, Notas).

Run headless (never with a window), one variant per run:
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 \
      -P tools/art/titulo_logos.py -- --variant N [--preview <dir>] [--seed N]

Writes Assets/Art/Models/Titulo/Resources/titulo-logo-N.obj.txt (the game's .obj.txt format, read by ObjLoader). The
game draws it with -nucleoTitleLogo N (TitleProps; its ramps, size and turn in Resources/titulo-logo-N.json). The title
players see (titulo-letras.obj.txt, tools/art/titulo_piedra.py) does not change.

  1 Two layers (the developer's idea): HEART and TELLUR stacked with no gap, one stone block; in front, over the seam,
    a dark basalt lozenge (the shape of the giant's heart in N3) with a raised lowercase "of" in the core's amber.
  2 Purification breaking through: the letters in dark corrupted basalt, split by jagged fractures through which an
    amber core inside each letter shines (the golem's light pushing the corruption out).
  3 Golem masonry: each letter is a few rough blocks held apart by amber light, like the golem's own body; moss on the
    tops; the A's crossbar is the heart itself, a faceted amber gem.
  4 The giants' inscription: the letters drawn in the script of the game's glyphs (square strokes, 45-degree corners)
    and carved as amber light into one mossy stone stele; the O of "OF" is the glyph "nucleo" from G9's mural.
  5 Chiselled crystal: angular letters whose every stroke is ridged like a cut gem (two facets, one lit, one in
    shade); HEART is amber crystal, "of" and TELLUR slate stone.

Axes as titulo_piedra.py (built x right, z up, front -y; written as OBJ x, z, -y). Cap height 1; each block is centred
on the origin and its size printed. Deterministic for a given --seed. Emits a file and a summary; it never judges.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import titulo_piedra as tp  # noqa: E402  (its main() only runs as a script)

ARGS = tp.ARGS
VARIANT = int(ARGS[ARGS.index("--variant") + 1]) if "--variant" in ARGS else 1
OUT = os.path.join(tp.OUT_DIR, f"titulo-logo-{VARIANT}.obj.txt")


def rng(tag):
    return random.Random(f"{tp.SEED}:v{VARIANT}:{tag}")


# ---------------------------------------------------------------------------------------------------------- mesh bits
def apply_bool(ob, cutter, op="DIFFERENCE", self_=False):
    m = ob.modifiers.new("b", "BOOLEAN")
    m.operation = op
    m.solver = "EXACT"
    m.object = cutter
    if self_:
        m.use_self = True
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier=m.name)
    ob.select_set(False)
    bpy.data.objects.remove(cutter, do_unlink=True)


def slab_bm(bm, poly, y0, y1, ox=0.0, oz=0.0, s=1.0):
    """A straight prism of a convex polygon from y0 (front) to y1 (back), into bm."""
    poly = tp.ccw(poly)
    back = [bm.verts.new(Vector((ox + x * s, y1, oz + z * s))) for x, z in poly]
    front = [bm.verts.new(Vector((ox + x * s, y0, oz + z * s))) for x, z in poly]
    bm.faces.new(list(reversed(back)))
    bm.faces.new(front)
    n = len(poly)
    for a in range(n):
        b = (a + 1) % n
        bm.faces.new([back[a], back[b], front[b], front[a]])


def slabs(name, polys, y0, y1, mats=("stone",)):
    bm = bmesh.new()
    for p in polys:
        slab_bm(bm, p, y0, y1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = tp.new_object(name, bm)
    tp.materials(ob, list(mats))
    return ob


def place(ob, sc, at, tilt, dy=0.0):
    """The same final transform as titulo_piedra.piece: scale, tilt about y, move to at = (x, z) (and dy in depth)."""
    ob.scale = (sc, sc, sc)
    ob.rotation_euler = (0.0, math.radians(tilt), 0.0)
    ob.location = (at[0], dy, at[1])
    bpy.context.view_layer.update()
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.select_set(False)
    return ob


def shift(ob, d):
    for v in ob.data.vertices:
        v.co += d
    ob.data.update()


def set_mat(ob, names, index=0):
    ob.data.materials.clear()
    tp.materials(ob, list(names))
    for f in ob.data.polygons:
        f.material_index = index


def seg_quad(a, b, w, ext=0.0):
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = Vector((-d.y, d.x)) * (w / 2)
    a2, b2 = a - d * ext, b + d * ext
    return [tuple(a2 - n), tuple(b2 - n), tuple(b2 + n), tuple(a2 + n)]


def piece_d(depth, *a, **k):
    """titulo_piedra.piece with its own slab depth."""
    keep = tp.DEPTH
    tp.DEPTH = depth
    try:
        return tp.piece(*a, **k)
    finally:
        tp.DEPTH = keep


def loose_parts(ob):
    """Lists of vertex indices, one per connected part."""
    me = ob.data
    adj = {i: set() for i in range(len(me.vertices))}
    for e in me.edges:
        a, b = e.vertices
        adj[a].add(b)
        adj[b].add(a)
    seen, parts = set(), []
    for i in adj:
        if i in seen:
            continue
        stack, part = [i], []
        seen.add(i)
        while stack:
            v = stack.pop()
            part.append(v)
            for u in adj[v]:
                if u not in seen:
                    seen.add(u)
                    stack.append(u)
        parts.append(part)
    return parts


def jostle(ob, r, turn, move, push, spread=0.0):
    """Each loose part of ob turned a little about its own centre and moved (and pushed `spread` away from the whole's
    centre, in the letter's plane): carved blocks held, not fused."""
    me = ob.data
    whole = sum((v.co for v in me.vertices), Vector()) / max(1, len(me.vertices))
    for part in loose_parts(ob):
        c = sum((me.vertices[i].co for i in part), Vector()) / len(part)
        rot = (Matrix.Rotation(math.radians(r.uniform(-turn, turn)), 3, "Y")
               @ Matrix.Rotation(math.radians(r.uniform(-turn, turn) * 0.6), 3, "X")
               @ Matrix.Rotation(math.radians(r.uniform(-turn, turn) * 0.6), 3, "Z"))
        off = Vector((r.uniform(-move, move), r.uniform(-push, push), r.uniform(-move, move)))
        out = Vector((c.x - whole.x, 0, c.z - whole.z))
        if out.length > 1e-4:
            off += out.normalized() * spread
        for i in part:
            v = me.vertices[i]
            v.co = c + rot @ (v.co - c) + off
    me.update()


def recentre(obs):
    """Moves every object so the block's bounding box is centred on the origin; returns (width, height)."""
    xs, zs = [], []
    for ob in obs:
        for v in ob.data.vertices:
            xs.append(v.co.x)
            zs.append(v.co.z)
    c = Vector(((min(xs) + max(xs)) / 2, 0, (min(zs) + max(zs)) / 2))
    for ob in obs:
        shift(ob, -c)
    return max(xs) - min(xs), max(zs) - min(zs)


# ---------------------------------------------------------------------------------------------------------- alphabets
def chunky(ch):
    """The title's heavy carved letters (titulo_piedra.wide_glyph): (width, polys, holes), x from 0."""
    return tp.wide_glyph(ch)


def lower(ch):
    """A small lowercase o and f for the plaque of variant 1 (x-height 0.6, the f rises to 1)."""
    s, sh = 0.22, 0.2
    if ch == "o":
        w = 0.62
        return w, [tp.octagon(0, 0, w, 0.62, 0.19)], [tp.octagon(s, sh, w - s, 0.62 - sh, 0.07)]
    if ch == "f":
        w = 0.52
        x0 = 0.1
        top = [(x0, 0.78), (x0 + s, 0.78), (x0 + s + 0.08, 1.0 - sh), (x0 + 0.12, 1.0)]
        return w, [rect_(x0, 0, x0 + s, 0.8), [(x0 + 0.1, 1.0 - sh), (w, 1.0 - sh), (w, 1.0), (x0 + 0.12, 1.0)], top,
                   rect_(0, 0.62 - sh, 0.42, 0.62)], []
    raise ValueError(ch)


def rect_(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


ANG_W = {"H": 0.78, "E": 0.62, "A": 0.8, "R": 0.74, "T": 0.76, "O": 0.8, "F": 0.6, "L": 0.58, "U": 0.76}


def angular(ch):
    """Centrelines (inner box 0..1 both ways) of the angular script: straight strokes, 45-degree corners."""
    c = 0.26
    if ch == "H":
        return [[(0, 0), (0, 1)], [(1, 0), (1, 1)], [(0, 0.5), (1, 0.5)]]
    if ch == "E":
        return [[(1, 1), (0, 1), (0, 0), (1, 0)], [(0, 0.52), (0.82, 0.52)]]
    if ch == "A":
        return [[(0, 0), (0, 0.62), (0.38, 1), (0.62, 1), (1, 0.62), (1, 0)], [(0, 0.42), (1, 0.42)]]
    if ch == "R":
        return [[(0, 0), (0, 1), (1 - c, 1), (1, 1 - c * 0.9), (1, 0.5 + c * 0.9), (1 - c, 0.5), (0, 0.5)],
                [(0.42, 0.5), (1, 0)]]
    if ch == "T":
        return [[(0, 1), (1, 1)], [(0.5, 1), (0.5, 0)]]
    if ch == "O":
        return [[(c, 0), (1 - c, 0), (1, c), (1, 1 - c), (1 - c, 1), (c, 1), (0, 1 - c), (0, c), (c, 0)]]
    if ch == "F":
        return [[(1, 1), (0, 1), (0, 0)], [(0, 0.5), (0.78, 0.5)]]
    if ch == "L":
        return [[(0, 1), (0, 0), (1, 0)]]
    if ch == "U":
        return [[(0, 1), (0, c), (c, 0), (1 - c, 0), (1, c), (1, 1)]]
    if ch == "@":  # the glyph "nucleo" (GlyphArt sign 3): an octagon ring around its core (a dot)
        return [[(c, 0), (1 - c, 0), (1, c), (1, 1 - c), (1 - c, 1), (c, 1), (0, 1 - c), (0, c), (c, 0)],
                [(0.5, 0.5), (0.5, 0.5)]]
    raise ValueError(ch)


def angular_lines(ch, w):
    """Centrelines of ch in a cap-height-1 cell of its width (stroke w): (cell width, polylines)."""
    W = ANG_W.get(ch, 0.8)
    m = lambda u, v: (w / 2 + u * (W - w), w / 2 + v * (1 - w))
    return W, [[m(u, v) for u, v in line] for line in angular(ch)]


def stroke_polys(lines, w):
    """Flat strokes: a quad per segment (free ends square, flush with the cell) and an octagonal knuckle at each inner
    joint (chamfered outer corners). A line of one repeated point is a dot: a small diamond."""
    polys = []
    for line in lines:
        if len(line) == 2 and Vector(line[0]) == Vector(line[1]):
            x, y = line[0]
            d = w * 0.85
            polys.append([(x, y - d), (x + d, y), (x, y + d), (x - d, y)])
            continue
        closed = Vector(line[0]) == Vector(line[-1])
        n = len(line) - 1
        for i in range(n):
            a, b = Vector(line[i]), Vector(line[i + 1])
            d = (b - a).normalized()
            e0 = w / 2 if (i == 0 and not closed) else 0.0
            e1 = w / 2 if (i == n - 1 and not closed) else 0.0
            nn = Vector((-d.y, d.x)) * (w / 2)
            a2, b2 = a - d * e0, b + d * e1
            polys.append([tuple(a2 - nn), tuple(b2 - nn), tuple(b2 + nn), tuple(a2 + nn)])
        inner = line[:-1] if closed else line[1:-1]
        for p in inner:
            polys.append(tp.octagon(p[0] - w / 2, p[1] - w / 2, p[0] + w / 2, p[1] + w / 2, w * 0.3))
    return polys


def mitres(line, w):
    """Per segment of a polyline, how far to run each end past its point so neighbours meet in a clean mitre (w/2 *
    tan(turn/2)); free ends run w/2 past their point (a square end, flush with the cell). Closed lines (first point = last) mitre at the seam too."""
    closed = len(line) > 2 and Vector(line[0]) == Vector(line[-1])
    n = len(line) - 1
    dirs = [(Vector(line[i + 1]) - Vector(line[i])).normalized() for i in range(n)]

    def ext(d0, d1):
        turn = d0.angle(d1, 0.0)
        return w / 2 * math.tan(min(turn, math.radians(100)) / 2)

    out = []
    for i in range(n):
        e0 = ext(dirs[i - 1], dirs[i]) if (i > 0 or closed) else w / 2
        e1 = ext(dirs[i], dirs[(i + 1) % n]) if (i < n - 1 or closed) else w / 2
        out.append((e0, e1))
    return out


def ridge_bm(bm, a, b, w, y_front, y_back, rise, ext):
    """A stroke as a ridged prism: flat back, straight sides, and a hip roof (two long facets meeting at a spine, two
    triangular ends) rising `rise` in front of y_front."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = Vector((-d.y, d.x)) * (w / 2)
    e0, e1 = ext if isinstance(ext, tuple) else (ext, ext)
    a2, b2 = a - d * e0, b + d * e1
    q = [a2 - n, b2 - n, b2 + n, a2 + n]
    L = (b2 - a2).length
    k = min(w / 2, L / 2 - 1e-3)
    r1, r2 = a2 + d * k, b2 - d * k
    V = lambda p, y: bm.verts.new(Vector((p.x, y, p.y)))
    back = [V(p, y_back) for p in q]
    base = [V(p, y_front) for p in q]
    s1, s2 = V(r1, y_front - rise), V(r2, y_front - rise)
    bm.faces.new(list(reversed(back)))
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new([back[i], back[j], base[j], base[i]])
    bm.faces.new([base[0], base[1], s2, s1])
    bm.faces.new([base[1], base[2], s2])
    bm.faces.new([base[2], base[3], s1, s2])
    bm.faces.new([base[3], base[0], s1])


# ---------------------------------------------------------------------------------------------------------- layout
def layout(lines, gap, lead, jitter=(1.2, 0.015, 0.025), widths=None):
    """Lines of (word, scale, cell(ch) -> width) stacked and centred: per letter (ch, k, x of the cell's left, base z,
    scale, tilt, rng, line index). `lead` is the gap between lines (0: touching)."""
    widths = widths or {}
    rows = []
    for word, scale, cellw in lines:
        rows.append((word, scale, cellw, sum(cellw(ch) for ch in word) * scale + gap * scale * (len(word) - 1)))
    height = sum(r[1] for r in rows) + lead * (len(rows) - 1)
    out, top, k = [], height / 2, 0
    for li, (word, scale, cellw, wl) in enumerate(rows):
        base = top - scale
        x = -wl / 2
        for i, ch in enumerate(word):
            if i:
                x += gap * scale
            r = rng(f"L{k}")
            tilt = r.uniform(-jitter[0], jitter[0])
            sc = scale * (1 + r.uniform(-jitter[2], jitter[2]))
            z = base + r.uniform(-jitter[1], jitter[1]) * scale
            out.append((ch, k, x, z, sc, tilt, r, li, cellw(ch) * scale))
            x += cellw(ch) * scale
            k += 1
        top = base - lead
    return out, height


def stone_finish(ob, r, scale, moss=True, chips=(1, 3)):
    tp.flatten(ob)
    tp.rough_bevel(ob, r, 0.018 * scale)
    tp.chisel(ob, r, r.randint(*chips), max(scale, 0.7))
    tp.flatten(ob)
    if moss:
        top = max(v.co.z for v in ob.data.vertices)
        tp.assign_moss(ob, r.randint(0, 999), min_z=top - tp.MOSS_BAND * max(scale, 0.7))


def chunky_letter(name, ch, x, z, sc, tilt, r, depth=tp.DEPTH, mats=("stone", "moss"), drop=None):
    w, polys, holes = chunky(ch)
    if drop is not None:
        polys = [p for i, p in enumerate(polys) if i not in drop]
    polys = [[(px - w / 2, py) for px, py in p] for p in polys]
    holes = [[(px - w / 2, py) for px, py in p] for p in holes]
    ob = piece_d(depth, name, polys, r.uniform(*tp.CHAMFER), sc, (x + w * sc / 2, z), tilt, mats=mats, holes=holes)
    return ob, w, polys, holes


def core_of(name, polys, holes, w, x, z, sc, tilt, depth, margin, mats=("glow",)):
    """A thinner amber core inside a letter (its outline shrunk by margin, its counters grown), seen only through the
    letter's cracks and joints."""
    ins = [tp.inset(tp.ccw(p), margin) for p in polys]
    grown = [tp.inset(tp.ccw(h), -margin) for h in holes]
    return piece_d(depth, name, ins, 0.002, sc, (x + w * sc / 2, z), tilt, mats=mats, holes=grown)


# ---------------------------------------------------------------------------------------------------------- variants
SEAM = 0.07  # variant 1: HEART sits on TELLUR, only a hairline between them so the two words still part


def v1():
    """Two layers: HEART on TELLUR with no gap; a basalt lozenge with a raised amber "of" in front of the seam."""
    width = tp.line_width("TELLUR", 1.0)
    s_heart = width / tp.line_width("HEART", 1.0)
    cw = lambda ch: chunky(ch)[0]
    letters, height = layout([("HEART", s_heart, cw), ("TELLUR", 1.0, cw)], tp.GAP, SEAM, jitter=(1.2, 0.0, 0.0))
    obs = []
    for ch, k, x, z, sc, tilt, r, li, _ in letters:
        ob, *_ = chunky_letter(f"L{k:02d}_{ch}", ch, x, z, sc, tilt, r)
        stone_finish(ob, r, sc)
        obs.append(ob)
    seam = height / 2 - s_heart - SEAM / 2  # between HEART's base and TELLUR's top
    front = -tp.DEPTH / 2
    # the plaque: a long hexagon (the giant's heart lozenge laid on its side), dark basalt, its own thick chamfer
    pw, ph = 1.5, 0.66
    hexa = [(-pw / 2, 0), (-pw / 2 + 0.26, -ph / 2), (pw / 2 - 0.26, -ph / 2), (pw / 2, 0), (pw / 2 - 0.26, ph / 2),
            (-pw / 2 + 0.26, ph / 2)]
    pdepth = 0.24
    plaque = piece_d(pdepth, "P_plaque", [hexa], 0.07, 1.0, (0.0, seam), 0.0, mats=("plaque",))
    shift(plaque, Vector((0, front - 0.14 - pdepth / 2, 0)))
    tp.flatten(plaque)
    tp.rough_bevel(plaque, rng("plq"), 0.012)
    obs.append(plaque)
    # "of": raised amber letters on the plaque's face
    sc = 0.44
    wo, wf = lower("o")[0], lower("f")[0]
    gap = 0.05
    tw = (wo + gap + wf) * sc
    x = -tw / 2
    pfront = front - 0.14 - pdepth
    for ch, wch in (("o", wo), ("f", wf)):
        w, polys, holes = lower(ch)
        polys = [[(px - w / 2, py) for px, py in p] for p in polys]
        holes = [[(px - w / 2, py) for px, py in p] for p in holes]
        ob = piece_d(0.1, f"P_{ch}", polys, 0.025, sc, (x + w * sc / 2, seam - 0.62 * sc / 2), 0.0, mats=("glow",),
                     holes=holes)
        shift(ob, Vector((0, pfront - 0.1 * sc / 2 + 0.005, 0)))
        tp.flatten(ob)
        obs.append(ob)
        x += (wch + gap) * sc
    return obs


def crack_cutter(name, r, bbox, w, n_cracks):
    """Jagged fracture lines across a letter's cell (local coords), as one self-overlapping cutter: short zigzag steps,
    widest in the middle and thinning to the ends, like stone split from inside."""
    x0, z0, x1, z1 = bbox
    polys = []
    for c in range(n_cracks):
        if c == 0:  # across, left to right, wandering
            steps = 6
            p = [(x0 - 0.12, r.uniform(0.3, 0.7))]
            for i in range(1, steps + 1):
                p.append((x0 - 0.12 + (x1 - x0 + 0.24) * i / steps, min(0.88, max(0.12, p[-1][1] + r.uniform(-0.2, 0.2)))))
        else:  # slanting down from the top edge
            steps = 5
            xs = r.uniform(x0 + 0.1, x1 - 0.1)
            lean = r.choice([-1, 1]) * r.uniform(0.25, 0.45)
            p = [(xs, 1.12)]
            for i in range(1, steps + 1):
                p.append((xs + lean * i / steps + r.uniform(-0.08, 0.08), 1.12 - 0.62 * i / steps))
        for i in range(len(p) - 1):
            t = (i + 0.5) / (len(p) - 1)
            wi = w * (0.45 + 0.8 * math.sin(math.pi * t)) * r.uniform(0.85, 1.15)
            polys.append(seg_quad(p[i], p[i + 1], wi, ext=wi / 2))
    return slabs(name, polys, -2, 2)


def v2():
    """Purification through corruption: dark basalt letters split by fractures, an amber core inside."""
    width = tp.line_width("TELLUR", 1.0)
    s_heart = width / tp.line_width("HEART", 1.0)
    cw = lambda ch: chunky(ch)[0]
    letters, _ = layout([("HEART", s_heart, cw), ("OF", tp.OF_SCALE, cw), ("TELLUR", 1.0, cw)], tp.GAP, tp.LEAD)
    obs = []
    for ch, k, x, z, sc, tilt, r, li, _ in letters:
        ob, w, polys, holes = chunky_letter(f"L{k:02d}_{ch}", ch, x, z, sc, tilt, r, mats=("stone",))
        tp.flatten(ob)
        tp.rough_bevel(ob, r, 0.018 * sc)
        tp.chisel(ob, r, r.randint(1, 2), max(sc, 0.7))
        cut = crack_cutter(f"C{k}", r, (-w / 2, 0, w / 2, 1), 0.08, 1 if (li == 1 or r.random() < 0.35) else 2)
        place(cut, sc, (x + w * sc / 2, z), tilt)
        apply_bool(ob, cut, self_=True)
        tp.flatten(ob)
        jostle(ob, r, 1.2, 0.004 * sc, 0.015 * sc)
        obs.append(ob)
        obs.append(core_of(f"K{k:02d}", polys, holes, w, x, z, sc, tilt, tp.DEPTH * 0.7, 0.035))
    return obs


def v3():
    """Golem masonry: letters of a few rough blocks held apart by amber light; the A's crossbar is the heart gem."""
    width = tp.line_width("TELLUR", 1.0)
    s_heart = width / tp.line_width("HEART", 1.0)
    cw = lambda ch: chunky(ch)[0]
    letters, _ = layout([("HEART", s_heart, cw), ("OF", tp.OF_SCALE, cw), ("TELLUR", 1.0, cw)], tp.GAP * 1.4,
                        tp.LEAD * 1.2, jitter=(2.0, 0.025, 0.03))
    obs = []
    for ch, k, x, z, sc, tilt, r, li, _ in letters:
        gem = ch == "A" and li == 0
        ob, w, polys, holes = chunky_letter(f"L{k:02d}_{ch}", ch, x, z, sc, tilt, r, drop={3} if gem else None)
        tp.flatten(ob)
        tp.rough_bevel(ob, r, 0.03 * sc)
        # joints: one cut across (breaks the stems) and one steep cut (breaks the bars), straight like masonry
        polys_c = []
        # (the across cut stays clear of the crossbars, 0.3-0.67, so every letter keeps its shape)
        y = r.uniform(0.17, 0.27) if r.random() < 0.7 else r.uniform(0.74, 0.8)
        a = r.uniform(-0.05, 0.05)
        polys_c.append(seg_quad((-w, y - a), (w, y + a), 0.09))
        if li != 1 and w > 0.6:
            xc = r.choice([-1, 1]) * r.uniform(0.08, 0.2)
            polys_c.append(seg_quad((xc - 0.1, 1.3), (xc + 0.1, -0.3), 0.09))
        for ci, pc in enumerate(polys_c):  # one plain cut at a time (a self-overlapping cutter lost whole blocks)
            cut = slabs(f"C{k}_{ci}", [pc], -2, 2)
            place(cut, sc, (x + w * sc / 2, z), tilt)
            apply_bool(ob, cut)
        tp.flatten(ob)
        tp.chisel(ob, r, r.randint(2, 4), max(sc, 0.7))
        tp.flatten(ob)
        jostle(ob, r, 3.0, 0.01 * sc, 0.06 * sc, spread=0.02 * sc)
        top = max(v.co.z for v in ob.data.vertices)
        tp.assign_moss(ob, k, min_z=top - tp.MOSS_BAND * max(sc, 0.7))
        obs.append(ob)
        core_polys = [p for i, p in enumerate(polys)]
        obs.append(core_of(f"K{k:02d}", core_polys, holes, w, x, z, sc, tilt, tp.DEPTH * 0.42, 0.02))
        if gem:
            obs.append(heart_gem(f"G{k:02d}", w, x, z, sc))
    return obs


def heart_gem(name, w, x, z, sc):
    """The A's crossbar: a faceted amber gem standing proud of the stone (a hip-roofed hexagon)."""
    S, SH = tp.S, tp.SH
    y0, y1 = 0.26, 0.26 + SH * 1.15
    yc = (y0 + y1) / 2
    hexa = [(-w / 2 + S * 0.15, yc), (-w / 2 + S * 0.75, y0), (w / 2 - S * 0.75, y0), (w / 2 - S * 0.15, yc),
            (w / 2 - S * 0.75, y1), (-w / 2 + S * 0.75, y1)]
    bm = bmesh.new()
    front, back = -tp.DEPTH / 2 - 0.06, tp.DEPTH / 4
    V = lambda p, y: bm.verts.new(Vector((p[0], y, p[1])))
    bk = [V(p, back) for p in hexa]
    rim = [V(p, front) for p in hexa]
    s1, s2 = V((hexa[1][0] + 0.04, yc), front - 0.16), V((hexa[2][0] - 0.04, yc), front - 0.16)
    bm.faces.new(list(reversed(bk)))
    for i in range(6):
        j = (i + 1) % 6
        bm.faces.new([bk[i], bk[j], rim[j], rim[i]])
    bm.faces.new([rim[0], rim[1], s1])
    bm.faces.new([rim[1], rim[2], s2, s1])
    bm.faces.new([rim[2], rim[3], s2])
    bm.faces.new([rim[3], rim[4], s2])
    bm.faces.new([rim[4], rim[5], s1, s2])
    bm.faces.new([rim[5], rim[0], s1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = tp.new_object(name, bm)
    tp.materials(ob, ["gem"])
    return place(ob, sc, (x + w * sc / 2, z), 0.0)


def inset_var(poly, ds):
    """Convex polygon (counter-clockwise) with edge k moved inwards by ds[k]."""
    n = len(poly)
    lines = []
    for k in range(n):
        a, b = Vector(poly[k]), Vector(poly[(k + 1) % n])
        e = (b - a).normalized()
        lines.append((a + Vector((-e.y, e.x)) * ds[k], e))
    out = []
    for k in range(n):
        p1, d1 = lines[k - 1]
        p2, d2 = lines[k]
        den = d1.x * d2.y - d1.y * d2.x
        t = ((p2.x - p1.x) * d2.y - (p2.y - p1.y) * d2.x) / den if abs(den) > 1e-6 else 0.0
        q = p1 + d1 * t
        out.append((q.x, q.y))
    return out


def hewn_stele(name, outline, depth, r):
    """A hewn stone: flat back and sides, a broad shallow bevel along the top and bottom edges (lit and shaded bands)
    and a narrow one at the sides, and one flat face for the inscription."""
    outline = tp.ccw(outline)
    n = len(outline)
    ds, deep = [], 0.13
    for k in range(n):
        a, b = Vector(outline[k]), Vector(outline[(k + 1) % n])
        e = (b - a).normalized()
        ds.append(r.uniform(0.26, 0.34) if abs(e.x) > 0.75 else r.uniform(0.08, 0.12))
    face = inset_var(outline, ds)
    bm = bmesh.new()
    V = lambda p, y: bm.verts.new(Vector((p[0], y, p[1])))
    back = [V(p, depth / 2) for p in outline]
    rim = [V(p, -depth / 2 + deep) for p in outline]
    fr = [V(p, -depth / 2) for p in face]
    bm.faces.new(list(reversed(back)))
    bm.faces.new(fr)
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new([back[k], back[j], rim[j], rim[k]])
        bm.faces.new([rim[k], rim[j], fr[j], fr[k]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = tp.new_object(name, bm)
    tp.materials(ob, ["stone", "moss"])
    return ob, min(ds)


def fold(ob, a, b, k):
    """Splits the stone along the vertical-ish line a-b (x, z) and turns the part right of it back a little (k metres of
    depth per metre from the line): the face becomes two hewn planes catching the light differently."""
    a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
    d = (b - a).normalized()
    n = Vector((-d.z, 0, d.x))  # in the x-z plane, perpendicular to the line
    if n.x < 0:
        n = -n
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=a, plane_no=n)
    for v in bm.verts:
        s = (v.co - a).dot(n)
        if s > 0 and v.co.y < 0:
            v.co.y += s * k
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()


def v4():
    """The giants' inscription: angular glyph-script letters carved as amber light into one hewn, mossy stele."""
    sw = 0.19
    cw = lambda ch: ANG_W.get(ch, 0.8)
    letters, height = layout([("HEART", 1.0, cw), ("OF", 0.62, cw), ("TELLUR", 1.0, cw)], 0.15, 0.24,
                             jitter=(0.0, 0.0, 0.0))
    # the O of OF is the glyph "nucleo"
    letters = [(("@" if (li == 1 and ch == "O") else ch), k, x, z, sc, tilt, r, li, cwid)
               for ch, k, x, z, sc, tilt, r, li, cwid in letters]
    xs = [l[2] for l in letters] + [l[2] + l[8] for l in letters]
    tw = max(xs) - min(xs)
    heart_w = max(l[2] + l[8] for l in letters if l[7] == 0) - min(l[2] for l in letters if l[7] == 0)
    r = rng("stele")
    H = height / 2 + 0.42
    Wb, Wt = tw / 2 + 0.62, heart_w / 2 + 0.32  # a monolith: wider at the foot, narrowing up to a broken peak
    outline = [(-Wb + 0.2, -H), (Wb - 0.25, -H - 0.03), (Wb + 0.02, -H + 0.22), (Wt + 0.02, H - 0.42),
               (Wt - 0.45, H + 0.12), (-0.45, H + 0.62), (-Wt + 0.25, H + 0.3), (-Wt - 0.04, H - 0.3), (-Wb, -H + 0.16)]
    depth = 0.55
    stele, _ = hewn_stele("Stele", outline, depth, r)
    breaks = (((Wt + 0.05, H - 0.2), 0.7, (0.3, 0.5, 0.62)), ((-Wb - 0.02, -H + 0.02), 0.55, (0.2, -0.4, 0.8)))

    def knock(ob):
        # broken: a corner of the crown and a bite of the foot knocked off (flat cleavage planes)
        for (cx, cz), size, rot in breaks:
            cbm = bmesh.new()
            bmesh.ops.create_cube(cbm, size=size)
            cut = tp.new_object("Break", cbm)
            cut.location = (cx, -depth * 0.2, cz)
            cut.rotation_euler = rot
            bpy.context.view_layer.update()
            apply_bool(ob, cut)

    knock(stele)
    front = -depth / 2
    polys = []
    for ch, k, x, z, sc, tilt, rr, li, cwid in letters:
        _, lines = angular_lines(ch, sw)
        for p in stroke_polys(lines, sw):
            polys.append([(x + px * sc, z + py * sc) for px, py in p])
    # two fractures run through the stone from its edges, lit by the same light as the letters
    cracks = []
    for pts, wc in (([(-Wt * 0.55, H + 0.4), (-Wt * 0.5, H * 0.66), (-Wt * 0.64, H * 0.34), (-Wt * 0.54, 0.05)], 0.11),
                    ([(Wb + 0.3, -H * 0.42), (Wb * 0.86, -H * 0.5), (Wb * 0.78, -H * 0.38), (Wb * 0.64, -H * 0.55),
                      (Wb * 0.54, -H * 0.66)], 0.1)):
        for i in range(len(pts) - 1):
            t = i / max(1, len(pts) - 2)
            ww = wc * (1.0 - 0.55 * t)
            cracks.append(seg_quad(pts[i], pts[i + 1], ww, ext=ww / 2))
    cutter = slabs("Cut", polys + cracks, front - 1, front + 0.17)
    apply_bool(stele, cutter, self_=True)
    tp.chisel(stele, r, 7, 1.6)
    tp.flatten(stele)
    inlay = slabs("Inlay", [tp.inset(tp.ccw(outline), 0.2)], front + 0.12, front + 0.25, mats=("glow",))
    knock(inlay)
    crown = sorted([p for p in outline if p[1] > H * 0.5], key=lambda p: p[0])
    return [stele, inlay, moss_cap("Moss", crown, (crown[0][0] + 0.1, Wt - 0.55), r, front, -front - 0.05)]


def moss_cap(name, crown, x_range, r, front, back):
    """A cushion of moss on a stone's crown: ragged pads along the top edge (crown: (x, z) points of the outline's top,
    left to right), spilling over the front edge in a few pointed drips."""
    def ztop(x):
        for (xa, za), (xb, zb) in zip(crown, crown[1:]):
            if xa <= x <= xb:
                return za + (zb - za) * (x - xa) / max(xb - xa, 1e-6)
        return crown[0][1] if x < crown[0][0] else crown[-1][1]

    polys = []
    x = x_range[0]
    while x < x_range[1] - 0.06:
        wdt = min(r.uniform(0.25, 0.55), x_range[1] - x)
        za, zb = ztop(x), ztop(x + wdt)
        ta, tb = r.uniform(0.04, 0.09), r.uniform(0.04, 0.09)
        polys.append([(x, za - 0.05), (x + wdt, zb - 0.05), (x + wdt, zb + tb), (x + wdt * 0.5, (za + zb) / 2 + max(ta, tb) + 0.02),
                      (x, za + ta)])
        if r.random() < 0.5:  # a drip
            dw = r.uniform(0.08, 0.16)
            dl = r.uniform(0.1, 0.24)
            dx = x + r.uniform(0.02, max(0.03, wdt - dw))
            z = ztop(dx + dw / 2) - 0.02
            polys.append([(dx, z), (dx + dw, z), (dx + dw, z - dl * 0.6), (dx + dw * 0.5, z - dl), (dx, z - dl * 0.6)])
        x += wdt * r.uniform(0.8, 0.95)
    bm = bmesh.new()
    for p in polys:
        slab_bm(bm, p, front - 0.035, back)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = tp.new_object(name, bm)
    tp.materials(ob, ["moss"])
    return ob


def v5():
    """Chiselled crystal: ridged angular strokes; HEART amber crystal, "of" and TELLUR slate."""
    sw = 0.25
    cw = lambda ch: ANG_W.get(ch, 0.8) * 1.08
    width = sum(cw(c) for c in "TELLUR") + 0.1 * 5
    w_heart = sum(cw(c) for c in "HEART") + 0.1 * 4
    s_heart = width / w_heart
    letters, _ = layout([("HEART", s_heart, cw), ("OF", 0.6, cw), ("TELLUR", 1.0, cw)], 0.1, 0.16,
                        jitter=(1.0, 0.0, 0.0))
    obs = []
    depth = 0.42
    for ch, k, x, z, sc, tilt, r, li, cwid in letters:
        Wc = cw(ch)
        _, lines = angular_lines(ch, sw)
        lines = [[(px * 1.08 - Wc / 2, py) for px, py in line] for line in lines]
        bm = bmesh.new()
        for line in lines:
            for i, ext in enumerate(mitres(line, sw)):
                ridge_bm(bm, line[i], line[i + 1], sw, -depth / 2, depth / 2, sw * 0.42, ext)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        parts = tp.new_object(f"L{k:02d}_{ch}", bm)
        # fuse the ridged strokes (an exact self-union: the mitres become real valley creases)
        px, pz = lines[0][0]  # a speck inside the first stroke: the union's target, swallowed by it
        ob = slabs(f"L{k:02d}_{ch}_base", [[(px - 0.001, pz - 0.001), (px + 0.001, pz - 0.001), (px + 0.001, pz + 0.001)]],
                   -0.001, 0.001)
        apply_bool(ob, parts, op="UNION", self_=True)
        mat = "crystal" if li == 0 else "stone"
        set_mat(ob, [mat])
        place(ob, sc, (x + Wc * sc / 2, z), tilt)
        tp.flatten(ob, 0.5)
        obs.append(ob)
    return obs


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obs = {1: v1, 2: v2, 3: v3, 4: v4, 5: v5}[VARIANT]()
    bpy.context.view_layer.update()
    w, h = recentre(obs)
    tp.write_obj(OUT, obs, f"title logo variant {VARIANT} (cap height 1, block {w:.3f} x {h:.3f}, centred on the origin)")
    print(f"[titulo_logos] variant {VARIANT}: block {w:.3f} x {h:.3f}")
    if tp.PREVIEW:
        os.makedirs(tp.PREVIEW, exist_ok=True)
        tp.preview(obs, f"logo-{VARIANT}", Vector((3.2, -16, -2.4)), Vector((0, 0, 0)), 70)


main()
