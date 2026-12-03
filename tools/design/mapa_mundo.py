#!/usr/bin/env python3
"""World map check: every room of every zone at its mapxy (RoomDef mapX/mapY = top-left cell), as the game's world page
draws it (Assets/Nucleo/Scripts/Gameplay/WorldMap.cs mirrors these rules). A room covers cells sized from its grid
(CELL_W x CELL_H tiles a cell, at least one), and a door sits on the cell of its edge nearest its middle; two linked rooms
meet when their door cells touch across the edge. Prints observations only:

  solape: G5 y S1                      two rooms on the same cell
  puerta lejos: G8.1 -> G7 (2)         the neighbour's door is in line with this door but N cells away
  puerta torcida: L3.5 -> L5           the neighbour is on the door's side but its door is not in line
  puerta al revés: G2.4 -> G8          the neighbour is not on the side of the door at all
  zona suelta: S4                      a room touching no room of its own zone (zones should read as one block)

A door's side is the edge of the room its digit sits on (mapa_layout.door_span); a door off every edge (a fall
point such as P3.9 -> G1.P) takes the other end's side reversed. Cells: x right, y down.

Usage:
  python3 -I tools/design/mapa_mundo.py                 observations for Assets/Nucleo/Data/Zones/*.json
  python3 -I tools/design/mapa_mundo.py --proponer      also searches a layout with fewer findings and prints it as
                                                        "ID x y" lines (a proposal to copy into salas_*.py by hand
                                                        or with --aplicar)
  python3 -I tools/design/mapa_mundo.py --aplicar FILE  writes the "ID x y" lines of FILE into the mapxy=(x, y) of
                                                        each room's save() in tools/design/salas_*.py
"""
import glob
import json
import os
import random
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import mapa_layout as ml  # noqa: E402

CELL_W, CELL_H = 40, 22
DIRS = {"L": (-1, 0), "R": (1, 0), "T": (0, -1), "B": (0, 1)}
OPP = {"L": "R", "R": "L", "T": "B", "B": "T"}


def load(paths=None):
    """rooms {id: room dict with 'zone'}, from the zone jsons."""
    rooms = {}
    for p in paths or sorted(glob.glob(os.path.join(ROOT, "Assets/Nucleo/Data/Zones/*.json"))):
        z = json.load(open(p, encoding="utf-8"))
        for r in z["rooms"]:
            r = dict(r)
            r["zone"] = z["zone"]
            rooms[r["id"]] = r
    return rooms


def side(room, door):
    sp = ml.door_span(room["grid"], door) if door else None
    return sp[0] if sp else None


def cells(room):
    """Size of a room in map cells (w, h)."""
    w, h = ml.size(room)
    return max(1, round(w / CELL_W)), max(1, round(h / CELL_H))


def door_cell(room, door, s):
    """Offset (cx, cy) of the cell of <room> its door on side s sits on (an off-edge door: the middle of side s)."""
    cw, ch = cells(room)
    w, h = ml.size(room)
    sp = ml.door_span(room["grid"], door) if door else None
    if sp and sp[0] == s:
        mid = (sp[1] + sp[2] + 1) / 2
        k = min(int(mid * (ch if s in "LR" else cw) / (h if s in "LR" else w)), (ch if s in "LR" else cw) - 1)
    else:
        k = ((ch if s in "LR" else cw) - 1) // 2
    return {"L": (0, k), "R": (cw - 1, k), "T": (k, 0), "B": (k, ch - 1)}[s]


def links(rooms):
    """Each door pair once: (a, doorA, b, doorB, side of a's door)."""
    out, seen = [], set()
    for a, r in rooms.items():
        for e in r.get("exits") or []:
            b = e["to"]
            if b not in rooms:
                continue
            db = e.get("toDoor") or "1"
            key = tuple(sorted([(a, e["door"]), (b, db)]))
            if key in seen:
                continue
            seen.add(key)
            s = side(r, e["door"])
            if s is None:
                s2 = side(rooms[b], db)
                s = OPP[s2] if s2 else None
            if s:
                out.append((a, e["door"], b, db, s))
    return out


def expected(rooms, pos, a, da, b, db, s):
    """Top-left cell where b would sit so its door cell touches a's across side s."""
    ca = door_cell(rooms[a], da, s)
    cb = door_cell(rooms[b], db, OPP[s])
    ux, uy = DIRS[s]
    return (pos[a][0] + ca[0] + ux - cb[0], pos[a][1] + ca[1] + uy - cb[1])


def classify(rooms, pos, link):
    """'' when the doors meet, or 'lejos' / 'torcida' / 'al revés'; and how far along."""
    a, da, b, db, s = link
    ex = expected(rooms, pos, a, da, b, db, s)
    dx, dy = pos[b][0] - ex[0], pos[b][1] - ex[1]
    ux, uy = DIRS[s]
    along = dx * ux + dy * uy
    across = abs(dx * uy) + abs(dy * ux)
    if not dx and not dy:
        return "", 0
    if along < 0:
        return "al revés", along
    if across:
        return "torcida", along
    return "lejos", along + 1


def rect(rooms, pos, i):
    cw, ch = cells(rooms[i])
    return pos[i][0], pos[i][1], cw, ch


def touch(r1, r2, gap):
    (ax, ay, aw, ah), (bx, by, bw, bh) = r1, r2
    return ax - gap < bx + bw and bx - gap < ax + aw and ay - gap < by + bh and by - gap < ay + ah


def findings(rooms, pos=None):
    pos = pos or {i: (r["mapX"], r["mapY"]) for i, r in rooms.items()}
    out = []
    ids = list(rooms)
    for n, i in enumerate(ids):
        for j in ids[n + 1:]:
            if touch(rect(rooms, pos, i), rect(rooms, pos, j), 0):
                out.append(f"solape: {i} y {j}")
    for lk in links(rooms):
        k, n = classify(rooms, pos, lk)
        if k == "lejos":
            out.append(f"puerta lejos: {lk[0]}.{lk[1]} -> {lk[2]} ({n})")
        elif k:
            out.append(f"puerta {k}: {lk[0]}.{lk[1]} -> {lk[2]}")
    for i, r in rooms.items():
        mates = [j for j, q in rooms.items() if j != i and q["zone"] == r["zone"]]
        if mates and not any(touch(rect(rooms, pos, i), rect(rooms, pos, j), 1) for j in mates):
            out.append(f"zona suelta: {i}")
    return out


def cost(rooms, lk, pos):
    c = 0.0
    ids = list(rooms)
    rs = {i: rect(rooms, pos, i) for i in ids}
    for n, i in enumerate(ids):
        for j in ids[n + 1:]:
            if touch(rs[i], rs[j], 0):
                (ax, ay, aw, ah), (bx, by, bw, bh) = rs[i], rs[j]
                c += 40 * (min(ax + aw, bx + bw) - max(ax, bx)) * (min(ay + ah, by + bh) - max(ay, by))
    for l in lk:
        k, n = classify(rooms, pos, l)
        c += {"": 0, "lejos": 2 * (n - 1), "torcida": 6 + abs(n), "al revés": 20}[k]
    zs = {}
    for i, r in rooms.items():
        zs.setdefault(r["zone"], []).append(pos[i])
    for z, ps in zs.items():
        cx = sum(p[0] for p in ps) / len(ps)
        cy = sum(p[1] for p in ps) / len(ps)
        c += 0.1 * sum(abs(p[0] - cx) + abs(p[1] - cy) for p in ps)
    return c


def propose(rooms, seed=7, iters=60000):
    rnd = random.Random(seed)
    lk = links(rooms)
    pos = {i: (r["mapX"], r["mapY"]) for i, r in rooms.items()}
    ids = list(rooms)
    cur = cost(rooms, lk, pos)
    best, bestc = dict(pos), cur
    for t in range(iters):
        temp = 3.0 * (1 - t / iters) + 0.05
        i = rnd.choice(ids)
        old = pos[i]
        if rnd.random() < 0.15:  # move a whole zone
            z = rooms[i]["zone"]
            dx, dy = rnd.choice(list(DIRS.values()))
            moved = {j: pos[j] for j in ids if rooms[j]["zone"] == z}
            for j in moved:
                pos[j] = (pos[j][0] + dx, pos[j][1] + dy)
        else:
            moved = {i: old}
            # snap next to a linked neighbour on the door's side, or a random step
            opts = []
            for l in lk:
                a, da, b, db, s = l
                if b == i:
                    opts.append(expected(rooms, pos, a, da, b, db, s))
                elif a == i:
                    e = expected(rooms, pos, b, db, a, da, OPP[s])
                    opts.append(e)
            if opts and rnd.random() < 0.7:
                pos[i] = rnd.choice(opts)
            else:
                dx, dy = rnd.choice(list(DIRS.values()))
                pos[i] = (old[0] + dx, old[1] + dy)
        new = cost(rooms, lk, pos)
        if new <= cur or rnd.random() < pow(2.718, (cur - new) / temp):
            cur = new
            if cur < bestc:
                best, bestc = dict(pos), cur
        else:
            pos.update(moved)
    mx = min(p[0] for p in best.values())
    my = min(p[1] for p in best.values())
    return {i: (p[0] - mx, p[1] - my) for i, p in best.items()}, bestc


def apply(path):
    want = {}
    for line in open(path, encoding="utf-8"):
        parts = line.split()
        if len(parts) == 3:
            want[parts[0]] = (int(parts[1]), int(parts[2]))
    done = set()
    for f in sorted(glob.glob(os.path.join(ROOT, "tools/design/salas_*.py"))):
        src = open(f, encoding="utf-8").read()
        out, at = [], 0
        for m in re.finditer(r'Room\("([A-Z]+\d+)"', src):
            rid = m.group(1)
            if rid not in want:
                continue
            mm = re.compile(r"mapxy=\((-?\d+), (-?\d+)\)").search(src, m.end())
            if not mm or mm.start() < at:
                continue
            out.append(src[at:mm.start()])
            out.append("mapxy=(%d, %d)" % want[rid])
            at = mm.end()
            done.add(rid)
        out.append(src[at:])
        new = "".join(out)
        if new != src:
            open(f, "w", encoding="utf-8").write(new)
    missing = sorted(set(want) - done)
    print(f"mapxy escritos: {len(done)}; sin encontrar: {' '.join(missing) or 'ninguno'}")


def main():
    args = sys.argv[1:]
    if args[:1] == ["--aplicar"]:
        apply(args[1])
        return
    rooms = load()
    fs = findings(rooms)
    print(f"mundo: {len(rooms)} salas, {len({r['zone'] for r in rooms.values()})} zonas, {len(fs)} observaciones")
    for f in fs:
        print("  " + f)
    if args[:1] == ["--proponer"]:
        pos, c = propose(rooms, seed=int(args[1]) if len(args) > 1 else 7)
        fs = findings(rooms, pos)
        print(f"propuesta (coste {c:.1f}, {len(fs)} observaciones):")
        for f in fs:
            print("  " + f)
        for i in rooms:
            print(i, *pos[i])


if __name__ == "__main__":
    main()
