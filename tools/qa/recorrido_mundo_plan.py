#!/usr/bin/env python3
"""Plans the in-game walk of the new zones (tools/qa/recorrido-mundo.sh, -nucleoPilot mundo).

For every zone in ZONES it takes the key spheres of the world walk (tools/design/mundo_recorrido.py): the rooms a
sphere opens are walked with the keys of that sphere, starting in the room outside the zone through the real door
that leads in. The tour goes room by room (entry door -> exit door) until every room of the sphere has been entered.
Each leg carries a flow field over the room grid built from the validator's own body model (salas_lib.analyse with
graph_out): for every body cell the next cell towards the exit door and how to get there (walk, jump, climb...).
The game follows it (NavPilot.cs); it never plans by itself.

Writes one JSON per tramo into <out>/<zone>-<n>.json and prints one line per tramo:
  <file> <start room> <start door> <keys,comma> <flags;semicolon> <purified rooms,comma>
Observations only.

Usage: python3 tools/qa/recorrido_mundo_plan.py <out dir> [zone ...]
"""
import contextlib
import heapq
import importlib
import io
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "design"))
import salas_lib  # noqa: E402
import mundo_recorrido as mr  # noqa: E402
from salas_lib import ROOMS  # noqa: E402

ZONES = ["lagos", "aguas", "hornos", "sima", "cornisa", "ruinas", "pozo", "nucleo"]
TAGS = {"w": 0, "J": 1, "v": 2, "s": 3, "c": 4, "D": 5}   # D: jump then one air dash (ESQUIVE)
ZONE_OF = {}


def load():
    for z in mr.ZONES:
        before = set(ROOMS)
        with contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
            importlib.import_module(f"salas_{z}")
        for r in set(ROOMS) - before:
            ZONE_OF[r] = z


def spheres():
    """[(keys, rooms first opened with them)], as mundo_recorrido.main computes them."""
    keys = set(mr.ALWAYS) | mr.gives("G1")
    out, before = [], set()
    while True:
        seen, touched = mr.walk(keys)
        rooms = {r for r, _ in seen}
        new = set()
        for rid in sorted(touched):
            new |= {k for k in mr.gives(rid) if k not in keys}
            if rid in mr.plugs() and "TAPON:" + rid not in keys:
                new.add("TAPON:" + rid)
        for k, rid, need in mr.STORY:
            if k not in keys and rid in rooms and need <= keys:
                new.add(k)
        out.append((frozenset(keys), rooms - before, seen))
        before = rooms
        if not new:
            return out
        keys = keys | new


def exit_to(rid, door):
    e = next((x for x in ROOMS[rid]["exits"] if x["door"] == door), None)
    return (e["to"], e["toDoor"]) if e and e["to"] in ROOMS else None


def doors_from(rid, door, keys):
    return mr.reach(rid, keys).get(door, ([], []))[0]


def tour(group, keys, seen):
    """Legs [(room, entry, exit)] that enter every room of `group`, starting outside it through a door into it."""
    # start: an entered (room, door) outside the group, in another zone if possible, with a door straight into the group
    starts = []
    for rid, door in sorted(seen):
        if rid in group or rid.startswith("P"):
            continue
        for d in doors_from(rid, door, keys):
            t = exit_to(rid, d)
            if t and t[0] in group:
                starts.append((ZONE_OF.get(rid) == ZONE_OF.get(t[0]), rid, door, d))
    if not starts:
        return None, []
    starts.sort()
    _, rid, door, d = starts[0]
    legs = [(rid, door, d)]
    here = exit_to(rid, d)
    todo = set(group) - {here[0]}
    while todo:
        # BFS over (room, entry door) to the nearest state in an unvisited room of the group
        prev, q, found = {here: None}, [here], None
        while q and not found:
            nq = []
            for st in q:
                for d2 in doors_from(st[0], st[1], keys):
                    t = exit_to(st[0], d2)
                    if t is None or t in prev or (t[0], t[1]) not in seen:
                        continue
                    prev[t] = (st, d2)
                    if t[0] in todo:
                        found = t
                        break
                    nq.append(t)
                if found:
                    break
            q = nq
        if not found:
            break
        path, st = [], found
        while prev[st] is not None:
            p, d2 = prev[st]
            path.append((p[0], p[1], d2))
            st = p
        path.reverse()
        legs += path
        todo.discard(found[0])
        for r, _, _ in path:
            todo.discard(r)
        here = found
    legs.append((here[0], here[1], None))   # the last room: entered, nothing more
    return (rid, door), legs


_GRAPH = {}


def graph(rid, keys):
    k = (rid, keys)
    if k not in _GRAPH:
        g = {}
        salas_lib.analyse(rid, set(keys), graph_out=g)
        _GRAPH[k] = g
    return _GRAPH[k]


def door_cells(rid, d):
    return [(x, y) for y, row in enumerate(ROOMS[rid]["grid"]) for x, ch in enumerate(row) if ch == d]


def side(rid, d):
    g = ROOMS[rid]["grid"]
    cells = door_cells(rid, d)
    H, W = len(g), len(g[0])
    if all(x == 0 for x, _ in cells): return "L"
    if all(x == W - 1 for x, _ in cells): return "R"
    if all(y == 0 for _, y in cells): return "T"
    if all(y == H - 1 for _, y in cells): return "B"
    return "?"


def field(rid, keys, exit_door):
    """{cell: (next, tag, dist)} towards exit_door; goal cells have next == cell."""
    g = graph(rid, keys)
    cells = door_cells(rid, exit_door)
    near = lambda x, y: any(cx - 2 <= x <= cx + 1 and y - 3 <= cy <= y + 1 for cx, cy in cells)
    rev = {}
    nodes = set(g)
    for a, outs in g.items():
        for b, tag in outs.items():
            nodes.add(b)
            cost = 1 if tag in ("w", "v", "c") else 40 if tag == "D" else 3   # the dash only where nothing else goes (F3)
            rev.setdefault(b, []).append((a, tag, cost))
    dist, nxt, q = {}, {}, []
    for n in nodes:
        if near(*n):
            dist[n] = 0
            nxt[n] = (n, "w")
            heapq.heappush(q, (0, n))
    while q:
        c, n = heapq.heappop(q)
        if c > dist.get(n, 1e9):
            continue
        for a, tag, cost in rev.get(n, ()):
            nc = c + cost
            if nc < dist.get(a, 1e9):
                dist[a] = nc
                nxt[a] = (n, tag)
                heapq.heappush(q, (nc, a))
    return {a: (nxt[a][0], nxt[a][1], dist[a]) for a in dist}


def tag_code(t):
    return 10 + int(t[1:]) if t.startswith("j") else TAGS[t]


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "Builds/recorrido-mundo/planes"
    want = sys.argv[2:] or ZONES
    os.makedirs(out_dir, exist_ok=True)
    load()
    cache = os.path.join(out_dir, "esferas.json")   # the world walk is the slow part (~3 min): kept beside the plans
    if os.path.exists(cache):
        sph = [(frozenset(k), set(o), {tuple(x) for x in sn}) for k, o, sn in json.load(open(cache))]
    else:
        sph = spheres()
        json.dump([(sorted(k), sorted(o), sorted(sn)) for k, o, sn in sph], open(cache, "w"))
    lines = []
    for z in want:
        n = 0
        shot_done = False
        for si, (keys, opened, seen) in enumerate(sph):
            # the world as the keys left it: every room of the earlier spheres purified (their nodes healed, crusts
            # gone), as a save at that point would have it (-nucleoPurified)
            before = sorted({r for _, o, _ in sph[:si] for r in o if not r.startswith("P")})
            group = {r for r in opened if ZONE_OF.get(r) == z}
            if not group:
                continue
            n += 1
            start, legs = tour(group, keys, seen)
            name = f"{z}-{n}"
            if start is None:
                print(f"# {name}: sin puerta de entrada a {sorted(group)}", file=sys.stderr)
                continue
            plan = dict(name=name, zone=z, group=sorted(group), legs=[])
            for rid, entry, ex in legs:
                rm = ROOMS[rid]
                leg = dict(room=rid, entry=entry, exit=ex or "", side=side(rid, ex) if ex else "", w=len(rm["grid"][0]),
                           h=len(rm["grid"]), boss=bool(rm.get("boss")), zone=ZONE_OF.get(rid, ""),
                           shot=(not shot_done and ZONE_OF.get(rid) == z), grid=rm["grid"], cells=[])
                if leg["shot"]:
                    shot_done = True
                if ex:
                    for (x, y), ((nx, ny), tag, d) in sorted(field(rid, keys, ex).items()):
                        leg["cells"] += [x, y, nx, ny, tag_code(tag), d]
                plan["legs"].append(leg)
            missing = sorted(group - {r for r, _, _ in legs})
            plan["missing"] = missing
            path = os.path.abspath(os.path.join(out_dir, name + ".json"))
            json.dump(plan, open(path, "w"), separators=(",", ":"))
            kk = sorted(k for k in keys if ":" not in k)
            flags = sorted(k for k in keys if ":" in k) + [f"{r}:boss" for r in plan["group"] if ROOMS[r].get("boss")]
            # bosses on the way (other rooms of the tour): beaten too, they are tools/qa/jefes.sh's
            flags += [f"{r}:boss" for r, _, _ in legs if ROOMS[r].get("boss") and f"{r}:boss" not in flags]
            lines.append(f"{path} {start[0]} {start[1]} {','.join(kk)} {';'.join(flags) or '-'} {','.join(before) or '-'}")
            print(f"# {name}: {' '.join(f'{r}({e}>{x or '-'})' for r, e, x in legs)}"
                  + (f"  SIN ENTRAR: {' '.join(missing)}" if missing else ""), file=sys.stderr)
    print("\n".join(lines))


if __name__ == "__main__":
    main()
