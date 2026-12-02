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
Added for the prologue, El Pueblo (tools/design/salas_pueblo.py; all air for the validator, the game gives them life):
  a  the friend in the prologue: his first 'a' is where he starts, the next ones where he waits (walks ahead)
  g  a guard (patrols between the nearest 'h' on each side of its row; vision cone)
  h  a guard's patrol turn point          C  a cart to hide behind (push it with E)
  R  the bars of the giant's cell (solid until the friend opens them)

The validator moves a 2x3 body cell by cell: walk, fall, jump up to 2 rows (5 from a live mushroom) and up to 5
cells across, climb vines. It emits observations (what each entrance reaches with the keys held), never verdicts.

The lint (lint(), end of file) lists the level bugs that kept coming back under "PROBLEMAS:" (vines ending in the air,
floating blockers, forced damage, ledges inside vine shafts; purposeless corruption is printed but never counted).
Gate: tools/design/check_rooms.sh runs the self-test (test_salas_lib.py) and the zone scripts (grieta, bosque, pueblo), and exits 1 on PROBLEMAS.
"""
import json

ROOMS = {}
ACCEPT = {}   # rid -> {check: reason}; kept out of the zone JSON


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

    def save(self, exits, gives=(), light=False, boss=False, mapxy=(0, 0), note="", accept=None, sky=False, scene=""):
        """`accept` = {check name: reason}: a lint observation the room keeps on purpose (printed, not counted).
        `sky`: open to the night sky (no rock above the top row; outdoor rooms of the prologue). `scene`: the scripted
        scene the game runs in the room (prologue: "celda", "calles", "borde"; see Assets/Nucleo/Data/prologo.json)."""
        ROOMS[self.rid] = dict(id=self.rid, name=self.name, grid=["".join(r) for r in self.g],
                               exits=[dict(door=d, to=t.split(".")[0], toDoor=t.split(".")[1]) for d, t in exits.items()],
                               gives=list(gives), light=light, boss=boss, mapX=mapxy[0], mapY=mapxy[1], note=note,
                               sky=sky, scene=scene)
        ACCEPT[self.rid] = dict(accept or {})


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


def analyse(rid, keys, probes="", avoid="", seen_out=None):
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

    def fits(x, y, av=None):
        av = avoid if av is None else av
        for dx in (0, 1):
            for dy in (0, 1, 2):
                xx, yy = x + dx, y - dy
                if xx < 0 or xx >= W or yy >= H:
                    return False
                if yy >= 0 and (cell_solid(xx, yy) or av and g[yy][xx] in av):
                    return False
        return True

    def grounded(x, y):
        return cell_solid(x, y + 1) or cell_solid(x + 1, y + 1)

    def vine(x, y):
        return "LIANAS" in keys and any(0 <= x + dx < W and 0 <= y - dy < H and g[y - dy][x + dx] == "v" for dx in (0, 1) for dy in (0, 1, 2))

    def on_mushroom(x, y):
        return live_mushrooms and 0 <= y < H and any(0 <= x + dx < W and g[y][x + dx] == "m" for dx in (0, 1))

    def fits_raw(x, y):
        return fits(x, y, "")

    def land(x, y):
        """Falls to the ground (or a vine). None if the fall goes through an avoided cell: the body would touch it."""
        if y is None:
            return None
        while y + 1 < H and fits_raw(x, y + 1) and not grounded(x, y) and not vine(x, y):
            y += 1
            if avoid and not fits(x, y):
                return None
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
        return [p for p in out if p[1] is not None]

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
                    if 0 <= sx < W and 0 <= sy < H and fits(sx, sy) and land(sx, sy) is not None:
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
        if seen_out is not None:
            seen_out |= seen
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
    biome = {"G": "grieta", "B": "bosque", "P": "pueblo"}.get(zone_id, zone_id.lower())
    zone = dict(zone=zone_id, name=zone_name, biome=biome, rooms=list(ROOMS.values()))
    json.dump(zone, open(out_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"\nEscrito {out_path}: {len(ROOMS)} salas")
    kept, accepted = lint(plan)
    problems = [k for k in kept if k[1] not in INFO_ONLY]
    notes = [k for k in kept if k[1] in INFO_ONLY]
    print("\nRevisión de nivel (observaciones; tools/design/check_rooms.sh falla si hay PROBLEMAS)")
    for rid, c, t in accepted:
        print(f"  aceptado    {rid:4s} {c}: {t}  -- {ACCEPT[rid][c]}")
    for rid, c, t in notes:
        print(f"  observación {rid:4s} {c}: {t}")
    if problems:
        print(f"\nPROBLEMAS: {len(problems)}")
        for rid, c, t in problems:
            print(f"  {rid:4s} {c}: {t}")
    else:
        print("  Sin PROBLEMAS (lianas al aire, bloqueos sin anclar, daño forzado, repisas en lianas).")
    return len(problems)


# ---------------------------------------------------------------- lint: the level-bug classes that kept coming back
# Observations, not verdicts: each one names a room, a check and the cells. The zone scripts list them under
# "PROBLEMAS:" and exit 1, so tools/design/check_rooms.sh fails; a room keeps one on purpose with save(accept={...}).
BLOCKERS = "cDFkwM"                 # solid until a power or a punch opens them
AIRLIKE = set(".PvKSXBAmagChR")          # cells the body moves through (doors are digits)
INFO_ONLY = {"corrupción-sin-propósito"}   # printed, never counted as a problem


def _airlike(ch):
    return ch in AIRLIKE or ch.isdigit()


def _groups(g, chars):
    """4-connected groups of cells whose char is in `chars` (each group a single char)."""
    H, W, seen, out = len(g), len(g[0]), set(), []
    for y in range(H):
        for x in range(W):
            if g[y][x] in chars and (x, y) not in seen:
                ch, stack, cells = g[y][x], [(x, y)], []
                seen.add((x, y))
                while stack:
                    cx, cy = stack.pop()
                    cells.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and g[ny][nx] == ch:
                            seen.add((nx, ny))
                            stack.append((nx, ny))
                out.append((ch, cells))
    return out


def _span(cells):
    xs, ys = [c[0] for c in cells], [c[1] for c in cells]
    return min(xs), min(ys), max(xs), max(ys)


def _fmt(cells):
    x0, y0, x1, y1 = _span(cells)
    return f"cols {x0}-{x1} filas {y0}-{y1}"


def lint_static(rid):
    """Grid-only checks: vines ending in the air, floating blockers, ledges inside vine shafts. [(check, text)]"""
    g = ROOMS[rid]["grid"]
    H, W = len(g), len(g[0])

    def at(x, y):
        return g[y][x] if 0 <= x < W and 0 <= y < H else "#"

    found = []
    # 1. A vine column whose top cell has air above: it ends mid-room, and its top reads (and plays) as a perch.
    for x in range(W):
        y = 0
        while y < H:
            if g[y][x] == "v":
                y0 = y
                while y < H and g[y][x] == "v":
                    y += 1
                above = at(x, y0 - 1)
                if y0 > 0 and _airlike(above) and not above.isdigit():
                    found.append(("liana-al-aire", f"col {x}: la liana acaba en la fila {y0} con aire encima "
                                                   f"(prolongarla hasta el techo o una puerta)"))
            y += 1
    # 2. A blocker that touches neither floor-and-ceiling nor both walls: a floating square, a cage.
    for ch, cells in _groups(g, BLOCKERS):
        cs = set(cells)

        def hit(dx, dy):
            return any(not _airlike(at(x + dx, y + dy)) and (x + dx, y + dy) not in cs for x, y in cells)

        floor, ceil, left, right = hit(0, 1), hit(0, -1), hit(-1, 0), hit(1, 0)
        x0, y0, x1, y1 = _span(cells)
        # a thin lining grown along a surface (veins in a ceiling, a crust on a wall) is part of the rock, not floating
        lining = ((y1 - y0 <= 1 and x1 - x0 >= 2 and (all(not _airlike(at(x, y0 - 1)) for x in range(x0, x1 + 1)) or
                                                      all(not _airlike(at(x, y1 + 1)) for x in range(x0, x1 + 1)))) or
                  (x1 - x0 <= 1 and y1 - y0 >= 2 and (all(not _airlike(at(x0 - 1, y)) for y in range(y0, y1 + 1)) or
                                                      all(not _airlike(at(x1 + 1, y)) for y in range(y0, y1 + 1)))))
        if not ((floor and ceil) or (left and right) or lining):
            touches = [n for n, t in (("suelo", floor), ("techo", ceil), ("pared izq.", left), ("pared der.", right)) if t]
            found.append(("bloqueo-sin-anclar", f"'{ch}' {_fmt(cells)} solo toca {touches or 'nada'}: debe ir de suelo "
                                                f"a techo o de pared a pared"))
    # 3. Something to stand on inside a vine shaft: a solid cell between vine cells of a column, or a thin loose shelf
    #    right beside the column in its middle part (a floor or ceiling at the column's ends is fine).
    for x in range(W):
        y = 0
        while y < H:
            if _airlike(g[y][x]):
                y += 1
                continue
            a = y
            while y < H and not _airlike(g[y][x]):
                y += 1
            b = y - 1                                   # solid run a..b in this column
            # a thin rock with vine above AND below, no wider than a ledge (a floor the vines pass is designed, and
            # a blocker in the column is a gate that opens, not a perch)
            thin = b - a <= 1 and all(at(x, yy) == "#" for yy in range(a, b + 1))
            wide = 0
            while at(x - wide - 1, a) == "#" and wide < 6:
                wide += 1
            r = 0
            while at(x + r + 1, a) == "#" and r < 6:
                r += 1
            if thin and at(x, a - 1) == "v" and at(x, b + 1) == "v" and wide + r + 1 <= 4:
                found.append(("repisa-en-liana", f"col {x} filas {a}-{b}: sólido fino en una columna de lianas "
                                                 f"(una plataforma a media altura)"))
    for ch, cells in _groups(g, "v"):
        x0, y0, x1, y1 = _span(cells)
        for x, out in ((x0 - 1, -1), (x1 + 1, 1)):
            for y in range(y0 + 3, y1 - 2):
                if not _airlike(at(x, y)) and _airlike(at(x, y - 1)) and _airlike(at(x, y + 1)) and \
                        _airlike(at(x + out, y)):
                    found.append(("repisa-en-liana", f"col {x} fila {y}: repisa suelta junto a las lianas, se pisa "
                                                     f"a media altura"))
    return found


def lint_plan(plan):
    """Movement-model checks: forced damage per key set, and corruption that does nothing. [(rid, check, text)]"""
    found, near_path, keysets = [], {}, {}
    for rid, keys, *rest in plan:
        probes, avoid = (rest + ["", ""])[:2]
        seen = set()
        free = analyse(rid, keys, probes, avoid, seen)
        near_path.setdefault(rid, set()).update(seen)
        keysets.setdefault(rid, set()).update(keys)
        if "X" in avoid or not any("X" in row for row in ROOMS[rid]["grid"]):
            continue
        safe = analyse(rid, keys, probes, avoid + "X")
        ks = ",".join(sorted(keys)) or "-"
        for d, (doors, specials) in sorted(free.items()):
            sd, ss = safe.get(d, ([], []))
            lost = sorted(set(doors) - set(sd)) + sorted(set(specials) - set(ss))
            if lost:
                found.append((rid, "daño-forzado", f"[{ks}] desde {d}: {lost} solo se alcanza tocando espinas"))
    # Corruption with no purpose (observation only): thorns no path goes near; a crust whose purifying opens nothing.
    for rid, seen in near_path.items():
        g = ROOMS[rid]["grid"]
        crust_checked = False
        for ch, cells in _groups(g, "cX"):
            if ch == "X":
                if not any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (cx, cy) in cells for (x, y) in seen):
                    found.append((rid, "corrupción-sin-propósito", f"espinas {_fmt(cells)}: ningún camino pasa por ellas"))
            elif not crust_checked:
                crust_checked = True
                if analyse(rid, keysets[rid] - {"PURIFICAR"}) == analyse(rid, keysets[rid] | {"PURIFICAR"}):
                    found.append((rid, "corrupción-sin-propósito", f"costra {_fmt(cells)}: purificarla no abre nada"))
    return found


def lint(plan):
    """All observations for this script's rooms: (kept, accepted), each [(rid, check, text)]."""
    rows = [(rid, c, t) for rid in ROOMS for c, t in lint_static(rid)] + lint_plan(plan)
    kept, accepted = [], []
    for row in rows:
        (accepted if row[1] in ACCEPT.get(row[0], {}) else kept).append(row)
    return kept, accepted
