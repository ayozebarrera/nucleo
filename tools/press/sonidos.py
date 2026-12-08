#!/usr/bin/env python3
"""Builds the trailer's sound-effects stem from the sounds the game played while each shot was recorded.

tools/press/trailer.sh records every shot with -nucleoRecord, which writes <shot>/sonidos.tsv (frame, clip, mix volume,
pan). This reads the edit list (one line per shot: frames dir, first frame in the trailer, frames used and, optionally,
the first recorded frame used, 1-based, when the edit skips the start of a take) and writes an
ffmpeg input list and filter script that lay each clip (Assets/Audio/Sfx/<clip>.wav, the game's synthesized sounds) at
its frame. Ambience, footsteps and UI sounds are left out; a clip repeated within 80 ms is dropped; at most 3 sounds play
at once (each counted for its first 0.5 s; a newcomer over the limit is dropped). Emits files only; it never judges them.

  python3 tools/press/sonidos.py <edit list> <Sfx dir> <out dir> [fps]
    fps: the recorded and edited frame rate (trailer.sh --fps; default 30)
    -> <out dir>/sfx-inputs.txt (one wav per line) and <out dir>/sfx-filter.txt (ends in [sfx]); prints a summary.
"""
import math
import os
import sys
import wave

SKIP_PREFIXES = ("step_", "ui_", "amb_", "wind", "drip", "land_soft", "breath", "lava_", "rockfall_far", "core_heartbeat", "fauna_", "bird")
MAX_AT_ONCE = 3
REPEAT_GAP = 0.08
FPS = 30.0


def duration(path):
    with wave.open(path) as w:
        return w.getnframes() / float(w.getframerate())


def main():
    edit, sfx_dir, out = sys.argv[1], sys.argv[2], sys.argv[3]
    fps = float(sys.argv[4]) if len(sys.argv) > 4 else FPS
    events = []
    for line in open(edit, encoding="utf-8"):
        parts = line.split()
        if len(parts) not in (3, 4):
            continue
        shot, first, used = parts[0], int(parts[1]), int(parts[2])
        skip = int(parts[3]) - 1 if len(parts) == 4 else 0
        tsv = os.path.join(shot, "sonidos.tsv")
        if not os.path.exists(tsv):
            continue
        for row in open(tsv, encoding="utf-8"):
            cols = row.rstrip("\n").split("\t")
            if len(cols) != 4:
                continue
            frame, clip, vol, pan = int(cols[0]) - skip, cols[1], float(cols[2]), float(cols[3])
            if frame < 0 or frame >= used or vol <= 0.001:
                continue
            if clip.startswith(SKIP_PREFIXES):
                continue
            path = os.path.join(sfx_dir, clip + ".wav")
            if not os.path.exists(path):
                continue
            events.append(((first + frame) / fps, clip, vol, pan, path))
    events.sort()
    kept, last, playing = [], {}, []
    durs = {}
    for t, clip, vol, pan, path in events:
        if clip in last and t - last[clip] < REPEAT_GAP:
            continue
        d = durs.setdefault(path, duration(path))
        playing = [p for p in playing if p > t]
        if len(playing) >= MAX_AT_ONCE:
            continue
        playing.append(t + min(d, 0.5))
        last[clip] = t
        kept.append((t, clip, vol, pan, path))
    paths = sorted({e[4] for e in kept})
    index = {p: i for i, p in enumerate(paths)}
    uses = {p: [e for e in kept if e[4] == p] for p in paths}
    lines = []
    for p in paths:
        n = len(uses[p])
        src = f"[{index[p]}:a]aformat=sample_rates=48000:channel_layouts=mono"
        if n == 1:
            lines.append(f"{src}[c{index[p]}_0];")
        else:
            lines.append(f"{src},asplit={n}" + "".join(f"[c{index[p]}_{k}]" for k in range(n)) + ";")
    labels = []
    for p in paths:
        for k, (t, clip, vol, pan, _) in enumerate(uses[p]):
            a = (max(-1.0, min(1.0, pan)) * 0.6 + 1.0) * math.pi / 4.0  # equal-power pan, kept gentle
            l, r = math.cos(a) * math.sqrt(2.0), math.sin(a) * math.sqrt(2.0)
            ms = int(round(t * 1000))
            lab = f"e{index[p]}_{k}"
            lines.append(f"[c{index[p]}_{k}]volume={vol:.3f},pan=stereo|c0={l:.3f}*c0|c1={r:.3f}*c0,adelay={ms}|{ms}[{lab}];")
            labels.append(f"[{lab}]")
    if labels:
        lines.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest[sfx]")
    with open(os.path.join(out, "sfx-inputs.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(paths) + ("\n" if paths else ""))
    with open(os.path.join(out, "sfx-filter.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    names = {}
    for e in kept:
        names[e[1]] = names.get(e[1], 0) + 1
    print(f"  sfx: {len(kept)} of {len(events)} sounds kept, {len(paths)} clips: "
          + ", ".join(f"{k} x{v}" for k, v in sorted(names.items(), key=lambda x: -x[1])))


if __name__ == "__main__":
    main()
