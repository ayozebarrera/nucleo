#!/usr/bin/env python3
"""Salas del Bosque Hundido (design/zonas/bosque-hundido.md) -> Assets/Nucleo/Data/Zones/bosque.json.

Mismo DSL y validador que La Grieta (salas_lib.py; leyenda completa allí). Letras nuevas de esta zona:
  m  seta que rebota (aire, sobre el suelo): gris y mustia hasta SETAS; viva, pisarla lanza al gigante ~5 filas
  L  puerta antigua con glifos (sólida hasta LEER; se abre pulsando arriba a su lado y queda abierta)
  n  nodo alto que tapa un paso fuera de alcance (sólido; solo lo purifica LANZAR, de los Lagos)

Uso: python3 -I tools/design/salas_bosque.py > design/mapa/bosque-validacion.txt
Emite observaciones, no veredictos.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import Room, report  # noqa: E402

# Keys held when falling from G12 (design/concepto.md, "Ritmo de poderes": the forest is played with PURIFICAR and LIANAS;
# LEER may still be missing if the friend was not visited). SETAS from the forest guardian (B10); no other power in the forest.
BASE = {"PURIFICAR", "LIANAS"}

# ---------------------------------------------------------------- B1: the bottom of the drop (arrival)
r = Room("B1", "Fondo del descenso", 44, 24)
r.carve(19, 0, 22, 9).door_side("T", 19, 22, "9")       # the long fall from G12
r.carve(1, 8, 42, 20)
r.fill(1, 8, 8, 17)                                     # left wall over the ancient door's alcove
r.fill(9, 8, 14, 10).fill(28, 8, 42, 9).fill(36, 10, 42, 15)   # hanging root masses
r.fill(16, 20, 25, 20)                                  # mound of soft roots where the giant lands
r.fill(29, 19, 33, 20)                                  # a 2 m root to climb
r.put(11, 20, "m").put(12, 20, "m")                     # the first dead mushroom: grey, seen on arrival
r.fill(3, 18, 4, 20, "L")                               # the ancient door: glyphs of the giant's people
r.fill(20, 0, 21, 19, "v")                              # vines down the shaft from G12: the climb back to La Grieta
r.door_side("L", 18, 20, "1").door_side("R", 18, 20, "2")
r.save({"9": "G12.9", "1": "B12.1", "2": "B2.1"}, mapxy=(5, 7),
       note="Llegada. Se cae desde G12; las lianas que cuelgan del pozo (LIANAS) suben de vuelta a G12. A la izquierda, la puerta antigua (LEER); a la derecha, el bosque.")

# ---------------------------------------------------------------- B12: the ancient door's shaft, back up to G7
r = Room("B12", "Puerta antigua", 30, 34)
r.carve(2, 10, 27, 31)                                  # lower hall
r.carve(28, 29, 29, 31).door_side("R", 29, 31, "1")
r.carve(2, 2, 27, 5).carve(2, 6, 5, 9)                  # upper passage and the hole between both
r.fill(3, 2, 4, 31, "v")                                # vine wall from the hall floor up to the ceiling
r.fill(14, 2, 15, 5, "F")                               # reinforced wall: nobody comes down from G7 before the boss
r.carve(22, 0, 25, 1).door_side("T", 22, 25, "2").fill(23, 0, 24, 5, "v")
r.fill(9, 23, 13, 23).fill(16, 21, 20, 21).fill(22, 19, 27, 19)   # ledges off the vines to the fragment
r.put(25, 18, "K")
r.save({"1": "B1.1", "2": "G7.5"}, gives=["FRAGMENTO"], mapxy=(4, 7),
       note="Tras la puerta antigua: lianas hasta G7 (atajo al campamento) y un fragmento en las repisas. La pared "
            "reforzada impide bajar desde G7 sin haber vencido al guardián.")

# ---------------------------------------------------------------- B2: the clearing of dead mushrooms (hub)
r = Room("B2", "Claro de setas muertas", 52, 26)
r.carve(1, 10, 50, 22)
r.carve(25, 0, 28, 9).door_side("T", 25, 28, "3").fill(26, 0, 27, 17, "v")   # vines hang from the canopy hole down to ledge 1
r.door_side("L", 20, 22, "1")
r.fill(44, 10, 50, 17).fill(47, 18, 48, 22, "k").door_side("R", 20, 22, "2")   # cracked roots: a punch
r.fill(23, 18, 29, 18)                                  # ledge 1, 5 m up
r.fill(21, 10, 22, 22, "v")                             # a vine from the floor to the ceiling, past ledge 1 (the mushrooms come later)
r.put(30, 22, "m").put(31, 22, "m")                     # floor mushroom -> ledge 1
r.put(24, 17, "m").put(25, 17, "m")                     # ledge-1 mushroom -> the hanging vines -> B7
r.put(8, 22, "m").put(9, 22, "m").put(14, 22, "m").put(15, 22, "m")   # the clearing: dead mushrooms everywhere
r.fill(17, 21, 20, 22)                                  # a 2 m stump
r.fill(1, 10, 6, 13).fill(36, 10, 43, 11)
r.save({"1": "B1.2", "2": "B3.1", "3": "B7.1"}, mapxy=(6, 8),
       note="Cruce. Setas muertas por todas partes (una promesa: SETAS las despierta la jefa del bosque). Una liana sube a la "
            "repisa; de ella, las lianas que cuelgan del hueco de las copas llevan a B7. A la derecha, "
            "raíces agrietadas (golpe).")

# ---------------------------------------------------------------- B3: the root vault
r = Room("B3", "Bóveda de raíces", 44, 22)
r.carve(1, 4, 42, 18)
r.door_side("L", 16, 18, "1")
r.fill(1, 4, 42, 6).fill(10, 7, 12, 11).fill(24, 7, 26, 10)   # ceiling and hanging root arches
r.carve(15, 19, 18, 19, "X")                            # thorn pit, 4 wide: a clean jump
r.carve(21, 19, 28, 19, "X").fill(21, 20, 28, 20)       # a wider thorn bed...
r.fill(23, 17, 26, 17)                                  # ...crossed by two short hops on a low root bridge
r.fill(31, 17, 34, 18)                                  # 2 m step
r.carve(38, 19, 41, 21).door_side("B", 38, 41, "2").fill(39, 9, 40, 21, "v")   # hole down to the hollow tree (vine climbable up to the vault)
r.fill(29, 4, 42, 8)
r.save({"1": "B2.2", "2": "B4.1"}, mapxy=(7, 8),
       note="Raíces y espinas: saltos limpios y un puente de raíz sobre un lecho más ancho. El agujero baja al árbol hueco.")

# ---------------------------------------------------------------- B4: the hollow tree (hub with a rest altar)
r = Room("B4", "Árbol hueco", 34, 34)
r.carve(3, 2, 28, 30)
r.carve(14, 0, 17, 1).door_side("T", 14, 17, "1").fill(15, 0, 16, 7, "v")
r.fill(12, 8, 24, 8)                                    # P1: where you land from B3
r.fill(4, 15, 10, 15).fill(17, 20, 23, 20)              # P2, P3 down the trunk
r.fill(26, 2, 27, 30, "v")                              # vines up the inner wall to the ceiling, back to P1
r.carve(29, 28, 33, 30).fill(29, 28, 30, 30, "c").door_side("R", 28, 30, "2")   # crust over the nest's tunnel
r.carve(14, 31, 17, 33).fill(14, 31, 17, 32, "c").door_side("B", 14, 17, "3")   # corruption roots in the floor (purifiable: main path until the M3 rebuild)
r.fill(15, 9, 16, 30, "v").fill(15, 33, 16, 33, "v")  # dead vines over the veins: the climb back up from B9
r.put(7, 30, "S")
r.save({"1": "B3.2", "2": "B5.1", "3": "B9.1"}, light=True, mapxy=(7, 9),
       note="Dentro del tronco. Descanso. La costra (PURIFICAR) da al nido; las raíces del suelo (PURIFICAR) se ven "
            "desde la primera visita y bajan a las raíces profundas.")

# ---------------------------------------------------------------- B5: the corrupted nest
r = Room("B5", "Nido corrompido", 48, 18)
r.carve(1, 3, 46, 15)
r.door_side("L", 13, 15, "1").door_side("R", 13, 15, "2")
r.fill(1, 3, 46, 5).fill(8, 6, 16, 7, "D")              # deep veins on the ceiling: a promise
r.carve(10, 16, 13, 16, "X").fill(10, 17, 13, 17)        # thorn pit
r.fill(20, 6, 21, 15, "c")                              # crust column, floor to ceiling
r.fill(25, 14, 27, 15).fill(28, 12, 31, 15).fill(32, 14, 33, 15)             # the nest mound, 2 m at a time
# (no thorns at the tunnel mouth: under the low ceiling, without the ram, they could not be crossed without damage)
r.fill(35, 6, 46, 10).fill(40, 11, 41, 15, "k")          # low tunnel, a cracked wall at its end
r.save({"1": "B4.2", "2": "B6.1"}, mapxy=(8, 9),
       note="Corrupción por todas partes: costra, espinas, pared agrietada. Venas profundas en el techo.")

# ---------------------------------------------------------------- B6: the heart of the forest (healed, no power)
r = Room("B6", "Corazón del bosque", 48, 24)
r.carve(1, 2, 46, 19)
r.fill(1, 2, 10, 6).fill(1, 10, 10, 10).door_side("L", 7, 9, "1")   # entry ledge, 10 m over the floor
r.fill(27, 15, 31, 19, "N")                             # the mycelium heart, 5 m tall on the floor: purifying it revives every mushroom
r.fill(14, 15, 19, 15).put(14, 14, "m").put(15, 14, "m")   # left: dormant mushrooms (SETAS, from the doe in B10)
r.fill(11, 2, 12, 19, "v")                              # the way back up: vines from the floor past the entry ledge
r.put(20, 19, "m").put(21, 19, "m")
r.fill(44, 15, 46, 15).put(45, 14, "m").put(46, 14, "m")   # right: up to the high node
r.put(42, 19, "m").put(43, 19, "m")
r.fill(38, 10, 43, 10).put(39, 9, "m").put(40, 9, "m")
r.carve(36, 0, 39, 1).fill(36, 1, 39, 1, "n").door_side("T", 36, 39, "2").fill(38, 2, 39, 4, "v")
r.fill(22, 2, 33, 4)
r.save({"1": "B5.2", "2": "B11.1"}, gives=[], light=True, mapxy=(9, 9),
       note="Se entra cayendo. Purificar el corazón lo cura (no da poder: las setas despiertan al vencer a la jefa); las lianas de la izquierda suben de "
            "vuelta a la repisa. Las setas siguen mustias. Arriba a la derecha, un nodo alto tapa un hueco (LANZAR).")

# ---------------------------------------------------------------- B11: the high node (optional, LANZAR)
r = Room("B11", "Nodo alto", 30, 14)
r.carve(2, 1, 27, 9)
r.carve(4, 10, 7, 13).door_side("B", 4, 7, "1").fill(5, 1, 6, 13, "v")
r.fill(18, 5, 27, 5).put(14, 9, "m").put(15, 9, "m")
r.put(24, 4, "K")
r.save({"1": "B6.2"}, gives=["FRAGMENTO"], mapxy=(9, 8),
       note="Vuelta atrás desde los Lagos: tras el nodo alto, un fragmento en una repisa a la que solo llega una seta.")

# ---------------------------------------------------------------- B7: the canopy
r = Room("B7", "Copas", 54, 22)
r.carve(1, 2, 52, 18)
r.carve(2, 19, 5, 21).door_side("B", 2, 5, "1").fill(3, 5, 4, 21, "v")
r.fill(7, 13, 14, 13)                                   # crown 1
r.fill(19, 11, 24, 11).put(22, 10, "m").put(23, 10, "m")   # crown 2: a dormant mushroom (SETAS, from the doe in B10)
r.fill(26, 2, 27, 12, "v")                              # a hanging vine from crown 2 up to crown 3
r.fill(28, 7, 33, 7)                                    # crown 3
r.fill(38, 9, 44, 9)                                    # crown 4
r.fill(46, 7, 52, 7).fill(46, 2, 52, 3).door_side("R", 4, 6, "2")
r.fill(1, 2, 20, 4)
r.save({"1": "B2.3", "2": "B8.1"}, mapxy=(6, 7),
       note="Saltos de copa en copa sobre el suelo del bosque; un rebote cruza el hueco grande. Caer solo cuesta volver "
            "a trepar.")

# ---------------------------------------------------------------- B8: the forest shrine (memory 2)
r = Room("B8", "Santuario del bosque", 40, 16)
r.carve(1, 3, 38, 11)
r.fill(1, 3, 6, 5).fill(30, 3, 38, 5).fill(14, 3, 24, 3)
r.door_side("L", 9, 11, "1")
r.put(24, 11, "K").put(12, 11, "S")
r.save({"1": "B7.2"}, gives=["MEMORIA_2", "FRAGMENTO"], light=True, mapxy=(7, 7),
       note="Calma. Segundo recuerdo y un fragmento. Descanso.")

# ---------------------------------------------------------------- B9: the deep roots
r = Room("B9", "Raíces profundas", 50, 26)
r.carve(1, 3, 48, 23)
r.carve(14, 0, 17, 2).door_side("T", 14, 17, "1").fill(15, 0, 16, 20, "v")
r.fill(26, 3, 48, 18).fill(30, 19, 31, 23, "c").door_side("R", 21, 23, "2")   # the roots before the boss (purifiable: main path until the M3 rebuild)
r.fill(1, 3, 10, 8).fill(19, 3, 25, 6)
r.fill(6, 19, 11, 19).fill(20, 22, 22, 23)
r.carve(3, 24, 8, 24, "w").carve(4, 25, 7, 25).door_side("B", 4, 7, "3")   # murky pool down to the lakes (AGUA)
r.save({"1": "B4.3", "2": "B10.1", "3": "L9.1"}, mapxy=(7, 10),
       note="Raíces que bajan; un muro de venas profundas para usar la carga otra vez antes de la jefa. Una poza de agua "
            "turbia baja a la Corriente (L9) con AGUA.")

# ---------------------------------------------------------------- B10: the forest guardian (boss)
r = Room("B10", "Guardiana del bosque", 60, 24)
r.carve(1, 4, 58, 21)
r.door_side("L", 19, 21, "1").door_side("R", 19, 21, "2")
r.fill(1, 4, 58, 5).fill(1, 6, 8, 8).fill(51, 6, 58, 8)
r.fill(6, 17, 12, 17).fill(47, 17, 53, 17)              # side ledges, 5 m up
r.put(13, 21, "m").put(14, 21, "m").put(45, 21, "m").put(46, 21, "m")   # mushrooms up to them
r.fill(23, 20, 25, 21).fill(34, 20, 36, 21)             # two stumps to hop over her charge
r.put(30, 21, "B").put(40, 21, "K")                    # the altar comes down on defeat: SETAS
r.save({"1": "B9.2", "2": "L1.1"}, gives=["SETAS"], boss=True, mapxy=(8, 10),
       note="Jefa. Arena ancha y plana: dos tocones y dos repisas (con setas, más adelante). Al vencerla baja el altar "
            "de las setas (SETAS) y se abre el camino a los Lagos.")


def main():
    # Main path (decision 2026-12-02, until the M3 rebuild): B1 -> ... -> B6 (heart healed, no power) -> B4 -> B9 ->
    # B10 (SETAS from the doe) -> back up to G12. FUERZA comes from the lakes boss, CARGA from the ruins.
    C = BASE
    F = BASE | {"SETAS"}
    plan = [
        ("B1", BASE), ("B1", BASE | {"LEER"}),       # BASE: from 2 (the forest) the shaft's vines reach 9 (G12)
        ("B12", {"PURIFICAR", "LIANAS", "LEER"}),       # dropping in from G7 before the boss: the wall holds
        ("B12", BASE | {"LEER"}), ("B12", F | {"LEER"}),
        ("B2", BASE), ("B3", BASE), ("B3", BASE, "", "X"), ("B4", BASE), ("B5", BASE), ("B5", BASE, "", "X"),
        ("B6", BASE, "N"), ("B6", C, "N"),
        ("B5", C), ("B4", C), ("B9", C), ("B10", C),
        ("B2", BASE), ("B7", BASE), ("B8", BASE),     # the shrine (memory 2) is reachable without SETAS
        ("B10", F), ("B9", F), ("B4", F), ("B3", F), ("B2", F), ("B1", F),   # the way back up to La Grieta
        ("B2", F | {"SETAS"}), ("B7", F | {"SETAS"}),  # back from the lakes with SETAS
        ("B6", F | {"SETAS", "AGUA", "LANZAR"}, "N"), ("B11", F | {"SETAS", "AGUA", "LANZAR"}), ("B9", F | {"AGUA"}),
    ]
    sys.exit(1 if report(plan, "B", "Bosque Hundido", "Assets/Nucleo/Data/Zones/bosque.json") else 0)


def dump():
    """Prints every room's grid (for eyeballing while painting)."""
    from salas_lib import ROOMS
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
