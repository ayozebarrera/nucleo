#!/usr/bin/env python3
"""Reshapes a baked creature (NVA1, see tools/art/bake_creature.py) in place: the adaptation step of the CC0 models.

Usage:
  tools/art/reshape_creature.py <in.bytes> <out.bytes> [--drop 0,1,2] [--grow MATERIAL=factor[,chord]] [--scale x=1.5]

  --drop    submesh indices to remove (with the vertices only they used): e.g. the Cactoro's sombrero.
  --grow    each side (left/right, z) of MATERIAL is scaled about its root (the end nearest the rest of the body), frame by
            frame, so it keeps following its bone: e.g. the wasp's blade wings grown into broad moth wings. An optional
            second factor scales the piece across its length (chord) instead of uniformly; three factors scale it
            per model axis (x, y, z) about its root.
  --pull    MATERIAL=r0,k: horizontal (x, z) distance of MATERIAL's vertices from the body's centre line, beyond r0
            (model units), is scaled by k in every frame: long spider legs pulled in to a beetle's stubby ones (feet
            keep their height, the stride shrinks with them).
  --rename  INDEX=NAME renames a submesh (two submeshes the source gives the same material name, e.g. the spiky blob's
            eye white and its spikes, so the game can paint them apart).
  --scale   scales one axis of every frame about the model's centre line (x = 0 or z = 0; y about the floor, y = 0).
  --carve   NAME=SOURCE:COND[&COND...]: triangles of submesh SOURCE whose rest-pose centre meets every COND move to a
            new submesh NAME, so the game can paint that region on its own when the source gives it no material or bone
            of its own (the crab's shell dome and its claws, all "Main" on one body bone). COND is an axis and a bound
            in model units: "y>0.9", "x<-0.7", or "ax>0.7" for |x| > 0.7. Applied in order, after --rename and --drop.
  --still   CLIP@FRAME=NAME: a new one-frame clip NAME holding frame FRAME of CLIP (a pose the source has no clip for:
            the root bat's wings-down flight frame, hung upside down by the game, is its "hang").

Why a separate step: the source .glb files are not kept in the repo; the bake already holds every frame, and a piece
that rides one bone is rigid, so scaling it about its root in each frame is the same as scaling it in its bone space.
Emits the new file and a one-line summary; it never judges the result.
"""
import argparse
import struct


def read(path):
    b = open(path, "rb").read()
    assert b[:4] == b"NVA1", "not a baked creature"
    o = [4]

    def i32():
        v = struct.unpack_from("<i", b, o[0])[0]; o[0] += 4; return v

    def s():
        n = i32(); v = b[o[0]:o[0] + n].decode("utf-8"); o[0] += n; return v
    subs = []
    for _ in range(i32()):
        name = s(); n = i32()
        idx = list(struct.unpack_from("<%di" % n, b, o[0])); o[0] += 4 * n
        subs.append((name, idx))
    vc = i32()
    lo = struct.unpack_from("<3f", b, o[0]); o[0] += 12
    size = struct.unpack_from("<3f", b, o[0]); o[0] += 12
    clips = []
    for _ in range(i32()):
        name = s(); fps, fr = struct.unpack_from("<fi", b, o[0]); o[0] += 8
        frames = []
        for _ in range(fr):
            q = struct.unpack_from("<%dH" % (vc * 3), b, o[0]); o[0] += vc * 6
            frames.append([[lo[i] + q[v * 3 + i] * size[i] / 65535.0 for i in range(3)] for v in range(vc)])
        clips.append((name, fps, frames))
    return subs, vc, clips


def write(path, subs, clips):
    allp = [p for _, _, fr in clips for f in fr for p in f]
    lo = [min(p[i] for p in allp) for i in range(3)]
    hi = [max(p[i] for p in allp) for i in range(3)]
    size = [max(1e-6, hi[i] - lo[i]) for i in range(3)]

    def s(txt):
        e = txt.encode("utf-8")
        return struct.pack("<i", len(e)) + e
    vc = len(clips[0][2][0])
    buf = bytearray(b"NVA1") + struct.pack("<i", len(subs))
    for name, idx in subs:
        buf += s(name) + struct.pack("<i", len(idx)) + struct.pack("<%di" % len(idx), *idx)
    buf += struct.pack("<i", vc) + struct.pack("<6f", *lo, *size) + struct.pack("<i", len(clips))
    for name, fps, frames in clips:
        buf += s(name) + struct.pack("<fi", fps, len(frames))
        for f in frames:
            q = []
            for p in f:
                q += [int(round((p[i] - lo[i]) / size[i] * 65535)) for i in range(3)]
            buf += struct.pack("<%dH" % len(q), *q)
    open(path, "wb").write(buf)
    return lo, size, len(buf)


def drop(subs, clips, which):
    keep = [sm for k, sm in enumerate(subs) if k not in which]
    used = sorted({v for _, idx in keep for v in idx})
    remap = {v: k for k, v in enumerate(used)}
    subs = [(n, [remap[v] for v in idx]) for n, idx in keep]
    clips = [(n, fps, [[f[v] for v in used] for f in frames]) for n, fps, frames in clips]
    return subs, clips


def pieces(idx):
    """Connected components (by shared vertex or identical rest position is not needed: indices suffice per piece)."""
    parent = {}

    def find(a):
        while parent.setdefault(a, a) != a:
            parent[a] = parent[parent[a]]; a = parent[a]
        return a
    for k in range(0, len(idx), 3):
        a, b, c = find(idx[k]), find(idx[k + 1]), find(idx[k + 2])
        parent[b] = a; parent[find(c)] = a
    groups = {}
    for v in set(idx):
        groups.setdefault(find(v), set()).add(v)
    return list(groups.values())


def weld(verts, rest):
    """Pieces split at hard edges share positions, not indices: merge pieces whose vertices touch at rest."""
    key = lambda v: tuple(round(c, 4) for c in rest[v])
    out = []
    for g in verts:
        keys = {key(v) for v in g}
        for o in out:
            if o[1] & keys:
                o[0].update(g); o[1].update(keys); break
        else:
            out.append([set(g), keys])
    return [g for g, _ in out]


def grow(subs, clips, material, factor, chord, axes=None):
    rest = clips[0][2][0]
    body = [v for n, idx in subs if n != material for v in idx]
    bc = [sum(rest[v][i] for v in body) / len(body) for i in range(3)]
    groups = weld(pieces([v for n, idx in subs if n == material for v in idx]), rest)
    # small loose bits (veins, rims) go with the big piece on their side of the body (z, the lateral axis of the
    # baked creatures), so a wing and its veins grow about one root
    sides = {}
    for g in groups:
        cz = sum(rest[v][2] for v in g) / len(g)
        sides.setdefault(cz >= bc[2], set()).update(g)
    groups = list(sides.values())
    for g in groups:
        g = sorted(g)
        # the root: the tenth of the piece nearest the body's centre (where the bone joins), as a few vertex ids
        near = sorted(g, key=lambda v: sum((rest[v][i] - bc[i]) ** 2 for i in range(3)))[:max(3, len(g) // 10)]
        far = max(g, key=lambda v: sum((rest[v][i] - bc[i]) ** 2 for i in range(3)))
        for _, _, frames in clips:
            for f in frames:
                r = [sum(f[v][i] for v in near) / len(near) for i in range(3)]
                ax = [f[far][i] - r[i] for i in range(3)]
                ln = sum(a * a for a in ax) ** 0.5 or 1.0
                ax = [a / ln for a in ax]
                new = {}
                if axes:  # per model axis (x, y, z) about the root: e.g. widen wings sideways, not toward the camera
                    for v in g:
                        new[v] = [r[i] + (f[v][i] - r[i]) * axes[i] for i in range(3)]
                    for v, p in new.items():
                        f[v] = p
                    continue
                for v in g:
                    d = [f[v][i] - r[i] for i in range(3)]
                    along = sum(d[i] * ax[i] for i in range(3))
                    across = [d[i] - along * ax[i] for i in range(3)]
                    new[v] = [r[i] + along * ax[i] * factor + across[i] * chord for i in range(3)]
                for v, p in new.items():
                    f[v] = p
    return len(groups)


def pull(subs, clips, material, r0, k):
    rest = clips[0][2][0]
    body = [v for n, idx in subs if n != material for v in idx]
    cx = sum(rest[v][0] for v in body) / len(body); cz = sum(rest[v][2] for v in body) / len(body)
    vs = sorted({v for n, idx in subs if n == material for v in idx})
    for _, _, frames in clips:
        for f in frames:
            for v in vs:
                dx, dz = f[v][0] - cx, f[v][2] - cz
                r = (dx * dx + dz * dz) ** 0.5
                if r > r0:
                    s = (r0 + (r - r0) * k) / r
                    f[v][0] = cx + dx * s; f[v][2] = cz + dz * s
    return len(vs)


def carve(subs, clips, name, source, conds):
    rest = clips[0][2][0]
    tests = []
    for c in conds:
        op = ">" if ">" in c else "<"
        ax, v = c.split(op)
        tests.append((ax.startswith("a"), "xyz".index(ax[-1]), op, float(v)))

    def inside(tri):
        for mag, i, op, v in tests:
            c = sum(rest[t][i] for t in tri) / 3.0
            c = abs(c) if mag else c
            if (c > v) != (op == ">"):
                return False
        return True
    out, moved = [], []
    for n, idx in subs:
        if n != source:
            out.append((n, idx)); continue
        keep = []
        for k in range(0, len(idx), 3):
            (moved if inside(idx[k:k + 3]) else keep).extend(idx[k:k + 3])
        out.append((n, keep))
    for k, (n, idx) in enumerate(out):
        if n == name:
            out[k] = (n, idx + moved); break
    else:
        out.append((name, moved))
    return [(n, idx) for n, idx in out if idx], len(moved) // 3


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("dst")
    ap.add_argument("--drop", default="")
    ap.add_argument("--grow", action="append", default=[])
    ap.add_argument("--scale", action="append", default=[])
    ap.add_argument("--pull", action="append", default=[])
    ap.add_argument("--still", action="append", default=[], help="CLIP@FRAME=NAME")
    ap.add_argument("--rename", action="append", default=[])
    ap.add_argument("--carve", action="append", default=[], help="NAME=SOURCE:COND[&COND...]")
    a = ap.parse_args()
    subs, vc, clips = read(a.src)
    for rn in a.rename:
        i, name = rn.split("=", 1)
        subs[int(i)] = (name, subs[int(i)][1])
    if a.drop:
        subs, clips = drop(subs, clips, {int(x) for x in a.drop.split(",")})
    for cv in a.carve:
        name, rest = cv.split("=", 1)
        source, conds = rest.split(":", 1)
        subs, n = carve(subs, clips, name, source, conds.split("&"))
        print(f"carve {name}: {n} triangles of {source}")
    for g in a.grow:
        mat, fac = g.split("=")
        f = [float(x) for x in fac.split(",")]
        n = grow(subs, clips, mat, f[0], f[1] if len(f) > 1 else f[0], f if len(f) == 3 else None)
        print(f"grow {mat}: {n} pieces x{f}")
    for pl in a.pull:
        mat, v = pl.split("=")
        r0, k = (float(x) for x in v.split(","))
        print(f"pull {mat}: {pull(subs, clips, mat, r0, k)} vertices beyond {r0} x{k}")
    for sc in a.scale:
        ax, k = sc.split("=")
        i = "xyz".index(ax); k = float(k)
        for _, _, frames in clips:
            for fr in frames:
                for p in fr:
                    p[i] *= k
    for st in a.still:
        src, name = st.split("=")
        cname, frame = src.split("@")
        fr = next(c for c in clips if c[0] == cname)[2][int(frame)]
        clips.append((name, 1.0, [[list(p) for p in fr]]))
        print(f"still {name}: frame {frame} of {cname}")
    lo, size, n = write(a.dst, subs, clips)
    print(f"{a.dst}: {len(clips[0][2][0])} vertices, {sum(len(i) for _, i in subs) // 3} triangles, "
          f"bounds {[round(x, 2) for x in lo]} + {[round(x, 2) for x in size]}, {n // 1024} KB")


if __name__ == "__main__":
    main()
