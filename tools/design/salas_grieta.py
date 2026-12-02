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
from salas_lib import Room, report  # noqa: E402  (shared DSL and validator)


# ---------------------------------------------------------------- G1: start, the purify altar, crust on the exit
r = Room("G1", "Entrada bloqueada", 44, 15)
r.carve(1, 2, 42, 11)
r.fill(1, 2, 6, 4).fill(15, 2, 22, 2).fill(34, 2, 42, 3)
r.fill(29, 2, 33, 3, "D")                       # deep corruption on the ceiling: seen now, cleaned much later
r.fill(24, 10, 28, 11)                          # a 2 m block: first jump
r.put(2, 11, "P").put(14, 11, "K").put(6, 11, "A").put(9, 11, "S")   # the friend's camp: he waits here
r.fill(40, 7, 43, 8)                            # top of the exit corridor
r.fill(37, 4, 39, 11, "c")                      # the crust that blocks the way, floor to ceiling
r.carve(40, 9, 43, 11).door_side("R", 9, 11, "1")
r.save({"1": "G2.1"}, gives=["PURIFICAR"], light=True, mapxy=(0, 6),
       note="Tutorial: el altar enseña a purificar; la costra tapa la salida.")

# ---------------------------------------------------------------- G2: hub
r = Room("G2", "Sala del musgo", 42, 18)
r.carve(1, 2, 40, 13)
r.fill(1, 2, 8, 4).fill(12, 2, 18, 3)
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.fill(26, 12, 30, 13)  # a bump on the floor; the way up to the shortcut is by vine
r.put(14, 13, "e")      # the first enemy, alone: a larva crawling on the open floor (learn to punch)
r.fill(38, 3, 38, 13, "v").fill(39, 3, 39, 13, "v")
r.carve(37, 0, 40, 2).fill(37, 1, 40, 2, "M").door_side("T", 37, 40, "4")
r.carve(10, 14, 18, 16, "w").carve(12, 17, 15, 17).door_side("B", 12, 15, "3")
r.save({"1": "G1.1", "2": "G3.1", "3": "G10.1", "4": "G8.2"}, mapxy=(1, 6),
       note="Cruce. Agua turbia abajo (Lago oscuro, con AGUA); arriba a la derecha, el mecanismo que el amigo abre desde G8.")

# ---------------------------------------------------------------- G3: vertical shaft
r = Room("G3", "Pozo vertical", 30, 26)
r.carve(1, 1, 28, 23)
r.door_side("L", 21, 23, "1")
r.fill(15, 22, 18, 23).fill(19, 20, 21, 23)   # steps that stand on the floor (no crawl gaps under them)
r.fill(22, 18, 28, 23)                          # floor of the corridor to the right exit, solid down to the ground (no trap pit under it)
r.carve(22, 15, 29, 17).fill(22, 14, 29, 14)
r.fill(24, 15, 26, 17, "c")
r.door_side("R", 15, 17, "2")
r.fill(1, 8, 8, 10).fill(1, 1, 8, 4).fill(17, 1, 28, 6)
r.put(7, 16, "o").put(21, 9, "o")               # spore moths: one over the entrance floor, one high over the steps
r.fill(12, 1, 13, 22, "v")                       # vines up to the top exit (into the door gap: no top in the air)
r.carve(10, 0, 13, 1).fill(12, 1, 13, 1, "v").door_side("T", 10, 13, "3")
r.save({"1": "G2.2", "2": "G4.1", "3": "G5.1"}, mapxy=(2, 4),
       note="Las lianas llevan arriba (G5, opcional). La costra tapa la galería de la derecha.")

# ---------------------------------------------------------------- G4: gallery
r = Room("G4", "Galería de cristales", 50, 15)
r.carve(1, 2, 48, 11)
r.fill(1, 2, 5, 3).fill(14, 2, 19, 2).fill(30, 2, 36, 3)
r.door_side("L", 9, 11, "1").door_side("R", 9, 11, "2")
r.fill(10, 2, 12, 11, "c")                        # crust column floor to ceiling: anchored, never a floating square
r.fill(21, 2, 21, 11, "k")                        # cracked wall floor to ceiling (a punch breaks it all)
r.put(27, 11, "S")
r.put(16, 11, "e")                                # larva + moth: the larva crawls round the chamber between crust and cracked wall
r.put(25, 5, "o")
r.carve(31, 12, 34, 12, "X")                    # thorn pit, 1 m deep
r.fill(38, 10, 42, 11)
r.fill(40, 9, 41, 9, "m")                         # secret: a dead mushroom on the block (SETAS, from the forest)
r.fill(44, 5, 48, 5).put(46, 4, "K")               # ...launches to a high ledge with a core fragment
r.save({"1": "G3.2", "2": "G6.1"}, gives=["FRAGMENTO"], light=True, mapxy=(3, 5),
       note="Costra, pared agrietada (golpe) y espinas: repaso. Guardado a mitad. Secreto: con SETAS, la seta del bloque lleva a un fragmento.")

# ---------------------------------------------------------------- G5: optional ledge
r = Room("G5", "Repisa alta", 28, 10)
r.carve(2, 2, 25, 6).fill(2, 2, 6, 3).fill(20, 2, 25, 3)
r.put(18, 6, "K")
r.carve(11, 7, 14, 9).door_side("B", 11, 14, "1").fill(12, 2, 13, 9, "v")   # vines from the ceiling down the hole
r.save({"1": "G3.3"}, gives=["FRAGMENTO", "VETA:latido_breve"], mapxy=(2, 2), note="Recompensa opcional por volver con las lianas.")

# ---------------------------------------------------------------- G6: the mother root
r = Room("G6", "Raíz madre", 36, 15)
r.carve(1, 2, 34, 11).fill(1, 2, 9, 5).fill(30, 2, 34, 4)
r.door_side("L", 9, 11, "1")
r.fill(14, 2, 16, 11, "N")                       # the Mother Root: from the ceiling into the floor, solid crust until purified
r.fill(26, 1, 26, 11, "v").fill(27, 1, 27, 11, "v")
r.carve(25, 0, 28, 1).fill(26, 0, 27, 1, "v").door_side("T", 25, 28, "2")
r.save({"1": "G4.2", "2": "G7.1"}, gives=["LIANAS"], light=True, mapxy=(4, 5),
       note="Purificar la Raíz madre devuelve las lianas: la de la derecha sube a G7.")

# ---------------------------------------------------------------- G7: hub
r = Room("G7", "Cámara del eco", 44, 18)
r.carve(1, 2, 42, 14).fill(1, 2, 7, 4).fill(36, 2, 42, 5)
r.carve(17, 15, 20, 17).door_side("B", 17, 20, "1").fill(18, 2, 19, 17, "v")
r.fill(12, 13, 16, 14).fill(7, 11, 11, 11).fill(1, 9, 6, 9)
r.door_side("L", 6, 8, "2")
r.put(9, 10, "b")                               # a thorn sprout on the left ledge, guarding the way to the friend (G8)
r.door_side("R", 12, 14, "3")
r.fill(32, 1, 32, 14, "v").fill(33, 1, 33, 14, "v")
r.carve(31, 0, 34, 1).fill(32, 0, 33, 1, "v").door_side("T", 31, 34, "4")
r.carve(25, 15, 28, 17).door_side("B", 25, 28, "5").fill(26, 2, 27, 14, "v")
r.fill(25, 15, 28, 16, "t")     # root plug in the floor hole (bosque-hundido-m3.md): its source is in B12, below
r.save({"1": "G6.2", "2": "G8.1", "3": "G9.1", "4": "G11.1", "5": "B12.2"}, mapxy=(4, 3),
       note="Cruce: al amigo (izquierda), al santuario (derecha) y, trepando, al guardián (arriba).")

# ---------------------------------------------------------------- G8: the narrow crack
# G8 sits above G2 on the map: the shortcut goes DOWN through a hole in G8's floor into G2's ceiling.
r = Room("G8", "Grieta estrecha", 36, 13)
r.carve(1, 3, 34, 9).fill(12, 3, 24, 4)
r.door_side("R", 7, 9, "1")
r.put(19, 9, "b")                               # a thorn sprout under the overhang
r.carve(2, 10, 5, 12).fill(2, 10, 5, 11, "M").door_side("B", 2, 5, "2")
r.save({"1": "G7.2", "2": "G2.4"}, mapxy=(2, 3),
       note="Una losa tapa un agujero en el suelo: cede con un golpe purificador encima y es un atajo hacia abajo, a G2.")

# ---------------------------------------------------------------- G9: shrine
r = Room("G9", "Santuario de la grieta", 34, 11)
r.carve(1, 2, 30, 8).fill(1, 2, 6, 3).fill(24, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.put(18, 8, "K").put(8, 8, "S")
r.put(13, 8, "e").put(24, 6, "o").put(28, 8, "b")   # the mix: larva, moth and sprout around the shrine
r.save({"1": "G7.3"}, gives=["MEMORIA_1", "INSCRIPCION", "VETA:enjambre"], light=True, mapxy=(5, 3),
       note="Primer recuerdo y una inscripción que solo el amigo sabrá descifrar (da LEER al hablar con él).")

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
r.save({"1": "G7.4", "2": "G12.1"}, gives=["VETA:corteza"], boss=True, mapxy=(4, 1),
       note="Jefe. Al vencerlo aparece el altar con su veta; la pared agrietada de la salida se rompe a golpes y da al descenso.")

# ---------------------------------------------------------------- G12: the drop
r = Room("G12", "Descenso", 32, 12)
r.carve(1, 2, 30, 8).fill(1, 2, 5, 3).fill(25, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.carve(13, 9, 16, 11).door_side("B", 13, 16, "9").fill(14, 2, 15, 11, "v")   # vines hang from the ceiling down into the shaft (LIANAS): climbable all the way, no vine top to stand on mid-room
r.save({"1": "G11.2", "9": "B1.9"}, mapxy=(5, 1), note="Caída al Bosque Hundido; las lianas del pozo suben de vuelta.")


def main():
    plan = [("G1", set()), ("G1", {"PURIFICAR"}), ("G2", {"PURIFICAR"}), ("G3", {"PURIFICAR"}), ("G4", {"PURIFICAR"}),
            ("G4", {"PURIFICAR", "LIANAS"}), ("G4", {"PURIFICAR", "LIANAS", "SETAS"}),
            ("G6", {"PURIFICAR"}), ("G6", {"PURIFICAR", "LIANAS"}), ("G7", {"PURIFICAR", "LIANAS"}),
            ("G3", {"PURIFICAR", "LIANAS"}), ("G5", {"PURIFICAR", "LIANAS"}), ("G8", {"PURIFICAR", "LIANAS"}),
            ("G8", {"PURIFICAR", "LIANAS", "LOSA"}), ("G2", {"PURIFICAR", "LIANAS", "LOSA"}),
            ("G9", {"PURIFICAR", "LIANAS"}),
            # Main path to the forest (design/concepto.md, "Ritmo de poderes"): no FUERZA; G11's exit wall is cracked.
            ("G11", {"PURIFICAR", "LIANAS"}), ("G11", {"PURIFICAR", "LIANAS", "LEER"}),
            ("G12", {"PURIFICAR", "LIANAS", "LEER"}),
            # Back up from the Bosque Hundido without LEER (B1 -> G12 -> G11 -> G7), before and after FUERZA (B10).
            ("G12", {"PURIFICAR", "LIANAS"}), ("G11", {"PURIFICAR", "LIANAS", "FUERZA"})]
    sys.exit(1 if report(plan, "G", "La Grieta", "Assets/Nucleo/Data/Zones/grieta.json") else 0)


if __name__ == "__main__":
    main()
