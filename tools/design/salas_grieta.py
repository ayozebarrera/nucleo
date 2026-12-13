#!/usr/bin/env python3
"""Salas de La Grieta (design/progresion-y-mapa.md) -> Assets/Nucleo/Data/Zones/grieta.json.

Cada sala se pinta con operaciones (tallar, rellenar, poner) sobre una cuadrícula llena de roca. 1 casilla = 1 m, fila 0
arriba. Leyenda de la cuadrícula resultante:
  #  roca            .  aire           P  inicio del jugador (aire)
  c  costra de corrupción (sólida; la limpia PURIFICAR)
  D  corrupción profunda (sólida; CARGA, de otra zona)
  F  pared reforzada (sólida; la rompe la embestida, FUERZA)
  k  pared agrietada (sólida; la rompe un golpe)
  w  agua turbia (sólida; AGUA, de otra zona)
  v  liana (aire; se trepa con LIANAS)
  M  losa del suelo que cede con un golpe purificador encima (sólida hasta entonces; atajo de un solo sentido)
  K  altar (aire; da lo que diga 'gives')      N  nodo grande de corrupción (aire; purificarlo da 'gives')
  S  piedra de guardado (aire)                 X  espinas corruptas (aire; hacen daño)
  B  jefe (aire; aparición)                    1-9  puertas (aire, en el borde)
  A  el amigo (aire; espera ahí y se habla con él)
  e  larva de costra (aire; enemigo que repta por suelo, paredes y techo; 2 golpes)
  o  polilla de esporas (aire; enemigo que vuela en ondas y se lanza en picado; 1 golpe)
  b  brote espinoso (aire, sobre el suelo; torreta que escupe semillas en arco; 3 golpes)
     Los enemigos no se guardan: reaparecen al volver a entrar en la sala (Assets/Nucleo/Data/enemigos.json).

Después valida con un modelo de movimiento por casillas (cuerpo 2x3, salto 2 filas arriba y hasta 4 de hueco, caída,
lianas) qué puertas y puntos especiales se alcanzan desde cada entrada con las llaves de ese momento. Emite
observaciones, no veredictos. El DSL y el validador están en salas_lib.py (compartidos con salas_bosque.py).
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_lib import Room, analyse, report  # noqa: E402  (shared DSL and validator)


# ---------------------------------------------------------------- G1: start, the purify altar, crust on the exit
# 4 rows taller than the first cut: above the deep roots of the ceiling sits the hideout where the explorer found the
# giant (la-grieta.md GD6, puzzle-del-mundo.md D9): dry vines climb from the floor into the roots; with CARGA the roots
# give way, and from the top of the vines a jump lands in the hollow (a mural and a veta for later).
# Widened 2026-12-05 (campamento-grande): the camp grew (mundo-vivo.md part C: table, back awning, bedroll, chime, the
# golem's seat, bowl, ember, pot, feather, chalk map), so the room is 14 m wider on the left and everything from the
# purify altar rightwards moved 14 m (DX) unchanged. The camp (Assets/Nucleo/Data/campamento.json, local to the friend
# 'A') reads left to right: a raised stone corner against the west wall where the chalk map stands on its slab (seen
# from the whole camp), the awning with the jars and drawings, the ember in the middle with the friend beside it, the
# golem's seat across the fire, the table and the planted bush; then the rest stone and the altar. 58 wide keeps G1 on
# one cell of the world map (mapa_mundo.py: round(58 / 40) = 1). The ending's G1 vignettes (final-escena.json,
# final-b-escena.json) moved with it: camp shots +7 (the friend went from x 6 to 13), altar shots +14.
DX = 14
r = Room("G1", "Entrada bloqueada", 44 + DX, 19)
r.carve(1, 6, 42 + DX, 15)
r.fill(1, 6, 5, 7)                              # the low ceiling over the stone corner
r.fill(1, 14, 5, 15)                            # the raised corner (2 m, one jump): the chalk map's slab stands on it
r.fill(15 + DX, 6, 22 + DX, 6).fill(34 + DX, 6, 42 + DX, 7)
r.fill(26 + DX, 6, 28 + DX, 7)                  # the ceiling dips left of the roots (they span rock to rock)
r.fill(29 + DX, 6, 33 + DX, 7, "D")             # deep corruption on the ceiling: seen now, cleaned much later (CARGA)
r.fill(30 + DX, 8, 31 + DX, 15, "v")            # dry vines from the floor up into the deep roots
r.carve(29 + DX, 2, 33 + DX, 5).carve(34 + DX, 2, 39 + DX, 6)   # the hideout behind the roots (floor row 7 on the right)
r.put(37 + DX, 6, "K")                          # the hideout's veta (placeholder id, D9: systems-designer)
r.fill(24 + DX, 14, 28 + DX, 15)                # a 2 m block: first jump
r.put(7, 15, "P").put(13, 15, "A").put(25, 15, "S").put(14 + DX, 15, "K")   # the friend's camp: he waits by the ember
r.fill(40 + DX, 11, 43 + DX, 12)                # top of the exit corridor
r.fill(37 + DX, 8, 39 + DX, 15, "c")            # the crust that blocks the way, floor to ceiling
r.carve(40 + DX, 13, 43 + DX, 15).door_side("R", 13, 15, "1")
r.save({"1": "G2.1"}, rastros=[dict(id="2", x=53, row=6)], gives=["PURIFICAR"], gifts={(14 + DX, 15): ["PURIFICAR"], (37 + DX, 6): ["VETA:aliento"]}, light=True,
       mapxy=(-1, 3), decor=[dict(kind="mural", x=32 + DX, row=3)],
       pickups=[dict(key="BRUJULA", x=35 + DX, row=6, needKeys=["flag:L8:boss"])],   # the friend's compass (campamento 4.4)
       note="Tutorial: el altar enseña a purificar; la costra tapa la salida. Tras las raíces profundas del techo, el escondite donde el explorador encontró al gigante. A la izquierda, el campamento del amigo, con un rincón alto de piedra para el mapa de tiza.")

# ---------------------------------------------------------------- G2: hub
r = Room("G2", "Sala del musgo", 42, 18)
r.carve(1, 2, 40, 13)
r.fill(1, 2, 8, 4).fill(12, 2, 18, 3)
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.fill(26, 12, 30, 13)  # a bump on the floor; the way up to the shortcut is by vine
r.put(33, 13, "e")      # the first enemy, alone: a larva between the bump and the right wall (la-grieta.md: not at the door, not on the vines)
r.carve(37, 0, 40, 2).fill(37, 1, 40, 1, "M").door_side("T", 37, 40, "4")
r.fill(38, 2, 39, 13, "v")   # up to the slab: with it gone, a jump off their top goes through
r.carve(10, 14, 18, 16, "w").carve(12, 17, 15, 17).door_side("B", 12, 15, "3")
r.save({"1": "G1.1", "2": "G3.1", "3": "G10.1", "4": "G8.2"}, mapxy=(0, 3),
       note="Cruce. Agua turbia abajo (Lago oscuro, con AGUA); arriba a la derecha, el mecanismo que el amigo abre desde G8.")

# ---------------------------------------------------------------- G3: vertical shaft
r = Room("G3", "Pozo vertical", 30, 30)
r.carve(1, 1, 28, 23)
r.door_side("L", 21, 23, "1")
r.fill(15, 22, 18, 23).fill(19, 20, 21, 23)   # steps that stand on the floor (no crawl gaps under them)
r.fill(22, 18, 28, 23)                          # floor of the corridor to the right exit, solid down to the ground (no trap pit under it)
r.carve(22, 15, 29, 17).fill(22, 14, 29, 14)
r.fill(24, 15, 26, 17, "c")
r.door_side("R", 15, 17, "2")
r.fill(1, 8, 8, 10).fill(1, 1, 8, 4).fill(17, 1, 28, 6)
r.fill(3, 24, 8, 24, "p").carve(1, 25, 8, 27)           # pisoton.md 3.8: dry root in the well floor over a cavity...
r.fill(3, 25, 4, 27, "v").put(7, 27, "K")               # ...with the veta Talón de roca; vines back up
r.put(7, 16, "o")                               # one spore moth over the wide entrance floor (never over the steps: the climb stays clean)
r.fill(12, 1, 13, 22, "v")                       # vines up to the top exit (into the door gap: no top in the air)
r.carve(10, 0, 13, 1).fill(12, 1, 13, 1, "v").door_side("T", 10, 13, "3")
r.door_side("L", 25, 27, "4")                    # world C: the cavity goes on west, into the mouth of La Sima (S1)
r.save({"1": "G2.2", "2": "G4.1", "3": "G5.1", "4": "S1.1"}, mapxy=(1, 3), gifts={(7, 27): ["VETA:talon_de_roca"]},
       note="Las lianas llevan arriba (G5, opcional). La costra tapa la galería de la derecha.")

# ---------------------------------------------------------------- G4: gallery
# PROPOSAL (pisoton.md 3.8, G4): the room above is as it was (same doors, same x of everything on the main floor); 7 rows
# below it hold a low gallery. A dry-root patch 'p' in the main floor beside the rest stone (it creaks on the first
# visit) is stomped through with PISOTON; under it, vines back up, and a 7 m thorn bed crossed only by bouncing on it,
# to a far chamber under the mushroom block. In that chamber (developer, 2026-12-03): a heart stone on an altar.
# The glowing stone of the friend's first request (campamento-y-peticiones.md 4.1) lies in the room above, on the solid
# floor right behind the cracked wall (x 22): the document's x 24 is now the dry-root patch, which breaks, and the
# stones of the rest's cradle reach x 29.5.
r = Room("G4", "Galería de cristales", 50, 22)
r.carve(1, 2, 48, 11)
r.fill(14, 2, 19, 2).fill(30, 2, 36, 3)
r.door_side("L", 9, 11, "1").door_side("R", 9, 11, "2")
# Rest room (decision 2026-12-03, rest altars live in their own rooms): the altar moved out to G13, above the entrance.
# The climb to it (1.0.x patch, player report "Moss se da con el techo o resbala al caer en el borde"): a floor step and
# four ledges, every one 3 m wide or more, climb to a hole in the ceiling with no keys. Out right from the step, back
# left under the hole: no ledge is over the take-off of the one below it (a full 2.3 m jump never bumps a ceiling
# there), each rise is 2 m but the last (1 m), and the last ledge (row 3) sits under the hole, so a jump from it leaves
# the room with 0.5 m to spare. The first ledge starts 2 m past the step, so coming back to the door the golem has
# room to jump onto the step without the ledge over his head. The hole is 8 m wide so the golem coming down from G13
# (ArrivalPoint 'T': the hole's middle, feet 3.2 m under the top) falls clear of the last ledge onto the one before it;
# G13's own hole is unchanged (the map lines rooms up by the doors' first column, 1 here and 2 there, as before). The
# crust moved 4 m right to make the room (the larva's chamber behind it is 4 m wide now). Checked with a continuous
# model of the jump (body 1.3 x 2.3 m, EdgeSlip): every take-off, and the hop back onto the step, is 1.25 m wide or
# more where the old zigzag (2 m ledges stacked 4 rows apart) had 0 to 0.6 m.
# Old zigzag (2026-12-04): step cols 7-8, ledges rows 8/6/4/2 at cols 3-4, 8-9, 2-3, 1-2, hole cols 1-4, crust 10-12.
r.carve(1, 1, 13, 1)
r.fill(3, 10, 5, 11)                              # the floor step (one hop on the way to the crust)
r.fill(8, 8, 10, 8).fill(11, 6, 13, 6)            # out right, the second against the crust...
r.fill(4, 4, 8, 4).fill(1, 3, 3, 3)               # ...and back left under the hole
r.door_side("T", 1, 8, "3")
r.fill(14, 2, 16, 11, "c")                        # crust column floor to ceiling: anchored, never a floating square
r.fill(21, 2, 21, 11, "k")                        # cracked wall floor to ceiling (a punch breaks it all)
r.put(18, 11, "e")                                # larva + moth: the larva crawls round the chamber between crust and cracked wall
r.put(25, 5, "o")
r.carve(31, 12, 34, 12, "X")                    # thorn pit, 1 m deep
r.fill(38, 10, 42, 11)
r.fill(40, 9, 41, 9, "m")                         # secret: a dead mushroom on the block (SETAS, from the forest)
r.fill(44, 5, 48, 5).put(46, 4, "K")               # ...launches to a high ledge with a core fragment
r.fill(23, 12, 26, 12, "p").carve(23, 13, 26, 14)  # the dry-root patch between the cracked wall and the rest stone, over a shaft...
r.carve(23, 15, 44, 19)                            # ...into the low gallery (5 m tall: room for the bounce), floor row 20
r.fill(23, 13, 24, 19, "v")                        # vines from the gallery floor up to the patch: the way back
r.carve(29, 20, 35, 20, "X")                       # the long thorn bed, 7 m: more than a jump, one bounce with PISOTON
r.put(41, 19, "K")                                 # the reward beyond the thorns: a heart stone
r.save({"1": "G3.2", "2": "G6.1", "3": "G13.1"}, gives=["FRAGMENTO"], gifts={(41, 19): ["PIEDRA_CORAZON"]}, light=True, mapxy=(2, 4),
       pickups=[dict(key="PIEDRA_LUZ", x=36, row=11)], rest_room="G13",
       note="Costra, pared agrietada (golpe) y espinas: repaso. Junto a la entrada, un escalón y cuatro repisas anchas suben a un hueco del techo: "
            "la sala de descanso (G13). Secreto: con SETAS, la seta del bloque lleva a un fragmento. "
            "Tras la pared agrietada, un suelo de raíz seca (PISOTON) da a una galería baja con un lecho de espinas de 7 m que solo se cruza rebotando; "
            "al otro lado, una piedra de corazón. Pasadas las espinas, la piedra que brilla que pide el amigo.")

# ---------------------------------------------------------------- G13: rest room over G4's entrance
# Decision 2026-12-03 (developer, like Hollow Knight benches): a rest altar sits in a room of its own, no enemies, no
# hazards. Reached from G4 by the ledges up to the hole in its ceiling; you come up beside the hole (ArrivalPoint 'B').
r = Room("G13", "Hueco del descanso", 16, 11)
r.carve(1, 2, 14, 8)
r.fill(1, 2, 3, 2).fill(1, 3, 1, 3).fill(12, 2, 14, 2).fill(13, 3, 14, 3).fill(14, 4, 14, 4)   # a rounded grotto
r.fill(6, 2, 7, 2)                                       # a lump of the ceiling where the roots come through
r.carve(2, 9, 5, 9).door_side("B", 2, 5, "1")
r.put(10, 8, "S")
r.save({"1": "G4.3"}, rastros=[dict(id="1", x=7, row=8)], light=True, mapxy=(2, 3), scene="descanso",
       note="Descanso. Una gruta pequeña de musgo sobre la entrada de la galería: raíces colgando sobre el altar y "
            "cristal pálido detrás (escena 'descanso' de Biomes/grieta.json). Sin enemigos ni espinas.")

# ---------------------------------------------------------------- G5: optional ledge
r = Room("G5", "Repisa alta", 28, 10)
r.carve(2, 2, 25, 6).fill(2, 2, 6, 3).fill(20, 2, 25, 3)
r.put(18, 6, "K")
r.carve(11, 7, 14, 9).door_side("B", 11, 14, "1").fill(12, 2, 13, 9, "v")   # vines from the ceiling down the hole
r.save({"1": "G3.3"}, gives=["FRAGMENTO", "VETA:latido_breve", "PIEDRA_CORAZON"], mapxy=(1, 2), note="Recompensa opcional por volver con las lianas.")

# ---------------------------------------------------------------- G6: the mother root
r = Room("G6", "Raíz madre", 36, 15)
r.carve(1, 2, 34, 11).fill(1, 2, 9, 5).fill(30, 2, 34, 4)
r.door_side("L", 9, 11, "1")
r.fill(14, 2, 16, 11, "N")                       # the Mother Root: from the ceiling into the floor, solid crust until purified
r.fill(26, 1, 26, 11, "v").fill(27, 1, 27, 11, "v")
r.carve(25, 0, 28, 1).fill(26, 0, 27, 1, "v").door_side("T", 25, 28, "2")
r.save({"1": "G4.2", "2": "G7.1"}, gives=["LIANAS"], light=True, mapxy=(3, 4),
       note="Purificar la Raíz madre devuelve las lianas: la de la derecha sube a G7.")

# ---------------------------------------------------------------- G7: hub
# la-grieta.md GD1 / puzzle-del-mundo.md D1: the vines on the right end on a floored ledge; in the wall, the glyph door
# 'L' (2x3, opens with LEER) leads to a short shaft whose vines climb out to the guardian (G11).
r = Room("G7", "Cámara del eco", 44, 18)
r.carve(1, 2, 42, 14).fill(1, 2, 7, 4)
r.carve(17, 15, 20, 17).door_side("B", 17, 20, "1").fill(18, 2, 19, 17, "v")
r.fill(12, 13, 14, 14).fill(15, 14, 16, 14).fill(7, 11, 11, 11).fill(1, 9, 6, 9)   # a stair by the vine hole (1 m, then 2 m), the ledges
r.door_side("L", 6, 8, "2")
r.put(5, 14, "e").put(9, 10, "e")               # two larvae low on the left: one in the hollow under the ledges (off the
                                                # stair, where the golem climbs in from G6), one on the low ledge...
r.put(23, 8, "o")                               # ...and a moth in the middle, away from the vine bases
r.door_side("R", 12, 14, "3")
r.fill(30, 2, 42, 7)                            # the rock over the right side: ledge, glyph door and the shaft above
r.fill(32, 3, 33, 14, "v")                      # the vines up to the ledge (rock above their top, a row over the ledge's
                                                # head room: from their top the giant steps off onto the ledge)
r.carve(34, 3, 36, 6).carve(39, 4, 42, 6)       # the ledge (floor row 7) and the corridor behind the door
r.fill(37, 4, 38, 6, "L")                       # the glyph door (2x3), under a rock lintel
r.carve(39, 1, 42, 3).fill(40, 1, 41, 6, "v").door_side("T", 39, 42, "4")   # vines up the shaft, out to G11
r.carve(25, 15, 28, 17).door_side("B", 25, 28, "5").fill(26, 2, 27, 14, "v")
r.fill(25, 15, 28, 16, "t")     # root plug in the floor hole (bosque-hundido-m3.md): its source is in B12, below
r.save({"1": "G6.2", "2": "G8.1", "3": "G9.1", "4": "G11.1", "5": "B12.2"}, mapxy=(3, 1),
       note="Cruce: a la grieta estrecha (izquierda), al santuario (derecha) y, trepando, a la puerta de glifos del guardián (arriba).")

# ---------------------------------------------------------------- G8: the narrow crack
# G8 sits above G2 on the map: the shortcut goes DOWN through a hole in G8's floor into G2's ceiling.
# la-grieta.md (G8): the thorn sprout is presented here, rooted at the left end before the slab; the low ceiling
# (x 12-24, 5 m clear) cuts its arcs and is the refuge to study its rhythm. Enjambre waits next to the slab (GD5).
r = Room("G8", "Grieta estrecha", 36, 13)
r.carve(1, 3, 34, 9).fill(12, 3, 24, 4)
r.door_side("R", 7, 9, "1")
r.put(12, 9, "b")                               # the thorn sprout, before the slab, clear of where one climbs out of the hole
r.put(7, 9, "K")                                # Enjambre, next to the slab
r.carve(2, 10, 5, 12).fill(2, 10, 5, 10, "M").fill(3, 11, 4, 12, "v").door_side("B", 2, 5, "2")   # G2's vines go on up under the slab
r.save({"1": "G7.2", "2": "G2.4"}, gives=["VETA:enjambre"], mapxy=(0, 1),
       note="Brote espinoso al fondo; una losa tapa un agujero en el suelo: cede con un golpe purificador encima y es un atajo hacia abajo, a G2.")

# ---------------------------------------------------------------- G9: shrine
r = Room("G9", "Santuario de la grieta", 34, 11)
r.carve(1, 2, 30, 8).fill(1, 2, 6, 3).fill(24, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.put(18, 8, "K").put(8, 8, "S")
r.save({"1": "G7.3"}, gives=["MEMORIA_1", "INSCRIPCION"], light=True, mapxy=(6, 1), decor=[dict(kind="mural", x=18, row=5)],
       note="Primer recuerdo y una inscripción que solo el amigo sabrá descifrar (da LEER al hablar con él).")

# ---------------------------------------------------------------- G10: the dark lake (AGUA; fragment 5; shortcut to L3)
# Spec in design/zonas/lagos-turquesa.md (built with the lakes).
r = Room("G10", "Lago oscuro", 34, 40)
r.carve(1, 6, 32, 13).fill(11, 1, 16, 13)               # air over the lake, split by the rock the well goes down
r.carve(12, 1, 15, 13, "~").door_side("T", 12, 15, "1") # the dark well under G2's murky pool
r.carve(1, 14, 32, 36, "~")                             # the black lake; the long calm canal leaves low right
r.carve(14, 37, 17, 38, "~").door_side("B", 14, 17, "2")  # the canal goes on down through the floor: Aguas muertas (M0)
r.fill(22, 14, 27, 18).put(25, 13, "K")                 # the islet, level with the water (2 m was out of reach, 1 m hard): fragment 5
r.put(5, 9, "o").put(30, 8, "o")                        # two moths over the water, never over the islet
r.save({"1": "G2.3", "2": "M0.1"}, gives=["FRAGMENTO"], mapxy=(0, 7), scene="anegada",
       note="La vuelta a casa con el AGUA. Pozo oscuro desde la poza de G2 a un lago negro con aire encima (polillas). "
            "El fragmento 5 en un islote a ras del agua. Un canal baja por el suelo a Aguas muertas (M0). "
            "Solo alumbra el núcleo del gigante.")

# ---------------------------------------------------------------- G11: the guardian
# Arena (design/progresion-y-mapa.md, "El guardián de la grieta"): 50 x 17, floor row 13 (world y 3). The guardian
# fights on the open floor between x 21 and 43 (charges, leaps, sweeps); the left end is the hero's high ground: a 2 m
# step, a ledge 4 m up (clear of the boss's head) and a higher one in the middle, under which the guardian still fits.
r = Room("G11", "Guardián de la grieta", 50, 17)
r.carve(1, 2, 48, 13).fill(1, 2, 6, 4).fill(42, 2, 48, 5)
r.carve(3, 14, 6, 16).door_side("B", 3, 6, "1").fill(4, 5, 5, 16, "v")
r.fill(8, 10, 12, 10)                           # left ledge (top 4 m above the floor, 3 m of clearance under it)
r.fill(15, 12, 16, 13)                          # the step: 2 m, one jump; from it, up-left onto the ledge
r.fill(14, 8, 19, 8)                            # high ledge over the step (top 6 m up), out of the guardian's range
r.fill(46, 6, 47, 13, "k")                      # cracked wall floor to ceiling: punched open after the fight (no ram needed)
r.carve(48, 11, 49, 13).door_side("R", 11, 13, "2")
r.fill(48, 10, 49, 10)
r.put(40, 13, "B").put(31, 13, "K")
# Roadmap 0ab (2026-12-07): the guardian gives the ESQUIVE (the dash, without breaking anything), ~15-20 % into the
# game like Hollow Knight's; his old veta, Corteza, waits on an altar at the end of the lookout (G12).
r.save({"1": "G7.4", "2": "G12.1"}, gives=["ESQUIVE"], boss=True, mapxy=(4, 0),
       note="Jefe. Al vencerlo aparece el altar con el ESQUIVE; la pared agrietada de la salida se rompe a golpes y da al descenso.")

# ---------------------------------------------------------------- G12: the lookout
# la-grieta.md GD4: a breather after the boss, no enemies. The drop opens onto the forest far below (grey mushrooms,
# the Heart's dim light: decor "vista"), and a reinforced wall at the end of the lookout floor hides a niche with
# Eco del puño (EMBESTIDA, a later return). The wall stands on the floor (the ram needs ground), right of the drop.
r = Room("G12", "Mirador", 38, 12)
r.carve(1, 2, 30, 8).fill(1, 2, 5, 3).fill(25, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.carve(13, 9, 16, 11).door_side("B", 13, 16, "9").fill(14, 2, 15, 11, "v")   # vines hang from the ceiling down into the shaft (LIANAS): climbable all the way, no vine top to stand on mid-room
r.fill(29, 5, 30, 8, "F")                       # the reinforced wall, floor to the ledge above
r.put(26, 8, "K")                               # Corteza (G11's old veta, roadmap 0ab): past the drop, at the lookout's
                                                # dead end before the reinforced wall: a short optional walk, no key
r.carve(31, 5, 37, 8).put(33, 8, "K")           # the niche...
r.door_side("R", 6, 8, "2")                     # ...and past it, world C: out onto La Cornisa (K1)
r.save({"1": "G11.2", "2": "K1.1", "9": "B1.9"}, gives=["VETA:eco_del_puno"], gifts={(26, 8): ["VETA:corteza"]}, mapxy=(5, 0),
       decor=[dict(kind="vista", x=18, row=8)],
       note="Mirador tras el jefe: abajo se ve el bosque gris. Al fondo del mirador, un altar con la veta Corteza; una pared reforzada guarda un nicho (Embestida de piedra). Las lianas del pozo suben de vuelta.")


def main():
    plan = [("G1", set()), ("G1", {"PURIFICAR"}), ("G2", {"PURIFICAR"}), ("G3", {"PURIFICAR"}), ("G4", {"PURIFICAR"}), ("G13", {"PURIFICAR"}),
            ("G4", {"PURIFICAR", "LIANAS"}), ("G4", {"PURIFICAR", "LIANAS", "SETAS"}),
            # The return with PISOTON (pisoton.md 3.8): through the dry-root patch, and the low gallery with it broken.
            ("G4", {"PURIFICAR", "LIANAS", "PISOTON"}), ("G4", {"PURIFICAR", "LIANAS", "PISOTON", "P:G4"}, "", "X"),
            ("G6", {"PURIFICAR"}), ("G6", {"PURIFICAR", "LIANAS"}), ("G7", {"PURIFICAR", "LIANAS"}),
            ("G3", {"PURIFICAR", "LIANAS"}), ("G5", {"PURIFICAR", "LIANAS"}), ("G8", {"PURIFICAR", "LIANAS"}),
            ("G8", {"PURIFICAR", "LIANAS", "LOSA"}), ("G2", {"PURIFICAR", "LIANAS", "LOSA"}),
            ("G9", {"PURIFICAR", "LIANAS"}),
            # The friend's loop (la-grieta.md GD1/GD2): G9's inscription, the slab of G8 down to G2, the friend in G1 (LEER),
            # back up G2's vines to G8 and G7, and the glyph door to G11.
            ("G1", {"PURIFICAR", "LIANAS", "INSCRIPCION"}), ("G2", {"PURIFICAR", "LIANAS", "LOSA", "LEER"}),
            ("G8", {"PURIFICAR", "LIANAS", "LOSA", "LEER"}), ("G7", {"PURIFICAR", "LIANAS", "LEER"}),
            # Returns: the hideout over G1's roots (CARGA), the niche of the lookout (FUERZA).
            ("G1", {"PURIFICAR", "LIANAS", "LEER", "CARGA"}), ("G12", {"PURIFICAR", "LIANAS", "LEER", "FUERZA"}),
            # Main path to the forest (design/concepto.md, "Ritmo de poderes"): no FUERZA; G11's exit wall is cracked.
            ("G11", {"PURIFICAR", "LIANAS"}), ("G11", {"PURIFICAR", "LIANAS", "LEER"}),
            ("G12", {"PURIFICAR", "LIANAS", "LEER"}),
            # Back up from the Bosque Hundido without LEER (B1 -> G12 -> G11 -> G7), before and after FUERZA (L8).
            ("G12", {"PURIFICAR", "LIANAS"}), ("G11", {"PURIFICAR", "LIANAS", "ESQUIVE", "FUERZA"})]
    sys.exit(1 if report(plan, "G", "La Grieta", "Assets/Nucleo/Data/Zones/grieta.json", extra=gates()) else 0)


def gates():
    """Whole-zone key checks (la-grieta.md, "Lo que pide cada cambio"): which doors and altars each key set must open,
    and which it must not. Each miss is a finding counted like the lint's."""
    def doors(rid, keys, entry):
        return set(str(d) for d in analyse(rid, keys).get(entry, ((), ()))[0])

    out = []
    base = {"PURIFICAR", "LIANAS"}
    if "4" in doors("G7", base, "1"):
        out.append(("G7", "llave", "sin LEER se llega a la puerta 4 (G11): la puerta de glifos no cierra"))
    for need in ("2", "3"):
        if need not in doors("G7", base, "1"):
            out.append(("G7", "llave", f"con PURIFICAR+LIANAS no se llega a la puerta {need}"))
    if "4" not in doors("G7", base | {"LEER"}, "1"):
        out.append(("G7", "llave", "con LEER no se llega a la puerta 4 (G11)"))
    if "1" not in doors("G8", base | {"LOSA"}, "2"):
        out.append(("G8", "llave", "desde la losa abierta no se vuelve a la puerta 1 (G7)"))
    if "4" not in doors("G2", base | {"LOSA"}, "1"):
        out.append(("G2", "llave", "las lianas de G2 no suben a la losa abierta (G8)"))
    def touches(rid, keys, entry, cell):
        seen = {}
        analyse(rid, keys, seen_out=seen)
        cx, cy = cell
        return any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (x, y) in seen.get(entry, ()))

    # G10 as the player first comes (AGUA from L4; bug 2026-12-13: the islet sat 2 m up and its fragment needed TREPAR; at 1 m it was still hard).
    agua = base | {"LEER", "ESQUIVE", "AGUA"}
    if not touches("G10", agua, "1", (25, 13)):
        out.append(("G10", "llave", "con AGUA no se llega al fragmento del islote"))
    if doors("G10", agua, "1") != {"1", "2"}:
        out.append(("G10", "llave", "con AGUA, desde el pozo no se llega a las dos puertas"))

    hideout, niche, corteza = (37 + DX, 6), (33, 8), (26, 8)   # G1 widened by DX on the left (campamento-grande)
    if touches("G1", base | {"LEER"}, "1", hideout):
        out.append(("G1", "llave", "el escondite del techo se alcanza sin CARGA"))
    if not touches("G1", base | {"LEER", "CARGA"}, "1", hideout):
        out.append(("G1", "llave", "con CARGA no se llega al escondite del techo"))
    if touches("G12", base | {"LEER"}, "1", niche):
        out.append(("G12", "llave", "el nicho se alcanza sin FUERZA"))
    if not touches("G12", base | {"LEER", "FUERZA"}, "1", niche):
        out.append(("G12", "llave", "con FUERZA no se llega al nicho"))
    if not touches("G12", base, "1", corteza):   # roadmap 0ab: Corteza needs no key past the guardian
        out.append(("G12", "llave", "sin llaves no se llega al altar de Corteza"))

    # G4's low gallery (pisoton.md 3.8): in through the dry-root patch only with PISOTON; its thorn bed only by bouncing.
    def clean(keys, cell):
        """Reached from any door without the body touching thorns."""
        seen = set()
        analyse("G4", keys, "", "X", seen)
        cx, cy = cell
        return any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (x, y) in seen)

    landing, far = (27, 19), (40, 19)
    if touches("G4", base, "1", landing):
        out.append(("G4", "llave", "la galería baja se alcanza sin PISOTON (el suelo de raíz seca no cierra)"))
    if not touches("G4", base | {"PISOTON"}, "1", landing):
        out.append(("G4", "llave", "con PISOTON no se baja a la galería baja"))
    if clean(base | {"P:G4"}, far):
        out.append(("G4", "llave", "el lecho de espinas de la galería baja se cruza sin PISOTON"))
    if not clean(base | {"PISOTON", "P:G4"}, far):
        out.append(("G4", "llave", "con PISOTON no se cruza el lecho de espinas de la galería baja sin tocarlo"))
    return out


if __name__ == "__main__":
    main()
