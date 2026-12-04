#!/usr/bin/env python3
"""Writes design/mapa/mapa-completo.html: the whole world on one page, as the game's world page lays it out (every room
of Assets/Nucleo/Data/Zones/*.json on its mapxy cells, tools/design/mapa_mundo.py / WorldMap.cs), with the doors that
join rooms not side by side drawn as lines, and which powers each room gives and asks for. Emits a picture of the data,
never a verdict.

Usage: python3 -I tools/design/mapa_completo.py   (rerun after any change to salas_*.py or grafo.json)
"""
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import mapa_layout as ml  # noqa: E402
import mapa_mundo as mm  # noqa: E402

# Cells that need a key (salas_lib.py legend).
NEEDS = {"c": "PURIFICAR", "v": "LIANAS", "L": "LEER", "p": "PISOTON", "r": "CORAZON", "m": "SETAS",
         "w": "AGUA", "F": "FUERZA", "D": "CARGA", "n": "LANZAR"}


def main():
    graph = json.load(open(os.path.join(ROOT, "design/mapa/grafo.json"), encoding="utf-8"))
    colors = json.load(open(os.path.join(ROOT, "Assets/Nucleo/Data/mapa-color.json"), encoding="utf-8"))
    world = mm.load()
    rooms, zn = {}, {}
    for p in sorted(glob.glob(os.path.join(ROOT, "Assets/Nucleo/Data/Zones/*.json"))):
        z = json.load(open(p, encoding="utf-8"))
        zn[z["zone"]] = z.get("name", z["zone"])
    for rid, r in world.items():
        cw, ch = mm.cells(r)
        w, h = ml.size(r)
        cells = "".join(r["grid"])
        gives = list(r.get("gives") or [])
        for gift in r.get("gifts") or []:
            gives += gift["gives"]
        rooms[rid] = {
            "id": rid, "name": r["name"], "zone": r["zone"], "x": r["mapX"] * mm.CELL_W, "y": r["mapY"] * mm.CELL_H,
            "w": cw * mm.CELL_W, "h": ch * mm.CELL_H, "tw": w, "th": h,
            "built": True, "boss": bool(r.get("boss")), "rest": "S" in cells,
            "gives": sorted(set(gives)), "needs": sorted({k for c, k in NEEDS.items() if c in cells}),
            "note": r.get("note", ""),
        }
    friend = graph["rooms"].get("C1", {})
    if "G1" in rooms:
        rooms["G1"]["gives"] = sorted(set(rooms["G1"]["gives"]) | set(friend.get("gives", [])))  # the friend lives in G1
    # Doors whose rooms do not meet on the world page (a pair further apart, a fall point) are drawn as lines.
    links = []
    for lk in mm.links(world):
        if mm.classify(world, {i: (q["mapX"], q["mapY"]) for i, q in world.items()}, lk)[0]:
            links.append({"a": lk[0], "b": lk[2], "keys": [], "note": f"{lk[0]}.{lk[1]} <-> {lk[2]}.{lk[3]}"})
    keys = graph["keys"]
    zc = {z["zone"]: "#" + z["purified"] for z in colors["zones"]}
    data = {"rooms": list(rooms.values()), "links": links, "zn": zn, "zc": zc,
            "keys": {k: v for k, v in keys.items() if not k.startswith("MEMORIA") and k not in ("FRAGMENTO",)}}
    tpl = open(os.path.join(ROOT, "tools/design/mapa_completo.html"), encoding="utf-8").read()
    blob = json.dumps(data, ensure_ascii=False).replace("</", "<\\/")
    out = os.path.join(ROOT, "design/mapa/mapa-completo.html")
    open(out, "w", encoding="utf-8").write(tpl.replace("__DATA__", blob))
    print(f"{out}: {len(rooms)} salas, {len(links)} puertas dibujadas como línea")


if __name__ == "__main__":
    main()
