#!/usr/bin/env python3
"""Writes design/mapa/mapa-completo.html: the whole world on one page, built rooms at their real size and place
(mapa_layout.py, the same walk the game's map uses) and the unbuilt zones drawn schematically from grafo.json,
lagos-turquesa.md (sizes) and puzzle-del-mundo.md. Emits a picture of the data, never a verdict.

Usage: python3 tools/design/mapa_completo.py   (rerun after any change to salas_*.py or grafo.json)
"""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import mapa_layout as ml  # noqa: E402

# Where each built zone sits on the world map (its own layout starts at its first room): the Pueblo left of G1,
# the Bosque below the Grieta with B1 under G12 (the fall).
OFFSETS = {"pueblo": (-170, 0), "grieta": (0, 0), "bosque": (265, 54)}
# Cells that need a key (salas_lib.py legend).
NEEDS = {"c": "PURIFICAR", "v": "LIANAS", "L": "LEER", "p": "PISOTON", "r": "CORAZON", "m": "SETAS",
         "w": "AGUA", "F": "FUERZA", "D": "CARGA", "n": "LANZAR"}
# Unbuilt rooms: (x, y, w, h). Lagos sizes from lagos-turquesa.md; Ruinas and Núcleo have no sizes yet.
PROPOSED = {
    "G10": (396, 252, 40, 18), "L9": (400, 168, 24, 40), "L1": (504, 170, 46, 24), "L5": (378, 212, 60, 26),
    "L2": (514, 198, 30, 40), "L3": (440, 244, 72, 36), "L4": (396, 284, 40, 30), "L6": (456, 284, 40, 22),
    "L10": (500, 284, 40, 28), "L7": (410, 318, 64, 28), "L8": (478, 318, 64, 26),
    "R1": (548, 320, 34, 20), "R7": (588, 294, 34, 20), "R2": (588, 320, 34, 20), "R3": (588, 344, 34, 20),
    "R4": (628, 344, 34, 20), "R5": (668, 344, 34, 20), "R6": (628, 368, 34, 20), "R8": (668, 368, 34, 20),
    "R9": (708, 368, 40, 24), "N1": (712, 398, 34, 20), "N2": (708, 422, 42, 24), "N3": (718, 450, 24, 18),
}


def main():
    graph = json.load(open(os.path.join(ROOT, "design/mapa/grafo.json"), encoding="utf-8"))
    rooms = {}
    for zone, (ox, oy) in OFFSETS.items():
        data = json.load(open(os.path.join(ROOT, f"Assets/Nucleo/Data/Zones/{zone}.json"), encoding="utf-8"))
        pos = ml.layout(data)
        for r in data["rooms"]:
            w, h = ml.size(r)
            x, y = pos[r["id"]]
            cells = "".join(r["grid"])
            gives = list(r.get("gives") or [])
            for gift in r.get("gifts") or []:
                gives += gift["gives"]
            rooms[r["id"]] = {
                "id": r["id"], "name": r["name"], "zone": r["id"][0], "x": x + ox, "y": y + oy, "w": w, "h": h,
                "built": True, "boss": bool(r.get("boss")), "rest": "S" in cells,
                "gives": sorted(set(gives)), "needs": sorted({k for c, k in NEEDS.items() if c in cells}),
                "note": r.get("note", ""),
            }
    for rid, (x, y, w, h) in PROPOSED.items():
        g = graph["rooms"][rid]
        rooms[rid] = {"id": rid, "name": g["name"], "zone": rid[0], "x": x, "y": y, "w": w, "h": h, "built": False,
                      "boss": "jefe" in g["name"], "rest": False, "gives": g.get("gives", []), "needs": [], "note": ""}
    for e in graph["edges"]:  # unbuilt rooms ask for what their doors ask for
        for a in e[:2]:
            if a in PROPOSED:
                rooms[a]["needs"] = sorted(set(rooms[a]["needs"]) | set(e[2] if len(e) > 2 else []))
    friend = graph["rooms"].get("C1", {})
    rooms["G1"]["gives"] = sorted(set(rooms["G1"]["gives"]) | set(friend.get("gives", [])))  # the friend lives in G1

    def near(a, b):
        ra, rb = rooms[a], rooms[b]
        dx = max(ra["x"] - (rb["x"] + rb["w"]), rb["x"] - (ra["x"] + ra["w"]), 0)
        dy = max(ra["y"] - (rb["y"] + rb["h"]), rb["y"] - (ra["y"] + ra["h"]), 0)
        return dx <= 2 and dy <= 2
    links = [{"a": e[0], "b": e[1], "keys": e[2] if len(e) > 2 else [], "note": e[3] if len(e) > 3 else ""}
             for e in graph["edges"] if e[0] in rooms and e[1] in rooms and not near(e[0], e[1])]
    keys = graph["keys"]
    data = {"rooms": list(rooms.values()), "links": links,
            "keys": {k: v for k, v in keys.items() if not k.startswith("MEMORIA") and k not in ("FRAGMENTO",)}}
    tpl = open(os.path.join(ROOT, "tools/design/mapa_completo.html"), encoding="utf-8").read()
    blob = json.dumps(data, ensure_ascii=False).replace("</", "<\\/")
    out = os.path.join(ROOT, "design/mapa/mapa-completo.html")
    open(out, "w", encoding="utf-8").write(tpl.replace("__DATA__", blob))
    built = sum(r["built"] for r in rooms.values())
    print(f"{out}: {len(rooms)} salas ({built} construidas), {len(links)} enlaces dibujados")


if __name__ == "__main__":
    main()
