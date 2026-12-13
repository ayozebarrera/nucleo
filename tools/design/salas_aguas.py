#!/usr/bin/env python3
"""Aguas muertas (world C, design/mapa/mundo-c.html; blockout). The long, flat drowned band under the Bosque, west of
the Lagos. Everything here needs AGUA (from L4, at the far east): the way in is the dark lake under G2 (G10, two rooms
from home) or the chimney under B9's murky pool (M5, the old L9). The Drowned One (M3) gives LANZAR, which opens
the Hornos in the centre of the map (B6's high node, the node over the Manantial).

Usage: python3 tools/design/salas_aguas.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave, flood  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

BASE = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS"}
WATER = BASE | {"AGUA"}
AFTER = WATER | {"LANZAR"}

# Each wide room has its own dressing (scene, slots "<slot>@<scene>" in Biomes/aguas.json; salas-flojas): M1 a grove of
# drowned trees, M2 a low gallery of eroded arches and spires, M4 the Bosque's roots hanging into the water, M6 an
# open dead lake with a few big trees and rock needles.

# ---------------------------------------------------------------- M0: the black canal down from G10
r = Room("M0", "Canal negro", 14, 50)
r.carve(1, 1, 12, 48, "~").door_side("T", 5, 8, "1").door_side("B", 5, 8, "2")
# Rock teeth, alternating sides (roadmap 0z): swim round them. Each its own shape, a broad root in the wall tapering
# to a point (no two alike), and two small knuckles on the opposite walls so the black shaft never reads as a box.
r.fill(1, 12, 5, 12).fill(1, 13, 6, 13).fill(1, 14, 4, 14)
r.fill(9, 23, 12, 23).fill(7, 24, 12, 25).fill(10, 26, 12, 26)
r.fill(1, 35, 3, 35).fill(1, 36, 6, 37).fill(1, 38, 5, 38)
r.fill(11, 17, 12, 18).put(12, 19, "#").fill(1, 29, 2, 30)
r.put(10, 48, "z")                                                  # a crab on the bottom, by the way out to M1
r.save({"1": "G10.2", "2": "M1.1"}, mapxy=(0, 9), scene="pozo",  # salas-flojas-6: the shaft's walls (back.shaft@pozo)
       note="Pozo inundado y negro que sigue al lago oscuro de G10 hacia abajo, con dientes de roca alternos. Solo "
            "alumbra el núcleo del gigante. Un cangrejo en el fondo.")

# ---------------------------------------------------------------- M1: the black pond (where the canal comes out)
r = Room("M1", "Charca negra", 60, 22)
cave(r, 1, 2, 58, 20, top=2, bottom=1, seed=1).carve(5, 1, 8, 3)
flood(r, 1, 58, 10, 20).carve(5, 1, 8, 9, "~").door_side("T", 5, 8, "1")
r.fill(22, 10, 30, 13).put(35, 10, "u")                               # a rock island level with the water (4 m up it needed TREPAR); a jellyfish just under the surface
r.put(45, 20, "z")                                                    # a crab on the pond floor
r.door_side("R", 14, 16, "2").carve(40, 0, 43, 9, "~").door_side("T", 40, 43, "3")   # the murky pool of La Sima (S7)
r.save({"1": "M0.2", "2": "M2.1", "3": "S7.2"}, rastros=[dict(id="7", x=25, row=9)], mapxy=(0, 11), scene="arboleda",
       note="Charca ancha: aire arriba, agua negra abajo. Un islote; una medusa justo bajo la superficie y un cangrejo en el fondo.")

# ---------------------------------------------------------------- M2: the siphon (salas-repetitivas.md P8)
# Not one more flat band of air over water: the gallery is a siphon, a run of U bends with air pockets at different
# heights. (1) A high pocket by the door from the pond; (2) the roof dips under the water and the gallery drops to a
# deep chamber, with a strong current along its floor pushing back towards the pond (its calm water above it, LD4) and
# a small pocket high in its roof where a jellyfish lights the way; (3) a low tunnel with eels in their holes, roof and
# floor; (4) the climb to the last pocket and the ledge by the Drowned One's grate.
r = Room("M2", "El sifón", 140, 20)
S = 5                                                    # the water's surface row
r.carve(1, 1, 24, 12)                                    # (1) the high pocket over the door's pool
r.carve(25, 9, 34, 17)                                   #     the first bend: the roof dips under the water
r.carve(35, 7, 70, 17).carve(48, 3, 58, 6)               # (2) the deep chamber, a small pocket in its roof
r.fill(62, 7, 66, 10)                                    #     a tooth from the roof
r.carve(71, 12, 104, 16).fill(86, 12, 90, 12).fill(87, 13, 89, 13)   # (3) the low tunnel, its roof lower in the middle
r.carve(105, 1, 138, 17)                                 # (4) the climb to the last pocket
r.fill(113, 13, 120, 17).fill(121, 10, 128, 17).fill(129, S, 138, 17)   # its floor in steps up to the ledge
r.fill(105, 1, 110, 8).fill(111, 1, 113, 4)              #     the roof's shoulder between tunnel and pocket
flood(r, 1, 138, S, 18)
for y in range(15, 18):
    for x in range(38, 59):
        r.g[y][x] = "<"                                  # the current along the chamber's floor, back to the pond
r.put(80, 12, "y").put(97, 16, "y")                      # eels: one in the tunnel's roof, one in its floor
r.put(53, S, "u").put(44, 17, "z")                       # a jellyfish just under the roof pocket's surface, a crab on the chamber's floor
r.door_side("L", 9, 11, "1").door_side("R", S - 3, S - 1, "2")
r.save({"1": "M1.2", "2": "M3.1"}, mapxy=(2, 11), scene="galeria",
       note="El sifón: una galería en U repetida. Bolsa de aire alta junto a la charca; el techo baja bajo el agua y "
            "la galería cae a una cámara honda con una corriente en el fondo que empuja hacia atrás (arriba, agua "
            "quieta) y una bolsa pequeña en el techo con una medusa justo bajo su superficie; un túnel bajo con anguilas en sus agujeros; y la "
            "subida a la última bolsa, junto a la reja del Ahogado.")

# ---------------------------------------------------------------- M3: the Drowned One (boss, LANZAR)
r = Room("M3", "El Ahogado", 44, 40)
cave(r, 1, 6, 42, 30, top=4, bottom=0, seed=3)
r.carve(1, 27, 42, 30)                                               # a flat arena floor
r.carve(10, 31, 33, 37, "~")                                         # a drowned pit under the floor, seen through a grate
r.fill(10, 31, 33, 31)
r.put(22, 30, "B")
r.put(37, 30, "K")                                                   # the altar (0k): off the grate, by the way on to M4
r.door_side("L", 28, 30, "1").door_side("R", 28, 30, "2")
r.save({"1": "M2.2", "2": "M4.1"}, gives=["LANZAR"], boss=True, mapxy=(6, 10),
       note="Jefe de Aguas muertas: El Ahogado (docs/enemigos.md). Sube del pozo bajo la rejilla. Da Lanzar: purificar a distancia los nodos altos.")

# ---------------------------------------------------------------- M4: still water with roots
r = Room("M4", "Remanso de raíces", 98, 16)
cave(r, 1, 1, 96, 14, top=2, bottom=1, seed=4)
flood(r, 1, 96, 9, 14)
for x in (20, 45, 70):
    r.fill(x, 1, x, 8, "v")                                          # roots of the Bosque hanging into the water
r.put(58, 14, "z")
r.put(22, 14, "y")                                                    # an eel in the first floor pocket
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.save({"1": "M3.2", "2": "M5.2"}, mapxy=(7, 11), scene="raices",
       note="Agua quieta bajo el Bosque; las raíces cuelgan hasta el agua (se trepan con LIANAS). Un cangrejo.")

# ---------------------------------------------------------------- M5: the chimney under B9 (the old L9)
r = Room("M5", "Chimenea", 14, 46)
r.carve(1, 1, 12, 44, "~").door_side("T", 4, 7, "1")
r.fill(7, 1, 12, 39, "^")                                            # strong current up; the left half is calm (LD4)
# roadmap 0z: rock ledges alternating up the shaft, each a different size (the calm side keeps 4 m of open water, the
# current side 5 m), and a jellyfish in the calm half, the way down, under the vault by the top door (a jelly keeps to
# the top water row, BajoAguaTests): coming in from B9 it is the first thing to swim round.
r.fill(1, 33, 2, 33).fill(1, 34, 1, 34)
r.fill(12, 25, 12, 27).put(11, 26, "#")
r.fill(1, 16, 2, 17).put(1, 18, "#")
r.fill(12, 8, 12, 9)
r.put(2, 1, "u")
r.door_side("L", 41, 43, "2").door_side("R", 41, 43, "3")
r.save({"1": "B9.3", "2": "M4.2", "3": "M6.1"}, mapxy=(9, 10), scene="pozo",  # salas-flojas-6: back.shaft@pozo
       note="La antigua L9: ascensor de agua bajo la poza turbia de B9. La corriente sube; la mitad izquierda está "
            "tranquila para bajar, con una medusa a la deriva. Repisas de roca alternas.")

# ---------------------------------------------------------------- M6: the dead lake (out to the Lagos)
r = Room("M6", "Lago muerto", 148, 12)
cave(r, 1, 1, 146, 10, top=1, bottom=1, seed=6)
flood(r, 1, 146, 4, 10)
r.put(50, 4, "u").put(100, 10, "z").put(34, 10, "y")                  # a jellyfish just under the surface ... and an eel in a floor pocket
r.door_side("L", 7, 9, "1").door_side("R", 5, 7, "2")
r.save({"1": "M5.3", "2": "L13.1"}, rastros=[dict(id="8", x=20, row=9)], mapxy=(10, 11), scene="lago",
       note="Agua quieta y oscura bajo B10 y B11; sale a la galería ahogada (L13) y al fondo de los Lagos. Una medusa justo bajo la superficie y un cangrejo en el fondo.")


def zone_checks():
    found, lines = [], []

    def walk(keys, start):
        seen, doors, todo = set(), set(), [start]
        while todo:
            rid, door = todo.pop()
            if (rid, door) in seen or rid not in ROOMS:
                continue
            seen.add((rid, door))
            for d in analyse(rid, keys).get(door, ([], []))[0]:
                doors.add((rid, d))
                e = next(x for x in ROOMS[rid]["exits"] if x["door"] == d)
                todo.append((e["to"].split(".")[0], e["toDoor"] if "toDoor" in e else e["to"].split(".")[1]))
        return doors

    def expect(cond, rid, text):
        if not cond:
            found.append((rid, "llaves-de-zona", text))
        lines.append(f"  {'ok ' if cond else 'MAL'} {rid}: {text}")

    d = walk(WATER, ("M0", "1"))
    expect(("M6", "2") in d, "M6", "con AGUA, de G10 se llega a la salida de los Lagos (L13)")
    expect(("M5", "1") in d, "M5", "con AGUA se sube por la chimenea hasta B9")
    back = walk(WATER, ("M6", "2"))
    expect(("M0", "1") in back, "M0", "desde los Lagos se vuelve a G10 (bucle)")
    dry = walk(BASE, ("M0", "1"))
    expect(not dry, "M0", "sin AGUA no se entra")
    return found, lines


def main():
    plan = [(rid, WATER) for rid in ("M0", "M1", "M2", "M3", "M4", "M5", "M6")] + [("M3", AFTER)]
    extra, lines = zone_checks()
    print("Llaves de zona")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "M", "Aguas muertas", "Assets/Nucleo/Data/Zones/aguas.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
