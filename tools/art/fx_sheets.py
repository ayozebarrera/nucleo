#!/usr/bin/env python3
"""Packs pixelfx sprite sheets (MIT, github.com/patch-gg/pixelfx) for Nucleo: keeps every Nth frame from a start frame,
drops trailing empty frames, re-tiles them and writes a small JSON next to the PNG in Assets/Art/FX/.
Uses ImageMagick. Usage: tools/art/fx_sheets.py <pixelfx out dir>"""
import json, math, os, subprocess, sys

SPEC = {  # name: (start frame, step)
    "purify-slam": (0, 2), "heavy-landing": (0, 2), "punch-hit": (0, 1), "hit-spark": (0, 1), "wall-break": (0, 2),
    "crust-dissolve": (30, 2), "node-break": (0, 1), "dust-poof": (0, 2), "boss-quake": (0, 2), "drip-splash": (0, 2),
    "rest-glow": (0, 2), "player-hurt": (0, 1),
}
src, dst = sys.argv[1], "Assets/Art/FX"
tmp = os.path.join(src, "_frames"); os.makedirs(tmp, exist_ok=True)
for name, (start, step) in SPEC.items():
    meta = json.load(open(os.path.join(src, name + ".json")))
    px = meta["meta"]["pixelfx"]; fw, fh = px["frameSize"]; frames = meta["frames"]
    frames = frames if isinstance(frames, list) else list(frames.values())
    keep = frames[start::step]
    files = []
    for i, f in enumerate(keep):
        r = f["frame"]; out = os.path.join(tmp, f"{name}_{i:03d}.png")
        subprocess.run(["magick", os.path.join(src, name + ".png"), "-crop", f"{r['w']}x{r['h']}+{r['x']}+{r['y']}", "+repage", out], check=True)
        files.append(out)
    # drop trailing frames that are (almost) fully transparent
    while len(files) > 2:
        mean = float(subprocess.run(["magick", files[-1], "-alpha", "extract", "-format", "%[fx:mean]", "info:"], capture_output=True, text=True).stdout or 0)
        if mean > 0.0005: break
        files.pop()
    cols = math.ceil(math.sqrt(len(files)))
    subprocess.run(["magick", "montage", *files, "-tile", f"{cols}x", "-geometry", f"{fw}x{fh}+0+0", "-background", "none", os.path.join(dst, name + ".png")], check=True)
    json.dump({"name": name, "frameW": fw, "frameH": fh, "columns": cols, "count": len(files), "fps": px["fps"] / step,
               "pivotX": px["pivot"][0], "pivotY": px["pivot"][1], "source": px["id"]}, open(os.path.join(dst, name + ".fx.json"), "w"), indent=1)
    print(f"{name}: {len(files)} frames, {cols} cols")
