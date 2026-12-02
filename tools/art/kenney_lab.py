#!/usr/bin/env python3
"""Kenney Graveyard Kit 5.0 + Furniture Pack 1.0 (both CC0) -> Assets/Art/Models/KenneyLab/*.obj.txt: the props of the
laboratory where the giant wakes (P1, the prologue's cell).

Nucleo recolours models from the biome palette by material name, so every face goes into one of a few groups:
  lab_wood  lab_woodDark  lab_iron  lab_stone  lab_wax  lab_flame  lab_brass  lab_glass  lab_liquid  lab_paper  lab_cloth
Graveyard models take their colour from the kit's atlas (colormap.png), sampled per face; Furniture models carry named
materials (wood, metal, carpet...). A model can override a family (the stone urns become glass sample jars).

Usage: python3 -I tools/art/kenney_lab.py <graveyard kit folder> <furniture pack folder> <out folder>
"""
import colorsys
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from png_min import read_png  # noqa: E402

# graveyard model -> output name, and family overrides
GRAVE = {
    "candle": ("lab-candle", {"lab_wood": "lab_flame"}),
    "candle-multiple": ("lab-candles", {"lab_wood": "lab_flame"}),
    "lantern-candle": ("lab-lantern", {"lab_wood": "lab_flame", "lab_stone": "lab_glass"}),
    "urn-round": ("lab-jar-round", {"lab_stone": "lab_glass"}),
    "urn-square": ("lab-jar-square", {"lab_stone": "lab_glass"}),
    "detail-bowl": ("lab-bowl", {}),
    "detail-chalice": ("lab-flask", {"lab_brass": "lab_glass"}),
    "altar-wood": ("lab-bench", {}),
    "fire-basket": ("lab-brazier", {}),
}
# furniture model -> output name, material name -> family
FURN = {
    "bookcaseOpen": "lab-shelf",
    "bookcaseOpenLow": "lab-shelf-low",
    "books": "lab-books",
    "table": "lab-table",
    "tableCross": "lab-table-cross",
}
FURN_MAT = {"wood": "lab_wood", "woodDark": "lab_woodDark", "metal": "lab_iron", "carpetDarker": "lab_cloth",
            "carpetWhite": "lab_paper", "plant": "lab_liquid", "_defaultMat": "lab_brass"}


def family(rgb):
    """The group of an atlas colour, by hue, saturation and value."""
    h, s, v = colorsys.rgb_to_hsv(*(c / 255.0 for c in rgb))
    hd = h * 360.0
    if s < 0.28:
        return "lab_stone"
    if 90 <= hd <= 190:
        return "lab_iron"           # the kit's green-painted iron (lantern frames, braziers)
    if 40 <= hd < 70 and s > 0.6:
        return "lab_flame"
    if 10 <= hd < 40:
        if s > 0.55:
            return "lab_wood"
        return "lab_wax" if v > 0.9 else "lab_brass"
    if hd < 10 or hd > 330:
        return "lab_wood"
    return "lab_stone"


def load(path):
    """OBJ -> (v, vt, faces[(material, [(vi, ti)])])."""
    v, vt, faces, mat = [], [], [], "default"
    for line in open(path):
        p = line.split()
        if not p:
            continue
        if p[0] == "v":
            v.append(tuple(float(x) for x in p[1:4]))
        elif p[0] == "vt":
            vt.append((float(p[1]), float(p[2])))
        elif p[0] == "usemtl":
            mat = p[1]
        elif p[0] == "f":
            idx = [q.split("/") for q in p[1:]]
            faces.append((mat, [(int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1) for a in idx]))
    return v, vt, faces


def write(path, name, groups, verts):
    out = [f"# {name}: Kenney (www.kenney.nl, CC0), Graveyard Kit 5.0 / Furniture Pack 1.0, regrouped by colour for Nucleo",
           f"o {name}"] + ["v %.4f %.4f %.4f" % p for p in verts]
    for m in sorted(groups):
        out.append(f"usemtl {m}")
        out += ["f " + " ".join(str(i + 1) for i in f) for f in groups[m]]
    open(path, "w").write("\n".join(out) + "\n")


def main():
    grave, furn, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    gsrc = os.path.join(grave, "Models", "OBJ format")
    w, h, rows = read_png(os.path.join(gsrc, "Textures", "colormap.png"))
    for src, (name, over) in GRAVE.items():
        v, vt, faces = load(os.path.join(gsrc, src + ".obj"))
        groups = {}
        for _, f in faces:
            uvs = [vt[t] for _, t in f if t >= 0] or [(0.5, 0.5)]
            u = sum(a for a, _ in uvs) / len(uvs)
            t = sum(b for _, b in uvs) / len(uvs)
            x = min(w - 1, max(0, int((u % 1.0) * w)))
            y = min(h - 1, max(0, int((1.0 - (t % 1.0)) * h)))
            fam = family(rows[y][x][:3])
            groups.setdefault(over.get(fam, fam), []).append([i for i, _ in f])
        write(os.path.join(out, name + ".obj.txt"), name, groups, v)
        print(name, {k: len(g) for k, g in groups.items()})
    fsrc = os.path.join(furn, "Models")
    for src, name in FURN.items():
        v, _, faces = load(os.path.join(fsrc, src + ".obj"))
        groups = {}
        for m, f in faces:
            groups.setdefault(FURN_MAT.get(m, "lab_wood"), []).append([i for i, _ in f])
        write(os.path.join(out, name + ".obj.txt"), name, groups, v)
        print(name, {k: len(g) for k, g in groups.items()})


if __name__ == "__main__":
    main()
