"""Sounds of the world moving on its own (design/arte/capas-de-vida.md, "El mundo se mueve solo"; mundo.json).

A gust on the Cornisa, a small eruption and the bubbling metal in the Hornos, stones falling far off in the caves and
the Núcleo's heartbeat. Same palette as the rest: everything soft and low (every recipe ends in _soft), the cave's
reverb, nothing harsh. Ambience, so all of them sit under the action sounds. Synthesised by code, fixed seeds, no
samples, no generative AI.
"""
import numpy as np

from dsp import SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_ad, env_points, smooth_random, mix_at
from gen_sfx import _boom, _finish, rubble, _grit
from gen_criaturas import _soft, _gloop


def wind_gust():
    """A gust over the cliff: wide pink noise that swells (0.9 s), holds and dies away (~1.8 s), its band sweeping up
    and back down, with a slow flutter and a faint whistle where it catches the rock. Matches mundo.json wind (rise,
    hold, fall)."""
    r = rng(61000)
    dur = 5.6
    n = samples(dur)
    shape = [(0, 0), (0.9, 0.85), (1.6, 1.0), (3.3, 0.9), (4.2, 0.4), (dur, 0)]
    body = sweep_bp(shaped_noise(n, r, -3), [(0, 180), (1.6, 320), (3.3, 260), (dur, 150)],
                    [(0, 900), (1.6, 2200), (3.3, 1700), (dur, 700)])
    flutter = 0.75 + 0.25 * smooth_random(n, 5.0, r, -1, 1)
    x = body * env_points(n, shape) * flutter
    whistle = bp(white(n, r), 1100, 1250, 2) * env_points(n, [(0, 0), (1.4, 0), (2.2, 0.5), (3.0, 0.3), (3.8, 0), (dur, 0)])
    x += whistle * 0.25
    return _soft(_finish(x, r, 0.12, 1.4), 5000)


def eruption_far():
    """A small eruption behind the play plane: a low muffled whump, then a rushing hiss of sparks rising and a crackle
    that thins out. Far: low-passed and wet."""
    r = rng(61100)
    dur = 3.2
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _boom(r, 1.2, 95, 42, 0.35, 0.08), 0.0, 0.9)
    hiss = sweep_bp(white(n, r), [(0, 500), (0.4, 900), (dur, 600)], [(0, 1800), (0.4, 4200), (dur, 2000)])
    x += hiss * env_points(n, [(0, 0), (0.12, 0.5), (0.9, 0.35), (2.2, 0.08), (dur, 0)]) * 0.45
    crackle = _grit(dur, r, 120, 900, 4500) * env_points(n, [(0, 0), (0.2, 0.7), (1.2, 0.3), (2.6, 0), (dur, 0)])
    x += crackle * 0.35
    return _soft(_finish(lp(x, 3200, 2), r, 0.3, 1.6), 3500)


def lava_bubble(v):
    """A thick bubble of molten metal popping: a low gloop and a soft wet pop."""
    r = rng(61200 + v)
    dur = 0.45
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _gloop(r, 55 + 10 * v, 130 + 25 * v, 0.22), 0.0, 1.0)
    pop = bp(white(samples(0.03), r), 300, 1400, 2) * env_ad(samples(0.03), 0.001, 0.012)
    mix_at(x, pop, 0.16 + 0.03 * v, 0.35)
    return _soft(_finish(x, r, 0.2, 1.2), 2500)


def rockfall_far(v):
    """Stones falling far off: a trickle of grit, then a few small stones clacking down, all distant (low-passed, wet,
    quiet against the near sounds)."""
    r = rng(61300 + v)
    dur = 2.4
    n = samples(dur)
    x = np.zeros(n)
    x += _grit(dur, r, 90, 700, 3500) * env_points(n, [(0, 0), (0.15, 0.4), (0.8, 0.2), (1.6, 0), (dur, 0)]) * 0.5
    x += rubble(dur, r, 7 + 2 * v, 0.45, 0.2, 300, 1800) * 0.8
    return _soft(_finish(lp(x, 2400, 2), r, 0.35, 1.8), 2400)


def core_heartbeat():
    """The Núcleo's heart: two deep thumps (lub-dub, 0.32 s apart like the light, the second weaker), felt more than
    heard: a sub sine with a pitch drop and a soft body, through stone."""
    r = rng(61400)
    dur = 1.6
    n = samples(dur)
    x = np.zeros(n)
    for at, g in ((0.0, 1.0), (0.32, 0.6)):
        mix_at(x, _boom(r, 0.7, 70, 38, 0.18, 0.05), at, g)
        mix_at(x, lp(white(samples(0.08), r), 260, 2) * env_ad(samples(0.08), 0.004, 0.03), at, 0.25 * g)
    return _soft(_finish(x, r, 0.15, 1.6), 900)
