#!/usr/bin/env python3
"""Salas del Bosque Hundido, hito M3 (design/zonas/bosque-hundido-m3.md, BD1-BD8 aprobadas; grafo y cerrojos en
design/mapa/puzzle-del-mundo.md) -> Assets/Nucleo/Data/Zones/bosque.json.

Mismo DSL y validador que La Grieta (salas_lib.py; leyenda completa allí). Letras de esta zona:
  m  seta del plano de juego (aire, sobre el suelo): gris hasta SETAS; viva, lanza ~5 filas. Todas tienen un uso con
     SETAS (lint "seta-sin-uso"); las setas de fondo son decorado del bioma y nunca son una casilla (BD5)
  L  puerta antigua con glifos (sólida hasta LEER)       n  nodo alto (sólido hasta LANZAR)
  r  raíz dormida (sólida hasta el estado CORAZON)        a  alimentador del corazón (aire; purificable)
  f  fuente de un tapón de raíz (aire; purificable)       t  tapón de raíz (sólido hasta purificar su fuente)
  Enemigos del bosque, de momento solo marcas (aire; TODO en la spec): q escarabajo acorazado, g raíz acechante,
  j enjambre corrupto; o polilla (de La Grieta).

Estado CORAZON: se pone al curar el corazón de B6 (tres alimentadores 'a' y luego el nodo 'N'). Abre las raíces
dormidas (B4 -> B9), enciende el bosque y calma el nido de B5. No es un poder: no tiene reliquia.

Uso: python3 -I tools/design/salas_bosque.py > design/mapa/bosque-validacion.txt  (--dump imprime las cuadrículas)
Emite observaciones, no veredictos; tools/design/check_rooms.sh es la puerta.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import ROOMS, Room, analyse, report, _groups  # noqa: E402

# Keys held when falling from G12 (puzzle-del-mundo.md D1: LEER is required in La Grieta).
PRE = {"PURIFICAR", "LIANAS", "LEER", "ESQUIVE"}   # before B8 (ESQUIVE: G11, always before the forest; B6's third feeder takes its dash)
BASE = PRE | {"PISOTON"}                   # after the shrine (pisoton.md 3.1: B8 gives PISOTON)
HEART = BASE | {"CORAZON", "P:B3", "P:B6", "N:B6"}   # B3 and B6 dry roots were stomped through on the way (pisoton.md 3.8); B6's heart is healed (its node no longer blocks)                 # after healing the heart (B6)
SETAS = HEART | {"SETAS"}                 # after the doe (B10)
LATER = SETAS | {"FUERZA", "AGUA", "CARGA", "LANZAR"}   # every later power, for the promises

# ---------------------------------------------------------------- B1: the bottom of the drop (arrival)
r = Room("B1", "Fondo del descenso", 44, 26)
r.carve(19, 0, 22, 9).door_side("T", 19, 22, "9")       # the long fall from G12
r.carve(1, 8, 42, 20)
r.fill(1, 8, 8, 17)                                     # left wall over the ancient door's alcove
r.fill(9, 8, 14, 10).fill(28, 8, 42, 9).fill(36, 10, 42, 15)   # hanging root masses
r.fill(16, 20, 25, 20)                                  # mound of soft roots where the giant lands
r.fill(16, 20, 19, 20, "p").carve(16, 21, 19, 23)        # pisoton.md 3.8: part of it is dry root over a hollow...
r.fill(16, 21, 16, 23, "v").put(18, 23, "K")            # ...with Quietud (vines back up once it is broken)
r.fill(29, 19, 33, 20)                                  # a 2 m root to climb
r.put(11, 20, "m").put(12, 20, "m")                     # the first grey mushroom: with SETAS, up to the high step (BD7)
r.carve(1, 13, 8, 15).door_side("L", 13, 15, "3")       # the high step in the left root mass -> B12's upper passage
r.fill(3, 18, 4, 20, "L")                               # the ancient door: glyphs of the giant's people
r.fill(20, 0, 21, 19, "v")                              # vines down the shaft from G12: the climb back to La Grieta
r.door_side("L", 18, 20, "1").door_side("R", 18, 20, "2")
r.save({"9": "G12.9", "1": "B12.1", "2": "B2.1", "3": "B12.3"}, mapxy=(5, 3), gifts={(18, 23): ["VETA:quietud"]},
       note="Llegada. Se cae desde G12; las lianas del pozo suben de vuelta. A la izquierda, la puerta antigua (LEER) "
            "y una seta gris: con SETAS lanza al paso alto de la masa de raíces, que da al pasillo alto de B12.")

# ---------------------------------------------------------------- B12: the ancient door (mural, fragment 3, plug source)
# Map (tools/design/mapa_layout.py): doors 1 and 3 are 5 rows apart, like B1's doors 1 and 3, so the loop B1 <-> B12
# closes. The high step of B1 enters at the foot of a vine chimney in the right wall (4 more columns of rock), which
# climbs to the upper passage.
r = Room("B12", "Puerta antigua", 34, 34)
r.carve(2, 10, 27, 31)                                  # lower hall: the mural of the giant's people going down
r.carve(28, 29, 32, 31).door_side("R", 29, 31, "1")
r.carve(2, 2, 27, 5).carve(2, 6, 5, 9)                  # upper passage and the hole between both
r.carve(28, 3, 31, 5)                                   # the upper passage goes on to the top of the chimney
r.carve(30, 6, 31, 26).carve(32, 24, 32, 26).door_side("R", 24, 26, "3")   # the chimney; at its foot, the high step from B1 (SETAS on the B1 side)
r.fill(30, 3, 31, 26, "v")                              # chimney vines, from its foot up to the passage ceiling
r.fill(3, 2, 4, 31, "v")                                # vine wall from the hall floor up to the ceiling
r.carve(22, 0, 25, 1).door_side("T", 22, 25, "2")
r.fill(22, 1, 25, 1, "t")                               # the underside of G7's root plug, at the top of the shaft
r.fill(23, 2, 24, 5, "v")                               # vines up the shaft to the plug (and to G7 once it is gone)
r.put(19, 5, "f").put(20, 5, "f")                       # the plug's source: a knot in the passage floor, under door 2
r.fill(9, 23, 13, 23).fill(16, 21, 20, 21).fill(22, 19, 27, 19)   # ledges off the vines to the fragment
r.put(25, 18, "K")
r.put(16, 27, "o")                                      # a moth in the low hall, away from the vine wall
r.save({"1": "B1.1", "2": "G7.5", "3": "B1.3"}, rastros=[dict(id="3", x=14, row=31)], gives=["FRAGMENTO"], mapxy=(4, 2),
       note="Tras la puerta antigua: el mural, el fragmento 3 en las repisas y, arriba, la fuente del tapón de raíz que "
            "cierra el suelo de G7. Purificarla retrae el tapón: atajo al campamento por las lianas. El paso alto de "
            "B1 entra al pie de una chimenea de lianas que sube al pasillo alto.")

# ---------------------------------------------------------------- B2: the clearing of dead mushrooms (hub)
r = Room("B2", "Claro de setas muertas", 52, 26)
r.carve(1, 10, 50, 22)
r.carve(25, 0, 28, 9).door_side("T", 25, 28, "3").fill(26, 0, 27, 12, "v")   # vines hang from the canopy hole, ending well over ledge 1
r.door_side("L", 20, 22, "1")
r.fill(44, 10, 50, 17).fill(47, 18, 48, 22, "k").door_side("R", 20, 22, "2")   # cracked roots: a punch
r.fill(23, 18, 29, 18)                                  # ledge 1, 5 m up
r.put(30, 22, "m").put(31, 22, "m")                     # floor mushroom -> ledge 1
r.put(24, 17, "m").put(25, 17, "m")                     # ledge-1 mushroom -> the hanging vines -> B7
r.fill(17, 21, 20, 22)                                  # a 2 m stump: the safe spot over the beetle
r.fill(1, 10, 6, 13).fill(36, 10, 43, 11)
r.put(34, 22, "q")                                      # the beetle, patrolling between the stump and the cracked roots
r.save({"1": "B1.2", "2": "B3.1", "3": "B7.1"}, mapxy=(8, 3),
       note="Cruce y el escarabajo (el tocón es el sitio seguro). Con SETAS: seta del suelo -> repisa -> seta de la "
            "repisa -> las lianas del hueco de las copas -> B7. A la derecha, raíces agrietadas (golpe).")

# ---------------------------------------------------------------- B3: the root vault (glyph door up to B8)
r = Room("B3", "Bóveda de raíces", 44, 22)
r.carve(1, 4, 42, 18)
r.door_side("L", 16, 18, "1")
r.fill(1, 4, 42, 6).fill(10, 7, 12, 11).fill(24, 7, 26, 10)   # ceiling and hanging root arches
r.fill(1, 7, 3, 15).fill(4, 15, 7, 15)                  # the vault's left wall over the entrance, a ledge off it
r.carve(1, 12, 2, 14).fill(3, 12, 3, 14, "F").put(1, 14, "K")   # reinforced root in that wall: a niche (EMBESTIDA)
r.fill(12, 17, 13, 18)                                  # a 2 m root step up to the ledge
r.carve(15, 19, 18, 19, "X")                            # thorn pit, 4 wide: a clean jump
r.carve(21, 19, 28, 19, "X").fill(21, 20, 28, 20)       # a wider thorn bed...
r.fill(23, 17, 26, 17)                                  # ...crossed by two short hops on a low root bridge
r.fill(31, 17, 34, 18)                                  # 2 m step: drop on the second beetle from it
r.fill(29, 4, 42, 8)
r.carve(33, 2, 42, 7)                                   # the high ledge over the vault, at the top of the vines
r.put(35, 7, "K")                                       # veta Manos de musgo
r.fill(31, 5, 32, 7, "L")                               # glyph door in its wall...
r.carve(29, 0, 30, 7).door_side("T", 29, 30, "3").fill(29, 1, 30, 7, "v")   # ...to a shaft up to the shrine (B8)
r.carve(38, 19, 41, 21).door_side("B", 38, 41, "2").fill(39, 2, 40, 21, "v")   # hole down to the hollow tree; vines up to the high ledge
r.fill(38, 19, 41, 19, "p")                             # pisoton.md 3.8: dry-root floor plugs the hole (PISOTON from B8)
r.put(8, 18, "q").put(36, 18, "q")                     # two beetles, one at a time
r.save({"1": "B2.2", "2": "B4.1", "3": "B8.2"}, mapxy=(9, 3),
       gifts={(35, 7): ["VETA:manos_de_musgo"], (1, 14): ["VETA:alud"]},   # niche behind the reinforced root (EMBESTIDA)
       note="Escarabajos con terreno; espinas que se saltan. Las lianas del agujero suben a una repisa alta (veta Manos "
            "de musgo) con la puerta de glifos al santuario. Raíz reforzada en la pared izquierda: nicho (EMBESTIDA; "
            "la veta D9 está por decidir).")

# ---------------------------------------------------------------- B8: the forest shrine (memory 2)
# Map (tools/design/mapa_layout.py): the loop B2 -> B3 -> B8 -> B7 -> B2 closes. The shrine itself (rows 0-15) is as it
# was; 11 rows of rock under it hold the way up from B3: a vine shaft at cols 4-7 (right over B3's shaft), a root tunnel
# east under the shrine floor, and the old hole up into the shrine at cols 30-33.
r = Room("B8", "Santuario del bosque", 40, 27)
r.carve(1, 3, 38, 11)
r.fill(1, 3, 6, 5).fill(30, 3, 38, 5).fill(14, 3, 24, 3)
r.fill(1, 9, 4, 9).door_side("L", 6, 8, "1")           # the canopy door, on a sill out of reach: B7 only from its side
r.carve(30, 12, 33, 17).carve(4, 18, 33, 21)            # the hole in the shrine floor, down to the root tunnel (4 m tall)
r.fill(31, 6, 32, 21, "v")                              # vines from the shrine ceiling down to the tunnel floor
r.carve(4, 22, 7, 26).door_side("B", 4, 7, "2").fill(5, 18, 6, 26, "v")   # the west end of the tunnel: the shaft down to B3's glyph door
r.put(24, 11, "K").put(12, 11, "S")
r.save({"1": "B7.2", "2": "B3.3"}, gives=["MEMORIA_2", "PISOTON"], light=True, mapxy=(9, 2),
       note="Calma. Segundo recuerdo y descanso. Se llega desde la puerta de glifos de B3: un pozo de lianas, un túnel "
            "de raíces bajo el santuario y el agujero del suelo; la puerta de las copas (B7) queda en alto: solo se "
            "usa viniendo de B7 con SETAS.")

# ---------------------------------------------------------------- B4: the hollow tree (rest, dormant roots)
# Map (tools/design/mapa_layout.py): 9 more rows of rock under the trunk floor, with the root shaft to B9 running
# through them, put B9 and B10 below B6 (B6 and B10 overlapped on the map).
r = Room("B4", "Árbol hueco", 34, 43)
r.carve(3, 2, 28, 30)
r.carve(14, 0, 17, 1).door_side("T", 14, 17, "1").fill(15, 0, 16, 7, "v")
r.fill(12, 8, 24, 8)                                    # P1: where you land from B3
r.fill(4, 15, 10, 15).fill(17, 20, 23, 20)              # P2, P3 down the trunk
r.fill(26, 2, 27, 30, "v")                              # vines up the inner wall to the ceiling, back to P1
r.carve(29, 28, 33, 30).fill(29, 28, 30, 30, "c").door_side("R", 28, 30, "2")   # crust over the nest's tunnel
r.carve(14, 31, 17, 42).fill(14, 31, 17, 32, "r").door_side("B", 14, 17, "3")   # dormant roots in the floor (CORAZON), over the shaft to B9
r.fill(15, 9, 16, 30, "v").fill(15, 33, 16, 42, "v")  # vines over the roots and down the shaft: the climb back up from B9
r.put(11, 30, "K")                                     # the heart stone (PIEDRA_CORAZON)
r.carve(1, 28, 2, 30).door_side("L", 28, 30, "4")      # rest room B13 (decision 2026-12-03: rest altars in their own rooms)
r.put(22, 30, "g")                                      # the lurking root, 15 m from the rest door, clear of the vines
r.save({"1": "B3.2", "2": "B5.1", "3": "B9.1", "4": "B13.1"}, gives=["PIEDRA_CORAZON"], light=True, mapxy=(9, 7),
       pickups=[dict(key="SEMILLA", x=4, row=30)],     # the seed the friend asks for (campamento-y-peticiones.md 4.2), by the rest door
       rest_room="B13",
       note="Dentro del tronco. Una piedra de corazón en el altar del suelo; a la izquierda, la puerta de la sala de descanso (B13). "
            "La costra da al nido; las raíces grises del suelo duermen: se levantan al curar el corazón (CORAZON) y abren la bajada a B9.")

# ---------------------------------------------------------------- B13: rest room beside the hollow tree
# Decision 2026-12-03 (developer, like Hollow Knight benches): a rest altar sits in a room of its own, no enemies, no
# hazards. One door, on the floor of B4's trunk.
r = Room("B13", "Refugio del tronco", 16, 11)
r.carve(1, 2, 14, 9)
r.fill(1, 2, 5, 2).fill(1, 3, 2, 3).fill(1, 4, 1, 4).fill(10, 2, 14, 2).fill(13, 3, 14, 3).fill(14, 4, 14, 4)   # the trunk's dome
r.door_side("R", 7, 9, "1").door_side("L", 7, 9, "2")   # world C: west into La Sima (S6)
r.put(5, 9, "S")
r.save({"1": "B4.4", "2": "S6.2"}, rastros=[dict(id="4", x=9, row=9)], light=True, mapxy=(8, 8), scene="descanso",
       note="Descanso. Dentro del tronco hueco: una cúpula de madera, hilos de agua de un manantial bajando por "
            "dentro y setas que brillan alrededor del altar (escena 'descanso' de Biomes/bosque.json). Sin enemigos ni espinas.")

# ---------------------------------------------------------------- B5: the corrupted nest
r = Room("B5", "Nido corrompido", 48, 18)
r.carve(1, 3, 46, 15)
r.door_side("L", 13, 15, "1").door_side("R", 13, 15, "2")
r.fill(1, 3, 46, 5)
r.fill(1, 11, 9, 11)                                    # a shelf over the entrance...
r.carve(1, 6, 5, 10).fill(6, 6, 7, 10, "D").put(2, 10, "K")   # ...and old roots from the ceiling sealing a niche (CARGA)
r.put(14, 15, "m").put(15, 15, "m")                     # a grey mushroom: with SETAS, up to the shelf
r.carve(10, 16, 13, 16, "X").fill(10, 17, 13, 17)        # thorn pit
r.fill(20, 6, 21, 15, "c")                              # crust column, floor to ceiling: purify it before the swarm wakes
r.fill(25, 14, 27, 15).fill(28, 12, 31, 15).fill(32, 14, 33, 15)             # the nest mound, 2 m at a time
r.put(29, 9, "j").put(31, 11, "K")                      # the swarm sleeps on the mound; veta Peso de piedra at its top
r.fill(35, 6, 46, 10).fill(40, 11, 41, 15, "k")          # low tunnel, a cracked wall at its end
r.save({"1": "B4.2", "2": "B6.1"}, gives=["VETA:peso_de_piedra"], mapxy=(10, 8), decor=[dict(kind="nido", x=29, row=11)],
       gifts={(31, 11): ["VETA:peso_de_piedra"], (2, 10): ["VETA:nudo_de_raiz"]},   # niche behind the deep roots (CARGA)
       note="El enjambre duerme en el montículo y despierta pasada la columna de costra. Con CORAZON el nido se apaga y "
            "florece y el enjambre no vuelve. Raíces profundas en el techo de la izquierda: nicho (CARGA; veta D9 por "
            "decidir; se sube con la seta).")

# ---------------------------------------------------------------- B6: the heart of the forest (three feeders)
r = Room("B6", "Corazón del bosque", 48, 24)
r.carve(1, 2, 46, 19)
r.fill(1, 2, 10, 6).fill(1, 10, 10, 10).door_side("L", 7, 9, "1")   # entry ledge, 10 m over the floor
r.fill(27, 15, 31, 19, "N")                             # the mycelium heart, wrapped by the three feeders' roots
r.fill(11, 2, 12, 19, "v")                              # the way back up: vines from the floor past the entry ledge
r.put(20, 19, "a").put(21, 19, "a")                     # A1, on the floor: seen on landing
r.fill(14, 15, 19, 15).put(16, 14, "a").put(17, 14, "a")   # A2, on the ledge off the left vines
r.fill(42, 15, 46, 15).fill(42, 15, 43, 15, "p")       # A3, in a hollow under dry root (pisoton.md 3.8)...
r.fill(42, 19, 46, 19).put(44, 18, "a").put(45, 18, "a")   # ...on a raised floor...
r.fill(39, 17, 41, 19).fill(37, 18, 38, 19)             # ...side exit over a sill (the p blocks the way in), steps up to the p
# (1.0.x patch: the sill was 1 m wide under the p's edge, a 0.1 m perch once EdgeSlip came in; 3 m now, a stair step)
r.put(45, 14, "m").put(46, 14, "m")                     # ...-> the high ledge...
r.fill(36, 10, 43, 10).put(37, 9, "m").put(38, 9, "m")  # ...-> under the node (with LANZAR, up into its niche)
r.fill(22, 2, 35, 5).fill(40, 2, 46, 5)                 # the ceiling around the node
r.fill(36, 5, 39, 5, "n").carve(32, 2, 35, 4).put(33, 4, "K")   # high node (LANZAR) plugging a niche carved in the ceiling
r.carve(32, 0, 35, 1).fill(34, 0, 35, 4, "v").door_side("T", 32, 35, "2")   # world C: the niche goes on up, a chain to the Hornos (F1)
# (2 wide: centred on a 1-wide vine at col 35 the body overlapped the rock at col 36 and could not climb out)
r.put(35, 19, "g")                                      # the lurking root between the heart and A3
r.save({"1": "B5.2", "2": "F1.1"}, gives=["CORAZON", "VETA:savia"], light=True, mapxy=(11, 8), decor=[dict(kind="flores", x=29, row=19)],
       gifts={(33, 4): ["FRAGMENTO"]},
       note="Tres raíces alimentadoras (en cualquier orden) sueltan el corazón; curarlo da CORAZON y la veta Savia. "
            "Las lianas de la izquierda suben de vuelta. Arriba a la derecha, el nodo alto (LANZAR, por la cadena de "
            "setas) guarda el fragmento 7.")

# ---------------------------------------------------------------- B9: the deep roots (exam of the three enemies)
r = Room("B9", "Raíces profundas", 50, 26)
r.carve(1, 3, 48, 23)
r.carve(14, 0, 17, 2).door_side("T", 14, 17, "1").fill(15, 0, 16, 20, "v")
r.fill(26, 3, 48, 15).door_side("R", 21, 23, "2")       # the corridor to the doe, 8 m tall
r.fill(31, 22, 33, 23).fill(39, 22, 41, 23)             # two awakened roots, 2 m: jump on them, drop on a beetle
r.fill(1, 3, 10, 8).fill(19, 3, 25, 6)
r.fill(6, 19, 11, 19).fill(20, 22, 22, 23)
r.carve(3, 24, 8, 24, "w").carve(4, 25, 7, 25).door_side("B", 4, 7, "3")   # murky pool down to the lakes (AGUA)
r.put(11, 23, "g").put(36, 23, "q").put(44, 23, "q").put(45, 18, "j")   # one by one, then beetle + swarm together
r.save({"1": "B4.3", "2": "B10.1", "3": "M5.1"}, light=True, mapxy=(9, 9),
       note="Examen antes de la jefa: raíz acechante, escarabajo y, al final, escarabajo y enjambre juntos. Encendida "
            "por el corazón. La poza de agua turbia baja a la Chimenea de Aguas muertas (M5) con AGUA.")

# ---------------------------------------------------------------- B10: the forest guardian (boss)
r = Room("B10", "Guardiana del bosque", 60, 24)
r.carve(1, 4, 58, 21)
r.door_side("L", 19, 21, "1")
r.fill(1, 4, 58, 5).fill(1, 6, 8, 8).fill(51, 6, 58, 8)
r.fill(6, 18, 12, 18).fill(46, 18, 52, 18)              # side ledges, 4 m up (BD6)...
r.fill(15, 20, 16, 21).fill(42, 20, 43, 21)             # ...each with a 2 m root beside it: no mushrooms needed
r.fill(55, 14, 58, 21).carve(57, 11, 58, 13).door_side("R", 11, 13, "2")   # the high exit, 9 m up the right wall
r.put(50, 17, "m").put(51, 17, "m")                     # the mushroom on the right ledge: the only way to the exit
# roadmap 0ad: no stumps in the middle any more; the arena floor is flat between the two root steps (her charge is
# dodged with the dash through her body, or by bouncing over it on the arena mushrooms from phase 2)
r.put(30, 21, "B").put(40, 21, "K")                    # the altar comes down on defeat: SETAS and Zancada
r.save({"1": "B9.2", "2": "B11.1"}, gives=["SETAS", "VETA:zancada"], boss=True, mapxy=(10, 9),
       note="Jefa. Suelo llano; repisas a 4 m con una raíz de 2 m al lado. Al vencerla baja el altar (SETAS, veta Zancada); la "
            "seta de la repisa derecha despierta y es la única forma de llegar a la salida alta (B11).")

# ---------------------------------------------------------------- B11: the mushroom chasm (exam of SETAS, exit)
r = Room("B11", "Sima de las setas", 54, 30)
r.carve(1, 2, 52, 27)
r.fill(1, 6, 8, 7).door_side("L", 3, 5, "1")            # entry ledge from the doe's high exit
r.fill(9, 2, 10, 27, "v")                               # vines from the chasm floor back up to the entry
r.fill(12, 12, 16, 13).put(14, 11, "m").put(15, 11, "m")   # 1: a straight bounce...
r.fill(17, 7, 22, 7)                                    # ...to a ledge 5 m higher
r.fill(25, 15, 28, 16).put(27, 14, "m").put(28, 14, "m")   # 2: a bounce across a gap...
r.fill(33, 11, 37, 12)                                  # ...steering in the air to the far island
r.put(36, 10, "m").put(37, 10, "m")                     # 3: two in a row, over a root spire, the second on a lower island
r.fill(38, 7, 39, 12)                                   # the spire: a plain jump hits it, the bounce clears it
r.fill(41, 17, 44, 18).put(43, 16, "m").put(44, 16, "m")
r.fill(46, 13, 52, 27).door_side("R", 10, 12, "2")      # the far side: the tunnel down to the lakes
r.put(25, 9, "o").put(40, 8, "o").put(49, 10, "j")      # moths over the arcs; a swarm at the tunnel mouth
r.save({"1": "B10.2", "2": "L11.1"}, light=True, mapxy=(12, 9),
       note="Tres rebotes de dificultad creciente sobre la sima; quien cae vuelve por las lianas (sin espinas). Al otro "
            "lado, el túnel baja a los Lagos (el descanso L11, luego L1).")

# ---------------------------------------------------------------- B7: the canopy (the SETAS ring)
r = Room("B7", "Copas", 54, 22)
r.carve(1, 2, 52, 18)
r.carve(2, 19, 5, 21).door_side("B", 2, 5, "1").fill(3, 5, 4, 21, "v")
r.fill(7, 13, 14, 13)                                   # crown 1
r.fill(19, 11, 24, 11).put(22, 10, "m").put(23, 10, "m")   # crown 2: only its mushroom reaches crown 3
r.fill(28, 8, 33, 8)                                    # crown 3
r.fill(38, 10, 44, 10).put(39, 9, "m").put(40, 9, "m")  # crown 4: a mushroom up to the high crown...
r.fill(42, 5, 45, 5).put(43, 4, "K")                    # ...with fragment 4
r.fill(46, 8, 52, 8).fill(48, 2, 52, 3).door_side("R", 5, 7, "2")  # x 46-47 open to the ceiling: the high crown drops into the door passage
r.fill(1, 2, 20, 4)
r.put(36, 3, "j")                                       # a swarm between crowns 3 and 4
r.save({"1": "B2.3", "2": "B8.1"}, gives=["FRAGMENTO", "PIEDRA_CORAZON"], mapxy=(8, 2),
       note="De copa en copa con SETAS; el fragmento 4 en la copa alta. Caer solo cuesta volver a trepar.")


# ---------------------------------------------------------------- whole-zone checks
ENTRY = ("B1", "9")


def walk(keys, start=ENTRY):
    """Rooms entered and specials touched from the arrival, crossing doors, with a fixed set of keys.
    Returns (rooms, doors reached as {(room, door)}, specials {room: set of chars}, feeders {room: groups reached})."""
    seen, doors, specials, q = {start}, set(), {}, [start]
    while q:
        rid, d = q.pop()
        res = analyse(rid, keys)
        if d not in res:
            continue
        touched, sp = res[d]
        specials.setdefault(rid, set()).update(sp)
        for t in touched:
            doors.add((rid, t))
            ex = next((e for e in ROOMS[rid]["exits"] if e["door"] == t), None)
            if ex and ex["to"] in ROOMS and (ex["to"], ex["toDoor"]) not in seen:
                seen.add((ex["to"], ex["toDoor"]))
                q.append((ex["to"], ex["toDoor"]))
    return {r for r, _ in seen}, doors, specials


def feeders_reached(rid, keys, door):
    """How many feeder groups 'a' of a room the body reaches from a door, and how many there are."""
    g = ROOMS[rid]["grid"]
    res = set()
    analyse(rid, keys, "", "", res)
    groups = [cells for _, cells in _groups(g, "a")]
    hit = [cells for cells in groups if any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (cx, cy) in cells
                                             for (x, y) in res)]
    return len(hit), len(groups)


def zone_checks():
    """The spec's key checks (bosque-hundido-m3.md, "Comprobaciones"): what each key set reaches, and what it must not."""
    found, lines = [], []

    def expect(cond, rid, text):
        if not cond:
            found.append((rid, "llaves-de-zona", text))

    rooms_pre, _, _ = walk(PRE)
    lines.append(f"  [{','.join(sorted(PRE))}] salas: {sorted(rooms_pre)}")
    expect("B8" in rooms_pre, "B8", "el santuario (PISOTON) no se alcanza con PURIFICAR, LIANAS y LEER")
    expect("B4" not in rooms_pre, "B3", "B4 se alcanza sin PISOTON (el suelo de raíz seca de B3 no cierra)")
    rooms0, doors0, sp0 = walk(BASE)
    lines.append(f"  [{','.join(sorted(BASE))}] salas: {sorted(rooms0)}")
    for rid in ("B2", "B3", "B4", "B5", "B6", "B8", "B12"):
        expect(rid in rooms0, rid, f"{rid} no se alcanza con PURIFICAR, LIANAS, LEER y PISOTON")
    for rid in ("B9", "B10", "B11", "B7"):
        expect(rid not in rooms0, rid, f"{rid} se alcanza sin CORAZON/SETAS")
    n, total = feeders_reached("B6", BASE, "1")
    lines.append(f"  B6: alimentadores alcanzables {n}/{total}; corazón {'N' in sp0.get('B6', set())}")
    expect(total == 3 and n == 3, "B6", f"alimentadores alcanzables {n}/{total} (deben ser 3/3)")
    expect("N" in sp0.get("B6", set()), "B6", "el corazón no se alcanza")
    expect("f" in sp0.get("B12", set()), "B12", "la fuente del tapón no se alcanza")
    expect(("B12", "2") not in doors0, "B12", "la puerta 2 (G7) se alcanza con el tapón cerrado")
    expect(("B1", "3") not in doors0 or ("B12", "3") in doors0, "B1", "el paso alto de B1 se alcanza sin SETAS")

    plug = BASE | {"TAPON:B12"}
    _, doors_p, _ = walk(plug)
    expect(("B12", "2") in doors_p, "B12", "con el tapón abierto la puerta 2 (G7) no se alcanza")

    rooms1, doors1, sp1 = walk(HEART)
    lines.append(f"  [+CORAZON] salas: {sorted(rooms1)}")
    expect("B10" in rooms1, "B10", "la jefa no se alcanza con CORAZON")
    expect(("B10", "2") not in doors1, "B10", "la salida alta de B10 se alcanza sin SETAS")
    expect("B7" not in rooms1 and "B11" not in rooms1, "B7", "B7 o B11 se alcanzan sin SETAS")
    expect("K" in sp1.get("B10", set()), "B10", "el altar de la jefa no se alcanza")

    rooms2, doors2, sp2 = walk(SETAS)
    lines.append(f"  [+SETAS] salas: {sorted(rooms2)}")
    for rid in ("B7", "B11"):
        expect(rid in rooms2, rid, f"{rid} no se alcanza con SETAS")
    expect(("B11", "2") in doors2, "B11", "la salida a L1 no se alcanza con SETAS")
    expect(("B1", "3") in doors2, "B1", "el paso alto de B1 no se alcanza con SETAS")
    expect("K" in sp2.get("B7", set()), "B7", "el fragmento 4 no se alcanza con SETAS")
    expect("K" in sp2.get("B12", set()), "B12", "el fragmento 3 no se alcanza")
    # The way back from the doe to the rest of B4 and up to La Grieta, with what the player has then.
    back, doors_b, _ = walk(SETAS, ("B10", "1"))
    expect(("B1", "9") in doors_b, "B10", "desde la jefa no se vuelve a G12")
    rooms3, doors3, sp3 = walk(LATER)
    expect("K" in sp3.get("B6", set()) and "K" in sp3.get("B3", set()) and "K" in sp3.get("B5", set()), "B6",
           "algún nicho (B3, B5, B6) no se alcanza con todos los poderes")
    return found, lines


def main():
    # Per-room reach (the report) along the main path, then the promises with later powers.
    plan = [
        ("B1", PRE), ("B12", PRE), ("B12", PRE, "f"), ("B12", PRE | {"TAPON:B12"}),
        ("B2", PRE), ("B3", PRE), ("B3", PRE, "", "X"), ("B8", PRE), ("B3", BASE), ("B4", BASE), ("B13", BASE),
        ("B5", BASE), ("B5", BASE, "", "X"), ("B6", BASE), ("B6", BASE, "N"),
        ("B5", HEART), ("B4", HEART), ("B9", HEART), ("B10", HEART),
        ("B10", SETAS), ("B11", SETAS), ("B9", SETAS), ("B4", SETAS), ("B3", SETAS), ("B2", SETAS), ("B1", SETAS),
        ("B7", SETAS), ("B8", SETAS), ("B12", SETAS),
        ("B3", LATER), ("B5", LATER), ("B6", LATER), ("B9", LATER),
    ]
    extra, lines = zone_checks()
    print("Llaves de zona (desde la caída de G12)")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "B", "Bosque Hundido", "Assets/Nucleo/Data/Zones/bosque.json", extra) else 0)


def dump():
    """Prints every room's grid (for eyeballing while painting)."""
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
