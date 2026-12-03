#!/usr/bin/env python3
"""Salas del prólogo, El Pueblo: los decorados de la escena contada (design/narrativa/prologo-escena.md; design/concepto.md,
"Prólogo contado, no jugado") -> Assets/Nucleo/Data/Zones/pueblo.json. Nadie las juega: la escena mueve a los actores.

Mismo DSL y validador que La Grieta (salas_lib.py; leyenda completa allí). Letras nuevas del prólogo (aire para el
validador; el juego les da vida, ver Assets/Nucleo/Scripts/World/Prologue.cs y PrologueStory.cs):
  G  un guardia (actor de la escena: anda, se vuelve, sube y baja el farol; ni cono ni patrulla)
  R  los barrotes de la celda (sólidos hasta que el amigo los abre)

P1 celda del laboratorio -> P2 calles al atardecer -> P3 borde de la grieta -> G1 (aparece en su 'P').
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
r.door_side("R", 6, 8, "1")
r.save({"1": "P2.1"}, mapxy=(4, 1), scene="celda",
       note="Tres noches: el amigo trae piedras que brillan; al atardecer abre la celda y suelta al gigante.")

# ---------------------------------------------------------------- P2: the streets at dusk (shots 6-8 of the scene)
# The laboratory street, the raised market terrace (a 2 m step) and the town gate. Villagers hurry home as the giant
# passes; two guards and a sentry on the arch watch and step aside.
r = Room("P2", "Calles de noche", 78, 16)
r.carve(0, 0, 77, 13)
r.fill(0, 5, 0, 10).fill(77, 0, 77, 10)               # town wall on the left, the gate's tower on the right
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.put(24, 13, "G")                                    # guard 1
r.fill(31, 12, 52, 13)                                # the market terrace (2 m step up)
r.put(46, 11, "G")                                    # guard 2
r.fill(62, 8, 76, 9)                                  # the gate arch (anchored to the tower), 4 m clear under it
r.put(67, 7, "G")                                     # the sentry on top of the arch
r.save({"1": "P1.1", "2": "P3.1"}, mapxy=(5, 1), sky=True, scene="calles",
       note="La huida al atardecer: los vecinos se encierran y los guardias se apartan; nadie corta el paso.")

# ---------------------------------------------------------------- P3: the edge of the crack
# Outside the village, the crack where the friend found the giant. The friend stops, says goodbye and sets up his
# camp; the giant goes down the crack into La Grieta (G1, where the camp also stands).
r = Room("P3", "Borde de la grieta", 40, 16)
r.carve(0, 0, 39, 11)
r.fill(0, 4, 0, 8)                                    # the last stretch of the village wall
r.door_side("L", 9, 11, "1")
r.fill(33, 6, 39, 11).fill(36, 3, 39, 5)             # the cliff beyond the crack
r.carve(26, 12, 31, 15).door_side("B", 26, 31, "9")   # the crack: down into La Grieta
r.save({"1": "P2.2", "9": "G1.P"}, mapxy=(7, 1), sky=True, scene="borde",
       note="El amigo se queda arriba y monta su campamento; el gigante baja por la grieta a G1.")


def main():
    plan = [("P1", set()), ("P2", set()), ("P3", set())]
    sys.exit(1 if report(plan, "P", "El Pueblo", "Assets/Nucleo/Data/Zones/pueblo.json") else 0)


if __name__ == "__main__":
    main()
