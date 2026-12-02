#!/usr/bin/env python3
"""Kenney Fantasy Town Kit 2.0 (CC0) -> Assets/Art/Models/KenneyTown/*.obj.txt for El Pueblo (the prologue).

The kit colours every model from one texture atlas (colormap.png). Nucleo recolours models from the biome palette by
material name, so each face is sampled once in the atlas and put in a material group by the nearest swatch:
  town_wood  town_woodLight  town_plaster  town_stone  town_dark  town_roof  town_glass  town_glow  town_green  town_cloth
Single props are converted as they are. The village's buildings come from modelled kits instead
(tools/art/cc0_town.py: Quaternius Medieval Village MegaKit and KayKit Medieval Hexagon; design/arte/nivel-de-estilo.md,
rule 6).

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
    print(f"written {len(PROPS)} models to {out}")


if __name__ == "__main__":
    main()
