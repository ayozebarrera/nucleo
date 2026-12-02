#!/usr/bin/env python3
"""Nucleo gallery: runs a manifest of captures from a built player, hidden and muted, and collects the PNGs.

Called by tools/qa/galeria.sh (see it for usage). Manifest format: tools/qa/galeria-todas.txt.
Room views (no times) that share keys and extra args are chained in one launch (-nucleoTour); key moments
(with times) get a launch each (-nucleoShots). Launches run in parallel (--jobs); each one is told apart by
its own log path, so other worktrees and other launches of the same app are never touched.
Emits files only: <dest>/<name>.png, <dest>/estado.txt (ok / failed entries), <dest>/logs/.
"""
import argparse
import os
import shutil
import subprocess
import sys
import tempfile
import time

GROUP_MAX = 6          # rooms per tour launch (parallelism vs. start-up cost)
SETTLE = 3.0           # seconds the camera settles in each room of a tour


def parse(path):
    entries = []
    for n, line in enumerate(open(path, encoding="utf-8"), 1):
        line = line.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        f = (line.split("|") + [""] * 5)[:5]
        name, room, keys, times, extra = (x.strip() for x in f)
        if not name or not room:
            sys.exit(f"{path}:{n}: needs at least name|room")
        entries.append({"name": name, "room": room, "keys": keys, "times": times, "extra": extra})
    return entries


def supports_tour(app):
    """Older players (before -nucleoTour) get one launch per room: look for the argument in the game assembly."""
    needle = "-nucleoTour".encode("utf-16-le")
    managed = os.path.join(app, "Contents", "Resources", "Data", "Managed")
    for f in ("Nucleo.Runtime.dll", "Assembly-CSharp.dll"):
        path = os.path.join(managed, f)
        if os.path.exists(path) and needle in open(path, "rb").read():
            return True
    return False


def plan(entries, only, tour=True):
    jobs, cur = [], None
    for e in entries:
        if only and only not in e["name"]:
            continue
        if not e["times"] and not tour:
            e = dict(e, times=str(SETTLE))
        if e["times"]:
            ts = [t.strip() for t in e["times"].split(",") if t.strip()]
            names = [e["name"]] if len(ts) == 1 else [f'{e["name"]}-{i + 1}' for i in range(len(ts))]
            jobs.append({"kind": "shots", "room": e["room"], "keys": e["keys"], "extra": e["extra"],
                         "shots": list(zip(ts, names)), "names": names})
            cur = None
            continue
        if cur and cur["keys"] == e["keys"] and cur["extra"] == e["extra"] and len(cur["tour"]) < GROUP_MAX:
            cur["tour"].append((e["room"], e["name"])); cur["names"].append(e["name"])
        else:
            cur = {"kind": "tour", "room": e["room"], "keys": e["keys"], "extra": e["extra"],
                   "tour": [(e["room"], e["name"])], "names": [e["name"]]}
            jobs.append(cur)
    return jobs


def running(pattern):
    return subprocess.run(["pgrep", "-f", pattern], capture_output=True).returncode == 0


def launch(app, job, out, log):
    args = ["-screen-width", "1920", "-screen-height", "1080", "-screen-fullscreen", "0", "-popupwindow",
            "-nucleoMute", "-nucleoNewGame", "-nucleoOut", out, "-logFile", log, "-nucleoRoom", job["room"]]
    if job["keys"]:
        args += ["-nucleoKeys", job["keys"]]
    if job["kind"] == "tour":
        args += ["-nucleoTour", ",".join(f"{r}={n}" for r, n in job["tour"]), "-nucleoTourSettle", str(SETTLE),
                 "-nucleoInvulnerable"]
        limit = 25 + len(job["tour"]) * (SETTLE + 4)
    else:
        args += ["-nucleoShots", ",".join(f"{t}:{n}" for t, n in job["shots"])]
        limit = 30 + max(float(t) for t, _ in job["shots"]) * 2
    args += job["extra"].split()
    # Own bundle id per build: otherwise `open -n` may launch another worktree's copy (they all share one id).
    subprocess.run([os.path.join(os.path.dirname(os.path.abspath(__file__)), "identidad-unica.sh"), app], check=True)
    subprocess.run(["open", "-g", "-j", "-n", app, "--args"] + args, check=True)
    return time.time(), limit


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--manifest", required=True)
    ap.add_argument("--app", required=True)
    ap.add_argument("--dest", required=True)
    ap.add_argument("--jobs", type=int, default=3)
    ap.add_argument("--only", default="", help="substring of the names to capture")
    a = ap.parse_args()
    app = os.path.abspath(a.app)
    if not os.path.isdir(app):
        sys.exit(f"no player at {app}")
    binpath = os.path.join(app, "Contents", "MacOS")
    dest = os.path.abspath(a.dest)
    os.makedirs(os.path.join(dest, "logs"), exist_ok=True)
    tour = supports_tour(app)
    if not tour:
        print("this player has no -nucleoTour: one launch per room")
    jobs = plan(parse(a.manifest), a.only, tour)
    stage = tempfile.mkdtemp(prefix="nucleo-galeria-")
    t_start = time.time()
    pending = list(enumerate(jobs)); active = []; results = {}
    while pending or active:
        while pending and len(active) < max(1, a.jobs):
            i, job = pending.pop(0)
            out = os.path.join(stage, f"j{i:02d}"); os.makedirs(out)
            log = os.path.join(dest, "logs", f"j{i:02d}-{job['names'][0]}.log")
            if os.path.exists(log):
                os.remove(log)
            started, limit = launch(app, job, out, log)
            # this launch only: the app's full path plus its own log path
            pat = f"{binpath}/.*-logFile {log}"
            for _ in range(40):
                if running(pat):
                    break
                time.sleep(0.25)
            active.append((i, job, out, log, pat, started, limit))
        time.sleep(0.5)
        still = []
        for item in active:
            i, job, out, log, pat, started, limit = item
            alive = running(pat)
            if alive and time.time() - started > limit:
                subprocess.run(["pkill", "-f", pat]); time.sleep(1); alive = False
                results.setdefault(i, []).append("timeout")
            if alive:
                still.append(item); continue
            for n in job["names"]:
                src = os.path.join(out, n + ".png")
                if os.path.exists(src):
                    shutil.copy(src, os.path.join(dest, n + ".png")); print(f"ok   {n}")
                    results.setdefault(i, []).append(None)
                else:
                    print(f"FAIL {n}"); results.setdefault(i, []).append(f"{n}: no PNG (log {os.path.basename(log)})")
        active = still
    shutil.rmtree(stage, ignore_errors=True)
    fails = [r for v in results.values() for r in v if r]
    oks = sum(1 for v in results.values() for r in v if r is None)
    took = time.time() - t_start
    sha = subprocess.run(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--short", "HEAD"],
                         capture_output=True, text=True).stdout.strip()
    with open(os.path.join(dest, "estado.txt"), "w", encoding="utf-8") as f:
        f.write(f"Galería {time.strftime('%Y-%m-%d %H:%M')} (worktree {sha})\nApp: {app}\nManifiesto: {os.path.abspath(a.manifest)}\n")
        f.write(f"Lanzamientos: {len(jobs)}; capturas correctas: {oks}; fallidas: {len(fails)}; tiempo: {took:.0f} s\n")
        for x in fails:
            f.write(f"  - {x}\n")
    print(f"galeria: {oks} ok, {len(fails)} failed, {len(jobs)} launches, {took:.0f} s -> {dest}")
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
