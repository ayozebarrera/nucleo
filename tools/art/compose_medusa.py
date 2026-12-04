#!/usr/bin/env python3
"""Builds the light jellyfish (Assets/Art/Models/Creatures/medusa.bytes, NVA1: see tools/art/bake_creature.py) out of
two static CC0 pieces, animated here in code (no CC0 jellyfish with a skeleton exists; Assets/Art/CREDITS.md):

  bell       the cap of Quaternius' "Mushroom" (a ribbed umbrella), submesh "Bell"; its underside is "Under" and its
             stem, shortened, hangs under it as the mouth stalk, submesh "Core"
  tentacles  Quaternius' "Tentacle" (low poly, with suckers), hung by its thick end under the bell rim, thinned and
             each a different length: submeshes "Arms" (the body) and "Frill" (the suckers)

Usage:
  tools/art/compose_medusa.py <mushroom.glb> <tentacle.glb> <out.bytes> [--arms 5] [--fps 12] [--seconds 2]

The clip "swim" is one loop of the bell's beat: it squeezes fast (the rim pulls in and down, the crown rises) and opens
slowly; the arms trail it, a wave running down each one from root to tip, each arm on its own phase. Model units: the
bell's radius is 1, its rim at y = 0, the arms hang below (negative y). The game scales it (enemigos.json `size`).
Emits the file and a one-line summary; it never judges the result.
"""
import argparse
import math
import os
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake_creature import accessor, col_major, load, mat_trs, mul, xform  # noqa: E402


def static(path):
    """Every primitive of a static .glb in world space: [(material, [(x, y, z)...], [indices])]."""
    j, binc = load(path)
    nodes = j["nodes"]
    parent = {c: i for i, n in enumerate(nodes) for c in n.get("children", [])}

    def g(i):
        n = nodes[i]
        local = col_major(n["matrix"]) if "matrix" in n else mat_trs(
            n.get("translation", (0, 0, 0)), n.get("rotation", (0, 0, 0, 1)), n.get("scale", (1, 1, 1)))
        return mul(g(parent[i]), local) if i in parent else local
    out = []
    for ni, n in enumerate(nodes):
        if "mesh" not in n:
            continue
        for p in j["meshes"][n["mesh"]]["primitives"]:
            pos = [xform(g(ni), v) for v in accessor(j, binc, p["attributes"]["POSITION"])]
            idx = accessor(j, binc, p["indices"]) if "indices" in p else list(range(len(pos)))
            out.append((j["materials"][p["material"]].get("name", "m"), pos, idx))
    return out


def rnd(seed):
    """A fixed pseudo-random 0..1 (the same file every run)."""
    x = math.sin(seed * 12.9898 + 78.233) * 43758.5453
    return x - math.floor(x)


def beat(u):
    """The bell's squeeze, 0..1, at phase u (0..1): a fast pull over the first fifth, a slow release, looping."""
    if u < 0.2:
        return 0.5 - 0.5 * math.cos(math.pi * u / 0.2)
    return 0.5 + 0.5 * math.cos(math.pi * (u - 0.2) / 0.8)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("mushroom"); ap.add_argument("tentacle"); ap.add_argument("dst")
    ap.add_argument("--arms", type=int, default=5)
    ap.add_argument("--fps", type=float, default=12.0)
    ap.add_argument("--seconds", type=float, default=2.0)
    a = ap.parse_args()

    # ---- the bell: the mushroom, centred, its cap radius 1 and its rim at y = 0
    mush = static(a.mushroom)
    cap = next(p for p in mush if p[1] and max(v[1] for v in p[1]) == max(max(v[1] for v in q[1]) for q in mush))
    cx = sum(v[0] for v in cap[1]) / len(cap[1]); cz = sum(v[2] for v in cap[1]) / len(cap[1])
    radius = max(math.hypot(v[0] - cx, v[2] - cz) for v in cap[1])
    rim = min(v[1] for v in cap[1])
    top = max(v[1] for v in cap[1])
    k = 1.0 / radius
    height = (top - rim) * k
    verts, kind, subs = [], [], {}      # kind: ("bell", ) | ("core", ) | ("arm", index, s along 0..1)

    def add(name, pos, idx, kinds):
        base = len(verts)
        verts.extend(pos); kind.extend(kinds)
        # glTF winding -> Unity's after the x flip done at the end
        tri = []
        for t in range(0, len(idx), 3):
            tri += [base + idx[t], base + idx[t + 2], base + idx[t + 1]]
        subs.setdefault(name, []).extend(tri)

    for mat, pos, idx in mush:
        p = [((v[0] - cx) * k, (v[1] - rim) * k, (v[2] - cz) * k) for v in pos]
        if mat == cap[0]:
            add("Bell", p, idx, [("bell",)] * len(p))
            continue
        # the rest of the mushroom: its gills (wide, right under the cap) stay as the underside; the stem (narrow)
        # is squashed up into a short mouth stalk
        stalk = 0.45
        q, kinds = [], []
        for v in p:
            if math.hypot(v[0], v[2]) > 0.3 and v[1] > -0.25:
                q.append(v); kinds.append(("bell",))
            else:
                q.append((v[0] * 1.5, v[1] * stalk, v[2] * 1.5)); kinds.append(("core",))
        wide = [t for t in range(0, len(idx), 3) if all(kinds[idx[t + n]][0] == "bell" for n in range(3))]
        narrow = [t for t in range(0, len(idx), 3) if t not in wide]
        add("Under", q, [i for t in wide for i in idx[t:t + 3]], kinds)
        base = len(verts) - len(q)
        tri = []
        for t in narrow:
            tri += [base + idx[t], base + idx[t + 2], base + idx[t + 1]]
        subs.setdefault("Core", []).extend(tri)

    # ---- the arms: the tentacle straightened along its long axis (x: thick end at +x), hung under the bell
    tent = static(a.tentacle)
    allv = [v for _, pos, _ in tent for v in pos]
    x0, x1 = min(v[0] for v in allv), max(v[0] for v in allv)
    ln = x1 - x0
    my = sum(v[1] for v in allv) / len(allv); mz = sum(v[2] for v in allv) / len(allv)
    big = max(len(pos) for _, pos, _ in tent)
    arms = []
    for i in range(a.arms):
        ang = 2 * math.pi * (i + 0.25 * rnd(i + 3)) / a.arms
        arms.append(dict(ang=ang, ring=0.42 + 0.14 * rnd(i + 11), length=1.5 + 0.9 * rnd(i + 5),
                         thick=0.85 + 0.35 * rnd(i + 7), phase=rnd(i + 9), spin=2 * math.pi * rnd(i + 13)))
        for mat, pos, idx in tent:
            # local: s along the arm (0 root, 1 tip), (u, w) across it
            local = [((x1 - v[0]) / ln, (v[1] - my) / ln, (v[2] - mz) / ln) for v in pos]
            add("Arms" if len(pos) == big else "Frill", local, idx, [("arm", i, s) for s, _, _ in local])

    frames = []
    count = max(2, int(round(a.seconds * a.fps)))
    for f in range(count):
        u = f / count
        b = beat(u)
        out = []
        for v, kd in zip(verts, kind):
            if kd[0] == "bell":
                # the rim pulls in and drops, the crown rises: more squeeze low on the bell
                low = 1.0 - min(1.0, max(0.0, v[1] / height))
                r = 1.0 - b * (0.10 + 0.16 * low)
                out.append((v[0] * r, v[1] * (1.0 + 0.16 * b) - 0.10 * b * low, v[2] * r))
            elif kd[0] == "core":
                out.append((v[0] * (1.0 - 0.1 * b), v[1] * (1.0 + 0.25 * b), v[2] * (1.0 - 0.1 * b)))
            else:
                arm = arms[kd[1]]; s = kd[2]
                # a wave runs down the arm (root still, tip widest); the beat pulls the arms in and trails them down
                w = 2 * math.pi * (u + arm["phase"])
                sway = 0.34 * (s ** 1.4) * math.sin(w - 4.2 * s)
                side = 0.20 * (s ** 1.4) * math.sin(w * 2 - 3.1 * s + arm["spin"])
                ring = arm["ring"] * (1.0 - 0.22 * b) * (1.0 - 0.35 * s * b)
                cs, sn = math.cos(arm["spin"]), math.sin(arm["spin"])
                au = (v[1] * cs - v[2] * sn) * arm["thick"] * arm["length"] * 0.55
                aw = (v[1] * sn + v[2] * cs) * arm["thick"] * arm["length"] * 0.55
                rad = ring + sway + au
                tan = side + aw
                ca, sa = math.cos(arm["ang"]), math.sin(arm["ang"])
                y = 0.06 - s * arm["length"] * (1.0 + 0.10 * b)
                out.append((rad * ca - tan * sa, y, rad * sa + tan * ca))
        frames.append([(-p[0], p[1], p[2]) for p in out])

    order = [n for n in ("Bell", "Under", "Core", "Arms", "Frill") if subs.get(n)]
    allp = [p for fr in frames for p in fr]
    lo = [min(p[i] for p in allp) for i in range(3)]
    hi = [max(p[i] for p in allp) for i in range(3)]
    size = [max(1e-6, hi[i] - lo[i]) for i in range(3)]

    def s(txt):
        e = txt.encode("utf-8")
        return struct.pack("<i", len(e)) + e
    buf = bytearray(b"NVA1") + struct.pack("<i", len(order))
    for n in order:
        buf += s(n) + struct.pack("<i", len(subs[n])) + struct.pack("<%di" % len(subs[n]), *subs[n])
    buf += struct.pack("<i", len(verts)) + struct.pack("<6f", *lo, *size) + struct.pack("<i", 1)
    buf += s("swim") + struct.pack("<fi", a.fps, len(frames))
    for fr in frames:
        q = []
        for p in fr:
            q += [int(round((p[i] - lo[i]) / size[i] * 65535)) for i in range(3)]
        buf += struct.pack("<%dH" % len(q), *q)
    open(a.dst, "wb").write(buf)
    print(f"{a.dst}: bell + {a.arms} arms, {len(verts)} vertices, {sum(len(subs[n]) for n in order) // 3} triangles "
          f"({', '.join(f'{n} {len(subs[n]) // 3}' for n in order)}), {len(frames)} frames at {a.fps:g} fps, "
          f"bounds {[round(x, 2) for x in lo]} + {[round(x, 2) for x in size]}, {len(buf) // 1024} KB")


if __name__ == "__main__":
    main()
