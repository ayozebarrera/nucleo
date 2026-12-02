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

Después valida con un modelo de movimiento por casillas (cuerpo 2x3, salto 2 filas arriba y hasta 4 de hueco, caída,
lianas) qué puertas y puntos especiales se alcanzan desde cada entrada con las llaves de ese momento. Emite
observaciones, no veredictos.
"""
import json

ROOMS = {}


class Room:
    def __init__(self, rid, name, w, h):
        self.rid, self.name, self.w, self.h = rid, name, w, h
        self.g = [["#"] * w for _ in range(h)]

    def carve(self, x0, y0, x1, y1, ch="."):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = ch
        return self

    def fill(self, x0, y0, x1, y1, ch="#"):
        return self.carve(x0, y0, x1, y1, ch)

    def put(self, x, y, ch):
        self.g[y][x] = ch
        return self

    def door_side(self, side, a, b, digit):
        """Horizontal door on the left/right edge (rows a..b), or vertical on top/bottom (cols a..b)."""
        for i in range(a, b + 1):
            if side == "L": self.g[i][0] = digit
            if side == "R": self.g[i][self.w - 1] = digit
            if side == "T": self.g[0][i] = digit
            if side == "B": self.g[self.h - 1][i] = digit
        return self

    def save(self, exits, gives=(), light=False, boss=False, mapxy=(0, 0), note=""):
        ROOMS[self.rid] = dict(id=self.rid, name=self.name, grid=["".join(r) for r in self.g],
                               exits=[dict(door=d, to=t.split(".")[0], toDoor=t.split(".")[1]) for d, t in exits.items()],
                               gives=list(gives), light=light, boss=boss, mapX=mapxy[0], mapY=mapxy[1], note=note)


# ---------------------------------------------------------------- G1: start, the purify altar, crust on the exit
r = Room("G1", "Entrada bloqueada", 44, 15)
r.carve(1, 2, 42, 11)
r.fill(1, 2, 6, 4).fill(15, 2, 22, 2).fill(34, 2, 42, 3)
r.fill(29, 2, 33, 3, "D")                       # deep corruption on the ceiling: seen now, cleaned much later
r.fill(24, 10, 28, 11)                          # a 2 m block: first jump
r.put(2, 11, "P").put(14, 11, "K").put(6, 11, "A").put(9, 11, "S")   # the friend's camp: he waits here
r.fill(40, 7, 43, 8)                            # top of the exit corridor
r.fill(37, 7, 39, 11, "c")                      # the crust that blocks the way
r.carve(40, 9, 43, 11).door_side("R", 9, 11, "1")
r.save({"1": "G2.1"}, gives=["PURIFICAR"], light=True, mapxy=(0, 6),
       note="Tutorial: el altar enseña a purificar; la costra tapa la salida.")

# ---------------------------------------------------------------- G2: hub
r = Room("G2", "Sala del musgo", 42, 18)
r.carve(1, 2, 40, 13)
r.fill(1, 2, 8, 4).fill(12, 2, 18, 3)
r.door_side("L", 11, 13, "1").door_side("R", 11, 13, "2")
r.fill(26, 12, 30, 12)  # a bump; the way up to the shortcut is by vine
r.fill(38, 3, 38, 13, "v").fill(39, 3, 39, 13, "v")
r.carve(37, 0, 40, 2).fill(37, 1, 40, 2, "M").door_side("T", 37, 40, "4")
r.carve(10, 14, 18, 16, "w").carve(12, 17, 15, 17).door_side("B", 12, 15, "3")
r.save({"1": "G1.1", "2": "G3.1", "3": "G10.1", "4": "G8.2"}, mapxy=(1, 6),
       note="Cruce. Agua turbia abajo (Lago oscuro, con AGUA); arriba a la derecha, el mecanismo que el amigo abre desde G8.")

# ---------------------------------------------------------------- G3: vertical shaft
r = Room("G3", "Pozo vertical", 30, 26)
r.carve(1, 1, 28, 23)
r.door_side("L", 21, 23, "1")
r.fill(15, 22, 18, 22).fill(19, 20, 21, 20)
r.fill(22, 18, 28, 18)                          # floor of the corridor to the right exit
r.carve(22, 15, 29, 17).fill(22, 14, 29, 14)
r.fill(24, 15, 26, 17, "c")
r.door_side("R", 15, 17, "2")
r.fill(3, 8, 8, 10).fill(1, 1, 8, 4).fill(17, 1, 28, 6)
r.fill(12, 2, 12, 22, "v").fill(13, 2, 13, 22, "v")   # vines up to the top exit
r.carve(10, 0, 13, 1).door_side("T", 10, 13, "3")
r.save({"1": "G2.2", "2": "G4.1", "3": "G5.1"}, mapxy=(2, 4),
       note="Las lianas llevan arriba (G5, opcional). La costra tapa la galería de la derecha.")

# ---------------------------------------------------------------- G4: gallery
r = Room("G4", "Galería de cristales", 50, 15)
r.carve(1, 2, 48, 11)
r.fill(1, 2, 5, 3).fill(14, 2, 19, 2).fill(30, 2, 36, 3)
r.door_side("L", 9, 11, "1").door_side("R", 9, 11, "2")
r.fill(10, 7, 12, 11, "c")
r.fill(21, 8, 21, 11, "k")
r.put(27, 11, "S")
r.carve(31, 12, 34, 12, "X")                    # thorn pit, 1 m deep
r.fill(38, 10, 42, 11)
r.save({"1": "G3.2", "2": "G6.1"}, light=True, mapxy=(3, 5),
       note="Costra, pared agrietada (golpe) y espinas: repaso. Guardado a mitad.")

# ---------------------------------------------------------------- G5: optional ledge
r = Room("G5", "Repisa alta", 28, 10)
r.carve(2, 2, 25, 6).fill(2, 2, 6, 3).fill(20, 2, 25, 3)
r.put(18, 6, "K")
r.carve(11, 7, 14, 9).door_side("B", 11, 14, "1").fill(12, 5, 12, 9, "v").fill(13, 5, 13, 9, "v")
r.save({"1": "G3.3"}, gives=["FRAGMENTO"], mapxy=(2, 2), note="Recompensa opcional por volver con las lianas.")

# ---------------------------------------------------------------- G6: the mother root
r = Room("G6", "Raíz madre", 36, 15)
r.carve(1, 2, 34, 11).fill(1, 2, 9, 5).fill(30, 2, 34, 4)
r.door_side("L", 9, 11, "1")
r.put(15, 11, "N")
r.fill(26, 1, 26, 11, "v").fill(27, 1, 27, 11, "v")
r.carve(25, 0, 28, 1).fill(26, 0, 27, 1, "v").door_side("T", 25, 28, "2")
r.save({"1": "G4.2", "2": "G7.1"}, gives=["LIANAS"], light=True, mapxy=(4, 5),
       note="Purificar la Raíz madre devuelve las lianas: la de la derecha sube a G7.")

# ---------------------------------------------------------------- G7: hub
r = Room("G7", "Cámara del eco", 44, 18)
r.carve(1, 2, 42, 14).fill(1, 2, 7, 4).fill(36, 2, 42, 5)
r.carve(17, 15, 20, 17).door_side("B", 17, 20, "1").fill(18, 12, 18, 17, "v").fill(19, 12, 19, 17, "v")
r.fill(12, 13, 16, 13).fill(7, 11, 11, 11).fill(1, 9, 6, 9)
r.door_side("L", 6, 8, "2")
r.door_side("R", 12, 14, "3")
r.fill(32, 1, 32, 14, "v").fill(33, 1, 33, 14, "v")
r.carve(31, 0, 34, 1).fill(32, 0, 33, 1, "v").door_side("T", 31, 34, "4")
r.save({"1": "G6.2", "2": "G8.1", "3": "G9.1", "4": "G11.1"}, mapxy=(4, 3),
       note="Cruce: al amigo (izquierda), al santuario (derecha) y, trepando, al guardián (arriba).")

# ---------------------------------------------------------------- G8: the narrow crack
# G8 sits above G2 on the map: the shortcut goes DOWN through a hole in G8's floor into G2's ceiling.
r = Room("G8", "Grieta estrecha", 36, 13)
r.carve(1, 3, 34, 9).fill(12, 3, 24, 4)
r.door_side("R", 7, 9, "1")
r.carve(2, 10, 5, 12).fill(2, 10, 5, 11, "M").door_side("B", 2, 5, "2")
r.save({"1": "G7.2", "2": "G2.4"}, mapxy=(2, 3),
       note="Una losa tapa un agujero en el suelo: cede con un golpe purificador encima y es un atajo hacia abajo, a G2.")

# ---------------------------------------------------------------- G9: shrine
r = Room("G9", "Santuario de la grieta", 34, 11)
r.carve(1, 2, 30, 8).fill(1, 2, 6, 3).fill(24, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.put(18, 8, "K").put(8, 8, "S")
r.save({"1": "G7.3"}, gives=["MEMORIA_1", "INSCRIPCION"], light=True, mapxy=(5, 3),
       note="Primer recuerdo y una inscripción que solo el amigo sabrá descifrar (da LEER al hablar con él).")

# ---------------------------------------------------------------- G11: the guardian
r = Room("G11", "Guardián de la grieta", 38, 14)
r.carve(1, 2, 36, 10).fill(1, 2, 6, 3).fill(30, 2, 36, 4)
r.carve(3, 11, 6, 13).door_side("B", 3, 6, "1").fill(4, 8, 4, 13, "v").fill(5, 8, 5, 13, "v")
r.fill(8, 7, 12, 7).fill(14, 5, 18, 5)          # ledges to reach the guardian's high node
r.fill(34, 7, 35, 10, "F")
r.carve(36, 8, 37, 10).door_side("R", 8, 10, "2")
r.fill(36, 7, 37, 7)
r.put(29, 10, "B").put(20, 10, "K")
r.save({"1": "G7.4", "2": "G12.1"}, gives=["FUERZA"], boss=True, mapxy=(4, 1),
       note="Jefe. Al vencerlo aparece el altar de la fuerza; la embestida rompe la pared reforzada.")

# ---------------------------------------------------------------- G12: the drop
r = Room("G12", "Descenso", 32, 12)
r.carve(1, 2, 30, 8).fill(1, 2, 5, 3).fill(25, 2, 30, 4)
r.door_side("L", 6, 8, "1")
r.carve(13, 9, 16, 11).door_side("B", 13, 16, "9")
r.save({"1": "G11.2", "9": "FIN.1"}, mapxy=(5, 1), note="Caída al Bosque Hundido: fin de la zona por ahora.")

# ---------------------------------------------------------------- validation
SOLID_ALWAYS = set("#")
NEEDS = {"c": "PURIFICAR", "D": "CARGA", "F": "FUERZA", "k": None, "w": "AGUA", "M": "LOSA"}


def solid(ch, keys):
    if ch in SOLID_ALWAYS:
        return True
    if ch in NEEDS:
        need = NEEDS[ch]
        return not (need is None or need in keys)
    return False


def analyse(rid, keys):
    rm = ROOMS[rid]
    g, H, W = rm["grid"], len(rm["grid"]), len(rm["grid"][0])

    def cell_solid(x, y):
        if y >= H:
            return False
        if x < 0 or x >= W or y < 0:
            return False
        return solid(g[y][x], keys)

    def fits(x, y):
        for dx in (0, 1):
            for dy in (0, 1, 2):
                xx, yy = x + dx, y - dy
                if xx < 0 or xx >= W or yy >= H:
                    return False
                if yy >= 0 and cell_solid(xx, yy):
                    return False
        return True

    def grounded(x, y):
        return cell_solid(x, y + 1) or cell_solid(x + 1, y + 1)

    def vine(x, y):
        return "LIANAS" in keys and any(0 <= x + dx < W and 0 <= y - dy < H and g[y - dy][x + dx] == "v" for dx in (0, 1) for dy in (0, 1, 2))

    def land(x, y):
        while y + 1 < H and fits(x, y + 1) and not grounded(x, y) and not vine(x, y):
            y += 1
        return y

    def moves(x, y):
        out = []
        for dx in (-1, 1):
            if fits(x + dx, y):
                out.append((x + dx, land(x + dx, y)))
        if grounded(x, y) or vine(x, y):
            for dx in range(-5, 6):
                for up in (1, 2):
                    nx, ny = x + dx, y - up
                    # the arc must be free: rise in place, then move across at the top
                    if all(fits(x, y - k) for k in range(1, up + 1)) and all(fits(x + (dx * i) // max(1, abs(dx)), ny) for i in range(1, abs(dx) + 1)):
                        out.append((nx, land(nx, ny)))
                if dx != 0 and all(fits(x + (dx * i) // abs(dx), y - 1) for i in range(1, abs(dx) + 1)):
                    out.append((x + dx, land(x + dx, y - 1)))
        if vine(x, y):
            for dy in (-1, 1):
                if fits(x, y + dy):
                    out.append((x, y + dy))
        return out

    doors = {}
    for y in range(H):
        for x in range(W):
            ch = g[y][x]
            if ch.isdigit() or ch == "P":
                doors.setdefault(ch, []).append((x, y))

    def near(cells, x, y):
        return any(cx - 2 <= x <= cx + 1 and y - 3 <= cy <= y + 1 for (cx, cy) in cells)

    out = {}
    for d, cells in doors.items():
        starts = set()
        for (cx, cy) in cells:
            for sx in range(cx - 2, cx + 2):
                for sy in range(cy - 1, cy + 4):
                    if 0 <= sx < W and 0 <= sy < H and fits(sx, sy):
                        starts.add((sx, land(sx, sy)))
        seen, q = set(starts), list(starts)
        while q:
            p = q.pop()
            for n in moves(*p):
                if n not in seen and 0 <= n[0] < W and 0 <= n[1] < H:
                    seen.add(n)
                    q.append(n)
        touched = sorted({dd for dd, cs in doors.items() for (x, y) in seen if near(cs, x, y)})
        specials = sorted({g[yy][xx] for (x, y) in seen for xx in range(x - 1, x + 3) for yy in range(y - 3, y + 2)
                           if 0 <= xx < W and 0 <= yy < H and g[yy][xx] in "KNSB"})
        out[d] = (touched, specials)
    return out


def main():
    plan = [("G1", set()), ("G1", {"PURIFICAR"}), ("G2", {"PURIFICAR"}), ("G3", {"PURIFICAR"}), ("G4", {"PURIFICAR"}),
            ("G6", {"PURIFICAR"}), ("G6", {"PURIFICAR", "LIANAS"}), ("G7", {"PURIFICAR", "LIANAS"}),
            ("G3", {"PURIFICAR", "LIANAS"}), ("G5", {"PURIFICAR", "LIANAS"}), ("G8", {"PURIFICAR", "LIANAS"}),
            ("G8", {"PURIFICAR", "LIANAS", "LOSA"}), ("G2", {"PURIFICAR", "LIANAS", "LOSA"}),
            ("G9", {"PURIFICAR", "LIANAS"}), ("G11", {"PURIFICAR", "LIANAS", "LEER"}),
            ("G11", {"PURIFICAR", "LIANAS", "LEER", "FUERZA"}), ("G12", {"PURIFICAR", "LIANAS", "LEER", "FUERZA"})]
    print("Alcance por sala (desde cada entrada: puertas y puntos especiales que se tocan)")
    for rid, keys in plan:
        res = analyse(rid, keys)
        ks = ",".join(sorted(keys)) or "-"
        for d, (doors, specials) in sorted(res.items()):
            print(f"  {rid:4s} [{ks:38s}] desde {d}: puertas {doors}  especiales {specials}")
    zone = dict(zone="G", name="La Grieta", rooms=list(ROOMS.values()))
    out = "Assets/Nucleo/Data/Zones/grieta.json"
    json.dump(zone, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"\nEscrito {out}: {len(ROOMS)} salas")


if __name__ == "__main__":
    main()
