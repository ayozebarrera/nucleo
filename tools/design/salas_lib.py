"""Shared room-painting DSL and cell-movement validator for the zone scripts (salas_grieta.py, salas_bosque.py).

Grid legend (1 cell = 1 m, row 0 at the top):
  #  rock            .  air           P  player start (air)
  c  corruption crust (solid; PURIFICAR cleans it)
  D  deep corruption (solid; CARGA)
  F  reinforced wall (solid; the ram, FUERZA)
  k  cracked wall (solid; a punch breaks it)
  w  murky water (solid; AGUA)
  v  vine (air; climbable with LIANAS)
  M  floor hatch that gives way to a purifying slam on top (solid until then; one-way shortcut)
  K  altar (air; gives the room's 'gives')      N  big corruption node (air; purifying it gives 'gives')
  S  rest altar (air)                           X  corrupted thorns (air; they hurt)
  B  boss spawn (air)                           1-9  doors (air, on the edge)
  A  the friend (air; waits there, talk to him)
Added for the Bosque Hundido (design/zonas/bosque-hundido.md):
  m  bounce mushroom (air; sits on the floor). Grey and inert until SETAS; then stepping or landing on it launches
     the giant ~2.5x a normal jump (5 rows instead of 2)
  L  ancient door with glyphs (solid until LEER; the giant opens it by pressing up next to it, it stays open)
  n  high corruption node plugging a passage out of reach (solid until LANZAR purifies it from afar)

The validator moves a 2x3 body cell by cell: walk, fall, jump up to 2 rows (5 from a live mushroom) and up to 5
cells across, climb vines. It emits observations (what each entrance reaches with the keys held), never verdicts.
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


# ---------------------------------------------------------------- validation
SOLID_ALWAYS = set("#")
NEEDS = {"c": "PURIFICAR", "D": "CARGA", "F": "FUERZA", "k": None, "w": "AGUA", "M": "LOSA", "L": "LEER", "n": "LANZAR"}
JUMP_ROWS, BOUNCE_ROWS, REACH = 2, 5, 5


def solid(ch, keys):
    if ch in SOLID_ALWAYS:
        return True
    if ch in NEEDS:
        need = NEEDS[ch]
        return not (need is None or need in keys)
    return False


def analyse(rid, keys, probes="", avoid=""):
    """Reach from every door (and from every cell of the chars in `probes`, e.g. "N" = after purifying the node).
    The body never overlaps a cell whose char is in `avoid` (e.g. "X": crossing without touching the thorns)."""
    rm = ROOMS[rid]
    g, H, W = rm["grid"], len(rm["grid"]), len(rm["grid"][0])
    live_mushrooms = "SETAS" in keys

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
                if yy >= 0 and (cell_solid(xx, yy) or g[yy][xx] in avoid and avoid):
                    return False
        return True

    def grounded(x, y):
        return cell_solid(x, y + 1) or cell_solid(x + 1, y + 1)

    def vine(x, y):
        return "LIANAS" in keys and any(0 <= x + dx < W and 0 <= y - dy < H and g[y - dy][x + dx] == "v" for dx in (0, 1) for dy in (0, 1, 2))

    def on_mushroom(x, y):
        return live_mushrooms and 0 <= y < H and any(0 <= x + dx < W and g[y][x + dx] == "m" for dx in (0, 1))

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
            rise = BOUNCE_ROWS if (grounded(x, y) and on_mushroom(x, y)) else JUMP_ROWS
            for dx in range(-REACH, REACH + 1):
                for up in range(1, rise + 1):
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
            if ch.isdigit() or ch == "P" or (ch in probes and ch):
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
        touched = sorted({dd for dd, cs in doors.items() for (x, y) in seen if near(cs, x, y) and dd not in probes})
        specials = sorted({g[yy][xx] for (x, y) in seen for xx in range(x - 1, x + 3) for yy in range(y - 3, y + 2)
                           if 0 <= xx < W and 0 <= yy < H and g[yy][xx] in "KNSB"})
        out[d] = (touched, specials)
    return out


def report(plan, zone_id, zone_name, out_path):
    """Prints the reach of every room in the plan and writes the zone JSON the game loads."""
    print("Alcance por sala (desde cada entrada: puertas y puntos especiales que se tocan)")
    for rid, keys, *rest in plan:
        probes, avoid = (rest + ["", ""])[:2]
        res = analyse(rid, keys, probes, avoid)
        ks = ",".join(sorted(keys)) or "-"
        tail = f"  (sin tocar {avoid})" if avoid else ""
        for d, (doors, specials) in sorted(res.items()):
            print(f"  {rid:4s} [{ks:38s}] desde {d}: puertas {doors}  especiales {specials}{tail}")
    biome = {"G": "grieta", "B": "bosque"}.get(zone_id, zone_id.lower())
    zone = dict(zone=zone_id, name=zone_name, biome=biome, rooms=list(ROOMS.values()))
    json.dump(zone, open(out_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"\nEscrito {out_path}: {len(ROOMS)} salas")
