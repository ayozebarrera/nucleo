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
        res = analyse(rid, keys)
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
    return 0 if GOAL[1] in keys else 1


if __name__ == "__main__":
    sys.exit(main())
