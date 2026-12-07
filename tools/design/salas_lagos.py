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
from salas_forma import sketch  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

def mirror(r):
    """Flips a room left-right (the spec's sketches of L3 and L4 face the other way from where the doors put them)."""
    swap = {"<": ">", ">": "<"}
    r.g = [[swap.get(ch, ch) for ch in row[::-1]] for row in r.g]
    return r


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
r.save({"1": "L11.2", "2": "L2.1"}, light=True, mapxy=(14, 9),
       note="Llegada a los Lagos. Escalones de 2 m bajan del túnel a la orilla; una cala de agua honda de 8 m no se "
            "salta: quien cae se hunde y vuelve a la orilla sin daño (LD1). Una seta lanza al arco de roca sobre la cala "
            "y otra devuelve a él desde la otra orilla. El cangrejo de cristal vigila la orilla lejana. ")

# ---------------------------------------------------------------- L11: rest room on the tunnel from B11 (salas-repetitivas.md G)
# Not a copy of L12 any more: the Remanso is a low cave over a backwater pool. The altar on the dry bank by the tunnel;
# beyond it the pool, a step lower, with one stone in the middle (two short hops; a fall in only sends the giant back
# to the bank, LD1: the first sight of the zone's water rule, harmless). The light comes off the water onto the roof.
r = Room("L11", "Remanso", 18, 13)
sketch(r, [
    "##################",   # 0
    "##################",
    "#######....#######",   # 2  a crack in the vault
    "####..........####",
    "##..............##",
    "#................#",   # 5
    "1................2",   # 6  doors: the tunnel from B11 (left), on to L1 (right)
    "1................2",
    "1...S............2",   # 8  the altar on the near bank
    "#######......#####",   # 9  the pool, a step under the banks
    "#######~~##~~#####",   # 10 one stone in the middle
    "#######~~##~~#####",
    "##################",
])
r.save({"1": "B11.2", "2": "L1.1"}, light=True, mapxy=(13, 9),
       note="Descanso a la entrada de los Lagos, en el túnel que baja de la sima de las setas: una cueva baja sobre una "
            "poza quieta, un escalón por debajo de la orilla, con una piedra en medio (dos saltos cortos; caer al agua "
            "solo devuelve a la orilla). La luz del agua tiembla en el techo. Sin enemigos (decisión 2026-12-03: los "
            "descansos van en su propia sala).")

# ---------------------------------------------------------------- L2: the dead waterfall (mushrooms upwards, the dam)
r = Room("L2", "Cascada muerta", 30, 40)
r.carve(1, 1, 28, 37).door_side("L", 35, 37, "1")      # the dry pool at the foot of the gorge, from L1
r.put(13, 37, "m").put(14, 37, "m")                     # 1: the floor mushroom, a straight bounce...
r.fill(16, 33, 28, 33)                                  # ...to a shelf 5 m up
r.fill(26, 12, 27, 32, "v")                             # 2: 6 m of vines up the wall, capped by the river bed
r.fill(12, 21, 25, 21)                                  # the wide ledge beside the vines (the crab)
r.put(19, 20, "z")
r.put(12, 20, "m").put(13, 20, "m")                     # 3: a mushroom at its edge, across the gorge...
r.fill(1, 16, 8, 16)                                    # ...to the far ledge 5 m higher
r.put(7, 15, "m").put(8, 15, "m")                       # 4: a mushroom up through the gap to the river bed
r.fill(9, 11, 28, 11)                                   # the river bed (row 11), open over the last mushroom
r.fill(1, 1, 28, 6).fill(1, 7, 6, 11)                   # the bed is a low channel under the gorge roof
r.fill(20, 7, 21, 10, "c")                              # the dam of crust: purified, the river runs and falls again
r.door_side("R", 8, 10, "2")                            # the bed goes on to L3, high
r.save({"1": "L1.2", "2": "L3.1"}, light=True, mapxy=(15, 8),
       note="Garganta de la cascada seca. Seta del suelo, lianas, seta al otro lado y seta al cauce: subir en zigzag. "
            "Arriba, la presa de costra embalsa el río; purificarla devuelve la cascada (cae por el hueco de la última "
            "seta, sin colisión) y abre el cauce a L3. Quien cae vuelve a una repisa o a la poza seca, sin espinas ni "
            "agua (LD9).")

# ---------------------------------------------------------------- L3: the turquoise lake (over it now, under it later)
r = Room("L3", "Lago turquesa", 72, 36)
r.carve(1, 1, 70, 20)
r.carve(1, 21, 70, 33, "~")                             # the lake: surface row 21, the bottom always in sight
r.fill(58, 1, 61, 2).fill(60, 3, 61, 19, "v")           # vines from the river bed down the wall to the shore
r.carve(58, 0, 61, 2).fill(58, 1, 61, 2, "n").door_side("T", 58, 61, "7")   # world C: a high node over the vines, up to the Hornos (F8)
r.fill(62, 6, 70, 6).door_side("R", 3, 5, "1")          # the ledge at the mouth of the river bed (from L2)
r.fill(56, 20, 70, 34)                                  # the right shore
r.put(56, 19, "m").put(57, 19, "m")                     # shore mushroom up to the first (high) island
# islands: high ones reached by a mushroom from the low ones on either side; slabs over the water, the lake open below
r.fill(47, 15, 52, 26)                                  # I1 high (out of a jump from the vines)
r.fill(40, 20, 44, 26).put(41, 19, "m").put(42, 19, "m")   # I2 low: its mushroom reaches both high islands
r.fill(31, 15, 36, 26)                                  # I3 high
r.put(33, 14, "m").put(34, 14, "m").fill(27, 10, 30, 10).put(28, 9, "K")   # optional: up to a high glass ledge (Onda ancha)
r.fill(21, 20, 27, 26).put(26, 19, "m").put(27, 19, "m").put(21, 19, "m").put(22, 19, "m")   # I4 low
r.put(38, 13, "u").put(29, 16, "u")                     # light jellyfish over the gaps I2-I3 and I3-I4
r.fill(1, 15, 17, 20)                                   # the left shore, a shelf over the water
r.put(4, 14, "m").put(5, 14, "m").fill(8, 10, 12, 10).put(11, 9, "m").put(12, 9, "m")   # two mushrooms up the wall...
r.fill(1, 6, 7, 6).door_side("L", 3, 5, "2")            # ...to the high door: L4
# under the water, seen from above from the start: the canal to G10, the tunnel to the Manantial, the glyph door to L10
# and the way down to L5
r.door_side("L", 26, 28, "3")                           # (moved under the west shore after the flip)
r.carve(1, 30, 8, 32, "{").door_side("L", 30, 32, "6")  # the Manantial's gentle current comes out here
r.carve(6, 34, 9, 34, "L").door_side("B", 6, 9, "4")     # far east after the flip: L10 hangs beside L5, not under it
r.carve(50, 34, 53, 34, "~").door_side("B", 50, 53, "5")
mirror(r)
r.carve(1, 26, 15, 28, "~")                             # an old canal mouth under the west shore, silted up (world C: G10 drains to Aguas muertas)
r.door_side("R", 26, 28, "#")
r.save({"1": "L2.2", "2": "L4.1", "4": "L10.1", "5": "L5.1", "6": "L4.2", "7": "F8.2"}, rastros=[dict(id="5", x=61, row=14)], gives=["VETA:onda_ancha"],
       light=True, mapxy=(16, 8),
       note="El centro de los Lagos. Primera visita: por encima, de islote en islote; a cada islote alto se sube con una "
            "seta desde uno bajo, en los dos sentidos. Dos medusas de luz sobre los huecos. Desde arriba se ve todo el "
            "fondo: el canal a G10, la puerta de glifos a L10, la bajada a L5 y la boca del túnel del Manantial. Con "
            "AGUA se vuelve y se baja. Opcional: una seta en el islote 3 sube a la repisa de cristal con Onda ancha.")

# ---------------------------------------------------------------- L4: the Manantial (the AGUA power)
r = Room("L4", "Manantial", 40, 48)
r.carve(1, 1, 38, 19)
r.fill(31, 20, 38, 46).door_side("R", 17, 19, "1")      # the ground by the door (from L3's mushroom chain)
r.carve(6, 20, 30, 20, "w").carve(6, 21, 30, 28, "~")   # the spring basin under a mat of roots (LD3)
r.fill(18, 21, 19, 28, "^")                             # the spring's strong current, calm water either side (LD4)
r.carve(26, 29, 29, 43, "{").carve(26, 44, 38, 46, "{").door_side("R", 44, 46, "2")   # the tunnel, gentle current, to L3
r.put(31, 19, "m").put(32, 19, "m")                     # a mushroom up to the rock
r.fill(12, 15, 27, 15).put(15, 14, "N").put(16, 14, "N").put(17, 14, "N")   # the rock 5 m up, the corrupted spring
mirror(r)
r.save({"1": "L3.2", "2": "L3.6"}, gives=["AGUA"], light=True, mapxy=(18, 8),
       # the friend's canteen is filled at the spring's mouth, once it flows (campamento-y-peticiones.md 4.3)
       pickups=[dict(key="AGUA_LIMPIA", x=25, row=14, needKeys=["CANTIMPLORA", "AGUA"], verb="llenar")],
       note="El Manantial. Una seta sube al peñasco; purificar el manantial corrupto da AGUA y por la estera se ve "
            "huir una sombra larga de cristal (la Serpiente). Primer uso sin peligro: purificar la estera, bucear, la "
            "corriente fuerte de la fuente (con agua tranquila a los lados) y el túnel del fondo, con corriente suave, "
            "a L3 por debajo del lago. Sin enemigos.")

# ---------------------------------------------------------------- L5: the lake bottom (the eel; the serpent behind glass)
r = Room("L5", "Fondo del lago", 60, 26)
r.carve(1, 1, 58, 24, "~").door_side("T", 18, 21, "1")   # all under water, down from L3's bottom
r.fill(24, 1, 28, 15)                                   # the rock between the high chamber and the corridor
r.put(23, 24, "y")                                      # eel 1: a hole at the foot of the chamber's right wall
r.put(44, 1, "y")                                       # eel 2: in the corridor roof
r.put(46, 24, "z")                                      # a crab walking the bottom
r.fill(55, 1, 57, 24)                                   # world C: the glass wall is gone (the Serpent lives past L12)
r.carve(55, 21, 58, 23, "~").door_side("R", 21, 23, "4")  # 4: a low flooded tunnel to the lake window (L14, optional)
r.door_side("L", 9, 11, "3").door_side("B", 4, 7, "2")  # 3: the current down from the forest (L9); 2: down to L6
r.save({"1": "L3.5", "2": "L6.1", "3": "L13.2", "4": "L14.1"}, mapxy=(16, 11),
       note="Primera sala entera bajo el agua. Cámara alta con una anguila a ras del fondo (se pasa por encima o "
            "mientras se recoge); pasillo con otra en el techo y un cangrejo en el fondo.")

# ---------------------------------------------------------------- L14: the lake window (optional, rest; salas-repetitivas.md § 3, N4)
# An air pocket off the bottom of the lake: a low flooded tunnel from L5 comes up through a pool in the floor of a small
# dry chamber the giant people cut beside the lake. Its back wall holds a window of thick glass in a frame of dressed
# stone: through it, the lake outside. Before the Serpent (L8) is beaten she passes behind the glass now and then; after,
# the water is clean and fish swim there (RoomView.Window.cs, Gameplay/LakeWindow.cs). A rest altar at the far end, so
# it is a rest room too: no enemies, no thorns (lint descanso-con-peligro).
r = Room("L14", "La ventana del lago", 28, 17)
sketch(r, [
    "############################",   # 0
    "############################",
    "########............########",   # 2  the vault
    "#####..................#####",
    "###......................###",
    "##........................##",   # 5
    "##........................##",
    "##........................##",   # 7  the window's middle row (decor)
    "##........................##",
    "##........................##",
    "##........................##",   # 10
    "##.....................S..##",   # 11 the altar at the far end
    "##~~~~~#####################",   # 12 the pool you come up through
    "1~~~~~~~####################",   # 13 the flooded tunnel from L5
    "1~~~~~~~####################",
    "1~~~~~~~####################",   # 15
    "############################",
])
r.save({"1": "L5.4"}, light=True, mapxy=(18, 11), decor=[dict(kind="ventana", x=14, row=7, w=14, h=6)], scene="ventana",
       note="La ventana del lago (la N4 de las salas nuevas): una bolsa de aire junto al fondo del lago, con una ventana de cristal grueso "
            "en un marco de piedra labrada. Antes de vencer a la Serpiente (L8) se la ve pasar por fuera de vez en "
            "cuando; vencida, el agua está limpia y hay peces. Descanso al fondo. Sin enemigos.")

# ---------------------------------------------------------------- L6: the lake shrine (air pocket, MEMORIA_3, rest)
r = Room("L6", "Santuario del lago", 40, 27)
r.carve(4, 1, 7, 20, "~").door_side("T", 4, 7, "1")      # the well down from L5
r.carve(4, 17, 38, 25, "~")                             # water under the temple floor
r.carve(9, 5, 33, 15)                                   # the dome: an air pocket over a dry floor (row 16)
r.carve(10, 16, 12, 16, "~")                            # the pool in the floor you come up through
r.carve(30, 16, 32, 16, "~")                            # the far pool, back down to the strong current
r.put(16, 15, "S").put(23, 15, "K")                     # rest and the memory altar
r.fill(37, 17, 38, 25, "D")                             # world C: deep roots plug the way on (CARGA, from the Hornos)
r.door_side("R", 23, 25, "2")
r.save({"1": "L5.2", "2": "L7.1"}, gives=["MEMORIA_3"], light=True, mapxy=(16, 12),
       decor=[dict(kind="mural", x=20, row=10)],
       note="Un templo del pueblo del gigante bajo el lago: se entra buceando y se sale a una bolsa de aire con suelo "
            "seco. Descanso, el tercer recuerdo y un mural (el pueblo bebiendo del manantial; una serpiente de agua "
            "clara enroscada en la fuente; en el último panel, con cristales magenta por dentro). Sin enemigos. La poza "
            "del fondo baja a la corriente que sube a L7.")

# ---------------------------------------------------------------- L7: the islets (the zone's exam)
r = Room("L7", "Islotes", 64, 28)
r.carve(1, 1, 62, 17).carve(1, 18, 62, 25, "~")         # surface at row 18
r.fill(3, 19, 3, 25, "^").door_side("L", 23, 25, "1")   # the strong current up from L6; the calm column by the door is the way back (LD4)
r.fill(8, 17, 13, 21).fill(20, 17, 24, 21)              # low islets (stand at row 16), the water open under them
r.put(26, 15, "u").put(16, 13, "u")                     # jellyfish over the gaps
r.fill(27, 13, 39, 17).fill(27, 18, 27, 21).fill(39, 18, 39, 21)   # the big island; the cave under it is open low on both sides
r.put(23, 16, "m").put(24, 16, "m")                     # the only dry mushroom: up to the big island
r.put(33, 12, "z")                                      # crab on the big island (6 m of floor)
r.put(28, 21, "y").put(35, 25, "K")                     # in the cave: an eel guarding Piel de roca
r.fill(43, 17, 47, 21).put(46, 14, "u").put(44, 16, "z")   # the last islet: crab and jellyfish together
r.fill(54, 13, 62, 26).door_side("R", 10, 12, "2")      # the right wall; its ledge 5 m above the water
r.put(52, 25, "m")                                      # the submerged mushroom at the foot of the wall (LD5)
r.put(45, 25, "y")                                      # an eel low by the wall, off the launch column
r.save({"1": "L6.2", "2": "L12.1"}, gives=["VETA:piel_de_roca"], mapxy=(17, 12),
       accept={"medusa-sobre-agua": "las medusas de los Lagos van sobre los huecos entre islotes a propósito: obstáculos del salto (diseño L3/L7, lagos-turquesa.md)"}, 
       note="El examen de la zona. Islotes bajos sobre el agua, medusas sobre los huecos; una seta lleva al islote "
            "grande (cangrejo); bajo él, una cueva sumergida con una anguila y Piel de roca. A la repisa de la pared "
            "derecha, 5 m sobre el agua, solo llega la seta sumergida de su pie (LD5). La repisa da a la antesala "
            "(L12, descanso) y a la Serpiente.")

# ---------------------------------------------------------------- L12: rest room before the serpent (salas-repetitivas.md G)
# Tall and narrow, not a copy of L11: the altar at the foot, then a long climb up a root to the high door of the arena,
# past a carved stone on a ledge halfway (the town's glyphs; the serpent coiled in the spring, as in L6's mural). The
# drop back from the arena's door is straight to the altar. No enemies (rest room).
r = Room("L12", "Antesala", 18, 26)
sketch(r, [
    "##################",   # 0
    "##################",
    "###########..#####",   # 2  a slit of light high in the vault, over the arena's door
    "##########....####",
    "#########.....####",
    "#########.....####",   # 5  the root hangs from the vault
    "###....vv........2",   # 6  door to the Serpent (rows 6-8), on its sill
    "###....vv........2",
    "###....vv........2",
    "###....vv#########",   # 9  the sill
    "###....vv#########",
    "###....vv#########",
    "###....vv.....####",   # 12
    "###....vv.....####",
    "###....vv.....####",
    "######.vv.....####",   # 15 the ledge of the carved stone
    "###....vv.....####",
    "###....vv.....####",
    "##.....vv......###",
    "#......vv.......##",
    "#......vv.......##",   # 20
    "1......vv........#",   # 21 door from L7 (rows 21-23)
    "1......vv........#",
    "1..........S.....#",   # 23 the altar at the foot
    "##################",
    "##################",
])
r.save({"1": "L7.2", "2": "L8.1"}, light=True, mapxy=(19, 12), decor=[dict(kind="mural", x=4, row=14)],
       note="Descanso a una sala de la arena (LD8): una antesala alta y estrecha. El altar al pie; una raíz sube por la "
            "pared hasta la puerta alta de la Serpiente, junto a una repisa con una piedra tallada (la serpiente "
            "enroscada en la fuente, como en el mural de L6). Del otro lado, el ruido del agua que no para.")

# ---------------------------------------------------------------- L8: the Crystal Serpent (boss, FUERZA)
r = Room("L8", "Serpiente de cristal", 56, 30)
r.carve(1, 4, 54, 27)
r.carve(1, 20, 54, 27, "~")                             # a drowned arena: the serpent swims, the giant on the ledges
r.fill(1, 19, 10, 19).fill(46, 19, 54, 19)              # the two banks (the doors' floors)
# roadmap 0w (2026-12-07): no mushrooms in the water (the water is the serpent's); a staircase of islets at jump
# distance (2-3 m gaps, 2 m steps): bank (1 m over the water) -> 3 m -> 5 m -> the 7 m crown in the middle and down the
# other side, so the golem always has somewhere to go above the water. A golem in the lake swims to a bank (1 m, one
# jump out) and climbs back. Between the islets the open water where she surfaces.
# roadmap 0af, second pass (2026-12-07): the first ways out (a step at the foot of each bank and a step + rock beside each
# first islet) sat under the islets: pressed against the bank step the golem's body (1.3 x 2.3 m) was under the first
# islet (2 m of air over the water) and hit it jumping out; the islet step was under the second islet (4 m over it, a
# jump from it needs 4.6). Now every exit stands in open sky (tests/L8ExitTests walks the real body up each one):
#   bank exit: a 1-cell step at the surface at the bank's foot; the first islet moved 1 m inward, so 2 m of open water
#     lie beside the step (the golem pressed against it has nothing over it) and the bank -> islet hop is 3 m;
#   islet exit: beside each first islet on the lake side, a 1-m rock (1 cell) and a 1-cell step at the surface; the
#     second islet moved 2 m inward (1 m from the crown) so nothing hangs over either: water -> step -> rock -> islet.
# Each side of the lake is an exit within 8 m (the islet's step blocks the surface between the two halves).
r.fill(14, 17, 17, 17).fill(39, 17, 42, 17)             # first step, 3 m over the water
r.fill(21, 15, 24, 15).fill(32, 15, 35, 15)             # second step, 5 m
r.fill(26, 13, 30, 13)                                  # the crown, 7 m: the middle of the fight
r.put(11, 20, "#").put(45, 20, "#")                     # the bank steps, at the surface
r.put(18, 19, "#").put(19, 20, "#")                     # left islet: rock (1 m) and its step (surface)
r.put(38, 19, "#").put(37, 20, "#")                     # right islet: rock (1 m) and its step (surface)
r.put(28, 26, "B")
r.put(48, 18, "K")                                      # the altar (0k): on the right bank, by the gate FUERZA opens
r.door_side("L", 16, 18, "1").door_side("R", 16, 18, "2")
r.fill(47, 4, 54, 15).fill(51, 16, 53, 18, "F")         # the reinforced gate of the Ruinas (rammed with FUERZA)
r.save({"1": "L12.2", "2": "R1.1"}, gives=["FUERZA"], boss=True, mapxy=(20, 12),
       note="Jefe de los Lagos: la Serpiente de cristal (cuerpo por segmentos; docs/enemigos.md). Da Fuerza "
            "(embestida): la compuerta reforzada de la derecha lleva a las Ruinas. Arena de islotes en escalera (3, 5 y "
            "7 m sobre el agua, a distancia de salto) entre dos orillas bajas; el agua es de la serpiente (sin setas). "
            "Salidas del agua: un escalón a ras del agua al pie de cada orilla y, junto a cada primer islote, otro "
            "escalón y una roca de 1 m, todos a cielo abierto (roadmap 0af).")

# ---------------------------------------------------------------- L13: the drowned gallery (L9 <-> L5, under L1 and L2)
r = Room("L13", "Galería ahogada", 96, 10)
r.carve(1, 1, 94, 8, "~").door_side("L", 5, 7, "1").door_side("R", 4, 6, "2")
r.fill(20, 1, 23, 4).fill(44, 5, 47, 8).fill(68, 1, 71, 4)   # crystal teeth: swim over, under, over
r.fill(30, 1, 40, 2, "<")                               # a gentle current toward the forest (going home is easier)
r.put(56, 8, "y").put(82, 8, "z")                       # an eel in the floor (1 m strip), a crab further on
# roadmap 0z: a crystal pillar broken off the vault, lying mid-water: swim over it or under it (3 rows each way);
# under it the eel's hole, over it the quiet water. A second crab near the way in, on its own stretch of floor.
r.fill(57, 4, 59, 4).fill(56, 5, 60, 5).put(61, 5, "#")
r.put(12, 8, "z")
r.save({"1": "M6.2", "2": "L5.3"}, mapxy=(14, 11),
       note="Galería larga y tranquila bajo la orilla: dientes de cristal por encima y por debajo, una anguila en el "
            "suelo bajo un pilar de cristal caído que se rodea, y dos cangrejos. Une Aguas muertas (M6) con el fondo del lago (L5).")

# ---------------------------------------------------------------- L10: the echo cave (secret: LEER + AGUA, fragment 6)
r = Room("L10", "Cueva de ecos", 40, 20)
r.carve(1, 1, 38, 18).carve(1, 12, 38, 18, "~")         # dark cave: air above, flooded below (surface row 12)
r.door_side("T", 2, 5, "1")                             # the well under L3's glyph door
r.fill(6, 1, 8, 9).fill(4, 1, 5, 9, "v")                # a crystal rib with vines up to the well (the way out),
                                                        # right under it: the climb centres the body on the vines
r.fill(16, 8, 21, 8)                                    # the crystal ledge the submerged mushroom throws you to
r.put(13, 18, "m")                                      # the submerged mushroom (SETAS + AGUA)
r.fill(25, 1, 25, 7, "v").fill(27, 4, 37, 4).put(33, 3, "K")   # vines up to the high ledge: fragment 6
r.put(12, 5, "u").put(31, 9, "u")                       # two light jellyfish drifting: the only light besides the core
r.save({"1": "L3.4"}, rastros=[dict(id="6", x=19, row=7)], gives=["FRAGMENTO"], mapxy=(17, 10),
       accept={"medusa-sobre-agua": "las dos medusas de la cueva derivan por el aire a oscuras y alumbran las repisas (diseño L10)"}, 
       note="El secreto de los Lagos tras la puerta de glifos sumergida. Cueva a oscuras: la luz es el núcleo y dos "
            "medusas que derivan (reventarlas apaga la luz). Seta sumergida a la repisa de cristal, lianas, repisa "
            "alta con el fragmento 6. Cada paso hace sonar los cristales.")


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

    from salas_lib import analyse as _a
    rooms, doors = walk(ARRIVE)
    lines.append(f"  [llegada] salas: {sorted(rooms)}")
    expect(("L1", "2") in doors, "L1", "la orilla lejana (L2) no se alcanza con SETAS")
    expect(("L2", "2") in doors, "L2", "el cauce alto (L3) no se alcanza con SETAS y PURIFICAR")
    expect(("L3", "2") in doors, "L3", "la puerta alta a L4 no se alcanza con SETAS")
    expect(not {("L3", d) for d in "3456"} & doors, "L3", "el fondo del lago se alcanza sin AGUA")
    expect("L4" in rooms, "L4", "el Manantial no se alcanza")
    wrooms, wdoors = walk(WATER)
    for d, what in (("4", "la puerta de glifos a L10"), ("5", "la bajada a L5"), ("6", "el túnel del Manantial")):
        expect(("L3", d) in wdoors, "L3", f"{what} no se alcanza con AGUA")
    expect("L14" in walk(WATER, ("L5", "1"))[0], "L14", "la ventana del lago no se alcanza desde L5 con AGUA")
    expect(("L14", "1") in walk(WATER, ("L14", "1"))[1], "L14", "desde la ventana del lago no se vuelve a L5")
    back, bdoors2 = walk(WATER, ("L4", "1"))
    expect(("L4", "2") in bdoors2, "L4", "con AGUA el túnel del fondo de L4 no se alcanza")
    deep, ddoors = walk(WATER, ("L5", "1"))
    expect(("L6", "2") not in ddoors, "L6", "las raíces profundas de L6 se cruzan sin CARGA")
    deep, ddoors = walk(WATER | {"CARGA"}, ("L5", "1"))
    expect(("L7", "2") in ddoors, "L7", "con AGUA y CARGA la repisa del jefe (L12) no se alcanza")
    expect(("L8", "2") not in ddoors, "L8", "la compuerta de las Ruinas se cruza sin FUERZA")
    deep, ddoors = walk(WATER | {"CARGA", "FUERZA"}, ("L5", "1"))
    expect(("L8", "2") in ddoors, "L8", "con FUERZA la compuerta de las Ruinas no se abre")
    # the arena's islets (roadmap 0w): every one reached from the bank with the keys of arrival and without any mushroom,
    # and from the water (a golem that falls in swims to a bank and climbs back to the crown)
    for x0, row, name in ((13, 17, "primer escalón izquierdo"), (19, 15, "segundo escalón izquierdo"), (26, 13, "la corona"),
                          (34, 15, "segundo escalón derecho"), (40, 17, "primer escalón derecho")):
        def on(keys, start=None, x0=x0, row=row):
            seen = set()
            _a("L8", keys, seen_out=seen)
            return any(x0 - 1 <= x <= x0 + 3 and y == row - 1 for x, y in seen)
        expect(on((WATER | {"CARGA"}) - {"SETAS"}), "L8", f"{name} de la arena no se alcanza sin setas")
    expect(not any(ch == "m" for row in ROOMS["L8"]["grid"] for ch in row), "L8", "queda una seta en el agua de la arena")
    expect("2" not in _a("L7", WATER - {"SETAS"})["1"][0], "L7", "la repisa del jefe se alcanza sin la seta sumergida")
    noset, ndoors = walk(ARRIVE - {"SETAS"})
    expect(("L2", "2") not in ndoors, "L2", "el cauce se alcanza sin SETAS")
    back, bdoors = walk(ARRIVE, ("L1", "2"))
    expect(("L11", "1") in bdoors, "L1", "desde la orilla lejana no se vuelve a B11")
    return found, lines


def main():
    plan = [("L11", ARRIVE), ("L1", ARRIVE), ("L1", WATER), ("L2", ARRIVE), ("L2", ARRIVE - {"PURIFICAR"}),
            ("L3", ARRIVE), ("L3", WATER), ("L4", ARRIVE), ("L4", ARRIVE, "N"), ("L4", WATER),
            ("L5", WATER), ("L14", WATER), ("L6", WATER), ("L6", WATER | {"CARGA"}), ("L7", WATER), ("L12", WATER), ("L13", WATER), ("L10", WATER),
            ("L10", WATER - {"SETAS"}), ("L8", WATER | {"CARGA"}), ("L8", WATER | {"CARGA", "FUERZA"})]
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
