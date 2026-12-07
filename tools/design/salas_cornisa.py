#!/usr/bin/env python3
"""La Cornisa (world C, design/mapa/mundo-c.html; blockout). The east cliff under the open sky, from the Mirador (G12,
behind its reinforced wall: FUERZA, from the Serpent of the Lagos) along long, thin ledges to the Wind Tower (K6), where
the relic of the wall jump waits (TREPAR). On the way: the hermitage (K2, a rest), the broken bridge (K4) with a drop
into the Hornos (F9), the ledge over the Well (K5) with its seal (H1: the four memories). Under the tower, a stone lift
(PURIFICAR) and the wind ledges lead down to the Ruinas (K8 -> R9, built with the Ruinas).

Usage: python3 tools/design/salas_cornisa.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave, sketch  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

BASE = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS", "AGUA", "LANZAR", "CARGA",
        "FUERZA"}
AFTER = BASE | {"TREPAR"}
END = AFTER | {"SELLO"}


def ledge(r, x0, x1, floor, seed):
    """A cliff path open to the sky: a floor that wanders one row, air above it to the top of the room."""
    cave(r, x0, 1, x1, floor, top=0, bottom=1, seed=seed)


# ---------------------------------------------------------------- K1: out into the void
r = Room("K1", "Salida al vacío", 120, 10)
ledge(r, 1, 118, 8, 31)
r.carve(1, 6, 4, 8).door_side("L", 6, 8, "1")
r.carve(60, 9, 64, 9, "X").fill(60, 9, 64, 9)
r.put(80, 7, "o")
r.put(58, 2, "W")                                        # the first cliff wyvern, high over the sunken stretch
# A rock outcrop the path climbs over (roadmap 0z): a ragged crag, not a step block; each side rises a row at a time
# (a 2-row jump), its crown leaning east. From its top the wyvern's sky opens; walking round it is not possible.
r.fill(26, 7, 37, 7).fill(28, 6, 36, 6).fill(30, 5, 35, 5).fill(32, 4, 34, 4)
r.door_side("R", 5, 7, "2")
r.save({"1": "G12.2", "2": "K2.1"}, sky=True, mapxy=(13, 0), scene="risco",
       note="Desde el Mirador (G12), una cornisa al aire libre: el primer cielo desde el Pueblo. Un afloramiento de "
            "roca que se sube, un draco alto sobre el tramo hundido y una polilla.")

# ---------------------------------------------------------------- K2: the hermitage (rest)
r = Room("K2", "Ermita del ascensor", 30, 16)
cave(r, 1, 3, 28, 13, top=2, bottom=0, seed=32)
r.carve(1, 11, 28, 13)
r.put(14, 13, "S")
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
# A rock-cut hermitage of the stone people (scene "ermita", Biomes/cornisa.json): carved back wall and columns, fallen
# masonry, and two narrow windows whose dusk light leans in over the rest stone.
r.save({"1": "K1.2", "2": "K3.1"}, rastros=[dict(id="14", x=22, row=13)], light=True, mapxy=(16, 0), scene="ermita", decor=[dict(kind="ventanas", x=14, row=7)],
       note="Ermita del pueblo de piedra excavada en el acantilado: descanso. Por la ventana se ve el Pozo a lo lejos.")

# ---------------------------------------------------------------- K3: the crumbling ledge (salas-repetitivas.md P5)
# Not one more flat ledge (K1 and K5 are): the cliff path is broken in two heights and the golem picks one. Above, the
# crumbling lip open to the sky: pieces of ledge over short gaps, a crag climbed with a mushroom (the wyvern hunts over
# it; sheer towards door 1, a scree slope on the other side) and the window, a wide break where the ledge fell and the
# valley shows below. Under the lip, hugging the cliff, a low path out of the wind (a beetle in the window). Down: the
# dry-root stretches of the lip give way to a stomp, or the window drops. Back up: a mushroom at the foot of the first
# gap and one at each side of the window. Both doors are on the lip. From door 1 the crag is climbed only with its
# mushroom; from door 2 its scree slope walks up. K3 is the only Cornisa room with two heights (K1, K5: one ledge).
r = Room("K3", "La cornisa que se desmorona", 180, 18)
U, LO = 9, 14                                            # the lip's surface row and the low path's floor row
r.carve(1, 1, 178, LO - 1)                               # sky over the lip, the low path under it
r.fill(1, U, 13, LO - 1)                                 # the cliff by door 1
r.fill(14, U, 49, U + 1).fill(53, U, 86, U + 1)          # the lip: a slab with the low path under it
r.fill(84, U, 86, LO - 1)                                # a buttress where the lip breaks: the low path ends here
r.fill(101, U, 178, U + 1).fill(131, U, 178, LO - 1)     # past the window the lip again, solid cliff to door 2
r.fill(22, U - 1, 24, U - 1)                             # a fallen stone on the lip
for y, x1 in ((4, 66), (5, 68), (6, 70), (7, 72), (8, 74)):
    r.fill(63, y, x1, y)                                 # the crag: sheer towards door 1, a scree slope down the other side
r.fill(146, U - 2, 148, U - 1).fill(145, U - 1, 149, U - 1)               # a cairn of the stone people
for x0 in (30, 78, 117):
    r.fill(x0, U, x0 + 2, U + 1, "p")                    # dry root in the lip: a stomp breaks it, down to the low path
r.put(51, LO - 1, "m").put(52, LO - 1, "m")              # the low path's way back up, at the foot of the first gap
r.put(87, LO - 1, "m").put(88, LO - 1, "m")              # the window: a mushroom up to each side
r.put(99, LO - 1, "m").put(100, LO - 1, "m")
r.put(60, U - 1, "m").put(61, U - 1, "m")                # the mushroom up the crag
# salas-repetitivas.md § 3 (N1): the way up to the giant's seat (K9) is a choice, not the path. A shelf of rock juts
# out of the sky left of the crag, one row lower than its top and clear of the crag mushroom's column, so the walk from
# door 1 to door 2 never touches it: the golem reaches it on purpose, drifting left off the crag mushroom's bounce or
# dropping off the crag top. Its mushroom sits at the far end (landing on the shelf does not launch), under door 3.
r.fill(51, U - 4, 57, U - 4)                             # the shelf (row 5: the lip's walk, rows 6-8, passes under it)
r.put(51, U - 5, "m").put(52, U - 5, "m")                # its mushroom, at the far end from the crag
r.door_side("T", 50, 53, "3")                            # launches up past the lip of the vault to the giant's seat (K9)
r.put(36, 3, "o").put(80, 1, "W").put(93, LO - 1, "q")
r.door_side("L", U - 3, U - 1, "1").door_side("R", U - 3, U - 1, "2")
r.save({"1": "K2.2", "2": "K4.1", "3": "K9.1"}, rastros=[dict(id="13", x=160, row=8)], sky=True, mapxy=(17, 0), scene="llano",
       accept={"seta-sin-uso": "la seta del primer hueco es la salida del camino bajo (se entra pisoteando la raíz "
                               "seca): sin ella se llega a las mismas celdas, pero no se vuelve"},
       note="La cornisa que se desmorona: arriba, el borde roto al aire (huecos cortos, un risco que se sube con una "
            "seta y donde caza el draco, y la ventana donde se cayó la cornisa y se ve el valle); debajo, pegado a la "
            "pared, un camino bajo al abrigo (un escarabajo). El pisotón rompe los tramos de raíz seca del borde y baja; "
            "una seta al pie de cada hueco devuelve arriba.")

# ---------------------------------------------------------------- K9: the giant's seat (optional, no reward)
# salas-repetitivas.md § 3, N1 "El asiento del gigante": above K3, by the mushroom on top of the crag. The summit of La
# Cornisa: a rock shaped like a seat at the edge of the cliff, the world far below (decor "vista": the back of the room
# falls away). Pressing down at the seat the golem sits and the camera eases up toward the view (RoomDef.seat,
# ZoneGame.Asiento.cs). No enemies, no reward, nothing to collect.
r = Room("K9", "El asiento del gigante", 44, 22)
r.carve(1, 1, 42, 20)
r.fill(1, 14, 7, 20).fill(8, 17, 9, 20).fill(10, 19, 10, 20)    # the summit's rock, stepping down from the vault side
r.fill(29, 19, 32, 20)                                           # the seat: a bench of rock...
r.fill(33, 15, 34, 20).fill(35, 17, 35, 20)                      # ...and its back, a worn boulder
r.door_side("B", 13, 16, "1")
r.save({"1": "K3.3"}, sky=True, mapxy=(18, -1), decor=[dict(kind="vista", x=24, row=20)],
       seat=dict(x=31, row=18, curl=0.5, viewX=5.0, viewY=2.5, viewTime=2.5, verb="sit"),
       note="El asiento del gigante: la cima de La Cornisa, una roca con forma de asiento al borde del acantilado. "
            "Pulsando abajo en ella el gólem se sienta y la cámara se abre hacia el mundo, abajo. Sin enemigos ni premio.")

# ---------------------------------------------------------------- K4: the broken bridge (and the drop into the Hornos)
r = Room("K4", "Puente roto", 60, 18)
r.carve(1, 1, 58, 16)
r.fill(1, 9, 20, 16)                                     # the near end of the bridge
r.fill(25, 9, 31, 16).put(30, 8, "m").put(31, 8, "m")    # a pier left standing, a mushroom on it
r.fill(32, 10, 34, 16)                                   # (a shallow dip, not a pit)
r.fill(35, 5, 58, 16)                                    # the far end, higher: only the mushroom reaches it
r.carve(21, 9, 24, 17).door_side("B", 21, 24, "3")       # the gap falls into the Hornos (F9)
r.door_side("L", 6, 8, "1").door_side("R", 2, 4, "2")
# roadmap 0z: a rock outcrop on the near end (climbed a row at a time, its crown off-centre) to look over the gap, a
# wyvern high over the gap (it stoops while the golem lines up the mushroom jump) and a thorn sprout on the far end,
# back from the landing, spitting at whoever comes over the bridge.
r.fill(8, 8, 15, 8).fill(10, 7, 14, 7).fill(11, 6, 12, 6)
r.put(22, 2, "W").put(50, 4, "b")
r.save({"1": "K3.2", "2": "K5.1", "3": "F9.2"}, sky=True, mapxy=(21, 0),
       note="El puente se rompió: se salta con la seta del borde, con un draco alto sobre el hueco y un brote "
            "espinoso al otro lado. Un afloramiento de roca en el lado cercano. Caer por el hueco lleva a los Hornos (F9).")

# ---------------------------------------------------------------- K5: the ledge over the Well (the seal)
r = Room("K5", "Cornisa del pozo", 140, 12)
ledge(r, 1, 138, 8, 35)
r.put(30, 2, "W").put(60, 7, "e").put(100, 7, "q").put(113, 7, "d")     # a stone-people centinela still guarding the seal
r.fill(118, 7, 134, 8).carve(124, 7, 128, 11).fill(124, 8, 128, 8, "Q")   # the well mouth, closed by the seal
r.door_side("B", 124, 128, "3")
r.carve(135, 8, 138, 8)          # the path steps down to the door's sill: on row 8 the 2.3 m body hit its lintel
r.door_side("L", 6, 8, "1").door_side("R", 6, 8, "2")
r.save({"1": "K4.2", "2": "K6.1", "3": "H1.1"}, sky=True, mapxy=(23, 0), scene="collado",
       note="Termina en el brocal: el sello del Pozo en el suelo (se abre con los cuatro recuerdos). Una larva y un "
            "escarabajo en la cornisa; un centinela del pueblo de piedra sigue guardando el sello.")

# ---------------------------------------------------------------- K6: the tower without a stair (TREPAR; salas-repetitivas.md P2)
# The room that gives the wall jump teaches it. The ivy only reaches halfway down, to a landing; past it the stair is
# gone and the golem drops down the stairwell to the ground floor, where the relic waits by the lift's door (the way on
# to K7 needs no TREPAR). The way back up to K5 is the first climb between walls: the 4-wide stairwell from the lift's
# lintel to the landing, short and with floor under it, never thorns. Without TREPAR the ground floor still holds both
# the relic and the way out, so nobody is shut in.
r = Room("K6", "La torre sin escalera", 18, 70)
sketch(r, [
    "##################",   # 0
] + ["#.......vv.......#"] * 5 + [   # 1-5   door 1 (left, rows 3-5); the ivy from the vault
    "#######.vv.......#",   # 6     the landing by the door
] + ["#.......vv.......#"] * 7 + [   # 7-13
    "#.......vv....####",   # 14    a step left of the broken stair
] + ["#.......vv.......#"] * 15 + [   # 15-29
    "#.......vv....####",   # 30    another step of the broken stair
] + ["#.......vv.......#"] * 15 + [   # 31-45 the ivy ends on the landing
] + ["#############....#"] * 10 + [   # 46-55 the landing and the masonry under it; the stairwell on the right
] + ["#..........##....#"] * 3 + [   # 56-58 the ground floor; the stub of the stairwell's inner wall
] + ["#................#"] * 6 + [   # 59-64
    "#............#####",   # 65    the lift's lintel: the stairwell's first step up
] + ["#..............cc#"] * 3 + [   # 66-68 the lift's door, sealed by crust (door 2, right)
    "##################",   # 69
])
r.put(4, 68, "K")                                        # the relic, on the ground floor under a slit's light
r.door_side("L", 3, 5, "1").door_side("R", 66, 68, "2")
# Inside a ruined stone tower (scene "torre": its own slots in Biomes/cornisa.json): carved columns and a broken
# inner wall, the broken stair left on the steps, dusk light through the slits, and the stone people's glyph panels on
# the landing and behind the relic.
r.save({"1": "K5.2", "2": "K7.1"}, gives=["TREPAR"], mapxy=(27, 0), light=True, scene="torre",
       decor=[dict(kind="torre", x=9, row=35), dict(kind="mural", x=15, row=29), dict(kind="mural", x=4, row=45),
              dict(kind="mural", x=8, row=68)],
       note="La torre sin escalera: la hiedra solo baja hasta un rellano a media torre; de ahí se cae por el hueco de "
            "la escalera a la planta baja, donde está la reliquia del salto por paredes junto a la puerta del ascensor "
            "(costra). Volver a La Cornisa es la primera subida entre paredes, por el hueco de 4 de ancho.")

# ---------------------------------------------------------------- K7: the wind ledges
r = Room("K7", "Repisas del viento", 60, 14)
cave(r, 1, 2, 58, 12, top=2, bottom=1, seed=37)
r.carve(1, 9, 4, 12).door_side("L", 10, 12, "1")
r.fill(30, 2, 31, 12, "v")
r.put(44, 11, "b")
r.door_side("R", 9, 11, "2")
r.save({"1": "K6.2", "2": "K8.1"}, sky=True, mapxy=(28, 2),
       note="Repisas al viento bajo la torre. Un brote.")

# ---------------------------------------------------------------- K8: the counterweight lift (down to the Ruinas; P3)
# The lift is broken and the golem is the counterweight: the shaft is three rotten decks of dry root over four
# chambers, and the Pisotón breaks them one by one (each stays broken). In the chambers: a wyvern that came in by a
# slit, the fallen cage of the lift (a slanted heap), and at the bottom the hole over the Sentinel's roof (R9). Beside
# the shaft runs the counterweight's channel with its chain, from the bottom chamber to a sill by the door: the way up
# from R9 (the shortcut back), and a slow way down for whoever does not stomp.
r = Room("K8", "El ascensor de contrapeso", 16, 50)
sketch(r, [
    "################",   # 0
    "#.........##.vv#",   # 1   the counterweight's chain, from the vault
    "#............vv#",   # 2   door 1 (left, rows 2-4); the sill opens onto the channel
    "#............vv#",   # 3
    "#............vv#",   # 4
    "########..##.vv#",   # 5   the landing by the door, the gap down to the first deck, the sill
] + ["#.........##.vv#"] * 6 + [   # 6-11  chamber 1
    "#pppppp#####.vv#",   # 12  deck 1 (dry root: the Pisotón breaks it), with a stone pad under the gap where the
                          #     fall from the landing ends (the route pilot read a fall onto dry root as "open it")
] + ["#.........##.vv#"] * 11 + [   # 13-23 chamber 2: a wyvern came in by a slit
    "#ppppppppp##.vv#",   # 24  deck 2
] + ["#.........##.vv#"] * 7 + [   # 25-31 chamber 3: the fallen cage
    "#.........##.vv#",   # 32
    "#.........##.vv#",   # 33
    "##........##.vv#",   # 34  the fallen cage, a low slanted heap against the wall
    "####......##.vv#",   # 35
    "#ppppppppp##.vv#",   # 36  deck 3
] + ["#.........##.vv#"] * 8 + [   # 37-44 chamber 4
] + ["#............vv#"] * 4 + [   # 45-48 the channel opens into chamber 4
    "################",   # 49  door 2 (floor, cols 6-9): the hole over R9's roof
])
r.put(5, 16, "W")                                        # the wyvern, high in chamber 2
r.door_side("L", 2, 4, "1").door_side("B", 6, 9, "2")
# Under the tower and of the same masonry (scene and decor "torre"): broken columns up both walls, slit light.
r.save({"1": "K7.2", "2": "R9.2"}, mapxy=(30, 2), scene="torre", decor=[dict(kind="torre", x=8, row=25)],
       note="El ascensor de contrapeso: el ascensor está roto y el gólem es el contrapeso; baja rompiendo con el "
            "Pisotón tres descansillos de raíz seca, cámara a cámara (un draco, la jaula caída). Al lado, el canal del "
            "contrapeso con su cadena: la subida desde el tejado del Último Centinela (R9).")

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

    d = walk(BASE, ("K1", "1"))
    expect(("K5", "2") in d, "K5", "de G12 se llega a la torre")
    expect(("K4", "3") in d, "K4", "el hueco del puente cae a los Hornos")
    expect(("K5", "3") not in d, "K5", "el sello no se abre sin los recuerdos")
    expect(("K1", "1") in walk(BASE, ("K5", "2")), "K1", "de la torre se vuelve a G12")
    e = walk(BASE, ("K7", "1"))
    expect(("K6", "1") not in e, "K6", "sin TREPAR la torre no se sube (la sala lo enseña)")
    expect("K" in analyse("K6", BASE)["2"][1], "K6", "desde el ascensor se llega a la reliquia sin TREPAR")
    expect(("K6", "1") in walk(AFTER, ("K7", "1")), "K6", "con TREPAR se vuelve a subir la torre")
    expect(("K8", "1") in walk(BASE, ("K8", "2")), "K8", "del tejado del Centinela se sube por el canal del contrapeso")
    expect(("K5", "3") in walk(END, ("K1", "1")), "K5", "con los cuatro recuerdos se abre el Pozo")
    return found, lines


def main():
    plan = [(rid, BASE) for rid in ROOMS] + [("K5", END), ("K6", AFTER)]
    extra, lines = zone_checks()
    print("Llaves de zona")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "K", "La Cornisa", "Assets/Nucleo/Data/Zones/cornisa.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
