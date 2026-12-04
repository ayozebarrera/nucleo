#!/usr/bin/env python3
"""Bakes a skinned, animated glTF binary (.glb) into vertex frames for Nucleo (Assets/Art/Models/Creatures/*.bytes).

Usage:
  tools/art/bake_creature.py <in.glb> <out.bytes> --clip <glTF name>=<our name>[@fps] [--clip ...]
                             [--bone-scale BONE=factor ...] [--split BONE=MATERIAL ...]

  --bone-scale  multiplies a bone's scale in every frame (its children follow): e.g. the spider's abdomen grown into a
                beetle's domed wing case. The adaptation step for proportions that live in the skeleton.
  --bone-move   BONE=x,y,z added to a bone's translation in every frame (parent units): e.g. the body lowered onto
                legs that were shortened.
  --rigid       unskinned mesh nodes (pieces parented to a bone, as in Quaternius' Animated Robot) follow their node's
                transform in every frame instead of staying at their raw positions; --split then counts the node itself
                as the bone they ride.
  --split       BONE=MATERIAL[:SOURCE]: triangles whose vertices mostly ride BONE (or a bone under it), from submesh SOURCE
                when given (BONE may be "#index" when the source repeats a node name), move to their own submesh MATERIAL, so the
                game can paint that part on its own (the beetle's head armour). MATERIAL "Drop" removes them (with the
                vertices only they used): e.g. the spider's middle back legs, so the bug keeps six.

Why: Unity 6 does not import glTF without a package, and the project loads models at runtime and recolours them with its
own palette (Assets/Art/CREDITS.md). The skeleton is evaluated here, in pure Python (no numpy), at a fixed frame rate,
so the game only swaps one mesh per frame (stepped animation, which also suits the pixel-art look).

Output (little-endian), read by Nucleo.World.Enemies.BakedCreature:
  "NVA1"
  int32 submeshes; per submesh: str material, int32 indexCount, int32[indexCount]
  int32 vertexCount
  float32[3] boundsMin, float32[3] boundsSize            (positions are quantised to uint16 inside these bounds)
  int32 clips; per clip: str name, float32 fps, int32 frames, then frames * vertexCount * 3 uint16
  (str = int32 byte length + UTF-8)
Axes: glTF is right-handed +Y up; x is negated (and the winding flipped) so Unity sees the same shape. Positions are in
the model's own units; the game scales them.
"""
import argparse
import json
import math
import struct

COMP = {5120: ("b", 1), 5121: ("B", 1), 5122: ("h", 2), 5123: ("H", 2), 5125: ("I", 4), 5126: ("f", 4)}
NCOMP = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
NORM = {5120: 127.0, 5121: 255.0, 5122: 32767.0, 5123: 65535.0}


def load(path):
    b = open(path, "rb").read()
    assert b[:4] == b"glTF", "not a glb"
    off, j, binc = 12, None, None
    while off < len(b):
        ln, typ = struct.unpack_from("<I4s", b, off)
        chunk = b[off + 8: off + 8 + ln]
        if typ == b"JSON":
            j = json.loads(chunk)
        elif typ[:3] == b"BIN":
            binc = chunk
        off += 8 + ln
    return j, binc


def accessor(j, binc, i):
    a = j["accessors"][i]
    bv = j["bufferViews"][a["bufferView"]]
    fmt, size = COMP[a["componentType"]]
    n = NCOMP[a["type"]]
    stride = bv.get("byteStride", size * n)
    base = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    norm = a.get("normalized", False) and a["componentType"] in NORM
    out = []
    for k in range(a["count"]):
        v = struct.unpack_from("<" + fmt * n, binc, base + k * stride)
        if norm:
            v = tuple(x / NORM[a["componentType"]] for x in v)
        out.append(v if n > 1 else v[0])
    return out


# ---------------------------------------------------------------- 4x4 math (row-major lists of 16)
def mat_trs(t, r, s):
    x, y, z, w = r
    xx, yy, zz, xy, xz, yz, wx, wy, wz = x * x, y * y, z * z, x * y, x * z, y * z, w * x, w * y, w * z
    return [
        (1 - 2 * (yy + zz)) * s[0], 2 * (xy - wz) * s[1], 2 * (xz + wy) * s[2], t[0],
        2 * (xy + wz) * s[0], (1 - 2 * (xx + zz)) * s[1], 2 * (yz - wx) * s[2], t[1],
        2 * (xz - wy) * s[0], 2 * (yz + wx) * s[1], (1 - 2 * (xx + yy)) * s[2], t[2],
        0, 0, 0, 1]


def mul(a, b):
    return [sum(a[r * 4 + k] * b[k * 4 + c] for k in range(4)) for r in range(4) for c in range(4)]


def col_major(m):  # glTF matrices are column-major
    return [m[c * 4 + r] for r in range(4) for c in range(4)]


def xform(m, v):
    return (m[0] * v[0] + m[1] * v[1] + m[2] * v[2] + m[3],
            m[4] * v[0] + m[5] * v[1] + m[6] * v[2] + m[7],
            m[8] * v[0] + m[9] * v[1] + m[10] * v[2] + m[11])


def slerp(a, b, k):
    d = sum(x * y for x, y in zip(a, b))
    if d < 0:
        b, d = tuple(-x for x in b), -d
    if d > 0.9995:
        r = tuple(x + (y - x) * k for x, y in zip(a, b))
    else:
        th = math.acos(d)
        sa, sb = math.sin((1 - k) * th) / math.sin(th), math.sin(k * th) / math.sin(th)
        r = tuple(sa * x + sb * y for x, y in zip(a, b))
    n = math.sqrt(sum(x * x for x in r)) or 1.0
    return tuple(x / n for x in r)


def sample(times, values, interp, t, path):
    if interp == "CUBICSPLINE":
        values = values[1::3]
    if t <= times[0]:
        return values[0]
    if t >= times[-1]:
        return values[-1]
    i = max(k for k in range(len(times)) if times[k] <= t)
    if interp == "STEP" or i + 1 >= len(times):
        return values[i]
    k = (t - times[i]) / (times[i + 1] - times[i])
    a, b = values[i], values[i + 1]
    if path == "rotation":
        return slerp(a, b, k)
    return tuple(x + (y - x) * k for x, y in zip(a, b))


def split(subs, verts, joints, weights, skin_of, specs, byname, parent, skins, j, node_of=None, rigid=False):
    """Moves the triangles riding a bone (or its descendants) to their own submesh; "Drop" removes them."""
    target, only = {}, {}
    for spec in specs:
        b, mat = spec.split("=")
        mat, _, src = mat.partition(":")
        target[int(b[1:]) if b.startswith("#") else byname[b]] = mat
        if src:
            only[mat] = src

    def owner(node):  # the split bone this node is under, if any
        while node is not None:
            if node in target:
                return target[node]
            node = parent.get(node)
        return None

    def vmat(v):
        sk = skin_of[v]
        if sk < 0:
            return owner(node_of[v]) if rigid and node_of else None
        acc = {}
        for k in range(4):
            if weights[v][k] > 0:
                m = owner(skins[sk][0][joints[v][k]])
                acc[m] = acc.get(m, 0.0) + weights[v][k]
        return max(acc, key=acc.get) if acc else None
    vm = [vmat(v) for v in range(len(verts))]
    out = {}
    order = []
    for mat, idx in subs:
        for k in range(0, len(idx), 3):
            tri = idx[k:k + 3]
            ms = [vm[v] for v in tri]
            m = max(set(ms), key=ms.count)
            name = m if m is not None and ms.count(m) >= 2 and only.get(m, mat) == mat else mat
            if name not in out:
                out[name] = []; order.append(name)
            out[name] += tri
    keep = [(n, out[n]) for n in order if n != "Drop"]
    used = sorted({v for _, idx in keep for v in idx})
    remap = {v: i for i, v in enumerate(used)}
    keep = [(n, [remap[v] for v in idx]) for n, idx in keep]
    pick = lambda a: [a[v] for v in used]
    print("split:", ", ".join(f"{n} {len(i) // 3} tris" for n, i in keep), f"({len(verts) - len(used)} vertices dropped)")
    return keep, pick(verts), pick(joints), pick(weights), pick(skin_of), (pick(node_of) if node_of else node_of)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("dst")
    ap.add_argument("--clip", action="append", required=True, help="gltfName=ourName[@fps]")
    ap.add_argument("--bone-scale", action="append", default=[], help="BONE=factor")
    ap.add_argument("--split", action="append", default=[], help="BONE=MATERIAL[:SOURCE]")
    ap.add_argument("--bone-move", action="append", default=[], help="BONE=x,y,z (added to its translation, parent units)")
    ap.add_argument("--rigid", action="store_true", help="unskinned mesh nodes follow their node's transform")
    args = ap.parse_args()
    j, binc = load(args.src)
    nodes = j["nodes"]
    parent = {}
    for i, n in enumerate(nodes):
        for c in n.get("children", []):
            parent[c] = i

    # every skinned primitive of every mesh node
    subs, verts, joints, weights, skin_of, node_of = [], [], [], [], [], []
    for ni, n in enumerate(nodes):
        if "mesh" not in n:
            continue
        for p in j["meshes"][n["mesh"]]["primitives"]:
            at = p["attributes"]
            pos = accessor(j, binc, at["POSITION"])
            base = len(verts)
            verts += pos
            joints += accessor(j, binc, at["JOINTS_0"]) if "JOINTS_0" in at else [(0, 0, 0, 0)] * len(pos)
            raw = accessor(j, binc, at["WEIGHTS_0"]) if "WEIGHTS_0" in at else [(1, 0, 0, 0)] * len(pos)
            # some sources carry NaN weights (Quaternius' wasp): NaN -> 0; nothing left -> all on the first joint
            raw = [tuple(0.0 if x != x else x for x in w) for w in raw]
            weights += [w if sum(w) > 0 else (1.0, 0.0, 0.0, 0.0) for w in raw]
            skin_of += [n.get("skin", -1)] * len(pos)
            node_of += [ni] * len(pos)
            idx = accessor(j, binc, p["indices"]) if "indices" in p else list(range(len(pos)))
            flipped = []
            for k in range(0, len(idx), 3):
                flipped += [base + idx[k], base + idx[k + 2], base + idx[k + 1]]
            mat = j["materials"][p["material"]].get("name", "m") if "material" in p else "m"
            subs.append((mat, flipped))
    skins = []
    for s in j.get("skins", []):
        ibm = [col_major(m) for m in accessor(j, binc, s["inverseBindMatrices"])] if "inverseBindMatrices" in s else [mat_trs((0, 0, 0), (0, 0, 0, 1), (1, 1, 1))] * len(s["joints"])
        skins.append((s["joints"], ibm))

    byname = {n.get("name"): i for i, n in enumerate(nodes)}
    bone_scale = {}
    for spec in args.bone_scale:
        b, f = spec.split("=")
        bone_scale[int(b[1:]) if b.startswith("#") else byname[b]] = float(f)
    bone_move = {}
    for spec in args.bone_move:
        b, d = spec.split("=")
        bone_move[int(b[1:]) if b.startswith("#") else byname[b]] = tuple(float(x) for x in d.split(","))
    if args.split:
        subs, verts, joints, weights, skin_of, node_of = split(subs, verts, joints, weights, skin_of, args.split, byname, parent, skins, j, node_of, args.rigid)

    anims = {a["name"]: a for a in j.get("animations", [])}
    clips = []
    for spec in args.clip:
        gname, rest = spec.split("=", 1)
        ours, fps = (rest.split("@") + ["12"])[:2]
        fps = float(fps)
        a = anims[gname]
        chans = []
        length = 0.0
        for ch in a["channels"]:
            smp = a["samplers"][ch["sampler"]]
            times = accessor(j, binc, smp["input"])
            vals = accessor(j, binc, smp["output"])
            chans.append((ch["target"].get("node"), ch["target"]["path"], times, vals, smp.get("interpolation", "LINEAR")))
            length = max(length, times[-1])
        count = max(1, int(round(length * fps)))
        frames = []
        for f in range(count):
            t = f / fps
            trs = {i: [n.get("translation", (0, 0, 0)), n.get("rotation", (0, 0, 0, 1)), n.get("scale", (1, 1, 1))] for i, n in enumerate(nodes)}
            for node, path, times, vals, interp in chans:
                if node is None or path not in ("translation", "rotation", "scale"):
                    continue
                trs[node][("translation", "rotation", "scale").index(path)] = sample(times, vals, interp, t, path)
            for bi, d in bone_move.items():
                trs[bi][0] = tuple(a + b for a, b in zip(trs[bi][0], d))
            for bi, f in bone_scale.items():
                trs[bi][2] = tuple(x * f for x in trs[bi][2])
            glob = {}

            def g(i):
                if i in glob:
                    return glob[i]
                n = nodes[i]
                local = col_major(n["matrix"]) if "matrix" in n else mat_trs(*trs[i])
                glob[i] = mul(g(parent[i]), local) if i in parent else local
                return glob[i]
            jm = [[mul(g(jn), ibm[k]) for k, jn in enumerate(js)] for js, ibm in skins]
            out = []
            for v, jn, w, sk, nd in zip(verts, joints, weights, skin_of, node_of):
                if sk < 0:
                    p = xform(g(nd), v) if args.rigid else v
                    out.append((-p[0], p[1], p[2])); continue
                x = y = z = 0.0
                tw = sum(w) or 1.0
                for k in range(4):
                    if w[k] <= 0:
                        continue
                    p = xform(jm[sk][jn[k]], v)
                    x += p[0] * w[k] / tw; y += p[1] * w[k] / tw; z += p[2] * w[k] / tw
                out.append((-x, y, z))
            frames.append(out)
        clips.append((ours, fps, frames))
        print(f"{gname} -> {ours}: {count} frames at {fps:g} fps ({length:.2f} s)")

    allp = [p for _, _, fr in clips for f in fr for p in f]
    lo = [min(p[i] for p in allp) for i in range(3)]
    hi = [max(p[i] for p in allp) for i in range(3)]
    size = [max(1e-6, hi[i] - lo[i]) for i in range(3)]

    def s(txt):
        e = txt.encode("utf-8")
        return struct.pack("<i", len(e)) + e
    buf = bytearray(b"NVA1")
    buf += struct.pack("<i", len(subs))
    for mat, idx in subs:
        buf += s(mat) + struct.pack("<i", len(idx)) + struct.pack("<%di" % len(idx), *idx)
    buf += struct.pack("<i", len(verts))
    buf += struct.pack("<6f", *lo, *size)
    buf += struct.pack("<i", len(clips))
    for name, fps, frames in clips:
        buf += s(name) + struct.pack("<fi", fps, len(frames))
        for f in frames:
            q = []
            for p in f:
                q += [int(round((p[i] - lo[i]) / size[i] * 65535)) for i in range(3)]
            buf += struct.pack("<%dH" % len(q), *q)
    open(args.dst, "wb").write(buf)
    print(f"{args.dst}: {len(verts)} vertices, {sum(len(i) for _, i in subs) // 3} triangles, bounds {lo} + {size}, {len(buf) // 1024} KB")


if __name__ == "__main__":
    main()
