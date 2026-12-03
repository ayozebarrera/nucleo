#!/usr/bin/env python3
"""Analiza el grafo de salas y llaves (design/mapa/grafo.json).

Emite observaciones, nunca veredictos (CLAUDE.md, Context Management): qué es alcanzable, en qué orden se consiguen las
llaves ("esferas"), qué salas no se alcanzan nunca, dónde hay vueltas atrás y desde dónde no se puede volver al frente
de juego con las llaves que se tienen en ese momento (posibles trampas).

Uso: python3 tools/design/grafo.py [ruta/grafo.json] [--dot salida.dot]
"""
import json
import sys
from collections import deque

COUNTED = {"FRAGMENTO", "PIEDRA_CORAZON"}  # se cuentan, no abren nada


def load(path):
    g = json.load(open(path, encoding="utf-8"))
    adj = {r: [] for r in g["rooms"]}
    for e in g["edges"]:
        a, b = e[0], e[1]
        req = set(e[2]) if len(e) > 2 else set()
        note = e[3] if len(e) > 3 else ""
        oneway = note.startswith("oneway")
        for r in (a, b):
            if r not in adj:
                print(f"  ! arista con sala desconocida: {r}")
        adj[a].append((b, req, note))
        if not oneway:
            adj[b].append((a, req, note))
    return g, adj


def reach(adj, start, keys):
    seen, q = {start}, deque([start])
    while q:
        r = q.popleft()
        for b, req, _ in adj[r]:
            if b not in seen and req <= keys:
                seen.add(b)
                q.append(b)
    return seen


def main():
    args = sys.argv[1:]
    path = next((a for a in args if a.endswith(".json")), "design/mapa/grafo.json")
    g, adj = load(path)
    rooms, start = g["rooms"], g["start"]
    zone_order = list(g["zones"].keys())

    keys, frags, spheres, got_in = set(), 0, [], {}
    taken = set()
    while True:
        here = reach(adj, start, keys)
        new = []
        for r in sorted(here, key=lambda x: (zone_order.index(rooms[x]["zone"]), x)):
            if r in taken:
                continue
            for k in rooms[r].get("gives", []):
                if k in COUNTED:
                    frags += 1
                elif k not in keys:
                    new.append(k)
                    got_in[k] = r
            taken.add(r)
        spheres.append((len(here), new))
        if not new:
            break
        keys |= set(new)

    final_reach = reach(adj, start, keys)
    print(f"Grafo: {len(rooms)} salas, {len(g['edges'])} conexiones, inicio {start}\n")
    print("Orden de llaves (cada esfera = lo que se puede conseguir con lo anterior):")
    for i, (n, new) in enumerate(spheres):
        if new:
            print(f"  esfera {i}: {n:2d} salas alcanzables -> " + ", ".join(f"{k} ({got_in[k]} {rooms[got_in[k]]['name']})" for k in new))
    print(f"  final: {len(final_reach)} salas alcanzables con todas las llaves; fragmentos opcionales: {frags}")

    missing = [r for r in rooms if r not in final_reach]
    print("\nSalas que no se alcanzan nunca:", ", ".join(missing) if missing else "ninguna")
    endings = [r for r in rooms if rooms[r].get("ending")]
    print("Final alcanzable:", ", ".join(f"{e} {'sí' if e in final_reach else 'NO'}" for e in endings))

    # Backtracking: edges in an earlier zone that need a key found in a later zone.
    print("\nVueltas atrás (puertas de una zona que se abren con una llave de una zona posterior):")
    seen_bt = set()
    for a in rooms:
        for b, req, _ in adj[a]:
            for k in req:
                if k in got_in:
                    src_zone = rooms[got_in[k]]["zone"]
                    za = rooms[a]["zone"]
                    if zone_order.index(src_zone) > zone_order.index(za) and (a, b, k) not in seen_bt and (b, a, k) not in seen_bt:
                        seen_bt.add((a, b, k))
                        print(f"  {a} {rooms[a]['name']} <-> {b} {rooms[b]['name']}: necesita {k} (de {rooms[got_in[k]]['zone']})")

    # Softlocks: from every room reachable at each stage, with the keys held then, keep playing (collect whatever is
    # reachable from there, repeat) and see whether the ending can still be reached.
    def can_finish(room, held):
        held = set(held)
        while True:
            here = reach(adj, room, held)
            if any(rooms[x].get("ending") for x in here):
                return True
            new = {k for x in here for k in rooms[x].get("gives", []) if k not in COUNTED} - held
            if not new:
                return False
            held |= new

    print("\nTrampas (salas alcanzables desde las que ya no se puede terminar el juego):")
    keys_t, traps = set(), set()
    for i, (_, new) in enumerate(spheres):
        for r in reach(adj, start, keys_t):
            if (r, frozenset(keys_t)) in traps:
                continue
            if not can_finish(r, keys_t):
                traps.add((r, frozenset(keys_t)))
                print(f"  esfera {i}: atrapado en {r} {rooms[r]['name']} con {sorted(keys_t) or 'ninguna llave'}")
        keys_t |= set(new)
    if not traps:
        print("  ninguna: desde cualquier sala alcanzable, en cualquier momento, se puede llegar al final")

    by_zone = {}
    for r in rooms:
        by_zone.setdefault(rooms[r]["zone"], 0)
        by_zone[rooms[r]["zone"]] += 1
    print("\nSalas por zona:", ", ".join(f"{z} {n}" for z, n in by_zone.items()))

    if "--mermaid" in args:
        out = args[args.index("--mermaid") + 1]
        lines = ["flowchart TB"]
        for z in zone_order:
            lines.append(f'  subgraph {z}["{g["zones"][z]}"]')
            for r, d in rooms.items():
                if d["zone"] == z:
                    gives = (" ⟶ " + ", ".join(d.get("gives", []))) if d.get("gives") else ""
                    lines.append(f'    {r}["{r} {d["name"]}{gives}"]')
            lines.append("  end")
        for e in g["edges"]:
            req = " + ".join(e[2]) if len(e) > 2 and e[2] else ""
            oneway = len(e) > 3 and e[3].startswith("oneway")
            arrow = "-->" if oneway else "---"
            lines.append(f"  {e[0]} {arrow}|{req}| {e[1]}" if req else f"  {e[0]} {arrow} {e[1]}")
        open(out, "w", encoding="utf-8").write("\n".join(lines) + "\n")
        print(f"\nMermaid escrito en {out}")

    if "--dot" in args:
        out = args[args.index("--dot") + 1]
        lines = ["graph nucleo {", "  rankdir=TB; node [shape=box, fontname=Helvetica, fontsize=10];"]
        colors = {"P": "#d6ccb4", "G": "#7d9a6e", "B": "#3e8c3a", "L": "#4fd0c4", "R": "#a99f8f", "N": "#d055c9"}
        for z in zone_order:
            lines.append(f'  subgraph cluster_{z} {{ label="{g["zones"][z]}"; style=rounded;')
            for r, d in rooms.items():
                if d["zone"] == z:
                    gives = ("\\n+" + ",".join(d.get("gives", []))) if d.get("gives") else ""
                    lines.append(f'    {r} [label="{r} {d["name"]}{gives}", style=filled, fillcolor="{colors.get(z, "#ffffff")}"];')
            lines.append("  }")
        for e in g["edges"]:
            req = ",".join(e[2]) if len(e) > 2 and e[2] else ""
            oneway = len(e) > 3 and e[3].startswith("oneway")
            attrs = [f'label="{req}"'] if req else []
            if oneway:
                attrs.append("dir=forward")
            lines.append(f"  {e[0]} -- {e[1]} [{', '.join(attrs)}];")
        lines.append("}")
        open(out, "w", encoding="utf-8").write("\n".join(lines))
        print(f"\nDOT escrito en {out}")


if __name__ == "__main__":
    main()
