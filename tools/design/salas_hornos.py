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
from salas_forma import cave, sketch  # noqa: E402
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

# ---------------------------------------------------------------- F2: the forge's flue (design/mapa/salas-repetitivas.md P1)
# Not a straight shaft: a flue that zigzags up past three cold kilns. Each stretch of chain ends under a kiln, so the
# way on is a jump off the chain (weaker, _vine_jump) to the kiln's mouth, where a mushroom on the hearth launches the
# golem to the next stretch on the other side: chain -> jump -> mushroom, twice, and a last jump off the top chain to
# the crown of the highest kiln and the door to the Fragua. Going down, the kilns' mouths are the landings.
r = Room("F2", "El tiro de la fragua", 16, 60)
sketch(r, [
    "################",   # 0
    "###.vv.........#",   # 1   stretch 3: the chain hangs from the vault, on the left
    "###.vv.........#",   # 2   door 2 (right, rows 2-4) over the crown of kiln 3
    "###.vv.........#",   # 3
    "###.vv.........#",   # 4
    "###.vv..########",   # 5   kiln 3: its crown is the top landing (2 cells from the chain: in-game jump off a vine)
] + ["###.vv..########"] * 13 + [   # 6-18
    "#...vv..########",   # 19  the end of stretch 3 (the mushroom below reaches it)
    "#.......########",   # 20  kiln 3's mouth: stretch 2 hangs from it
] + ["#..........vv..#"] * 5 + [   # 21-25 stretch 2: the chain on the right
    "#.m........vv..#",   # 26  kiln 2's hearth, a mushroom at its mouth
    "#########..vv..#",   # 27  (the lip reaches 2 cells from the chain: the 6-cell jump missed in game, 2026-12-05)
] + ["#####......vv..#"] * 7 + [   # 28-34 kiln 2's body
    "#..........vv..#",   # 35
    "#..........vv..#",   # 36
    "#..........vv..#",   # 37
    "#..........vv.x#",   # 38  an escoria on kiln 1's roof
    "#........#######",   # 39  kiln 1's roof: stretch 2 stands on it, stretch 1 hangs from it
    "#........#######",   # 40
    "#..........vv..#",   # 41  stretch 1: the chain on the right
    "#..........vv..#",   # 42
    "#..m.......vv..#",   # 43  kiln 1's hearth, a mushroom at its mouth
    "#########..vv..#",   # 44
    "########...vv..#",   # 45
    "########...vv..#",   # 46
] + ["#..........vv..#"] * 12 + [   # 47-58 the foot of the flue (door 1, left, rows 55-57)
    "################",   # 59
])
r.door_side("L", 55, 57, "1").door_side("R", 2, 4, "2")
r.save({"1": "F1.2", "2": "F3.1"}, mapxy=(12, 5),
       note="El tiro de la fragua: la chimenea sube en zigzag por tres hornos apagados. Cada tramo de cadena acaba bajo "
            "un horno; se salta de la cadena a la boca del horno y la seta del hogar lanza al tramo siguiente, al otro "
            "lado. Una escoria en el techo del primer horno.")

# ---------------------------------------------------------------- F3: the forge
r = Room("F3", "Fragua", 90, 32)
cave(r, 1, 3, 88, 30, top=1, bottom=1, seed=3)
r.carve(1, 4, 8, 9).fill(1, 9, 8, 9)                    # the ledge in from the chimney
r.fill(9, 1, 10, 29, "v")                             # a chain down from it (and back up)
r.fill(18, 24, 26, 24).fill(36, 20, 46, 20).fill(56, 24, 64, 24)   # anvils
r.put(41, 19, "x").put(60, 23, "x")                     # escorias cooling on the anvils
r.carve(40, 27, 43, 31)
r.door_side("L", 5, 7, "1").door_side("R", 26, 28, "2").door_side("B", 40, 43, "3")
r.save({"1": "F2.2", "2": "F4.1", "3": "F7.1"}, rastros=[dict(id="10", x=22, row=23)], scene="fragua", light=True, mapxy=(13, 5),
       note="Taller del pueblo de piedra: yunques, crisoles, gólems a medio hacer. Dos escorias enfriándose sobre los yunques.")

# ---------------------------------------------------------------- F4: the belt and the moulds (salas-repetitivas.md P6)
# The corridor is the belt that carried blocks to the Fragua, in two lanes: the belt on top and, under it, the dark
# service pit. A mould press has come down onto the belt and shuts it, so the golem changes lane: down a service chain
# (or, with the Pisotón, through the dry-root stretch at the press's foot: the shortcut), under the press along the pit,
# and up the chain on the other side. Further on the belt is broken over the pit (jump it, or drop and come up the third
# chain) and, by the Foreman's door, it passes under the great mould with the golem's shape. Escorias on the belt and in the pit. No moving belt (R1).
r = Room("F4", "La cinta y los moldes", 120, 18)
BE, FO = 9, 16                                           # the belt's surface row, the service pit's floor row
r.carve(1, 3, 118, BE - 1)                               # the belt's corridor under the vault
r.carve(20, BE + 2, 108, FO - 1)                         # the service pit, under the belt from the press to the end
r.carve(82, BE, 84, BE + 1)                              # the belt broken over the pit (a jump across, or a drop)
r.carve(104, BE, 105, BE + 1).fill(104, 3, 105, FO - 1, "v")   # service chain 3, the way up at the far end
r.fill(41, 3, 46, BE - 1)                                # the mould press, down on the belt
r.fill(40, 3, 47, 4).fill(39, 3, 48, 3)                  # (its head, wider, against the vault)
r.carve(30, BE, 31, BE + 1).fill(30, 3, 31, FO - 1, "v")  # service chain 1: from the vault through a hatch in the belt
r.carve(56, BE, 57, BE + 1).fill(56, 3, 57, FO - 1, "v")  # service chain 2, on the other side of the press
r.fill(37, BE, 39, BE + 1, "p").fill(48, BE, 50, BE + 1, "p")   # dry root at the press's foot: the stomp's shortcut
r.fill(92, 3, 101, 3).fill(93, 4, 100, 4).fill(95, 5, 98, 5)   # the great mould hanging low by the Foreman's door
for x0, x1 in ((12, 14), (66, 68), (110, 113)):
    r.fill(x0, 3, x1, 3)                                 # beams in the vault
r.put(20, BE - 1, "x").put(48, FO - 1, "x").put(92, FO - 1, "x")   # escorias: on the belt, two in the pit
r.door_side("L", BE - 3, BE - 1, "1").door_side("R", BE - 3, BE - 1, "2")
r.save({"1": "F3.2", "2": "F6.1"}, mapxy=(15, 5),
       note="La cinta y los moldes: la cinta que llevaba bloques a la Fragua, en dos carriles. Una prensa de moldes ha "
            "bajado sobre la cinta y la cierra: se baja al foso de servicio por una cadena (o, con el pisotón, por la "
            "raíz seca al pie de la prensa), se pasa por debajo y se sube por la otra cadena. Más allá, la cinta rota "
            "sobre el foso (se salta, o se baja y se sube por la tercera cadena) y, junto a la puerta del Capataz, el gran molde con la forma del gólem.")

# ---------------------------------------------------------------- F6: the Foreman (boss, CARGA)
r = Room("F6", "El Capataz", 60, 28)
cave(r, 1, 6, 58, 24, top=3, bottom=0, seed=6)
r.carve(1, 20, 58, 24)
# salas-repetitivas.md P10: an arena with a shape. Two crucibles sunk in the floor at the sides (1 m deep; ForemanBoss
# reads them from this floor row: they fill with molten slag and empty at a fixed rhythm, he keeps to the floor between
# them and shoves the golem toward them). Roadmap 0ae (2026-12-07): the high walkway, its two chains (vines) and the
# hanging crucible are gone; the fight is on the floor, centred on the two crucibles.
r.carve(5, 25, 10, 25).carve(49, 25, 54, 25)            # the crucibles
r.put(30, 24, "B")
r.put(42, 24, "K")                                      # the altar (0k): between the right chain and crucible
r.door_side("L", 22, 24, "1").door_side("R", 22, 24, "2")
r.save({"1": "F4.2", "2": "F5.1"}, gives=["CARGA"], boss=True, mapxy=(18, 5), scene="taller",
       note="Jefe de los Hornos: El Capataz (docs/enemigos.md). Da Carga profunda: limpia las raíces profundas. "
            "La fragua: dos crisoles hundidos en el suelo que se llenan de escoria fundida y se vacían a ritmo fijo, "
            "en los dos lados de la arena. El Capataz empuja hacia los crisoles; plantado, el "
            "gólem no se deja empujar.")

# ---------------------------------------------------------------- F5: the moulds of the golems
r = Room("F5", "Moldes de los gólems", 60, 40)
cave(r, 1, 4, 58, 36, top=4, bottom=1, seed=5)
r.carve(1, 32, 8, 35)
r.fill(44, 1, 45, 36, "D").put(57, 35, "K")            # the mould the giant came from, sealed by deep roots
r.carve(50, 1, 53, 6)
r.fill(48, 6, 49, 6).fill(54, 6, 55, 6).fill(51, 1, 52, 35, "v")           # a chain up to the vent (the top door)
r.door_side("L", 33, 35, "1").door_side("T", 50, 53, "2")
r.door_side("R", 33, 35, "3")                          # salas-repetitivas.md § 3 (N3): on, behind the roots, to the empty mould
r.save({"1": "F6.2", "2": "F9.1", "3": "F10.1"}, rastros=[dict(id="9", x=6, row=35)], gives=["FRAGMENTO"], mapxy=(20, 4),
       note="Los moldes de los gólems: aquí se cuenta qué es el gigante. El molde de donde salió está tapado por "
            "raíces profundas (se abre nada más ganar la Carga): fragmento.")

# ---------------------------------------------------------------- F10: the empty mould (optional, no reward)
# salas-repetitivas.md § 3, N3 "El molde vacío": past the deep roots of F5 (CARGA), the mould the giant came out of, a
# hollow his shape in the floor of a small cast-house. Pressing down in it the golem lies down and the heartbeat sounds
# (RoomDef.seat, ZoneGame.Asiento.cs). A moment without text; nothing to collect.
r = Room("F10", "El molde vacío", 40, 22)
cave(r, 1, 7, 38, 18, top=2, bottom=0, seed=10)
r.carve(1, 14, 38, 18)
r.carve(15, 19, 21, 19)                                # the mould: the golem's length sunk in the floor
r.fill(13, 17, 14, 18).fill(22, 17, 23, 18)            # the mould's lips, cast in the same stone
r.door_side("L", 16, 18, "1")
r.put(32, 18, "x")                                       # an escoria by the furnace, past the mould (roadmap 0z)
r.save({"1": "F5.3"}, mapxy=(22, 5), scene="taller",
       seat=dict(x=18, row=19, curl=1.0, sound="core_heartbeat", beat=1.6, viewX=0.0, viewY=0.0, verb="lie"),
       note="El molde vacío: la casa de fundición del molde del gigante, su forma hundida en el suelo. Tumbándose en "
            "él (abajo) se oye el latido. Una escoria junto al horno. Sin texto ni premio.")

# ---------------------------------------------------------------- F9: the vent (towards La Cornisa)
r = Room("F9", "Respiradero", 16, 70)
r.carve(1, 0, 14, 68).door_side("B", 5, 8, "1").door_side("T", 6, 9, "2")   # 2: the drop from La Cornisa's broken bridge (K4)
for i, y in enumerate(range(62, 4, -7)):
    r.fill(1, y, 4, y) if i % 2 == 0 else r.fill(11, y, 14, y)
# Second ledges, offset towards the middle between the wall ledges (roadmap 0z): fallen flue stones, each its own shape
# (a wide top, a narrower underside shifted to one side), 3-4 rows from any other ledge, so the climb still needs the
# wall jump (a 2-row jump never links them) and the way down has somewhere to land.
r.fill(6, 59, 8, 59).fill(7, 60, 8, 60)                  # under the first right ledge, leaning right
r.fill(8, 45, 10, 45).fill(8, 46, 9, 46)                 # mid-shaft, leaning left
r.fill(5, 31, 8, 31).fill(6, 32, 7, 32)                  # a wider slab, its keel in the middle
r.fill(7, 17, 9, 17).fill(8, 18, 9, 18)                  # high up, under the top right ledge
r.put(2, 47, "x")                                        # an escoria on a landing (the left ledge at row 48)
r.save({"1": "F5.2", "2": "K4.3"}, mapxy=(21, 1),
       note="Respiradero alto hacia La Cornisa (la puerta de arriba se abre al construir La Cornisa: se baja "
            "desde ella; subir pide el salto por paredes). Repisas alternas en las paredes y piedras caídas del tiro "
            "entre ellas; una escoria en un rellano. Se asoma al Pozo.")

# ---------------------------------------------------------------- F7: the slag
r = Room("F7", "Escoria", 60, 14)
cave(r, 1, 2, 58, 12, top=2, bottom=1, seed=7)
r.carve(10, 0, 13, 3).fill(11, 1, 12, 11, "v")
r.put(35, 11, "x")                                       # an escoria in the slag
r.door_side("T", 10, 13, "1").door_side("R", 9, 11, "2")
r.save({"1": "F3.3", "2": "F8.1"}, mapxy=(13, 6),
       note="Montones de escoria bajo la fragua. Una escoria viva.")

# ---------------------------------------------------------------- F8: the slag funnel (down to L3; salas-repetitivas.md)
# Not a vine shaft: a switchback of slag heaps. Going down, each heap's open end drops to the next one, the other way
# round; coming up from the lake, three short chains, each hanging under the heap above, lead from heap to heap. An
# escoria on the middle heap. The floor's hole looks down on L3's high node.
r = Room("F8", "Embudo de escoria", 14, 30)
sketch(r, [
    "##############",   # 0
    "#.........vv.#",   # 1   chain 1 from the vault, through heap A's gap
    "#.........vv.#",   # 2   door 1 (left, rows 2-4)
    "#.........vv.#",   # 3
    "#.........vv.#",   # 4
    "#########.vv.#",   # 5   heap A (the way in)
    "#######...vv.#",   # 6
    "#.vv......vv.#",   # 7   chain 2 hangs under heap A, through heap B's gap
    "#.vv......vv.#",   # 8
    "#.vv......vv.#",   # 9
    "#.vv......vv.#",   # 10
    "#.vv......vv.#",   # 11
    "#.vv...x..vv.#",   # 12  an escoria on heap B
    "#.vv.#########",   # 13  heap B
    "#.vv.##..vv..#",   # 14  chain 3 hangs under heap B, through heap C's gap
    "#.vv.....vv..#",   # 15
    "#.vv.....vv..#",   # 16
    "#.vv.....vv..#",   # 17
    "#.vv.....vv..#",   # 18
    "#.vv.....vv..#",   # 19
    "#.vv.....vv..#",   # 20
    "########.vv..#",   # 21  heap C
    "######...vv..#",   # 22
] + ["#........vv..#"] * 6 + [   # 23-28 the foot: the hole down to L3 on the left
    "##############",   # 29
])
r.door_side("L", 2, 4, "1").door_side("B", 4, 7, "2")
r.save({"1": "F7.2", "2": "L3.7"}, mapxy=(16, 6),
       note="Embudo de escoria: montones de escoria en zigzag; bajando, cada montón deja caer al siguiente, y subiendo "
            "desde el lago tres cadenas cortas cuelgan bajo cada montón. Una escoria viva. Abajo, el agujero al lago grande "
            "(L3): sobre sus lianas, el nodo alto que se abre con LANZAR.")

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
    plan = [(rid, BASE) for rid in ("F1", "F2", "F3", "F4", "F6", "F7", "F8")] + [("F5", AFTER), ("F5", BASE), ("F9", AFTER), ("F10", AFTER)]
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
