#!/usr/bin/env python3
"""Reads production/press/redes/calendario-30-dias.md and prints, for its music column: the tracks by day, any track
on two days in a row, how many times each track is used, the plan each reel was cut from (tools/press/redes/<clip>.txt
or tools/press/mundo-vivo/*.txt, matched on the "#dia" line or the day of clips.txt) with its own track and start,
and any file of the table missing on disk. Emits observations only; it never judges them.
Usage: python3 tools/press/redes/variedad.py"""
import collections, glob, os, re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(ROOT, "production/press/redes")

def plan_music(path):
    for line in open(path, encoding="utf-8"):
        if line.startswith("musica|"):
            f = line.split("|"); return f[2].lstrip("@"), float(f[3])

plans = {}
for line in open(os.path.join(ROOT, "tools/press/redes/clips.txt"), encoding="utf-8"):
    if line[:1].isdigit():
        day, clip = line.split("|")[:2]; plans[day] = os.path.join(ROOT, f"tools/press/redes/{clip}.txt")
for p in glob.glob(os.path.join(ROOT, "tools/press/mundo-vivo/*.txt")):
    m = re.search(r"^#dia (\d+)", open(p, encoding="utf-8").read(), re.M)
    if m: plans[m.group(1)] = p

rows = [[c.replace("\\|", "|") for c in re.split(r"(?<!\\)\|", l)[1:-1]] for l in open(os.path.join(OUT, "calendario-30-dias.md"), encoding="utf-8")
        if re.match(r"\| \d\d \|", l)]
uses, prev = collections.Counter(), None
for day, kind, files, music, *_ in (map(str.strip, r) for r in rows):
    m = re.match(r"(\S+) @ ([\d.]+) s", music)
    track = m and m.group(1)
    note = ""
    if track:
        uses[track] += 1
        if track == prev: note += f"  SAME TRACK AS DAY {int(day) - 1:02d}"
        pm = plan_music(plans[day]) if day in plans else None
        note += f"  plan {os.path.relpath(plans[day], ROOT)}: {pm[0]} @ {pm[1]:g} s" if pm else "  no plan found"
        if pm and (pm[0] != track or pm[1] != float(m.group(2))): note += "  DIFFERS FROM THE CALENDAR"
    for f in re.findall(r"`([^`]+)`", files):
        for lang in (["-es", "-en"] if "-es|en" in f else [""]):
            ff = f.replace("-es|en", lang)
            if ".." in ff:
                base, rng = re.match(r"(.*-)(\d\d\.\.\d\d)", ff).groups()
                a, b = map(int, rng.split(".."))
                miss = [n for n in range(a, b + 1) if not os.path.exists(os.path.join(OUT, ff.replace(rng, f"{n:02d}")))]
                if miss: note += f"  missing {ff} {miss}"
            elif not os.path.exists(os.path.join(OUT, ff)): note += f"  missing {ff}"
    print(f"d{day} {kind[:28]:28s} {music:28s}{note}")
    prev = track
print("\nuses per track:", ", ".join(f"{t} {n}" for t, n in uses.most_common()))
