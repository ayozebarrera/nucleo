#!/usr/bin/env python3
"""New animation clips for El Ahogado, keyframed on the original rig of Quaternius "Frog" (CC0, poly.pizza/m/37wofOCOzG).

Usage:
  tools/art/blender/frog_clips.py <frog.glb> <out.glb>
  then bake as the shipped model (Assets/Art/CREDITS.md), adding --clip "<Name>=<Name>@20" for each new clip, and check
  each clip by eye: blender -b -P tools/art/blender/preview_clip.py -- <out.glb> <Name> <strip.png> 10 -40

The source's clips are a humanoid frog's (idle, walk, punch, jump, land, death...). The boss needs a frog's: a deep crouch
before a leap, the launch, a tucked body in the air, the stomp's reach down, the slip on her own puddle (feet out, belly
up, legs kicking, rolling back up), the throat swelling before the spit and the spit itself. Each clip is a list of keys;
a key is a pose built on a frame of a source clip plus rotations of bones about the model's own axes (+Y up, +Z her
front, so "pitch" +deg tips a bone's far end forward), moves and scales. Between keys the pose eases (slerp, smoothstep
or ease-in/out) and is written densely as a linear glTF animation, appended to the source's own (nothing else in the file
changes: mesh, skin and the source's clips stay byte for byte, so the baked model stays identical).

The feet ride IK bones of their own in this rig (Foot.L/R under Root, not under the legs): a key says "ik" to keep them
planted where its base frame has them (the legs are solved to reach them: two bones, knee forward) or "fk" to carry them
on the shins (in the air, on her back).

Pure Python (no Blender needed to author); Blender renders the previews. Emits the new file and a summary; never judges.
"""
import json
import math
import os
import struct
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import bake_creature as bc  # noqa: E402  (glb reading, sampling and 4x4 maths)

FPS_OUT = 30.0
# the crouch's arms: hands planted by the feet, never under the floor (checked on the baked frames)
TUCK_ARM = float(os.environ.get("FROG_TUCK_ARM", "0"))
ARM_UP, ARM_LO = float(os.environ.get("FROG_ARM_UP", "15")), float(os.environ.get("FROG_ARM_LO", "-60"))


# ---------------------------------------------------------------- quaternions (x, y, z, w)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def qinv(q):
    return (-q[0], -q[1], -q[2], q[3])


def qaxis(axis, deg):
    h = math.radians(deg) * 0.5
    s = math.sin(h)
    return (axis[0] * s, axis[1] * s, axis[2] * s, math.cos(h))


def qnorm(q):
    n = math.sqrt(sum(x * x for x in q)) or 1.0
    return tuple(x / n for x in q)


def qrot(q, v):
    p = qmul(qmul(q, (v[0], v[1], v[2], 0.0)), qinv(q))
    return (p[0], p[1], p[2])


def q_between(a, b):
    """Shortest rotation taking unit vector a onto unit vector b."""
    d = a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
    c = (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
    if d < -0.9999:
        return qaxis((1.0, 0.0, 0.0), 180.0)
    return qnorm((c[0], c[1], c[2], 1.0 + d))


def mat_rot(m):
    """Rotation (unit quaternion) of a 4x4 row-major matrix with positive scale."""
    cols = [[m[r * 4 + c] for r in range(3)] for c in range(3)]
    s = [math.sqrt(sum(x * x for x in col)) or 1.0 for col in cols]
    r = [[cols[c][rr] / s[c] for c in range(3)] for rr in range(3)]
    t = r[0][0] + r[1][1] + r[2][2]
    if t > 0:
        k = math.sqrt(t + 1.0) * 2
        q = ((r[2][1] - r[1][2]) / k, (r[0][2] - r[2][0]) / k, (r[1][0] - r[0][1]) / k, 0.25 * k)
    elif r[0][0] > r[1][1] and r[0][0] > r[2][2]:
        k = math.sqrt(1.0 + r[0][0] - r[1][1] - r[2][2]) * 2
        q = (0.25 * k, (r[0][1] + r[1][0]) / k, (r[0][2] + r[2][0]) / k, (r[2][1] - r[1][2]) / k)
    elif r[1][1] > r[2][2]:
        k = math.sqrt(1.0 + r[1][1] - r[0][0] - r[2][2]) * 2
        q = ((r[0][1] + r[1][0]) / k, 0.25 * k, (r[1][2] + r[2][1]) / k, (r[0][2] - r[2][0]) / k)
    else:
        k = math.sqrt(1.0 + r[2][2] - r[0][0] - r[1][1]) * 2
        q = ((r[0][2] + r[2][0]) / k, (r[1][2] + r[2][1]) / k, 0.25 * k, (r[1][0] - r[0][1]) / k)
    return qnorm(q), s


def inv_affine(m):
    """Inverse of a row-major 4x4 affine matrix."""
    a = [[m[r * 4 + c] for c in range(3)] for r in range(3)]
    det = (a[0][0] * (a[1][1] * a[2][2] - a[1][2] * a[2][1]) - a[0][1] * (a[1][0] * a[2][2] - a[1][2] * a[2][0])
           + a[0][2] * (a[1][0] * a[2][1] - a[1][1] * a[2][0]))
    inv = [[0.0] * 3 for _ in range(3)]
    for r in range(3):
        for c in range(3):
            r1, r2 = [x for x in range(3) if x != c]
            c1, c2 = [x for x in range(3) if x != r]
            cof = a[r1][c1] * a[r2][c2] - a[r1][c2] * a[r2][c1]
            inv[r][c] = ((-1) ** (r + c)) * cof / det
    t = [m[3], m[7], m[11]]
    it = [-(inv[r][0] * t[0] + inv[r][1] * t[1] + inv[r][2] * t[2]) for r in range(3)]
    return [inv[0][0], inv[0][1], inv[0][2], it[0], inv[1][0], inv[1][1], inv[1][2], it[1],
            inv[2][0], inv[2][1], inv[2][2], it[2], 0, 0, 0, 1]


AX = {"pitch": (1.0, 0.0, 0.0), "yaw": (0.0, 1.0, 0.0), "roll": (0.0, 0.0, 1.0)}


# ---------------------------------------------------------------- the rig
class Rig:
    def __init__(self, path):
        self.j, self.bin = bc.load(path)
        self.nodes = self.j["nodes"]
        self.parent = {}
        for i, n in enumerate(self.nodes):
            for c in n.get("children", []):
                self.parent[c] = i
        self.by = {n.get("name"): i for i, n in enumerate(self.nodes)}
        self.joints = list(self.j["skins"][0]["joints"])
        self.order = sorted(self.joints, key=self.depth)
        self.anims = {a["name"].split("|")[-1]: a for a in self.j["animations"]}
        self.cache = {}

    def depth(self, i):
        d = 0
        while i in self.parent:
            i = self.parent[i]; d += 1
        return d

    def base(self, clip, t):
        """Local TRS of every node at time t of a source clip (or the rest pose for clip None)."""
        trs = {i: [tuple(n.get("translation", (0, 0, 0))), tuple(n.get("rotation", (0, 0, 0, 1))), tuple(n.get("scale", (1, 1, 1)))]
               for i, n in enumerate(self.nodes)}
        if clip:
            a = self.anims[clip]
            for ch in a["channels"]:
                key = (clip, ch["sampler"])
                if key not in self.cache:
                    smp = a["samplers"][ch["sampler"]]
                    self.cache[key] = (bc.accessor(self.j, self.bin, smp["input"]), bc.accessor(self.j, self.bin, smp["output"]), smp.get("interpolation", "LINEAR"))
                times, vals, interp = self.cache[key]
                path = ch["target"]["path"]
                if path in ("translation", "rotation", "scale"):
                    trs[ch["target"]["node"]][("translation", "rotation", "scale").index(path)] = tuple(bc.sample(times, vals, interp, min(t, times[-1]), path))
        return trs

    def globals(self, trs):
        g = {}

        def go(i):
            if i in g:
                return g[i]
            local = bc.mat_trs(*trs[i])
            g[i] = bc.mul(go(self.parent[i]), local) if i in self.parent else local
            return g[i]
        for i in range(len(self.nodes)):
            go(i)
        return g

    def pos(self, g, name):
        m = g[self.by[name]]
        return (m[3], m[7], m[11])

    def set_global_rot(self, trs, g, i, q_world):
        """Sets node i's local rotation so its global rotation is q_world (parent as in g)."""
        qp, _ = mat_rot(g[self.parent[i]])
        trs[i][1] = qnorm(qmul(qinv(qp), q_world))

    def pose(self, key):
        """Local TRS of every node for one key (see the module doc)."""
        clip, t = key.get("base", ("Idle", 0.0))
        trs = self.base(clip, t)
        g0 = self.globals(trs)
        # rotations about the model's axes, in the base pose's frame of each parent (children follow their parents)
        for name, ops in key.get("rot", {}).items():
            i = self.by[name]
            qp, _ = mat_rot(g0[self.parent[i]])
            for axis, deg in ops:
                d = qmul(qmul(qinv(qp), qaxis(AX[axis], deg)), qp)
                trs[i][1] = qnorm(qmul(d, trs[i][1]))
        for name, dw in key.get("move", {}).items():
            i = self.by[name]
            pm = g0[self.parent[i]]
            ip = inv_affine(pm)
            dl = (ip[0] * dw[0] + ip[1] * dw[1] + ip[2] * dw[2], ip[4] * dw[0] + ip[5] * dw[1] + ip[6] * dw[2],
                  ip[8] * dw[0] + ip[9] * dw[1] + ip[10] * dw[2])
            trs[i][0] = tuple(a + b for a, b in zip(trs[i][0], dl))
        for name, s in key.get("scale", {}).items():
            i = self.by[name]
            s = s if isinstance(s, (list, tuple)) else (s, s, s)
            trs[i][2] = tuple(a * b for a, b in zip(trs[i][2], s))
        feet = key.get("feet", "ik")
        for side in ("L", "R"):
            self.place_foot(trs, g0, side, feet, key.get("foot_move", {}).get(side, (0, 0, 0)))
        return trs

    def place_foot(self, trs, g0, side, mode, dmove):
        up, lo, ft, end = (self.by["UpperLeg." + side], self.by["LowerLeg." + side], self.by["Foot." + side], self.by["LowerLeg." + side + "_end"])
        if mode == "fk":
            # the foot rides the shin: its base offset from the shin end, carried by the shin
            rel = bc.mul(inv_affine(g0[lo]), g0[ft])
            g = self.globals(trs)
            want = bc.mul(g[lo], rel)
            gp = inv_affine(g[self.parent[ft]])
            loc = bc.mul(gp, want)
            q, s = mat_rot(loc)
            trs[ft][0] = (loc[3], loc[7], loc[11]); trs[ft][1] = q
            return
        # ik: the foot stays where the base frame has it (plus dmove, model units); the leg is solved to reach it
        if any(dmove):
            ip = inv_affine(g0[self.parent[ft]])
            dl = (ip[0] * dmove[0] + ip[1] * dmove[1] + ip[2] * dmove[2], ip[4] * dmove[0] + ip[5] * dmove[1] + ip[6] * dmove[2],
                  ip[8] * dmove[0] + ip[9] * dmove[1] + ip[10] * dmove[2])
            trs[ft][0] = tuple(a + b for a, b in zip(trs[ft][0], dl))
        g = self.globals(trs)
        # the ankle the shin must reach: where the base frame had the shin end, relative to the foot
        rel = bc.mul(inv_affine(g0[ft]), g0[end])
        target_m = bc.mul(g[ft], rel)
        target = (target_m[3], target_m[7], target_m[11])
        hip = (g[up][3], g[up][7], g[up][11])
        knee0 = (g[lo][3], g[lo][7], g[lo][11])
        ank0 = (g[end][3], g[end][7], g[end][11])
        a = math.dist(hip, knee0); b = math.dist(knee0, ank0)
        d = max(1e-9, min(a + b - 1e-6, math.dist(hip, target)))
        # the knee bends forward (+z) in the plane of hip, target and her front
        dirv = tuple((t - h) / max(1e-9, math.dist(hip, target)) for t, h in zip(target, hip))
        fwd = (0.0, 0.0, 1.0)
        side_ax = (dirv[1] * fwd[2] - dirv[2] * fwd[1], dirv[2] * fwd[0] - dirv[0] * fwd[2], dirv[0] * fwd[1] - dirv[1] * fwd[0])
        n = math.sqrt(sum(x * x for x in side_ax)) or 1.0
        side_ax = tuple(x / n for x in side_ax)
        bend = (side_ax[1] * dirv[2] - side_ax[2] * dirv[1], side_ax[2] * dirv[0] - side_ax[0] * dirv[2], side_ax[0] * dirv[1] - side_ax[1] * dirv[0])
        cosA = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2 * a * d)))
        sa = math.sqrt(max(0.0, 1 - cosA * cosA))
        # bend points away from her front for side x dir; choose the one with +z
        if bend[2] < 0:
            bend = tuple(-x for x in bend)
        knee = tuple(h + a * (cosA * dv + sa * bv) for h, dv, bv in zip(hip, dirv, bend))
        # thigh: rotate its current global so its bone (toward the knee) points at the new knee
        def aim(i, frm, to_now, to_want):
            v0 = tuple(x - y for x, y in zip(to_now, frm)); v1 = tuple(x - y for x, y in zip(to_want, frm))
            n0 = math.sqrt(sum(x * x for x in v0)) or 1.0; n1 = math.sqrt(sum(x * x for x in v1)) or 1.0
            sw = q_between(tuple(x / n0 for x in v0), tuple(x / n1 for x in v1))
            gq, _ = mat_rot(g[i])
            self.set_global_rot(trs, g, i, qmul(sw, gq))
        aim(up, hip, knee0, knee)
        g = self.globals(trs)
        knee_now = (g[lo][3], g[lo][7], g[lo][11]); ank_now = (g[end][3], g[end][7], g[end][11])
        aim(lo, knee_now, ank_now, target)


# ---------------------------------------------------------------- clips
def ease(k, kind):
    k = max(0.0, min(1.0, k))
    if kind == "in":
        return k * k * k
    if kind == "out":
        return 1 - (1 - k) ** 3
    if kind == "lin":
        return k
    return k * k * (3 - 2 * k)


def P(**kw):
    return kw


# Keys: t (s), base (source clip, time), rot {bone: [(axis, deg)...]}, move {bone: (x, y, z) model units}, scale, feet
# ik/fk, ease (how the pose eases INTO this key: smooth, in, out, lin). Model: about 2.1 units tall, front +z.
def clips():
    legs_back = {"UpperLeg.L": [("pitch", 35)], "UpperLeg.R": [("pitch", 35)], "LowerLeg.L": [("pitch", 25)], "LowerLeg.R": [("pitch", 25)]}
    C = {}
    # a deep crouch before a leap: hips drop, chest over the knees, arms swung back, head up at the target
    crouch = P(base=("Idle", 0.0), move={"Body": (0, -0.42, -0.08)},
               rot={"Body": [("pitch", 10)], "Torso": [("pitch", 26)], "Head": [("pitch", -30)], "UpperArm.L": [("pitch", ARM_UP), ("roll", 8)],
                    "UpperArm.R": [("pitch", ARM_UP), ("roll", -8)], "LowerArm.L": [("pitch", ARM_LO)], "LowerArm.R": [("pitch", ARM_LO)]})
    C["Crouch"] = [dict(t=0.0, base=("Idle", 0.0)),
                   dict(crouch, t=0.16, ease="out"),
                   dict(crouch, t=0.3, move={"Body": (0, -0.47, -0.09)}, ease="smooth")]
    # the launch: legs fire straight down and back, pushing off; the body stays upright, arms lifting
    launch = P(base=("Idle", 0.0), feet="fk", move={"Body": (0, 0.08, 0)},
               rot={"Torso": [("pitch", -6)], "Head": [("pitch", -12)],
                    "UpperLeg.L": [("pitch", 48)], "UpperLeg.R": [("pitch", 40)], "LowerLeg.L": [("pitch", 10)], "LowerLeg.R": [("pitch", 14)],
                    "UpperArm.L": [("pitch", -15), ("roll", 10)], "UpperArm.R": [("pitch", -15), ("roll", -10)]})
    C["Launch"] = [dict(crouch, t=0.0), dict(launch, t=0.1, ease="in"), dict(launch, t=0.18, rot=dict(launch["rot"], **legs_back))]
    # tucked in the air: knees up to the belly, arms drawn in, head forward
    tuck = P(base=("Idle", 0.0), feet="fk",
             rot={"UpperLeg.L": [("pitch", -70)], "UpperLeg.R": [("pitch", -62)], "LowerLeg.L": [("pitch", 115)], "LowerLeg.R": [("pitch", 108)],
                  "Torso": [("pitch", 12)], "Head": [("pitch", 8)], "UpperArm.L": [("pitch", TUCK_ARM), ("roll", 8)], "UpperArm.R": [("pitch", TUCK_ARM), ("roll", -8)]})
    C["Tuck"] = [dict(launch, t=0.0), dict(tuck, t=0.14, ease="out"),
                 dict(tuck, t=0.4, rot=dict(tuck["rot"], **{"UpperLeg.L": [("pitch", -76)], "UpperLeg.R": [("pitch", -68)]})),
                 dict(tuck, t=0.6)]
    # the descent of every leap (the stomp): upright, the hind legs reaching straight down at the golem, feet first,
    # the arms swinging out wide for balance, the head down at the target
    def reach(k, arms):
        return P(base=("Idle", 0.0), feet="fk", move={"Body": (0, 0.05 * k, 0)},
                 rot={"Head": [("pitch", 14 * k)], "Torso": [("pitch", 4 * k)],
                      "UpperLeg.L": [("pitch", 10 * k), ("roll", 6 * k)], "UpperLeg.R": [("pitch", 10 * k), ("roll", -6 * k)],
                      "LowerLeg.L": [("pitch", -8 * k)], "LowerLeg.R": [("pitch", -8 * k)],
                      "UpperArm.L": [("roll", arms), ("pitch", -10)], "UpperArm.R": [("roll", -arms), ("pitch", -10)],
                      "LowerArm.L": [("roll", arms * 0.3)], "LowerArm.R": [("roll", -arms * 0.3)]})
    C["Descend"] = [dict(tuck, t=0.0), dict(reach(0.5, 30), t=0.22, ease="out"), dict(reach(1.0, 55), t=0.45),
                    dict(reach(1.0, 62), t=0.6)]
    # the slip on her own puddle: feet shoot out forward, she slams onto her back, legs kicking at the air, then rocks
    # forward and rolls back up onto her feet
    def back(kickL, kickR, arms, head=0.0):
        return P(base=("Idle", 0.0), feet="fk", move={"Body": (0, -0.30, -0.35)},
                 rot={"Body": [("pitch", -92)], "Head": [("pitch", 30 + head)], "Neck": [("pitch", 10)],
                      "UpperLeg.L": [("pitch", -55 - kickL)], "UpperLeg.R": [("pitch", -55 - kickR)],
                      "LowerLeg.L": [("pitch", 40 + kickL * 1.4)], "LowerLeg.R": [("pitch", 40 + kickR * 1.4)],
                      "UpperArm.L": [("roll", 50 + arms), ("pitch", 30)], "UpperArm.R": [("roll", -50 - arms), ("pitch", 30)]})
    feet_out = P(base=("Idle", 0.0), feet="fk", move={"Body": (0, -0.1, -0.1)},
                 rot={"Body": [("pitch", -35)], "Head": [("pitch", 20)],
                      "UpperLeg.L": [("pitch", -95)], "UpperLeg.R": [("pitch", -80)], "LowerLeg.L": [("pitch", 20)], "LowerLeg.R": [("pitch", 30)],
                      "UpperArm.L": [("roll", 80), ("pitch", 60)], "UpperArm.R": [("roll", -80), ("pitch", 60)]})
    rock = P(base=("Idle", 0.0), feet="fk", move={"Body": (0, -0.24, -0.05)},
             rot={"Body": [("pitch", -20)], "Head": [("pitch", -5)], "Torso": [("pitch", 30)],
                  "UpperLeg.L": [("pitch", -80)], "UpperLeg.R": [("pitch", -80)], "LowerLeg.L": [("pitch", 130)], "LowerLeg.R": [("pitch", 130)],
                  "UpperArm.L": [("pitch", 40)], "UpperArm.R": [("pitch", 40)]})
    C["Slip"] = [dict(t=0.0, base=("Idle", 0.0)),
                 dict(feet_out, t=0.12, ease="in"),
                 dict(back(0, 0, 0), t=0.26, ease="in"),
                 dict(back(-10, 25, 25, 8), t=0.36, ease="out"),
                 dict(back(30, -15, -10, -6), t=0.5),
                 dict(back(-15, 35, 30, 10), t=0.64),
                 dict(back(35, -10, -15, -8), t=0.78),
                 dict(back(-5, 30, 25, 6), t=0.92),
                 dict(back(20, 0, 0, 0), t=1.06),
                 dict(rock, t=1.28, ease="smooth"),
                 dict(t=1.5, base=("Idle", 0.0), ease="out")]
    # the throat swells: she rears back, head up, throat and belly puffing out
    swell = P(base=("Idle", 0.0), move={"Body": (0, -0.05, 0)},
              rot={"Torso": [("pitch", -14)], "Neck": [("pitch", -8)], "Head": [("pitch", -26)],
                   "UpperArm.L": [("pitch", 15), ("roll", 12)], "UpperArm.R": [("pitch", 15), ("roll", -12)]},
              scale={"Neck": (1.28, 1.0, 1.32), "Torso": (1.08, 1.0, 1.12)})
    C["Swell"] = [dict(t=0.0, base=("Idle", 0.0)), dict(swell, t=0.22, ease="out"),
                  dict(swell, t=0.4, scale={"Neck": (1.36, 1.0, 1.42), "Torso": (1.1, 1.0, 1.15)})]
    # the spit: the head snaps forward and down, throat emptying, the body following
    spew = P(base=("Idle", 0.0), move={"Body": (0, -0.08, 0.05)},
             rot={"Torso": [("pitch", 22)], "Neck": [("pitch", 10)], "Head": [("pitch", 30)],
                  "UpperArm.L": [("pitch", 25)], "UpperArm.R": [("pitch", 25)]},
             scale={"Neck": (0.95, 1.0, 0.92)})
    C["Spew"] = [dict(swell, t=0.0, scale={"Neck": (1.36, 1.0, 1.42), "Torso": (1.1, 1.0, 1.15)}),
                 dict(spew, t=0.08, ease="in"), dict(spew, t=0.22, rot=dict(spew["rot"], Head=[("pitch", 22)])),
                 dict(t=0.45, base=("Idle", 0.0), ease="smooth")]
    return C


def build(rig, keys):
    poses = [rig.pose(k) for k in keys]
    length = keys[-1]["t"]
    n = max(2, int(round(length * FPS_OUT)) + 1)
    times = [length * i / (n - 1) for i in range(n)]
    out = {i: ([], [], []) for i in rig.joints}
    for t in times:
        s = 0
        while s + 1 < len(keys) - 1 and keys[s + 1]["t"] <= t:
            s += 1
        k0, k1 = keys[s], keys[min(s + 1, len(keys) - 1)]
        span = max(1e-6, k1["t"] - k0["t"])
        e = ease((t - k0["t"]) / span, k1.get("ease", "smooth"))
        a, b = poses[s], poses[min(s + 1, len(keys) - 1)]
        for i in rig.joints:
            ta, ra, sa = a[i]; tb, rb, sb = b[i]
            out[i][0].append(tuple(x + (y - x) * e for x, y in zip(ta, tb)))
            out[i][1].append(bc.slerp(ra, rb, e))
            out[i][2].append(tuple(x + (y - x) * e for x, y in zip(sa, sb)))
    return times, out


def append_anim(rig, name, times, out, blob, views, accs):
    def acc(data, typ, comps):
        off = len(blob)
        flat = [x for v in data for x in (v if isinstance(v, tuple) else (v,))]
        blob.extend(struct.pack("<%df" % len(flat), *flat))
        while len(blob) % 4:
            blob.append(0)
        views.append({"buffer": 0, "byteOffset": off, "byteLength": 4 * len(flat)})
        a = {"bufferView": len(views) - 1, "componentType": 5126, "count": len(data), "type": typ}
        if typ == "SCALAR":
            a["min"] = [min(data)]; a["max"] = [max(data)]
        accs.append(a)
        return len(accs) - 1
    tin = acc(times, "SCALAR", 1)
    samplers, channels = [], []
    for i, (tr, rr, ss) in out.items():
        for path, vals, typ in (("translation", tr, "VEC3"), ("rotation", rr, "VEC4"), ("scale", ss, "VEC3")):
            samplers.append({"input": tin, "output": acc(vals, typ, 3), "interpolation": "LINEAR"})
            channels.append({"sampler": len(samplers) - 1, "target": {"node": i, "path": path}})
    return {"name": name, "samplers": samplers, "channels": channels}


def main():
    src, dst = sys.argv[1], sys.argv[2]
    rig = Rig(src)
    j = rig.j
    blob = bytearray(rig.bin)
    while len(blob) % 4:
        blob.append(0)
    views, accs = j["bufferViews"], j["accessors"]
    for name, keys in clips().items():
        times, out = build(rig, keys)
        j["animations"].append(append_anim(rig, name, times, out, blob, views, accs))
        print(f"{name}: {len(keys)} keys, {times[-1]:.2f} s")
    j["buffers"][0]["byteLength"] = len(blob)
    js = json.dumps(j, separators=(",", ":")).encode()
    while len(js) % 4:
        js += b" "
    total = 12 + 8 + len(js) + 8 + len(blob)
    with open(dst, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, total))
        f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(blob), b"BIN\x00")); f.write(blob)
    print(f"{dst}: {len(j['animations'])} animations")


if __name__ == "__main__":
    main()
