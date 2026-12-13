#!/usr/bin/env python3
"""Plans the expedition: one unattended run of the whole world, in the order the player wins the powers
(tools/qa/expedicion.sh; bug 2026-12-13, rooms off the main route like G10 were never walked in the game).

From G1 with only the prologue's world state it walks the room model (salas_lib, the same body the zone lint and the
world walk use) greedily: the nearest thing not yet done, a room never entered or an item never touched (altar, node,
plug source, rest altar, trace, pickup), reached through doors with the keys held right then. Touching a giver adds its
keys (an altar's gift, a boss room's altar, a node, a plug source; the story's LEER at the friend in G1), so the run
gets its powers exactly where and when the player would. Every door crossing is a leg (entry door -> exit door, with the
flow field the NavPilot follows); every item is a goal leg (side "G") that walks to it and uses it. Bosses and enemies
are off in the run (-nucleoSinEnemigos): a boss room counts as beaten, its altar shows.

Also checks, on the model, that each room the run enters for the first time lets the player go back the way they came
("sin-vuelta", printed; a one-way drop by design is listed in ONE_WAY).

Writes <out>/expedicion.json (the plan) and prints one line per room entered, the keys won in order, and what the run
never reaches. Observations only: tools/qa/expedicion.sh plays it and counts the stops.

Usage: python3 tools/qa/expedicion_plan.py <out dir>
"""
import heapq
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import recorrido_mundo_plan as P  # noqa: E402
import mundo_recorrido as mr  # noqa: E402
import salas_lib as L  # noqa: E402
from salas_lib import ROOMS  # noqa: E402

POWERS = {a["key"] for a in json.load(open(os.path.join(ROOT, "Assets/Nucleo/Data/abilities.json"), encoding="utf-8"))["abilities"]} | {"AGUA"}
# One-way by design: entering by this door there is no way back through it (the Well's fall to the heart, the drop
# from the prologue's edge). A first entry anywhere else that cannot go back is reported.
ONE_WAY = {("G1", "P"), ("H2", "1"), ("N1", "1"), ("H1", "1")}

# Rooms past a one-way drop into the ending (the Well): entered only when nothing else is left.
LAST = {"H1"}

_SEEN = {}


def cells_from(rid, keys, entry):
    """Body cells reached from `entry` with `keys`, and the doors touched."""
    k = (rid, frozenset(keys))
    if k not in _SEEN:
        sn = {}
        res = L.analyse(rid, set(keys), seen_out=sn)
        _SEEN[k] = (res, sn)
    res, sn = _SEEN[k]
    return sn.get(entry, set()), list(res.get(entry, ([], []))[0])


def touched(cells, cx, cy):
    return any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (x, y) in cells)


_ITEMS = {}


def items(rid):
    """[(id, goal code, x, row, cells, grant keys, story)] of a room."""
    if rid not in _ITEMS:
        _ITEMS[rid] = _items(rid)
    return _ITEMS[rid]


def _items(rid):
    rm, out = ROOMS[rid], []
    g = rm["grid"]
    gifts = {(gf["x"], gf["row"]): list(gf["gives"]) for gf in rm.get("gifts") or []}
    room_gives = [k for k in rm.get("gives") or []]
    for ch in "aKNfS":   # feeder roots first: a node with feeders frees its heart only once they are all clean (B6)
        for _, cells in L._groups(g, ch):
            xs, ys = [c[0] for c in cells], [c[1] for c in cells]
            x, y = (min(xs) + max(xs)) // 2, max(ys)
            if ch == "K":
                grant = next((gifts[c] for c in cells if c in gifts), room_gives if not gifts else [])
            elif ch == "N":
                grant = room_gives + ["N:" + rid]   # healed: salas_lib walks through it from then on
            elif ch in "af":
                grant = []          # TAPON:<room> is the model's name for "its plugs open"; the game keeps it in the room
            else:
                grant = []
            out.append((f"{ch}@{x},{y}", ch, x, y, cells, [k for k in grant if not k.startswith("MURO:")], False))
    for p in rm.get("pickups") or []:
        need = set(p.get("needKeys") or [])
        if need - POWERS:
            continue                # a request of the friend (CANTIMPLORA, flag:L8:boss): story state the run does not hold
        out.append((f"objeto {p['key']}", "objeto", p["x"], p["row"], [(p["x"], p["row"])], [], False))
    for t in rm.get("rastros") or []:
        out.append((f"rastro {t['id']}", "rastro", t["x"], t["row"], [(t["x"], t["row"])], [], False))
    if rid == "G1":
        for _, cells in L._groups(g, "A"):   # the friend: with the inscription of G9 he teaches LEER (la-grieta.md GD1)
            x, y = cells[0]
            out.append(("amigo", "A", x, max(c[1] for c in cells), cells, ["LEER"], True))
    return out


def reach(cells, it):
    """The body reaches item `it` from `cells`: any of its grid cells (a node is solid now: its middle is out of reach)."""
    return any(touched(cells, cx, cy) for cx, cy in it[4])


def model_keys(rid, grant, keys):
    """Keys the model holds after a giver of `rid` is used (mundo_recorrido's names: plugs, story)."""
    new = set(k for k in grant)
    if any("f" in row for row in ROOMS[rid]["grid"]):
        new.add("TAPON:" + rid)
    return new


def field_to(rid, keys, cells):
    """{cell: (next, tag, dist)} towards any of `cells` (P.field with item cells instead of a door's)."""
    g = P.graph(rid, tuple(sorted(keys)))
    near = lambda x, y: touched([(x, y)], *cells[0]) if len(cells) == 1 else any(touched([(x, y)], cx, cy) for cx, cy in cells)
    rev, nodes = {}, set(g)
    for a, outs in g.items():
        for b, tag in outs.items():
            nodes.add(b)
            rev.setdefault(b, []).append((a, tag, 1 if tag in ("w", "v", "c") else 40 if tag == "D" else 3))   # the dash only where nothing else goes (F3)
    dist, nxt, q = {}, {}, []
    for n in nodes:
        if near(*n):
            dist[n] = 0
            nxt[n] = (n, "w")
            heapq.heappush(q, (0, n))
    while q:
        c, n = heapq.heappop(q)
        if c > dist.get(n, 1e9):
            continue
        for a, tag, cost in rev.get(n, ()):
            if c + cost < dist.get(a, 1e9):
                dist[a] = c + cost
                nxt[a] = (n, tag)
                heapq.heappush(q, (c + cost, a))
    return {a: (nxt[a][0], nxt[a][1], dist[a]) for a in dist}


# Keys the model counts that the game does not keep as a key: vetas (perks, taken with the button), the shards and
# heart stones (counters) and the ending's choice. They never gate a door, so the checkpoints leave them out.
NOT_KEYS = {"FRAGMENTO", "PIEDRA_CORAZON", "FINAL"}


def game_key(k):
    return not k.startswith(("VETA:", "P:", "N:")) and k not in NOT_KEYS


def leg(rid, entry, keys, exit_door=None, item=None):
    rm = ROOMS[rid]
    d = dict(room=rid, entry=entry, w=len(rm["grid"][0]), h=len(rm["grid"]), boss=bool(rm.get("boss")),
             zone=P.ZONE_OF.get(rid, ""), shot=False, grid=rm["grid"], cells=[], goal="", grant=[], story=False, gx=0, gy=0)
    if item is None:
        d.update(exit=exit_door or "", side=P.side(rid, exit_door) if exit_door else "")
        f = P.field(rid, tuple(sorted(keys)), exit_door) if exit_door else {}
    else:
        iid, code, x, y, cells, grant, story = item
        d.update(exit="@" + iid, side="G", goal=code, grant=[k for k in grant if game_key(k)], story=story, gx=x, gy=y)
        f = field_to(rid, keys, cells)
    for (x, y), ((nx, ny), t, dd) in sorted(f.items()):
        d["cells"] += [x, y, nx, ny, P.tag_code(t), dd]
    return d


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "Builds/expedicion"
    os.makedirs(out_dir, exist_ok=True)
    P.load()
    keys = set(mr.ALWAYS)
    pos = ("G1", "P")
    done_items, entered, legs, order, notes = set(), set(), [], [], []
    all_items = {(rid, it[0]) for rid in ROOMS if not rid.startswith("P") for it in items(rid)}

    cuts = [(0, frozenset(keys))]     # checkpoints: (first leg of a tramo, keys held when it starts)

    def gain(rid, new, why):
        new = set(new) - keys
        if new:
            keys.update(new)
            order.append((sorted(new), rid, why))
            if any(game_key(k) for k in new) and cuts[-1][0] != len(legs):
                cuts.append((len(legs), frozenset(keys)))   # a key won: the next tramo starts from here

    def enter(rid, entry, prev):
        if rid in entered:
            return
        entered.add(rid)
        if ROOMS[rid].get("gives") and not any(ch in "".join(ROOMS[rid]["grid"]) for ch in mr.TAKE):
            gain(rid, mr.gives(rid), "al entrar")       # e.g. S1's cracked wall (MURO:S1)
        for k, srid, need in mr.STORY:
            if srid == rid and need <= keys and k != "LEER":
                gain(rid, {k}, "historia")
        _, doors = cells_from(rid, keys, entry)
        if prev and entry not in doors and (rid, entry) not in ONE_WAY:
            notes.append((rid, "sin-vuelta", f"entrando por {entry} desde {prev} no se vuelve por esa puerta (llaves: "
                                             f"{','.join(sorted(k for k in keys if k in POWERS))})"))

    def bfs(start, allow_last):
        prev, q, found = {start: None}, [start], None
        while q and found is None:
            nq = []
            for st in q:
                rid, entry = st
                cells, doors = cells_from(rid, keys, entry)
                if rid not in entered or any((rid, it[0]) not in done_items and reach(cells, it)
                                             for it in items(rid)):
                    found = st
                    break
                for d in doors:
                    t = P.exit_to(rid, d)
                    if t is None or t in prev or t[0].startswith("P") or (t[0] in LAST and not allow_last):
                        continue
                    prev[t] = (st, d)
                    nq.append(t)
            q = nq
        return prev, q, found

    enter(*pos, None)
    while True:
        # the story's keys once their room was reached and what they need is held (the Well's seal at K5 wants the four
        # memories, and the run comes back to K5 to read it); LEER is the friend's, a goal of its own in G1
        for k, srid, need in mr.STORY:
            if k != "LEER" and k not in keys and srid in entered and need <= keys:
                gain(srid, {k}, "historia")
        # BFS over (room, entry door) from where the run stands, nearest first; the drop into the Well (no way back)
        # only when nothing else is left, so the run finishes the world before the ending
        found = None
        for allow_last in (False, True):
            prev, q, found = bfs(pos, allow_last)
            if found is not None:
                break
        if found is None:
            break
        path, st = [], found
        while prev[st] is not None:
            p, d = prev[st]
            path.append((p[0], p[1], d))
            st = p
        path.reverse()
        for rid, entry, d in path:
            legs.append(leg(rid, entry, keys, exit_door=d))
            nxt = P.exit_to(rid, d)
            enter(nxt[0], nxt[1], rid)
        pos = found
        rid, entry = pos
        enter(rid, entry, None)
        # every item of this room the body reaches from here, one goal leg each; a power won here may open more
        progress = True
        while progress:
            progress = False
            cells, _ = cells_from(rid, keys, entry)
            for it in items(rid):
                if (rid, it[0]) in done_items or not reach(cells, it):
                    continue
                legs.append(leg(rid, entry, keys, item=it))
                done_items.add((rid, it[0]))
                # reached only through dry root: the stomp broke it for good, the way out climbs through (G3, B1, G4)
                if "PISOTON" in keys and any("p" in row for row in ROOMS[rid]["grid"]) and \
                        not reach(cells_from(rid, keys - {"PISOTON"}, entry)[0], it):
                    gain(rid, {"P:" + rid}, it[0])   # salas_lib: its dry roots stay broken
                if it[5]:
                    before = set(keys)
                    gain(rid, model_keys(rid, it[5], keys), it[0])
                    if keys != before:
                        progress = True
                        break
                elif it[1] == "f":
                    gain(rid, {"TAPON:" + rid}, it[0])
    legs.append(leg(pos[0], pos[1], keys))     # the last room: entered, nothing more
    plan = dict(name="expedicion", zone="mundo", group=sorted(entered), legs=legs,
                missing=sorted(f"{r}:{i}" for r, i in all_items - done_items))
    json.dump(plan, open(os.path.join(out_dir, "expedicion.json"), "w"), separators=(",", ":"))
    # the tramos, key to key: each one its own plan, started at its first leg's door with the keys of its checkpoint,
    # ending with an idle leg in the room of its last goal (the driver checks what that goal gave)
    lines = []
    for n, (a, ks) in enumerate(cuts):
        b = cuts[n + 1][0] if n + 1 < len(cuts) else len(legs)
        part = [dict(l) for l in legs[a:b]]
        if not part:
            continue
        last = part[-1]
        if last["exit"]:
            idle = dict(last); idle.update(exit="", side="", cells=[], goal="", grant=[], story=False)
            part.append(idle)
        name = f"tramo-{n:02d}"
        path = os.path.abspath(os.path.join(out_dir, name + ".json"))
        rooms = sorted({l["room"] for l in part})
        json.dump(dict(name=name, zone="mundo", group=rooms, legs=part, missing=[]), open(path, "w"), separators=(",", ":"))
        kk = sorted(k for k in ks if game_key(k) and ":" not in k)
        flags = sorted(k for k in ks if game_key(k) and ":" in k)
        lines.append(f"{path} {part[0]['room']} {part[0]['entry']} {','.join(kk) or '-'} {';'.join(flags) or '-'} {','.join(rooms)}")
    open(os.path.join(out_dir, "tramos.txt"), "w").write("\n".join(lines) + "\n")
    print(f"Tramos de llave a llave: {len(lines)} (tramos.txt)")
    goals = sum(1 for l in legs if l["side"] == "G")
    print(f"Expedición: {len(legs)} tramos ({goals} objetivos), {len(entered)} salas de {sum(1 for r in ROOMS if not r.startswith('P'))}")
    print("Poderes en orden:")
    for new, rid, why in order:
        print(f"  {rid:4s} {','.join(new)}  ({why})")
    never_rooms = sorted(r for r in ROOMS if not r.startswith("P") and r not in entered)
    if never_rooms:
        print(f"Salas nunca alcanzadas: {' '.join(never_rooms)}")
    if plan["missing"]:
        print(f"Objetivos nunca alcanzados: {len(plan['missing'])}")
        for m in plan["missing"]:
            print(f"  {m}")
    for rid, c, t in notes:
        print(f"  observación {rid:4s} {c}: {t}")


if __name__ == "__main__":
    main()
