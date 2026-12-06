"""Heart of Tellur: the game's logo, "Ámbar vivo" (design/arte/titulo.md; chosen by the developer 2026-12-06).

"HEART OF" small on top, tracked out so its ink spans TELLUR's ink width (with an optical inset), "TELLUR" large
below, both in Cinzel SemiBold with Cinzel Decorative's swash T and R. The letters hold the heart's light (warm white
to amber, warmer at their edges, lit from below), a long warm haze lies along the line, and under the name the core:
a small amber lozenge between two tapering hairlines. A few sparks drift around it. Typefaces are SIL OFL files in
Assets/Art/Fonts/<family>/ (OFL.txt next to each). Everything is drawn in vector with Skia on a 2x canvas
(3840x2160); light is painted with shaped passes (gradients, rim light from below, anisotropic haze), no image or
generative AI.

Needs skia-python, numpy, Pillow and fontTools (the repo's other art tools are stdlib-only):
  python3 -m venv <venv> && <venv>/bin/pip install skia-python numpy pillow fonttools
  <venv>/bin/python tools/art/logo2d.py --game
      the game's layers: Assets/Art/Logo/Resources/logo-letras.bytes, logo-luz.bytes, logo-destello.bytes,
      logo-sombra.bytes, logo-chispa.bytes (PNG data, loaded by TitleLogo.cs) and logo.json (their layout)
  <venv>/bin/python tools/art/logo2d.py --press <dir>
      transparent PNGs for press: logo.png (1200 wide), logo-630.png (630 wide), logo-x3.png (1920 wide)
  <venv>/bin/python tools/art/logo2d.py --over <plate.png> <out.png> [--width W] [--cx X] [--cy Y] [--glow K]
      the full logo (with its sparks) laid over an image: W = TELLUR's ink width (px), centred on X,Y (the ink box's
      centre; default the image's centre); --glow scales the haze (for bright plates)
Emits files; it never judges them.
"""
import io
import json
import os
import random
import sys
import tempfile

import numpy as np
import skia
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONTS = os.path.join(ROOT, "Assets", "Art", "Fonts")
GAME_OUT = os.path.join(ROOT, "Assets", "Art", "Logo", "Resources")
S = 2  # working scale over 1920x1080
W, H = 1920 * S, 1080 * S


def hexc(h, a=255):
    h = h.lstrip("#")
    return skia.Color(int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# The game's palette (PixelUi, design/arte/ui-estilo.md)
AMBER, AMBER_L, AMBER_D, WHITE, INK = "f5b45c", "f2d27a", "d97a3e", "fffbe3", "0b0e0d"

_tf_cache = {}


def typeface(rel, wght=None):
    """Loads a font from Assets/Art/Fonts; a variable font is instanced at wght (fontTools) first."""
    key = (rel, wght)
    if key in _tf_cache:
        return _tf_cache[key]
    path = os.path.join(FONTS, rel)
    if wght is not None:
        from fontTools.ttLib import TTFont
        from fontTools.varLib import instancer
        inst = instancer.instantiateVariableFont(TTFont(path), {"wght": wght})
        tmp = os.path.join(tempfile.gettempdir(), f"logo2d-{os.path.basename(rel)}-{wght}.ttf")
        inst.save(tmp)
        path = tmp
    tf = skia.Typeface.MakeFromFile(path)
    assert tf is not None, path
    _tf_cache[key] = tf
    return tf


def set_line(tf, text, size, kern=None, track=0.0, word=1.6, swap=None):
    """Glyph outlines of one line, left ink edge at x=0, baseline y=0. kern: {"AB": em}; track: em between letters;
    word: the space as a multiple of the tracking (plus a little), so the words stay apart at any tracking. swap:
    {index: (typeface, char)} takes one letter from another face (the swashes). Returns (path, [per-letter paths])."""
    kern = kern or {}
    swap = swap or {}
    font = skia.Font(tf, size)
    font.setSubpixel(True)
    font.setLinearMetrics(True)
    font.setHinting(skia.FontHinting.kNone)
    x = 0.0
    letters = []
    prev = None
    for i, ch in enumerate(text):
        if ch == " ":
            x += word * track * size + 0.12 * size  # a word space that grows with the tracking (stays ~3x a letter gap)
            prev = None
            continue
        f = font
        c = ch
        if i in swap:
            f = skia.Font(swap[i][0], size)
            f.setSubpixel(True)
            f.setLinearMetrics(True)
            f.setHinting(skia.FontHinting.kNone)
            c = swap[i][1]
        if prev is not None:
            x += (track + kern.get(prev + ch, 0.0)) * size
        g = f.unicharToGlyph(ord(c))
        p = skia.Simplify(f.getPath(g))  # glyphs overlap their own contours (the E's arms on its stem): one outline
        p.offset(x, 0)
        letters.append(p)
        x += f.getWidths([g])[0]
        prev = ch
    full = skia.Path()
    for p in letters:
        full = skia.Op(full, p, skia.PathOp.kUnion_PathOp)
    b = full.computeTightBounds()
    full.offset(-b.left(), 0)
    for p in letters:
        p.offset(-b.left(), 0)
    return full, letters


def ink(path):
    b = path.computeTightBounds()
    return b.left(), b.top(), b.right(), b.bottom()


def fit_track(tf, text, size, width, kern=None, word=1.6):
    """Tracking (em) that makes the line's ink exactly `width` wide (linear in the tracking: two probes)."""
    def w(t):
        l, _, r, _ = ink(set_line(tf, text, size, kern, t, word)[0])
        return r - l
    w0, w1 = w(0.0), w(0.1)
    return (width - w0) / ((w1 - w0) / 0.1)


class Lockup:
    """The two lines placed on the 2x canvas: top (HEART OF), bottom (TELLUR)."""

    def __init__(self, big_tf, small_tf, big_size, small_size, big_kern, small_kern, gap, cx, big_base, word=1.6,
                 inset=(0.0, 0.0), swap=None, big_track=0.0):
        self.big, self.big_letters = set_line(big_tf, "TELLUR", big_size, big_kern, big_track, swap=swap)
        bl, bt, br, bb = ink(self.big)
        self.width = br - bl
        # optical inset of the small line (px at 2x, left and right): diagonals and open sides read narrower than stems
        target = self.width - inset[0] - inset[1]
        t = fit_track(small_tf, "HEART OF", small_size, target, small_kern, word)
        self.track = t
        self.small, self.small_letters = set_line(small_tf, "HEART OF", small_size, small_kern, t, word)
        x0 = cx - self.width / 2
        self.big.offset(x0, big_base)
        for p in self.big_letters:
            p.offset(x0, big_base)
        cap_small = -ink(self.small)[1]
        small_base = big_base + bt - gap  # gap between the small line's baseline and the big caps' top
        self.small.offset(x0 + inset[0], small_base)
        for p in self.small_letters:
            p.offset(x0 + inset[0], small_base)
        self.box = (x0, small_base - cap_small, x0 + self.width, big_base + bb)
        self.big_base, self.small_base = big_base, small_base
        self.cap_big = -bt


# ---------------------------------------------------------------- drawing helpers

def surface(w=W, h=H):
    """A float canvas: the soft light and shade keep their smooth falloff until the dithered 8-bit output (an 8-bit
    canvas leaves contour rings in the faint glow)."""
    s = skia.Surface.MakeRaster(skia.ImageInfo.Make(w, h, skia.ColorType.kRGBA_F32_ColorType, skia.AlphaType.kPremul_AlphaType))
    s.getCanvas().clear(skia.ColorTRANSPARENT)
    return s


def paint(color=None, shader=None, blur=None, style=None, width=None, blend=None, alpha=None, imgf=None):
    p = skia.Paint(AntiAlias=True)
    if color is not None:
        p.setColor(color)
    if shader is not None:
        p.setShader(shader)
    if blur:
        p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, blur))
    if style == "stroke":
        p.setStyle(skia.Paint.kStroke_Style)
        p.setStrokeWidth(width)
        p.setStrokeJoin(skia.Paint.kRound_Join)
        p.setStrokeCap(skia.Paint.kRound_Cap)
    if blend is not None:
        p.setBlendMode(blend)
    if alpha is not None:
        p.setAlphaf(alpha)
    if imgf is not None:
        p.setImageFilter(imgf)
    return p


def vgrad(y0, y1, stops):
    """Vertical gradient; stops = [(pos, hex, alpha)]."""
    return skia.GradientShader.MakeLinear([(0, y0), (0, y1)], [hexc(h, a) for _, h, a in stops], [p for p, _, _ in stops])


def haze(c, path, color, sx, sy, alpha):
    """Light spread from the letters' shapes, wider than tall (it lies along the line, never a round halo)."""
    p = paint(color=hexc(color), imgf=skia.ImageFilters.Blur(sx, sy, skia.TileMode.kDecal), alpha=alpha)
    c.saveLayer(None, p)
    c.drawPath(path, paint(color=hexc(color)))
    c.restore()


def rim_from_below(c, path, color, dy, blur, alpha):
    """Light from the heart under the logo: the letters' lower edges lit (the shape minus itself shifted down)."""
    c.save()
    c.clipPath(path, doAntiAlias=True)
    sh = skia.Path(path)
    sh.offset(0, -dy)
    q = paint(color=hexc(color), alpha=alpha, blur=blur)
    c.saveLayer(None, None)
    c.drawRect(skia.Rect(0, 0, W, H), q)
    c.drawPath(sh, paint(color=skia.ColorBLACK, blend=skia.BlendMode.kDstOut, blur=blur))
    c.restore()
    c.restore()


def inner_shade(c, path, color, width, blur, alpha):
    """Darkens the letters toward their edges (the light sits inside the stroke)."""
    c.save()
    c.clipPath(path, doAntiAlias=True)
    c.drawPath(path, paint(color=hexc(color), style="stroke", width=width, blur=blur, alpha=alpha))
    c.restore()


def diamond(cx, cy, w, h):
    p = skia.Path()
    p.moveTo(cx, cy - h)
    p.lineTo(cx + w, cy)
    p.lineTo(cx, cy + h)
    p.lineTo(cx - w, cy)
    p.close()
    return p


def tapered_line(x0, x1, y, t0, t1):
    """A hairline that thins from t0 (at x0) to a point at x1 (a calligraphic taper, not a stroke)."""
    p = skia.Path()
    p.moveTo(x0, y - t0 / 2)
    p.quadTo((x0 + x1) / 2, y - t0 * 0.3, x1, y - t1 / 2)
    p.lineTo(x1, y + t1 / 2)
    p.quadTo((x0 + x1) / 2, y + t0 * 0.3, x0, y + t0 / 2)
    p.close()
    return p


# ---------------------------------------------------------------- the logo
CX, BASE = W / 2, 1390  # the lockup's centre x and TELLUR's baseline (2x)
K_CINZEL = {"TE": -0.015, "LL": -0.07, "LU": -0.06, "UR": -0.01}


def cinzel(w=600):
    return typeface("Cinzel/Cinzel[wght].ttf", w)


def cinzel_deco():
    return typeface("CinzelDecorative/CinzelDecorative-Regular.ttf")


def lockup():
    return Lockup(cinzel(600), cinzel(600), 490, 146, K_CINZEL, {}, 72, CX, BASE, inset=(22, 52),
                  swap={0: (cinzel_deco(), "T"), 5: (cinzel_deco(), "R")})


def mark_y(lk):
    return lk.big_base + 100


def motes(c, lk, n, seed, color=AMBER_L, rmax=4.5):
    """A few sparks of the heart's light drifting up past the letters (sharp core, a breath of light)."""
    rnd = random.Random(seed)
    x0, y0, x1, y1 = lk.box
    for _ in range(n):
        x = rnd.uniform(x0 - 120, x1 + 120)
        y = rnd.uniform(y0 - 60, y1 + 260)
        # keep them off the letters and away from the middle of the words
        if x0 + 40 < x < x1 - 40 and y0 - 30 < y < y1 + 30:
            continue
        r = rnd.uniform(1.6, rmax)
        a = rnd.uniform(0.45, 0.95)
        c.drawCircle(x, y, r * 3.2, paint(color=hexc(AMBER), blur=r * 2.2, alpha=a * 0.35))
        c.drawCircle(x, y, r, paint(color=hexc(color), alpha=a))


def heart_mark(c, lk, y, span=0.36, size=1.0, line=AMBER, gem=AMBER_L):
    """The core under the name: a small amber lozenge and two hairlines tapering away from it."""
    w, h = 15 * size, 25 * size
    x0, _, x1, _ = lk.box
    half = (x1 - x0) * span
    c.drawPath(tapered_line(CX - w - 14, CX - half, y, 4.2 * size, 0.2), paint(color=hexc(line), alpha=0.85))
    c.drawPath(tapered_line(CX + w + 14, CX + half, y, 4.2 * size, 0.2), paint(color=hexc(line), alpha=0.85))
    d = diamond(CX, y, w, h)
    c.drawPath(d, paint(color=hexc(AMBER), blur=14 * size, alpha=0.55))
    c.drawPath(d, paint(shader=vgrad(y - h, y + h, [(0, WHITE, 255), (0.45, gem, 255), (1, AMBER_D, 255)])))
    c.drawPath(diamond(CX, y - h * 0.18, w * 0.38, h * 0.42), paint(color=hexc(WHITE), alpha=0.7, blur=1.5))


def lit_letters(c, path, top, bottom, stops, shade=AMBER_D, shade_w=12, shade_a=0.45, rim=WHITE, rim_a=0.7, rim_dy=5):
    """Letters holding light: gradient fill, warmer at their edges, lit underneath by the heart."""
    c.drawPath(path, paint(shader=vgrad(top, bottom, stops)))
    if shade_a:
        inner_shade(c, path, shade, shade_w, shade_w * 0.6, shade_a)
    if rim_a:
        rim_from_below(c, path, rim, rim_dy, 1.2, rim_a)


def draw_haze(c, lk, k=1.0):
    """The warm light along the line (the layer the game breathes with the heart)."""
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    haze(c, both, AMBER_D, 70, 16, 0.30 * k)
    haze(c, both, AMBER, 9, 9, 0.40 * k)


def draw_letters(c, lk):
    """The letters filled with the heart's light and the core's mark under the name."""
    t, b = lk.big_base - lk.cap_big, lk.big_base
    lit_letters(c, lk.big, t, b + 40, [(0, WHITE, 255), (0.5, AMBER_L, 255), (1, AMBER, 255)])
    st = lk.box[1]
    lit_letters(c, lk.small, st, lk.small_base, [(0, WHITE, 255), (1, AMBER_L, 255)], shade_w=5, shade_a=0.3,
                rim_a=0.0)
    heart_mark(c, lk, mark_y(lk))


def draw_flash(c, lk):
    """The light-up: the letters and the core white-hot, a little bloom (laid over the letters, then fading)."""
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    both.addPath(diamond(CX, mark_y(lk), 15, 25))
    haze(c, both, AMBER_L, 14, 10, 0.55)
    c.drawPath(both, paint(color=hexc(WHITE)))


def draw_shade(c, lk, k=1.0):
    """A soft dark bed under the letters (the cave's ink), so the light reads on a bright set too (the forest's beam):
    the letters' shapes thickened and blurred, plus a long low band along the line."""
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    both.addPath(diamond(CX, mark_y(lk), 15, 25))
    p = paint(color=hexc(INK), imgf=skia.ImageFilters.Blur(110, 34, skia.TileMode.kDecal), alpha=0.42 * k)
    c.saveLayer(None, p)
    c.drawPath(both, paint(color=hexc(INK), style="stroke", width=60))
    c.drawPath(both, paint(color=hexc(INK)))
    c.restore()
    p = paint(color=hexc(INK), imgf=skia.ImageFilters.Blur(16, 14, skia.TileMode.kDecal), alpha=0.55 * k)
    c.saveLayer(None, p)
    c.drawPath(both, paint(color=hexc(INK), style="stroke", width=16))
    c.drawPath(both, paint(color=hexc(INK)))
    c.restore()


def draw_all(c, lk, glow=1.0, sparks=True, shade=1.0):
    if shade:
        draw_shade(c, lk, shade)
    draw_haze(c, lk, glow)
    draw_letters(c, lk)
    if sparks:
        motes(c, lk, 16, 7)


# ---------------------------------------------------------------- output

def snapshot(s, crop, size):
    """The 2x surface's `crop` (l, t, r, b) reduced to `size` in premultiplied space (mipmapped): float RGBA 0-1,
    unpremultiplied."""
    img = s.makeImageSnapshot()
    small = surface(size[0], size[1])
    cv = small.getCanvas()
    cv.drawImageRect(img, skia.Rect(*crop), skia.Rect(0, 0, size[0], size[1]),
                     skia.SamplingOptions(skia.FilterMode.kLinear, skia.MipmapMode.kLinear))
    a = small.makeImageSnapshot().toarray(colorType=skia.ColorType.kRGBA_F32_ColorType, alphaType=skia.AlphaType.kPremul_AlphaType)
    a = np.clip(np.asarray(a, np.float32), 0, 1)
    al = a[..., 3:4]
    rgb = np.where(al > 1e-6, a[..., :3] / np.maximum(al, 1e-6), 0)
    return np.dstack([np.clip(rgb, 0, 1), al])


def to_image(a, seed=1):
    """Float RGBA (0-1) to 8 bits with a little noise (triangular, one step), so faint gradients never band."""
    rnd = np.random.default_rng(seed)
    n = (rnd.random(a.shape, np.float32) - rnd.random(a.shape, np.float32))
    q = np.clip(np.round(a * 255 + n), 0, 255)
    q[..., 3] = np.where(a[..., 3] <= 0, 0, np.where(a[..., 3] >= 1, 255, q[..., 3]))  # empty stays empty, solid solid
    return Image.fromarray(q.astype(np.uint8), "RGBA")


def bleed(a):
    """Fills the colour of (nearly) transparent pixels with the nearby ink's colour, so a mipmapped, filtered draw
    never pulls a dark fringe in from the empty canvas (the alpha is untouched). Float RGBA in, 8-bit image out."""
    al = a[..., 3:4]
    pre = a[..., :3] * al
    acc_c, acc_a = np.zeros_like(pre), np.zeros_like(al)
    for r in (2, 8, 32):
        pc = np.asarray(Image.fromarray((pre * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32) / 255
        pa = np.asarray(Image.fromarray((al[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)),
                        np.float32)[..., None] / 255
        need = acc_a < 1e-3
        acc_c = np.where(need, pc, acc_c)
        acc_a = np.where(need, pa, acc_a)
    fill = np.where(acc_a > 1e-4, acc_c / np.maximum(acc_a, 1e-4), np.array([0xf5, 0xb4, 0x5c], np.float32) / 255)
    rgb = np.where(al > 0.02, a[..., :3], np.clip(fill, 0, 1))
    return to_image(np.dstack([rgb, a[..., 3]]))


def png_bytes(im):
    b = io.BytesIO()
    im.save(b, "PNG", optimize=True)
    return b.getvalue()


def ink_box(lk):
    """The logo's ink: HEART OF's cap top to the core's mark bottom, TELLUR's width."""
    x0, y0, x1, y1 = lk.box
    return x0, y0, x1, max(y1, mark_y(lk) + 25)


def game():
    """The game's layers (TitleLogo.cs): one crop for all, letters at full size, light and flash at half."""
    lk = lockup()
    x0, y0, x1, y1 = ink_box(lk)
    crop = (x0 - 380, y0 - 150, x1 + 380, y1 + 130)  # room for the shade's and the haze's tails
    cw, ch = crop[2] - crop[0], crop[3] - crop[1]
    k = 1600 / (x1 - x0)  # TELLUR's ink 1600 px wide: sharp up to 1440p, mipmapped below
    full = (round(cw * k), round(ch * k))
    half = (full[0] // 2, full[1] // 2)
    os.makedirs(GAME_OUT, exist_ok=True)
    # The game blends in linear light, these were drawn for sRGB blending (as the press images are composited): the
    # light's alpha goes to a^2.2 and the shade's to 1-(1-a)^2.2, so over the set they weigh as drawn (and a faint tail
    # of light over the dark does not step up in visible rings).
    light = lambda a: a ** 2.2
    shade = lambda a: 1 - (1 - a) ** 2.2
    layers = {"logo-letras": (draw_letters, full, None), "logo-luz": (draw_haze, half, light),
              "logo-destello": (draw_flash, half, light), "logo-sombra": (draw_shade, half, shade)}
    for name, (fn, size, curve) in layers.items():
        s = surface()
        fn(s.getCanvas(), lk)
        a = snapshot(s, crop, size)
        if curve:
            a[..., 3] = curve(a[..., 3])
        with open(os.path.join(GAME_OUT, name + ".bytes"), "wb") as f:
            f.write(png_bytes(bleed(a)))
        print(name, size)
    # a spark: a sharp warm core in a breath of amber (drawn by the game drifting around the logo)
    s = surface(64, 64)
    c = s.getCanvas()
    c.drawCircle(32, 32, 20, paint(color=hexc(AMBER), blur=9, alpha=0.45))
    c.drawCircle(32, 32, 6.5, paint(color=hexc(AMBER_L)))
    c.drawCircle(32, 32, 3, paint(color=hexc(WHITE)))
    with open(os.path.join(GAME_OUT, "logo-chispa.bytes"), "wb") as f:
        f.write(png_bytes(bleed(snapshot(s, (0, 0, 64, 64), (64, 64)))))
    # where the ink sits in the layers (fractions of the texture), so the game lays it out by the ink, not the canvas
    layout = {
        "note": "Written by tools/art/logo2d.py --game. The layers share one crop; ink = HEART OF's top to the core's "
                "mark, TELLUR's width, as fractions of the texture (x0, y0, x1, y1 from the top left); aspect = the "
                "texture's width / height; mark = the core's centre y (fraction).",
        "ink": [round((x0 - crop[0]) / cw, 5), round((y0 - crop[1]) / ch, 5), round((x1 - crop[0]) / cw, 5),
                round((y1 - crop[1]) / ch, 5)],
        "aspect": round(cw / ch, 5),
        "mark": round((mark_y(lk) - crop[1]) / ch, 5),
    }
    with open(os.path.join(GAME_OUT, "logo.json"), "w") as f:
        json.dump(layout, f, indent=2)
        f.write("\n")
    print("logo.json", layout)


def press(out):
    """Transparent PNGs of the whole logo (haze and sparks included) at the widths itch and the press kit use."""
    lk = lockup()
    s = surface()
    draw_all(s.getCanvas(), lk)
    x0, y0, x1, y1 = ink_box(lk)
    pad_x, pad_t, pad_b = 260, 150, 300  # room for the haze and the sparks (which drift below)
    crop = (x0 - pad_x, y0 - pad_t, x1 + pad_x, y1 + pad_b)
    cw, ch = crop[2] - crop[0], crop[3] - crop[1]
    os.makedirs(out, exist_ok=True)
    for name, w in (("logo.png", 1200), ("logo-630.png", 630), ("logo-x3.png", 1920)):
        size = (w, round(w * ch / cw))
        to_image(snapshot(s, crop, size)).save(os.path.join(out, name), optimize=True)
        print(name, size)


def over(plate_path, out_path, width=None, cx=None, cy=None, glow=1.0):
    """The full logo laid over an image: TELLUR's ink `width` px wide, its ink box centred on (cx, cy)."""
    plate = Image.open(plate_path).convert("RGBA")
    pw, ph = plate.size
    lk = lockup()
    s = surface()
    draw_all(s.getCanvas(), lk, glow)
    x0, y0, x1, y1 = ink_box(lk)
    width = width or pw * 0.55
    k = width / (x1 - x0)  # plate px per 2x-canvas px
    cx = pw / 2 if cx is None else cx
    cy = ph / 2 if cy is None else cy
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2  # the canvas region that lands on the plate
    crop = (mx - cx / k, my - cy / k, mx + (pw - cx) / k, my + (ph - cy) / k)
    plate.alpha_composite(to_image(snapshot(s, crop, (pw, ph))))
    plate.convert("RGB").save(out_path, optimize=True)
    print(out_path, plate.size)


def arg(name, default=None, cast=str):
    return cast(sys.argv[sys.argv.index(name) + 1]) if name in sys.argv else default


if __name__ == "__main__":
    if "--game" in sys.argv:
        game()
    if "--press" in sys.argv:
        press(os.path.abspath(arg("--press")))
    if "--over" in sys.argv:
        i = sys.argv.index("--over")
        over(sys.argv[i + 1], sys.argv[i + 2], arg("--width", None, float), arg("--cx", None, float),
             arg("--cy", None, float), arg("--glow", 1.0, float))
