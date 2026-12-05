#!/usr/bin/env python3
"""El Pozo del gigante (world C, design/mapa/mundo-c.html; blockout). Seen from La Cornisa the whole game, opened only
at the end: the seal in K5's floor gives way to the four memories. The brim (H1), then the long fall (H2) past the
Ruinas, straight down to the Núcleo (N1). One way: there is no climbing back.

Usage: python3 tools/design/salas_pozo.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave, sketch  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

END = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS", "AGUA", "LANZAR", "CARGA",
       "FUERZA", "TREPAR", "SELLO"}

# ---------------------------------------------------------------- H1: the brim
r = Room("H1", "Brocal", 40, 16)
cave(r, 1, 3, 38, 13, top=2, bottom=0, seed=51)
r.carve(1, 11, 38, 13)
r.carve(20, 0, 24, 3).door_side("T", 20, 24, "1")
r.fill(4, 14, 13, 14).fill(4, 11, 13, 11, "#")
r.carve(30, 14, 34, 15).door_side("B", 30, 34, "2")
r.put(8, 10, "x")                                        # an escoria on the brim ledge, glowing like the core below (off the roof door: no hit on entry)
r.save({"1": "K5.3", "2": "H2.1"}, rastros=[dict(id="17", x=25, row=13)], light=True, mapxy=(26, 1),
       note="Bajo el sello: el brocal del Pozo. Los glifos de las paredes cuentan los cuatro recuerdos. Abajo, la caída. Una escoria en el brocal.")

# ---------------------------------------------------------------- H2: the fall through the Ruinas (salas-repetitivas.md P4)
# The last descent, the most watched moment of the game: five storeys instead of eleven equal landings. (1) The brim:
# two broken landings that turn the fall left and right, a root bat under the first one's broken end. (2) The builders'
# floor: an old deck of dry root across the whole shaft (stone where the fall lands, so the golem walks onto it and its
# Pisotón breaks it). (3) The town inside: a gallery with a glyph stone in the middle and windows either side, then two
# balconies with more windows, the way down between them. (4) The throat: rock teeth from alternate walls; the fall
# weaves between them (or lands on one and walks off), a bat under the second. (5) The last 30 m, no ledges at all,
# straight down to the Núcleo. Only down (R3): nothing climbs back.
OPEN = "#" + "." * 14 + "#"
NARROW = "###" + "." * 10 + "###"
rows = ["#####.....######"]                                  # 0   the door from the brim (cols 5-9)
rows += [OPEN] * 9                                           # 1-9
rows += ["############...#"]                                 # 10  landing 1: broken at the right end
rows += [OPEN] * 11                                          # 11-21
rows += ["#...############"]                                 # 22  landing 2: broken at the left end
rows += [OPEN] * 11                                          # 23-33
rows += ["######ppppp#####"]                                 # 34  the builders' deck: stone under the drop, dry root
rows += [OPEN] * 11                                          # 35-45
rows += ["#..##########..#"]                                 # 46  the gallery: open at both ends
rows += [OPEN] * 13                                          # 47-59
rows += ["######....######"]                                 # 60  the two balconies, the way down between them
rows += [OPEN] * 9                                           # 61-69
rows += [NARROW] * 8                                         # 70-77  the throat narrows
rows += ["#########....###"]                                 # 78  tooth 1 (left)
rows += [NARROW] * 9                                         # 79-87
rows += ["###....#########"]                                 # 88  tooth 2 (right)
rows += [NARROW] * 9                                         # 89-97
rows += ["#########....###"]                                 # 98  tooth 3 (left)
rows += [NARROW] * 9                                         # 99-107
rows += ["###....#########"]                                 # 108 tooth 4 (right)
rows += [NARROW] * 6                                         # 109-114
rows += [OPEN] * 31                                          # 115-145 the last 30 m: nothing to hold on to
rows += ["##............##"] * 2                             # 146-147 the bottom closes in a little round the hole
rows += ["###..........###"]                                 # 148
rows += ["#####.....######"]                                 # 149 the hole down to the Núcleo (cols 5-9)
r = Room("H2", "Caída por el corte de las Ruinas", 16, len(rows))
sketch(r, rows)
r.door_side("T", 5, 9, "1").door_side("B", 5, 9, "2")
r.put(11, 11, "s")                                           # under landing 1's broken end: wakes as the golem drops past
r.put(10, 89, "s")                                           # under tooth 2
# scene "pozo" (salas-flojas-3): the shaft keeps its back band empty (Biomes/nucleo.json "@pozo"). Decor: a glyph stone
# on the gallery floor (the town carved its story in the Well's walls) and windows in the back wall at the gallery and
# the balconies (cold light from the town's streets falling in).
r.save({"1": "H1.2", "2": "N1.1"}, mapxy=(26, 2), scene="pozo",
       decor=[dict(kind="mural", x=8, row=45), dict(kind="ventanas", x=8, row=41), dict(kind="ventanas", x=8, row=55)],
       note="Caída por las Ruinas: el Pozo atraviesa el pueblo de piedra (se construyó a su alrededor). Dos rellanos "
            "rotos, una tarima de raíz seca de pared a pared que cede al pisotón, la galería con una piedra de glifos y "
            "ventanas, dos balcones, la garganta de dientes de roca y los últimos 30 m sin nada, hasta el Núcleo. Solo "
            "se baja. Dos murciélagos de raíz.")


def main():
    plan = [(rid, END) for rid in ROOMS]
    d = analyse("H2", END)
    ok = "2" in d["1"][0]
    print("Llaves de zona\n  " + ("ok " if ok else "MAL") + " H2: del brocal se cae al Núcleo")
    extra = [] if ok else [("H2", "llaves-de-zona", "del brocal se cae al Núcleo")]
    sys.exit(1 if report(plan, "H", "El Pozo del gigante", "Assets/Nucleo/Data/Zones/pozo.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
