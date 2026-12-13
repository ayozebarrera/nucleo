#!/usr/bin/env python3
"""The rooms an expedition run failed, as one-room plans: re-run only those (tools/qa/expedicion.sh --planes <out>).

Usage: python3 -I tools/qa/expedicion_fallos.py <run dir> <out dir>
Reads <run dir>/planes/tramos.txt (or <run dir>/../planes when --planes pointed elsewhere: give the planes dir as
<run dir>/planes) and <run dir>/logs/tramo-NN.log. For every room leg logged ATASCO or NO DA it writes a plan with that
leg and an idle leg, started at its door with the keys of its tramo plus what the tramo's earlier goals gave.
Writes <out dir>/tramos.txt in the same format. Observes only: the counting is the driver's.
"""
import json
import os
import re
import sys

NOT_KEYS = {"FRAGMENTO", "PIEDRA_CORAZON", "FINAL"}


def main():
    run, out = sys.argv[1], sys.argv[2]
    planes = os.path.join(run, "planes")
    os.makedirs(out, exist_ok=True)
    lines = []
    for row in open(os.path.join(planes, "tramos.txt")):
        parts = row.split()
        if len(parts) < 6:
            continue
        plan_path, _, _, keys, flags, _ = parts
        name = os.path.basename(plan_path)[:-5]
        log = os.path.join(run, "logs", name + ".log")
        if not os.path.exists(log):
            continue
        plan = json.load(open(plan_path))
        legs = plan["legs"]
        idx, bad = -1, set()
        for ln in open(log, errors="replace"):
            if "[Mundo] entra " in ln:
                idx += 1
            elif ("[Mundo] sala " in ln and "ATASCO" in ln) or "[Expedicion] NO DA" in ln:
                bad.add(max(0, idx))
        held = set(k for k in keys.split(",") if k != "-")
        for i, l in enumerate(legs):
            if i in bad and i < len(legs):
                # from the start of this visit to the room (its goal legs before it: a node purified, a root stomped)
                a = i
                while a > 0 and legs[a - 1]["room"] == l["room"] and legs[a - 1]["entry"] == l["entry"] and \
                        legs[a - 1].get("side") == "G":
                    a -= 1
                # the idle end: in the room the leg leads to (a door), or this one (a goal)
                idle = dict(legs[i + 1] if l.get("side") != "G" and i + 1 < len(legs) else l)
                idle.update(exit="", side="", cells=[], goal="", grant=[], story=False)
                mini = dict(name=f"{name}-{i:03d}", zone="mundo", group=sorted({l["room"], idle["room"]}), legs=legs[a:i + 1] + [idle], missing=[])
                pre = set(held)
                for k in range(a, i):
                    pre -= set(legs[k].get("grant") or [])       # what this visit's own goals give, they give again
                path = os.path.abspath(os.path.join(out, f"{name}-{i:03d}.json"))
                json.dump(mini, open(path, "w"), separators=(",", ":"))
                lines.append(f"{path} {l['room']} {l['entry']} {','.join(sorted(pre)) or '-'} {flags} {l['room']}")
            for k in l.get("grant") or []:
                if not k.startswith("VETA:") and k not in NOT_KEYS:
                    held.add(k)
    open(os.path.join(out, "tramos.txt"), "w").write("\n".join(lines) + ("\n" if lines else ""))
    print(f"{len(lines)} salas que repetir -> {out}/tramos.txt")


if __name__ == "__main__":
    main()
