#!/usr/bin/env python3
"""World map check: every room of every zone at its mapxy (RoomDef mapX/mapY = top-left cell), as the game's world page
draws it (Assets/Nucleo/Scripts/Gameplay/WorldMap.cs mirrors these rules). A room covers cells sized from its grid
(CELL_W x CELL_H tiles a cell, at least one, and along an edge at least one per room its doors there lead to), and a
door sits on the cell of its edge nearest its middle (doors to different rooms on one cell spread to neighbouring
cells, in order); two linked rooms meet when their door cells touch across the edge. The map has to add up so the
player does not get lost (design/mapa/mapa-cuadra.md): a drop leads to the room straight below it, a side door to the
room beside it at its height. Prints a count of the door pairs and observations only (tools/design/check_rooms.sh decides what fails):

  solape: G5 y S1 (1 celda)                        two rooms on the same cell
  bajada desalineada: B12.2 -> G7.5 (G7 está ...)  a floor/ceiling door whose other end is not straight below/above it
  puerta a otra altura: G3.4 -> S1.1 (S1 está ...) a side door whose other end is not at its height
  puerta al revés: G2.4 -> G8.2 (...)              the other end is not on the side of the door at all
  puerta lejos: G7.2 -> G8.1 (3) cruza G5          in line but N cells away (a bar spans the gap; "cruza" names the
                                                   rooms the bar passes under)
  zona suelta: S4                                  a room touching no room of its own zone

A door's side is the edge of the room its digit sits on (mapa_layout.door_span); a door off every edge (a fall
point such as P3.9 -> G1.P) takes the other end's side reversed. Cells: x right, y down.

Usage:
  python3 -I tools/design/mapa_mundo.py                 observations for Assets/Nucleo/Data/Zones/*.json
  python3 -I tools/design/mapa_mundo.py --proponer [SEED [ITERS]]
                                                        also searches a layout where every door pair is in line and
                                                        prints it as "ID x y" lines (a proposal to copy into
                                                        salas_*.py by hand or with --aplicar)
  python3 -I tools/design/mapa_mundo.py --aplicar FILE  writes the "ID x y" lines of FILE into the mapxy=(x, y) of
                                                        each room's save() in tools/design/salas_*.py
"""
import glob
import json
import math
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


def edge_doors(room, s):
    """Doors of <room> on its side s, top-to-bottom / left-to-right: [(door, room it leads to, middle along the edge)]."""
    out = []
    for e in room.get("exits") or []:
        sp = ml.door_span(room["grid"], e["door"])
        if sp and sp[0] == s:
            out.append((e["door"], e["to"], (sp[1] + sp[2] + 1) / 2))
    return sorted(out, key=lambda d: (d[2], d[0]))


def cells(room):
    """Size of a room in map cells (w, h): from its grid, at least one, and along each edge at least as many cells as
    rooms its doors on that edge lead to (so a drop to one room and a drop to another get a cell each)."""
    w, h = ml.size(room)
    cw, ch = max(1, round(w / CELL_W)), max(1, round(h / CELL_H))
    for s in "LRTB":
        n = len({d[1] for d in edge_doors(room, s)})
        if s in "TB":
            cw = max(cw, n)
        else:
            ch = max(ch, n)
    return cw, ch


def edge_cells(room, s):
    """{door: cell index along side s}: each door on the cell nearest its middle; when doors to different rooms land
    on the same cell they are spread, in order, to neighbouring cells (doors to the same room may share one)."""
    cw, ch = cells(room)
    w, h = ml.size(room)
    n, length = (ch, h) if s in "LR" else (cw, w)
    ds = edge_doors(room, s)
    k = [min(int(m * n / length), n - 1) for _, _, m in ds]
    for i in range(1, len(ds)):
        k[i] = max(k[i], k[i - 1] + (ds[i][1] != ds[i - 1][1]))
    for i in range(len(ds) - 1, -1, -1):
        k[i] = min(k[i], n - 1) if i == len(ds) - 1 else min(k[i], k[i + 1] - (ds[i][1] != ds[i + 1][1]))
        k[i] = max(k[i], 0)
    return {d[0]: k[i] for i, d in enumerate(ds)}


def door_cell(room, door, s):
    """Offset (cx, cy) of the cell of <room> its door on side s sits on (an off-edge door: the middle of side s)."""
    cw, ch = cells(room)
    k = edge_cells(room, s).get(door)
    if k is None:  # a door no exit names: the cell nearest its middle; a fall point: the edge's middle cell
        sp = ml.door_span(room["grid"], door) if door else None
        n, length = (ch, ml.size(room)[1]) if s in "LR" else (cw, ml.size(room)[0])
        k = min(int((sp[1] + sp[2] + 1) / 2 * n / length), n - 1) if sp and sp[0] == s else (n - 1) // 2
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


def gap(rooms, pos, link):
    """(dx, dy): how far b's door cell is from the cell just outside a's door (0, 0 when they meet)."""
    a, da, b, db, s = link
    ex = expected(rooms, pos, a, da, b, db, s)
    return pos[b][0] - ex[0], pos[b][1] - ex[1]


def crossed(rooms, pos, link):
    """Rooms the bar of a door in line but further away passes under (the gap between the two door cells)."""
    a, da, b, db, s = link
    ca = door_cell(rooms[a], da, s)
    ux, uy = DIRS[s]
    k, n = classify(rooms, pos, link)
    if k != "lejos":
        return []
    x, y = pos[a][0] + ca[0] + ux, pos[a][1] + ca[1] + uy
    out = []
    for step in range(n - 1):
        cx, cy = x + ux * step, y + uy * step
        for i in rooms:
            if i not in (a, b) and touch(rect(rooms, pos, i), (cx, cy, 1, 1), 0) and i not in out:
                out.append(i)
    return out


def describe(dx, dy):
    parts = []
    if dx:
        parts.append(f"{abs(dx)} a la {'derecha' if dx > 0 else 'izquierda'}")
    if dy:
        parts.append(f"{abs(dy)} {'abajo' if dy > 0 else 'arriba'}")
    return " y ".join(parts)


def findings(rooms, pos=None):
    """Observations, one line each (prefixes are what tools/design/check_rooms.sh reads):
    solape            two rooms on the same cell (how many cells)
    bajada desalineada   a floor/ceiling door whose other end is not straight below/above it (cells off)
    puerta a otra altura a side door whose other end is not at its height (cells off)
    puerta al revés   the other end is not on the door's side at all
    puerta lejos      in line but N cells away (a bar spans the gap; "cruza X" when the bar passes under rooms)
    zona suelta       a room touching no room of its own zone"""
    pos = pos or {i: (r["mapX"], r["mapY"]) for i, r in rooms.items()}
    out = []
    ids = list(rooms)
    for n, i in enumerate(ids):
        for j in ids[n + 1:]:
            ri, rj = rect(rooms, pos, i), rect(rooms, pos, j)
            if touch(ri, rj, 0):
                c = (min(ri[0] + ri[2], rj[0] + rj[2]) - max(ri[0], rj[0])) * (min(ri[1] + ri[3], rj[1] + rj[3]) - max(ri[1], rj[1]))
                out.append(f"solape: {i} y {j} ({c} celda{'s' if c != 1 else ''})")
    for lk in links(rooms):
        a, da, b, db, s = lk
        k, n = classify(rooms, pos, lk)
        name = f"{a}.{da} -> {b}.{db}"
        if not k:
            continue
        dx, dy = gap(rooms, pos, lk)
        if k == "lejos":
            cr = crossed(rooms, pos, lk)
            out.append(f"puerta lejos: {name} ({n})" + (f" cruza {' '.join(cr)}" if cr else ""))
        elif k == "al revés":
            out.append(f"puerta al revés: {name} ({b} está {describe(dx, dy)} de donde toca)")
        elif s in "TB":
            out.append(f"bajada desalineada: {name} ({b} está {describe(dx, dy)} de donde toca)")
        else:
            out.append(f"puerta a otra altura: {name} ({b} está {describe(dx, dy)} de donde toca)")
    for i, r in rooms.items():
        mates = [j for j, q in rooms.items() if j != i and q["zone"] == r["zone"]]
        if mates and not any(touch(rect(rooms, pos, i), rect(rooms, pos, j), 1) for j in mates):
            out.append(f"zona suelta: {i}")
    return out


def summary(rooms, pos=None):
    """Counts of the door pairs by how they sit: (pairs, meet, in line further, off)."""
    pos = pos or {i: (r["mapX"], r["mapY"]) for i, r in rooms.items()}
    ks = [classify(rooms, pos, lk)[0] for lk in links(rooms)]
    return len(ks), ks.count(""), ks.count("lejos"), len(ks) - ks.count("") - ks.count("lejos")


class Search:
    """The layout search behind --proponer. Every door pair is kept in line (a drop straight below its hole, a side door
    at its height) and no two rooms share a cell; within that, it shortens the pairs that cannot meet (loops whose
    rooms do not close on the grid), keeps their bars clear of other rooms, keeps each zone in one block and the world
    small. Moves keep the invariant: shifting a room one cell drags along every room whose pair would leave line or
    that it would overlap (a push), or a room jumps to where one of its pairs wants it when everything stays valid."""

    W_SIDE, W_DROP, W_FAR, W_CROSS, W_LOOSE, W_WIDE, W_TALL = 5, 10, 4, 60, 25, 1.0, 1.5

    def __init__(self, rooms):
        self.rooms, self.ids = rooms, list(rooms)
        self.lk = links(rooms)
        self.size = {i: cells(rooms[i]) for i in self.ids}
        self.dc = {l: (door_cell(rooms[l[0]], l[1], l[4]), door_cell(rooms[l[2]], l[3], OPP[l[4]])) for l in self.lk}
        self.mates = {i: [j for j in self.ids if j != i and rooms[j]["zone"] == rooms[i]["zone"]] for i in self.ids}
        self.nb = {i: [] for i in self.ids}
        for l in self.lk:
            self.nb[l[0]].append(l)
            self.nb[l[2]].append(l)

    def state(self, pos, l):
        """(along, across, first gap cell): how far b's door cell is past the cell just outside a's door, and off it."""
        a, _, b, _, s = l
        (ca, cb), (ux, uy) = self.dc[l], DIRS[s]
        ox, oy = pos[a][0] + ca[0] + ux, pos[a][1] + ca[1] + uy
        dx, dy = pos[b][0] + cb[0] - ox, pos[b][1] + cb[1] - oy
        return dx * ux + dy * uy, abs(dx * uy) + abs(dy * ux), (ox, oy)

    def valid(self, pos, l):
        along, across, _ = self.state(pos, l)
        return along >= 0 and not across

    def over(self, p, i, q, j):
        (ax, ay), (aw, ah), (bx, by), (bw, bh) = p, self.size[i], q, self.size[j]
        return ax < bx + bw and bx < ax + aw and ay < by + bh and by < ay + ah

    def push(self, pos, i, d, anchor=None):
        """Rooms that move when i moves one cell by d (None if that would move <anchor>)."""
        moved, grew = {i}, True
        while grew:
            grew = False
            at = {j: (pos[j][0] + d[0], pos[j][1] + d[1]) if j in moved else pos[j] for j in self.ids}
            for j in list(moved):
                others = [l[2] if l[0] == j else l[0] for l in self.nb[j] if not self.valid(at, l)]
                others += [o for o in self.ids if o != j and self.over(at[j], j, at[o], o)]
                for o in others:
                    if o in moved:
                        continue
                    if o == anchor:
                        return None
                    moved.add(o)
                    grew = True
        return moved

    def group(self, pos, i, size):
        """Up to <size> rooms of i's zone reached from i through pairs that meet."""
        group, edge = {i}, [i]
        while edge and len(group) < size:
            j = edge.pop()
            for l in self.nb[j]:
                o = l[2] if l[0] == j else l[0]
                if o not in group and self.rooms[o]["zone"] == self.rooms[i]["zone"] and self.state(pos, l)[:2] == (0, 0):
                    group.add(o)
                    edge.append(o)
                    if len(group) >= size:
                        break
        return group

    def cost(self, pos):
        occ = set()
        for i in self.ids:
            (x, y), (w, h) = pos[i], self.size[i]
            occ.update((xx, yy) for yy in range(y, y + h) for xx in range(x, x + w))
        c = 0.0
        for l in self.lk:
            along, across, (ox, oy) = self.state(pos, l)
            if along < 0 or across:
                c += 10000
            elif along:
                ux, uy = DIRS[l[4]]
                c += self.W_FAR + (self.W_DROP if l[4] in "TB" else self.W_SIDE) * along
                c += self.W_CROSS * sum((ox + ux * k, oy + uy * k) in occ for k in range(along))
        for i in self.ids:
            (x, y), (w, h) = pos[i], self.size[i]
            if self.mates[i] and not any(x - 1 < pos[j][0] + self.size[j][0] and pos[j][0] - 1 < x + w
                                         and y - 1 < pos[j][1] + self.size[j][1] and pos[j][1] - 1 < y + h
                                         for j in self.mates[i]):
                c += self.W_LOOSE
        xs = [pos[i][0] for i in self.ids] + [pos[i][0] + self.size[i][0] for i in self.ids]
        ys = [pos[i][1] for i in self.ids] + [pos[i][1] + self.size[i][1] for i in self.ids]
        return c + self.W_WIDE * (max(xs) - min(xs)) + self.W_TALL * (max(ys) - min(ys))

    def in_line(self, pos):
        """pos with every pair in line (rooms on their door's axis, never behind it): per axis, a system of difference
        constraints solved by Bellman-Ford from the current cells, so rooms move as little as the constraints ask."""
        pos = dict(pos)
        for axis in (0, 1):
            edges = []
            for l in self.lk:
                a, b, s = l[0], l[2], l[4]
                o = expected(self.rooms, {a: (0, 0)}, *l)[axis]
                if (axis == 0) != (s in "LR"):
                    edges += [(a, b, o), (b, a, -o)]
                elif DIRS[s][axis] > 0:
                    edges.append((b, a, -o))
                else:
                    edges.append((a, b, o))
            v = {i: pos[i][axis] for i in self.ids}
            for _ in range(len(self.ids) + 2):
                changed = False
                for a, b, c in edges:
                    if v[a] + c < v[b]:
                        v[b], changed = v[a] + c, True
                if not changed:
                    break
            else:
                raise SystemExit("no layout keeps every door pair in line (a loop that cannot close on the grid)")
            pos = {i: (v[i], pos[i][1]) if axis == 0 else (pos[i][0], v[i]) for i in self.ids}
        return pos

    def separate(self, pos, rnd):
        for _ in range(5000):
            ov = [(i, j) for n, i in enumerate(self.ids) for j in self.ids[n + 1:] if self.over(pos[i], i, pos[j], j)]
            if not ov:
                return pos
            i, j = rnd.choice(ov)
            if rnd.random() < 0.5:
                i, j = j, i
            opts = [(len(m), d, m) for d in DIRS.values() for m in [self.push(pos, i, d, anchor=j)] if m is not None]
            if opts:
                opts.sort(key=lambda t: t[0])
                _, d, m = opts[0] if rnd.random() < 0.7 else rnd.choice(opts)
                for k in m:
                    pos[k] = (pos[k][0] + d[0], pos[k][1] + d[1])
        raise SystemExit("could not separate the rooms")

    def run(self, pos, seed=7, iters=100000):
        rnd = random.Random(seed)
        pos = self.separate(self.in_line(pos), rnd)
        cur = self.cost(pos)
        best, bestc = dict(pos), cur
        steps = list(DIRS.values())
        for t in range(iters):
            temp = 6.0 * (1 - t / iters) + 0.05
            i = rnd.choice(self.ids)
            if rnd.random() < 0.3 and self.nb[i]:
                # jump: i (and, half the time, the rooms of its zone joined to it by pairs that meet) moves to where one
                # of the group's pairs to the outside wants it, if every pair stays in line and nothing overlaps
                group = self.group(pos, i, rnd.randint(2, 6)) if rnd.random() < 0.5 else {i}
                outs = [l for j in group for l in self.nb[j] if (l[0] in group) != (l[2] in group)]
                if not outs:
                    continue
                a, da, b, db, s = rnd.choice(outs)
                j = b if b in group else a
                e = expected(self.rooms, pos, a, da, b, db, s) if b == j else expected(self.rooms, pos, b, db, a, da, OPP[s])
                d = (e[0] - pos[j][0], e[1] - pos[j][1])
                if d == (0, 0):
                    continue
                for k in group:
                    pos[k] = (pos[k][0] + d[0], pos[k][1] + d[1])
                touched = {l for k in group for l in self.nb[k]}
                if (not all(self.valid(pos, q) for q in touched)
                        or any(o not in group and self.over(pos[o], o, pos[k], k) for k in group for o in self.ids)):
                    for k in group:
                        pos[k] = (pos[k][0] - d[0], pos[k][1] - d[1])
                    continue
                moved, back = group, (-d[0], -d[1])
            else:
                d = rnd.choice(steps)
                moved = self.push(pos, i, d)
                if len(moved) >= len(self.ids) - 1:
                    continue
                for k in moved:
                    pos[k] = (pos[k][0] + d[0], pos[k][1] + d[1])
                back = (-d[0], -d[1])
            new = self.cost(pos)
            if new <= cur or rnd.random() < math.exp((cur - new) / temp):
                cur = new
                if cur < bestc:
                    best, bestc = dict(pos), cur
            else:
                for k in moved:
                    pos[k] = (pos[k][0] + back[0], pos[k][1] + back[1])
        return best, bestc


def propose(rooms, seed=7, iters=100000):
    """A layout with every door pair in line ({id: (x, y)}, cost), shifted so as many rooms as possible keep their
    current mapxy (a small diff in salas_*.py)."""
    pos, c = Search(rooms).run({i: (r["mapX"], r["mapY"]) for i, r in rooms.items()}, seed, iters)
    shifts = {}
    for i, r in rooms.items():
        k = (r["mapX"] - pos[i][0], r["mapY"] - pos[i][1])
        shifts[k] = shifts.get(k, 0) + 1
    dx, dy = max(shifts, key=lambda k: (shifts[k], -abs(k[0]) - abs(k[1])))
    return {i: (p[0] + dx, p[1] + dy) for i, p in pos.items()}, c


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
    n, meet, far, off = summary(rooms)
    print(f"mundo: {len(rooms)} salas, {len({r['zone'] for r in rooms.values()})} zonas, {n} conexiones "
          f"({meet} juntas, {far} en línea más lejos, {off} desalineadas), {len(fs)} observaciones")
    for f in fs:
        print("  " + f)
    if args[:1] == ["--proponer"]:
        pos, c = propose(rooms, seed=int(args[1]) if len(args) > 1 else 7, iters=int(args[2]) if len(args) > 2 else 100000)
        fs = findings(rooms, pos)
        print(f"propuesta (coste {c:.1f}, {len(fs)} observaciones):")
        for f in fs:
            print("  " + f)
        for i in rooms:
            print(i, *pos[i])


if __name__ == "__main__":
    main()
