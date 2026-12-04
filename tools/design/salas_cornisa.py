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
from salas_forma import cave  # noqa: E402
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
r.put(58, 2, "W")                                        # the first cliff wyvern, alone over a wide ledge
r.door_side("R", 5, 7, "2")
r.save({"1": "G12.2", "2": "K2.1"}, sky=True, mapxy=(13, 0), scene="risco",
       note="Desde el Mirador (G12), una cornisa al aire libre: el primer cielo desde el Pueblo. Una polilla.")

# ---------------------------------------------------------------- K2: the hermitage (rest)
r = Room("K2", "Ermita del ascensor", 30, 16)
cave(r, 1, 3, 28, 13, top=2, bottom=0, seed=32)
r.carve(1, 11, 28, 13)
r.put(14, 13, "S")
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
# A rock-cut hermitage of the stone people (scene "ermita", Biomes/cornisa.json): carved back wall and columns, fallen
# masonry, and two narrow windows whose dusk light leans in over the rest stone.
r.save({"1": "K1.2", "2": "K3.1"}, light=True, mapxy=(16, 0), scene="ermita", decor=[dict(kind="ventanas", x=14, row=7)],
       note="Ermita del pueblo de piedra excavada en el acantilado: descanso. Por la ventana se ve el Pozo a lo lejos.")

# ---------------------------------------------------------------- K3: the high ledge
r = Room("K3", "Cornisa alta", 180, 8)
ledge(r, 1, 178, 6, 33)
for x in (40, 95, 140):
    r.carve(x, 7, x + 4, 7, "X").fill(x, 7, x + 4, 7)
r.put(70, 5, "q").put(120, 5, "o").put(95, 1, "W")
r.door_side("L", 4, 6, "1").door_side("R", 4, 6, "2")
r.save({"1": "K2.2", "2": "K4.1"}, sky=True, mapxy=(17, 0), scene="llano",
       note="Larga y fina, al borde del vacío. Un escarabajo y una polilla.")

# ---------------------------------------------------------------- K4: the broken bridge (and the drop into the Hornos)
r = Room("K4", "Puente roto", 60, 18)
r.carve(1, 1, 58, 16)
r.fill(1, 9, 20, 16)                                     # the near end of the bridge
r.fill(25, 9, 31, 16).put(30, 8, "m").put(31, 8, "m")    # a pier left standing, a mushroom on it
r.fill(32, 10, 34, 16)                                   # (a shallow dip, not a pit)
r.fill(35, 5, 58, 16)                                    # the far end, higher: only the mushroom reaches it
r.carve(21, 9, 24, 17).door_side("B", 21, 24, "3")       # the gap falls into the Hornos (F9)
r.door_side("L", 6, 8, "1").door_side("R", 2, 4, "2")
r.save({"1": "K3.2", "2": "K5.1", "3": "F9.2"}, sky=True, mapxy=(21, 0),
       note="El puente se rompió: se salta con la seta del borde. Caer por el hueco lleva a los Hornos (F9).")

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

# ---------------------------------------------------------------- K6: the Wind Tower (TREPAR)
r = Room("K6", "Torre del viento", 18, 70)
r.carve(1, 1, 16, 68).door_side("L", 3, 5, "1")
r.fill(1, 6, 6, 6)                                       # the landing by the door
r.fill(11, 1, 12, 68, "v")                               # ivy up the tower (the way back until the wall jump)
for y in range(12, 66, 8):
    r.fill(13, y, 16, y)
r.put(4, 68, "K")                                        # the relic, at the foot of the tower
r.door_side("R", 66, 68, "2")
r.fill(13, 65, 16, 65).fill(15, 66, 16, 68, "c")         # the stone lift's door, sealed by crust
# Inside a ruined stone tower (scene "torre": its own slots in Biomes/cornisa.json): carved columns and a broken
# inner wall, the broken stair left on the landings, a fallen arch at the foot, dusk light through the slits, and
# the stone people's glyph panels on two landings and behind the relic.
r.save({"1": "K5.2", "2": "K7.1"}, gives=["TREPAR"], mapxy=(27, 0), light=True, scene="torre",
       decor=[dict(kind="torre", x=9, row=35), dict(kind="mural", x=14, row=27), dict(kind="mural", x=14, row=51), dict(kind="mural", x=8, row=68)],
       note="Final de La Cornisa: el interior de una torre de piedra en ruinas (columnas, escalera rota en los "
            "rellanos, un arco caído al pie, luz por las saeteras) con la reliquia del salto por paredes abajo; al pie, "
            "la puerta del ascensor de piedra (costra).")

# ---------------------------------------------------------------- K7: the wind ledges
r = Room("K7", "Repisas del viento", 60, 14)
cave(r, 1, 2, 58, 12, top=2, bottom=1, seed=37)
r.carve(1, 9, 4, 12).door_side("L", 10, 12, "1")
r.fill(30, 2, 31, 12, "v")
r.put(44, 11, "b")
r.door_side("R", 9, 11, "2")
r.save({"1": "K6.2", "2": "K8.1"}, sky=True, mapxy=(28, 2),
       note="Repisas al viento bajo la torre. Un brote.")

# ---------------------------------------------------------------- K8: the low lift (down to the Ruinas)
r = Room("K8", "Ascensor bajo", 16, 50)
r.carve(1, 1, 14, 48).door_side("L", 2, 4, "1")
r.fill(1, 5, 5, 5).fill(8, 1, 9, 48, "v").door_side("B", 6, 9, "2")
# Under the tower and of the same masonry (scene and decor "torre"): broken columns up both walls, slit light.
r.save({"1": "K7.2", "2": "R9.2"}, mapxy=(30, 2), scene="torre", decor=[dict(kind="torre", x=8, row=25)],
       note="Pozo del ascensor: baja hasta el tejado del Último Centinela (R9, se abre con las Ruinas).")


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
    expect(("K6", "1") in e, "K6", "del ascensor se vuelve a subir la torre")
    expect(("K5", "3") in walk(END, ("K1", "1")), "K5", "con los cuatro recuerdos se abre el Pozo")
    return found, lines


def main():
    plan = [(rid, BASE) for rid in ROOMS] + [("K5", END)]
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
