"""The bosses' shared stage (docs/enemigos.md, "Entrada, muerte y barreras de los jefes"): the intro roars, the low boom
under the cut music on the killing blow, the body's burst and the arena barriers slamming shut and sinking back.

Three roar families so every boss reads as itself: stone (the Guardian, the Last Sentinel, the Foreman: a grinding
throat of rock), beast (the forest doe, the crystal serpent, the drowned one: a bellow with a breathy formant voice) and
shadow (the core's Sombra: the stone roar echoed, lower, with the reversed swell and the magenta voice). Every roar
carries the corruption's magenta layer at its peak. Same palette and helpers as gen_sfx.py / gen_jefes_sfx.py; all
synthesised by code, fixed seeds, no samples, no generative AI.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_exp, env_points, env_ad,
                 smooth_random, mix_at, additive, formant, phase_from_freq, crackle, modal)
from gen_sfx import mf, _thump, _boom, _crack, _magenta, _litho, _finish, rubble, _glass, _whoosh
from gen_criaturas import _soft, _grind
from gen_jefes_sfx import _echo


def _throat(n, r, f_pts, rough=0.4, harm=18, lo=70, hi=1800, detune=10):
    """A rough, voiced roar: an additive tone along f_pts with a fast irregular amplitude (the rattle of the throat)."""
    t = np.arange(n) / SR
    f = np.interp(t, [p[0] for p in f_pts], [p[1] for p in f_pts])
    f = f * (1 + 0.012 * smooth_random(n, 7, r, -1, 1))
    rattle = 1 + rough * np.sin(2 * np.pi * 27 * t + 3 * smooth_random(n, 9, r)) * smooth_random(n, 3, r, 0.5, 1.0)
    x = additive(f, harm, lambda k: 1 / k ** 1.05, r, detune_cents=detune) * rattle
    return bp(x, lo, hi)


def _roar_stone(seed, dur=2.3):
    r = rng(seed)
    n = samples(dur)
    shape = [(0, 0), (0.12, 0.7), (0.35, 1.0), (1.4, 0.85), (dur, 0)]
    x = _throat(n, r, [(0, 52), (0.3, 70), (1.2, 66), (dur, 48)], rough=0.45) * env_points(n, shape) * 0.6
    x += _grind(n, r, 90, 1200, 21) * env_points(n, [(0, 0), (0.1, 0.9), (0.9, 0.6), (dur, 0)]) * 0.35
    x += lp(shaped_noise(n, r, -6), 150) * env_points(n, shape) * 0.5          # the chest of rock
    mix_at(x, _magenta(1.2, r, 610, 0.62) * env_points(samples(1.2), [(0, 0), (0.15, 1), (1.2, 0)]) * 0.22, 0.25)
    mix_at(x, rubble(1.6, r, 22, 0.35, 0.3, 300, 2200) * 0.35, 0.15)           # bits shaken off him
    mix_at(x, _boom(r, 1.2, 70, 30, 0.35) * 0.7, 0.02)
    return _soft(_finish(x, r, 0.24, 1.6), 5200)


def boss_roar_stone():
    """A golem's roar (Guardian, Last Sentinel, Foreman): a deep, rattling throat of rock rising and falling, grinding
    stone, a sub boom at its start and the corruption's magenta voice at its peak."""
    return _roar_stone(61000)


def boss_roar_beast():
    """A creature's bellow (forest doe, crystal serpent, drowned one): a voiced cry with an 'aah-ooh' formant glide, a
    breath of air through it, a low swell under it and the magenta voice at its peak."""
    r = rng(61100)
    dur = 2.2
    n = samples(dur)
    shape = [(0, 0), (0.15, 0.8), (0.4, 1.0), (1.3, 0.7), (dur, 0)]
    voice = _throat(n, r, [(0, 110), (0.35, 150), (1.0, 138), (dur, 92)], rough=0.3, harm=24, lo=90, hi=3200, detune=14)
    t = np.arange(n) / SR
    k = np.clip(t / dur, 0, 1)
    # the vowel glides from an open 'ah' to a dark 'oh' (two formant sets crossfaded)
    ah = formant(voice, [(750, 140, 0), (1200, 160, -3), (2600, 240, -10)])
    oh = formant(voice, [(450, 120, 0), (800, 140, -4), (2400, 240, -14)])
    x = (ah * (1 - k) + oh * k) * env_points(n, shape) * 0.7
    breath = bp(white(n, r), 600, 4000) * env_points(n, [(0, 0), (0.2, 1), (1.2, 0.5), (dur, 0)]) * 0.12
    swell = lp(shaped_noise(n, r, -6), 200) * env_points(n, shape) * 0.45
    x += breath + swell
    mix_at(x, _magenta(1.1, r, 700, 0.6) * env_points(samples(1.1), [(0, 0), (0.15, 1), (1.1, 0)]) * 0.2, 0.3)
    mix_at(x, _boom(r, 1.0, 80, 34, 0.3) * 0.5, 0.02)
    return _soft(_finish(x, r, 0.22, 1.5), 5600)


def boss_roar_shadow():
    """The Sombra's roar: the stone roar turned into its echo (lower, a detuned shadow copy, the reversed swell first
    and the magenta voice falling after)."""
    r = rng(61200)
    src = _roar_stone(61201, 2.0)
    out = _echo(src, r, down=0.84, pre=0.28, magenta=(520, 0.5), mag_g=0.26)
    return _soft(_finish(out, r, 0.2, 1.7), 4800)


def boss_death_boom():
    """Under the music cut on the killing blow: a huge, low boom with a long sub tail and a dull crack (the silence
    after it is the point)."""
    r = rng(61300)
    dur = 3.4
    n = samples(dur)
    x = _boom(r, dur, 64, 26, 1.1, drop_tau=0.08) * 1.1
    x += _thump(n, r, 140, 42, 0.12, 900, 1.0) * 0.8
    x += lp(shaped_noise(n, r, -6), 90) * env_points(n, [(0, 0), (0.02, 1), (0.6, 0.5), (dur, 0)]) * 0.55
    mix_at(x, _crack(r, 0.18, 200, 4000) * 0.4, 0.0)
    return _soft(_finish(x, r, 0.3, 2.4, thresh=-60), 3200)


def boss_burst():
    """The body bursts: a crystal shatter with a bright inharmonic spray, stone chunks and a clean ring falling into D
    major (the corruption letting go)."""
    r = rng(61400)
    dur = 2.0
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _crack(r, 0.14, 400, 9000) * 0.9, 0.0)
    x += _glass(dur, r, 70, 0.12, 0.2, 2000, 9500) * 0.7
    x += rubble(dur, r, 26, 0.18, 0.2, 250, 2200) * 0.55
    x += _whoosh(dur, r, [(0, 400), (0.2, 1500), (dur, 600)], [(0, 3000), (0.2, 9000), (dur, 4000)], [(0, 0), (0.05, 1), (0.8, 0.2), (dur, 0)]) * 0.3
    for i, m in enumerate((74, 78, 81, 86)):
        mix_at(x, _litho(mf(m), 1.4, r, decay=0.9, strike=0.05) * 0.1, 0.12 + 0.07 * i)
    return _soft(_finish(x, r, 0.22, 1.5), 7000)


def barrier_slam():
    """The arena's stone bars slam up out of the floor: a fast rising grind, a heavy stone slam with a crystal clink,
    dust and pebbles after."""
    r = rng(61500)
    dur = 1.4
    n = samples(dur)
    x = _grind(n, r, 120, 1500, 30) * env_points(n, [(0, 0), (0.05, 0.9), (0.24, 1), (0.3, 0), (dur, 0)]) * 0.45
    hit = _thump(samples(0.9), r, 160, 50, 0.07, 1400, 1.1) + _boom(r, 0.9, 90, 36, 0.25) * 0.8
    mix_at(x, hit, 0.26)
    mix_at(x, modal(samples(0.5), [(mf(86) * 1.03, 0.6, 0.06), (mf(91) * 0.98, 0.4, 0.05), (2900, 0.25, 0.03)], r,
                    strike_noise=0.3, strike_lp=9000) * 0.25, 0.27)
    mix_at(x, rubble(1.0, r, 16, 0.15, 0.25, 300, 2400) * 0.4, 0.3)
    return _soft(_finish(x, r, 0.2, 1.2), 6000)


def barrier_open():
    """The bars sink back into the rock: a long falling grind, the crystals ringing out softly, a low settle."""
    r = rng(61600)
    dur = 1.8
    n = samples(dur)
    t = np.arange(n) / SR
    grind = sweep_bp(shaped_noise(n, r, -3), [(0, 500), (1.2, 120), (dur, 90)], [(0, 2400), (1.2, 900), (dur, 600)])
    grind *= (0.75 + 0.25 * smooth_random(n, 22, r)) * env_points(n, [(0, 0), (0.1, 1), (1.0, 0.8), (1.4, 0), (dur, 0)]) * 0.55
    groan = additive(80 - 18 * np.clip(t / 1.4, 0, 1), 10, lambda k: 1 / k ** 1.3, r) * env_points(n, [(0, 0), (0.2, 1), (1.4, 0), (dur, 0)]) * 0.12
    x = grind + bp(groan, 60, 800) + rubble(dur, r, 10, 0.4, 0.3, 400, 2000) * 0.25
    for i, m in enumerate((81, 86)):
        mix_at(x, _litho(mf(m), 1.0, r, decay=0.8, strike=0.04) * 0.07, 0.1 + 0.25 * i)
    mix_at(x, _thump(samples(0.4), r, 100, 50, 0.05, 500, 0.6) * 0.45, 1.35)
    return _soft(_finish(x, r, 0.2, 1.3), 5500)
