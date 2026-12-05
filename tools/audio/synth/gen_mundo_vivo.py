"""Nucleo: the living world (design/narrativa/mundo-vivo.md A.3 and C.1). Story: mundo-vivo.

  theme_<zona>_viva - the zone's theme once cured: the very same loop (same tempo, key and length, so it can cross-fade
                      at any point) with one layer more: a soft counter-line of handbells (harp-like plucks in the
                      Cornisa) walking up the chord of each bar. Los Hornos add a distant anvil every 4 bars (the forge
                      works again); Las Ruinas a low choir (the colour of ending_theme's choir).
  room_bloom        - a room wakes: three short ascending bell notes, very soft.
  zone_heal         - a zone is cured: a long bell-and-pad chord, 3 s.
  chime_stones      - the friend's chime of glowing stones (C3): five small stone tones, very soft.

All synthesised by code (dsp.py): no samples, no generative AI. Not listened to by anyone yet.
"""
import numpy as np

from dsp import SR, samples, rng, mix_at, bell, HANDBELL, choir, pan, modal, fade, env_exp, lp, hp
from gen_sfx import mf
import gen_music as GM
import gen_new as GN
import gen_zonas_musica as ZM

# (base theme, bpm, bars, bars per chord, chord cycle as midi notes of the counter-line (low to high), seed)
THEMES = {
    "grieta": (GM.theme_grieta, 64.0, 16, 2, [(71, 74, 78, 83), (67, 71, 74, 79), (69, 74, 78, 81), (69, 73, 76, 81)], 31),
    "bosque": (GN.theme_bosque, 80.0, 16, 2, [(67, 71, 74, 79), (69, 74, 78, 81), (67, 71, 76, 79), (69, 73, 76, 81)], 32),
    "lagos": (ZM.theme_lagos, 84.0, 12, 1, [(74, 78, 81, 85), (71, 74, 78, 81), (67, 71, 74, 78), (69, 74, 76, 78)], 33),
    "hornos": (ZM.theme_hornos, 80.0, 12, 1, [(72, 75, 79, 84), (68, 72, 75, 80), (65, 68, 72, 77), (67, 71, 74, 79)], 34),
    "ruinas": (ZM.theme_ruinas, 76.0, 12, 1, [(69, 72, 76, 81), (65, 69, 72, 77), (62, 65, 69, 74), (64, 68, 71, 76)], 35),
    "aguas": (ZM.theme_aguas, 70.0, 12, 1, [(65, 68, 72, 77), (61, 65, 68, 73), (70, 73, 77, 82), (67, 72, 76, 79)], 36),
    "sima": (ZM.theme_sima, 84.0, 12, 1, [(64, 67, 71, 76), (64, 67, 72, 76), (64, 69, 72, 76), (63, 66, 71, 75)], 37),
    "cornisa": (ZM.theme_cornisa, 85.0, 12, 1, [(67, 71, 74, 79), (64, 67, 71, 76), (64, 67, 72, 76), (66, 69, 74, 78)], 38),
}


def _anvil(r):
    """A distant anvil strike: inharmonic metal partials, short, dark (heard from far away)."""
    f = 520.0
    x = modal(samples(1.6), [(f, 0.6, 0.5), (f * 2.76, 0.35, 0.25), (f * 5.40, 0.2, 0.12), (f * 8.93, 0.1, 0.06)], r,
              strike_noise=0.3, strike_lp=5000)
    return lp(x, 2400)


def _counter(name, L, beat, bar_s, bars, per_chord, cycle, r):
    """The counter-line: each chord's notes walked up on beats 1, 2, 3 and 4 of its first bar, quiet and spread."""
    out = GM._buf(L)
    harp = name == "cornisa"
    for c in range(bars // per_chord):
        notes = cycle[c % len(cycle)]
        t0 = c * per_chord * bar_s
        for i, m in enumerate(notes):
            if harp:
                x = GM.pluck(mf(m), 2.2, r, tau=1.0, bright=1.1)
            else:
                x = bell(mf(m), 2.6, r, model=HANDBELL, decay_scale=0.8, strike=0.08)
            mix_at(out, pan(x, (-0.35, -0.1, 0.15, 0.4)[i]) * (0.05 if harp else 0.035), t0 + (i + 0.5) * beat, wrap=True)
    if name == "hornos":
        for b in range(0, bars, 4):
            mix_at(out, pan(_anvil(r), 0.3) * 0.06, b * bar_s + 0.02, wrap=True)
    if name == "ruinas":
        root = cycle[0][0] - 24
        layer = GM._cont(lambda T: choir(mf(root), T, r, vowel="oh", voices=4, attack=2.0, release=2.0), L)
        out += layer * 0.03
    return out


def theme_viva(name):
    base_fn, bpm, bars, per_chord, cycle, seed = THEMES[name]
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    base = GM._stereo(base_fn())
    r = rng(9100 + seed)
    layer = GM._verb(_counter(name, L, beat, bar_s, bars, per_chord, cycle, r), r, rt=3.2, wet=0.45, damp=5200)
    n = min(len(base), len(layer))
    return base[:n] + layer[:n]


def room_bloom():
    """Three short ascending bell notes (A D F#, the D family of the cave), very soft."""
    r = rng(9201)
    out = np.zeros(samples(2.2))
    for i, m in enumerate((81, 86, 90)):
        x = bell(mf(m), 1.4, r, model=HANDBELL, decay_scale=0.55, strike=0.06)
        mix_at(out, x * (0.5 - 0.08 * i), 0.13 * i)
    return hp(fade(out, 0.002, 0.4), 180)


def zone_heal():
    """A long chord: bells on D major over a soft pad, 3 s."""
    r = rng(9202)
    L = 3.6
    out = np.zeros(samples(L))
    for i, m in enumerate((62, 69, 74, 78, 81)):
        mix_at(out, bell(mf(m), 3.4, r, model=HANDBELL, decay_scale=1.4, strike=0.05) * 0.3, 0.05 * i)
        pad = GM.pad_note(mf(m - 12), 3.2, r, 0.4, 1.6)
        pad = pad if pad.ndim == 1 else pad.mean(axis=1)
        mix_at(out, pad * 0.12, 0.0)
    return fade(out, 0.01, 0.8)


def chime_stones():
    """Five small stones knocking on a stick: short high stone tones, irregular, very soft."""
    r = rng(9203)
    out = np.zeros(samples(1.8))
    for i, (m, t) in enumerate(((88, 0.0), (93, 0.11), (91, 0.26), (95, 0.33), (90, 0.52))):
        x = GM.litho(mf(m), 1.0, r, decay=0.35, strike=0.12)
        mix_at(out, x * 0.4, t)
    return hp(fade(out, 0.002, 0.3), 400)
