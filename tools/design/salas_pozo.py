#!/usr/bin/env python3
"""El Pozo del gigante (world C, design/mapa/mundo-c.html; blockout). Seen from La Cornisa the whole game, opened only
at the end: the seal in K5's floor gives way to the four memories. The brim (H1), then the long fall (H2) past the
Ruinas, straight down to the Núcleo (N1). One way: there is no climbing back.

Usage: python3 tools/design/salas_pozo.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave  # noqa: E402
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
r.save({"1": "K5.3", "2": "H2.1"}, light=True, mapxy=(26, 1),
       note="Bajo el sello: el brocal del Pozo. Los glifos de las paredes cuentan los cuatro recuerdos. Abajo, la caída. Una escoria en el brocal.")

# ---------------------------------------------------------------- H2: the Well
r = Room("H2", "El Pozo", 16, 150)
r.carve(1, 0, 14, 148).door_side("T", 5, 9, "1").door_side("B", 5, 9, "2")
for i, y in enumerate(range(20, 140, 12)):              # broken landings to break the fall (and look at the Ruinas)
    x = 1 if i % 2 == 0 else 10
    r.fill(x, y, x + 4, y)
r.put(3, 45, "s").put(12, 81, "s")                       # two bats hanging under broken landings
# scene "pozo" (salas-flojas-3): the shaft keeps its back band empty (Biomes/nucleo.json "@pozo"): rock masses and
# crystals set on the band's ground floated in mid-air beside the broken landings
r.save({"1": "H1.2", "2": "N1.1"}, mapxy=(26, 2), scene="pozo",
       note="Caída larga por el Pozo, que atraviesa las Ruinas (se construyeron a su alrededor). Solo se baja. Dos murciélagos cuelgan bajo los rellanos rotos.")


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
