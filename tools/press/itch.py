#!/usr/bin/env python3
"""The itch.io page art (production/press/itch/): cover, header banner and page background, from 1920x1080 frames the
game itself drew (tools/qa/galeria.sh captures or tools/press/trailer.sh --keep frames). The game's pixels are only
cropped and blown up by whole numbers (nearest neighbour), never resampled; the logo is the in-game "Ambar vivo" logo
(production/press/itch/logo.png, transparent, from tools/art/logo2d.py --press), never redrawn. Shading uses the
brand's ink (#0b0e0d) and the page colour (#121a17, the panels' dark fill, design/arte/ui-estilo.md).

  itch.py portada <src> <out.png> <x> <y> <k> <logo_w> <logo_top> [<shade>]
      630x500 cover: the (630/k)x(500/k) window at (x, y) blown up k times; the logo <logo_w> px wide centred at the
      top (its canvas top at <logo_top>) over a soft ink shade from the top (<shade>: 0..1, default 0.55)
  itch.py banner <src> <out.png> <x> <y> <w> <h> <k> <logo_w> <logo_cx> <logo_top> [<shade>]
      w x h header: the (w/k)x(h/k) window at (x, y) blown up k times, the logo <logo_w> wide centred on <logo_cx>,
      a soft ink shade behind it (a horizontal falloff from the logo's side)
  itch.py fondo <src> <out.png>
      1920x1080 page background: the frame dimmed and desaturated, melting into the page colour at the sides and bottom
Writes PNGs through ffmpeg (numpy only). Emits files only; it never judges them.
"""
import os, subprocess, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
FF = "/opt/homebrew/bin/ffmpeg"
LOGO = os.path.join(ROOT, "production/press/itch/logo.png")
INK = np.array([0x0b, 0x0e, 0x0d], np.float32)
PAGE = np.array([0x12, 0x1a, 0x17], np.float32)


def load(path, w=1920, h=1080):
    raw = subprocess.run([FF, "-nostdin", "-loglevel", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(h, w, 3)


def logo(width):
    raw = subprocess.run([FF, "-nostdin", "-loglevel", "error", "-i", LOGO, "-vf", f"scale={width}:-2:flags=lanczos",
                          "-f", "rawvideo", "-pix_fmt", "rgba", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, width, 4)


def save(img, out, alpha=False):
    h, w = img.shape[:2]
    fmt = "rgba" if alpha else "rgb24"
    subprocess.run([FF, "-nostdin", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", fmt, "-s", f"{w}x{h}",
                    "-i", "-", "-frames:v", "1", "-pix_fmt", fmt, out], input=np.ascontiguousarray(img).tobytes(), check=True)
    print(f"-> {out} ({w}x{h}, {os.path.getsize(out) // 1024} KB)")


def window(img, x, y, w, h, k):
    """The w x h result of blowing up the (w/k)x(h/k) window at (x, y) k times (nearest neighbour)."""
    ww, hh = w // k, h // k
    x = max(0, min(img.shape[1] - ww, x)); y = max(0, min(img.shape[0] - hh, y))
    return img[y:y + hh, x:x + ww].repeat(k, 0).repeat(k, 1)[:h, :w].astype(np.float32)


def paste(dst, art, cx, top):
    h, w = art.shape[:2]; x0 = int(round(cx - w / 2))
    for yy in range(h):
        y = top + yy
        if not 0 <= y < dst.shape[0]: continue
        a0, a1 = max(0, -x0), min(w, dst.shape[1] - x0)
        a = art[yy, a0:a1, 3:4].astype(np.float32) / 255.0
        dst[y, x0 + a0:x0 + a1] = dst[y, x0 + a0:x0 + a1] * (1 - a) + art[yy, a0:a1, :3].astype(np.float32) * a


def smooth(t):
    t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)


def portada(src, out, x, y, k, logo_w, logo_top, shade=0.55):
    W, H = 630, 500
    img = window(load(src), int(x), int(y), W, H, int(k))
    ys = np.arange(H, dtype=np.float32)[:, None, None]
    s = float(shade) * (1 - smooth(ys / (H * 0.5)))  # ink from the top, gone by the middle
    img = img * (1 - s) + INK * s
    paste(img, logo(int(logo_w)), W / 2, int(logo_top))
    save(np.clip(img, 0, 255).astype(np.uint8), out)


def banner(src, out, x, y, w, h, k, logo_w, logo_cx, logo_top, shade=0.5):
    w, h = int(w), int(h)
    img = window(load(src), int(x), int(y), w, h, int(k))
    xs = np.arange(w, dtype=np.float32)[None, :, None]
    d = np.abs(xs - float(logo_cx)) / (float(logo_w) * 0.95)
    s = float(shade) * (1 - smooth(d))
    img = img * (1 - s) + INK * s
    paste(img, logo(int(logo_w)), float(logo_cx), int(logo_top))
    save(np.clip(img, 0, 255).astype(np.uint8), out)


def fondo(src, out):
    img = load(src).astype(np.float32)
    grey = img.mean(axis=2, keepdims=True)
    img = (img * 0.55 + grey * 0.45) * 0.42  # desaturated and dim: the column of text sits over it
    H, W = img.shape[:2]
    ys = np.arange(H, dtype=np.float32)[:, None, None] / H
    xs = np.abs(np.arange(W, dtype=np.float32)[None, :, None] / W - 0.5) * 2
    m = smooth((ys - 0.45) / 0.55) + smooth((xs - 0.55) / 0.45)
    m = np.clip(m, 0, 1)
    img = img * (1 - m) + PAGE * m
    save(np.clip(img, 0, 255).astype(np.uint8), out)


def main(argv):
    kind = argv[1]
    if kind == "portada": portada(argv[2], argv[3], *[float(v) for v in argv[4:]])
    elif kind == "banner": banner(argv[2], argv[3], *[float(v) for v in argv[4:]])
    elif kind == "fondo": fondo(argv[2], argv[3])
    else: sys.exit(f"unknown kind {kind}")


if __name__ == "__main__":
    main(sys.argv)
