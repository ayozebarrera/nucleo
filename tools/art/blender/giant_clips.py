#!/usr/bin/env python3
"""New animation clips for El Capataz, keyframed on the original rig of Quaternius "Giant" (CC0, poly.pizza/m/BldaiPtyJa).

Usage:
  tools/art/blender/giant_clips.py <giant.glb> <out.glb>
  then bake as the shipped model, with the new clips added at the end:
    tools/art/bake_creature.py <out.glb> c1.bytes --clip "<armature>|Idle=Idle@8" --clip "...|Attack=Slam@12"
      --clip "...|Run=Run@12" --clip "...|Walk=Walk@10" --clip "...|Death=Death@12" --clip "...|HitRecieve=Hit@12"
      --clip Paw=Paw@20 --clip Skid=Skid@20 --clip Burn=Burn@20
      --bone-scale Head=0.82 --split Leg.L=Legs --split Leg.R=Legs --split Head=Head --split Arm.L=Arms --split Arm.R=Arms
    tools/art/reshape_creature.py c1.bytes capataz.bytes --grow Arms=1.1,1.3 --scale x=0.5 --scale y=0.5 --scale z=0.5
  (that pipeline, without the three new clips, rebuilds the model shipped before them byte for byte) and check each clip
  by eye: blender -b -P tools/art/blender/preview_clip.py -- <out.glb> <Name> <strip.png> 8 -40

The source's clips are a brute's walk, run, overhead smash, flinch and fall. The charge mechanic (design/combate/
jefes-mecanicas.md, F6) needs three more: a bull's paw before the charge (head and shoulders down, one foot scraping
back), the skid at the end of the run (leaning back, the front foot braced, arms thrown forward) and the burn when he
charges into a full crucible (recoil up with the arms flung high, then hunched and flailing at the slag on his legs,
stamping, and straightening). The rig is one bone per limb (Body, Head, Arm.L/R, Leg.L/R under Root), so a key is a
source frame plus rotations about the model's axes (+Y up, +Z his front; "pitch" +deg tips an up-pointing bone forward
and swings a down-pointing limb back; "roll" +deg lifts the left arm (+x) out to the side) and moves of the body.

Reuses the key/ease/write machinery of frog_clips.py (pure Python, no Blender needed to author). Emits the new file and a
summary; never judges.
"""
import json
import os
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import frog_clips as fc  # noqa: E402


class GiantRig(fc.Rig):
    """The frog's rig reader without its foot IK (the giant's legs are single rigid bones)."""

    def pose(self, key):
        clip, t = key.get("base", ("Idle", 0.0))
        trs = self.base(clip, t)
        g0 = self.globals(trs)
        for name, ops in key.get("rot", {}).items():
            i = self.by[name]
            qp, _ = fc.mat_rot(g0[self.parent[i]])
            for axis, deg in ops:
                d = fc.qmul(fc.qmul(fc.qinv(qp), fc.qaxis(fc.AX[axis], deg)), qp)
                trs[i][1] = fc.qnorm(fc.qmul(d, trs[i][1]))
        for name, dw in key.get("move", {}).items():
            i = self.by[name]
            ip = fc.inv_affine(g0[self.parent[i]])
            dl = (ip[0] * dw[0] + ip[1] * dw[1] + ip[2] * dw[2], ip[4] * dw[0] + ip[5] * dw[1] + ip[6] * dw[2],
                  ip[8] * dw[0] + ip[9] * dw[1] + ip[10] * dw[2])
            trs[i][0] = tuple(a + b for a, b in zip(trs[i][0], dl))
        return trs


P = fc.P


def clips():
    C = {}
    # The paw (charge telegraph, a loop): head and shoulders down like a bull, arms hanging forward, the left foot
    # braced ahead while the right one scrapes back along the floor and comes forward again.
    def paw(scrape, nod):
        return P(base=("Idle", 0.0), move={"Body": (0, -0.16, 0.05)},
                 rot={"Body": [("pitch", 20 + nod)], "Head": [("pitch", 6 - nod * 2)],
                      "Arm.L": [("pitch", -28), ("roll", 12)], "Arm.R": [("pitch", -28), ("roll", -12)],
                      "Leg.L": [("pitch", -14)], "Leg.R": [("pitch", scrape)]})
    C["Paw"] = [dict(paw(-12, 0), t=0.0), dict(paw(34, 3), t=0.2, ease="in"), dict(paw(-12, 0), t=0.4, ease="out")]
    # The skid at the end of the run: he leans back hard, the front leg braced ahead, the back one trailing, the arms
    # thrown forward for balance; then the weight comes back over his feet.
    skid = P(base=("Idle", 0.0), move={"Body": (0, -0.18, -0.12)},
             rot={"Body": [("pitch", -16)], "Head": [("pitch", 12)],
                  "Arm.L": [("pitch", -70), ("roll", 22)], "Arm.R": [("pitch", -55), ("roll", -28)],
                  "Leg.L": [("pitch", -34)], "Leg.R": [("pitch", -14)]})
    settle = P(base=("Idle", 0.0), move={"Body": (0, -0.1, 0.02)},
               rot={"Body": [("pitch", 8)], "Head": [("pitch", 4)], "Arm.L": [("pitch", -15)], "Arm.R": [("pitch", -12)],
                    "Leg.L": [("pitch", -12)], "Leg.R": [("pitch", 8)]})
    C["Skid"] = [dict(t=0.0, base=("Run", 0.17)), dict(skid, t=0.1, ease="out"),
                 dict(skid, t=0.28, rot=dict(skid["rot"], Body=[("pitch", -20)])),
                 dict(settle, t=0.45, ease="smooth"), dict(t=0.6, base=("Idle", 0.0), ease="smooth")]
    # The burn: the slag splashes up his legs. He recoils up, arms flung high and head thrown back; then hunches over,
    # slapping at his legs, stamping one foot then the other; then straightens, shaking it off.
    recoil = P(base=("Idle", 0.0), move={"Body": (0, 0.03, -0.05)},
               rot={"Body": [("pitch", -16)], "Head": [("pitch", -28)],
                    "Arm.L": [("pitch", -140), ("roll", 40)], "Arm.R": [("pitch", -125), ("roll", -45)],
                    "Leg.L": [("pitch", -10)], "Leg.R": [("pitch", 14)]})

    def flail(side, k=1.0):
        a, b = (-95, -20) if side else (-20, -95)
        return P(base=("Idle", 0.0), move={"Body": (0, -0.2, 0.06)},
                 rot={"Body": [("pitch", 26 * k), ("roll", (6 if side else -6) * k)], "Head": [("pitch", 10), ("yaw", 14 if side else -14)],
                      "Arm.L": [("pitch", a), ("roll", 20)], "Arm.R": [("pitch", b), ("roll", -20)],
                      "Leg.L": [("pitch", -30 if side else 6)], "Leg.R": [("pitch", 6 if side else -30)]})
    C["Burn"] = [dict(t=0.0, base=("Run", 0.17)),
                 dict(recoil, t=0.14, ease="out"),
                 dict(recoil, t=0.3, rot=dict(recoil["rot"], Head=[("pitch", -34)])),
                 dict(flail(True), t=0.45, ease="in"),
                 dict(flail(False), t=0.66),
                 dict(flail(True), t=0.87),
                 dict(flail(False), t=1.08),
                 dict(flail(True, 0.6), t=1.28),
                 dict(t=1.5, base=("Idle", 0.0), ease="smooth")]
    return C


def main():
    src, dst = sys.argv[1], sys.argv[2]
    rig = GiantRig(src)
    j = rig.j
    blob = bytearray(rig.bin)
    while len(blob) % 4:
        blob.append(0)
    views, accs = j["bufferViews"], j["accessors"]
    for name, keys in clips().items():
        times, out = fc.build(rig, keys)
        j["animations"].append(fc.append_anim(rig, name, times, out, blob, views, accs))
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
