#!/usr/bin/env python3
"""Ruinas del gigante (world C, design/mapa/mundo-c.html; blockout). The town of the stone people, built around the
Well, east and deep. In through the Serpent's reinforced gate (L8, FUERZA). Inside: reinforced doors (FUERZA), the
temple's glyph door (LEER), deep roots in the lower town (CARGA) and two climbs only the wall jump makes (TREPAR, from
La Cornisa): the tower (R7, a fragment) and the roof of the Last Sentinel (R9, the fourth memory). From R9 the lift
(K8) goes up to La Cornisa: the shortcut home.

Usage: python3 tools/design/salas_ruinas.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

ARRIVE = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS", "AGUA", "LANZAR",
          "CARGA", "FUERZA"}
CLIMB = ARRIVE | {"TREPAR"}

# ---------------------------------------------------------------- R1: the town gates
r = Room("R1", "Puertas del pueblo", 40, 20)
cave(r, 1, 4, 38, 17, top=3, bottom=0, seed=41)
r.carve(1, 15, 38, 17)
r.put(20, 17, "d")                                       # a centinela guarding the gates
r.fill(34, 1, 35, 17, "F")                              # the town gate, reinforced
r.door_side("L", 15, 17, "1").door_side("R", 15, 17, "2")
r.save({"1": "L8.2", "2": "R2.1"}, mapxy=(21, 12),
       note="Las puertas del pueblo de piedra, tras la compuerta de la Serpiente. La puerta del pueblo está "
            "reforzada (FUERZA).")

# ---------------------------------------------------------------- R2: the main street (and the tower's foot)
r = Room("R2", "Calle mayor", 90, 14)
cave(r, 1, 2, 88, 12, top=2, bottom=0, seed=42)
r.carve(1, 10, 88, 12)
r.put(30, 12, "d").put(62, 12, "d")                     # two centinelas patrolling the street, apart
r.fill(40, 1, 43, 8).fill(48, 1, 51, 8).carve(44, 0, 47, 9).door_side("T", 44, 47, "3")       # up into the tower: a sheer shaft (R7)
# roadmap 0y: the tower's walls come one row lower (3 rows of street under them, the body is 2.3 m). With the 0ah grip
# (only after falling 0.1 s) a floor jump left the body's top 0.2 m into the old walls: no grip to start the climb from.
r.fill(40, 9, 43, 9).fill(48, 9, 51, 9)
r.door_side("L", 10, 12, "1").door_side("R", 10, 12, "2")
r.door_side("B", 76, 79, "4")                            # down the old steps to the temple
r.save({"1": "R1.2", "2": "R3.1", "3": "R7.1", "4": "R4.1"}, rastros=[dict(id="15", x=84, row=12)], mapxy=(22, 12),
       note="Calle larga de casas de piedra. En medio se abre el pie de la torre (solo se sube trepando por las "
            "paredes). Al fondo, escaleras hundidas bajan al templo. Dos centinelas.")

# ---------------------------------------------------------------- R3: the hanging houses (a side loop)
r = Room("R3", "Casas colgantes", 40, 36)
r.carve(1, 1, 38, 34)
for i, y in enumerate(range(30, 4, -5)):
    x = 4 if i % 2 == 0 else 22
    r.fill(x, y, x + 12, y)
r.fill(6, 1, 7, 34, "v")
r.put(28, 24, "d")                                       # a centinela on a house roof
r.put(28, 4, "K")
r.door_side("L", 32, 34, "1")
r.save({"1": "R2.2"}, gives=["VETA:brasa"], mapxy=(24, 11),
       note="Casas colgadas de la pared una sobre otra; arriba del todo, en la última, una veta. Un centinela guarda un tejado.")

# ---------------------------------------------------------------- R7: the tower (TREPAR)
r = Room("R7", "Torre", 14, 60)
r.carve(1, 1, 12, 58).door_side("B", 4, 7, "1")
r.fill(1, 6, 5, 6).put(3, 5, "K")
# roadmap 0z: a perch at mid-height, a broken floor beam left in the left wall, its stub thicker at the wall (a breather
# on the way up; 26 rows from the floor and 26 from the top landing, so the tower is still climbed only wall to wall:
# TREPAR). On the left, not the right: the validator's climb goes up the right wall, and a beam there capped it.
r.fill(1, 32, 4, 32).fill(1, 33, 2, 33)
r.save({"1": "R2.3"}, gives=["FRAGMENTO"], mapxy=(23, 9), decor=[dict(kind="torre", x=6, row=30)],
       note="Torre hueca: sin asideros, solo se sube saltando de pared en pared; a media altura, un posadero (una "
            "viga rota del suelo de un piso) para respirar. Arriba, un fragmento.")

# ---------------------------------------------------------------- R4: the temple (glyph door)
r = Room("R4", "Templo", 50, 30)
cave(r, 1, 4, 48, 27, top=4, bottom=0, seed=44)
r.carve(1, 24, 48, 27)
r.carve(24, 0, 27, 4).fill(25, 1, 26, 24, "v").door_side("T", 24, 27, "1")
r.carve(13, 24, 14, 27, "L")                             # the temple's inner door: glyphs (LEER)
r.fill(40, 1, 41, 27, "D")                              # deep roots over the way down to the plaza
r.door_side("L", 25, 27, "2").door_side("R", 25, 27, "3")
r.put(36, 27, "d")                                       # a centinela guarding the nave, back from where the roof door drops you
r.save({"1": "R2.4", "2": "R5.1", "3": "R6.1"}, rastros=[dict(id="16", x=29, row=27)], light=True, mapxy=(23, 13),
       note="Templo del pueblo de piedra. Una puerta de glifos al oeste (la cisterna); raíces profundas al este "
            "(la plaza, CARGA). Un centinela en la nave.")

# ---------------------------------------------------------------- R5: the cistern (behind the glyphs)
r = Room("R5", "Cisterna", 30, 40)
r.carve(1, 1, 28, 38).door_side("R", 2, 4, "1")
r.fill(18, 5, 28, 5)
r.carve(1, 26, 28, 38, "~")
r.fill(10, 1, 11, 25, "v")
r.put(14, 38, "K")
# Roadmap 0z (2026-12-07, "añadir enemigos"): two of the cistern's old service galleries, each with its guard, placed
# on the way down. The right one lies under the door's ledge: the golem drops onto it, behind or onto its centinela
# (the way to beat one). The left one stands beside the chain halfway down: its centinela walks to the end and kicks
# at the golem on the chain, so the descent asks to time it or drop past. In the flooded bottom an eel lives in a hole
# by the fragment's altar (a cistern is still water; docs/enemigos.md: other zones' enemies only where they fit).
r.fill(19, 14, 28, 14)                                   # the right gallery, under the door's ledge
r.fill(1, 19, 7, 19)                                     # the left gallery, by the chain
r.put(23, 13, "d").put(3, 18, "d")                       # a centinela on each
r.put(20, 38, "y")                                       # an eel in its hole on the floor, by the altar
r.save({"1": "R4.2"}, gives=["FRAGMENTO"], mapxy=(22, 13), scene="pozo",  # salas-flojas-6: back.shaft@pozo
       note="Cisterna del pueblo, inundada; en el fondo, un fragmento. Dos galerías de servicio con un centinela "
            "cada una (a la derecha bajo la repisa de la puerta; a la izquierda junto a la cadena) y una anguila en "
            "un agujero junto al altar.")

# ---------------------------------------------------------------- R6: the plaza of the balconies (salas-repetitivas.md P9)
# Not R1 again (open nave, reinforced wall floor to ceiling, sentinels on the floor): a square with heights. In the
# middle the fountain, deep clean water with a drowned mushroom that throws the golem up between the two balconies
# (and a stair of fallen blocks up to the left one). The balconies run the whole square 4 m over the floor, open over the
# fountain; a sentinel patrols under each: their front bounces punches, so the way to beat them is to drop on them from
# the balcony, behind. The workshop's shutter (FUERZA) stands in a raised portico at the end of the right balcony.
r = Room("R6", "La plaza de los balcones", 70, 22)
cave(r, 1, 4, 68, 18, top=3, bottom=0, seed=46)
r.carve(1, 11, 68, 18)                                   # room over the balconies and under them
r.fill(5, 17, 7, 18).fill(8, 15, 9, 18).fill(10, 17, 11, 18)   # fallen blocks: a stair up to the left balcony, climbed
                                                         # from the door or from under the balcony (never a trap)
r.fill(12, 14, 32, 14)                                   # the left balcony
r.fill(37, 14, 68, 14)                                   # the right balcony (the fountain open between them)
r.fill(57, 1, 68, 9)                                     # the portico's roof...
r.fill(62, 10, 63, 13, "F")                              # ...and the workshop's shutter under it (FUERZA)
r.put(31, 18, "#").put(38, 18, "#")                      # the fountain's rim
r.carve(32, 18, 37, 20, "~")                             # its basin, deep clean water (AGUA)
r.put(34, 20, "m").put(35, 20, "m")                      # the drowned mushroom: up between the balconies (LD5)
r.put(22, 18, "d").put(52, 18, "d")                      # a centinela under each balcony
r.door_side("L", 16, 18, "1").door_side("R", 11, 13, "2")
r.save({"1": "R4.3", "2": "R8.1"}, mapxy=(27, 13), decor=[dict(kind="mural", x=20, row=13)],
       accept={"seta-sin-uso": "la seta de la fuente es el atajo del suelo a los balcones (y la subida tras caer sobre "
                               "un centinela del lado derecho); la escalera de bloques llega a las mismas celdas, más lejos"},
       note="La plaza de los balcones: la fuente en el centro (agua honda y una seta sumergida que lanza entre los dos "
            "balcones), una escalera de bloques caídos al balcón izquierdo y la persiana del taller (FUERZA) en un "
            "pórtico alto al final del balcón derecho. Un centinela bajo cada balcón: se les cae por detrás desde arriba.")

# ---------------------------------------------------------------- R8: the workshop (the climb to the Sentinel)
# Roadmap 0y (2026-12-07, "súper vacía, rehazla"): the small golems' workshop, three storeys climbed with TREPAR, each
# with its own climb and its own guard. Ground floor (the forge): a centinela patrols the floor and an escoria sits in
# its middle; the first shaft rises on the right, between the outer wall and the mezzanine's lintel (walk under it).
# Mezzanine: the first floor, a centinela on its walkway; the second shaft goes up on the left, between the outer wall
# and the upper floor's hanging end. Upper floor: a low gallery under the masonry of the roof, an escoria on its floor,
# and on the right, raised one step under the hatch's buttress, an empty alcove with a glyph panel: the breather. Last,
# the chimney between the roof masonry and the buttress, wall to wall up to the landing under the hatch. The three
# climbs are 4 m wide (like K6 and R2's tower foot), so they chain wall jump to wall jump.
# Without TREPAR nothing above the ground floor is reached (zone_checks): the hatch stays the wall jump's.
r = Room("R8", "Taller", 30, 40)
r.carve(1, 1, 28, 38)
r.fill(1, 1, 15, 10).fill(1, 11, 12, 12).fill(13, 11, 15, 16).put(15, 17, "#")   # the roof masonry and its pier
r.fill(20, 4, 28, 7).fill(21, 8, 28, 8).fill(22, 9, 28, 9)       # the hatch's buttress (its top is the landing)
r.fill(23, 20, 28, 20)                                           # the alcove's step under the buttress: the breather
r.fill(5, 21, 28, 22).fill(5, 23, 7, 25).fill(5, 26, 6, 26)       # the upper floor and its hanging end
r.fill(1, 31, 24, 32).fill(19, 33, 24, 33).fill(20, 34, 24, 34).fill(21, 35, 24, 35)   # the mezzanine floor, its lintel
                                                         # (a straight face on the shaft side: the wall jump grips it;
                                                         # the three climbs are 4 m wide, wall jump to wall jump)
r.fill(16, 30, 19, 30).fill(17, 29, 18, 29)                      # a workbench on the mezzanine, stepped
r.carve(24, 0, 27, 3).fill(28, 1, 28, 3)                         # the hatch over the landing, its jamb to climb
r.carve(20, 4, 21, 4)       # a notch in the landing's lip (roadmap 0y): under the 3-row vault the feet had a 0.7 m window
                            # to clear the lip off a wall jump; now 1.7 m, and the landing steps up one row from the notch
r.door_side("L", 36, 38, "1").door_side("T", 24, 27, "2")
r.put(8, 38, "d")                                                # ground floor: a centinela patrols the forge floor
r.put(17, 38, "x")                                               # an escoria in the middle of the forge floor
r.put(14, 30, "d")                                               # mezzanine: a centinela on the walkway
r.put(11, 20, "x")                                               # upper gallery: an escoria on its floor
r.save({"1": "R6.2", "2": "R9.1"}, mapxy=(29, 12), light=True,
       decor=[dict(kind="torre", x=14, row=30), dict(kind="mural", x=26, row=19), dict(kind="mural", x=4, row=30)],
       note="Taller de los gólems pequeños, tres pisos que se suben trepando. Abajo, la forja: un centinela y una "
            "escoria; el primer pozo sube a la derecha, tras el dintel del entresuelo. En el entresuelo, otro "
            "centinela; el segundo pozo sube a la izquierda. Arriba, una galería baja con una escoria y, bajo el "
            "contrafuerte, un nicho con un panel de glifos para respirar. Al final, la chimenea entre la mampostería "
            "del techo y el contrafuerte, de pared a pared, hasta el rellano de la trampilla.")

# ---------------------------------------------------------------- R9: the Last Sentinel (boss, MEMORIA_4)
r = Room("R9", "Último Centinela", 60, 34)
cave(r, 1, 4, 58, 30, top=4, bottom=0, seed=49)
r.carve(1, 26, 58, 30)
r.carve(20, 31, 23, 33).door_side("B", 20, 23, "1")
r.fill(18, 31, 25, 31).carve(20, 31, 23, 31)
r.put(40, 30, "B")
r.put(43, 30, "K")                                      # the altar (0k): on the floor between the two pillar spots
r.carve(52, 0, 55, 6).fill(53, 1, 54, 30, "v").door_side("T", 52, 55, "2")
r.save({"1": "R8.2", "2": "K8.2"}, gives=["MEMORIA_4"], boss=True, mapxy=(29, 10),
       note="Jefe de las Ruinas (provisional: el gólem guardián). Da el cuarto recuerdo. Por la pared del fondo, "
            "una cadena sube al ascensor de La Cornisa (K8): atajo de vuelta.")


def zone_checks():
    found, lines = [], []

    def walk(keys, start):
        seen, doors, todo = set(), set(), [start]
        while todo:
            rid, door = todo.pop()
            if (rid, door) in seen or rid not in ROOMS:
                continue
            seen.add((rid, door))
            for d in analyse(rid, keys).get(door, ([], []))[0]:
                doors.add((rid, d))
                e = next(x for x in ROOMS[rid]["exits"] if x["door"] == d)
                todo.append((e["to"], e["toDoor"]))
        return doors

    def expect(cond, rid, text):
        if not cond:
            found.append((rid, "llaves-de-zona", text))
        lines.append(f"  {'ok ' if cond else 'MAL'} {rid}: {text}")

    d = walk(ARRIVE, ("R1", "1"))
    expect(("R6", "2") in d, "R6", "sin TREPAR se llega al taller")
    expect(("R2", "3") not in d and ("R8", "2") not in d, "R8", "la torre y la trampilla piden TREPAR")
    c = walk(CLIMB, ("R1", "1"))
    expect(("R9", "2") in c, "R9", "con TREPAR se llega al Centinela y al ascensor de La Cornisa")
    expect(("R7", "1") in c, "R7", "con TREPAR se sube la torre")
    expect(("R1", "1") in walk(CLIMB, ("R9", "2")), "R1", "del ascensor se vuelve a los Lagos")
    return found, lines


def main():
    plan = [(rid, ARRIVE) for rid in ROOMS] + [(rid, CLIMB) for rid in ("R2", "R7", "R8", "R9")]
    extra, lines = zone_checks()
    print("Llaves de zona")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "R", "Ruinas del gigante", "Assets/Nucleo/Data/Zones/ruinas.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
