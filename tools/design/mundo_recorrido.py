#!/usr/bin/env python3
"""End-to-end walk of the whole world over the real room grids (design/mapa/mundo-c.html): loads every zone script,
starts in G1 with no keys and walks door to door with the validator's body model (salas_lib.analyse), taking what each
room gives when its altar, boss, node or plug source is touched, until nothing new is reached. Prints the order in which
the keys are won (with the rooms each one opened) and what is never reached. Observations, not verdicts.

Usage: python3 tools/design/mundo_recorrido.py
"""
import contextlib
import importlib
import io
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import salas_lib  # noqa: E402
from salas_lib import ROOMS, analyse  # noqa: E402

ZONES = ["pueblo", "grieta", "bosque", "lagos", "aguas", "hornos", "sima", "cornisa", "ruinas", "pozo", "nucleo"]
TAKE = set("KBNaf")          # touching one of these gives the room's keys (altar, boss, node, feeders, plug sources)
ALWAYS = {"INSCRIPCION", "LOSA"}   # world state the Grieta's script assumes from the prologue / G9's mechanism
GOAL = ("N3", "FINAL")
DANGLING = set()   # door cells with no exit
# Keys the story gives, not an altar: (key, room that must be reached, keys that must be held). The friend in G1 reads
# the inscription of G9 and teaches LEER (la-grieta.md GD1/GD2).
STORY = [("LEER", "G1", {"INSCRIPCION"}),
         ("SELLO", "K5", {"LEER", "MEMORIA_1", "MEMORIA_2", "MEMORIA_3", "MEMORIA_4"})]   # the Well's seal (Q)


def load():
    for z in ZONES:
        with contextlib.redirect_stdout(io.StringIO()):
            importlib.import_module(f"salas_{z}")


_CACHE = {}


def reach(rid, keys):
    """analyse() memoised: the same room with the same keys always reaches the same doors."""
    k = (rid, frozenset(keys))
    if k not in _CACHE:
        _CACHE[k] = analyse(rid, keys)
    return _CACHE[k]


def gives(rid):
    rm = ROOMS[rid]
    out = set(rm.get("gives", []))
    for g in rm.get("gifts", []):
        out |= set(g["gives"])
    return {k for k in out if not k.startswith("VETA:") and k not in salas_lib.__dict__.get("COUNTED", set())}


def plugs():
    """TAPON:<room> keys: the plug source 'f' of a room opens its plugs once touched."""
    return {rid for rid in ROOMS if any("f" in row for row in ROOMS[rid]["grid"])}


def walk(keys):
    """Every (room, door) entered and every room whose specials were touched, from G1 with `keys`."""
    seen, touched, todo = set(), set(), [("G1", d["door"]) for d in ROOMS["G1"]["exits"]]
    while todo:
        rid, door = todo.pop()
        if (rid, door) in seen or rid not in ROOMS:
            continue
        seen.add((rid, door))
        res = reach(rid, keys)
        doors, specials = res.get(door, ([], []))
        if specials and set(specials) & TAKE:
            touched.add(rid)
        if not gives(rid) - {"MURO:" + rid} and rid not in touched and any(e for e in ROOMS[rid]["exits"]):
            pass
        if ROOMS[rid].get("gives") and not any(ch in "".join(ROOMS[rid]["grid"]) for ch in TAKE):
            touched.add(rid)          # a room that gives on entering (no altar): e.g. S1's cracked wall, MURO:S1
        for d in doors:
            e = next((x for x in ROOMS[rid]["exits"] if x["door"] == d), None)
            if e is None:
                DANGLING.add(f"{rid}.{d}")
                continue
            todo.append((e["to"], e["toDoor"]))
    return seen, touched


def size(rid):
    g = ROOMS[rid]["grid"]
    return (len(g[0]) + len(g)) / 2.0


def graph(seen):
    """Room adjacency from the (room, door) pairs a walk entered: who leads to whom with the keys of that walk."""
    adj = {}
    for rid, door in seen:
        for e in ROOMS[rid]["exits"]:
            if (e["to"], e["toDoor"]) in seen:
                adj.setdefault(rid, set()).add(e["to"])
    return adj


def path_cost(adj, a, b):
    """Cheapest walk from room a to room b (cost = the size of every room entered), and the rooms on it."""
    import heapq
    best, q = {a: 0.0}, [(0.0, a, [a])]
    while q:
        c, r, p = heapq.heappop(q)
        if r == b:
            return c, p
        for n in adj.get(r, ()):
            nc = c + size(n)
            if nc < best.get(n, 1e18):
                best[n] = nc
                heapq.heappush(q, (nc, n, p + [n]))
    return None, None


# Calibration: the autopilot's measured main route G1 -> B1 (tools/qa/recorrido.sh, 219 s on 2026-12-03, friend loop
# and G11's guardian included) against the same rooms in this size model.
CAL_ROUTE = "G1 G2 G3 G4 G6 G7 G9 G7 G8 G2 G1 G2 G8 G7 G11 G12 B1".split()
CAL_SECONDS, BOSS_SECONDS, BOSS_ROOMS_IN_CAL = 219.0, 45.0, 1


def main():
    load()
    keys = set(ALWAYS) | gives("G1")      # the game starts in G1, beside its altar (the prologue ends there)
    order, rooms_before = [], set()
    while True:
        seen, touched = walk(keys)
        rooms = {r for r, _ in seen}
        new = set()
        for rid in sorted(touched):
            for k in gives(rid):
                if k not in keys:
                    new.add((k, rid))
            if rid in plugs():
                if "TAPON:" + rid not in keys:
                    new.add(("TAPON:" + rid, rid))
        for k, rid, need in STORY:
            if k not in keys and rid in rooms and need <= keys:
                new.add((k, rid + " (historia)"))
        order.append((sorted(rooms - rooms_before), sorted(new)))
        rooms_before = rooms
        if not new:
            break
        keys |= {k for k, _ in new}
    # Itinerary: sphere by sphere, from where the giant is to each room that gives a new key (nearest first), with the
    # keys of that sphere. "Explorar" adds one visit in and out of every room the sphere opened.
    k2, here, route_cost, explore_cost, bosses, itin = set(ALWAYS) | gives("G1"), "G1", 0.0, 0.0, 0, ["G1"]
    for opened, won in order:
        seen, _ = walk(k2)
        adj = graph(seen)
        targets = [r.split(" ")[0] for _, r in won]
        while targets:
            costs = [(path_cost(adj, here, t), t) for t in targets]
            costs = [(c, t) for c, t in costs if c[0] is not None]
            if not costs:
                break
            (c, p), t = min(costs, key=lambda x: x[0][0])
            route_cost += c
            itin += p[1:]
            here = t
            targets = [x for x in targets if x != t]
        explore_cost += sum(2 * size(r) for r in opened)
        k2 |= {k for k, _ in won}
    bosses = sum(1 for r in ROOMS.values() if r.get("boss") and not r["id"].startswith("P"))
    raw_cal = sum(size(r) for r in CAL_ROUTE[1:])
    sec_per_unit = (CAL_SECONDS - BOSS_ROOMS_IN_CAL * BOSS_SECONDS) / raw_cal
    route_s = route_cost * sec_per_unit + bosses * BOSS_SECONDS
    full_s = (route_cost + explore_cost) * sec_per_unit + bosses * BOSS_SECONDS
    print("Recorrido del mundo desde G1 (modelo del validador; las llaves se ganan al tocar altar, jefe o nodo)")
    for i, (opened, won) in enumerate(order):
        print(f"\n  Esfera {i}: {len(opened)} salas nuevas")
        print("    salas:", " ".join(opened) or "-")
        print("    gana: ", ", ".join(f"{k} ({r})" for k, r in won) or "-")
    never = sorted(set(ROOMS) - rooms_before)
    real = [r for r in never if not r.startswith("P")]
    print(f"\n  Salas del mundo: {len([r for r in ROOMS if not r.startswith('P')])}; alcanzadas: "
          f"{len([r for r in rooms_before if not r.startswith('P')])}")
    print("  Nunca alcanzadas:", " ".join(real) or "ninguna")
    print("  Puertas sin salida:", " ".join(sorted(DANGLING)) or "ninguna")
    print("  Final (" + GOAL[0] + "):", "SÍ" if GOAL[1] in keys else "NO")
    print("  Llaves al final:", ", ".join(sorted(k for k in keys if not k.startswith(("TAPON:", "MURO:")))))
    print(f"\n  Itinerario mínimo (de llave en llave): {len(itin)} pasos por sala")
    print("    " + " ".join(itin))
    print(f"  Jefes: {bosses} (a {BOSS_SECONDS:.0f} s cada uno, como el guardián de G11 con el piloto)")
    print(f"  Tiempo estimado al ritmo del piloto: ruta mínima {route_s / 60:.0f} min; entrando en todas las salas "
          f"{full_s / 60:.0f} min (calibrado con G1 -> B1 = {CAL_SECONDS:.0f} s)")
    return 0 if GOAL[1] in keys else 1


if __name__ == "__main__":
    sys.exit(main())
