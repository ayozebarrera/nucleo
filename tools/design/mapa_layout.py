"""Map layout from the real room geometry (mirror of Assets/Nucleo/Scripts/Gameplay/MapLayout.cs).

Each room is placed by a greedy walk from the zone's first room (doors in breadth-first order, the first that lands on
free space wins): a neighbour sits right after the edge of the door
that leads to it (GAP tiles away), its own door at the same height (or column). Exits to another zone are skipped; rooms
the walk never reaches keep mapX/mapY (scaled). Prints observations only: "solape en el mapa: G5 y G9" for rooms whose
rectangles overlap, and "puerta desalineada: G2.4 -> G8.2" for a door the walk placed elsewhere (a loop that does not
close). tools/design/check_rooms.sh decides what fails.

Usage: python3 -I tools/design/mapa_layout.py Assets/Nucleo/Data/Zones/grieta.json [...]
"""
import json
import sys
from collections import deque

GAP = 1
UNIT_X, UNIT_Y = 190 / 2.6, 120 / 2.6


def door_span(grid, door):
    """(edge, a0, a1) of a door: edge L/R/T/B, and its first/last row (L/R) or column (T/B), rows from the top."""
    h, w = len(grid), len(grid[0])
    cells = [(x, y) for y in range(h) for x in range(w) if grid[y][x] == door[0]]
    if not cells:
        return None
    xs = [c[0] for c in cells]
    ys = [c[1] for c in cells]
    if min(xs) == 0 and max(xs) == 0:
        return ("L", min(ys), max(ys))
    if min(xs) == w - 1:
        return ("R", min(ys), max(ys))
    if min(ys) == 0 and max(ys) == 0:
        return ("T", min(xs), max(xs))
    if max(ys) == h - 1:
        return ("B", min(xs), max(xs))
    return None


def place(a_pos, a, b, exit_):
    """Top-left of room b reached from room a (at a_pos) by exit_, or None."""
    da = door_span(a["grid"], exit_["door"])
    db = door_span(b["grid"], exit_.get("toDoor") or "1")
    if da is None or db is None:
        return None
    ax, ay = a_pos
    wa, ha = len(a["grid"][0]), len(a["grid"])
    wb, hb = len(b["grid"][0]), len(b["grid"])
    edge = da[0]
    if edge in "LR":
        y = ay + da[1] - db[1]
        return (ax + wa + GAP, y) if edge == "R" else (ax - GAP - wb, y)
    x = ax + da[1] - db[1]
    return (x, ay + ha + GAP) if edge == "B" else (x, ay - GAP - hb)


def size(r):
    return len(r["grid"][0]), len(r["grid"])


def overlaps(pa, ra, pb, rb):
    (ax, ay), (aw, ah) = pa, size(ra)
    (bx, by), (bw, bh) = pb, size(rb)
    return ax < bx + bw and bx < ax + aw and ay < by + bh and by < ay + ah


def layout(zone):
    """Greedy walk: at each step, of the doors from placed rooms to unplaced ones (in breadth-first order), take the
    first whose room lands on free space; only when every one would overlap take the first anyway. A loop whose doors
    do not close (a shortcut drawn elsewhere) then yields to the route that fits."""
    rooms = {r["id"]: r for r in zone["rooms"]}
    first = zone["rooms"][0]["id"]
    pos = {first: (0, 0)}
    order = [first]
    while True:
        cands = []
        for rid in order:
            for e in rooms[rid].get("exits") or []:
                if e["to"] in rooms and e["to"] not in pos:
                    p = place(pos[rid], rooms[rid], rooms[e["to"]], e)
                    if p is not None:
                        cands.append((e["to"], p))
        if not cands:
            break
        pick = next((c for c in cands if not any(overlaps(c[1], rooms[c[0]], pos[o], rooms[o]) for o in pos)), cands[0])
        pos[pick[0]] = pick[1]
        order.append(pick[0])
    for rid, r in rooms.items():
        if rid not in pos:
            pos[rid] = (round(r["mapX"] * UNIT_X), round(r["mapY"] * UNIT_Y))
    return pos


def findings(zone):
    rooms = {r["id"]: r for r in zone["rooms"]}
    pos = layout(zone)
    out = []
    ids = list(rooms)
    for i, a in enumerate(ids):
        ax, ay = pos[a]
        aw, ah = len(rooms[a]["grid"][0]), len(rooms[a]["grid"])
        for b in ids[i + 1:]:
            bx, by = pos[b]
            bw, bh = len(rooms[b]["grid"][0]), len(rooms[b]["grid"])
            if ax < bx + bw and bx < ax + aw and ay < by + bh and by < ay + ah:
                out.append(f"solape en el mapa: {a} y {b}")
    for a, r in rooms.items():
        for e in r.get("exits") or []:
            if e["to"] in rooms:
                p = place(pos[a], r, rooms[e["to"]], e)
                if p is not None and p != pos[e["to"]]:
                    out.append(f"puerta desalineada: {a}.{e['door']} -> {e['to']}.{e.get('toDoor')}")
    return out


if __name__ == "__main__":
    for path in sys.argv[1:]:
        z = json.load(open(path, encoding="utf-8"))
        for f in findings(z):
            print(f"  {z.get('zone', '?')}: {f}")
