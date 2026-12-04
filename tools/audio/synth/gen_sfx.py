"""Nucleo SFX recipes (mono). Adapted from The Pilgrim's Penance gen_sfx.py (helpers _thump, _drip, footstep layering).

Sound world: a peaceful, mossy turquoise cave and a 2.4 m stone giant. Stone is heavy, round and warm (low thumps,
pebble rubble, grit), never metallic. Corruption is an unnatural magenta layer: glassy, inharmonic, slightly detuned.
Every recipe returns a float array before loudness normalisation (build.py). Seeds are fixed: the set is reproducible.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, eq, sweep_bp, env_exp, env_ad, env_ar, env_points,
                 fade, smooth_random, mix_at, modal, bell, HANDBELL, crackle, make_ir, convolve, trim_tail, additive,
                 choir, phase_from_freq, loop_crossfade)


def mf(m):
    """MIDI note -> Hz."""
    return 440.0 * 2 ** ((m - 69) / 12.0)


# The game's motif (see gen_music.py): A4 E5 D5 B4 in D major (5, 2', 1', 6).
MOTIF = (69, 76, 74, 71)

# Lithophone / stone marimba bar (warm, wooden-stone): strong fundamental, marimba-like 4th partial.
LITHO = [(1.0, 1.0, 1.0), (2.0, 0.05, 0.5), (3.93, 0.22, 0.3), (9.2, 0.05, 0.08)]


# ------------------------------------------------------------------ building blocks
def _thump(n, r, f0=100, f1=55, tau=0.05, noise_lp=600, noise_amt=0.6):
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t / 0.02)
    body = np.sin(phase_from_freq(f)) * np.exp(-t / tau)
    m = min(n, samples(0.03))
    nz = np.zeros(n)
    nz[:m] = white(m, r) * env_exp(m, 0.008)
    return body + noise_amt * lp(nz, noise_lp, 2)


def _boom(r, dur, f0, f1, tau, drop_tau=0.04):
    """Sub impact: a sine whose pitch falls from f0 to f1."""
    n = samples(dur)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t / drop_tau)
    return np.sin(phase_from_freq(f)) * env_ad(n, 0.002, tau)


def _pebble(r, f_lo=400, f_hi=2500):
    n = samples(0.09)
    modes = [(r.uniform(f_lo, f_hi), r.uniform(0.4, 1.0), r.uniform(0.006, 0.022)) for _ in range(3)]
    return modal(n, modes, r, strike_noise=0.5, strike_lp=6000)


def rubble(dur, r, count, center=0.3, spread=0.25, f_lo=300, f_hi=2500):
    """Cascade of small stones (gaussian time density around center, fraction of dur), later stones quieter."""
    n = samples(dur)
    out = np.zeros(n)
    for _ in range(count):
        t = min(abs(r.normal(center * dur, spread * dur)), dur - 0.1)
        g = r.uniform(0.2, 1.0) * max(0.15, 1.0 - t / dur)
        mix_at(out, _pebble(r, f_lo, f_hi), t, g)
    return out


def _crack(r, dur=0.12, lo=300, hi=7000, total=None):
    """Sharp stone crack transient."""
    n = samples(dur)
    x = bp(white(n, r), lo, hi, 2) * env_exp(n, 0.006)
    x += modal(n, [(r.uniform(1200, 2200), 0.5, 0.01), (r.uniform(2600, 3800), 0.3, 0.008)], r)
    if total is not None and samples(total) > n:
        x = np.concatenate([x, np.zeros(samples(total) - n)])
    return x


def _grit(dur, r, rate=300, lo=700, hi=6000):
    return crackle(dur, r, rate_hz=rate, lo=lo, hi=hi, tau=0.0012)


def _whoosh(dur, r, lo_pts, hi_pts, shape):
    n = samples(dur)
    x = sweep_bp(white(n, r), lo_pts, hi_pts)
    return x * env_points(n, shape) ** 2


def _cave(r, rt=1.1, stereo=False):
    return make_ir(min(rt * 1.4, 3.0), r, rt60=rt, stereo=stereo, damp_hz=3800, predelay=0.015, early=8)


def _glass(dur, r, count, center=0.2, spread=0.2, f_lo=2200, f_hi=9000):
    """Glassy micro-shards: high inharmonic modal pings."""
    n = samples(dur)
    out = np.zeros(n)
    for _ in range(count):
        t = min(abs(r.normal(center * dur, spread * dur)), dur - 0.12)
        m = samples(0.12)
        modes = [(r.uniform(f_lo, f_hi), r.uniform(0.3, 1.0), r.uniform(0.01, 0.05)) for _ in range(3)]
        mix_at(out, modal(m, modes, r, strike_noise=0.3, strike_lp=12000), t, r.uniform(0.2, 1.0) * max(0.2, 1 - t / dur))
    return out


def _magenta(dur, r, f=740.0, drop=0.7, detune=1.06):
    """The corruption's voice: two detuned, slightly inharmonic tones with a fast flutter, sliding down."""
    n = samples(dur)
    t = np.arange(n) / SR
    glide = 1.0 - (1.0 - drop) * (t / dur)
    flutter = 1 + 0.5 * np.sin(2 * np.pi * 13 * t)
    x = np.zeros(n)
    for k, (ratio, g) in enumerate([(1.0, 1.0), (detune, 0.8), (2.41, 0.35), (2.41 * detune, 0.25)]):
        x += g * np.sin(phase_from_freq(f * ratio * glide) + r.uniform(0, 6.28))
    return x * flutter * 0.3


def _litho(f, dur, r, decay=1.2, strike=0.08):
    return bell(f, dur, r, model=LITHO, decay_scale=decay, strike=strike, detune_cents=2)


def _finish(x, r, wet=0.18, rt=1.1, thresh=-50, min_len=0.1, tail=0.05):
    if wet > 0:
        x = convolve(x, _cave(r, rt), wet=wet)
    return trim_tail(x, thresh, min_len, tail)


# ------------------------------------------------------------------ giant movement
def step_stone(v):
    """Heavy stone foot: a deep pitch-dropping thud with a short soft scuff. No pebble rattle: the developer found the
    loose-stone clatter on every step noisy (2026-12-02)."""
    r = rng(1000 + v)
    dur = 0.6
    n = samples(dur)
    x = _boom(r, dur, 95 + 8 * v, 38, 0.09) * 1.1
    x += _thump(n, r, 160, 70, 0.03, 900, 0.9) * 0.5
    x += _grit(dur, r, 300, 300, 1800) * env_ad(n, 0.003, 0.025) * 0.18
    return _finish(lp(x, 5000), r, 0.12)


def jump():
    """The giant pushes off: stone body grinding and a heavy upward air push."""
    r = rng(1100)
    dur = 0.45
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 150), (0.25, 400), (dur, 300)], [(0, 700), (0.25, 1800), (dur, 900)],
                [(0, 0), (0.12, 1), (dur, 0)]) * 0.9
    x += _thump(n, r, 120, 55, 0.05, 700, 0.8) * 0.6
    grind = bp(shaped_noise(n, r, -3), 120, 900) * env_points(n, [(0, 0), (0.03, 1), (0.15, 0)]) * 0.4
    x += grind + rubble(dur, r, 3, 0.05, 0.05, 400, 1600) * 0.3
    return _finish(x, r, 0.1)


def land():
    r = rng(1200)
    dur = 0.8
    n = samples(dur)
    x = _boom(r, dur, 90, 34, 0.13) * 1.2
    x += _thump(n, r, 150, 60, 0.04, 1000, 1.0) * 0.6
    x += _grit(dur, r, 500, 500, 4500) * env_ad(n, 0.003, 0.07) * 0.5
    x += rubble(dur, r, 7, 0.12, 0.15, 300, 2000) * 0.45
    return _finish(lp(x, 6000), r, 0.15)


def land_heavy():
    """A long fall: the cave floor takes the giant's weight, debris rattles down."""
    r = rng(1300)
    dur = 1.6
    n = samples(dur)
    x = _boom(r, dur, 70, 26, 0.32) * 1.4
    x += _thump(n, r, 140, 50, 0.06, 1200, 1.2) * 0.7
    x += _crack(r, 0.15, total=dur) * 0.4
    x += _grit(dur, r, 700, 400, 5000) * env_ad(n, 0.004, 0.12) * 0.6
    x += rubble(dur, r, 22, 0.25, 0.25, 250, 2200) * 0.5
    x += lp(shaped_noise(n, r, -6), 140) * env_ad(n, 0.01, 0.4) * 0.5
    return _finish(x, r, 0.22, 1.4)


def punch_swing():
    """A massive stone fist through the air: low, wide whoosh."""
    r = rng(1400)
    dur = 0.4
    x = _whoosh(dur, r, [(0, 120), (0.16, 350), (dur, 150)], [(0, 600), (0.16, 2000), (dur, 600)],
                [(0, 0), (0.14, 1), (dur, 0)])
    n = samples(dur)
    x += lp(shaped_noise(n, r, -6), 200) * env_points(n, [(0, 0), (0.14, 1), (dur, 0)]) ** 2 * 0.25
    return _finish(x, r, 0.08)


def punch_hit():
    r = rng(1500)
    dur = 0.6
    n = samples(dur)
    x = _boom(r, dur, 140, 55, 0.07) * 1.0
    x += _thump(n, r, 220, 90, 0.025, 2000, 1.0) * 0.6
    x += _crack(r, 0.1, 400, 6000, total=dur) * 0.5
    x += rubble(dur, r, 6, 0.08, 0.1, 400, 2400) * 0.4
    return _finish(x, r, 0.15)


def wall_break():
    """A cracked wall gives way: crack, a deep boom, then a long cascade of rubble and dust."""
    r = rng(1600)
    dur = 2.2
    n = samples(dur)
    x = _crack(r, 0.2, 200, 7000, total=dur) * 0.8
    x += _boom(r, dur, 80, 30, 0.35) * 1.2
    x += rubble(dur, r, 45, 0.25, 0.22, 200, 2500) * 0.6
    x += rubble(dur, r, 10, 0.12, 0.08, 120, 600) * 0.8
    dust = bp(white(n, r), 600, 5000) * env_points(n, [(0, 0), (0.08, 0.6), (0.8, 0.3), (dur, 0)]) * 0.12
    x += dust + _grit(dur, r, 300, 600, 5000) * env_ad(n, 0.01, 0.5) * 0.35
    return _finish(x, r, 0.25, 1.5)


def ram():
    """Dash rush: the stone body surges forward, a grinding rumble under a rising gust."""
    r = rng(1700)
    dur = 0.7
    n = samples(dur)
    gust = _whoosh(dur, r, [(0, 150), (0.4, 500), (dur, 300)], [(0, 800), (0.4, 3000), (dur, 1200)],
                   [(0, 0), (0.08, 0.8), (0.4, 1), (dur, 0)])
    t = np.arange(n) / SR
    rumble = lp(shaped_noise(n, r, -6), 220) * (1 + 0.6 * np.sin(2 * np.pi * 18 * t)) * env_ar(n, 0.04, 0.3) * 0.8
    tone = np.sin(phase_from_freq(55 + 40 * t / dur)) * env_ar(n, 0.05, 0.3) * 0.35
    x = gust + rumble + tone + _thump(n, r, 110, 50, 0.05, 600, 0.6) * 0.5
    return _finish(x, r, 0.1)


def charge_loop():
    """1 s seamless loop: a rising hum (Shepard glissando, one octave per second, so it rises forever) over a steady drone.
    Turquoise energy gathering in the stone."""
    r = rng(1800)
    L, X = 1.0, 0.25
    T = L + X
    n = samples(T)
    t = np.arange(n) / SR
    x = np.zeros(n)
    base, octaves = 110.0, 5
    for k in range(octaves):
        pos = (k + t / L) % octaves                                   # octave position, wraps every L*octaves
        f = base * 2 ** pos
        lg = (pos - octaves / 2) / (octaves / 4)
        amp = np.exp(-0.5 * lg * lg)
        x += amp * np.sin(phase_from_freq(f) + r.uniform(0, 6.28))
    x *= 0.5
    x += 0.45 * np.sin(2 * np.pi * 55 * t) + 0.2 * np.sin(2 * np.pi * 110 * t + 1.0)
    x += 0.08 * bp(white(n, r), 1500, 6000) * smooth_random(n, 12, r, 0.4, 1.0)
    x *= 1 + 0.12 * np.sin(2 * np.pi * 8 * t)
    return loop_crossfade(x, L, X)


def purify_slam():
    """The giant's slam purifies: a deep impact, then colour returns as a bright, rising, shimmering sweep (D major)."""
    r = rng(1900)
    dur = 3.2
    n = samples(dur)
    x = _boom(r, dur, 75, 28, 0.35) * 1.3
    x += _thump(n, r, 170, 60, 0.05, 1500, 1.0) * 0.7
    x += rubble(dur, r, 14, 0.08, 0.1, 300, 2000) * 0.35
    shimmer = np.zeros(n)
    notes = [62, 66, 69, 71, 74, 78, 81, 83, 86, 90]
    for i, m in enumerate(notes):
        b = bell(mf(m), 2.4, r, model=HANDBELL, decay_scale=1.3, strike=0.12)
        mix_at(shimmer, b, 0.12 + i * 0.06, 0.6 * (0.6 + 0.4 * i / len(notes)))
    sweep = _whoosh(dur, r, [(0, 800), (0.9, 5000), (dur, 6000)], [(0, 2500), (0.9, 12000), (dur, 14000)],
                    [(0, 0), (0.15, 0.2), (0.7, 1), (dur, 0)]) * 0.05
    swell = choir(mf(62), 2.8, r, vowel="ah", voices=3, attack=0.5, release=1.6) * 0.25
    swell += choir(mf(69), 2.8, r, vowel="ah", voices=3, attack=0.6, release=1.6) * 0.18
    mix_at(shimmer, swell, 0.1)
    x += hp(shimmer, 250) + sweep
    return _finish(x, r, 0.3, 1.8, -52, 1.0, 0.3)


def crust_dissolve():
    """Magenta crust dissolving: glassy crackle and a detuned, falling magenta tone that fizzes out."""
    r = rng(2000)
    dur = 1.4
    n = samples(dur)
    x = _glass(dur, r, 40, 0.25, 0.25) * 0.6
    x += crackle(dur, r, rate_hz=350, lo=1800, hi=10000, tau=0.0015) * env_points(n, [(0, 0), (0.05, 1), (dur, 0)]) * 0.7
    x += _magenta(dur, r, 880, 0.6) * env_points(n, [(0, 0), (0.03, 1), (0.5, 0.5), (dur, 0)])
    x += sweep_bp(white(n, r), [(0, 3000), (dur, 800)], [(0, 9000), (dur, 2500)]) * env_ad(n, 0.01, 0.35) * 0.15
    return _finish(x, r, 0.2)


def resist():
    """Something does not give way: a dull, muffled stone thud with no ring."""
    r = rng(2100)
    dur = 0.4
    n = samples(dur)
    x = _thump(n, r, 120, 70, 0.045, 400, 1.0) + _boom(r, dur, 90, 60, 0.05) * 0.6
    return _finish(lp(x, 500, 3), r, 0.05)


def deep_reject():
    """Deep corruption rejects a wave (no CARGA yet): a heavier, deader thud than resist, with a low woody groan of old
    roots straining and a little dry grit. No ring, no magenta tone, no sweep: nothing is cleansed."""
    r = rng(2150)
    dur = 0.9
    n = samples(dur)
    t = np.arange(n) / SR
    x = _thump(n, r, 95, 48, 0.07, 300, 1.0) * 1.1 + _boom(r, dur, 70, 38, 0.12, 0.06) * 0.8
    # the groan: a low bowed-wood creak (sawtooth-ish, pitch sagging), heavily low-passed
    f = 62 - 10 * (t / dur) + 3 * smooth_random(n, 9, r, -1, 1)
    ph = phase_from_freq(f)
    groan = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * env_points(n, [(0, 0), (0.05, 0.8), (0.35, 0.5), (dur, 0)])
    x += lp(groan * (1 + 0.6 * smooth_random(n, 25, r, -1, 1)), 400, 2) * 0.55
    x += _grit(dur, r, 120, 500, 2500) * env_points(n, [(0, 0), (0.06, 0.25), (0.5, 0)]) * 0.5
    return _finish(lp(x, 700, 3), r, 0.06)


def climb(v):
    """Hands in hanging vines: leafy rustle with a soft creak of stems."""
    r = rng(2200 + v)
    dur = 0.35
    n = samples(dur)
    leaves = crackle(dur, r, rate_hz=600, lo=1800, hi=9000, tau=0.0015)
    leaves *= env_points(n, [(0, 0), (0.02, 1), (0.1, 0.6), (0.18, 0.8), (dur, 0)])
    swish = bp(white(n, r), 1500, 7000) * env_points(n, [(0, 0), (0.04, 1), (dur, 0)]) ** 2 * 0.25
    t = np.arange(n) / SR
    creak = np.sin(phase_from_freq(np.full(n, 220 + 40 * v) * (1 + 0.1 * np.sin(2 * np.pi * 7 * t)))) * 0.08
    creak = bp(creak * (1 + np.sign(np.sin(2 * np.pi * 60 * t))) * env_ad(n, 0.03, 0.06), 300, 2500)
    x = leaves * 0.8 + swish + creak + _thump(n, r, 100, 60, 0.02, 400, 0.5) * 0.25
    return _finish(x, r, 0.08)


def hurt():
    """The giant is struck: impact, crack, and a low stone groan."""
    r = rng(2300)
    dur = 0.9
    n = samples(dur)
    x = _thump(n, r, 200, 80, 0.04, 1500, 1.0) * 0.8 + _crack(r, 0.1, total=dur) * 0.5
    t = np.arange(n) / SR
    groan = additive(90 * (1 - 0.25 * t / dur), 12, lambda k: 1 / k ** 1.2, r) * env_points(n, [(0, 0), (0.05, 1), (dur, 0)])
    x += bp(groan, 80, 1200) * 0.35 + rubble(dur, r, 5, 0.1, 0.1, 400, 2000) * 0.3
    return _finish(x, r, 0.15)


def death():
    """The giant crumbles: a long descending groan, cracks and a slow rubble collapse."""
    r = rng(2400)
    dur = 3.2
    n = samples(dur)
    t = np.arange(n) / SR
    groan = additive(80 * 2 ** (-1.2 * t / dur), 16, lambda k: 1 / k ** 1.1, r)
    groan = bp(groan, 60, 1000) * env_points(n, [(0, 0), (0.1, 1), (1.8, 0.7), (dur, 0)]) * 0.5
    x = groan + _crack(r, 0.15, total=dur) * 0.6
    mix_at(x, _crack(r, 0.15, 300, 5000) * 0.4, 0.7)
    mix_at(x, _boom(r, 2.0, 70, 25, 0.4) * 1.2, 1.1)
    x += rubble(dur, r, 50, 0.5, 0.25, 200, 2000) * 0.5
    return _finish(x, r, 0.3, 1.8, -52, 1.0, 0.3)


def rest():
    """The giant curls into a stone and connects with the planet: deep settling stone, then a warm resonant D major swell."""
    r = rng(2500)
    dur = 5.0
    n = samples(dur)
    settle = lp(shaped_noise(n, r, -6), 200) * env_points(n, [(0, 0), (0.15, 1), (0.9, 0.3), (1.4, 0)]) * 0.6
    settle += _boom(r, dur, 60, 32, 0.45) * 0.9
    mix_at(settle, _thump(samples(0.5), r, 110, 45, 0.08, 500, 0.6) * 0.6, 0.55)
    settle += rubble(dur, r, 4, 0.05, 0.05, 300, 1200) * 0.25
    swell = np.zeros(n)
    for m, g in [(38, 0.5), (50, 0.4), (57, 0.3), (62, 0.25), (66, 0.18)]:
        tone = additive(np.full(samples(4.2), mf(m)), 6, lambda k: 1 / k ** 2, r, detune_cents=3)
        tone *= env_points(len(tone), [(0, 0), (1.6, 1), (2.6, 0.8), (4.2, 0)])
        mix_at(swell, tone, 0.6, g)
    swell += np.concatenate([np.zeros(samples(0.6)),
                             choir(mf(62), dur - 0.6, r, vowel="oo", voices=3, attack=1.5, release=1.8)]) * 0.35
    bowl = modal(samples(4.0), [(mf(62), 0.5, 2.0), (mf(62) * 2.71, 0.2, 1.2), (mf(62) * 5.1, 0.08, 0.7)], r, strike_noise=0.05)
    mix_at(swell, bowl, 1.2, 0.35)
    x = settle + lp(swell, 5000) * 0.8
    return _finish(x, r, 0.3, 2.0, -52, 2.0, 0.5)


def altar_pickup():
    """Ability gained at an altar: the game's motif on a bright lithophone + handbell, resolving into a shimmering chord."""
    r = rng(2600)
    dur = 3.4
    n = samples(dur)
    x = np.zeros(n)
    onsets = (0.0, 0.18, 0.36, 0.72)
    for (m, t) in zip(MOTIF, onsets):
        mix_at(x, _litho(mf(m + 12), 2.0, r, decay=1.0, strike=0.12), t, 0.6)
        mix_at(x, bell(mf(m + 12), 2.0, r, model=HANDBELL, decay_scale=1.0, strike=0.1), t, 0.25)
    for i, m in enumerate((74, 78, 81, 86)):
        mix_at(x, bell(mf(m + 12), 2.6, r, model=HANDBELL, decay_scale=1.4, strike=0.08), 1.05 + 0.04 * i, 0.22)
    pad = choir(mf(74), 2.4, r, vowel="ah", voices=3, attack=0.3, release=1.2) * 0.2
    mix_at(x, pad, 0.9)
    return _finish(x, r, 0.3, 1.8, -52, 1.5, 0.3)


def altar_fade():
    """Ending B (design/narrativa/final.md, B1): the altar of N3 goes out behind the golem. altar_pickup's family turned
    down: the motif's last notes falling on a dull lithophone (D - B - A), each softer and darker, over a low D hum that
    sinks a little and fades. No dissonance: a light going out, not a punishment. About 3.8 s."""
    r = rng(2610)
    dur = 3.8
    n = samples(dur)
    x = np.zeros(n)
    for i, (m, t) in enumerate(zip((74, 71, 69), (0.0, 0.55, 1.2))):
        mix_at(x, lp(_litho(mf(m), 2.6, r, decay=1.4, strike=0.05), 3200 - 700 * i), t, 0.55 * 0.75 ** i)
    t = np.arange(n) / SR
    f = mf(50) * (1.0 - 0.03 * np.clip(t / dur, 0, 1))
    hum = (np.sin(phase_from_freq(f)) + 0.35 * np.sin(phase_from_freq(f * 2.0))) * env_ar(n, 0.4, 2.6) * 0.16
    x += hum * np.exp(-t / 1.6)
    return _finish(x, r, 0.3, 1.8, -52, 1.5, 0.3)


def hatch_break():
    """A hatch in the floor gives way under a slam: crack, a creak, a heavy drop and rubble below."""
    r = rng(2700)
    dur = 1.6
    n = samples(dur)
    x = _crack(r, 0.15, 200, 6000, total=dur) * 0.7
    t = np.arange(samples(0.35)) / SR
    creak = np.sin(phase_from_freq(140 - 60 * t / 0.35)) * (1 + np.sign(np.sin(2 * np.pi * 45 * t)))
    mix_at(x, bp(creak, 200, 2500) * env_ar(len(t), 0.02, 0.1) * 0.2, 0.05)
    mix_at(x, _boom(r, 1.0, 85, 35, 0.2), 0.32)
    mix_at(x, rubble(1.2, r, 25, 0.2, 0.2, 250, 2200) * 0.55, 0.3)
    return _finish(x, r, 0.25, 1.4)


# ------------------------------------------------------------------ boss (the Guardian)
def boss_slam():
    r = rng(2800)
    dur = 2.0
    n = samples(dur)
    x = _boom(r, dur, 60, 22, 0.45) * 1.0
    x += _thump(n, r, 130, 45, 0.08, 1200, 1.2) * 1.0 + _crack(r, 0.2, 200, 6000, total=dur) * 0.6
    x += rubble(dur, r, 30, 0.2, 0.2, 200, 2000) * 0.5
    x += lp(shaped_noise(n, r, -6), 120) * env_ad(n, 0.01, 0.5) * 0.6
    return _finish(x, r, 0.25, 1.6)


def boss_shockwave():
    """A rolling ground wave: low rumble travelling outwards under a broad rising-then-falling gust."""
    r = rng(2900)
    dur = 1.5
    n = samples(dur)
    t = np.arange(n) / SR
    rumble = lp(shaped_noise(n, r, -6), 180) * (1 + 0.5 * np.sin(2 * np.pi * 11 * t)) * env_points(n, [(0, 0), (0.1, 1), (dur, 0)]) * 0.45
    gust = _whoosh(dur, r, [(0, 100), (0.4, 400), (dur, 150)], [(0, 600), (0.4, 2500), (dur, 700)],
                   [(0, 0), (0.35, 1), (dur, 0)]) * 0.8
    x = rumble + gust + _grit(dur, r, 200, 400, 3000) * env_points(n, [(0, 0), (0.2, 1), (dur, 0)]) * 0.4
    return _finish(x, r, 0.15)


def boss_rain_warning():
    """Telegraph before crystals fall from the ceiling: a high trembling crystal shimmer over a rumble from above."""
    r = rng(3000)
    dur = 1.3
    n = samples(dur)
    t = np.arange(n) / SR
    trem = 0.5 + 0.5 * np.sin(2 * np.pi * 14 * t)
    chime = np.zeros(n)
    for f in (2093.0, 2349.0, 2794.0, 3136.0):
        chime += np.sin(2 * np.pi * f * t + r.uniform(0, 6.28)) * r.uniform(0.5, 1.0)
    chime *= trem * env_points(n, [(0, 0), (0.15, 0.6), (1.0, 1.0), (dur, 0)]) * 0.3
    rumble = lp(shaped_noise(n, r, -6), 150) * env_points(n, [(0, 0), (0.2, 1), (1.1, 0.8), (dur, 0)]) * 0.15
    dust = bp(white(n, r), 2000, 8000) * env_points(n, [(0, 0), (0.5, 0.4), (dur, 0)]) * 0.06
    return _finish(chime + rumble + dust + _glass(dur, r, 10, 0.6, 0.3) * 0.3, r, 0.2)


def crystal_fall():
    """A crystal falls and shatters: a short falling whistle, then a bright glass break."""
    r = rng(3100)
    dur = 1.1
    n = samples(dur)
    t = np.arange(samples(0.3)) / SR
    whistle = np.sin(phase_from_freq(3200 - 1800 * t / 0.3)) * env_points(len(t), [(0, 0), (0.25, 0.25), (0.3, 0)]) * 0.3
    x = np.zeros(n)
    mix_at(x, whistle, 0.0)
    mix_at(x, _glass(0.8, r, 35, 0.1, 0.15, 1800, 10000) * 0.8 + _crack(r, 0.8, 1500, 10000)[:samples(0.8)] * 0.4, 0.3)
    mix_at(x, _thump(samples(0.3), r, 200, 100, 0.03, 2000, 0.5) * 0.4, 0.3)
    return _finish(x, r, 0.2)


def node_break():
    """A corruption node bursts: magenta glass shatter, a dissonant chord collapsing, then a clean release shimmer."""
    r = rng(3200)
    dur = 2.4
    n = samples(dur)
    x = _glass(dur, r, 50, 0.1, 0.12) * 0.7 + _crack(r, 0.2, 800, 10000, total=dur) * 0.5
    mag = _magenta(1.2, r, 620, 0.45, 1.07) * env_points(samples(1.2), [(0, 1), (1.2, 0)]) * 1.2
    mix_at(x, mag, 0.0)
    x += _boom(r, dur, 90, 40, 0.2) * 0.7
    for i, m in enumerate((81, 86, 90)):
        mix_at(x, bell(mf(m), 1.6, r, model=HANDBELL, decay_scale=1.2, strike=0.08), 0.7 + 0.08 * i, 0.15)
    return _finish(x, r, 0.25, 1.4)


def boss_defeat():
    """The Guardian falls: a great crumble, then the magenta drains and a consonant D major swell rises and settles."""
    r = rng(3300)
    dur = 6.0
    n = samples(dur)
    x = _boom(r, 3.0, 55, 20, 0.7) * 1.4
    x = np.concatenate([x, np.zeros(n - len(x))])
    x += rubble(dur, r, 70, 0.2, 0.15, 200, 2200) * 0.5
    mix_at(x, _crack(r, 0.2, 200, 6000) * 0.6, 0.0)
    mix_at(x, _magenta(1.5, r, 700, 0.4, 1.06) * env_points(samples(1.5), [(0, 0.8), (1.5, 0)]), 0.1)
    swell = np.zeros(n)
    for m, g in [(38, 0.5), (50, 0.4), (57, 0.32), (62, 0.3), (66, 0.25), (69, 0.2)]:
        tone = additive(np.full(samples(4.5), mf(m)), 7, lambda k: 1 / k ** 1.8, r, detune_cents=4)
        tone *= env_points(len(tone), [(0, 0), (2.0, 1), (3.0, 0.8), (4.5, 0)])
        mix_at(swell, tone, 1.4, g)
    mix_at(swell, choir(mf(74), 4.0, r, vowel="ah", voices=4, attack=1.6, release=1.8) * 0.3, 1.6)
    for i, m in enumerate(MOTIF):
        mix_at(swell, bell(mf(m + 12), 2.4, r, model=HANDBELL, decay_scale=1.3, strike=0.1), 2.6 + 0.35 * i, 0.22)
    x += lp(swell, 6000) * 0.7
    return _finish(x, r, 0.3, 2.2, -52, 3.0, 0.5)


def gate_close():
    """Rocks fall to block the boss room: a growing cascade ending in a heavy slab thud."""
    r = rng(3400)
    dur = 2.4
    n = samples(dur)
    x = rubble(dur, r, 60, 0.35, 0.2, 200, 2000) * 0.5
    x += lp(shaped_noise(n, r, -6), 160) * env_points(n, [(0, 0), (0.9, 1), (1.3, 0.4), (dur, 0)]) * 0.5
    mix_at(x, _boom(r, 1.0, 75, 28, 0.3) * 1.3 + _thump(samples(1.0), r, 150, 55, 0.06, 1200, 1.0) * 0.6, 0.95)
    mix_at(x, rubble(1.0, r, 15, 0.1, 0.15, 400, 2500) * 0.4, 1.0)
    return _finish(x, r, 0.25, 1.5)


def gate_open():
    """The blocking rocks slide away: a long stone grind with small debris, ending in a soft settle."""
    r = rng(3500)
    dur = 2.2
    n = samples(dur)
    t = np.arange(n) / SR
    grind = bp(shaped_noise(n, r, -3), 90, 900) * (0.7 + 0.3 * smooth_random(n, 25, r))
    grind *= env_points(n, [(0, 0), (0.2, 1), (1.6, 0.9), (2.0, 0)]) * 0.6
    groan = additive(70 + 10 * t, 10, lambda k: 1 / k ** 1.3, r) * env_points(n, [(0, 0), (0.3, 1), (1.8, 0.6), (2.0, 0)]) * 0.12
    x = grind + bp(groan, 60, 800) + rubble(dur, r, 18, 0.5, 0.3, 400, 2000) * 0.3
    mix_at(x, _thump(samples(0.4), r, 100, 50, 0.05, 500, 0.6) * 0.5, 1.9)
    return _finish(x, r, 0.2, 1.3)


# ------------------------------------------------------------------ world
def door_transition():
    """Moving to the next room: a soft, airy whoosh."""
    r = rng(3600)
    dur = 0.7
    x = _whoosh(dur, r, [(0, 250), (0.35, 600), (dur, 300)], [(0, 1200), (0.35, 3500), (dur, 1500)],
                [(0, 0), (0.35, 1), (dur, 0)]) * 0.6
    return _finish(x, r, 0.15)


def drip(v):
    """A single water drop in the cave, with the cave answering."""
    r = rng(3700 + v)
    f0 = (900.0, 1180.0, 1420.0)[v % 3]
    dur = 0.12
    n = samples(dur)
    t = np.arange(n) / SR
    f = f0 * (1.0 + 0.9 * (1.0 - np.exp(-t / 0.012)))
    tone = np.sin(phase_from_freq(f)) * env_ad(n, 0.0008, 0.022)
    m = samples(0.02)
    sp = np.zeros(n)
    sp[:m] = bp(white(m, r), 2500, 9000, 2) * env_exp(m, 0.004) * 0.25
    x = np.zeros(samples(1.6))
    mix_at(x, tone + sp, 0.0)
    x = convolve(x, make_ir(1.6, r, rt60=1.4, stereo=False, damp_hz=3500, predelay=0.02, early=10), wet=0.5)
    return trim_tail(x, -52, 0.5, 0.15)


# ------------------------------------------------------------------ UI (small stone chimes)
def ui_open():
    r = rng(3800)
    x = np.zeros(samples(1.2))
    mix_at(x, _litho(mf(74), 1.0, r, decay=0.6, strike=0.1), 0.0, 0.7)
    mix_at(x, _litho(mf(81), 1.0, r, decay=0.6, strike=0.1), 0.08, 0.6)
    return _finish(x, r, 0.12, 0.9)


def ui_move():
    r = rng(3900)
    x = _litho(mf(86), 0.25, r, decay=0.12, strike=0.2)
    x += _thump(len(x), r, 900, 600, 0.006, 4000, 0.3) * 0.2
    return _finish(x, r, 0.05, 0.6, -55, 0.06, 0.02)


def ui_confirm():
    r = rng(4000)
    x = np.zeros(samples(1.4))
    mix_at(x, _litho(mf(81), 1.0, r, decay=0.7, strike=0.12), 0.0, 0.6)
    mix_at(x, _litho(mf(86), 1.2, r, decay=0.8, strike=0.12), 0.07, 0.7)
    mix_at(x, bell(mf(98), 1.2, r, model=HANDBELL, decay_scale=0.8, strike=0.05), 0.07, 0.15)
    return _finish(x, r, 0.12, 0.9)
