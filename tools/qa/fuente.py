#!/usr/bin/env python3
"""Nucleo bitmap fonts outside Unity (rama tipografia): reads the same data PixelUi reads, so what it draws is the font.

  fuente.py hoja <id> <out.png>   sample sheet of font <id> (actual | a | b | c), enlarged, in the kit's colours
  fuente.py anchos                every loc string measured with each font against the current one (observations only)

The current font is parsed from the Source table in PixelUi.cs; the others from Assets/Nucleo/Data/Resources/font-<id>.txt
(format in the header of those files). Writes PNGs with zlib only (no PIL). Emits observations, never a verdict.
"""
import json, os, re, struct, sys, zlib

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CELL = 11          # PixelUi.LineHeight
RES = os.path.join(ROOT, "Assets/Nucleo/Data/Resources")


class Font:
    def __init__(self):
        self.g = {}      # char -> (w, set((x, y)))
        self.top = 2
        self.name = ""


def load_actual():
    f = Font(); f.name = "actual (5x7)"
    src = open(os.path.join(ROOT, "Assets/Nucleo/Scripts/World/PixelUi.cs"), encoding="utf-8").read()
    body = src[src.index("Source ="):src.index("static void BuildFont")]
    for m in re.finditer(r"\('(\\'|.)', \"([^\"]*)\"\)", body):
        c = m.group(1).replace("\\'", "'")
        rows = m.group(2).split("/")
        w = max(len(r) for r in rows)
        px = {(x, y + 2) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == "#" and y + 2 < CELL}
        f.g[c] = (w, px)

    def accent(c, b, kind):
        w, px = f.g[b]; px = set(px); row = 0 if b.isupper() else 1
        if kind == "acute":
            cc = w // 2; px |= {(cc + 1, row), (cc, row + 1)}
        elif kind == "tilde":
            for x in range(w):
                if x % 2 == 1: px.add((x, row))
                elif x < w - 1: px.add((x, row + 1))
        else:
            px |= {(0, row + 1), (w - 1, row + 1)}
        f.g[c] = (w, {(x, y) for x, y in px if 0 <= x < w and 0 <= y < CELL})
    for c, b in zip("áéóúÁÉÍÓÚ", "aeouAEIOU"): accent(c, b, "acute")
    for c, b in zip("ñÑ", "nN"): accent(c, b, "tilde")
    for c, b in zip("üöÜ", "uoU"): accent(c, b, "dots")
    f.g["í"] = (2, {(x, y - 1) for x, y in _rows(".#/#./../#./#./#./#./#.", 2)})
    return f


def _rows(s, row0):
    return {(x, y + row0) for y, r in enumerate(s.split("/")) for x, ch in enumerate(r) if ch == "#"}


def load(fid):
    if fid == "actual": return load_actual()
    f = Font(); marks = {}
    lines = open(os.path.join(RES, f"font-{fid}.txt"), encoding="utf-8").read().split("\n")
    i = 0
    while i < len(lines):
        ln = lines[i].rstrip("\r"); i += 1
        if not ln.strip() or ln.startswith("#"): continue
        t = ln.split(" ")
        if t[0] == "name": f.name = ln[5:]
        elif t[0] == "top": f.top = int(t[1])
        elif t[0] == "@":
            key, row0 = t[1], int(t[2])
            rows = []
            while i < len(lines) and lines[i].strip():
                rows.append(lines[i].rstrip("\r")); i += 1
            w = max(len(r) for r in rows)
            px = {(x, y + row0) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == "#" and 0 <= y + row0 < CELL}
            if key == "space": f.g[" "] = (w, set())
            elif len(key) == 1: f.g[key] = (w, px)
            else: marks[key] = (w, px)
        elif t[0] == "+":
            c, b, mk = t[1], t[2], t[3]; dx = int(t[4]) if len(t) > 4 else 0
            bw, bpx = f.g[b]; mw, mpx = marks[mk]
            ox = (bw - mw + 1) // 2 + dx
            f.g[c] = (bw, set(bpx) | {(x + ox, y) for x, y in mpx if 0 <= x + ox < bw})
    act = load_actual()
    for c, v in act.g.items(): f.g.setdefault(c, v)   # PixelUi does the same: missing glyphs come from the current font
    return f


def measure(f, s):
    if not s: return 0
    return sum(f.g.get(c, f.g["?"])[0] + 1 for c in s) - 1


# ------------------------------------------------------------------ png
def png(path, w, h, rgb):
    raw = b"".join(b"\x00" + bytes(rgb[y * w * 3:(y + 1) * w * 3]) for y in range(h))
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    with open(path, "wb") as o:
        o.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def hexc(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
BG, PANEL, BONE, AMBER, DIM, SHADOW, GRID = hexc("17151a"), hexc("2a2925"), hexc("ece3cc"), hexc("f5b45c"), hexc("8f8a78"), hexc("08090a"), hexc("221f24")


class Canvas:
    def __init__(self, w, h, bg):
        self.w, self.h = w, h; self.px = bytearray(bg * (w * h))

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.px[(y * self.w + x) * 3:(y * self.w + x) * 3 + 3] = bytes(c)

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w): self.put(xx, yy, c)

    def text(self, f, x, y, s, c, scale=1, shadow=True):
        for pass_, col, off in ((0, SHADOW, scale), (1, c, 0)):
            if pass_ == 0 and not shadow: continue
            cx = x
            for ch in s:
                w, px = f.g.get(ch, f.g["?"])
                for gx, gy in px: self.rect(cx + gx * scale + off, y + gy * scale + off, scale, scale, col)
                cx += (w + 1) * scale


SAMPLE = [
    ("ABCDEFGHIJKLMNÑOPQRSTUVWXYZ", AMBER),
    ("abcdefghijklmnñopqrstuvwxyz", BONE),
    ("0123456789  ÁÉÍÓÚ áéíóú üöÜ", BONE),
    (".,:;!¡?¿-–—_·…()/'\"%+=›<>×*  ←↑↓→", BONE),
    ("¿Quieres hablar? ¡Pulsa ↑ para hablar!", BONE),
    ("El gólem despertó bajo la Grieta; su núcleo", BONE),
    ("late ámbar entre raíces y losas antiguas.", BONE),
    ("Continuar  Opciones  Logros  Salir", DIM),
]


def hoja(fid, out):
    f = load(fid)
    Z = 4                    # one font pixel = 4 sheet pixels (the 1x column) ... and 8 (the 2x column)
    lw = max(measure(f, s) for s, _ in SAMPLE)
    W = 8 + lw + 8
    H = 14 + len(SAMPLE) * (CELL + 2) + 6 + 3 * 2 * (CELL + 2) + 6
    c = Canvas(W, H, BG)
    c.rect(0, 0, W, H, PANEL)
    c.text(f, 8, 2, "Fuente " + f.name, AMBER)
    y = 16
    for s, col in SAMPLE:
        c.text(f, 8, y, s, col); y += CELL + 2
    y += 4
    for s, col in SAMPLE[4:7]:
        c.text(f, 8, y, s[:len(s)], col, 2); y += 2 * (CELL + 2)
    # enlarge (nearest) by Z
    big = bytearray(W * Z * H * Z * 3)
    for yy in range(H):
        row = bytearray()
        for xx in range(W): row += c.px[(yy * W + xx) * 3:(yy * W + xx) * 3 + 3] * Z
        for k in range(Z): big[((yy * Z + k) * W * Z) * 3:((yy * Z + k + 1) * W * Z) * 3] = row
    png(out, W * Z, H * Z, big)
    print(out, W * Z, "x", H * Z)


def anchos():
    fonts = {k: load(k) for k in ("actual", "a", "b", "c") if k == "actual" or os.path.exists(os.path.join(RES, f"font-{k}.txt"))}
    strings = []
    for lang in ("es", "en"):
        d = json.load(open(os.path.join(RES, "loc", f"{lang}.json"), encoding="utf-8"))
        strings += [(f"{lang}:{k}", v) for k, v in d.items() if isinstance(v, str)]
    act = fonts["actual"]
    for k, f in fonts.items():
        if k == "actual": continue
        wider = [(measure(f, s) - measure(act, s), key, s) for key, s in strings if measure(f, s) > measure(act, s)]
        per = [c for c in act.g if c in f.g and f.g[c][0] > act.g[c][0]]
        tot_a = sum(measure(act, s) for _, s in strings); tot_f = sum(measure(f, s) for _, s in strings)
        print(f"{k} ({f.name}): total width {tot_f / tot_a:.3f} of current; {len(wider)} strings wider; glyphs wider than current: {''.join(per) or '-'}")
        for d, key, s in sorted(wider, reverse=True)[:12]: print(f"   +{d:3d}px  {key}: {s[:70]}")


if __name__ == "__main__":
    if sys.argv[1] == "hoja": hoja(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == "anchos": anchos()
