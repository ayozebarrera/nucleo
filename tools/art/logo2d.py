"""Heart of Tellur: 2D logo studies for the trailer's closing card (the developer chooses before anything is integrated).

"HEART OF" small on top, tracked out so its ink spans exactly TELLUR's ink width (with a per-variant optical inset),
"TELLUR" large below. Typefaces are open-licence (SIL OFL) files in Assets/Art/Fonts/<family>/ (OFL.txt next to each).
Everything is drawn in vector with Skia at 2x (3840x2160) and reduced to 1920x1080; light is painted with shaped
passes (gradients, rim light from below, anisotropic haze), no image or generative AI.

Needs skia-python, numpy, Pillow and fontTools (the repo's other art tools are stdlib-only):
  python3 -m venv /tmp/logo-venv && /tmp/logo-venv/bin/pip install skia-python numpy pillow fonttools
  /tmp/logo-venv/bin/python tools/art/logo2d.py [--only 1,3] [--plate production/press/logo-pruebas/fondo-C.png]
      [--out production/press/logo-pruebas] [--pixel N]
  --pixel N  also writes ori-N-pixel.png: variant N snapped to the game's 640x360 grid on the palette (to compare)

The plate is a clean frame of the option-C title view with no letters (the game with -nucleoTitle -nucleoTitleNoMenu
-nucleoTitleCentered -nucleoTitleLogoStyle C -nucleoTitleRoom N3:10.5,16 -nucleoTitleNoLetters, heartbeat world event).
Writes ori-N.png (over the plate), ori-N-transparente.png and ori-variantes.png. Emits files; it never judges them.
"""
import math
import os
import random
import sys
import tempfile

import numpy as np
import skia
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONTS = os.path.join(ROOT, "Assets", "Art", "Fonts")
S = 2  # working scale over 1920x1080
W, H = 1920 * S, 1080 * S


def hexc(h, a=255):
    h = h.lstrip("#")
    return skia.Color(int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# The game's palette (PixelUi, design/arte/ui-estilo.md)
BONE, DIM, AMBER, AMBER_L, AMBER_D, INK, WHITE = "ece3cc", "8f8a78", "f5b45c", "f2d27a", "d97a3e", "0b0e0d", "fffbe3"
STONE_HI, STONE_L, STONE_M, STONE_D = "c8bfa8", "a39d88", "6e6a5a", "3d3a33"
EMBER = "8a4a26"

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
    word: the space as a multiple of the tracking (plus a little), so the words stay apart at any tracking. swap: {index: (typeface, char)} to take one letter from
    another face (e.g. a swash). Returns (path, [per-letter paths])."""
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
    """The two lines placed on the 2x canvas: top (HEART OF), bottom (TELLUR), ornaments added by the variant."""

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

def surface():
    s = skia.Surface(W, H)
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


# ---------------------------------------------------------------- output

def to_pil(s, size=(1920, 1080)):
    """The 2x surface reduced to `size` in premultiplied space (mipmapped), as an unpremultiplied RGBA image."""
    img = s.makeImageSnapshot()
    if size:
        small = skia.Surface(size[0], size[1])
        cv = small.getCanvas()
        cv.clear(skia.ColorTRANSPARENT)
        cv.drawImageRect(img, skia.Rect(0, 0, size[0], size[1]),
                         skia.SamplingOptions(skia.FilterMode.kLinear, skia.MipmapMode.kLinear))
        img = small.makeImageSnapshot()
    arr = img.toarray(colorType=skia.kRGBA_8888_ColorType, alphaType=skia.kUnpremul_AlphaType)
    return Image.fromarray(arr, "RGBA")


# ---------------------------------------------------------------- the variants
CX, BASE = W / 2, 1390  # the lockup's centre x and TELLUR's baseline (2x): the block sits above the heart


def cinzel(w=600):
    return typeface("Cinzel/Cinzel[wght].ttf", w)


def cinzel_deco():
    return typeface("CinzelDecorative/CinzelDecorative-Regular.ttf")


def cormorant():
    return typeface("CormorantSC/CormorantSC-SemiBold.ttf")


def marcellus():
    return typeface("MarcellusSC/MarcellusSC-Regular.ttf")


K_CINZEL = {"TE": -0.015, "LL": -0.07, "LU": -0.06, "UR": -0.01}
K_CORM = {"TE": -0.02, "LL": -0.08, "LU": -0.07, "UR": -0.01}
K_MARC = {"TE": -0.01, "LL": -0.06, "LU": -0.05}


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


def v_ambar(c, lk):
    """1: Cinzel with Cinzel Decorative's swash T and R; letters filled with the heart's light, a breath of warm haze
    along the line, the core as a lozenge under the name."""
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    haze(c, both, AMBER_D, 70, 16, 0.30)
    haze(c, both, AMBER, 9, 9, 0.40)
    t, b = lk.big_base - lk.cap_big, lk.big_base
    lit_letters(c, lk.big, t, b + 40, [(0, WHITE, 255), (0.5, AMBER_L, 255), (1, AMBER, 255)])
    st = lk.box[1]
    lit_letters(c, lk.small, st, lk.small_base, [(0, WHITE, 255), (1, AMBER_L, 255)], shade_w=5, shade_a=0.3,
                rim_a=0.0)
    heart_mark(c, lk, lk.big_base + 100)
    motes(c, lk, 16, 7)


def lock_ambar():
    return Lockup(cinzel(600), cinzel(600), 490, 146, K_CINZEL, {}, 72, CX, BASE, inset=(22, 52),
                  swap={0: (cinzel_deco(), "T"), 5: (cinzel_deco(), "R")})


def rays(c, ox, oy, n, spread, length, seed, color=AMBER, alpha=0.16):
    """Thin shafts of the heart's light rising from below the logo (tapered wedges fading out, softly blurred)."""
    rnd = random.Random(seed)
    for k in range(n):
        a = -math.pi / 2 + spread * ((k + 0.5) / n - 0.5) * 2 + rnd.uniform(-0.04, 0.04)
        half = rnd.uniform(0.008, 0.02)
        ln = length * rnd.uniform(0.7, 1.0)
        p = skia.Path()
        p.moveTo(ox, oy)
        p.lineTo(ox + math.cos(a - half) * ln, oy + math.sin(a - half) * ln)
        p.lineTo(ox + math.cos(a + half) * ln, oy + math.sin(a + half) * ln)
        p.close()
        ex, ey = ox + math.cos(a) * ln, oy + math.sin(a) * ln
        sh = skia.GradientShader.MakeLinear([(ox, oy), (ex, ey)],
                                            [hexc(color, 0), hexc(color, 0), hexc(color, 255), hexc(color, 0)], [0.0, 0.3, 0.5, 1.0])
        c.drawPath(p, paint(shader=sh, blur=9, alpha=alpha * rnd.uniform(0.5, 1.0)))


def v_rayos(c, lk):
    """2: Cormorant SC, pale stone letters lit from underneath by the heart, thin shafts of its light rising behind."""
    x0, y0, x1, y1 = lk.box
    rays(c, CX, lk.big_base + 620, 7, 0.5, 1500, 3, alpha=0.16)
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    haze(c, both, AMBER_D, 60, 14, 0.22)
    t, b = lk.big_base - lk.cap_big, lk.big_base
    lit_letters(c, lk.big, t, b, [(0, BONE, 255), (0.5, BONE, 255), (1, AMBER_L, 255)], shade=STONE_L,
                shade_w=8, shade_a=0.35, rim=AMBER, rim_a=1.0, rim_dy=7)
    rim_from_below(c, lk.big, WHITE, 2.5, 0.8, 0.8)
    lit_letters(c, lk.small, y0, lk.small_base, [(0, STONE_HI, 255), (1, BONE, 255)], shade_a=0, rim=AMBER,
                rim_a=0.9, rim_dy=3)
    motes(c, lk, 18, 11)


def lock_rayos():
    return Lockup(cormorant(), cormorant(), 530, 170, K_CORM, {}, 78, CX, BASE, inset=(0, 10))


def chisel(c, path, light, ramp, soft=1.2):
    """Letters cut as a V-section in stone: each stroke rises to a ridge along its middle (height = distance to the
    edge), so every stroke shows two flat facets, one turned to the light and one away. Shaded per pixel from the
    distance field, through a colour ramp [(dot, hex)]."""
    from scipy import ndimage
    b = path.computeTightBounds()
    x0, y0 = int(b.left()) - 4, int(b.top()) - 4
    w, h = int(b.width()) + 9, int(b.height()) + 9
    k = 3  # the distance field is taken at 3x and reduced, so curves keep smooth facets (no stepped streaks)
    m = skia.Surface(w * k, h * k)
    mc = m.getCanvas()
    mc.clear(skia.ColorTRANSPARENT)
    mc.scale(k, k)
    mc.translate(-x0, -y0)
    mc.drawPath(path, paint(color=skia.ColorWHITE))
    big = m.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType)[..., 3].astype(np.float32) / 255
    d = ndimage.distance_transform_edt(big > 0.5).astype(np.float32)
    gy, gx = np.gradient(ndimage.gaussian_filter(d, soft * k))
    gx = ndimage.gaussian_filter(gx, 1.5 * k)
    gy = ndimage.gaussian_filter(gy, 1.5 * k)

    def down(a):
        return a.reshape(h, k, w, k).mean(axis=(1, 3))
    gx, gy, alpha = down(gx), down(gy), down(big)
    n = np.dstack([-gx, -gy, np.full_like(gx, 0.55)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    lv = np.array(light, np.float32)
    lv /= np.linalg.norm(lv)
    dot = n @ lv
    xs = np.array([k for k, _ in ramp], np.float32)
    cols = np.array([[int(hx[i:i + 2], 16) for i in (0, 2, 4)] for _, hx in ramp], np.float32)
    rgb = np.dstack([np.interp(dot, xs, cols[:, i]) for i in range(3)])
    rgba = np.dstack([rgb * alpha[..., None], alpha * 255]).clip(0, 255).astype(np.uint8)  # premultiplied
    img = skia.Image.fromarray(rgba, colorType=skia.kRGBA_8888_ColorType, alphaType=skia.kPremul_AlphaType)
    c.drawImage(img, x0, y0)


def v_cincel(c, lk):
    """3: Cinzel Bold cut in V-section like an inscription in the giants' stone; the facets turned down to the heart
    take its amber, the ones turned up stay cool stone."""
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    haze(c, both, AMBER_D, 64, 14, 0.30)
    ramp = [(-1.0, STONE_M), (-0.5, STONE_L), (0.0, STONE_HI), (0.3, BONE), (0.5, AMBER_L), (0.75, WHITE),
            (1.0, WHITE)]
    chisel(c, lk.big, (0.25, 0.9, 0.55), ramp)
    chisel(c, lk.small, (0.25, 0.9, 0.55), ramp, soft=0.8)


def lock_cincel():
    return Lockup(cinzel(800), cinzel(700), 485, 150, K_CINZEL, {}, 74, CX, BASE, inset=(0, 30))


def v_cartela(c, lk):
    """4: a second composition: HEART OF small and centred between two tapering hairlines that span TELLUR's width;
    Marcellus SC, warm bone letters, the heart's light rising from under them."""
    x0, y0, x1, y1 = lk.box
    sl, st, sr, sb = ink(lk.small)
    my = (st + sb) / 2
    gap = 34
    c.drawPath(tapered_line(sl - gap, x0, my, 3.6, 0.3), paint(color=hexc(AMBER), alpha=0.9))
    c.drawPath(tapered_line(sr + gap, x1, my, 3.6, 0.3), paint(color=hexc(AMBER), alpha=0.9))
    for xx in (x0, x1):  # a dot of light where each line ends
        c.drawCircle(xx, my, 4, paint(color=hexc(AMBER_L)))
        c.drawCircle(xx, my, 12, paint(color=hexc(AMBER), blur=8, alpha=0.5))
    both = skia.Path(lk.big)
    both.addPath(lk.small)
    haze(c, both, AMBER_D, 64, 16, 0.26)
    haze(c, lk.big, AMBER, 8, 8, 0.30)
    t, b = lk.big_base - lk.cap_big, lk.big_base
    lit_letters(c, lk.big, t, b, [(0, WHITE, 255), (0.45, BONE, 255), (1, AMBER_L, 255)], shade=AMBER,
                shade_w=9, shade_a=0.35, rim=AMBER, rim_a=0.9, rim_dy=6)
    lit_letters(c, lk.small, st, sb, [(0, BONE, 255), (1, AMBER_L, 255)], shade_a=0, rim_a=0)
    motes(c, lk, 14, 5)


class CentredLockup(Lockup):
    """HEART OF set at a fixed tracking and centred over TELLUR (the lines carry the width)."""

    def __init__(self, big_tf, small_tf, big_size, small_size, big_kern, small_kern, gap, cx, big_base, track):
        super().__init__(big_tf, small_tf, big_size, small_size, big_kern, small_kern, gap, cx, big_base)
        self.small, self.small_letters = set_line(small_tf, "HEART OF", small_size, small_kern, track)
        l, t, r, b = ink(self.small)
        self.small.offset(cx - (r - l) / 2, self.small_base)
        for p in self.small_letters:
            p.offset(cx - (r - l) / 2, self.small_base)


def lock_cartela():
    return CentredLockup(marcellus(), marcellus(), 495, 134, K_MARC, {}, 80, CX, BASE, 0.32)


PIXEL_PALETTE = [WHITE, AMBER_L, AMBER, AMBER_D, EMBER, BONE, STONE_HI, STONE_L, STONE_M, STONE_D]
BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], np.float32) / 16 + 1 / 32


def pixelize(logo, grid=(640, 360)):
    """Snaps a 1920x1080 logo layer to the game's pixel grid: letters opaque on the palette, light as ordered-dither
    step where it is strongest, then 3x nearest."""
    a = np.asarray(logo.resize(grid, Image.BOX), np.float32) / 255  # PIL box-resizes RGBA premultiplied
    al = a[..., 3]
    rgb = a[..., :3]
    pal = np.array([[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)] for h in PIXEL_PALETTE], np.float32)
    idx = ((rgb[..., None, :] - pal[None, None]) ** 2).sum(-1).argmin(-1)
    snapped = pal[idx]
    by = np.tile(BAYER4, (grid[1] // 4 + 1, grid[0] // 4 + 1))[:grid[1], :grid[0]]
    solid = al >= 0.45
    # the light outside the letters: one solid step of ember where it is strongest (no screen-door dither)
    halo = (~solid) & (al >= 0.16)
    glow = np.where(solid, 1.0, np.where(halo, 0.5, 0.0))
    glow_col = np.where(solid[..., None], snapped, pal[PIXEL_PALETTE.index(EMBER)])
    out = np.dstack([glow_col, glow])
    im = Image.fromarray((out * 255).round().astype(np.uint8), "RGBA")
    return im.resize((grid[0] * 3, grid[1] * 3), Image.NEAREST)


VARIANTS = {
    1: (lock_ambar, v_ambar),
    2: (lock_rayos, v_rayos),
    3: (lock_cincel, v_cincel),
    4: (lock_cartela, v_cartela),
}


def render(n, plate, out, pixel=False):
    lockf, drawf = VARIANTS[n]
    lk = lockf()
    s = surface()
    drawf(s.getCanvas(), lk)
    logo = to_pil(s)
    name = f"ori-{n}"
    if pixel:  # the same logo snapped to the game's grid, to compare (ori-N-pixel.png)
        logo = pixelize(logo)
        name += "-pixel"
    else:
        logo.save(os.path.join(out, f"{name}-transparente.png"))
    comp = plate.copy()
    comp.alpha_composite(logo)
    comp.convert("RGB").save(os.path.join(out, f"{name}.png"))
    return comp


def contact(out, ns):
    tiles = [Image.open(os.path.join(out, f"ori-{n}.png")).convert("RGB").resize((960, 540), Image.LANCZOS) for n in ns]
    cols = 2
    rows = (len(tiles) + 1) // 2
    sh = Image.new("RGB", (cols * 960 + (cols + 1) * 12, rows * 540 + (rows + 1) * 12), (11, 14, 13))
    d = ImageDraw.Draw(sh)
    try:
        f = ImageFont.truetype(os.path.join(FONTS, "Cinzel", "Cinzel[wght].ttf"), 26)
    except OSError:
        f = ImageFont.load_default()
    for i, (n, t) in enumerate(zip(ns, tiles)):
        x, y = 12 + (i % cols) * 972, 12 + (i // cols) * 552
        sh.paste(t, (x, y))
        d.text((x + 14, y + 8), str(n), fill=(242, 210, 122), font=f)
    sh.save(os.path.join(out, "ori-variantes.png"))


def arg(name, default):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default


if __name__ == "__main__":
    out = os.path.abspath(arg("--out", os.path.join(ROOT, "production", "press", "logo-pruebas")))
    plate = Image.open(arg("--plate", os.path.join(out, "fondo-C.png"))).convert("RGBA").resize((1920, 1080))
    ns = [int(x) for x in arg("--only", ",".join(str(k) for k in VARIANTS)).split(",")]
    os.makedirs(out, exist_ok=True)
    for n in ns:
        render(n, plate, out)
        print(f"ori-{n}.png")
    if "--pixel" in sys.argv:
        n = int(arg("--pixel", "1"))
        render(n, plate, out, pixel=True)
        print(f"ori-{n}-pixel.png")
    if "--only" not in sys.argv:
        contact(out, sorted(VARIANTS))
        print("ori-variantes.png")
