#!/usr/bin/env python3
"""El Núcleo (world C, design/mapa/mundo-c.html; blockout). The end, under the Well: the antechamber (N1, a last rest),
the Shadow of the Core (N2, the final boss) and the core itself (N3). The altar in N3
gives FINAL, which starts the ending (design/narrativa/final.md).

Usage: python3 tools/design/salas_nucleo.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

END = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS", "AGUA", "LANZAR", "CARGA",
       "FUERZA", "TREPAR", "SELLO"}

# ---------------------------------------------------------------- N1: the antechamber (rest)
r = Room("N1", "Antecámara", 40, 20)
cave(r, 1, 4, 38, 17, top=3, bottom=0, seed=61)
r.carve(1, 15, 38, 17)
r.carve(5, 0, 9, 4).door_side("T", 5, 9, "1")
r.fill(4, 10, 10, 10)                                    # the landing under the Well
r.put(20, 17, "S")
r.door_side("R", 15, 17, "2")
r.save({"1": "H2.2", "2": "N2.1"}, rastros=[dict(id="18", x=30, row=17)], light=True, mapxy=(26, 9),
       scene="antecamara",  # arte-final: veins of the heart's light from the door of N2 ("@antecamara" slots)
       note="Al pie del Pozo: un último descanso antes del corazón del mundo.")

# ---------------------------------------------------------------- N2: the Shadow of the Core (final boss)
r = Room("N2", "Sombra del núcleo", 60, 30)
cave(r, 1, 5, 58, 26, top=5, bottom=0, seed=62)
r.carve(1, 23, 58, 26)
# salas-repetitivas.md P10: the floor is the core itself. A pit 6 m wide and 2 deep in the middle, under three slabs that
# ShadowBoss builds over it and breaks when the Shadow shows phase 3 (the losa 'M' shares one flag with every hatch,
# "mech:G2-G8", so the break is in code); the core's red glow shows at its bottom and the last phase is on two banks.
# The validator sees the pit open (the worst case): it is jumped across, or climbed out of.
r.carve(27, 27, 32, 28)
r.put(30, 26, "B")
r.door_side("L", 24, 26, "1").door_side("R", 24, 26, "2")
r.save({"1": "N1.2", "2": "N3.1"}, boss=True, mapxy=(27, 9), scene="corazon",  # salas-flojas-6: the heart's hall ("@corazon" slots)
       note="Jefe final: La Sombra del núcleo (docs/enemigos.md), el propio gólem del jugador hecho de corrupción. Al caer se deshace en luz hacia la puerta del núcleo. "
            "El suelo es el núcleo: tres losas en el centro que la Sombra rompe al pasar a la fase 3; debajo, el resplandor rojo del núcleo, y la última fase se pelea en dos orillas.")

# ---------------------------------------------------------------- N3: the core
r = Room("N3", "El núcleo", 30, 18)
cave(r, 1, 3, 28, 15, top=3, bottom=0, seed=63)
r.carve(1, 13, 28, 15)
r.put(20, 15, "K")
r.door_side("L", 13, 15, "1")
r.save({"1": "N2.2"}, gives=["FINAL"], light=True, mapxy=(29, 9), scene="latido",  # arte-final: the giant's heart ("@latido" slots)
       note="El núcleo del mundo. El gigante lo purifica: final (la escena aún no existe).")


def main():
    plan = [(rid, END) for rid in ROOMS]
    sys.exit(1 if report(plan, "N", "El Núcleo", "Assets/Nucleo/Data/Zones/nucleo.json") else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
