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
Added for the small enemies (design/mapa/plan-v2.md, "Enemigos"; docs/enemigos.md), all air for the validator:
  e  larva de costra (crawls floors, walls and ceilings; 2 hits)   o  polilla de esporas (flies, dives; 1 hit)
  b  brote espinoso (rooted on the floor; spits seeds in an arc; 3 hits). Not saved: back on re-entering the room.
Added for the Bosque Hundido M3 (design/zonas/bosque-hundido-m3.md, design/mapa/puzzle-del-mundo.md § 3):
  r  dormant root (solid; grey, amber-veined, not corruption: nothing opens it but the world state CORAZON)
  a  feeder node (air; a corruption knot feeding the room's big node 'N': the node resists until every feeder is purified)
  f  plug source (air; a knot that, purified, retracts the root plug 't' it feeds, in this room or the next)
  t  root plug (solid until its source 'f' is purified; key "TAPON:<room of the source>", see plug_key())
  Forest enemies, placeholders for now (air; the enemy framework places them): q escarabajo acorazado,
  g raíz acechante, j enjambre corrupto. 'o' (polilla) and the rest come from the Grieta enemies.
Added for the prologue, El Pueblo (tools/design/salas_pueblo.py; all air for the validator, the game gives them life):
  i  the friend in the prologue: his first 'a' is where he starts, the next ones where he waits (walks ahead)
  G  a guard (patrols between the nearest 'h' on each side of its row; vision cone)
  h  a guard's patrol turn point          C  a cart to hide behind (push it with E)
  R  the bars of the giant's cell (solid until the friend opens them)
  E  the stake barrier at the crack's edge (P3): always solid, taller than the golem's jump
Added for the Lagos Turquesa (design/zonas/lagos-turquesa.md, LD1-LD11):
  ~  deep clean water. Without AGUA the body never stays in it (a fall into it sends the giant back to the last firm
     floor: not reach). With AGUA it moves through it in every direction like a vine; from it, a normal 2-row jump.
  {  gentle current (as ~; its direction is in the room's note)
  ^ < >  strong current (inside the water): with AGUA the body only goes with it or sideways out of it (LD4: always a
     calm column of ~ beside it, lint "corriente-sin-columna")
  w  murky water becomes ~ with AGUA (the root mat retracts, LD3)
  A mushroom 'm' under water (a submerged mushroom, LD5) launches the body up to 5 rows above the surface.
  y anguila de las pozas, u medusa de luz, z cangrejo de cristal (air for the validator). Put 'y' in a water cell that
    touches rock (wall, floor or roof): that is its hole (lint "anguila-sin-roca"). A swimmer (y u z) inside water is
    played and drawn as water. Put a jellyfish by a lake in its top water row, just under the surface (lint
    "medusa-sobre-agua"; the Lagos keep theirs in the air over the gaps between islets on purpose).
Added for La Cornisa (docs/enemigos.md, "Enemigo de La Cornisa"):
  W  draco de cornisa (air; put it high in open sky, 4 m or more over the ledge it guards: it follows the golem from
     above and stoops straight down; 2 hits)
Added for La Sima (tools/design/salas_sima.py; docs/enemigos.md, "Enemigo de La Sima"):
  s  murciélago de raíz (air; put it in the air cell right under a ceiling: it hangs there, wakes when the golem
     passes below and swoops in an arc; 1 hit)
Added for Los Hornos and Las Ruinas (docs/enemigos.md, "Enemigos de Los Hornos y Las Ruinas"; air for the validator):
  x  escoria (Los Hornos: slag lump on a floor; hops at the golem and leaves embers where it lands; 2 hits)
  d  centinela (Las Ruinas: stone guardian walking its floor; front bounces punches, hit it from behind; 3 hits)

The validator moves a 2x3 body cell by cell: walk, fall, jump up to 2 rows (5 from a live mushroom) and up to 5
cells across, climb vines. With TREPAR (wall jump) any airborne body cell beside a solid cell (left or right)
climbs like a vine. On a vine the body centres itself on the vine (ZoneGame: the climb pulls the body to the centre
of the vine group unless rock blocks it), and a jump off a vine is weaker than one from the floor (GiantMotor.StepClimb):
its rows and reach come from the game's own numbers (Assets/Nucleo/Data/giant-motor.json and the vine factor in
GiantMotor.cs, read by _vine_jump()). 'n' (high node) opens with LANZAR: the thrown stone purifies it from the floor. It emits observations (what each entrance reaches with the keys held), never verdicts.

The lint (lint(), end of file) lists the level bugs that kept coming back under "PROBLEMAS:" (vines ending in the air,
floating blockers, forced damage, ledges inside vine shafts; purposeless corruption is printed but never counted).
Gate: tools/design/check_rooms.sh runs the self-test (test_salas_lib.py) and the zone scripts (grieta, bosque, pueblo), and exits 1 on PROBLEMAS.
"""
import json
import math
import os
import re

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

    def save(self, exits, gives=(), light=False, boss=False, mapxy=(0, 0), note="", accept=None, gifts=None, sky=False, scene="",
             decor=None, pickups=None, rest_room="", rastros=None, seat=None):
        """`rest_room` = id of the rest room that hangs off this room (decision 2026-12-03, rest altars live in their own
        rooms): an old save made at an altar this room no longer has wakes there instead (ZoneGame, RestRoomFallback).
        `pickups` = [dict(key=..., x=..., row=..., needKeys=[...], verb=...)]: a small item the golem picks up by hand at that
        cell (campamento-y-peticiones.md: the friend's requests); the cell must be open air over solid rock, so it never
        rests on a floor that can break or on a hazard. They open nothing (not part of the reachability analysis).
        `rastros` = [dict(id=..., x=..., row=...)]: a trace of history at that cell (design/narrativa/mundo-vivo.md part B:
        a lost object, an inscription slab or a glyph stone with an echo; what each one is lives in
        Assets/Nucleo/Data/Resources/rastros.json under the same id). The cell is open air (or still water, for a slab on a
        lake floor) over solid rock; it opens nothing and counts for the completion. The lint keeps them 3 m from danger.
        `decor` = [dict(kind=..., x=..., row=...)]: set dressing the game builds at that cell, no gameplay ("mural":
        glyph mural in the back wall; "vista": the view of the forest far below through the room's drop).
        `accept` = {check name: reason}: a lint observation the room keeps on purpose (printed, not counted).
        `gifts` = {(x, row): [keys]}: what the altar 'K' at that cell gives, instead of the room's `gives` (a room with
        more than one altar, or an altar besides its node). `sky`: open to the night sky (no rock above the top row;
        outdoor rooms of the prologue). `scene`: the scripted scene the game runs in the room (prologue: "celda", "calles",
        "borde"; see Assets/Nucleo/Data/prologo.json), or the room's own dressing ("<slot>@<scene>" slots of its biome)."""
        room = dict(id=self.rid, name=self.name, grid=["".join(r) for r in self.g],
                    exits=[dict(door=d, to=t.split(".")[0], toDoor=t.split(".")[1]) for d, t in exits.items()],
                    gives=list(gives), light=light, boss=boss, mapX=mapxy[0], mapY=mapxy[1], note=note)
        if sky or scene:
            room["sky"], room["scene"] = sky, scene
        if rest_room:
            room["restRoom"] = rest_room
        if gifts:
            for (x, y) in gifts:
                assert self.g[y][x] == "K", f"{self.rid}: gift at {x},{y} is not an altar"
            room["gifts"] = [dict(x=x, row=y, gives=list(k)) for (x, y), k in sorted(gifts.items())]
        if decor:
            # optional size in cells (w, h): the lake window (L14) says how big its opening is
            room["decor"] = [dict(kind=d["kind"], x=d["x"], row=d["row"], **{k: d[k] for k in ("w", "h") if k in d}) for d in decor]
        if pickups:
            for p in pickups:
                x, y = p["x"], p["row"]
                assert self.g[y][x] == ".", f"{self.rid}: pickup {p['key']} at {x},{y} is not in open air"
                assert self.g[y + 1][x] == "#", f"{self.rid}: pickup {p['key']} at {x},{y} is not on solid rock"
            room["pickups"] = [dict(key=p["key"], x=p["x"], row=p["row"], needKeys=list(p.get("needKeys", ())),
                                    **({"verb": p["verb"]} if p.get("verb") else {})) for p in pickups]
        if rastros:
            for t in rastros:
                x, y = t["x"], t["row"]
                assert self.g[y][x] in ".~", f"{self.rid}: rastro {t['id']} at {x},{y} is not in open air or water"
                assert self.g[y + 1][x] == "#", f"{self.rid}: rastro {t['id']} at {x},{y} is not on solid rock"
            room["rastros"] = [dict(id=str(t["id"]), x=t["x"], row=t["row"]) for t in rastros]
        if seat:
            # `seat` = dict(x=..., row=..., curl=..., sound=..., beat=..., viewX=..., viewY=..., verb=...): a place to sit or
            # lie down (salas-repetitivas.md § 3, N1 and N3; RoomDef.seat). Open air over solid rock; it opens nothing.
            x, y = seat["x"], seat["row"]
            assert self.g[y][x] == ".", f"{self.rid}: seat at {x},{y} is not in open air"
            assert self.g[y + 1][x] == "#", f"{self.rid}: seat at {x},{y} is not on solid rock"
            room["seat"] = dict(seat)
        ROOMS[self.rid] = room
        ACCEPT[self.rid] = dict(accept or {})


# ---------------------------------------------------------------- validation
SOLID_ALWAYS = set("#E")   # E: the prologue's stake barrier (P3), never opens
NEEDS = {"c": "PURIFICAR", "D": "CARGA", "F": "FUERZA", "k": None, "w": "AGUA", "M": "LOSA", "L": "LEER", "n": "LANZAR",
         "r": "CORAZON", "Q": "SELLO",  # Q: the Well's seal (LEER + the four memories; mundo-c.html H1)
         "p": "PISOTON"}   # p: dry-root floor, stomped through from above (pisoton.md 3.8)
DANGER = "eobqgjyuzsxdWXB"   # enemies (e o b q g j y u z s x d W), thorns X and a boss B: never in a room with a rest altar 'S'
SPECIALS = "KNSBaf"     # points the reach report lists (altars, nodes, rest, boss, feeders, plug sources)


def plug_key(rid):
    """The world state that opens the root plugs 't' of a room: "TAPON:<room>" where <room> holds the source 'f' (this
    room if it has one, else the room behind the door nearest to the plug)."""
    rm = ROOMS[rid]
    g = rm["grid"]
    if any("f" in row for row in g):
        return "TAPON:" + rid
    plugs = [(x, y) for y, row in enumerate(g) for x, ch in enumerate(row) if ch == "t"]
    if not plugs:
        return None
    best = None
    for e in rm["exits"]:
        cells = [(x, y) for y, row in enumerate(g) for x, ch in enumerate(row) if ch == e["door"]]
        if cells:
            d = min(abs(x - px) + abs(y - py) for (x, y) in cells for (px, py) in plugs)
            if best is None or d < best[0]:
                best = (d, e["to"])
    return "TAPON:" + best[1] if best else None
JUMP_ROWS, BOUNCE_ROWS, REACH = 2, 5, 5
_ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def _vine_jump(motor_json=None, motor_cs=None, giant_cs=None):
    """The climbing numbers from the game's own files: (vine jump rise m, vine jump cells across, wall jump rise m,
    headroom m). GiantMotor.StepClimb launches at JumpSpeed * f (f read from GiantMotor.cs), so a jump off a vine rises
    jumpHeight * f² m; across: maxSpeed times the airtime back to the takeoff height (rise at Gravity, fall at
    Gravity * fallGravityMult), plus the 2-cell body's spare width over the real one (it lands on a lip with less than
    its whole width); a floor jump counted the same way gives REACH. Headroom: the validator's body is 3 rows, the game's
    GiantController.BodySize is shorter, so a climbing body under a ceiling still has its feet that much higher."""
    motor_json = motor_json or os.path.join(_ROOT, "Assets/Nucleo/Data/giant-motor.json")
    motor_cs = motor_cs or os.path.join(_ROOT, "Assets/Nucleo/Scripts/Gameplay/GiantMotor.cs")
    giant_cs = giant_cs or os.path.join(_ROOT, "Assets/Nucleo/Scripts/Movement/GiantController.cs")
    m = json.load(open(motor_json, encoding="utf-8"))
    cs = open(motor_cs, encoding="utf-8").read()
    step = cs[cs.index("GiantEvents StepClimb("):]
    f = float(re.search(r"c\.JumpSpeed \* ([0-9.]+)f", step).group(1))
    body = re.search(r"BodySize = new\(([0-9.]+)f, ([0-9.]+)f\)", open(giant_cs, encoding="utf-8").read())
    body_w, body_h = float(body.group(1)), float(body.group(2))
    h, t = float(m["jumpHeight"]), float(m["timeToApex"])
    g = 2 * h / (t * t)
    v = g * t * f
    rise = v * v / (2 * g)
    air = v / g + math.sqrt(2 * rise / (g * float(m["fallGravityMult"])))
    return rise, int(float(m["maxSpeed"]) * air + 2 - body_w), float(m.get("wallJumpHeight", h)), 3 - body_h


try:
    VINE_RISE_M, VINE_REACH, WALL_RISE_M, HEADROOM_M = _vine_jump()
except (OSError, ValueError, KeyError, AttributeError):   # outside the project: the numbers of 2026-12-04
    VINE_RISE_M, VINE_REACH, WALL_RISE_M, HEADROOM_M = 1.66, 5, 2.3, 0.7
def _dash_cells(motor_json=None):
    """Cells one air dash (ESQUIVE) carries the body across: ramSpeed * ramTime plus the tail at ramEndSpeed
    (giant-motor.json), less one cell for the lip the 2-cell body needs (the developer's F3 run, 2026-12-13: a vine
    jump plus a dash reaches the trace ledge)."""
    m = json.load(open(motor_json or os.path.join(_ROOT, "Assets/Nucleo/Data/giant-motor.json"), encoding="utf-8"))
    return int(float(m["ramSpeed"]) * float(m["ramTime"]) + float(m["ramEndSpeed"]) * float(m["ramTail"])) - 1


try:
    DASH_CELLS = _dash_cells()
except (OSError, ValueError, KeyError):
    DASH_CELLS = 6
WATER = "~{^<>"                # deep water and currents (lagos-turquesa.md, "Modelo del validador")
CURRENTS = {"^": (0, -1), "<": (-1, 0), ">": (1, 0)}


def solid(ch, keys):
    if ch in SOLID_ALWAYS:
        return True
    if ch in NEEDS:
        need = NEEDS[ch]
        return not (need is None or need in keys)
    return False


_TAG_RANK = {"w": 0, "v": 1, "c": 2, "s": 3, "J": 4, "j": 5, "D": 6}


def analyse(rid, keys, probes="", avoid="", seen_out=None, inert=frozenset(), graph_out=None):
    """Reach from every door (and from every cell of the chars in `probes`, e.g. "N" = after purifying the node).
    `graph_out`: a dict filled with every move explored, {(x, y): {(nx, ny): tag}} (tag "w" walk or fall, "j1"/"j2"/..
    a jump up that many rows then across, "J" a hop across a gap, "v" climb or swim, "s" stomp through, "c" current);
    the in-game route pilot (tools/qa/recorrido_mundo_plan.py) follows it.
    The body never overlaps a cell whose char is in `avoid` (e.g. "X": crossing without touching the thorns).
    `inert`: mushroom cells that do not bounce (to ask what one mushroom adds)."""
    rm = ROOMS[rid]
    g, H, W = rm["grid"], len(rm["grid"]), len(rm["grid"][0])
    live_mushrooms = "SETAS" in keys
    plug_open = plug_key(rid) in keys

    def cell_solid(x, y):
        if y >= H:
            return False
        if x < 0 or x >= W or y < 0:
            return False
        if g[y][x] == "t":
            return not plug_open
        if g[y][x] == "N":     # the big node: solid until healed (NodeEntity's crust; the pilot ran into B6's), "N:<room>"
            return "N:" + rid not in keys and "N" not in probes   # in the keys once healed; a probe from it = healed
        if g[y][x] == "p":     # dry-root floor: only stomp_through (from above, PISOTON) opens it; "P:<room>" in
            return "P:" + rid not in keys   # the keys = its span was stomped through earlier (it stays broken)
        return solid(g[y][x], keys)

    stomp = "PISOTON" in keys
    dash = "ESQUIVE" in keys
    water = "AGUA" in keys

    def wet(xx, yy):
        return 0 <= xx < W and 0 <= yy < H and (g[yy][xx] in WATER or (water and g[yy][xx] == "w"))

    def swim(x, y):
        """With AGUA, any body cell in water: the body swims (moves like on a vine, jumps from it)."""
        return water and any(wet(x + dx, y - dy) for dx in (0, 1) for dy in (0, 1, 2))

    def current(x, y):
        for dx in (0, 1):
            for dy in (0, 1, 2):
                xx, yy = x + dx, y - dy
                if 0 <= xx < W and 0 <= yy < H and g[yy][xx] in CURRENTS:
                    return CURRENTS[g[yy][xx]]
        return None

    def bounce_point(x, y):
        """pisoton.md 3.8: with PISOTON the top of c, D, t, X, w bounces like a jump (never standing on X)."""
        return stomp and 0 <= y + 1 < H and any(0 <= x + dx < W and g[y + 1][x + dx] in "cDtXw" for dx in (0, 1))

    def stomp_through(x, y):
        """Standing on dry-root floor 'p' with PISOTON: the connected span breaks and the body falls through it."""
        if not stomp or not (0 <= y + 1 < H) or not any(0 <= x + dx < W and g[y + 1][x + dx] == "p" for dx in (0, 1)):
            return None
        yy = y
        while yy + 1 < H:
            yy += 1
            body = [(x + dx, r) for dx in (0, 1) for r in range(max(0, yy - 2), yy + 1)]
            if any(not (0 <= bx < W) or (g[r][bx] != "p" and cell_solid(bx, r)) for bx, r in body):
                return None
            if all(g[r][bx] != "p" for bx, r in body):
                return land(x, yy) if fits(x, yy) else None
        return yy              # fell through to the room's bottom edge (a door below)

    def fits(x, y, av=None):
        av = avoid if av is None else av
        for dx in (0, 1):
            for dy in (0, 1, 2):
                xx, yy = x + dx, y - dy
                if xx < 0 or xx >= W or yy >= H:
                    return False
                if yy >= 0 and (cell_solid(xx, yy) or av and g[yy][xx] in av):
                    return False
                if yy >= 0 and not water and g[yy][xx] in WATER:   # without AGUA the body never stays in water
                    return False
        return True

    def grounded(x, y):
        return cell_solid(x, y + 1) or cell_solid(x + 1, y + 1)

    trepar = "TREPAR" in keys

    def wall(x, y):
        """TREPAR (wall jump, mantis claw model): a solid cell beside the body, left or right, on any of its rows.
        Repeated wall jumps climb a single wall, so such cells play like a vine."""
        return trepar and any(0 <= y - dy < H and (cell_solid(x - 1, y - dy) or cell_solid(x + 2, y - dy)) for dy in (0, 1, 2))

    vine_groups = [(set(cells), (min(c[0] for c in cells) + max(c[0] for c in cells) + 1) / 2)
                   for _, cells in _groups(g, "v")]

    def touch(x, y):
        """A body cell over a vine cell (with LIANAS): the giant can grab it."""
        return "LIANAS" in keys and any(0 <= x + dx < W and 0 <= y - dy < H and g[y - dy][x + dx] == "v"
                                        for dx in (0, 1) for dy in (0, 1, 2))

    def centred(x, y):
        """Where the climb puts the body (ZoneGame: MoveTowards the centre of the vine group it touches, unless rock
        blocks it): x itself if the body's 2 cells hold the centre line, else the nearest x that does."""
        for cells, cx in vine_groups:
            if any((x + dx, y - dy) in cells for dx in (0, 1) for dy in (0, 1, 2)):
                if x < cx < x + 2:
                    return x
                fx = math.floor(cx)
                t = min([fx - 1] if cx == fx else [fx - 1, fx], key=lambda c: abs(c - x))
                return t if fits(t, y) else x   # blocked: it stays where it is, still climbing
        return x

    def straddle(x, y):
        """On a 1-wide vine the centred body (1.3 m) straddles three cells, more than the validator's two: the other
        centred x, which must stay free for the climb to go on (None: not such a vine, or rock already holds the body
        off the centre at this height)."""
        if water and swim(x, y) or not grip(x, y):
            return None
        for cells, cx in vine_groups:
            if cx != math.floor(cx) and any((x + dx, y - dy) in cells for dx in (0, 1) for dy in (0, 1, 2)):
                o = math.floor(cx) - 1 if x == math.floor(cx) else math.floor(cx)
                return o if fits(o, y) else None
        return None

    def grip(x, y):
        """Climbing a vine (centred on it), not a wall."""
        return touch(x, y) and centred(x, y) == x

    def vine(x, y):
        return grip(x, y) or (wall(x, y) and not grounded(x, y))

    def on_mushroom(x, y):
        return live_mushrooms and 0 <= y < H and any(0 <= x + dx < W and g[y][x + dx] == "m" and (x + dx, y) not in inert
                                                     for dx in (0, 1))

    def fits_raw(x, y):
        return fits(x, y, "")

    def land(x, y, bp=False):
        """Falls to the ground (or a vine). None if the fall goes through an avoided cell: the body would touch it."""
        if y is None:
            return None
        while y + 1 < H and fits_raw(x, y + 1) and not grounded(x, y) and not vine(x, y) and not touch(x, y) \
                and not swim(x, y) \
                and not (bp and bounce_point(x, y)):
            y += 1
            if avoid and not fits(x, y):
                return None
        if not water and y + 1 < H and not grounded(x, y) and not vine(x, y) and not touch(x, y) and \
                any(0 <= x + dx < W and g[y + 1][x + dx] in WATER for dx in (0, 1)):
            return None        # fell into the water: the game puts the giant back on the last floor (LD1)
        return y

    both_memo = {}

    def both(nx, ny):
        """A fall lands as always; with PISOTON it may also stop on a bounce point (c, D, t, X, w) on the way."""
        k = (nx, ny)
        if k not in both_memo:
            r = [(nx, land(nx, ny))]
            if stomp:
                r.append((nx, land(nx, ny, True)))
            both_memo[k] = r
        return both_memo[k]

    def moves(x, y):
        out = []
        # in a floor door's hole: the game has already taken the body to the room below (R2's door 4: the model walked
        # across the hole as if it were floor, and the pilot fell back into R4)
        if y >= H - 1 and any(g[H - 1][x + dx].isdigit() or g[H - 1][x + dx] == "P" for dx in (0, 1) if 0 <= x + dx < W):
            return out
        cur = current(x, y) if water else None
        if cur:                # a strong current: only with it, or sideways out of it
            cx, cy = cur
            for mx, my in ((cx, cy), (cy, cx), (-cy, -cx)):
                if (mx, my) != (0, 0) and fits(x + mx, y + my):
                    out.append((x + mx, land(x + mx, y + my), "c"))
            return [p for p in out if p[1] is not None]
        for dx in (-1, 1):
            if fits(x + dx, y):
                out.extend(p + ("w",) for p in both(x + dx, y))
        st = stomp_through(x, y)
        if st is not None:
            out.append((x, st, "s"))
        if touch(x, y) and not grip(x, y):
            out.append((centred(x, y), y, "v"))     # grabbing the vine centres the body on it
        if grounded(x, y) or vine(x, y) or swim(x, y) or bounce_point(x, y):
            rise = BOUNCE_ROWS if (grounded(x, y) and on_mushroom(x, y)) else JUMP_ROWS
            reach = REACH
            if vine(x, y) and not grounded(x, y) and not swim(x, y) and not bounce_point(x, y):
                # a jump while climbing: before it the feet climb as high as the vine or wall lets them, the top edge
                # of its last cell (1 m above this cell) or, under a ceiling, the headroom of the shorter real body
                slack = 0.0 if vine(x, y - 1) and fits(x, y - 1) else (1.0 if fits(x, y - 1) else HEADROOM_M)
                if grip(x, y):       # off a vine (GiantMotor.StepClimb): weaker
                    rise, reach = int(VINE_RISE_M + slack), VINE_REACH
                elif slack == HEADROOM_M:
                    rise = int(WALL_RISE_M + slack)
            if rise == BOUNCE_ROWS and swim(x, y):      # submerged mushroom: up to 5 rows above the surface (LD5)
                s = y
                while s - 1 >= 0 and wet(x, s - 1):
                    s -= 1
                rise = (y - s) + BOUNCE_ROWS + 1
            other = straddle(x, y)                     # off a 1-wide vine the centred body rises over 3 cells
            rises = lambda k: fits(x, y - k) and (other is None or fits(other, y - k))
            apexes = set()
            for dx in range(-reach, reach + 1):
                for up in range(1, rise + 1):
                    nx, ny = x + dx, y - up
                    # the arc must be free: rise in place, then move across at the top
                    if all(rises(k) for k in range(1, up + 1)) and all(fits(x + (dx * i) // max(1, abs(dx)), ny) for i in range(1, abs(dx) + 1)):
                        out.extend(p + ("j%d" % up,) for p in both(nx, ny))
                        if dash and not swim(x, y):   # ESQUIVE: one air dash, flat, from the top of the arc (F3's trace
                            # ledge); never from a swim (the game dashes on land and in the air only)
                            apexes.add((nx, ny))
                    # the apex itself when the feet reach a top door's row (it exits there): the real arc moves across
                    # while it rises, so it may rise k rows, cross, and rise the rest under the opening
                    if ny <= 0 and fits(nx, 0) and any(
                            all(rises(i) for i in range(1, k + 1))
                            and all(fits(x + (dx * i) // max(1, abs(dx)), y - k) for i in range(1, abs(dx) + 1))
                            and all(fits(nx, y - i) for i in range(k + 1, up + 1)) for k in range(up + 1)):
                        out.append((nx, 0, "j%d" % up))
                if dx != 0 and (other is None or rises(1)) and \
                        all(fits(x + (dx * i) // abs(dx), y - 1) for i in range(1, abs(dx) + 1)):
                    out.extend(p + ("J",) for p in both(x + dx, y - 1))
            dashed = set()
            for ax, ay in apexes:                      # each top of an arc dashes once each way
                for sgn in (-1, 1):
                    for k in range(1, DASH_CELLS + 1):
                        c = (ax + sgn * k, ay)
                        if not fits(*c):
                            break
                        if k > 1 and c not in dashed and c not in apexes:
                            dashed.add(c)
                            out.extend(p + ("D",) for p in both(*c))
        if vine(x, y) or swim(x, y):              # climb (or swim) up and down
            other = straddle(x, y)
            for dy in (-1, 1):
                if fits(x, y + dy) and (other is None or fits(other, y + dy)):
                    out.append((x, y + dy, "v"))
        return [p for p in out if p[1] is not None]

    doors = {}
    for y in range(H):
        for x in range(W):
            ch = g[y][x]
            if ch.isdigit() or ch == "P" or (ch in probes and ch):
                doors.setdefault(ch, []).append((x, y))

    def near(cells, x, y):
        if all(cy == 0 for _, cy in cells):
            # A door in the ceiling (ZoneGame.CheckExits: 1.2 m above the feet past the room's top): the feet must get
            # into the door's row, body under the opening; standing or hanging 1-3 rows below it is not leaving.
            return y == 0 and any((x + dx, 0) in cells for dx in (0, 1))
        return any(cx - 2 <= x <= cx + 1 and y - 3 <= cy <= y + 1 for (cx, cy) in cells)

    out = {}
    for d, cells in doors.items():
        starts = set()
        for (cx, cy) in cells:
            for sx in range(cx - 2, cx + 2):
                for sy in range(cy - 1, cy + 4):
                    if 0 <= sx < W and 0 <= sy < H and fits(sx, sy) and land(sx, sy) is not None:
                        starts.add((sx, land(sx, sy)))
        if d.isdigit() and all(cy == H - 1 for _, cy in cells):
            # A door in the floor: the game sets the player down on the floor beside the hole, towards the room's middle
            # (RoomGrid.ArrivalPoint, 'B'), so arriving from below needs no vine.
            xs = [cx for cx, _ in cells]
            sx = max(xs) + 1 if (min(xs) + max(xs) + 1) / 2 < W / 2 else min(xs) - 2
            for sy in range(H - 2, 1, -1):
                if 0 <= sx < W and fits(sx, sy) and grounded(sx, sy):
                    starts.add((sx, sy))
                    break
        seen, q = set(starts), list(starts)
        while q:
            p = q.pop()
            for n3 in moves(*p):
                n = n3[:2]
                if graph_out is not None and 0 <= n[0] < W and 0 <= n[1] < H:
                    tags = graph_out.setdefault(p, {})     # the plainest way wins (walk, climb... before a jump)
                    if n not in tags or _TAG_RANK.get(n3[2][0], 9) < _TAG_RANK.get(tags[n][0], 9) or \
                            (n3[2][0] == tags[n][0] == "j" and n3[2] < tags[n]):
                        tags[n] = n3[2]
                if n not in seen and 0 <= n[0] < W and 0 <= n[1] < H:
                    seen.add(n)
                    q.append(n)
        touched = sorted({dd for dd, cs in doors.items() for (x, y) in seen if near(cs, x, y) and dd not in probes})
        specials = sorted({g[yy][xx] for (x, y) in seen for xx in range(x - 1, x + 3) for yy in range(y - 3, y + 2)
                           if 0 <= xx < W and 0 <= yy < H and g[yy][xx] in SPECIALS})
        out[d] = (touched, specials)
        if isinstance(seen_out, dict):
            seen_out[d] = seen
        elif seen_out is not None:
            seen_out |= seen
    return out


def report(plan, zone_id, zone_name, out_path, extra=()):
    """Prints the reach of every room in the plan and writes the zone JSON the game loads. `extra`: more findings
    [(rid, check, text)] from the zone script (e.g. its whole-zone key checks), counted like the lint's."""
    print("Alcance por sala (desde cada entrada: puertas y puntos especiales que se tocan)")
    for rid, keys, *rest in plan:
        probes, avoid = (rest + ["", ""])[:2]
        res = analyse(rid, keys, probes, avoid)
        ks = ",".join(sorted(keys)) or "-"
        tail = f"  (sin tocar {avoid})" if avoid else ""
        for d, (doors, specials) in sorted(res.items()):
            print(f"  {rid:4s} [{ks:38s}] desde {d}: puertas {doors}  especiales {specials}{tail}")
    biome = {"G": "grieta", "B": "bosque", "P": "pueblo", "L": "lagos",  # world C blockout reuses looks (mundo-c.html)
             # arte-final (2026-12-05): El Pozo has its own ash biome (Biomes/pozo.json)
             "S": "sima", "M": "aguas", "F": "hornos", "K": "cornisa", "H": "pozo", "R": "ruinas", "N": "nucleo"}.get(zone_id, zone_id.lower())
    zone = dict(zone=zone_id, name=zone_name, biome=biome, rooms=list(ROOMS.values()))
    json.dump(zone, open(out_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"\nEscrito {out_path}: {len(ROOMS)} salas")
    kept, accepted = lint(plan)
    kept = kept + list(extra)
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
AIRLIKE = set(".PvKSXBAmeob")          # cells the body moves through (doors are digits)
AIRLIKE |= set("iGhCR")          # the prologue (friend stops, guards, turn points, carts, cell bars)
INFO_ONLY = {"corrupción-sin-propósito"}   # printed, never counted as a problem
# Bosque Hundido M3 (kept apart from the lines above so the enemy branch merges cleanly): the dormant root and the root
# plug are blockers; feeders, plug sources and enemy placeholders are air.
BLOCKERS += "rt"
AIRLIKE |= set("afqgj")
AIRLIKE |= set("~{^<>yuz")   # Lagos Turquesa: water, currents and the lake enemies
AIRLIKE |= set("s")          # La Sima: the root bat (hangs from the ceiling)
AIRLIKE |= set("W")          # La Cornisa: the cliff wyvern (rides the wind)
AIRLIKE |= set("xd")          # Los Hornos (escoria) and Las Ruinas (centinela)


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
    # LD4: a strong current always has a calm water column (~ or {) beside it, so no water passage is one-way.
    for ch, cells in _groups(g, "^<>"):
        x0, y0, x1, y1 = _span(cells)
        if ch == "^":
            sides = [[(x0 - 1, y) for y in range(y0, y1 + 1)], [(x1 + 1, y) for y in range(y0, y1 + 1)]]
        else:
            sides = [[(x, y0 - 1) for x in range(x0, x1 + 1)], [(x, y1 + 1) for x in range(x0, x1 + 1)]]
        if not any(all(at(x, y) in "~{" for x, y in side) for side in sides):
            found.append(("corriente-sin-columna", f"corriente '{ch}' {_fmt(cells)} sin una columna de agua tranquila "
                                                   f"al lado (LD4: no hay pasos de un solo sentido en el agua)"))
    # A jellyfish over water floats in the air above the lake (bajo-agua, 2026-12-05: M6 had one in the air strip over
    # the water): one by the water goes in its top row, just under the surface (the game keeps its bell under it). The
    # Lagos' jellies over the gaps between islets are aerial on purpose: those rooms accept it.
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            wet = sum(at(x + dx, y + dy) in "~{^<>" for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if ch == "u" and wet < 2 and any(at(x, y + k) in "~{^<>w" for k in (1, 2, 3)) and \
                    not any(at(x, y + k) == "#" for k in range(1, next(k for k in (1, 2, 3) if at(x, y + k) in "~{^<>w"))):
                found.append(("medusa-sobre-agua", f"medusa 'u' en ({x},{y}) en el aire justo encima del agua "
                                                   f"(va en la primera fila de agua, bajo la superficie)"))
    # An eel lives in a hole: its cell touches rock (wall, floor or roof).
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch == "y" and not any(0 <= y + dy < len(g) and 0 <= x + dx < len(row) and g[y + dy][x + dx] == "#"
                                     for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                found.append(("anguila-sin-roca", f"anguila 'y' en ({x},{y}) sin roca al lado (vive en un agujero)"))
    # Rest rooms hold no danger (developer decision 2026-12-03, like Hollow Knight benches): a room with a rest altar 'S'
    # must have no enemy, thorns or boss.
    if any("S" in row for row in g):
        bad = sorted({ch for row in g for ch in row if ch in DANGER})
        if bad:
            found.append(("descanso-con-peligro", f"sala con descanso 'S' y peligros {''.join(bad)} "
                                                   f"(los descansos van en su propia sala, sin enemigos ni espinas)"))
    # A boss room that gives something needs an altar 'K' (roadmap 0k, 2026-12-07): ZoneGame.OnBossDefeated wakes the
    # room's altar and the reward comes down onto it; with no altar the room's `gives` is never handed over.
    if ROOMS[rid].get("boss") and ROOMS[rid].get("gives") and not any("K" in row for row in g):
        found.append(("jefe-sin-altar", f"sala de jefe que da {','.join(ROOMS[rid]['gives'])} sin altar 'K' "
                                        f"(la recompensa baja al altar al vencerlo; sin él nunca se entrega)"))
    # Traces of history (mundo-vivo.md B.1): never within 3 m of a danger (an enemy, thorns, a boss).
    for t in ROOMS[rid].get("rastros", ()):
        near = sorted({at(xx, yy) for yy in range(t["row"] - 3, t["row"] + 4) for xx in range(t["x"] - 3, t["x"] + 4)
                       if at(xx, yy) in DANGER})
        if near:
            found.append(("rastro-cerca-de-peligro", f"rastro {t['id']} en ({t['x']},{t['row']}) a menos de 3 m de "
                                                     f"{''.join(near)}"))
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
    found += lint_mushrooms(plan)
    return found


def lint_mushrooms(plan):
    """Every mushroom 'm' in the play plane has a use with SETAS (design/zonas/bosque-hundido-m3.md, BD5): with it alive
    the body reaches somewhere it does not reach with only that mushroom inert. Background mushrooms are scenery and
    never a cell. A room with mushrooms never checked with SETAS is reported too."""
    found, setas_runs = [], {}
    for rid, keys, *rest in plan:
        if "SETAS" in keys:
            setas_runs.setdefault(rid, []).append((keys, *((rest + ["", ""])[:2])))
    for rid in ROOMS:
        groups = [cells for ch, cells in _groups(ROOMS[rid]["grid"], "m")]
        if not groups:
            continue
        if rid not in setas_runs:
            found.append((rid, "seta-sin-uso", f"{len(groups)} setas y ningún paso del plan con SETAS en esta sala"))
            continue
        for cells in groups:
            used = False
            for keys, probes, avoid in setas_runs[rid]:
                keys = set(keys) - {"ESQUIVE"}   # a mushroom is the way meant; a hard air dash that also gets there
                # does not make it useless (B5, B11: every mushroom "sin uso" once the forest's keys held ESQUIVE)
                live, dead = {}, {}   # per entrance: a mushroom that only matters from one door still has a use
                analyse(rid, keys, probes, avoid, live)
                analyse(rid, keys, probes, avoid, dead, frozenset(cells))
                if live != dead:
                    used = True
                    break
            if not used:
                found.append((rid, "seta-sin-uso", f"seta {_fmt(cells)}: rebotar en ella no lleva a ningún sitio nuevo "
                                                   f"(pasarla al fondo o darle un uso)"))
    return found


def lint_doors(rid):
    """Every door can be used with every power of the game (bug 2026-12-13: G10's canal door sat under two rows of
    rock, so the dark lake had no way on and M0's way back arrived inside the rock; the zone plans never walked G10
    with AGUA, so nothing caught it). With all the powers, each door must be touched from some entrance (its own
    included: a one-way drop in still lets you stand at its mouth), and each entrance must reach at least one door
    (no room you cannot leave). Independent of the plan: a room the plan forgets is still checked."""
    keys = set(NEEDS.values()) - {None} | {"SETAS", "TREPAR", "LIANAS", "ESQUIVE"}
    pk = plug_key(rid)
    if pk:
        keys.add(pk)
    res = analyse(rid, keys)
    found, touched = [], set()
    for d, (doors, _) in sorted(res.items()):
        touched |= set(doors)
        if not doors:
            found.append(("sala-sin-salida", f"con todos los poderes, desde la puerta {d} no se llega a ninguna puerta"))
    for d in sorted(set(res) - touched):
        found.append(("puerta-inalcanzable", f"con todos los poderes, la puerta {d} no se toca desde ninguna entrada"))
    return found


def lint(plan):
    """All observations for this script's rooms: (kept, accepted), each [(rid, check, text)]."""
    rows = [(rid, c, t) for rid in ROOMS for c, t in lint_static(rid) + lint_doors(rid)] + lint_plan(plan)
    kept, accepted = [], []
    for row in rows:
        (accepted if row[1] in ACCEPT.get(row[0], {}) else kept).append(row)
    return kept, accepted
