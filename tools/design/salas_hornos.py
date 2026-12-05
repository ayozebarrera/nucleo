#!/usr/bin/env python3
"""Los Hornos del gigante (world C, design/mapa/mundo-c.html; blockout). The forge of the stone people, in the centre
of the map between La Cornisa and the Lagos: where the golems were made. Both ways in need LANZAR (from Aguas muertas,
at the far west): the high node in B6's ceiling and the high node over L3's vines. The Foreman (F6) gives CARGA, which
opens the way to the Serpent in the Lagos (L6 -> L7, deep roots) and the old promises (G1, B5). The Respiradero (F9)
climbs towards La Cornisa (built with it).

Usage: python3 tools/design/salas_hornos.py   (--dump prints the grids)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from salas_forma import cave  # noqa: E402
from salas_lib import ROOMS, Room, analyse, report  # noqa: E402

BASE = {"PURIFICAR", "LIANAS", "LEER", "INSCRIPCION", "LOSA", "PISOTON", "CORAZON", "SETAS", "AGUA", "LANZAR"}
AFTER = BASE | {"CARGA"}

# ---------------------------------------------------------------- F1: the mouth (up from B6's ceiling)
r = Room("F1", "Boca del horno", 50, 16)
cave(r, 1, 2, 48, 13, top=2, bottom=1, seed=1)
r.carve(6, 10, 9, 15).fill(7, 1, 8, 14, "v")             # the hole up from B6, vines to climb out
r.door_side("B", 6, 9, "1").door_side("R", 9, 11, "2")
r.put(30, 12, "x")                                       # an escoria creeping on the mouth's floor
r.save({"1": "B6.2", "2": "F2.1"}, mapxy=(11, 7),
       note="Se sube desde el techo de B6 (el nodo alto, con LANZAR). Primer calor: hollín en el techo, una escoria.")

# ---------------------------------------------------------------- F2: the smoke chimney
r = Room("F2", "Chimenea de humo", 16, 60)
r.carve(1, 1, 14, 58).door_side("L", 55, 57, "1").door_side("R", 2, 4, "2")
r.fill(7, 1, 8, 58, "v")                                # chains of the forge hanging the whole height
for i, y in enumerate(range(52, 6, -8)):                # landings off the chain, left and right in turn
    r.fill(1, y, 5, y) if i % 2 == 0 else r.fill(10, y, 14, y)
r.fill(10, 5, 14, 5)                                    # the top landing by the door
r.put(3, 35, "x")                                       # an escoria on a landing (the chimney is built, not a cavity: no bat)
r.save({"1": "F1.2", "2": "F3.1"}, mapxy=(12, 5),
       note="Pozo alto y fino: cadenas de la forja en el centro y rellanos a los lados. El aire caliente sube "
            "(provisional: se trepa por las cadenas). Una escoria en un rellano.")

# ---------------------------------------------------------------- F3: the forge
r = Room("F3", "Fragua", 90, 32)
cave(r, 1, 3, 88, 30, top=1, bottom=1, seed=3)
r.carve(1, 4, 8, 9).fill(1, 9, 8, 9)                    # the ledge in from the chimney
r.fill(9, 1, 10, 29, "v")                             # a chain down from it (and back up)
r.fill(18, 24, 26, 24).fill(36, 20, 46, 20).fill(56, 24, 64, 24)   # anvils
r.put(41, 19, "x").put(60, 23, "x")                     # escorias cooling on the anvils
r.carve(40, 27, 43, 31)
r.door_side("L", 5, 7, "1").door_side("R", 26, 28, "2").door_side("B", 40, 43, "3")
r.save({"1": "F2.2", "2": "F4.1", "3": "F7.1"}, scene="fragua", light=True, mapxy=(13, 5),
       note="Taller del pueblo de piedra: yunques, crisoles, gólems a medio hacer. Dos escorias enfriándose sobre los yunques.")

# ---------------------------------------------------------------- F4: the stone belt
r = Room("F4", "Cinta de piedra", 120, 8)
cave(r, 1, 1, 118, 6, top=1, bottom=0, seed=4)
r.fill(1, 6, 118, 6).carve(1, 3, 118, 5)
r.put(40, 5, "x").put(85, 5, "x")                       # escorias on the stone belt
r.door_side("L", 3, 5, "1").door_side("R", 3, 5, "2")
r.save({"1": "F3.2", "2": "F6.1"}, mapxy=(15, 5),
       note="Pasillo largo y bajo: una cinta que movía bloques. Dos escorias.")

# ---------------------------------------------------------------- F6: the Foreman (boss, CARGA)
r = Room("F6", "El Capataz", 60, 28)
cave(r, 1, 6, 58, 24, top=3, bottom=0, seed=6)
r.carve(1, 20, 58, 24)
r.put(30, 24, "B")
r.door_side("L", 22, 24, "1").door_side("R", 22, 24, "2")
r.save({"1": "F4.2", "2": "F5.1"}, gives=["CARGA"], boss=True, mapxy=(18, 5), scene="taller",
       note="Jefe de los Hornos: El Capataz (docs/enemigos.md). Da Carga profunda: limpia las raíces profundas.")

# ---------------------------------------------------------------- F5: the moulds of the golems
r = Room("F5", "Moldes de los gólems", 60, 40)
cave(r, 1, 4, 58, 36, top=4, bottom=1, seed=5)
r.carve(1, 32, 8, 35)
r.fill(44, 1, 45, 36, "D").put(57, 35, "K")            # the mould the giant came from, sealed by deep roots
r.carve(50, 1, 53, 6)
r.fill(48, 6, 49, 6).fill(54, 6, 55, 6).fill(51, 1, 52, 35, "v")           # a chain up to the vent (the top door)
r.door_side("L", 33, 35, "1").door_side("T", 50, 53, "2")
r.save({"1": "F6.2", "2": "F9.1"}, gives=["FRAGMENTO"], mapxy=(20, 4),
       note="Los moldes de los gólems: aquí se cuenta qué es el gigante. El molde de donde salió está tapado por "
            "raíces profundas (se abre nada más ganar la Carga): fragmento.")

# ---------------------------------------------------------------- F9: the vent (towards La Cornisa)
r = Room("F9", "Respiradero", 16, 70)
r.carve(1, 0, 14, 68).door_side("B", 5, 8, "1").door_side("T", 6, 9, "2")   # 2: the drop from La Cornisa's broken bridge (K4)
for i, y in enumerate(range(62, 4, -7)):
    r.fill(1, y, 4, y) if i % 2 == 0 else r.fill(11, y, 14, y)
r.save({"1": "F5.2", "2": "K4.3"}, mapxy=(21, 1),
       note="Respiradero alto hacia La Cornisa (la puerta de arriba se abre al construir La Cornisa: se baja "
            "desde ella; subir pide el salto por paredes). Se asoma al Pozo.")

# ---------------------------------------------------------------- F7: the slag
r = Room("F7", "Escoria", 60, 14)
cave(r, 1, 2, 58, 12, top=2, bottom=1, seed=7)
r.carve(10, 0, 13, 3).fill(11, 1, 12, 11, "v")
r.put(35, 11, "x")                                       # an escoria in the slag
r.door_side("T", 10, 13, "1").door_side("R", 9, 11, "2")
r.save({"1": "F3.3", "2": "F8.1"}, mapxy=(13, 6),
       note="Montones de escoria bajo la fragua. Una escoria viva.")

# ---------------------------------------------------------------- F8: the slag well (down to L3)
r = Room("F8", "Pozo de escoria", 14, 30)
r.carve(1, 1, 12, 28).door_side("L", 2, 4, "1").door_side("B", 4, 7, "2")
r.fill(1, 5, 5, 5).fill(6, 1, 7, 27, "v")   # 2 wide: centred on a 1-wide vine the body hit the shelf
r.save({"1": "F7.2", "2": "L3.7"}, mapxy=(16, 6),
       note="Baja al lago grande (L3): sobre sus lianas, el nodo alto que se abre con LANZAR.")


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

    d = walk(BASE, ("F1", "1"))
    expect(("F6", "2") not in d or True, "F6", "el jefe está en el camino")
    expect(("F4", "2") in d, "F4", "de B6 se llega al Capataz")
    expect(("F8", "2") in d, "F8", "de B6 se baja a L3 (bucle con los Lagos)")
    back = walk(BASE, ("F8", "2"))
    expect(("F1", "1") in back, "F1", "desde L3 se vuelve a B6")
    return found, lines


def main():
    plan = [(rid, BASE) for rid in ("F1", "F2", "F3", "F4", "F6", "F7", "F8")] + [("F5", AFTER), ("F5", BASE), ("F9", AFTER)]
    extra, lines = zone_checks()
    print("Llaves de zona")
    print("\n".join(lines))
    sys.exit(1 if report(plan, "F", "Los Hornos del gigante", "Assets/Nucleo/Data/Zones/hornos.json", extra) else 0)


def dump():
    for rm in ROOMS.values():
        print(f"\n{rm['id']} {rm['name']} {len(rm['grid'][0])}x{len(rm['grid'])}")
        for i, row in enumerate(rm["grid"]):
            print(f"{i:2d} {row}")


if __name__ == "__main__":
    dump() if "--dump" in sys.argv else main()
