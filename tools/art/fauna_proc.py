#!/usr/bin/env python3
"""Builds Nucleo's own low-poly ambient fauna in code (no generative AI, no third-party mesh) and writes them as baked
creatures (NVA1, the format of tools/art/bake_creature.py, read by Nucleo.World.Enemies.BakedCreature).

Usage: tools/art/fauna_proc.py <out_dir>      writes pajaro.bytes, garza.bytes, lagarto.bytes and vencejo.bytes

Why: there is no CC0 animated bird, heron or lizard in the packs the project uses (Quaternius, Kenney); the ones on
Poly Pizza are CC-BY Google Poly scans without a skeleton. These are faceted shapes (low-res ellipsoids, cones, plates)
posed per frame as rigid parts, so they share the flat-shaded look of the Quaternius creatures once the toon shader
recolours them with the game's palette (design/arte/capas-de-vida.md, "Fauna propia de cada zona").

  pajaro   a small bird: body, head, beak, fanned tail, two-part wings. Clips: fly (flapping), glide, idle (perched).
  garza    a stone heron: long legs, S neck, dagger beak, folded wings. Clips: stand (still, a slow neck dip and blink),
           fly (slow deep flaps, neck tucked, legs trailing).
  lagarto  a lizard / fire salamander: flat body, wedge head, three-part tail, splayed legs, dorsal spots (their own
           material, so the salamander's glow amber). Clips: idle (head lifts, tail curls), walk (diagonal legs, wiggle).
  vencejo  a swift (fauna-2): slim body, forked tail, scythe wings in a crescent, flown banked. Clips: fly, glide.

Modelled facing +x (Unity space, y up) and written facing +z, like the baked Quaternius creatures. Materials: Body, Belly, Wing, Beak, Eye, Legs, Spots.
"""
import math
import struct
import sys


# --- tiny affine maths (3x3 rotation + translation) ---------------------------------------------------------------
def rot(ax, ay, az):
    ax, ay, az = (math.radians(a) for a in (ax, ay, az))
    cx, sx, cy, sy, cz, sz = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay), math.cos(az), math.sin(az)
    rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]
    return mul(rz, mul(ry, rx))


def mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def app(m, p):
    return tuple(sum(m[i][k] * p[k] for k in range(3)) for i in range(3))


def xf(pivot, angles, move=(0, 0, 0)):
    """A rigid transform: rotate by angles about pivot, then move."""
    r = rot(*angles)
    return lambda p: tuple(a + b + c for a, b, c in zip(app(r, tuple(q - v for q, v in zip(p, pivot))), pivot, move))


def chain(*fs):
    """Apply fs in order (child first, then parents)."""
    def go(p):
        for f in fs:
            p = f(p)
        return p
    return go


IDENT = lambda p: p


# --- shapes (lists of (tri, material)) -----------------------------------------------------------------------------
def ellipsoid(c, r, seg=8, rings=5, mat="Body", belly=None, squash_top=1.0):
    pts = []
    for i in range(rings + 1):
        th = math.pi * i / rings
        row = []
        for j in range(seg):
            ph = 2 * math.pi * j / seg + (math.pi / seg if i % 2 else 0)
            y = math.cos(th) * r[1]
            if y > 0:
                y *= squash_top
            row.append((c[0] + math.sin(th) * math.cos(ph) * r[0], c[1] + y, c[2] + math.sin(th) * math.sin(ph) * r[2]))
        pts.append(row)
    tris = []
    for i in range(rings):
        for j in range(seg):
            a, b = pts[i][j], pts[i][(j + 1) % seg]
            d, e = pts[i + 1][j], pts[i + 1][(j + 1) % seg]
            for t in ((a, b, d), (b, e, d)):
                if len({t[0], t[1], t[2]}) < 3:
                    continue
                m = mat
                if belly and sum(p[1] for p in t) / 3 < c[1] - r[1] * 0.25:
                    m = belly
                tris.append((t, m, c))
    return tris


def cone(base, tip, r, sides=4, mat="Beak", rz=None):
    # axis base->tip; ring at base
    ax = [t - b for t, b in zip(tip, base)]
    ln = math.sqrt(sum(a * a for a in ax))
    ax = [a / ln for a in ax]
    up = (0, 1, 0) if abs(ax[1]) < 0.9 else (1, 0, 0)
    u = cross(ax, up); u = norm(u); v = cross(ax, u)
    rz = rz or r
    ring = [tuple(base[k] + math.cos(2 * math.pi * s / sides + math.pi / sides) * r * u[k] + math.sin(2 * math.pi * s / sides + math.pi / sides) * rz * v[k] for k in range(3)) for s in range(sides)]
    c = tuple((b + t) / 2 for b, t in zip(base, tip))
    tris = []
    for s in range(sides):
        tris.append(((ring[s], ring[(s + 1) % sides], tuple(tip)), mat, c))
        tris.append(((ring[s], ring[(s + 1) % sides], tuple(base)), mat, c))
    return tris


def box(c, h, mat):
    x, y, z = c
    a, b, d = h
    v = [(x + sx * a, y + sy * b, z + sz * d) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    tris = []
    for f in faces:
        tris.append(((v[f[0]], v[f[1]], v[f[2]]), mat, c))
        tris.append(((v[f[0]], v[f[2]], v[f[3]]), mat, c))
    return tris


def limb(a, b, ra, rb, mat, sides=4):
    """A tapered prism from a (radius ra) to b (radius rb)."""
    ax = [q - p for p, q in zip(a, b)]
    ln = math.sqrt(sum(x * x for x in ax)) or 1e-6
    ax = [x / ln for x in ax]
    up = (0, 0, 1) if abs(ax[2]) < 0.9 else (1, 0, 0)
    u = norm(cross(ax, up)); v = cross(ax, u)
    def ring(c, r):
        return [tuple(c[k] + math.cos(2 * math.pi * s / sides + math.pi / sides) * r * u[k] + math.sin(2 * math.pi * s / sides + math.pi / sides) * r * v[k] for k in range(3)) for s in range(sides)]
    ra_, rb_ = ring(a, ra), ring(b, rb)
    c = tuple((p + q) / 2 for p, q in zip(a, b))
    tris = []
    for s in range(sides):
        n = (s + 1) % sides
        tris.append(((ra_[s], ra_[n], rb_[s]), mat, c))
        tris.append(((ra_[n], rb_[n], rb_[s]), mat, c))
    for s in range(1, sides - 1):
        tris.append(((ra_[0], ra_[s], ra_[s + 1]), mat, c))
        tris.append(((rb_[0], rb_[s], rb_[s + 1]), mat, c))
    return tris


def plate(pts, th, mat):
    """A thin slab over the polygon pts (xz-ish), thickness th along y."""
    top = [(p[0], p[1] + th / 2, p[2]) for p in pts]
    bot = [(p[0], p[1] - th / 2, p[2]) for p in pts]
    c = tuple(sum(p[k] for p in pts) / len(pts) for k in range(3))
    tris = []
    for s in range(1, len(pts) - 1):
        tris.append(((top[0], top[s], top[s + 1]), mat, c))
        tris.append(((bot[0], bot[s], bot[s + 1]), mat, c))
    for s in range(len(pts)):
        n = (s + 1) % len(pts)
        tris.append(((top[s], top[n], bot[s]), mat, c))
        tris.append(((top[n], bot[n], bot[s]), mat, c))
    return tris


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def norm(a):
    ln = math.sqrt(sum(x * x for x in a)) or 1e-6
    return tuple(x / ln for x in a)


# --- a creature = parts (tris + transform per frame) ---------------------------------------------------------------
def bake(parts, clips, path):
    """parts: {name: tris}; clips: [(name, fps, frames, pose(t)->{name: fn})]. Writes NVA1."""
    order = []
    tri_list = []  # (part, corners, mat, centre)
    for name, tris in parts.items():
        for t, m, c in tris:
            tri_list.append((name, t, m, c))
            if m not in order:
                order.append(m)
    # fixed winding: Unity front face = cross(b-a, c-a) pointing away from the part centre in the rest pose
    fixed = []
    for name, t, m, c in tri_list:
        a, b, d = t
        n = cross([b[k] - a[k] for k in range(3)], [d[k] - a[k] for k in range(3)])
        mid = [(a[k] + b[k] + d[k]) / 3 - c[k] for k in range(3)]
        if sum(n[k] * mid[k] for k in range(3)) < 0:
            t = (a, d, b)
        fixed.append((name, t, m))
    subs = {m: [] for m in order}
    verts = []  # (part, rest point)
    for name, t, m in fixed:
        for p in t:
            subs[m].append(len(verts))
            verts.append((name, p))
    baked = []
    for cname, fps, nfr, pose in clips:
        frames = []
        for f in range(nfr):
            tf = pose(f / nfr)
            # modelled facing +x; written facing +z like the Quaternius creatures (species "facingYaw" ~ 90-110)
            frames.append([(lambda q: (-q[2], q[1], q[0]))(tf.get(name, IDENT)(p)) for name, p in verts])
        baked.append((cname, fps, frames))
    allp = [p for _, _, fr in baked for frame in fr for p in frame]
    lo = [min(p[i] for p in allp) for i in range(3)]
    hi = [max(p[i] for p in allp) for i in range(3)]
    size = [max(1e-6, hi[i] - lo[i]) for i in range(3)]

    def s(txt):
        e = txt.encode("utf-8")
        return struct.pack("<i", len(e)) + e
    buf = bytearray(b"NVA1") + struct.pack("<i", len(order))
    for m in order:
        buf += s(m) + struct.pack("<i", len(subs[m])) + struct.pack("<%di" % len(subs[m]), *subs[m])
    buf += struct.pack("<i", len(verts)) + struct.pack("<6f", *lo, *size) + struct.pack("<i", len(baked))
    for cname, fps, frames in baked:
        buf += s(cname) + struct.pack("<fi", fps, len(frames))
        for frame in frames:
            q = []
            for p in frame:
                q += [int(round((p[i] - lo[i]) / size[i] * 65535)) for i in range(3)]
            buf += struct.pack("<%dH" % len(q), *q)
    open(path, "wb").write(buf)
    print(f"{path}: {len(verts) // 3} triangles, materials {order}, clips {[(c, len(f)) for c, _, f in baked]}, "
          f"bounds {[round(x, 2) for x in lo]} + {[round(x, 2) for x in size]}, {len(buf) // 1024} KB")


def wave(t, k=1.0, ph=0.0):
    return math.sin(2 * math.pi * (t * k + ph))


# --- pajaro --------------------------------------------------------------------------------------------------------
def bird(path):
    P = {}
    P["body"] = ellipsoid((0, 0, 0), (0.42, 0.22, 0.2), seg=8, rings=5, belly="Belly")
    P["body"] += ellipsoid((0.36, 0.14, 0), (0.17, 0.16, 0.15), seg=7, rings=4)
    P["body"] += cone((0.5, 0.12, 0), (0.72, 0.09, 0), 0.05, 4, "Beak")
    P["body"] += box((0.47, 0.19, 0.125), (0.03, 0.03, 0.02), "Eye") + box((0.47, 0.19, -0.125), (0.03, 0.03, 0.02), "Eye")
    P["tail"] = plate([(-0.32, 0.04, 0.05), (-0.75, 0.08, 0.18), (-0.82, 0.08, 0.0), (-0.75, 0.08, -0.18), (-0.32, 0.04, -0.05)], 0.035, "Wing")
    for side, z in (("L", 1), ("R", -1)):
        P["win" + side] = plate([(0.2, 0.1, 0.14 * z), (0.18, 0.1, 0.5 * z), (-0.24, 0.1, 0.5 * z), (-0.2, 0.1, 0.14 * z)], 0.04, "Wing")
        P["wout" + side] = plate([(0.18, 0.1, 0.5 * z), (0.02, 0.1, 0.98 * z), (-0.16, 0.1, 0.9 * z), (-0.24, 0.1, 0.5 * z)], 0.03, "Wing")
    feet = limb((0.05, -0.2, 0.06), (0.02, -0.32, 0.06), 0.02, 0.015, "Legs") + limb((0.05, -0.2, -0.06), (0.02, -0.32, -0.06), 0.02, 0.015, "Legs")
    P["feet"] = feet

    def wings(a_in, a_out, tilt=0.0):
        out = {}
        for side, z in (("L", 1), ("R", -1)):
            inner = xf((0, 0.1, 0.14 * z), (a_in * z, 0, tilt))
            outer = chain(xf((0, 0.1, 0.5 * z), (a_out * z, 0, 0)), inner)
            out["win" + side] = inner
            out["wout" + side] = outer
        return out

    def fly(t):
        a = wave(t)
        pose = wings(-55 * a, -30 * wave(t, 1, -0.12))
        bob = (0, -0.04 * a, 0)
        body = xf((0, 0, 0), (0, 0, 0), bob)
        for k in list(pose):
            pose[k] = chain(pose[k], body)
        pose["body"] = body
        pose["tail"] = chain(xf((-0.32, 0.04, 0), (0, 0, 4 * a)), body)
        pose["feet"] = chain(xf((0.05, -0.2, 0), (0, 0, -70)), body)  # tucked back
        return pose

    def glide(t):
        a = wave(t)
        pose = wings(-8 + 4 * a, -6)
        body = xf((0, 0, 0), (2 * a, 0, 0), (0, 0.02 * a, 0))
        for k in list(pose):
            pose[k] = chain(pose[k], body)
        pose["body"] = body
        pose["tail"] = body
        pose["feet"] = chain(xf((0.05, -0.2, 0), (0, 0, -70)), body)
        return pose

    def idle(t):
        a = wave(t)
        pose = {}
        for side, z in (("L", 1), ("R", -1)):
            # folded: swept back along the body side (yaw), tipped down a little over the flank
            fold = xf((0.1, 0.1, 0.14 * z), (12 * z, -78 * z, -8))
            pose["win" + side] = fold
            pose["wout" + side] = chain(xf((0, 0.1, 0.5 * z), (0, -12 * z, 0)), fold)
        pose["body"] = IDENT
        pose["tail"] = xf((-0.32, 0.04, 0), (0, 0, 10 + 5 * a))
        return pose

    bake(P, [("fly", 16, 8, fly), ("glide", 6, 6, glide), ("idle", 8, 16, idle)], path)


# --- garza ---------------------------------------------------------------------------------------------------------
def heron(path):
    P = {}
    P["body"] = ellipsoid((0, 0, 0), (0.36, 0.17, 0.15), seg=8, rings=5, belly="Belly")
    P["body"] += plate([(-0.32, 0.02, 0.04), (-0.58, -0.05, 0.08), (-0.6, -0.05, -0.08), (-0.32, 0.02, -0.04)], 0.03, "Wing")
    P["neck1"] = limb((0.24, 0.06, 0), (0.36, 0.34, 0), 0.06, 0.045, "Body", 5)
    P["neck2"] = limb((0.36, 0.34, 0), (0.3, 0.6, 0), 0.045, 0.04, "Belly", 5)
    P["head"] = ellipsoid((0.33, 0.64, 0), (0.08, 0.06, 0.055), seg=6, rings=4)
    P["head"] += cone((0.39, 0.63, 0), (0.66, 0.6, 0), 0.025, 4, "Beak")
    P["head"] += box((0.36, 0.66, 0.05), (0.018, 0.018, 0.012), "Eye") + box((0.36, 0.66, -0.05), (0.018, 0.018, 0.012), "Eye")
    P["head"] += plate([(0.27, 0.66, 0.0), (0.12, 0.62, 0.02), (0.12, 0.62, -0.02)], 0.01, "Wing")  # crest plume
    for side, z in (("L", 1), ("R", -1)):
        P["leg" + side] = limb((0.0, -0.12, 0.05 * z), (0.02, -0.42, 0.05 * z), 0.022, 0.016, "Legs") + \
            limb((0.02, -0.42, 0.05 * z), (0.0, -0.78, 0.05 * z), 0.016, 0.013, "Legs") + \
            plate([(0.1, -0.78, 0.05 * z), (-0.04, -0.78, 0.09 * z), (-0.04, -0.78, 0.01 * z)], 0.012, "Legs")
        P["win" + side] = plate([(0.24, 0.08, 0.14 * z), (0.2, 0.08, 0.6 * z), (-0.24, 0.08, 0.6 * z), (-0.3, 0.08, 0.14 * z)], 0.035, "Wing")
        P["wout" + side] = plate([(0.2, 0.08, 0.6 * z), (0.0, 0.08, 1.15 * z), (-0.3, 0.08, 1.05 * z), (-0.24, 0.08, 0.6 * z)], 0.03, "Wing")

    def folded():
        out = {}
        for side, z in (("L", 1), ("R", -1)):
            fold = xf((0.2, 0.08, 0.14 * z), (14 * z, -80 * z, -10))
            out["win" + side] = fold
            out["wout" + side] = chain(xf((0.2, 0.08, 0.6 * z), (0, -10 * z, 0)), fold)
        return out

    def stand(t):
        pose = folded()
        # a slow look-down every loop (fish!), then back, and a shift of weight
        dip = max(0.0, wave(t, 1, -0.25)) ** 3
        body = xf((0, 0, 0), (0, 0, -6 * dip))
        n1 = chain(xf((0.24, 0.06, 0), (0, 0, -22 * dip)), body)
        n2 = chain(xf((0.36, 0.34, 0), (0, 0, -30 * dip)), n1)
        hd = chain(xf((0.3, 0.6, 0), (0, 0, -18 * dip)), n2)
        for k in list(pose):
            pose[k] = chain(pose[k], body)
        pose.update({"body": body, "neck1": n1, "neck2": n2, "head": hd})
        return pose

    def fly(t):
        a = wave(t)
        pose = {}
        body = xf((0, 0, 0), (0, 0, 0), (0, -0.05 * a, 0))
        for side, z in (("L", 1), ("R", -1)):
            inner = xf((0, 0.08, 0.14 * z), (-50 * a * z, 0, 0))
            pose["win" + side] = chain(inner, body)
            pose["wout" + side] = chain(xf((0, 0.08, 0.6 * z), (-25 * wave(t, 1, -0.15) * z, 0, 0)), inner, body)
            pose["leg" + side] = chain(xf((0.0, -0.12, 0), (0, 0, -82)), body)  # legs trail behind
        n1 = chain(xf((0.24, 0.06, 0), (0, 0, -55)), body)    # neck tucked into an S
        n2 = chain(xf((0.36, 0.34, 0), (0, 0, 95)), n1)
        hd = chain(xf((0.3, 0.6, 0), (0, 0, -40)), n2)
        pose.update({"body": body, "neck1": n1, "neck2": n2, "head": hd})
        return pose

    bake(P, [("stand", 6, 24, stand), ("fly", 10, 10, fly)], path)


# --- lagarto -------------------------------------------------------------------------------------------------------
def lizard(path):
    P = {}
    P["body"] = ellipsoid((0, 0.02, 0), (0.3, 0.11, 0.12), seg=8, rings=4, belly="Belly", squash_top=1.2)
    for i, x in enumerate((-0.16, 0.0, 0.16)):
        P["body"] += box((x, 0.12, 0.04 * (1 if i % 2 else -1)), (0.05, 0.03, 0.045), "Spots")
    P["head"] = ellipsoid((0.37, 0.05, 0), (0.14, 0.085, 0.09), seg=6, rings=4, belly="Belly")
    P["head"] += box((0.42, 0.1, 0.075), (0.03, 0.028, 0.015), "Eye") + box((0.42, 0.1, -0.075), (0.03, 0.028, 0.015), "Eye")
    P["tail1"] = limb((-0.26, 0.02, 0), (-0.5, -0.01, 0), 0.075, 0.045, "Body", 5) + box((-0.38, 0.075, 0), (0.04, 0.025, 0.03), "Spots")
    P["tail2"] = limb((-0.5, -0.01, 0), (-0.72, -0.02, 0), 0.04, 0.022, "Body", 5)
    P["tail3"] = limb((-0.72, -0.02, 0), (-0.9, -0.02, 0), 0.022, 0.006, "Body", 4)
    legs = {"FL": (0.17, 1), "FR": (0.17, -1), "BL": (-0.17, 1), "BR": (-0.17, -1)}
    for k, (x, z) in legs.items():
        P["leg" + k] = limb((x, -0.02, 0.08 * z), (x + 0.03, -0.02, 0.17 * z), 0.03, 0.026, "Legs") + \
            limb((x + 0.03, -0.02, 0.17 * z), (x + 0.06, -0.17, 0.2 * z), 0.026, 0.02, "Legs") + \
            plate([(x + 0.06, -0.17, 0.2 * z), (x + 0.13, -0.17, 0.25 * z), (x + 0.13, -0.17, 0.15 * z)], 0.012, "Legs")

    def tail(t, amp, lift):
        t1 = xf((-0.26, 0, 0), (0, amp * wave(t, 1, 0.1), lift))
        t2 = chain(xf((-0.5, -0.01, 0), (0, amp * 1.3 * wave(t, 1, 0.25), lift * 0.8)), t1)
        t3 = chain(xf((-0.72, -0.02, 0), (0, amp * 1.6 * wave(t, 1, 0.4), lift * 0.6)), t2)
        return t1, t2, t3

    def walk(t):
        body = xf((0, 0, 0), (0, 10 * wave(t), 0), (0, 0.006 * abs(wave(t, 2)), 0))
        t1, t2, t3 = tail(t, 16, 0)
        pose = {"body": body, "head": chain(xf((0.26, 0, 0), (0, -8 * wave(t), 0)), body),
                "tail1": chain(t1, body), "tail2": chain(t2, body), "tail3": chain(t3, body)}
        for k, (x, z) in legs.items():
            ph = 0.0 if k in ("FL", "BR") else 0.5
            sw = wave(t, 1, ph)
            lift = max(0.0, wave(t, 1, ph + 0.25))
            pose["leg" + k] = chain(xf((x, -0.02, 0.08 * z), (0, -34 * sw * z, 0), (0, 0.03 * lift, 0)), body)
        return pose

    def idle(t):
        up = max(0.0, wave(t, 1, -0.1)) ** 2
        body = xf((0, 0, 0), (0, 0, 0), (0, 0.004 * wave(t, 2), 0))
        t1, t2, t3 = tail(t, 6, 4 * up)
        return {"body": body, "head": chain(xf((0.26, 0, 0), (0, 0, 14 * up)), body),
                "tail1": chain(t1, body), "tail2": chain(t2, body), "tail3": chain(t3, body),
                **{"leg" + k: body for k in legs}}

    bake(P, [("idle", 8, 24, idle), ("walk", 16, 8, walk)], path)


# --- vencejo -------------------------------------------------------------------------------------------------------
def swift(path):
    """A swift (vencejo, Ruinas): slim cigar body, blunt head, forked tail and long scythe wings swept back in a crescent
    (inner, middle and tip plates, each further back). Flown banked (rolled toward the camera), so from the side the
    wings read as a sickle and not as a flat line. Clips: fly (quick shallow flicker), glide (crescent held)."""
    P = {}
    P["body"] = ellipsoid((0, 0, 0), (0.34, 0.1, 0.1), seg=8, rings=5, belly="Belly")
    P["body"] += ellipsoid((0.3, 0.02, 0), (0.12, 0.09, 0.09), seg=7, rings=4)
    P["body"] += cone((0.4, 0.01, 0), (0.48, 0.0, 0), 0.025, 4, "Beak")
    P["body"] += box((0.36, 0.06, 0.07), (0.025, 0.022, 0.015), "Eye") + box((0.36, 0.06, -0.07), (0.025, 0.022, 0.015), "Eye")
    # forked tail: two long outer points round a deep notch
    P["tail"] = plate([(-0.28, 0.0, 0.04), (-0.66, 0.0, 0.17), (-0.48, 0.0, 0.0), (-0.66, 0.0, -0.17), (-0.28, 0.0, -0.04)], 0.025, "Wing")
    for side, z in (("L", 1), ("R", -1)):
        P["w1" + side] = plate([(0.14, 0.03, 0.08 * z), (0.12, 0.03, 0.42 * z), (-0.08, 0.03, 0.42 * z), (-0.1, 0.03, 0.08 * z)], 0.03, "Wing")
        P["w2" + side] = plate([(0.12, 0.03, 0.42 * z), (0.0, 0.03, 0.78 * z), (-0.14, 0.03, 0.76 * z), (-0.08, 0.03, 0.42 * z)], 0.025, "Wing")
        P["w3" + side] = plate([(0.0, 0.03, 0.78 * z), (-0.3, 0.03, 1.12 * z), (-0.4, 0.03, 1.16 * z), (-0.14, 0.03, 0.76 * z)], 0.02, "Wing")

    BANK = 38.0

    def pose(a1, a2, a3, bob=0.0, tail=0.0):
        body = xf((0, 0, 0), (BANK, 0, 0), (0, bob, 0))
        out = {"body": body, "tail": chain(xf((-0.28, 0, 0), (0, 0, tail)), body)}
        for side, z in (("L", 1), ("R", -1)):
            w1 = xf((0, 0.03, 0.08 * z), (a1 * z, 0, 0))
            w2 = chain(xf((0, 0.03, 0.42 * z), (a2 * z, 0, 0)), w1)
            w3 = chain(xf((0, 0.03, 0.78 * z), (a3 * z, 0, 0)), w2)
            out["w1" + side] = chain(w1, body)
            out["w2" + side] = chain(w2, body)
            out["w3" + side] = chain(w3, body)
        return out

    def fly(t):
        a = wave(t)
        return pose(-28 * a, -14 * wave(t, 1, -0.1), -10 * wave(t, 1, -0.2), -0.02 * a, 3 * a)

    def glide(t):
        a = wave(t)
        return pose(-6 + 3 * a, 4, 8, 0.01 * a, 0)

    bake(P, [("fly", 22, 6, fly), ("glide", 6, 6, glide)], path)


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "Assets/Art/Models/Fauna"
    bird(out + "/pajaro.bytes")
    heron(out + "/garza.bytes")
    lizard(out + "/lagarto.bytes")
    swift(out + "/vencejo.bytes")
