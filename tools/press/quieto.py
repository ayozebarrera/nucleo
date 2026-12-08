#!/usr/bin/env python3
"""Trailer QA (tools/press/trailer.sh): the stretches where the golem stands still in a shot. Reads each shot's pos.tsv
(frame, x, y of the golem's feet, written by -nucleoRecord) for the frames the montage uses, and prints every run of
more than --min seconds (default 0.5) in which the feet move less than --eps metres in total. An observation, not a
verdict: a still golem may be fine (a punch, a boss's wind-up); look at the frames.

Usage: quieto.py <montaje.txt> [--min 0.5] [--eps 0.25] [--fps 30]  (--fps: the trailer's frame rate, trailer.sh --fps)
  montaje.txt: one line per shot, "<frames dir> <frame in the montage> <frames used>" (trailer.sh writes it next to the
  segments); the shot uses its first <frames used> frames.
"""
import os
import sys


def runs(pos, used, min_frames, eps):
    out, start = [], 0
    for i in range(1, used + 1):
        if i < used and i in pos and start in pos:
            xs = [pos[k][0] for k in range(start, i + 1) if k in pos]
            ys = [pos[k][1] for k in range(start, i + 1) if k in pos]
            if max(xs) - min(xs) < eps and max(ys) - min(ys) < eps:
                continue
        if i - start > min_frames:
            out.append((start, i))
        start = i
    return out


def main():
    a = sys.argv[1:]
    if not a:
        print(__doc__)
        return 2
    min_s = float(a[a.index("--min") + 1]) if "--min" in a else 0.5
    eps = float(a[a.index("--eps") + 1]) if "--eps" in a else 0.25
    fps = float(a[a.index("--fps") + 1]) if "--fps" in a else 30.0
    for line in open(a[0]):
        p = line.split()
        if len(p) < 3:
            continue
        d, at, used = p[0], int(p[1]), int(p[2])
        f = os.path.join(d, "pos.tsv")
        if not os.path.exists(f):
            continue
        pos = {}
        for row in open(f):
            n, x, y = row.split("\t")
            pos[int(n)] = (float(x), float(y))
        for s, e in runs(pos, used, int(min_s * fps), eps):
            print(f"{os.path.basename(d)}: quieto {s / fps:.2f}-{e / fps:.2f} s ({(e - s) / fps:.2f} s; "
                  f"{(at + s) / fps:.2f} s in the montage)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
