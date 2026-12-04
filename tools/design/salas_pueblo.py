#!/usr/bin/env python3
"""Salas del prólogo, El Pueblo: los decorados de las viñetas (design/narrativa/prologo-escena.md) ->
Assets/Nucleo/Data/Zones/pueblo.json. P1 y P2 solo son decorado de viñetas quietas; P3 es además el borde jugable.

Mismo DSL y validador que La Grieta (salas_lib.py; leyenda completa allí). Letras del prólogo (ver
Assets/Nucleo/Scripts/World/Prologue.cs y PrologueStory.cs):
  R  los barrotes de la celda (aire para el validador; el juego los sube y baja por viñeta)
  E  la barrera de estacas del borde (sólida siempre, más alta que el salto del gólem)

P1 celda del laboratorio -> P2 calles al atardecer -> P3 borde de la grieta -> G1 (aparece en su 'P').
Uso: python3 -I tools/design/salas_pueblo.py > design/mapa/pueblo-validacion.txt
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import Room, report  # noqa: E402

# ---------------------------------------------------------------- P1: the laboratory cell (night)
# The cell on the left (the giant chained in it), the laboratory floor and the dais up to the door: vignettes 1-8.
r = Room("P1", "Celda del laboratorio", 36, 13)
r.carve(1, 2, 34, 10)
r.fill(1, 2, 4, 3).fill(26, 2, 34, 2)                 # ceiling vaults (not a flat lid)
r.put(3, 10, "P")                                     # the giant, chained, on the cell floor
r.fill(11, 2, 11, 10, "R")                            # the cell bars, floor to ceiling
r.fill(21, 9, 34, 10)                                 # the dais: one 2 m jump up to the door
r.door_side("R", 6, 8, "1")
r.save({"1": "P2.1"}, mapxy=(-4, 2), scene="celda",
       note="Viñetas 1-8: la jaula, los experimentos, la piedra que brilla, la decisión y la noche en que el amigo lo suelta.")

# ---------------------------------------------------------------- P2: the streets at dusk (vignette 9)
# The laboratory street, the raised market terrace (a 2 m step) and the town gate; nobody in them but the two.
r = Room("P2", "Calles de noche", 78, 16)
r.carve(0, 0, 77, 13)
r.fill(0, 5, 0, 10).fill(77, 0, 77, 10)               # town wall on the left, the gate's tower on the right
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.fill(31, 12, 52, 13)                                # the market terrace (2 m step up)
r.fill(62, 8, 76, 9)                                  # the gate arch (anchored to the tower), 4 m clear under it
r.save({"1": "P1.1", "2": "P3.1"}, mapxy=(-3, 2), sky=True, scene="calles",
       note="Viñeta 9: el amigo señala la salida; al fondo, los faroles de los guardias.")

# ---------------------------------------------------------------- P3: the edge of the crack
# Outside the village, the crack where the friend found the giant (vignette 10 and the playable edge). The stake
# barrier at x 17-18 shuts the way back: 4 m of stakes, over the golem's 2.3 m jump. The friend throws his lantern
# down, climbs onto the golem's shoulder and the player jumps into the crack (G1).
r = Room("P3", "Borde de la grieta", 40, 16)
r.carve(0, 0, 39, 11)
r.fill(0, 4, 0, 8)                                    # the last stretch of the village wall
r.door_side("L", 9, 11, "1")
r.fill(33, 6, 39, 11).fill(36, 3, 39, 5)             # the cliff beyond the crack
r.fill(17, 8, 18, 11, "E")                            # the stake barrier: the village side is shut
r.carve(26, 12, 31, 15).door_side("B", 26, 31, "9")   # the crack: down into La Grieta
r.save({"1": "P2.2", "9": "G1.P"}, mapxy=(-1, 2), sky=True, scene="borde",
       note="El borde: el amigo tira su farol, sube al hombro del gólem y el jugador salta a la grieta (G1).")


def main():
    plan = [("P1", set()), ("P2", set()), ("P3", set())]
    sys.exit(1 if report(plan, "P", "El Pueblo", "Assets/Nucleo/Data/Zones/pueblo.json") else 0)


if __name__ == "__main__":
    main()
