#!/usr/bin/env python3
"""Lagos Turquesa (L1-L4 first; design/zonas/lagos-turquesa.md, hito M4). Same DSL and validator as the other zones
(salas_lib.py). Writes Assets/Nucleo/Data/Zones/lagos.json and prints the reach report.

The giant arrives from B11 (the mushroom chasm) with PURIFICAR, LIANAS, LEER, PISOTON, CORAZON and SETAS. The first
half (L1-L4) is played around the water with the mushrooms; the Manantial (L4) gives AGUA.

Decision 2026-12-03 (rest altars live in their own rooms, no enemies): LD8's rest at L1 moves to L11, a small room
on the tunnel between B11 and L1 (the first thing in the zone, like a bench at its door), so L1 keeps its crab.

Usage: python3 tools/design/salas_lagos.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

ARRIVE = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS"}
WATER = ARRIVE | {"AGUA"}

# ---------------------------------------------------------------- L1: the shore (arrival, the water rule, the crab)
r = Room("L1", "Orilla", 46, 24)
r.carve(1, 1, 44, 16)
r.door_side("L", 3, 5, "1")                              # the tunnel from the rest room L11 (and B11 behind it)
r.fill(1, 6, 5, 23).fill(6, 8, 8, 23).fill(9, 10, 11, 23).fill(12, 12, 14, 23).fill(15, 14, 17, 23)   # 2 m steps down
r.fill(18, 16, 25, 23)                                   # the near shore
r.carve(26, 17, 33, 21, "~")                             # the cove: 8 m of deep water, 1 m under the shore (LD1)
r.fill(34, 16, 44, 23).door_side("R", 13, 15, "2")       # the far shore -> L2
r.put(24, 15, "m").put(25, 15, "m")                      # a mushroom at the edge of the shore...
r.fill(27, 11, 36, 11)                                   # ...to the rock arch over the cove
r.put(38, 15, "m").put(39, 15, "m")                      # and the way back up to the arch
r.put(42, 15, "z")                                       # the crystal crab on the far shore
r.save({"1": "L11.2", "2": "L2.1"}, light=True, mapxy=(10, 11),
       note="Llegada a los Lagos. Escalones de 2 m bajan del túnel a la orilla; una cala de agua honda de 8 m no se "
            "salta: quien cae se hunde y vuelve a la orilla sin daño (LD1). Una seta lanza al arco de roca sobre la cala "
            "y otra devuelve a él desde la otra orilla. El cangrejo de cristal vigila la orilla lejana. ")

# ---------------------------------------------------------------- L11: rest room on the tunnel from B11
r = Room("L11", "Remanso", 18, 11)
r.carve(1, 2, 16, 8).door_side("L", 6, 8, "1").door_side("R", 6, 8, "2")
r.put(9, 8, "S")
r.save({"1": "B11.2", "2": "L1.1"}, light=True, mapxy=(9, 11),
       note="Descanso a la entrada de los Lagos, en el túnel que baja de la sima de las setas: el rumor del agua "
            "delante, sin enemigos (decisión 2026-12-03: los descansos van en su propia sala).")


def walk(keys, start=("L11", "1")):
    """Rooms entered and doors reached from `start`, crossing doors of built rooms, with a fixed set of keys."""
    seen, doors, q = {start}, set(), [start]
    while q:
        rid, d = q.pop()
        res = analyse(rid, keys)
        for dd in res.get(d, ([], []))[0]:
            doors.add((rid, dd))
            ex = next((e for e in ROOMS[rid]["exits"] if e["door"] == dd), None)
            if ex and ex["to"] in ROOMS and (ex["to"], ex["toDoor"]) not in seen:
                seen.add((ex["to"], ex["toDoor"]))
                q.append((ex["to"], ex["toDoor"]))
    return {rid for rid, _ in seen}, doors


def zone_checks():
    """lagos-turquesa.md, "Comprobaciones": what each key set reaches, and what it must not."""
    found, lines = [], []

    def expect(cond, rid, text):
        if not cond:
            found.append((rid, "llaves-de-zona", text))

    rooms, doors = walk(ARRIVE)
    lines.append(f"  [llegada] salas: {sorted(rooms)}")
    expect(("L1", "2") in doors, "L1", "la orilla lejana (L2) no se alcanza con SETAS")
    back, bdoors = walk(ARRIVE, ("L1", "2"))
    expect(("L11", "1") in bdoors, "L1", "desde la orilla lejana no se vuelve a B11")
    return found, lines


def main():
    plan = [("L1", ARRIVE), ("L11", ARRIVE), ("L1", WATER)]
    extra, lines = zone_checks()
    print("Llaves de zona (desde B11)")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "L", "Lagos Turquesa", "Assets/Nucleo/Data/Zones/lagos.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
