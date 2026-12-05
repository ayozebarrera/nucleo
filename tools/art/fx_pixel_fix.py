#!/usr/bin/env python3
"""Pixel-art pass over two pixelfx sheets (audit row 7, 2026-12-05).

dust-poof: frames 0-3 were a smooth radial glow, spoked rays and a dotted ring (not pixel art, and round halos).
They are redrawn here as a growing, irregular clump of stepped puffs (three hard tones per puff, light from the top
left, no gradient, no ring) with a few chunks of grit flung out, so the sheet reads as one puff from its first frame.
Every frame of dust-poof and hit-spark then gets a hard alpha (>= 50 % opaque or gone): the soft glow halos go.
Colour does not matter much: Fx recolours both sheets per zone material with a palette ramp by brightness
(Assets/Nucleo/Data/Resources/fx-materiales.json), so only the four grey steps below are used.

Uses ImageMagick for PNG in/out (no PIL). Usage: tools/art/fx_pixel_fix.py  (from the repo root; rewrites in place)
"""
import json, math, os, subprocess, tempfile

FX = "Assets/Art/FX"
# the cloud's own grey steps (sampled from frames 4-10): shadow, mid, light, highlight
SHADOW, MID, LIGHT, HIGH = (76, 72, 74), (124, 116, 111), (163, 153, 138), (234, 233, 232)


def load(name):
    w, h = map(int, subprocess.run(["magick", "identify", "-format", "%w %h", f"{FX}/{name}.png"], capture_output=True, text=True, check=True).stdout.split())
    raw = subprocess.run(["magick", f"{FX}/{name}.png", "-depth", "8", "rgba:-"], capture_output=True, check=True).stdout
    return w, h, bytearray(raw)


def save(name, w, h, px):
    with tempfile.NamedTemporaryFile(suffix=".rgba", delete=False) as f:
        f.write(px); tmp = f.name
    subprocess.run(["magick", "-size", f"{w}x{h}", "-depth", "8", f"rgba:{tmp}", "-define", "png:color-type=6", f"{FX}/{name}.png"], check=True)
    os.remove(tmp)


def hard_alpha(px):
    for i in range(0, len(px), 4):
        if px[i + 3] >= 128: px[i + 3] = 255
        else: px[i:i + 4] = b"\0\0\0\0"


def h(i, k, s=7):  # deterministic hash in [0, 1)
    x = math.sin(i * 127.1 + k * 311.7 + s * 74.7) * 43758.5453
    return x - math.floor(x)


def redraw_dust(w, h_, px, meta):
    fw, fh, cols = meta["frameW"], meta["frameH"], meta["columns"]
    pvx, pvy = meta["pivotX"], meta["pivotY"]

    def put(f, x, y, c):
        if 0 <= x < fw and 0 <= y < fh:
            gx, gy = (f % cols) * fw + x, (f // cols) * fh + y
            o = (gy * w + gx) * 4
            px[o:o + 4] = bytes((*c, 255))

    # frame -> (puffs, spread, radius range, grit count, grit reach)
    plan = [(4, 6, (4, 6), 4, 12), (6, 11, (5, 8), 6, 18), (7, 15, (6, 9), 7, 24), (8, 18, (7, 10), 6, 28)]
    for f, (n, spread, (r0, r1), grit, reach) in enumerate(plan):
        o = (f % cols) * fw, (f // cols) * fh
        for y in range(fh):  # clear the old frame
            for x in range(fw):
                i = ((o[1] + y) * w + o[0] + x) * 4
                px[i:i + 4] = b"\0\0\0\0"
        cx, cy = pvx, pvy - 8 - f * 4  # the clump sits on the impact point and climbs to where frame 4's cloud is
        puffs = []
        for i in range(n):
            a = h(i, 1, f) * math.pi * 2
            d = spread * (0.35 + 0.65 * h(i, 2, f))
            px_ = cx + math.cos(a) * d * 1.3  # wider than tall: dust spreads along the ground
            py_ = cy + math.sin(a) * d * 0.55 - (spread * 0.3 if i % 3 == 0 else 0)
            r = r0 + (r1 - r0) * h(i, 3, f)
            puffs.append((px_, py_, r))
        puffs.sort(key=lambda p: -p[1])  # lower puffs first, the ones on top overlap them
        for (bx, by, r) in puffs:
            for y in range(int(by - r) - 1, int(by + r) + 2):
                for x in range(int(bx - r) - 1, int(bx + r) + 2):
                    dx, dy = x + 0.5 - bx, y + 0.5 - by
                    if dx * dx + dy * dy > r * r: continue
                    # light from the top left, three hard tones and a highlight cap
                    lit = (-dx * 0.6 - dy * 0.8) / r
                    c = HIGH if lit > 0.62 else LIGHT if lit > 0.2 else MID if lit > -0.45 else SHADOW
                    put(f, x, y, c)
        for g in range(grit):  # chunks of grit thrown out, 1-2 px, mostly sideways and up
            a = math.pi * (1.05 + 0.9 * h(g, 5, f)) if g % 2 == 0 else math.pi * (0.05 - 0.15 * h(g, 5, f))
            d = reach * (0.6 + 0.4 * h(g, 6, f))
            gx, gy = int(cx + math.cos(a) * d), int(cy + math.sin(a) * d * 0.7)
            size = 2 if h(g, 7, f) < 0.4 else 1
            c = LIGHT if h(g, 8, f) < 0.5 else MID
            for yy in range(size):
                for xx in range(size): put(f, gx + xx, gy + yy, c)


def main():
    meta = json.load(open(f"{FX}/dust-poof.fx.json"))
    w, h_, px = load("dust-poof")
    redraw_dust(w, h_, px, meta)
    hard_alpha(px)
    save("dust-poof", w, h_, px)
    w, h_, px = load("hit-spark")
    hard_alpha(px)
    save("hit-spark", w, h_, px)
    print("dust-poof frames 0-3 redrawn; dust-poof and hit-spark alpha hardened")


if __name__ == "__main__":
    main()
