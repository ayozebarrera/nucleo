"""Own sounds for the lake creatures and the root network (docs/enemigos.md, design/sistemas/red-raices.md).

Until now the cangrejo borrowed tell_escarabajo, ram and deep_reject, and the medusa only had tell_polilla (its light
pulse was silent). The root-network travel (branch red-raices) only plays the UI chimes and a fade.

Same palette as gen_criaturas.py and gen_jefes_sfx.py: water is dark and wet (bubbles, sloshes), stone low and warm,
the crab's crystal shell a soft lithophone knock (never a glass shriek), the medusa's light a warm round tone with a
soft bubbly throb (no electric buzz), corruption the magenta layer, and the healthy roots a woody creak with the warm
D major stone chimes of the altar (rest, ui_open). Every recipe ends in _soft. All synthesised by code, fixed seeds,
no samples, no generative AI.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_exp, env_ad, env_points,
                 smooth_random, mix_at, bell, HANDBELL, modal, additive, phase_from_freq)
from gen_sfx import mf, _thump, _boom, _magenta, _litho, _finish, _whoosh, _glass, rubble, _grit
from gen_criaturas import _soft, _gloop, _grind, _squeak
from gen_jefes_sfx import _bubbles, _slosh


def _clack(r, f=1000.0, g=1.0):
    """One claw tip striking the other: a short, hollow chitin-and-crystal knock (two low modes, soft strike)."""
    c = modal(samples(0.07), [(f * r.uniform(0.97, 1.03), 1.0, 0.011), (f * 2.31 * r.uniform(0.98, 1.02), 0.45, 0.007),
                              (f * 0.52, 0.35, 0.016)], r, strike_noise=0.5, strike_lp=4500)
    return c * g


def _jelly_tone(n, r, f_pts, shape, throb=6.0, depth=0.35):
    """The medusa's light as sound: a warm round tone (soft odd harmonics) with a slow bubbly throb."""
    t = np.arange(n) / SR
    f = np.interp(t, [p[0] for p in f_pts], [p[1] for p in f_pts])
    tone = additive(f, 5, lambda k: (1 / k ** 1.6) if k % 2 else 0.15 / k, r, detune_cents=5)
    tone += 0.5 * np.sin(phase_from_freq(f * 1.5 * 1.004))
    return tone * (1 - depth + depth * (0.5 + 0.5 * np.sin(2 * np.pi * throb * t))) * env_points(n, shape)


# ================================================================== cangrejo (lake crab, letter z)
def cangrejo_step(v):
    """Sideways legs on wet stone: three tiny quick taps (pointed legs) with a damp scuff. Small next to the golem."""
    r = rng(50000 + v)
    dur = 0.35
    n = samples(dur)
    x = np.zeros(n)
    for i, at in enumerate((0.0, 0.045 + 0.01 * v, 0.1)):
        tap = modal(samples(0.04), [(r.uniform(700, 1100), 1.0, 0.006), (r.uniform(1800, 2400), 0.3, 0.004)], r,
                    strike_noise=0.5, strike_lp=4000)
        mix_at(x, tap, at, (0.5, 0.35, 0.42)[i])
    x += _thump(n, r, 240 + 15 * v, 120, 0.02, 1400, 0.6) * 0.25
    x += bp(white(n, r), 600, 2600) * env_ad(n, 0.004, 0.05) * 0.08
    return _soft(_finish(x, r, 0.08), 5000)


def tell_cangrejo():
    """Claws up: the two pinzas lift with a short shell creak and clack twice, open and shut (the warning)."""
    r = rng(50100)
    dur = 0.6
    n = samples(dur)
    x = _grind(n, r, 250, 1600, 26) * env_points(n, [(0, 0), (0.05, 0.6), (0.18, 0.2), (0.3, 0), (dur, 0)]) * 0.3
    mix_at(x, _clack(r, 950, 0.7), 0.2)
    mix_at(x, _clack(r, 1100, 0.8), 0.34)
    mix_at(x, _thump(samples(0.25), r, 180, 90, 0.03, 900, 0.5) * 0.3, 0.0)
    x += _bubbles(dur, r, 2, (250, 380), (450, 700), 0.4, 0.2, (0.06, 0.1))
    return _soft(_finish(x, r, 0.1), 5500)


def cangrejo_pinch():
    """The pinch: a quick wet swish of the claw through the air and a hard, hollow snap shut."""
    r = rng(50200)
    dur = 0.6
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 300), (0.08, 600), (dur, 250)], [(0, 1400), (0.08, 3000), (dur, 900)],
                [(0, 0), (0.07, 1), (0.25, 0.25), (dur, 0)]) * 0.9
    mix_at(x, lp(_clack(r, 820, 0.45), 3500), 0.08)
    mix_at(x, lp(_clack(r, 1250, 0.2), 3500), 0.095)
    mix_at(x, _thump(samples(0.25), r, 220, 100, 0.04, 1500, 0.4) * 0.45, 0.08)
    x += _bubbles(dur, r, 3, (260, 380), (450, 700), 0.3, 0.1, (0.06, 0.1))
    return _soft(_finish(x, r, 0.1), 6000)


def cangrejo_shell():
    """A punch bouncing off the crystal shell: a dull stone knock and a short, soft lithophone ring (no damage)."""
    r = rng(50300)
    dur = 0.7
    n = samples(dur)
    x = _thump(n, r, 200, 95, 0.035, 1200, 0.8) * 0.7
    ring = modal(samples(0.5), [(mf(69), 1.0, 0.1), (mf(69) * 2.76, 0.35, 0.05), (mf(76) * 1.01, 0.3, 0.07)], r,
                 strike_noise=0.2, strike_lp=3500)
    mix_at(x, ring * 0.35, 0.004)
    return _soft(_finish(x, r, 0.12), 5000)


def cangrejo_hit():
    """Hit from the front while it recovers: a crunchy knock on the softer underside and a tiny wet chitter."""
    r = rng(50400)
    dur = 0.55
    n = samples(dur)
    x = _thump(n, r, 230, 100, 0.045, 1600, 0.5) * 0.7
    x += _grit(dur, r, 200, 600, 3000) * env_ad(n, 0.002, 0.04) * 0.25
    for i in range(4):
        mix_at(x, modal(samples(0.04), [(r.uniform(1300, 1800), 1.0, 0.005)], r, strike_noise=0.4, strike_lp=4000),
               0.06 + 0.035 * i, 0.25 - 0.04 * i)
    mix_at(x, _gloop(r, 140, 260, 0.1) * 0.25, 0.02)
    return _soft(_finish(x, r, 0.1), 5500)


def cangrejo_defeat():
    """Defeat: the shell cracks open (soft crystal shards), the claws clatter down, a wet slump and bubbles, then the
    small clean D major chime of a freed creature (enemy_defeat's family)."""
    r = rng(50500)
    dur = 1.5
    n = samples(dur)
    x = _thump(n, r, 170, 70, 0.045, 1200, 0.8) * 0.6
    x += _glass(dur, r, 14, 0.05, 0.06, 1800, 6000) * 0.35
    mix_at(x, _magenta(0.35, r, 700, 0.55) * env_points(samples(0.35), [(0, 1), (0.35, 0)]) * 0.6, 0.0)
    for i, at in enumerate((0.12, 0.2, 0.31)):
        mix_at(x, _clack(r, r.uniform(800, 1100), 0.5 - 0.1 * i), at)
    mix_at(x, _gloop(r, 80, 170, 0.2) * 0.4, 0.15)
    x += _bubbles(dur, r, 6, (200, 320), (380, 650), 0.35, 0.15, (0.05, 0.12))
    for i, m in enumerate((81, 86)):
        mix_at(x, bell(mf(m), 1.0, r, model=HANDBELL, decay_scale=0.8, strike=0.06), 0.34 + 0.07 * i, 0.11)
    return _soft(_finish(x, r, 0.18), 6000)


# ================================================================== medusa (light jellyfish, letter u)
def tell_medusa():
    """The light gathers (the glow before the pulse): a warm round tone swelling and rising a fourth, throbbing faster,
    with small bubbles drawn in. Soft and round, not a whine (tell_polilla's replacement)."""
    r = rng(51000)
    dur = 0.75
    n = samples(dur)
    t = np.arange(n) / SR
    tone = _jelly_tone(n, r, [(0, mf(62)), (0.6, mf(67)), (dur, mf(67))], [(0, 0), (0.55, 1), (0.62, 1), (dur, 0)],
                       throb=5, depth=0.3)
    tone *= 1 + 0.25 * np.sin(phase_from_freq(5 + 12 * t / dur))  # the throb quickens toward the pulse
    x = tone * 0.3
    x += _bubbles(dur, r, 6, (300, 450), (550, 900), 0.45, 0.2, (0.05, 0.1))
    x += sweep_bp(shaped_noise(n, r, -3), [(0, 400), (dur, 900)], [(0, 1500), (dur, 3000)]) * env_points(
        n, [(0, 0), (0.5, 0.25), (dur, 0)]) * 0.15
    return _soft(_finish(x, r, 0.16), 5500)


def medusa_discharge():
    """The light pulse goes off (the descarga, 2 m): a soft water whump, a bloom of the warm tone falling, a quick
    rounded crackle of light through the water and a ring of bubbles. Bright enough to read, never a zap."""
    r = rng(51100)
    dur = 1.1
    n = samples(dur)
    x = _thump(n, r, 150, 70, 0.06, 900, 0.7) * 0.55
    mix_at(x, _boom(r, 0.6, 90, 50, 0.12) * 0.35, 0.0)
    m = samples(0.9)
    bloom = _jelly_tone(m, r, [(0, mf(74)), (0.9, mf(67))], [(0, 0), (0.01, 1), (0.25, 0.45), (0.9, 0)], throb=14, depth=0.4)
    mix_at(x, bloom * 0.32, 0.0)
    crk = modal(samples(0.3), [(mf(81), 0.6, 0.05), (mf(86) * 1.02, 0.4, 0.04), (mf(81) * 2.76, 0.15, 0.02)], r,
                strike_noise=0.35, strike_lp=4500)
    mix_at(x, crk * 0.25, 0.005)
    x += _slosh(n, r, [(0, 250), (0.1, 500), (dur, 200)], [(0, 1200), (0.1, 2800), (dur, 800)],
                [(0, 0), (0.03, 1), (0.3, 0.2), (dur, 0)]) * 0.35
    x += _bubbles(dur, r, 10, (250, 400), (450, 800), 0.25, 0.15, (0.05, 0.12))
    return _soft(_finish(x, r, 0.18), 6000)


def medusa_hit():
    """A punch into the bell: a soft jelly squelch (a gloop pushed in), the light flickering down, a few bubbles."""
    r = rng(51200)
    dur = 0.6
    n = samples(dur)
    x = _thump(n, r, 180, 90, 0.03, 1500, 0.6) * 0.45
    mix_at(x, _gloop(r, 220, 110, 0.16) * 0.6, 0.0)
    mix_at(x, _gloop(r, 120, 240, 0.12) * 0.35, 0.07)
    m = samples(0.4)
    mix_at(x, _jelly_tone(m, r, [(0, mf(69)), (0.4, mf(62))], [(0, 0.8), (0.4, 0)], throb=18, depth=0.6) * 0.2, 0.01)
    x += _bubbles(dur, r, 4, (300, 450), (500, 800), 0.25, 0.12, (0.05, 0.1))
    return _soft(_finish(x, r, 0.12), 5500)


def medusa_defeat():
    """Defeat: the bell squelches and deflates (gloops falling), its light sighs down and goes out, a stream of bubbles
    rises, then the small clean chime of a freed creature."""
    r = rng(51300)
    dur = 1.6
    n = samples(dur)
    x = _thump(n, r, 160, 75, 0.04, 1200, 0.6) * 0.45
    for i, (f0, f1) in enumerate(((240, 120), (200, 95), (170, 80))):
        mix_at(x, _gloop(r, f0, f1, 0.18) * (0.5 - 0.1 * i), 0.02 + 0.09 * i)
    mix_at(x, _magenta(0.35, r, 680, 0.55) * env_points(samples(0.35), [(0, 1), (0.35, 0)]) * 0.45, 0.0)
    m = samples(1.0)
    mix_at(x, _jelly_tone(m, r, [(0, mf(67)), (1.0, mf(55))], [(0, 0.9), (1.0, 0)], throb=8, depth=0.5) * 0.25, 0.03)
    x += _bubbles(dur, r, 16, (260, 420), (500, 900), 0.45, 0.22, (0.04, 0.11))
    for i, m2 in enumerate((81, 86)):
        mix_at(x, bell(mf(m2), 1.0, r, model=HANDBELL, decay_scale=0.8, strike=0.06), 0.36 + 0.07 * i, 0.1)
    return _soft(_finish(x, r, 0.2), 6000)


# ================================================================== red de raices (root-network travel)
def _root_creak(n, r, f0, f1, rate=30):
    """Living roots flexing: a low woody creak (pulsed, band-limited), the pitch sliding from f0 to f1."""
    t = np.arange(n) / SR
    ph = phase_from_freq(f0 + (f1 - f0) * t / (n / SR))
    creak = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * (0.5 + 0.5 * np.sign(np.sin(
        2 * np.pi * rate * t + 2 * smooth_random(n, 5, r))))
    return bp(creak, 120, 1600)


def raices_open():
    """The root network opens at the altar: roots stir (a soft woody creak and earth), a warm low D hum rises and two
    stone chimes ring (ui_open's D A, a fifth lower and rounder)."""
    r = rng(52000)
    dur = 1.6
    n = samples(dur)
    x = _root_creak(n, r, 140, 170, 24) * env_points(n, [(0, 0), (0.1, 0.5), (0.4, 0.2), (0.8, 0)]) * 0.25
    x += lp(shaped_noise(n, r, -6), 300) * env_points(n, [(0, 0), (0.1, 0.4), (0.6, 0)]) * 0.25
    m = samples(1.4)
    hum = additive(np.full(m, mf(50)), 5, lambda k: 1 / k ** 2, r, detune_cents=3) * env_points(m, [(0, 0), (0.4, 1), (1.4, 0)])
    mix_at(x, hum * 0.25, 0.0)
    mix_at(x, _litho(mf(62), 1.2, r, decay=0.7, strike=0.1), 0.12, 0.55)
    mix_at(x, _litho(mf(69), 1.2, r, decay=0.7, strike=0.1), 0.22, 0.5)
    return _soft(_finish(x, r, 0.2, 1.3), 5500)


def raices_select():
    """Choosing a destination: a short root tick and a small round stone chime (ui_move's family, lower and warmer)."""
    r = rng(52100)
    x = np.zeros(samples(0.5))
    mix_at(x, _litho(mf(74), 0.4, r, decay=0.18, strike=0.15), 0.0, 0.8)
    mix_at(x, _root_creak(samples(0.06), r, 220, 200, 60) * env_exp(samples(0.06), 0.015) * 0.3, 0.0)
    x += _thump(len(x), r, 500, 300, 0.008, 2500, 0.3) * 0.2
    return _soft(_finish(x, r, 0.08, 0.7), 6000)


def raices_sink():
    """The golem sinks into the roots and travels (fade out + the room load, ~1.5 s): stone settling as in rest, roots
    closing around him (creak sliding down), then a deep earthy rush through the ground that falls away."""
    r = rng(52200)
    dur = 2.4
    n = samples(dur)
    x = _thump(n, r, 110, 45, 0.08, 500, 0.6) * 0.5
    x += _boom(r, dur, 60, 30, 0.5) * 0.7
    x += rubble(dur, r, 6, 0.08, 0.06, 300, 1200) * 0.2
    x += _root_creak(n, r, 160, 90, 20) * env_points(n, [(0, 0), (0.15, 0.6), (0.7, 0.4), (1.1, 0)]) * 0.3
    rush = sweep_bp(shaped_noise(n, r, -6), [(0, 80), (0.5, 120), (1.2, 160), (dur, 60)],
                    [(0, 300), (0.5, 600), (1.2, 900), (dur, 250)])
    x += rush * env_points(n, [(0, 0), (0.4, 0.2), (1.1, 1), (1.8, 0.4), (dur, 0)]) * 0.6
    m = samples(1.8)
    hum = additive(np.full(m, mf(38)), 6, lambda k: 1 / k ** 2, r, detune_cents=4) * env_points(m, [(0, 0), (0.5, 1), (1.8, 0)])
    mix_at(x, hum * 0.35, 0.3)
    return _soft(_finish(x, r, 0.22, 1.6), 4000)


def raices_wake():
    """Waking curled at the chosen altar: a low earthy swell coming up through the ground, the roots letting go (creak
    rising), the stone body shifting, and a warm D major bloom with the altar's chimes (rest's family, short)."""
    r = rng(52300)
    dur = 2.6
    n = samples(dur)
    rise = sweep_bp(shaped_noise(n, r, -6), [(0, 60), (0.6, 120), (dur, 80)], [(0, 250), (0.6, 700), (dur, 300)])
    x = rise * env_points(n, [(0, 0), (0.5, 0.8), (0.9, 0.3), (1.5, 0)]) * 0.5
    x += _root_creak(n, r, 100, 170, 22) * env_points(n, [(0, 0), (0.35, 0.5), (0.8, 0.2), (1.2, 0)]) * 0.25
    mix_at(x, _thump(samples(0.5), r, 120, 50, 0.07, 500, 0.6) * 0.55, 0.55)
    mix_at(x, rubble(0.8, r, 4, 0.1, 0.08, 300, 1200) * 0.2, 0.55)
    swell = np.zeros(n)
    for m, g in [(38, 0.4), (50, 0.35), (57, 0.25), (62, 0.2), (66, 0.14)]:
        tone = additive(np.full(samples(1.9), mf(m)), 5, lambda k: 1 / k ** 2, r, detune_cents=3)
        mix_at(swell, tone * env_points(len(tone), [(0, 0), (0.7, 1), (1.1, 0.7), (1.9, 0)]), 0.5, g)
    x += lp(swell, 4500) * 0.6
    for i, m in enumerate((62, 69, 74)):
        mix_at(x, _litho(mf(m), 1.2, r, decay=0.8, strike=0.1), 0.75 + 0.12 * i, 0.35)
    return _soft(_finish(x, r, 0.25, 1.6), 5500)
