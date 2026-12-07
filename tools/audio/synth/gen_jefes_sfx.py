"""Own sounds for the last three bosses and two enemies (docs/enemigos.md). Until now El Ultimo Centinela, El Ahogado
and La Sombra del nucleo borrowed glyph_wake, boss_shockwave, tell_escarabajo, tell_brote, tell_polilla, ram,
land_heavy, boss_slam, boss_rain_warning, deep_reject, resist, punch_swing, jump, stomp_*, charge_loop, seed_spit and
crystal_fall; the Ahogado even asked for a 'splash' that never existed (silence). The anguila and the draco reused
the root bat's and the moth's sounds.

Same palette as gen_criaturas.py: stone is low, round and warm; water is dark and wet; the runes are a pure, warm hum
(the centinela family); corruption is the magenta layer (detuned, inharmonic, falling). La Sombra is the golem's own
corrupted echo, so its sounds are the golem's recipes (gen_sfx.py, gen_new.py) played lower, with a detuned shadow
copy, a reversed swell before them and the magenta voice after them. Every recipe ends in _soft (gentle low-pass,
35 Hz high-pass). All synthesised by code, fixed seeds, no samples, no generative AI.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_exp, env_points, smooth_random,
                 mix_at, bell, HANDBELL, crackle, modal, additive, phase_from_freq)
from gen_sfx import mf, _thump, _boom, _crack, _magenta, _litho, _finish, _whoosh, rubble
from gen_criaturas import _soft, _gloop, _grind, _sizzle, _flaps, _squeak
import gen_sfx as S
import gen_new as N


def _mono(x):
    return x.mean(axis=1) if x.ndim == 2 else x


def _rune_hum(n, r, f_pts, grow, harm=8, bright=0.06):
    """The rune lens hum (tell_centinela's family): warm additive tone following f_pts, a soft high shimmer."""
    t = np.arange(n) / SR
    f = np.interp(t, [p[0] for p in f_pts], [p[1] for p in f_pts])
    x = additive(f, harm, lambda k: 1 / k ** 1.3, r, detune_cents=4) * grow * 0.35
    x += (np.sin(phase_from_freq(f * 8)) + 0.6 * np.sin(phase_from_freq(f * 12.02))) * grow ** 2 * bright
    return x


def _bubbles(dur, r, count, lo=(180, 300), hi=(350, 700), center=0.5, spread=0.3, g=(0.1, 0.3)):
    n = samples(dur)
    x = np.zeros(n)
    for _ in range(count):
        at = float(np.clip(r.normal(center * dur, spread * dur), 0, dur - 0.12))
        mix_at(x, _gloop(r, r.uniform(*lo), r.uniform(*hi), r.uniform(0.04, 0.1)) * r.uniform(*g), at)
    return x


def _slosh(n, r, lo_pts, hi_pts, shape):
    """Water moved by a body: band noise sweeping along lo/hi points, shaped."""
    return sweep_bp(shaped_noise(n, r, -4), lo_pts, hi_pts) * env_points(n, shape)


# ================================================================== El Ultimo Centinela (R9): rune robot
def ultimo_shield():
    """A punch on the rune shield: a dull stone knock with a short warm rune ring (D3 + A3) that flares and dies."""
    r = rng(40000)
    n = samples(0.6)
    x = _thump(n, r, 180, 90, 0.04, 1200, 0.7) * 0.7
    ring = modal(samples(0.5), [(mf(50), 1.0, 0.12), (mf(57), 0.6, 0.09), (mf(62) * 1.01, 0.25, 0.05)], r,
                 strike_noise=0.3, strike_lp=3000)
    mix_at(x, ring * 0.5, 0.005)
    return _soft(_finish(x, r, 0.12), 4500)


def _beam_tell(seed, base, top, hi_shimmer):
    """The charge-up (R9 beam tell, 0.55-0.65 s in game): the hum climbs to its peak right at the shot, with an
    inhaling hiss rising under it (the motes drawn in) that cuts off at the peak."""
    r = rng(seed)
    dur = 0.68
    n = samples(dur)
    grow = env_points(n, [(0, 0.1), (0.55, 1), (0.6, 1), (dur, 0)])
    x = _rune_hum(n, r, [(0, base), (0.56, top), (dur, top)], grow, bright=hi_shimmer)
    x += _grind(n, r, 150, 900, 30) * env_points(n, [(0, 0), (0.1, 0.4), (0.35, 0.1), (dur, 0)]) * 0.25
    x += sweep_bp(shaped_noise(n, r, -2), [(0, 900), (0.56, 3200), (dur, 3200)], [(0, 2000), (0.56, 7000), (dur, 7000)]) \
        * env_points(n, [(0, 0), (0.5, 0.5), (0.57, 0.6), (0.6, 0), (dur, 0)]) * 0.3
    return _soft(_finish(x, r, 0.08), 5500)


def tell_ultimo_beam_low():
    """The lens charging a low beam (along the floor): the hum climbs a fifth from D2, darker, the head grinding down."""
    return _beam_tell(40100, mf(38), mf(45), 0.04)


def tell_ultimo_beam_high():
    """The lens charging a high beam (over a jump): the same hum an octave up and brighter, so the two read apart."""
    return _beam_tell(40200, mf(50), mf(57), 0.09)


def ultimo_beam():
    """The rune beam fires: a warm buzzing tone (A2 with odd harmonics, a 30 Hz grain) that sweeps out and fades, and a
    low push of air under it."""
    r = rng(40300)
    dur = 1.3
    n = samples(dur)
    t = np.arange(n) / SR
    f = mf(45) * (1 + 0.03 * np.exp(-t / 0.1))
    tone = additive(f, 12, lambda k: (1 / k) if k % 2 else 0.3 / k, r, detune_cents=6)
    grain = 0.8 + 0.2 * np.sin(2 * np.pi * 30 * t)
    shape = env_points(n, [(0, 0), (0.015, 1), (0.6, 0.6), (dur, 0)])
    x = tone * grain * shape * 0.4
    x += _whoosh(dur, r, [(0, 120), (0.2, 300), (dur, 120)], [(0, 900), (0.2, 2500), (dur, 600)],
                 [(0, 0), (0.05, 1), (0.5, 0.3), (dur, 0)]) * 0.35
    mix_at(x, _boom(r, 0.6, 70, 40, 0.15) * 0.4, 0.0)
    return _soft(_finish(x, r, 0.2, 1.3), 5500)


def tell_ultimo_bash():
    """He sets his shield for a bash: a heavy stone scrape of the shield on the floor and the runes humming low."""
    r = rng(40400)
    dur = 0.9
    n = samples(dur)
    x = _grind(n, r, 120, 1200, 14) * env_points(n, [(0, 0), (0.08, 1), (0.6, 0.6), (dur, 0)]) * 0.55
    x += _rune_hum(n, r, [(0, mf(33)), (dur, mf(36))], env_points(n, [(0, 0), (0.5, 1), (dur, 0)]), harm=6, bright=0.02)
    mix_at(x, _thump(samples(0.4), r, 120, 60, 0.06, 900, 0.8) * 0.5, 0.02)
    return _soft(_finish(x, r, 0.14), 5000)


def ultimo_bash():
    """The shield bash: a short heavy rush and a broad stone slab hitting the air, with a dull rune thud."""
    r = rng(40500)
    dur = 1.0
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 100), (0.12, 250), (dur, 100)], [(0, 700), (0.12, 1800), (dur, 400)],
                [(0, 0), (0.1, 1), (0.35, 0.1), (dur, 0)]) * 0.6
    mix_at(x, _thump(samples(0.6), r, 110, 45, 0.09, 800, 1.0) * 0.8, 0.12)
    mix_at(x, _boom(r, 0.6, 65, 35, 0.14) * 0.5, 0.12)
    mix_at(x, rubble(0.6, r, 8, 0.2, 0.2, 250, 1400) * 0.25, 0.14)
    return _soft(_finish(x, r, 0.14), 5000)


def tell_ultimo_leap():
    """He crouches to leap: a servo whine rising an octave (A1 to A2) through the legs and stone creaking."""
    r = rng(40600)
    dur = 1.0
    n = samples(dur)
    t = np.arange(n) / SR
    f = mf(45) * 2 ** np.clip(t / 0.85, 0, 1)
    servo = additive(f, 10, lambda k: 1 / k ** 1.1, r, detune_cents=8) * env_points(n, [(0, 0), (0.1, 0.6), (0.85, 1), (dur, 0)]) * 0.25
    x = servo + _grind(n, r, 200, 1500, 22) * env_points(n, [(0, 0), (0.2, 0.7), (0.7, 0.4), (dur, 0)]) * 0.35
    return _soft(_finish(x, r, 0.14), 5500)


def ultimo_land():
    """The leap lands: a huge stone body on the floor (boom 60 to 26 Hz), the shield clanking dully, gravel."""
    r = rng(40700)
    dur = 1.9
    n = samples(dur)
    x = _boom(r, dur, 60, 26, 0.45) * 0.95
    x += _thump(n, r, 130, 50, 0.08, 1000, 1.1) * 0.8
    knock = modal(samples(0.6), [(240.0, 1.0, 0.08), (410.0, 0.5, 0.05), (690.0, 0.3, 0.03)], r, strike_noise=0.5, strike_lp=2500)
    mix_at(x, knock * 0.3, 0.03)
    x += rubble(dur, r, 16, 0.2, 0.2, 200, 1500) * 0.35
    return _soft(_finish(x, r, 0.22, 1.5), 5000)


def ultimo_awaken():
    """Phase 2: every rune in him lights at once: a deep hum swelling through a minor chord (A1 A2 C3 E3) that climbs
    a fourth, a stone groan, a turquoise shimmer on top."""
    r = rng(40800)
    dur = 2.4
    n = samples(dur)
    t = np.arange(n) / SR
    grow = env_points(n, [(0, 0), (1.6, 1), (1.9, 1), (dur, 0)])
    bend = 2 ** ((5 / 12) * np.clip((t - 0.6) / 1.0, 0, 1))
    x = np.zeros(n)
    for m, g in ((33, 0.5), (45, 0.4), (48, 0.3), (52, 0.3)):
        x += additive(mf(m) * bend, 7, lambda k: 1 / k ** 1.4, r, detune_cents=5) * g
    x *= grow * 0.35
    x += (np.sin(phase_from_freq(mf(81) * bend)) + 0.5 * np.sin(phase_from_freq(mf(88) * bend * 1.002))) * grow ** 3 * 0.05
    x += _grind(n, r, 90, 700, 9) * env_points(n, [(0, 0), (0.3, 0.6), (1.5, 0.3), (dur, 0)]) * 0.3
    return _soft(_finish(x, r, 0.25, 1.6), 5500)


def ultimo_pillars_rise():
    """The rune pillars rise out of the floor: a long stone grind and rumble, rubble falling off them, a hum settling."""
    r = rng(40900)
    dur = 2.2
    n = samples(dur)
    t = np.arange(n) / SR
    x = _grind(n, r, 80, 900, 11) * env_points(n, [(0, 0), (0.2, 1), (1.5, 0.8), (dur, 0)]) * 0.5
    x += lp(shaped_noise(n, r, -6), 150) * (1 + 0.4 * np.sin(2 * np.pi * 7 * t)) * env_points(n, [(0, 0), (0.3, 1), (dur, 0)]) * 0.5
    x += rubble(dur, r, 20, 0.55, 0.3, 250, 1800) * 0.3
    x += _rune_hum(n, r, [(0, mf(40)), (dur, mf(40))], env_points(n, [(0, 0), (1.4, 0), (1.8, 1), (dur, 0)]), harm=5, bright=0.03)
    return _soft(_finish(x, r, 0.2, 1.4), 5000)


def ultimo_pillar_warn():
    """One pillar's warning: its runes brighten with a short rising hum (E3 to A3), small and clear."""
    r = rng(41000)
    dur = 0.7
    n = samples(dur)
    x = _rune_hum(n, r, [(0, mf(52)), (0.55, mf(57)), (dur, mf(57))], env_points(n, [(0, 0), (0.5, 1), (dur, 0)]), harm=6, bright=0.07)
    return _soft(_finish(x, r, 0.14), 6000)


def ultimo_pillar_pulse():
    """A pillar pulses: a low rune thump and a short buzzing burst rising off it."""
    r = rng(41100)
    dur = 0.9
    n = samples(dur)
    t = np.arange(n) / SR
    x = _boom(r, dur, 90, 40, 0.18) * 0.7
    f = mf(45) * (1 + 0.5 * np.clip(t / 0.3, 0, 1))
    x += additive(f, 9, lambda k: (1 / k) if k % 2 else 0.3 / k, r, detune_cents=6) * env_points(n, [(0, 0), (0.01, 1), (0.3, 0.2), (dur, 0)]) * 0.3
    x += bp(white(n, r), 200, 1500) * env_exp(n, 0.05) * 0.2
    return _soft(_finish(x, r, 0.16), 5000)


def ultimo_defeat():
    """Defeat: the rune power drains, a long hum falling an octave and stuttering out, a stone groan and a deep settle."""
    r = rng(41200)
    dur = 3.4
    n = samples(dur)
    t = np.arange(n) / SR
    f = mf(45) * 2 ** (-np.clip(t / 2.6, 0, 1))
    stutter = 0.6 + 0.4 * np.sign(np.sin(2 * np.pi * (4 + 10 * np.clip(t / 2.6, 0, 1)) * t))
    hum = additive(f, 8, lambda k: 1 / k ** 1.3, r, detune_cents=6) * stutter * env_points(n, [(0, 0), (0.02, 1), (2.6, 0.3), (dur, 0)]) * 0.35
    x = hum + _thump(n, r, 120, 50, 0.1, 900, 1.0) * 0.7
    x += _grind(n, r, 90, 600, 6) * env_points(n, [(0, 0), (0.4, 0.5), (2.0, 0.3), (dur, 0)]) * 0.3
    mix_at(x, _boom(r, 1.2, 55, 28, 0.35) * 0.6, 2.4)
    return _soft(_finish(x, r, 0.22, 1.6), 5000)


def ultimo_rune_out():
    """One rune going out in the defeat: a soft falling blip of the hum (A3 to E3) and a tiny tick of cooling stone."""
    r = rng(41300)
    dur = 0.6
    n = samples(dur)
    x = _rune_hum(n, r, [(0, mf(57)), (0.4, mf(52)), (dur, mf(52))], env_points(n, [(0, 0), (0.01, 1), (dur, 0)]), harm=5, bright=0.05)
    mix_at(x, _crack(r, 0.06, 600, 3000) * 0.15, 0.2)
    return _soft(_finish(x, r, 0.16), 5500)


def ultimo_kneel():
    """He kneels and turns to a statue: a heavy stone knee on the floor, a settling crunch and silence."""
    r = rng(41400)
    dur = 1.6
    n = samples(dur)
    x = _boom(r, dur, 70, 30, 0.3) * 0.8 + _thump(n, r, 140, 55, 0.07, 900, 1.0) * 0.7
    x += rubble(dur, r, 10, 0.25, 0.2, 200, 1200) * 0.3
    x += _grind(n, r, 100, 700, 5) * env_points(n, [(0, 0), (0.1, 0.4), (0.8, 0.1), (dur, 0)]) * 0.25
    return _soft(_finish(x, r, 0.2, 1.4), 4800)


def ultimo_pillar_crack():
    """R9 phase 2: his shield strikes a pillar: a dull stone slab knock, then a dry crack running up the column
    (three splits climbing in pitch) and a short groan of stone under strain."""
    r = rng(41500)
    dur = 0.9
    n = samples(dur)
    x = _thump(n, r, 140, 60, 0.07, 900, 1.0) * 0.8
    knock = modal(samples(0.5), [(210.0, 1.0, 0.07), (380.0, 0.5, 0.04), (620.0, 0.3, 0.03)], r, strike_noise=0.6, strike_lp=2400)
    mix_at(x, knock * 0.35, 0.0)
    for i, (at, lo, hi) in enumerate(((0.05, 500, 4000), (0.14, 700, 5500), (0.24, 900, 7000))):
        mix_at(x, _crack(r, 0.1, lo, hi) * (0.5 - 0.1 * i), at)
    x += _grind(n, r, 90, 700, 30) * env_points(n, [(0, 0), (0.06, 0.7), (0.4, 0.3), (dur, 0)]) * 0.35
    x += rubble(dur, r, 6, 0.35, 0.25, 300, 1800) * 0.2
    return _soft(_finish(x, r, 0.16), 5500)


def ultimo_pillar_crumble():
    """A pillar breaks apart: a deep settling boom, heavy drums of stone tumbling and a long trickle of gravel."""
    r = rng(41600)
    dur = 1.5
    n = samples(dur)
    x = _boom(r, dur, 75, 32, 0.3) * 0.7
    for at in (0.0, 0.18, 0.31, 0.5):
        mix_at(x, _thump(samples(0.5), r, 120 + 30 * r.uniform(), 50, 0.08, 900, 1.0) * r.uniform(0.4, 0.7), at)
    x += rubble(dur, r, 26, 0.35, 0.3, 200, 2000) * 0.45
    x += _grind(n, r, 80, 600, 9) * env_points(n, [(0, 0), (0.05, 0.6), (0.5, 0.2), (dur, 0)]) * 0.25
    return _soft(_finish(x, r, 0.2, 1.4), 5000)


def ultimo_stun():
    """The golem lands on his head: a hollow stone clonk of the helm, the rune hum stuttering and dipping a fifth (his
    sight swims) and a short ringing."""
    r = rng(41700)
    dur = 1.4
    n = samples(dur)
    t = np.arange(n) / SR
    clonk = modal(samples(0.9), [(180.0, 1.0, 0.12), (300.0, 0.6, 0.09), (470.0, 0.4, 0.06), (760.0, 0.2, 0.04)], r,
                  strike_noise=0.7, strike_lp=3000)
    x = np.zeros(n)
    mix_at(x, clonk * 0.6, 0.0)
    x += _thump(n, r, 160, 60, 0.06, 1000, 1.0) * 0.6
    f = mf(45) * 2 ** (-(7 / 12) * np.clip((t - 0.1) / 0.5, 0, 1))
    stutter = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 9 * t))
    x += additive(f, 7, lambda k: 1 / k ** 1.3, r, detune_cents=10) * stutter * env_points(n, [(0, 0), (0.08, 1), (1.0, 0.3), (dur, 0)]) * 0.25
    ring = np.sin(phase_from_freq(np.full(n, 1320.0))) * env_exp(n, 0.35) * 0.05
    x += ring
    return _soft(_finish(x, r, 0.18, 1.4), 5500)


# ================================================================== El Ahogado (M3): a frog-tentacle of dead water
def _croak(n, r, f0, f1, rate=28.0):
    """A low, wet frog croak: a pulse train (rate Hz) through two throat formants, pitch from f0 to f1."""
    t = np.arange(n) / SR
    f = f0 + (f1 - f0) * np.clip(t / (n / SR), 0, 1)
    src = additive(f, 24, lambda k: 1 / k ** 0.9, r)
    gate = (0.5 + 0.5 * np.sin(2 * np.pi * rate * t)) ** 3
    x = bp(src * gate, 120, 900) + 0.5 * bp(src * gate, 900, 1800)
    return x


def tell_ahogado_rise():
    """It rises from the pit: bubbles boiling up faster and closer, a low swell of water pushed from below."""
    r = rng(42000)
    dur = 1.2
    n = samples(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    at, k = 0.0, 0
    while at < dur - 0.12:
        mix_at(x, _gloop(r, r.uniform(120, 220), r.uniform(260, 520), r.uniform(0.05, 0.12)) * (0.15 + 0.35 * at / dur), at)
        at += max(0.03, 0.16 - 0.01 * k)
        k += 1
    x += lp(shaped_noise(n, r, -6), 220) * (1 + 0.3 * np.sin(2 * np.pi * 5 * t)) * env_points(n, [(0, 0), (1.0, 1), (dur, 0)]) * 0.35
    return _soft(_finish(x, r, 0.18), 5000)


def ahogado_sink():
    """It sinks back: a heavy wet gulp, water closing over it and a few large bubbles."""
    r = rng(42100)
    dur = 1.3
    n = samples(dur)
    x = _slosh(n, r, [(0, 250), (0.3, 150), (dur, 100)], [(0, 2000), (0.3, 900), (dur, 400)], [(0, 0), (0.04, 1), (0.5, 0.3), (dur, 0)]) * 0.5
    mix_at(x, _gloop(r, 60, 140, 0.3) * 0.6, 0.15)
    x += _bubbles(dur, r, 8, (90, 160), (200, 380), 0.55, 0.2, (0.15, 0.35))
    return _soft(_finish(x, r, 0.2, 1.3), 5000)


def ahogado_emerge():
    """It bursts out of the pit: a deep plunge reversed (water thrown up), a wet boom, a croaking roar and the rain of
    water falling back."""
    r = rng(42200)
    dur = 2.1
    n = samples(dur)
    x = _boom(r, dur, 70, 30, 0.4) * 0.8
    x += _slosh(n, r, [(0, 200), (0.2, 300), (dur, 150)], [(0, 1200), (0.2, 3500), (dur, 600)], [(0, 0), (0.03, 1), (0.4, 0.3), (dur, 0)]) * 0.55
    m = samples(0.9)
    mix_at(x, _croak(m, r, 70, 55) * env_points(m, [(0, 0), (0.1, 1), (0.6, 0.6), (0.9, 0)]) * 0.35, 0.15)
    x += _bubbles(dur, r, 24, (400, 700), (800, 1400), 0.45, 0.2, (0.05, 0.14))
    return _soft(_finish(x, r, 0.2, 1.4), 5500)


def tell_ahogado_sweep():
    """The tentacle coils for a sweep: a wet slithering creak tightening and dripping."""
    r = rng(42300)
    dur = 0.95
    n = samples(dur)
    t = np.arange(n) / SR
    rub = bp(shaped_noise(n, r, -3), 250, 1600) * (0.5 + 0.5 * np.sin(2 * np.pi * (6 + 14 * t / dur) * t) ** 2)
    x = rub * env_points(n, [(0, 0), (0.6, 1), (dur, 0)]) * 0.45
    x += _bubbles(dur, r, 6, (300, 500), (600, 900), 0.5, 0.3, (0.05, 0.12))
    mix_at(x, _squeak(r, 420, 0.12, 0.7) * 0.2, 0.55)
    return _soft(_finish(x, r, 0.15), 5000)


def ahogado_sweep():
    """The tentacle row sweeps the floor: a long wet whoosh, water dragged and slapping along it."""
    r = rng(42400)
    dur = 1.5
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 120), (0.3, 300), (dur, 120)], [(0, 700), (0.3, 1800), (dur, 500)], [(0, 0), (0.25, 1), (dur, 0)]) * 0.55
    x += _slosh(n, r, [(0, 300), (dur, 200)], [(0, 2500), (dur, 1200)], [(0, 0), (0.2, 0.6), (1.0, 0.5), (dur, 0)]) * 0.35
    for i in range(5):
        mix_at(x, _thump(samples(0.25), r, 180, 90, 0.03, 1500, 0.9) * 0.3, 0.15 + i * 0.2)
    return _soft(_finish(x, r, 0.18, 1.2), 5500)


def tell_ahogado_spit():
    """Its throat swells to spit: a gurgling croak rising, the sac filling with water."""
    r = rng(42500)
    dur = 1.0
    n = samples(dur)
    x = _croak(n, r, 85, 120, 18) * env_points(n, [(0, 0), (0.7, 1), (dur, 0)]) * 0.5
    x += _bubbles(dur, r, 10, (200, 350), (400, 700), 0.6, 0.25, (0.05, 0.15))
    return _soft(_finish(x, r, 0.14), 5000)


def ahogado_spit():
    """It spits globs of drowned water: a thick wet throat pop and globs whirring away."""
    r = rng(42600)
    dur = 0.9
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _gloop(r, 80, 260, 0.14) * 0.8, 0.0)
    mix_at(x, _thump(samples(0.2), r, 200, 100, 0.03, 1500, 0.8) * 0.4, 0.0)
    x += _whoosh(dur, r, [(0, 300), (0.2, 600), (dur, 300)], [(0, 1500), (0.2, 3000), (dur, 1200)], [(0, 0), (0.08, 1), (dur, 0)]) * 0.3
    return _soft(_finish(x, r, 0.15), 5500)


def ahogado_glob():
    """A glob lands and leaves a puddle: a heavy wet splat and a small spray."""
    r = rng(42700)
    dur = 0.7
    n = samples(dur)
    x = _thump(n, r, 150, 70, 0.05, 1500, 1.0) * 0.5
    x += _slosh(n, r, [(0, 400), (dur, 200)], [(0, 3500), (dur, 1000)], [(0, 0), (0.01, 1), (0.2, 0.2), (dur, 0)]) * 0.45
    x += _bubbles(dur, r, 7, (500, 800), (900, 1500), 0.25, 0.2, (0.04, 0.1))
    return _soft(_finish(x, r, 0.12), 5500)


def ahogado_phase():
    """Phase 2: a long low croaking roar from under the water, the magenta voice sliding down under it."""
    r = rng(42800)
    dur = 2.2
    n = samples(dur)
    x = _croak(n, r, 60, 48, 22) * env_points(n, [(0, 0), (0.3, 1), (1.6, 0.8), (dur, 0)]) * 0.55
    x += lp(shaped_noise(n, r, -6), 180) * env_points(n, [(0, 0), (0.4, 1), (dur, 0)]) * 0.35
    m = samples(1.6)
    mix_at(x, _magenta(1.6, r, 440, 0.7) * env_points(m, [(0, 0), (0.3, 1), (1.6, 0)]) * 0.25, 0.3)
    x += _bubbles(dur, r, 14, (100, 200), (250, 500), 0.5, 0.3, (0.08, 0.2))
    return _soft(_finish(x, r, 0.22, 1.5), 5000)


def ahogado_defeat():
    """Defeat: a wet heavy hit, a long croak deflating and falling, the water boiling and closing over it."""
    r = rng(42900)
    dur = 3.4
    n = samples(dur)
    x = _thump(n, r, 130, 50, 0.1, 1000, 1.0) * 0.7
    mix_at(x, _boom(r, 1.0, 60, 30, 0.3) * 0.6, 0.0)
    m = samples(1.8)
    mix_at(x, _croak(m, r, 75, 35, 20) * env_points(m, [(0, 0), (0.1, 1), (1.8, 0)]) * 0.45, 0.2)
    x += _bubbles(dur, r, 30, (90, 200), (220, 500), 0.6, 0.25, (0.08, 0.22))
    x += _slosh(n, r, [(0, 200), (dur, 100)], [(0, 1200), (dur, 400)], [(0, 0), (1.2, 0), (1.6, 0.5), (dur, 0)]) * 0.4
    return _soft(_finish(x, r, 0.22, 1.6), 5000)


def ahogado_hop():
    """A hop (frog moveset, M3): a short wet spring off the floor, a throat blip and a splash under the feet."""
    r = rng(43000)
    dur = 0.45
    n = samples(dur)
    x = _thump(n, r, 160, 80, 0.035, 1800, 0.8) * 0.45
    x += _slosh(n, r, [(0, 350), (dur, 250)], [(0, 3000), (dur, 1200)], [(0, 0), (0.01, 1), (0.15, 0.2), (dur, 0)]) * 0.35
    m = samples(0.14)
    mix_at(x, _croak(m, r, 110, 150, 30) * env_points(m, [(0, 0), (0.03, 1), (0.14, 0)]) * 0.3, 0.0)
    return _soft(_finish(x, r, 0.12), 5500)


def ahogado_land():
    """She lands from a hop or a leap: a heavy wet slap on the stone and water thrown out to the sides."""
    r = rng(43100)
    dur = 0.6
    n = samples(dur)
    x = _thump(n, r, 120, 55, 0.06, 1500, 1.0) * 0.6
    x += _slosh(n, r, [(0, 300), (dur, 150)], [(0, 3500), (dur, 900)], [(0, 0), (0.008, 1), (0.25, 0.25), (dur, 0)]) * 0.5
    return _soft(_finish(x, r, 0.14, 1.0), 5500)


def tell_ahogado_stomp():
    """She crouches for the stomp: a short croak swelling upward and the throat filling with air."""
    r = rng(43200)
    dur = 0.55
    n = samples(dur)
    x = _croak(n, r, 70, 120, 24) * env_points(n, [(0, 0), (0.4, 1), (dur, 0)]) * 0.5
    x += _bubbles(dur, r, 5, (200, 320), (380, 600), 0.6, 0.2, (0.04, 0.1))
    return _soft(_finish(x, r, 0.12), 5000)


def ahogado_stomp():
    """The stomp lands: a deep wet boom, her feet slamming the stone and a wave of water thrown along the floor."""
    r = rng(43300)
    dur = 1.4
    n = samples(dur)
    x = _boom(r, dur, 75, 32, 0.32) * 0.85
    x += _thump(n, r, 140, 50, 0.09, 1200, 1.0) * 0.5
    x += _slosh(n, r, [(0, 250), (0.3, 180), (dur, 120)], [(0, 3800), (0.3, 1600), (dur, 500)], [(0, 0), (0.01, 1), (0.5, 0.35), (dur, 0)]) * 0.5
    return _soft(_finish(x, r, 0.2, 1.3), 5500)


def ahogado_slip():
    """She lands on her own puddle and slips: a wet squeak of skin on stone, a skid, a flat slap on her back and a
    winded croak."""
    r = rng(43400)
    dur = 1.1
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _squeak(r, 520, 0.16, 0.6) * 0.35, 0.0)
    x += _slosh(n, r, [(0, 500), (0.25, 300), (dur, 200)], [(0, 4000), (0.25, 2000), (dur, 800)], [(0, 0), (0.02, 0.8), (0.22, 0.6), (0.3, 0), (dur, 0)]) * 0.4
    mix_at(x, _thump(samples(0.4), r, 130, 60, 0.07, 1500, 1.0) * 0.6, 0.26)
    m = samples(0.6)
    mix_at(x, _croak(m, r, 95, 60, 20) * env_points(m, [(0, 0), (0.05, 1), (0.6, 0)]) * 0.35, 0.36)
    return _soft(_finish(x, r, 0.14), 5500)


# ================================================================== La Sombra del nucleo (N2): the golem, corrupted
def _resample(x, ratio):
    """Play x at ratio of its speed (0.8 = lower and longer)."""
    idx = np.arange(0, len(x) - 1, ratio)
    return np.interp(idx, np.arange(len(x)), x)


def _echo(src, r, down=0.82, shadow_cents=-45, pre=0.25, magenta=(520, 0.6), mag_g=0.18, rev_g=0.35):
    """The golem's sound turned into the Sombra's: lower, a detuned shadow copy a little late, a reversed swell of
    itself just before (the echo arriving first) and the magenta voice falling after."""
    x = _mono(src)
    a = _resample(x, down)
    b = _resample(x, down * 2 ** (shadow_cents / 1200))
    p = samples(pre)
    out = np.zeros(p + max(len(a), len(b)) + samples(0.03) + samples(1.0))
    mix_at(out, a, pre)
    mix_at(out, b * 0.6, pre + 0.03)
    rev = a[:samples(pre * 1.5)][::-1] * np.linspace(0, 1, min(len(a), samples(pre * 1.5))) ** 2
    mix_at(out, rev * rev_g, max(0.0, pre - len(rev) / SR))
    if mag_g > 0:
        m = samples(0.9)
        mix_at(out, _magenta(0.9, r, magenta[0], magenta[1]) * env_points(m, [(0, 0), (0.05, 1), (0.9, 0)]) * mag_g, pre + 0.05)
    return out


def _sombra(src, seed, fc=5000, **kw):
    r = rng(seed)
    return _soft(_finish(_echo(src, r, **kw), r, 0.18, 1.3), fc)


def tell_sombra_punch():
    """It draws its fist back: the golem's punch wind-up (a low creak) echoed, with the magenta voice."""
    r = rng(43000)
    dur = 0.7
    n = samples(dur)
    src = _grind(n, r, 120, 1200, 16) * env_points(n, [(0, 0), (0.4, 1), (dur, 0)]) * 0.5
    src += _magenta(dur, r, 620, 1.15) * env_points(n, [(0, 0), (0.5, 1), (dur, 0)]) * 0.25
    return _sombra(src, 43001, pre=0.15, mag_g=0.0)


def sombra_punch():
    """The Sombra's punch: the golem's punch_swing, corrupted."""
    return _sombra(S.punch_swing(), 43100)


def tell_sombra_stomp():
    """The stomp wind-up: the golem's stomp_windup, corrupted."""
    return _sombra(N.stomp_windup(), 43200, magenta=(700, 1.2))


def sombra_jump():
    """It jumps for the stomp: the golem's jump, corrupted."""
    return _sombra(S.jump(), 43300, mag_g=0.1)


def sombra_stomp():
    """The stomp lands: the golem's stomp_land and a low corrupted boom (replaces stomp_land + boss_slam)."""
    r = rng(43400)
    src = _mono(N.stomp_land())
    big = np.zeros(len(src) + samples(1.5))
    mix_at(big, src, 0.0)
    mix_at(big, _boom(r, 1.5, 55, 25, 0.45) * 0.5, 0.0)
    return _sombra(big, 43401, pre=0.12)


def tell_sombra_charge():
    """It lowers its head to charge: a long stone scrape and the magenta voice rising (an inverted fall)."""
    r = rng(43500)
    dur = 0.9
    n = samples(dur)
    src = _grind(n, r, 100, 1000, 10) * env_points(n, [(0, 0), (0.1, 0.8), (0.7, 0.6), (dur, 0)]) * 0.5
    src += _magenta(dur, r, 360, 1.5) * env_points(n, [(0, 0), (0.7, 1), (dur, 0)]) * 0.3
    return _sombra(src, 43501, pre=0.1, mag_g=0.0)


def sombra_charge():
    """The charge: the golem's ram, corrupted."""
    return _sombra(S.ram(), 43600)


def sombra_crash():
    """The charge ends in the wall: the golem's land_heavy, corrupted, with rubble."""
    r = rng(43700)
    src = _mono(S.land_heavy())
    rb = rubble(len(src) / SR, r, 14, 0.2, 0.2, 200, 1500)
    k = min(len(rb), len(src))
    src[:k] += rb[:k] * 0.3
    return _sombra(src, 43701, pre=0.1)


def tell_sombra_throw():
    """It gathers a dark orb (the golem's lanzar turned): a hum swelling with a minor second beating, the magenta voice
    circling."""
    r = rng(43800)
    dur = 1.1
    n = samples(dur)
    t = np.arange(n) / SR
    grow = env_points(n, [(0, 0), (0.9, 1), (dur, 0)])
    src = (additive(np.full(n, mf(50)), 6, lambda k: 1 / k ** 1.4, r) + additive(np.full(n, mf(51)), 6, lambda k: 1 / k ** 1.4, r)) * grow * 0.25
    src += _magenta(dur, r, 500, 1.3) * (0.5 + 0.5 * np.sin(2 * np.pi * 5 * t)) * grow * 0.25
    return _sombra(src, 43801, pre=0.1, mag_g=0.0)


def sombra_throw():
    """The orbs leave its hands: a thick throw (the brote's seed_spit, corrupted) and a hum flying off."""
    return _sombra(N.seed_spit(), 43900, down=0.7)


def sombra_orb():
    """An orb bursts on the floor: a dull dark pop and a shatter of magenta glass, small."""
    r = rng(44000)
    dur = 0.8
    n = samples(dur)
    x = _thump(n, r, 160, 70, 0.05, 1200, 0.9) * 0.6
    mix_at(x, _crack(r, 0.1, 500, 4500) * 0.3, 0.0)
    m = samples(0.6)
    mix_at(x, _magenta(0.6, r, 900, 0.6) * env_points(m, [(0, 0), (0.02, 1), (0.6, 0)]) * 0.35, 0.01)
    return _soft(_finish(x, r, 0.14), 5000)


def tell_sombra_floor():
    """It corrupts the floor: a deep groan from under the stone and a rising hiss of crystals about to break out."""
    r = rng(44100)
    dur = 1.6
    n = samples(dur)
    t = np.arange(n) / SR
    x = lp(shaped_noise(n, r, -6), 160) * (1 + 0.5 * np.sin(2 * np.pi * 6 * t)) * env_points(n, [(0, 0), (1.2, 1), (dur, 0)]) * 0.5
    x += _grind(n, r, 80, 600, 7) * env_points(n, [(0, 0), (0.4, 0.6), (dur, 0.2)]) * 0.3
    hiss = bp(white(n, r), 1200, 4000) * (0.6 + 0.4 * smooth_random(n, 20, r))
    x += hiss * env_points(n, [(0, 0), (1.3, 1), (dur, 0)]) ** 2 * 0.12
    m = samples(1.2)
    mix_at(x, _magenta(1.2, r, 300, 1.6) * env_points(m, [(0, 0), (1.0, 1), (1.2, 0)]) * 0.25, 0.3)
    return _soft(_finish(x, r, 0.18, 1.3), 5000)


def sombra_floor():
    """The floor sections are marked: a heavy corrupted thud through the floor (replaces boss_slam)."""
    r = rng(44200)
    dur = 1.6
    n = samples(dur)
    x = _boom(r, dur, 60, 28, 0.4) * 0.8 + _thump(n, r, 120, 50, 0.08, 900, 1.0) * 0.6
    m = samples(1.0)
    mix_at(x, _magenta(1.0, r, 420, 0.6) * env_points(m, [(0, 0), (0.03, 1), (1.0, 0)]) * 0.3, 0.02)
    return _soft(_finish(x, r, 0.2, 1.4), 5000)


def sombra_spikes():
    """A floor section bursts into crystal spikes: a sharp stone crack, dark crystal tines and a hiss sinking."""
    r = rng(44300)
    dur = 0.9
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _crack(r, 0.12, 400, 4500) * 0.5, 0.0)
    mix_at(x, _thump(samples(0.3), r, 200, 90, 0.04, 1500, 0.8) * 0.4, 0.0)
    for i, m in enumerate((74, 75, 81)):
        mix_at(x, _litho(mf(m), 0.6, r, decay=0.4, strike=0.06) * 0.15, 0.01 + 0.025 * i)
    x += _sizzle(dur, r, 1000, 3500, 0.25, 400) * 0.25
    return _soft(_finish(x, r, 0.14), 5000)


def tell_sombra_copia():
    """La copia (jefes-mecanicas.md, N2): it reads the golem's move. The golem's own warm stone chime played backwards and
    sucked in (the echo arriving first), then the same chime lower and detuned with the magenta voice rising under it:
    the golem's light swallowed by the corruption. Short: the move's own wind-up follows at once."""
    r = rng(44450)
    dur = 0.55
    n = samples(dur)
    chime = np.zeros(n)
    for i, m in enumerate((67, 71, 74)):
        mix_at(chime, _litho(mf(m), 0.5, r, decay=0.35, strike=0.04) * 0.2, 0.01 * i)
    x = np.zeros(samples(0.9))
    rev = chime[::-1] * np.linspace(0, 1, len(chime)) ** 2
    mix_at(x, rev * 0.8, 0.0)
    low = _resample(chime, 0.8)
    mix_at(x, low[:samples(0.5)] * 0.7, 0.3)
    m = samples(0.55)
    t = np.arange(m) / SR
    mix_at(x, _magenta(0.55, r, 380, 1.3) * env_points(m, [(0, 0), (0.15, 1), (0.55, 0)]) * 0.3, 0.3)
    x += lp(shaped_noise(len(x), r, -6), 220) * env_points(len(x), [(0, 0), (0.3, 1), (0.9, 0)]) * 0.25
    return _soft(_finish(x, r, 0.16, 1.2), 5000)


def sombra_phase():
    """It changes phase: the golem's resist echoed, a crystal growth crackle and the magenta voice swelling and falling
    (replaces resist + crystal_fall)."""
    r = rng(44400)
    src = _mono(S.resist())
    big = np.zeros(len(src) + samples(1.4))
    mix_at(big, src, 0.0)
    mix_at(big, crackle(1.2, r, 120, 600, 3500, 0.002) * env_points(samples(1.2), [(0, 0), (0.3, 1), (1.2, 0)]) * 0.4, 0.05)
    return _sombra(big, 44401, pre=0.3, mag_g=0.3, magenta=(560, 0.5))


def sombra_defeat():
    """Defeat: the golem's death, corrupted, and at its end the corruption lets go: a clean D-major lithophone
    rising out of it (the Sombra undoes into light). Replaces resist."""
    r = rng(44500)
    src = _mono(S.death())
    out = _echo(src, r, down=0.9, pre=0.3, mag_g=0.3, magenta=(480, 0.45))
    out = out[:samples(4.2)] * env_points(samples(4.2), [(0, 1), (3.6, 1), (4.2, 0)])  # its tail gives way to the light
    tail = np.zeros(len(out) + samples(1.2))
    mix_at(tail, out, 0.0)
    for i, m in enumerate((62, 66, 69, 74)):
        mix_at(tail, _litho(mf(m + 12), 1.8, r, decay=1.0, strike=0.06) * 0.12, 3.0 + 0.22 * i)
    return _soft(_finish(tail, r, 0.2, 1.6), 5500)


def sombra_shatter():
    """At 0.3 s into the defeat its crystals burst off: a dark shatter falling to a clean ring (replaces crystal_fall)."""
    r = rng(44600)
    dur = 1.3
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _crack(r, 0.15, 400, 5000) * 0.5, 0.0)
    x += rubble(dur, r, 16, 0.2, 0.2, 800, 3000) * 0.3
    m = samples(0.8)
    mix_at(x, _magenta(0.8, r, 800, 0.5) * env_points(m, [(0, 0), (0.02, 1), (0.8, 0)]) * 0.25, 0.0)
    mix_at(x, _litho(mf(86), 1.0, r, decay=0.8, strike=0.05) * 0.12, 0.35)
    return _soft(_finish(x, r, 0.18, 1.3), 5500)


# ================================================================== Anguila de las pozas and Draco de cornisa
def tell_anguila():
    """Two eyes light up in the burrow: a soft wet chitter of the jaw, a couple of bubbles and a small violet tone
    rising."""
    r = rng(45000)
    dur = 0.8
    n = samples(dur)
    x = np.zeros(n)
    for i in range(6):
        mix_at(x, modal(samples(0.04), [(r.uniform(1400, 2000), 1.0, 0.006), (r.uniform(2600, 3200), 0.4, 0.004)], r,
                        strike_noise=0.4, strike_lp=4500) * (0.3 + 0.08 * i), 0.1 + i * 0.07)
    x += _bubbles(dur, r, 4, (250, 400), (500, 800), 0.3, 0.2, (0.08, 0.16))
    t = np.arange(n) / SR
    f = mf(66) * 2 ** ((5 / 12) * np.clip(t / 0.6, 0, 1))
    x += (np.sin(phase_from_freq(f)) + 0.4 * np.sin(phase_from_freq(f * 1.06))) * env_points(n, [(0, 0), (0.55, 1), (dur, 0)]) * 0.1
    return _soft(_finish(x, r, 0.14), 5500)


def anguila_dart():
    """The eel darts out of its burrow: a fast wet rush through water and a snap of the jaws at full reach."""
    r = rng(45100)
    dur = 0.8
    n = samples(dur)
    x = _slosh(n, r, [(0, 300), (0.12, 600), (dur, 250)], [(0, 1500), (0.12, 3500), (dur, 900)], [(0, 0), (0.08, 1), (0.35, 0.2), (dur, 0)]) * 0.6
    snap = modal(samples(0.08), [(1100.0, 1.0, 0.01), (2300.0, 0.5, 0.006)], r, strike_noise=0.6, strike_lp=5000)
    mix_at(x, snap * 0.45, 0.16)
    mix_at(x, _thump(samples(0.2), r, 260, 120, 0.02, 1500, 0.6) * 0.3, 0.16)
    return _soft(_finish(x, r, 0.12), 6000)


def tell_draco():
    """The drake tips nose-down over the golem: one big leathery wing beat, a throaty rattle rising and a stone creak."""
    r = rng(45200)
    dur = 1.0
    n = samples(dur)
    x = _flaps(n, r, [(0, 3.0), (dur, 3.0)], 150, 1600, 6) * env_points(n, [(0, 0), (0.1, 1), (0.35, 0.2), (dur, 0)]) * 0.55
    t = np.arange(n) / SR
    f = 90 + 40 * np.clip((t - 0.3) / 0.6, 0, 1)
    rattle = additive(f, 18, lambda k: 1 / k ** 0.9, r) * (0.5 + 0.5 * np.sin(2 * np.pi * 34 * t)) ** 2
    x += bp(rattle, 200, 1800) * env_points(n, [(0, 0), (0.35, 0), (0.85, 1), (dur, 0)]) * 0.35
    x += _grind(n, r, 300, 1500, 20) * env_points(n, [(0, 0), (0.4, 0.3), (dur, 0)]) * 0.15
    return _soft(_finish(x, r, 0.15), 5500)


def draco_stoop():
    """The drake stoops straight down: wings folded, a whistling dive falling in pitch and a growing wind roar."""
    r = rng(45300)
    dur = 1.1
    n = samples(dur)
    t = np.arange(n) / SR
    x = _whoosh(dur, r, [(0, 400), (0.7, 250), (dur, 150)], [(0, 2500), (0.7, 1500), (dur, 600)], [(0, 0), (0.6, 1), (dur, 0)]) * 0.6
    f = 1400 * 2 ** (-1.2 * np.clip(t / 0.9, 0, 1))
    whistle = np.sin(phase_from_freq(f)) * (0.6 + 0.4 * smooth_random(n, 12, r))
    x += whistle * env_points(n, [(0, 0), (0.5, 1), (0.9, 0.6), (dur, 0)]) * 0.08
    x += lp(shaped_noise(n, r, -6), 300) * env_points(n, [(0, 0), (0.8, 1), (dur, 0)]) * 0.35
    return _soft(_finish(x, r, 0.14), 5500)


ALL = [n for n in dir() if (n.startswith(("ultimo_", "tell_", "ahogado_", "sombra_", "anguila_", "draco_")))
       and callable(globals()[n])]


# ================================================================== jefes-pasada (roadmap 0m, 0n, 0l; 2026-12-07)
def armor_clang():
    """A blow glancing off armour (any boss's deflect): a bright, inharmonic metallic clang with a short ring, no thud
    under it, so it reads as a miss, not a hit."""
    r = rng(43000)
    n = samples(0.55)
    ring = modal(n, [(1180, 1.0, 0.16), (1730, 0.7, 0.11), (2610, 0.55, 0.07), (3390, 0.3, 0.05), (4420, 0.18, 0.03)], r,
                 strike_noise=0.45, strike_lp=9000)
    x = ring * 0.8 + hp(white(n, r), 3000, 2) * env_exp(n, 0.012) * 0.25
    return _soft(_finish(x, r, 0.1, 0.8), 9000)


def crystal_head_hit():
    """A punch that lands on the serpent's head: a dry, short stone-on-crystal thud with a few chips ringing off it."""
    r = rng(43100)
    n = samples(0.45)
    x = _thump(n, r, 150, 70, 0.05, 900, 0.8)
    chips = modal(n, [(mf(88), 0.35, 0.05), (mf(93) * 1.01, 0.25, 0.035), (mf(97), 0.15, 0.025)], r, strike_noise=0.2, strike_lp=8000)
    mix_at(x, chips, 0.01)
    return _soft(_finish(x, r, 0.08, 0.7), 8000)


def serpiente_head_cue():
    """"Hit me now": at the top of her leap the head flashes; a short rising three-step crystal chime (the turquoise
    steps), high and clear over the fight."""
    r = rng(43200)
    n = samples(0.42)
    x = np.zeros(n)
    for i, m in enumerate((84, 88, 91)):
        mix_at(x, modal(samples(0.3), [(mf(m), 1.0, 0.09), (mf(m) * 2.01, 0.3, 0.04)], r, strike_noise=0.15, strike_lp=9000) * (0.7 + 0.15 * i), 0.055 * i)
    return _soft(_finish(x, r, 0.12, 0.9), 9000)


def ultimo_pillar_warn_floor():
    """A pillar's runes waking on the floor before the pulse (R9): a grinding crack under a rising two-step rune hum, then
    a hard tick at the top, clearly a warning (louder and longer-lived than the old hum)."""
    r = rng(43300)
    dur = 0.75
    n = samples(dur)
    x = _grind(n, r, 120, 700, 24) * env_points(n, [(0, 0), (0.08, 0.7), (0.55, 0.9), (dur, 0)]) * 0.45
    hum = np.sin(phase_from_freq(np.where(np.arange(n) / SR < 0.35, mf(52), mf(59)))) * env_points(n, [(0, 0), (0.1, 0.6), (0.6, 1), (dur, 0)])
    x += hum * 0.5
    mix_at(x, modal(samples(0.2), [(mf(71), 1.0, 0.05), (mf(78), 0.5, 0.03)], r, strike_noise=0.3), 0.6, 0.6)
    return _soft(_finish(x, r, 0.12), 6500)


def charge_ready():
    """Purify charged enough for the big node (0l): a dry, bright stone tick with a short fifth over it."""
    r = rng(43400)
    n = samples(0.4)
    x = _thump(n, r, 260, 160, 0.025, 2500, 0.5) * 0.6
    mix_at(x, modal(samples(0.35), [(mf(81), 1.0, 0.08), (mf(88), 0.5, 0.06)], r, strike_noise=0.2), 0.005, 0.7)
    return _soft(_finish(x, r, 0.08, 0.6), 8000)


def charge_deep():
    """Deep charge (CARGA, full): the same tick an octave and a fifth lower, with a low swell that blooms under it."""
    r = rng(43500)
    n = samples(0.7)
    x = _thump(n, r, 120, 60, 0.06, 900, 0.6) * 0.8
    mix_at(x, modal(samples(0.6), [(mf(62), 1.0, 0.22), (mf(69), 0.5, 0.15), (mf(50), 0.6, 0.3)], r, strike_noise=0.15), 0.01, 0.7)
    return _soft(_finish(x, r, 0.15, 1.0), 5000)


def tell_sombra_lava():
    """N2's lava columns (roadmap 0ai): the vault above the core starts to give. A low, rising magma rumble with a
    sizzle that thickens, three falling magenta ticks (the Shadow's voice) and a dry crack at the end, when the columns
    drop. ~1.3 s, the length of the warning."""
    r = rng(43600)
    dur = 1.35
    n = samples(dur)
    t = np.arange(n) / SR
    x = _grind(n, r, 60, 380, 14) * env_points(n, [(0, 0), (0.2, 0.4), (1.1, 1.0), (dur, 0)]) * 0.5
    f = mf(38) * (1 + 0.35 * np.clip(t / 1.2, 0, 1))
    x += additive(f, 7, lambda k: 1 / k, r, detune_cents=9) * env_points(n, [(0, 0), (0.3, 0.5), (1.15, 1), (dur, 0)]) * 0.3
    sz = _sizzle(dur, r, tau=2.0)[:n]
    x[:len(sz)] += sz * env_points(len(sz), [(0, 0), (0.4, 0.2), (1.2, 0.7), (dur, 0)]) * 0.25
    for i, m in enumerate((79, 75, 71)):
        mix_at(x, modal(samples(0.18), [(mf(m), 1.0, 0.05), (mf(m) * 1.47, 0.4, 0.03)], r, strike_noise=0.2) * 0.35, 0.25 + 0.3 * i)
    mix_at(x, _crack(r, 0.25) * 0.6, 1.12)
    return _soft(_finish(x, r, 0.14), 6000)
