#!/usr/bin/env python3
"""Salas del prólogo, El Pueblo (design/concepto.md, "Decisiones sobre la visión": prólogo jugable y corto, 3 salas,
~5 min, sin combate) -> Assets/Nucleo/Data/Zones/pueblo.json.

Mismo DSL y validador que La Grieta (salas_lib.py; leyenda completa allí). Letras nuevas del prólogo (aire para el
validador; el juego les da vida, ver Assets/Nucleo/Scripts/World/Prologue.cs y Assets/Nucleo/Data/prologo.json):
  i  el amigo: su primera 'i' es donde empieza, las siguientes donde espera (va por delante)
  G  un guardia (patrulla entre la 'h' más cercana a cada lado en su fila; cono de visión)
  h  punto donde el guardia da la vuelta     C  carro para esconderse detrás (se empuja con E)
  R  los barrotes de la celda (sólidos hasta que el amigo los abre)

P1 celda del laboratorio -> P2 calles de noche (sigilo) -> P3 borde de la grieta -> G1 (aparece en su 'P').
Uso: python3 -I tools/design/salas_pueblo.py > design/mapa/pueblo-validacion.txt
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import Room, report  # noqa: E402

# ---------------------------------------------------------------- P1: the laboratory cell (night)
# The giant wakes chained in the cell on the left. The friend comes in from the right, frees him and opens the bars;
# then he teaches walking (the lab floor) and jumping (the 2 m dais up to the door).
r = Room("P1", "Celda del laboratorio", 36, 13)
r.carve(1, 2, 34, 10)
r.fill(1, 2, 4, 3).fill(26, 2, 34, 2)                 # ceiling vaults (not a flat lid)
r.put(3, 10, "P")                                     # the giant, chained, on the cell floor
r.fill(11, 2, 11, 10, "R")                            # the cell bars, floor to ceiling
r.fill(21, 9, 34, 10)                                 # the dais: one 2 m jump up to the door
r.put(31, 10 - 2, "i")                                # the friend starts at the door (walks to the cell)
r.put(15, 10, "i").put(29, 8, "i")                    # waits by the bench, then at the door
r.door_side("R", 6, 8, "1")
r.save({"1": "P2.1"}, mapxy=(0, 0), scene="celda",
       note="El amigo suelta al gigante y abre la celda; enseña a moverse (suelo del laboratorio) y a saltar (la tarima).")

# ---------------------------------------------------------------- P2: night streets (stealth)
# Three beats, each a guard (vision cone; seen = back to the entrance with a fade, no damage) and a cart to hide
# behind. 1: a guard patrols the lower street; push the cart along and let him pass. 2: the raised street, a guard
# and a cart already in the middle. 3: a sentry on top of the gate arch looks down the street; run under the arch
# when he turns. The friend waits at each corner and goes ahead when the giant reaches him.
r = Room("P2", "Calles de noche", 78, 16)
r.carve(0, 0, 77, 13)
r.fill(0, 5, 0, 10).fill(77, 0, 77, 10)               # town wall on the left, the gate's tower on the right
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.put(7, 13, "i")                                     # the friend, first corner
r.put(12, 13, "C")                                    # beat 1: a cart at the start
r.put(15, 13, "h").put(24, 13, "G").put(29, 13, "h")
r.fill(31, 12, 52, 13)                                # beat 2: the raised street (2 m step up)
r.put(33, 11, "i")
r.put(38, 11, "h").put(41, 11, "C").put(46, 11, "G").put(51, 11, "h")
r.put(56, 13, "i").put(57, 13, "C")                   # beat 3: last cart before the gate
r.fill(62, 8, 76, 9)                                  # the gate arch (anchored to the tower), 4 m clear under it
r.put(64, 7, "h").put(67, 7, "G").put(72, 7, "h")     # the sentry on top of the arch
r.put(74, 13, "i")                                    # the friend at the gate
r.save({"1": "P1.1", "2": "P3.1"}, mapxy=(1, 0), sky=True, scene="calles",
       note="Sigilo sencillo: tres guardias con cono de visión y carros para esconderse. Si te ven, vuelves a la entrada.")

# ---------------------------------------------------------------- P3: the edge of the crack
# Outside the village, the crack where the friend found the giant. The friend stops, says goodbye and sets up his
# camp; the giant goes down the crack into La Grieta (G1, where the camp also stands).
r = Room("P3", "Borde de la grieta", 40, 16)
r.carve(0, 0, 39, 11)
r.fill(0, 4, 0, 8)                                    # the last stretch of the village wall
r.door_side("L", 9, 11, "1")
r.fill(33, 6, 39, 11).fill(36, 3, 39, 5)             # the cliff beyond the crack
r.put(4, 11, "i").put(21, 11, "i")                    # the friend walks in with him and stops at the edge
r.carve(26, 12, 31, 15).door_side("B", 26, 31, "9")   # the crack: down into La Grieta
r.save({"1": "P2.2", "9": "G1.P"}, mapxy=(2, 0), sky=True, scene="borde",
       note="El amigo se queda arriba y monta su campamento; el gigante baja por la grieta a G1.")


def main():
    plan = [("P1", set()), ("P2", set()), ("P3", set())]
    sys.exit(1 if report(plan, "P", "El Pueblo", "Assets/Nucleo/Data/Zones/pueblo.json") else 0)


if __name__ == "__main__":
    main()
