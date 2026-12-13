#!/usr/bin/env python3
"""First-visit reach of the whole world (bug 2026-12-13: G10's canal door was buried, its fragment islet and M1's trace
island stood out of a swim's reach; the zone plans never walked those rooms with the keys the player has on arrival).

Walks the world in the order the keys are won (tools/qa/recorrido_mundo_plan.spheres, the same model as
tools/design/mundo_recorrido.py) and looks at every room with the keys held each time it is reached, from the doors the
walk really enters it by. For each room it lists:
  sala-sin-salida      an entrance from which, with the keys held, no door at all is reached (a trap)
  item-nunca           an altar, rest altar, pickup or trace never touched, even with every key of the walk
  puerta-nunca         a door never touched, even with every key of the walk
  item-vuelta          an altar, rest altar, pickup or trace not touched on the first visit; the keys that first reach it
                       are named. Fine when the return is designed (a niche behind a reinforced wall): the item is then
                       listed in design/mapa/vuelta-luego.json with the reason, and printed as "aceptado".
Observations only: tools/qa/primera-visita.sh is the gate that counts them.

Usage: python3 tools/qa/primera_visita.py [--json <out.json>]
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import recorrido_mundo_plan as P  # noqa: E402
import salas_lib as L  # noqa: E402

ACCEPT_PATH = os.path.join(ROOT, "design", "mapa", "vuelta-luego.json")
POWERS = {a["key"] for a in json.load(open(os.path.join(ROOT, "Assets/Nucleo/Data/abilities.json"), encoding="utf-8"))["abilities"]} | {"AGUA"}


def items(r):
    """[(id, x, row, keys needed to take it)] of a room: altars K, rest altars S, pickups and traces."""
    out = []
    for y, row in enumerate(r["grid"]):
        for x, c in enumerate(row):
            if c in "KS":
                out.append((f"{'altar' if c == 'K' else 'descanso'}@{x},{y}", x, y, set()))
    for p in r.get("pickups") or []:
        # only the powers in needKeys gate the reach; the friend's requests (CANTIMPLORA, flag:L8:boss) are story state
        # the walk does not model, and the campamento tests own them
        need = {k for k in (p.get("needKeys") or []) if k in POWERS}
        out.append((f"objeto {p['key']}@{p['x']},{p['row']}", p["x"], p["row"], need))
    for t in r.get("rastros") or []:
        out.append((f"rastro {t['id']}@{t['x']},{t['row']}", t["x"], t["row"], set()))
    return out


def touched(cells, cx, cy):
    # the same window as the zone gates (salas_*.py, touches): the body at (x, y) reaches that cell
    return any(x - 1 <= cx <= x + 2 and y - 3 <= cy <= y + 1 for (x, y) in cells)


def main():
    out_json = sys.argv[sys.argv.index("--json") + 1] if "--json" in sys.argv else None
    P.load()
    sph = P.spheres()
    accept = json.load(open(ACCEPT_PATH, encoding="utf-8")) if os.path.exists(ACCEPT_PATH) else {}
    first_seen = {}        # room -> sphere index of its first visit
    got = {}               # (room, item id) -> sphere index that first touches it
    doors_got = {}         # room -> doors touched at any sphere
    traps = []
    for i, (keys, _opened, seen) in enumerate(sph):
        for rid in sorted({r for r, _ in seen}):
            r = L.ROOMS[rid]
            entries = sorted({d for rr, d in seen if rr == rid})
            if not entries:
                continue
            first_seen.setdefault(rid, i)
            sn = {}
            res = L.analyse(rid, set(keys), seen_out=sn)
            cells = set().union(*[sn.get(d, set()) for d in entries])
            for d in entries:
                if not res.get(d, ([], []))[0]:
                    traps.append((rid, i, d))
                doors_got.setdefault(rid, set()).update(res.get(d, ([], []))[0])
            for iid, cx, cy, need in items(r):
                if (rid, iid) not in got and need <= set(keys) and touched(cells, cx, cy):
                    got[(rid, iid)] = i
    found, accepted = [], []
    for rid, i, d in sorted(set(traps)):
        found.append((rid, "sala-sin-salida", f"con las llaves de la esfera {i}, desde la puerta {d} no se llega a ninguna puerta"))
    for rid in sorted(first_seen):
        r = L.ROOMS[rid]
        for d in sorted({e["door"] for e in r["exits"]} - doors_got.get(rid, set())):
            found.append((rid, "puerta-nunca", f"la puerta {d} no se toca nunca, ni con todas las llaves"))
        for iid, *_ in items(r):
            j = got.get((rid, iid))
            if j is None:
                found.append((rid, "item-nunca", f"{iid} no se alcanza nunca, ni con todas las llaves"))
            elif j > first_seen[rid]:
                new = sorted(set(sph[j][0]) - set(sph[j - 1][0]))
                text = f"{iid}: no en la primera visita (esfera {first_seen[rid]}); se alcanza con {','.join(new)} (esfera {j})"
                key = f"{rid}:{iid}"
                (accepted if key in accept else found).append((rid, "item-vuelta", text) + ((accept[key],) if key in accept else ()))
    print(f"Primera visita: {len(first_seen)} salas visitadas de {len(L.ROOMS)}, {len(sph)} esferas de llaves")
    for row in accepted:
        print(f"  aceptado    {row[0]:4s} {row[1]}: {row[2]}  -- {row[3]}")
    stale = sorted(set(accept) - {f"{a[0]}:{a[2].split(':')[0]}" for a in accepted})
    for k in stale:
        found.append((k.split(":")[0], "aceptado-sobrante", f"{k} está en vuelta-luego.json pero ya no hace falta (quitarlo)"))
    if found:
        print(f"\nPROBLEMAS: {len(found)}")
        for rid, c, t in found:
            print(f"  {rid:4s} {c}: {t}")
    else:
        print("  Sin PROBLEMAS (salas sin salida, puertas o items inalcanzables, items que piden volver sin estar previstos).")
    if out_json:
        json.dump(dict(problems=found, accepted=accepted), open(out_json, "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
