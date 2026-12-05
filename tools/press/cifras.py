#!/usr/bin/env python3
"""Counts the numbers the trailer claims (press.trailer.* in loc/es.json) straight from the game data, and prints them
next to the claims. Emits observations only; it never judges them.

  python3 tools/press/cifras.py
"""
import glob
import json
import os
import re

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
DATA = os.path.join(ROOT, "Assets", "Nucleo", "Data")
ENEMY_CELLS = "eobqgjzuyWsxd"  # tools/design/salas_lib.py legend

zones, rooms, bosses, enemies = [], 0, [], set()
for f in sorted(glob.glob(os.path.join(DATA, "Zones", "*.json"))):
    z = json.load(open(f, encoding="utf-8"))
    zones.append(z["zone"])
    for r in z["rooms"]:
        rooms += 1
        if r.get("boss"):
            bosses.append(r["id"])
        enemies.update(c for row in r["grid"] for c in row if c in ENEMY_CELLS)
src = open(os.path.join(ROOT, "Assets", "Nucleo", "Scripts", "Gameplay", "Completion.cs"), encoding="utf-8").read()
abilities = re.search(r"Abilities\s*=\s*\{([^}]*)\}", src).group(1).count('"') // 2
trails = len(json.load(open(os.path.join(DATA, "Resources", "rastros.json"), encoding="utf-8"))["trails"])
logros = len(json.load(open(os.path.join(DATA, "Resources", "logros.json"), encoding="utf-8"))["achievements"])

print(f"zones (without the village P): {len([z for z in zones if z != 'P'])}  {zones}")
print(f"rooms: {rooms}")
print(f"boss rooms: {len(bosses)}  {bosses}")
print(f"small enemy kinds placed in rooms: {len(enemies)}")
print(f"abilities (Completion.Abilities): {abilities}")
print(f"traces (rastros.json trails): {trails}")
print(f"achievements: {logros}")
loc = json.load(open(os.path.join(DATA, "Resources", "loc", "es.json"), encoding="utf-8"))
for k, v in loc.items():
    if k.startswith("press.trailer."):
        print(f"claim {k}: {v!r}")
