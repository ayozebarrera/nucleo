#!/usr/bin/env python3
"""Still images for social media (production/press/redes/{carruseles,posts,stories}/...), from frames the game itself
recorded (tools/press/redes.sh --keep, tools/press/mundo-vivo.sh --keep: Builds/press-tmp/frames/<shot>/fNNNNN.jpg) or
from the itch screenshots. The game's pixels are only ever cropped and blown up by whole numbers (1x or 2x, nearest
neighbour); the lettering is the game's own (tools/press/rotulo.py), on the kit's dark panel with the carved line.

  imagenes.py [--only <substring>]     builds every line of tools/press/redes/imagenes.txt, in ES and EN where it has text

tools/press/redes/imagenes.txt, one image per line:
  out|kind|source|x|y|text es|text en|sub es|sub en
    out     path under production/press/redes/ without language or extension (e.g. carruseles/d04-regiones-01)
    kind    gancho  1080x1350: a 1080x1080 window of the frame at (x, y) at 1:1, the hook big in a 270 px band under it
            slide   the same with a smaller title and the subtitle
            cierre  a slide that closes a carousel: the game's logo (production/press/itch/logo.png, the transparent
                    "Ambar vivo" logo of tools/art/logo2d.py --press) laid over the picture's upper right
            nota    1080x1350: a 1080x810 window at (x, y) at 1:1 over a 540 px band of text (dev posts)
            arte    1080x1350: a 540x675 window at (x, y) blown up 2x, no text (one file, no language)
            story   1080x1920: a 540x960 window at (x, y) blown up 2x, the question at the top on a soft shade
    source  a frame (relative to Builds/press-tmp/frames) or a file relative to the repository
    text    "\\n" breaks a line; empty text gives a picture alone
Writes PNGs through ffmpeg (numpy only). Emits files only; it never judges them.
"""
import os, subprocess, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, HERE)
import rotulo  # noqa: E402

FF = "/opt/homebrew/bin/ffmpeg"
FRAMES = os.path.join(ROOT, "Builds/press-tmp/frames")
OUT = os.path.join(ROOT, "production/press/redes")
PANEL = np.array([0x17, 0x15, 0x1a], np.uint8)
LOGO = os.path.join(ROOT, "production/press/itch/logo.png")
LOGO_W, LOGO_CX, LOGO_TOP = 600, 770, 30  # the closing slide's logo: width, centre x and top in the 1080x1080 window


def load(src):
    path = os.path.join(FRAMES, src)
    if not os.path.exists(path): path = os.path.join(ROOT, src)
    raw = subprocess.run([FF, "-nostdin", "-loglevel", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(1080, 1920, 3)


def logo(width):
    """The transparent logo scaled to <width> px (lanczos), as RGBA."""
    raw = subprocess.run([FF, "-nostdin", "-loglevel", "error", "-i", LOGO, "-vf", f"scale={width}:-2:flags=lanczos",
                          "-f", "rawvideo", "-pix_fmt", "rgba", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, width, 4)


def window(img, x, y, w, h, k):
    x = max(0, min(1920 - w, x)); y = max(0, min(1080 - h, y))
    return img[y:y + h, x:x + w].repeat(k, 0).repeat(k, 1)


def paste(dst, art, cx, y):
    """Alpha-blends the RGBA art centred on cx with its top at y."""
    h, w = art.shape[:2]
    x = cx - w // 2
    a = art[..., 3:4].astype(np.float32) / 255.0
    region = dst[y:y + h, x:x + w].astype(np.float32)
    dst[y:y + h, x:x + w] = (art[..., :3] * a + region * (1 - a)).astype(np.uint8)


def lettering(width, items, fallbacks):
    """rotulo.compose with the first scale set that fits."""
    for scales in fallbacks:
        try:
            return rotulo.compose(width, [i.format(*scales) for i in items])
        except ValueError:
            continue
    raise SystemExit(f"lettering does not fit: {items}")


def band(img, y0, y1):
    img[y0:y1] = PANEL
    img[y0, :] = rotulo.INK[:3]; img[y0 + 1, :] = [0x3d, 0x3a, 0x33]


def build(kind, src, x, y, text, sub):
    frame = load(src)
    if kind in ("gancho", "slide", "cierre"):
        img = np.zeros((1350, 1080, 3), np.uint8)
        img[:1080] = window(frame, x, y, 1080, 1080, 1)
        if kind == "cierre":
            paste(img, logo(LOGO_W), LOGO_CX, LOGO_TOP)
        band(img, 1080, 1350)
        if text:
            if kind == "gancho":
                items = ["title:{0}:" + text] + (["gap:10", "rule:{1}", "gap:10", "bone:{1}:" + sub] if sub else [])
                art = lettering(1040, items, [(6, 3), (5, 3), (4, 2)])
            else:
                items = ["title:{0}:" + text] + (["gap:8", "bone:{1}:" + sub] if sub else [])
                art = lettering(1040, items, [(5, 3), (4, 3), (4, 2), (3, 2)])
            paste(img, art, 540, 1080 + max(8, (270 - art.shape[0]) // 2))
    elif kind == "nota":
        img = np.zeros((1350, 1080, 3), np.uint8)
        img[:810] = window(frame, x, y, 1080, 810, 1)
        band(img, 810, 1350)
        items = ["title:{0}:" + text, "gap:10", "rule:{1}", "gap:14", "bone:{1}:" + sub]
        art = lettering(1040, items, [(5, 3), (4, 3), (4, 2)])
        paste(img, art, 540, 810 + max(10, (540 - art.shape[0]) // 2))
    elif kind == "arte":
        img = window(frame, x, y, 540, 675, 2).copy()
    elif kind == "story":
        img = window(frame, x, y, 540, 960, 2).copy()
        if text:
            art = lettering(1000, ["title:{0}:" + text] + (["gap:10", "bone:{1}:" + sub] if sub else []),
                            [(6, 3), (5, 3), (4, 2)])
            top, h = 220, art.shape[0] + 80
            for i in range(h):  # the soft shade the trailer's claims sit on, darkest in the middle
                k = 1 - abs(i / (h - 1) * 2 - 1)
                img[top - 40 + i] = (img[top - 40 + i] * (1 - 0.55 * k ** 0.5)).astype(np.uint8)
            paste(img, art, 540, top)
    else:
        raise SystemExit(f"unknown kind {kind}")
    return img


def main(argv):
    only = argv[argv.index("--only") + 1] if "--only" in argv else ""
    n = 0
    for line in open(os.path.join(ROOT, "tools/press/redes/imagenes.txt"), encoding="utf-8"):
        line = line.rstrip("\n")
        if not line or line.startswith("#"): continue
        out, kind, src, x, y, tes, ten, ses, sen = (line.split("|") + [""] * 9)[:9]
        if only and only not in out: continue
        os.makedirs(os.path.dirname(os.path.join(OUT, out)), exist_ok=True)
        langs = [("es", tes, ses), ("en", ten, sen)] if (tes or ten) else [("", "", "")]
        for lang, t, s in langs:
            img = build(kind, src, int(x or 0), int(y or 0), t, s)
            path = os.path.join(OUT, out + (f"-{lang}" if lang else "") + ".png")
            rotulo.save(path, np.dstack([img, np.full(img.shape[:2], 255, np.uint8)]))
            n += 1
    print(f"imagenes: {n} written under {OUT}")


if __name__ == "__main__":
    main(sys.argv[1:])
