#!/usr/bin/env python3
"""Kenney Fantasy Town Kit 2.0 (CC0) -> Assets/Art/Models/KenneyTown/*.obj.txt for El Pueblo (the prologue).

The kit colours every model from one texture atlas (colormap.png). Nucleo recolours models from the biome palette by
material name, so each face is sampled once in the atlas and put in a material group by the nearest swatch:
  town_wood  town_woodLight  town_plaster  town_stone  town_dark  town_roof  town_glass  town_glow  town_green  town_cloth
Single props are converted as they are; the houses are composed here from the kit's 1 m modules (walls, windows, doors,
roofs, chimneys) into whole buildings, each different (width, floors, ground floor of stone or timber, which openings,
roof height, chimney), so no two houses in a street are copies.

Usage: python3 -I tools/art/kenney_town.py <kit folder with "Models/OBJ format"> <out folder>
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from png_min import read_png  # noqa: E402

SWATCH = {
    "town_wood": ["b06041", "9a5942", "c58262"],
    "town_woodLight": ["eeba88", "f2bf99", "f1976c"],
    "town_plaster": ["fde4c7", "ffffff", "f1d0b1"],
    "town_stone": ["a0a8c9", "868ba1", "4f5260"],
    "town_dark": ["38383d", "000000"],
    "town_roof": ["cf534f", "c3495c"],
    "town_glass": ["d0e8ff", "6794d9"],
    "town_glow": ["ffc044", "ff7e44"],
    "town_green": ["51b985", "61cb8b", "51b296"],
    "town_cloth": ["a878e8", "f378f0"],
}
REF = [(tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)), m) for m, hs in SWATCH.items() for h in hs]

PROPS = ["cart", "cart-high", "lantern", "wheel", "fence", "fence-broken", "stall", "stall-bench", "stall-stool",
         "banner-red", "banner-green", "chimney", "planks", "poles", "pillar-stone", "pillar-wood", "tree-high-crooked",
         "tree-crooked", "hedge", "rock-large", "rock-wide", "fountain-round", "wall-broken", "wall-wood-broken"]


def load_obj(path):
    v, vt, faces = [], [], []
    for line in open(path):
        p = line.split()
        if not p:
            continue
        if p[0] == "v":
            v.append(tuple(float(x) for x in p[1:4]))
        elif p[0] == "vt":
            vt.append((float(p[1]), float(p[2])))
        elif p[0] == "f":
            idx = [q.split("/") for q in p[1:]]
            faces.append([(int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1) for a in idx])
    return v, vt, faces


class Atlas:
    def __init__(self, png):
        self.w, self.h, self.rows = read_png(png)

    def material(self, uvs):
        u = sum(a for a, _ in uvs) / len(uvs)
        t = sum(b for _, b in uvs) / len(uvs)
        x = min(self.w - 1, max(0, int((u % 1.0) * self.w)))
        y = min(self.h - 1, max(0, int((1.0 - (t % 1.0)) * self.h)))
        c = self.rows[y][x][:3]
        return min(REF, key=lambda r: sum((r[0][i] - c[i]) ** 2 for i in range(3)))[1]


class Mesh:
    """Triangles grouped by material, in OBJ space (right-handed, y up, the camera-facing side is +z)."""
    def __init__(self):
        self.groups = {}
        self.notes = []

    def add(self, src, atlas, rot=0.0, offset=(0, 0, 0), scale=(1, 1, 1), remap=None):
        v, vt, faces = src
        added = []
        c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
        for f in faces:
            uvs = [vt[t] for _, t in f if t >= 0] or [(0.5, 0.5)]
            m = atlas.material(uvs)
            if remap:
                m = remap.get(m, m)
            pts = []
            for i, _ in f:
                x, y, z = v[i]
                x, y, z = x * scale[0], y * scale[1], z * scale[2]
                pts.append((x * c + z * s + offset[0], y + offset[1], -x * s + z * c + offset[2]))
            self.groups.setdefault(m, []).append(pts)
            added += pts
        return added

    def write(self, path, name):
        out, verts = [f"# {name}: Kenney Fantasy Town Kit 2.0 (CC0, www.kenney.nl), regrouped by colour for Nucleo",
                      f"o {name}"] + self.notes, []
        body = []
        for m in sorted(self.groups):
            body.append(f"usemtl {m}")
            for pts in self.groups[m]:
                ids = []
                for p in pts:
                    verts.append(p)
                    ids.append(len(verts))
                body.append("f " + " ".join(str(i) for i in ids))
        out += ["v %.4f %.4f %.4f" % p for p in verts] + body
        open(path, "w").write("\n".join(out) + "\n")


def opening(src, n=40):
    """The hole of a window or door module (module space: the wall stands in the y-z plane). Faces facing +-x are
    rasterised on an n x n grid; the empty cells connected to the middle column make the hole. (z0, z1, y0, y1, x)
    or None."""
    v, _, faces = src
    xs = [p[0] for p in v]; ys = [p[1] for p in v]; zs = [p[2] for p in v]
    z0, z1, y0, y1 = min(zs), max(zs), min(ys), max(ys)
    cov = [[False] * n for _ in range(n)]
    for f in faces:
        pts = [v[i] for i, _ in f]
        a, b, c = pts[0], pts[1], pts[2]
        ux, uy, uz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
        wx, wy, wz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
        nx, ny, nz = uy * wz - uz * wy, uz * wx - ux * wz, ux * wy - uy * wx
        ln = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
        if abs(nx) / ln < 0.9:
            continue
        poly = [(p[2], p[1]) for p in pts]
        for j in range(n):
            py = y0 + (j + 0.5) / n * (y1 - y0)
            for i in range(n):
                pz = z0 + (i + 0.5) / n * (z1 - z0)
                inside = False
                for k in range(len(poly)):
                    (az, ay), (bz, by) = poly[k], poly[(k + 1) % len(poly)]
                    if (ay > py) != (by > py) and pz < (bz - az) * (py - ay) / (by - ay) + az:
                        inside = not inside
                if inside:
                    cov[j][i] = True
    # the hole: the box of every empty cell away from the module's rim (mullions and bars inside it stay in front)
    seen = [(j, i) for j in range(2, n - 2) for i in range(2, n - 2) if not cov[j][i]]
    if len(seen) < 6:
        return None
    js = [j for j, _ in seen]; is_ = [i for _, i in seen]
    # just inside the wall's back face, so frames, mullions and shutters stay in front of the pane
    return (z0 + min(is_) / n * (z1 - z0), z0 + (max(is_) + 1) / n * (z1 - z0),
            y0 + min(js) / n * (y1 - y0), y0 + (max(js) + 1) / n * (y1 - y0), min(xs) + 0.02)


def pane(m, src, group, rot, offset, figure=None):
    """Fills a module's hole with a two-sided flat pane of `group`. A lit pane (town_glow) is a window of home light
    (design/arte/pueblo.md, section 5): amber glass behind a dark frame and cross (town_dark, just in front of the
    glass), a small warm glint on the sill outside (town_sill). `figure` puts a dark shape behind the glass: "curtain"
    (half drawn) or "head" (someone at the window)."""
    h = opening(src)
    if h is None:
        return
    z0, z1, y0, y1, x = h
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))

    def put(g, x_, ya, yb, za, zb):
        quad = [(x_, ya, za), (x_, yb, za), (x_, yb, zb), (x_, ya, zb)]
        pts = [(px * c + pz * s + offset[0], py + offset[1], -px * s + pz * c + offset[2]) for px, py, pz in quad]
        m.groups.setdefault(g, []).append(pts)
        m.groups[g].append(list(reversed(pts)))

    put(group, x, y0, y1, z0, z1)
    if group != "town_glow":
        return
    w, hh = z1 - z0, y1 - y0
    bar = max(0.05, min(w, hh) * 0.12)
    xf = x + 0.03                                   # frame and cross: in front of the glass, inside the reveal
    put("town_dark", xf, y0, y0 + bar, z0, z1); put("town_dark", xf, y1 - bar, y1, z0, z1)        # frame
    put("town_dark", xf, y0, y1, z0, z0 + bar); put("town_dark", xf, y0, y1, z1 - bar, z1)
    zm, ym = (z0 + z1) / 2.0, y0 + hh * 0.55
    put("town_dark", xf, y0, y1, zm - bar / 2, zm + bar / 2)                                       # cross
    put("town_dark", xf, ym - bar / 2, ym + bar / 2, z0, z1)
    xs = x + 0.015                                  # the figure: between the glass and the cross
    if figure == "curtain":
        put("town_dark", xs, y0, y1, z0, z0 + w * 0.42)
    elif figure == "head":
        put("town_dark", xs, y0, y0 + hh * 0.38, zm - w * 0.26, zm + w * 0.18)                    # shoulders
        put("town_dark", xs, y0 + hh * 0.38, y0 + hh * 0.62, zm - w * 0.13, zm + w * 0.05)        # head
    # warm glint on the sill, on the wall's face under the window
    v = src[0]
    xw = max(p[0] for p in v) + 0.012
    put("town_sill", xw, y0 - 0.07, y0 - 0.02, z0 + w * 0.1, z1 - w * 0.1)


def house(lib, atlas, width, floors, stone_ground, front, roof_high, chimney_at, seed):
    """A house `width` m wide, 2 m deep, `floors` storeys. `front` = list of front module names per floor (bottom first).
    Walls stand on the cell edges: the kit's wall module sits on the +x edge of its cell, so it is rotated per side."""
    m = Mesh()
    depth = 2
    for f in range(floors):
        mat = "wall" if (f == 0 and stone_ground) else "wall-wood"
        for i in range(width):
            cx = i - (width - 1) / 2.0
            # front (+z): rotate the +x edge onto +z
            # the kit's windows and doors are holes: each gets a pane, lit or dark on its own; a door's is dark
            mod = front[f][i]
            m.add(lib(mod), atlas, rot=-90, offset=(cx, f, depth / 2.0 - 0.5))
            if "window" in mod or "door" in mod:
                # 30-40 % of the windows lit; one lit window in six shows someone (design/arte/pueblo.md, section 5)
                k = seed * 7 + f * 13 + i * 5
                lit = "window" in mod and k % 8 < 3
                fig = ("curtain", "head")[k % 2] if lit and (seed + f * 3 + i) % 6 == 0 else None
                pane(m, lib(mod), "town_glow" if lit else ("town_glass" if "window" in mod else "town_dark"), -90,
                     (cx, f, depth / 2.0 - 0.5), fig)
            # back (-z)
            m.add(lib(mat), atlas, rot=90, offset=(cx, f, -depth / 2.0 + 0.5))
        for j in range(depth):
            cz = j - (depth - 1) / 2.0
            m.add(lib(mat), atlas, rot=0, offset=(width / 2.0 - 0.5, f, cz))        # right side (+x)
            m.add(lib(mat), atlas, rot=180, offset=(-width / 2.0 + 0.5, f, cz))     # left side (-x)
    # roof: two slopes, the front one down towards the camera, the back one away; gable ends on the sides
    piece = "roof-high" if roof_high else "roof"
    for i in range(width):
        cx = i - (width - 1) / 2.0
        m.add(lib(piece), atlas, rot=-90, offset=(cx, floors, 0.5))
        m.add(lib(piece), atlas, rot=90, offset=(cx, floors, -0.5))
    if chimney_at is not None:
        pts = m.add(lib("chimney"), atlas, rot=0, offset=(chimney_at - (width - 1) / 2.0 - 0.3, floors + (0.6 if roof_high else 0.25), -0.3))
        top = max(p[1] for p in pts)
        xs = [p[0] for p in pts if p[1] > top - 0.05]
        zs = [p[2] for p in pts if p[1] > top - 0.05]
        # read by the game (PrologueSets.cs) to start a smoke wisp at the chimney's mouth
        m.notes.append("# chimney %.3f %.3f %.3f" % (sum(xs) / len(xs), top, sum(zs) / len(zs)))
    return m


def church(lib, atlas):
    """The village church, seen far off: a nave (stone, two floors, steep roof) and a tower of five storeys at its
    left end, crowned by a pointed roof."""
    m = Mesh()
    nave = house(lib, atlas, 4, 2, True, [["wall", "wall-window-round", "wall-door", "wall-window-round"],
                                             ["wall", "wall-window-round", "wall", "wall-window-round"]], True, None, 0)
    for g, faces in nave.groups.items():
        m.groups.setdefault(g, []).extend([[(x + 0.5, y, z) for x, y, z in f] for f in faces])
    tx = -2.0
    for f in range(5):
        mod = "wall-window-round" if f in (2, 4) else "wall"
        m.add(lib(mod), atlas, rot=-90, offset=(tx, f, 0.0))
        if mod != "wall":
            pane(m, lib(mod), "town_glow" if f == 2 else "town_glass", -90, (tx, f, 0.0))
        m.add(lib("wall"), atlas, rot=90, offset=(tx, f, 0.0))
        m.add(lib("wall"), atlas, rot=0, offset=(tx, f, 0.0))
        m.add(lib("wall"), atlas, rot=180, offset=(tx, f, 0.0))
    m.add(lib("roof-high-point"), atlas, rot=0, offset=(tx, 5, 0.0), scale=(1.15, 1.8, 1.15))
    return m


def tower_floor(m, lib, atlas, front, other, x, y, z=0.0):
    """One 1 m storey of a 1 x 1 tower at (x, y, z): `front` module facing the camera, `other` on the three other sides."""
    m.add(lib(front), atlas, rot=-90, offset=(x, y, z))
    m.add(lib(other), atlas, rot=90, offset=(x, y, z))
    m.add(lib(other), atlas, rot=0, offset=(x, y, z))
    m.add(lib(other), atlas, rot=180, offset=(x, y, z))


def belltower(lib, atlas):
    """The bell tower, the focal point of P2 (design/arte/pueblo.md, section 3): a 2 x 2 stone tower of four storeys,
    an open belfry of arches on top (the bell and its lantern hang inside, added by the game at "# bell"), and a steep
    pointed roof. No nave: only the tower shows over the roofs."""
    m = Mesh()
    for f in range(5):
        for i in range(2):
            for j in range(2):
                cx, cz = i - 0.5, j - 0.5
                side = "wall-arch" if f == 4 else "wall"
                if j == 1:   # front row: its +z face
                    mod = side
                    if f == 2 and i == 0:
                        mod = "wall-window-round"
                    elif f == 1 and i == 1:
                        mod = "wall-window-small"
                    m.add(lib(mod), atlas, rot=-90, offset=(cx, f, cz))
                    if "window" in mod:
                        pane(m, lib(mod), "town_glass", -90, (cx, f, cz))
                else:
                    m.add(lib(side), atlas, rot=90, offset=(cx, f, cz))
                m.add(lib(side), atlas, rot=0 if i == 1 else 180, offset=(cx, f, cz))
    m.add(lib("roof-high-point"), atlas, rot=0, offset=(0.0, 5, 0.0), scale=(2.3, 2.2, 2.3))
    m.notes.append("# bell 0.000 4.550 0.000")
    return m


def lab_tower(lib, atlas):
    """The laboratory's tower (P2 stretch 1, seen again from P3): tall and narrow, five storeys of stone and a timber
    top with the village's only turquoise window (group town_lab), crowned by a pointed roof. The pulley arm and its
    chain are added by the game at "# pulley"."""
    m = Mesh()
    for f in range(5):
        mod = "wall-window-small" if f in (1, 3) else "wall"
        tower_floor(m, lib, atlas, mod, "wall", 0.0, f)
        if mod != "wall":
            pane(m, lib(mod), "town_glass", -90, (0.0, f, 0.0))
    tower_floor(m, lib, atlas, "wall-wood-window-glass", "wall-wood", 0.0, 5)
    pane(m, lib("wall-wood-window-glass"), "town_lab", -90, (0.0, 5, 0.0))
    m.add(lib("roof-high-point"), atlas, rot=0, offset=(0.0, 6, 0.0), scale=(1.2, 1.6, 1.2))
    m.notes.append("# pulley 0.450 5.900 0.000")
    return m


def main():
    kit, out = sys.argv[1], sys.argv[2]
    src = os.path.join(kit, "Models", "OBJ format")
    atlas = Atlas(os.path.join(src, "Textures", "colormap.png"))
    cache = {}

    def lib(n):
        if n not in cache:
            cache[n] = load_obj(os.path.join(src, n + ".obj"))
        return cache[n]

    os.makedirs(out, exist_ok=True)
    for n in PROPS:
        m = Mesh()
        m.add(lib(n), atlas)
        m.write(os.path.join(out, n + ".obj.txt"), n)
    # Houses of the village: every one different (design/arte/nivel-de-estilo.md, rule 1).
    W, S, D, G, R, B = "wall-wood-window-shutters", "wall-window-shutters", "wall-wood-door", "wall-window-glass", \
        "wall-wood-window-round", "wall-door"
    specs = [
        ("house-a", 3, 2, True, [[B, "wall-window-stone", "wall"], [W, "wall-wood", W]], True, 2),
        ("house-b", 2, 2, False, [[D, "wall-wood-window-small"], ["wall-wood-window-glass", W]], False, 0),
        ("house-c", 4, 1, True, [["wall-window-small", B, "wall", "wall-window-stone"]], False, 3),
        ("house-d", 3, 3, True, [["wall", B, "wall-window-small"], [W, "wall-wood-window-glass", W], ["wall-wood", R, "wall-wood"]], True, 0),
        ("house-e", 2, 1, False, [[D, W]], True, 1),
        ("house-f", 4, 2, False, [[W, D, "wall-wood", "wall-wood-window-small"], [R, "wall-wood", W, "wall-wood-window-glass"]], False, None),
    ]
    for k, (name, w, f, stone, front, high, chim) in enumerate(specs):
        house(lib, atlas, w, f, stone, front, high, chim, k + 1).write(os.path.join(out, name + ".obj.txt"), name)
    church(lib, atlas).write(os.path.join(out, "church.obj.txt"), "church")
    belltower(lib, atlas).write(os.path.join(out, "belltower.obj.txt"), "belltower")
    lab_tower(lib, atlas).write(os.path.join(out, "lab-tower.obj.txt"), "lab-tower")
    print(f"written {len(PROPS) + len(specs) + 3} models to {out}")


if __name__ == "__main__":
    main()
