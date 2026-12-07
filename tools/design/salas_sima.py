#!/usr/bin/env python3
"""La Sima (world C, design/mapa/mundo-c.html; blockout). A tall, thin crack down the west of the map, from under La
Grieta (G3) past the Bosque to Aguas muertas. Found from the Bosque: its rest room (B13) opens west into the low vault
(S6). Without SETAS the giant only reaches the bottom half (S5, S3's foot, S4, S7); with SETAS it climbs the echo crack
(S3) to the hanging roots (S2) and the mouth (S1), where a cracked wall opens a shortcut back to G3 (and the friend).
The pool at the bottom (S7) needs AGUA: a second way down to Aguas muertas.

Usage: python3 tools/design/salas_sima.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave, sketch  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

EARLY = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON"}
SETAS = EARLY | {"SETAS"}
WATER = SETAS | {"AGUA"}

# ---------------------------------------------------------------- S1: the mouth (under G3)
r = Room("S1", "Boca de la sima", 14, 40)
r.carve(1, 1, 12, 38).door_side("R", 2, 4, "1").door_side("B", 4, 8, "2")
r.fill(9, 1, 12, 1).fill(10, 2, 12, 4, "k")              # the cracked wall: punched from inside, a shortcut to G3
r.fill(9, 5, 12, 5)                                      # the sill in front of it
r.fill(3, 1, 4, 37, "v")                                 # roots the whole height
for y in (12, 20, 28):
    r.fill(8, y, 12, y)                                  # ledges off the roots
r.put(11, 21, "s")                                       # roadmap 0z: a root bat under the middle ledge, out by the wall
r.save({"1": "G3.4", "2": "S2.1"}, rastros=[dict(id="11", x=11, row=11)], gives=["MURO:S1"], mapxy=(-2, 4), scene="pozo",  # salas-flojas-6: back.shaft@pozo
       note="Pozo bajo G3. Arriba, una pared agrietada que solo se ve desde aquí: atajo Bosque → Grieta. Un "
            "murciélago bajo la repisa del medio.")

# ---------------------------------------------------------------- S2: hanging roots over a void
r = Room("S2", "Raíces colgantes", 60, 18)
cave(r, 1, 1, 58, 16, top=2, bottom=1, seed=21)
r.carve(4, 0, 8, 2).door_side("T", 4, 8, "1")
r.fill(1, 6, 10, 6)                                      # the landing under the mouth
r.fill(5, 0, 6, 5, "v")                                  # roots down from the mouth to the landing
for x in (15, 21, 27, 33, 39, 45):
    r.fill(x, 1, x + 1, 15, "v")                         # roots from the vault to the floor, climbed one after another
r.fill(50, 6, 58, 6).fill(48, 11, 50, 11).put(49, 10, "K")   # a ledge low under the last root: a memory shard
r.door_side("R", 3, 5, "2")
r.put(30, 13, "o").put(37, 2, "s")                     # a moth below, a root bat hanging between two roots
r.save({"1": "S1.2", "2": "S3.1"}, rastros=[dict(id="12", x=9, row=5)], gives=["FRAGMENTO"], mapxy=(-2, 6),
       note="Bóveda ancha: raíces del techo al suelo, se cruza de una en una. Una polilla abajo y un murciélago de raíz colgado entre dos raíces.")

# ---------------------------------------------------------------- S3: the crack that sings (salas-repetitivas.md P11)
# Three stretches, three rules, instead of eleven equal steps. (1) Foot: three mushrooms in zigzag. (2) Middle, seen whole
# in one frame: the mushroom at the back of an overhanging shelf launches to a short wall of roots; from the roots a jump
# down onto the next mushroom, which throws the golem into (3) the throat: a narrow slot between two rock masses, three
# mushrooms in a row up it (no stopping) and, at its mouth, two root bats under the vault that wake as it comes out. A
# niche under the throat's floor keeps a glyph mural (the echo of the town). Up needs SETAS; down is a walk and a drop.
r = Room("S3", "La grieta que canta", 14, 56)
sketch(r, [
    "##############",   # 0
    "##############",
    "##############",
    "##############",
    "##############",
    "##############",   # 5  the vault over the throat's mouth
    "#....s...s...#",   # 6  two root bats
    "#............#",
    "#............#",
    "1............#",   # 9  door to S2 (rows 9-11), on the top of the left mass
    "1............#",
    "1............#",
    "####.....#####",   # 12 the throat: cols 4-8 between the two masses
    "####.....#####",
    "####.....#####",
    "####.....#####",
    "####mm...#####",   # 16 third mushroom of the throat
    "######...#####",
    "####.....#####",
    "####.....#####",
    "####.....#####",   # 20
    "####...mm#####",   # 21 second
    "####...#######",
    "####.....#####",
    "####.....#####",
    "####.....#####",
    "####mm...#####",   # 26 first, on the throat's floor
    "#######....vv#",   # 27 the roots hang from the right mass
    "#..........vv#",   # 28 the mural niche under the throat's floor (cols 1-6)
    "#..........vv#",
    "#..........vv#",   # 30
    "#......mm..vv#",   # 31 the mushroom the roots jump down to
    "#########..vv#",   # 32
    "#..........vv#",
    "#............#",   # 34 the roots end out of a jump's reach from the shelf: only its mushroom gets there
    "#............#",   # 35
    "#............#",
    "#............#",
    "#............#",
    "#..........mm#",   # 39 the mushroom at the back of the overhang
    "#.....########",   # 40 the overhanging shelf
    "#............#",
    "#............#",
    "#............#",
    "#.mm.........#",   # 44
    "######.......#",   # 45
    "#............#",
    "#............#",
    "#............#",
    "#......mm....#",   # 49
    "#......#######",   # 50
    "#............#",
    "3............2",   # 52 doors to S4 (left) and S5 (right)
    "3............2",
    "3....mm......2",   # 54 the floor mushroom
    "##############",
])
r.save({"1": "S2.2", "2": "S5.1", "3": "S4.1"}, mapxy=(2, 6), scene="pozo",  # salas-flojas-6: back.shaft@pozo
       decor=[dict(kind="mural", x=3, row=31)],
       note="La grieta que canta: tres tramos con tres reglas. Abajo, tres setas en zigzag; en medio, la seta del fondo "
            "de un voladizo lanza a una pared de raíces y de las raíces se salta a otra seta; arriba, la garganta: tres "
            "setas seguidas entre dos masas de roca y, a la salida, dos murciélagos de raíz. En el hueco bajo la "
            "garganta, un mural del pueblo. Subir pide SETAS; bajar se hace cayendo.")

# ---------------------------------------------------------------- S4: the root nest
r = Room("S4", "Nido de raíz", 46, 20)
cave(r, 1, 3, 44, 18, top=3, bottom=1, seed=24)
r.carve(36, 15, 44, 18).door_side("R", 16, 18, "1")
r.put(18, 5, "s").put(27, 5, "s")                      # root bats hanging from the low vault of the nest
r.carve(6, 18, 9, 19).door_side("B", 6, 9, "2")
r.save({"1": "S3.3", "2": "S7.1"}, mapxy=(1, 8),
       note="Cámara del enemigo propio de La Sima: dos murciélagos de raíz cuelgan del techo bajo.")

# ---------------------------------------------------------------- S5: the bridge that does not hold (salas-repetitivas.md P7)
# The root bridge gives under the golem: three rotten stretches of dry root (a stomp breaks them) and one stretch
# broken for good, crossed by two roots hanging from the vault (each one cell from its edge of the bridge: the game's
# jumps fall shorter than the validator's). Under the bridge, the thorn pit with safe knots of root, one under each
# rotten stretch and one at the foot of the roots; with the Pisotón the thorns are a way (bounce over them, pisoton.md
# 3.4) to the roots, which climb back to the bridge. Optional: the bridge and its roots need
# no stomp (R4: the Sima is always reached with the Pisotón, and still no pogo is required).
r = Room("S5", "El puente que no aguanta", 122, 18)
BR, PIT = 8, 16                                          # the bridge's surface row, the pit's floor row
r.carve(1, 2, 120, PIT - 1)
for x0, x1 in ((9, 14), (38, 41), (61, 63), (100, 104)):
    r.fill(x0, 2, x1, 2)                                 # knots of root in the vault
r.fill(1, BR, 12, PIT).fill(109, BR, 120, PIT)           # the two banks
r.fill(13, BR, 66, BR + 1).fill(75, BR, 108, BR + 1)     # the root bridge, broken between 67 and 74
for x0 in (30, 55, 88):
    r.fill(x0, BR, x0 + 2, BR + 1, "p")                  # rotten stretches: a stomp breaks them
r.carve(13, PIT - 1, 108, PIT - 1, "X")                  # thorns over the pit floor...
for x0, x1 in ((27, 35), (52, 60), (67, 74), (85, 93)):
    r.carve(x0, PIT - 1, x1, PIT - 1, "#")               # ...but for knots of root: under each rotten stretch, and at
                                                         # the foot of the second hanging root
r.fill(68, 2, 69, PIT - 2, "v")                          # two roots over the broken stretch, from the vault down to
r.fill(72, 2, 73, PIT - 2, "v")                          # the pit: crossed one to the other, and the way back up
r.put(45, 3, "s").put(96, BR - 1, "e")
r.door_side("L", BR - 3, BR - 1, "1").door_side("R", BR - 3, BR - 1, "2")
r.save({"1": "S3.2", "2": "S6.1"}, mapxy=(3, 8),
       note="El puente que no aguanta: la raíz-puente cede (tres tramos podridos que rompe el pisotón) y un tramo está "
            "roto de verdad; se cruza por dos raíces que cuelgan de la bóveda hasta el foso. Abajo, el foso de espinas "
            "con nudos de raíz: con el pisotón se rebota sobre las espinas hasta las raíces, que suben al puente.")

# ---------------------------------------------------------------- S6: the low vault (into B13)
r = Room("S6", "Bóveda baja", 68, 14)
cave(r, 1, 2, 66, 12, top=2, bottom=1, seed=26)
r.carve(1, 2, 6, 5).door_side("L", 3, 5, "1").fill(1, 6, 6, 6).fill(7, 1, 8, 11, "v")
r.carve(60, 8, 66, 12).door_side("R", 10, 12, "2")
r.put(34, 11, "q")
r.save({"1": "S5.2", "2": "B13.2"}, mapxy=(6, 8),
       note="Entra al Bosque por el refugio B13: así se descubre La Sima, desde el Bosque.")

# ---------------------------------------------------------------- S7: the bottom (murky pool down to Aguas muertas)
r = Room("S7", "Fondo de la sima", 24, 32)
r.carve(1, 1, 22, 30).door_side("T", 6, 9, "1")
r.fill(1, 6, 7, 6).fill(14, 14, 22, 14).fill(1, 22, 7, 22)    # ledges down
r.fill(8, 1, 9, 25, "v")              # roots back up to the door, right under it (the climb centres the body on them)
r.put(5, 7, "s").put(19, 15, "s")     # roadmap 0z: root bats under two ledges, one each side, at different depths
r.carve(1, 26, 22, 26, "w").carve(1, 27, 22, 30, "~")
r.door_side("B", 10, 13, "2")
r.save({"1": "S4.2", "2": "M1.3"}, mapxy=(1, 9), scene="pozo",  # salas-flojas-6: back.shaft@pozo
       note="Poza de agua turbia que baja a Aguas muertas (AGUA). Murciélagos bajo dos repisas.")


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
                todo.append((e["to"], e["toDoor"]) if "toDoor" in e else tuple(e["to"].split(".")))
        return doors

    def expect(cond, rid, text):
        if not cond:
            found.append((rid, "llaves-de-zona", text))
        lines.append(f"  {'ok ' if cond else 'MAL'} {rid}: {text}")

    early = walk(EARLY, ("S6", "2"))
    expect(("S4", "2") in early and ("S1", "1") not in early, "S3",
           "desde B13 sin SETAS: la mitad baja, no la boca")
    d = walk(SETAS, ("S6", "2"))
    expect(("S1", "1") in d, "S1", "con SETAS se sube hasta la pared agrietada (atajo a G3)")
    expect(("S7", "2") not in d, "S7", "la poza pide AGUA")
    w = walk(WATER, ("S6", "2"))
    expect(("S7", "2") in w, "S7", "con AGUA se baja a Aguas muertas")
    return found, lines


def main():
    plan = [(rid, SETAS) for rid in ROOMS] + [("S3", EARLY), ("S7", WATER)]
    extra, lines = zone_checks()
    print("Llaves de zona")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "S", "La Sima", "Assets/Nucleo/Data/Zones/sima.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
