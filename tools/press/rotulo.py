#!/usr/bin/env python3
"""Press lettering outside Unity, in the game's own kit (design/arte/ui-estilo.md): the Tallada font read from
Assets/Nucleo/Data/Resources/font.txt (tools/qa/fuente.py), the title letters baked as PixelUi.BakeTitle bakes them
(amber gradient, ink outline, warm drop shadow), bone text with an ink outline, and the amber crystal with the carved
line under a heading. Used by tools/press/redes.sh for the social clips' hook and end lines, and for the itch art.

  rotulo.py <out.png> <width> <item> [<item>...]
    item   title:<scale>:<text>   a line in the title letters at an integer scale (one font pixel = scale px)
           bone:<scale>:<text>    a line in bone with an ink outline
           rule:<scale>           the carved line with the crystal in its middle (as under the trailer's claims)
           gap:<px>               empty space
  Lines are centred on a transparent canvas <width> px wide (any line wider is an error, never shrunk); "\\n" in a
  text breaks it into lines of the same kind. Writes an RGBA PNG through ffmpeg (numpy only, no PIL).

Emits files only; it never judges them.
"""
import os, subprocess, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "qa"))
import fuente  # noqa: E402

CELL = fuente.CELL
FONT = fuente.load()


def hexc(h, a=255):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)] + [a], dtype=np.uint8)


INK, BONE = hexc("0b0e0d"), hexc("ece3cc")
AMBER, AMBER_L, AMBER_D = hexc("f5b45c"), hexc("f2d27a"), hexc("d97a3e")
GRAD = [hexc("fff1c4"), AMBER_L, AMBER_L, AMBER, AMBER, AMBER, AMBER_D, AMBER_D, hexc("a8552a")]
CRYSTAL = ["...o...", "..owo..", ".ohaao.", "ohaaaro", ".oarro.", "..oro..", "...o..."]
CRYS_C = {"o": INK, "h": AMBER_L, "a": AMBER, "r": AMBER_D, "w": hexc("fffbe3")}


def glyph_mask(s):
    """Font pixels of s on one cell row: bool[h=CELL, w]."""
    w = max(1, fuente.measure(FONT, s))
    m = np.zeros((CELL, w), bool)
    x0 = 0
    for ch in s:
        gw, px = FONT.g.get(ch, FONT.g["?"])
        for (x, y) in px:
            m[y, x0 + x] = True
        x0 += gw + 1
    return m


def neighbours(m):
    """True where any 8-neighbour of m is set."""
    p = np.pad(m, 1)
    out = np.zeros_like(m)
    h, w = m.shape
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            out |= p[1 + dy:1 + dy + h, 1 + dx:1 + dx + w]
    return out


def bake_title(s):
    """PixelUi.BakeTitle: the letters with a 2 px margin, amber gradient from the cap top, ink outline, warm shadow."""
    g = glyph_mask(s)
    tw, th = g.shape[1] + 4, CELL + 3
    on = np.zeros((th, tw), bool)
    on[1:1 + CELL, 2:2 + g.shape[1]] = g
    img = np.zeros((th, tw, 4), np.uint8)
    edge = neighbours(on) & ~on
    below = np.zeros_like(on); below[1:, 1:] = on[:-1, :-1]
    below &= ~on & ~edge
    img[edge] = INK
    img[below] = hexc("3a2418")
    for y in range(th):
        row = y - 1 - FONT.top
        c = AMBER_L if row < 0 else GRAD[min(max(row, 0), len(GRAD) - 1)]
        img[y][on[y]] = c
    return img


def bake_bone(s):
    g = glyph_mask(s)
    on = np.pad(g, 1)
    img = np.zeros(on.shape + (4,), np.uint8)
    img[neighbours(on) & ~on] = INK
    img[on] = BONE
    return img


def bake_rule(width):
    """The carved line (ink over a dark stone line) with the crystal centred on it, 1 px per font pixel."""
    h = 7
    img = np.zeros((h, width, 4), np.uint8)
    img[3, :] = INK
    img[4, :] = hexc("3d3a33")
    cx = width // 2 - 3
    for y, r in enumerate(CRYSTAL):
        for x, ch in enumerate(r):
            if ch in CRYS_C:
                img[y, cx + x] = CRYS_C[ch]
    return img


def up(img, k):
    return img.repeat(k, 0).repeat(k, 1)


def save(path, img):
    h, w = img.shape[:2]
    subprocess.run(["/opt/homebrew/bin/ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba",
                    "-s", f"{w}x{h}", "-i", "-", "-frames:v", "1", "-pix_fmt", "rgba", path], input=img.tobytes(), check=True)


def compose(width, items):
    """The items (see the module doc) stacked and centred on a transparent RGBA canvas <width> px wide."""
    rows, widest = [], 0
    for item in items:
        kind, _, rest = item.partition(":")
        if kind == "gap":
            rows.append(np.zeros((int(rest), 1, 4), np.uint8)); continue
        if kind == "rule":
            k = int(rest); w = max(60, widest // k // 2)
            rows.append(up(bake_rule(w), k)); continue
        k, _, text = rest.partition(":")
        for line in text.replace("\\n", "\n").split("\n"):
            art = up(bake_title(line) if kind == "title" else bake_bone(line), int(k))
            widest = max(widest, art.shape[1])
            rows.append(art)
    H = sum(r.shape[0] for r in rows)
    canvas = np.zeros((H, width, 4), np.uint8)
    y = 0
    for r in rows:
        h, w = r.shape[:2]
        if w > width: raise ValueError(f"rotulo: a line is {w} px, wider than {width}")
        x = (width - w) // 2
        canvas[y:y + h, x:x + w] = r
        y += h
    return canvas


def main(argv):
    out, width = argv[0], int(argv[1])
    try:
        canvas = compose(width, argv[2:])
    except ValueError as e:
        sys.exit(str(e))
    save(out, canvas)
    print(f"{out} {width}x{canvas.shape[0]}")


if __name__ == "__main__":
    main(sys.argv[1:])
