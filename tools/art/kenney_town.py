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

    def add(self, src, atlas, rot=0.0, offset=(0, 0, 0), scale=(1, 1, 1)):
        v, vt, faces = src
        c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
        for f in faces:
            uvs = [vt[t] for _, t in f if t >= 0] or [(0.5, 0.5)]
            m = atlas.material(uvs)
            pts = []
            for i, _ in f:
                x, y, z = v[i]
                x, y, z = x * scale[0], y * scale[1], z * scale[2]
                pts.append((x * c + z * s + offset[0], y + offset[1], -x * s + z * c + offset[2]))
            self.groups.setdefault(m, []).append(pts)

    def write(self, path, name):
        out, verts = [f"# {name}: Kenney Fantasy Town Kit 2.0 (CC0, www.kenney.nl), regrouped by colour for Nucleo",
                      f"o {name}"], []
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
            m.add(lib(front[f][i]), atlas, rot=-90, offset=(cx, f, depth / 2.0 - 0.5))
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
        m.add(lib("chimney"), atlas, rot=0, offset=(chimney_at - (width - 1) / 2.0 - 0.3, floors + (0.6 if roof_high else 0.25), -0.3))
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
    for name, w, f, stone, front, high, chim in specs:
        house(lib, atlas, w, f, stone, front, high, chim, 0).write(os.path.join(out, name + ".obj.txt"), name)
    print(f"written {len(PROPS) + len(specs)} models to {out}")


if __name__ == "__main__":
    main()
