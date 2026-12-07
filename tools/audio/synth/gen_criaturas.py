"""Own sounds for the newest creatures (docs/enemigos.md): the root bat, the escoria, the centinela, the Serpiente de
cristal and El Capataz. Until now they borrowed tell_escarabajo, tell_brote, ram, land_heavy and crystal_fall.

Same palette as gen_sfx.py and gen_new.py: stone is low, round and warm; slag and embers are wet, dark and crackling
(never a bright fizz); crystal is a soft lithophone-like chime, not a glass shriek. Every recipe ends in a gentle
low-pass (_soft) so nothing reaches harsh highs. All synthesised by code, fixed seeds, no samples, no generative AI.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_exp, env_ad, env_points,
                 smooth_random, mix_at, bell, HANDBELL, crackle, modal, additive, phase_from_freq)
from gen_sfx import mf, _thump, _boom, _crack, _grit, _magenta, _litho, _finish, _whoosh, rubble


def _soft(x, fc=7000):
    """The palette's ceiling and floor: a gentle low-pass so no recipe ends in harsh highs, and a high-pass at 35 Hz so
    the rumbles keep their weight without wasting headroom on infrasound."""
    return hp(lp(x, fc, 2), 35, 2)


def _flaps(n, r, rate_pts, lo=300, hi=2500, sharp=4):
    """Leathery wing beats: low band noise gated by a flap rate that follows rate_pts [(t, Hz)]."""
    t = np.arange(n) / SR
    rate = np.interp(t, [p[0] for p in rate_pts], [p[1] for p in rate_pts])
    gate = (0.5 + 0.5 * np.sin(phase_from_freq(rate))) ** sharp
    body = bp(shaped_noise(n, r, -3), lo, hi) * gate
    thump = lp(white(n, r), 260) * gate * 0.6  # the membrane pushing air: a soft low puff on each beat
    return body + thump


def _squeak(r, f0, dur=0.07, drop=0.82):
    """A small, rounded squeak: a sine chirp falling a little, second harmonic soft, no buzz."""
    n = samples(dur)
    t = np.arange(n) / SR
    f = f0 * (1 - (1 - drop) * t / dur)
    x = np.sin(phase_from_freq(f)) + 0.25 * np.sin(2 * phase_from_freq(f))
    return x * env_points(n, [(0, 0), (0.012, 1), (dur, 0)])


def _sizzle(dur, r, lo=1200, hi=5000, tau=0.25, density=900):
    """Hot slag meeting air: a hiss with fine crackle, band-limited and decaying (warm, not a white fizz)."""
    n = samples(dur)
    hiss = bp(white(n, r), lo, hi) * (0.6 + 0.4 * smooth_random(n, 25, r))
    x = hiss * env_exp(n, tau) * 0.5
    x += crackle(dur, r, rate_hz=density, lo=lo, hi=hi, tau=0.0008) * env_exp(n, tau * 1.3) * 0.6
    return x


def _gloop(r, f0=90, f1=210, dur=0.18):
    """A thick wet blob: a sine whose pitch rises fast (a bubble), with a soft body."""
    n = samples(dur)
    t = np.arange(n) / SR
    f = f0 + (f1 - f0) * (1 - np.exp(-t / 0.04))
    return np.sin(phase_from_freq(f)) * env_points(n, [(0, 0), (0.006, 1), (dur, 0)]) ** 1.5


def _grind(n, r, lo=120, hi=1400, teeth=18.0):
    """Stone on stone in a pivot: low grinding noise with a ratchet of small catches."""
    t = np.arange(n) / SR
    catches = 0.55 + 0.45 * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * teeth * t + 3 * smooth_random(n, 4, r))))
    return bp(shaped_noise(n, r, -4), lo, hi) * catches * (0.7 + 0.3 * smooth_random(n, 30, r))


# ------------------------------------------------------------------ root bat (murcielago)
def tell_murcielago():
    """The bat wakes and lets go of its root: three slow leathery wing beats that quicken, and two small squeaks."""
    r = rng(23000)
    dur = 0.65
    n = samples(dur)
    x = _flaps(n, r, [(0, 9), (0.3, 13), (dur, 18)]) * env_points(n, [(0, 0), (0.05, 0.8), (0.45, 1), (dur, 0)]) * 0.8
    mix_at(x, _squeak(r, 1650) * 0.22, 0.16)
    mix_at(x, _squeak(r, 1850, 0.06) * 0.18, 0.34)
    return _soft(_finish(x, r, 0.1), 6500)


def murcielago_swoop():
    """The swoop: a soft, low whoosh that rises and falls past the golem, a few wing beats at the start."""
    r = rng(23100)
    dur = 1.0
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 200), (0.45, 450), (dur, 180)], [(0, 900), (0.45, 2400), (dur, 700)],
                [(0, 0), (0.45, 1), (dur, 0)]) * 0.9
    x += _flaps(n, r, [(0, 14), (dur, 10)]) * env_points(n, [(0, 0.7), (0.3, 0.3), (0.6, 0), (dur, 0)]) * 0.45
    return _soft(_finish(x, r, 0.08), 6000)


# ------------------------------------------------------------------ escoria (forge slag)
def tell_escoria():
    """The slag swells and heats up: a hiss and crackle that grow, a low molten bubbling under them."""
    r = rng(23200)
    dur = 0.75
    n = samples(dur)
    t = np.arange(n) / SR
    grow = env_points(n, [(0, 0), (0.55, 1), (0.68, 1), (dur, 0)])
    hiss = bp(white(n, r), 900, 4200) * (0.5 + 0.5 * smooth_random(n, 20, r)) * grow * 0.35
    crk = crackle(dur, r, rate_hz=120, lo=500, hi=3500, tau=0.0015) * grow * 0.3
    bubble = np.zeros(n)
    for at in (0.05, 0.19, 0.31, 0.42, 0.5, 0.58):
        mix_at(bubble, _gloop(r, r.uniform(70, 95), r.uniform(150, 220), 0.12), at, r.uniform(0.5, 0.9))
    rumble = lp(shaped_noise(n, r, -6), 160) * (1 + 0.4 * np.sin(2 * np.pi * 7 * t)) * grow * 0.3
    return _soft(_finish(hiss + crk + bubble * 0.5 + rumble, r, 0.1), 6000)


def escoria_hop():
    """The slag leaves the floor: a wet, sticky pull-off (a low gloop and a tearing smack) and a short air push."""
    r = rng(23300)
    dur = 0.55
    n = samples(dur)
    x = np.zeros(n)
    mix_at(x, _gloop(r, 70, 180, 0.22) * 0.9, 0.0)
    smack = bp(white(samples(0.06), r), 300, 2200) * env_exp(samples(0.06), 0.012)
    mix_at(x, smack * 0.6, 0.01)
    x += _whoosh(dur, r, [(0, 150), (0.2, 350), (dur, 150)], [(0, 700), (0.2, 1600), (dur, 600)],
                 [(0, 0), (0.15, 1), (dur, 0)]) * 0.35
    return _soft(_finish(x, r, 0.08), 6000)


def escoria_land():
    """The slag lands: a heavy wet splat (low thump and a spread of drops) and a sizzle as it meets the floor."""
    r = rng(23400)
    dur = 1.1
    n = samples(dur)
    x = _thump(n, r, 120, 55, 0.07, 700, 0.9) * 0.8
    splat = bp(white(samples(0.12), r), 250, 2500) * env_exp(samples(0.12), 0.03)
    mix_at(x, splat * 0.7, 0.0)
    for _ in range(7):  # gobs of slag landing around
        mix_at(x, _gloop(r, r.uniform(110, 150), r.uniform(200, 300), 0.08) * r.uniform(0.15, 0.35), r.uniform(0.04, 0.22))
    mix_at(x, _sizzle(0.9, r, 1000, 4500, 0.28), 0.03, 0.45)
    return _soft(_finish(x, r, 0.12), 6000)


def escoria_embers():
    """The ember patch burning: a soft, sparse crackle and tick of cooling slag with a faint low glow hum, fading."""
    r = rng(23500)
    dur = 1.6
    n = samples(dur)
    t = np.arange(n) / SR
    fade = env_points(n, [(0, 0), (0.08, 1), (0.9, 0.7), (dur, 0)])
    x = crackle(dur, r, rate_hz=45, lo=400, hi=3000, tau=0.002) * fade * 0.8
    for _ in range(10):  # little ticks of cooling stone
        c = modal(samples(0.05), [(r.uniform(700, 1500), 1.0, 0.008), (r.uniform(1800, 2600), 0.4, 0.005)], r,
                  strike_noise=0.4, strike_lp=4000)
        mix_at(x, c, r.uniform(0.05, dur - 0.1), r.uniform(0.08, 0.2))
    x += bp(white(n, r), 800, 3000) * fade * 0.05
    x += np.sin(2 * np.pi * 62 * t) * fade * 0.12
    return _soft(_finish(x, r, 0.1), 5000)


# ------------------------------------------------------------------ centinela (ruins stone guardian)
def centinela_turn():
    """The guardian turns round: a slow stone pivot grinding with small catches, a low servo-like hum bending up."""
    r = rng(23600)
    dur = 0.75
    n = samples(dur)
    t = np.arange(n) / SR
    shape = env_points(n, [(0, 0), (0.08, 1), (0.6, 0.9), (dur, 0)])
    x = _grind(n, r, 120, 1300, 16) * shape * 0.8
    f = 70 + 25 * t / dur
    hum = additive(f, 6, lambda k: 1 / k ** 1.5, r) * shape * 0.25
    x += hum
    mix_at(x, _thump(samples(0.2), r, 90, 50, 0.04, 500, 0.4) * 0.35, dur - 0.18)  # it settles facing the other way
    return _soft(_finish(x, r, 0.12), 5000)


def tell_centinela():
    """The rune lens charges before the kick: a warm hum rising a fifth (D2 to A2) with a soft turquoise shimmer, over
    a stone creak as the leg draws back."""
    r = rng(23700)
    dur = 0.65
    n = samples(dur)
    t = np.arange(n) / SR
    f = mf(38) * 2 ** ((7 / 12) * np.clip(t / 0.55, 0, 1))
    grow = env_points(n, [(0, 0), (0.5, 1), (0.6, 1), (dur, 0)])
    hum = additive(f, 8, lambda k: 1 / k ** 1.3, r, detune_cents=4) * grow * 0.35
    shimmer = (np.sin(phase_from_freq(f * 8)) + 0.6 * np.sin(phase_from_freq(f * 12.02))) * grow ** 2 * 0.06
    creak = _grind(n, r, 150, 1100, 24) * env_points(n, [(0, 0), (0.1, 0.6), (0.4, 0.2), (dur, 0)]) * 0.35
    return _soft(_finish(hum + shimmer + creak, r, 0.14), 5500)


def centinela_kick():
    """The stone kick: a short heavy swing and a dull, deep stone thud."""
    r = rng(23800)
    dur = 0.8
    n = samples(dur)
    x = np.zeros(n)
    x += _whoosh(0.8, r, [(0, 120), (0.12, 300), (0.8, 120)], [(0, 600), (0.12, 1400), (0.8, 500)],
                 [(0, 0), (0.1, 1), (0.25, 0), (0.8, 0)]) * 0.5
    mix_at(x, _thump(samples(0.5), r, 140, 55, 0.07, 900, 1.0) * 0.9, 0.1)
    mix_at(x, _boom(r, 0.5, 70, 38, 0.12) * 0.5, 0.1)
    mix_at(x, rubble(0.6, r, 6, 0.2, 0.2, 250, 1500) * 0.25, 0.12)
    return _soft(_finish(x, r, 0.12), 5000)


def centinela_tink():
    """A punch bounces off the stone front: a dull, short stone 'tink' (a damped knock with one muted ring), no clang."""
    r = rng(23900)
    dur = 0.45
    n = samples(dur)
    x = _thump(n, r, 220, 120, 0.025, 1500, 0.6) * 0.6
    ring = modal(samples(0.35), [(860.0, 1.0, 0.05), (1310.0, 0.45, 0.03), (2150.0, 0.2, 0.015)], r,
                 strike_noise=0.5, strike_lp=3500)
    mix_at(x, ring * 0.55, 0.0)
    return _soft(_finish(x, r, 0.12), 4500)


# ------------------------------------------------------------------ Serpiente de cristal (lake boss)
def tell_serpiente():
    """The serpent coils for an attack: its crystal plates rattle against each other, quickening, over a low water
    swell (the same tell for dive, sweep and spit; the attack itself tells them apart)."""
    r = rng(24000)
    dur = 0.9
    n = samples(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    k, at = 0, 0.0
    while at < dur - 0.12:  # plate ticks, every one a little sooner than the last
        c = modal(samples(0.1), [(r.uniform(900, 1300), 1.0, 0.02), (r.uniform(1900, 2600), 0.5, 0.012)], r,
                  strike_noise=0.3, strike_lp=4000)
        mix_at(x, c, at, 0.3 + 0.4 * at / dur)
        at += max(0.035, 0.12 - 0.012 * k)
        k += 1
    swell = lp(shaped_noise(n, r, -6), 260) * (1 + 0.3 * np.sin(2 * np.pi * 3 * t)) * env_points(n, [(0, 0), (0.7, 1), (dur, 0)])
    x += swell * 0.25
    return _soft(_finish(x, r, 0.15), 5500)


def tell_serpiente_cross():
    """Crossing tell (roadmap 0ac): she has left the screen and a flash runs across it at the golem's height. A thin
    glassy streak that runs from one side to the other (a band of air rising and passing), studded with quick crystal
    ticks that come closer together as the light runs, then a held, trembling lithophone note until she comes."""
    r = rng(24015)
    dur = 1.3
    n = samples(dur)
    t = np.arange(n) / SR
    x = _whoosh(dur, r, [(0, 900), (0.55, 2200), (dur, 1700)], [(0, 1800), (0.55, 4200), (dur, 3200)],
                [(0, 0), (0.12, 0.7), (0.55, 1), (0.7, 0.45), (dur, 0.6)]) * 0.45
    at, k = 0.02, 0
    while at < 0.6:  # the running light: ticks ever closer and brighter
        c = modal(samples(0.06), [(r.uniform(1700, 2100) + 900 * at, 1.0, 0.012), (r.uniform(3100, 3500), 0.35, 0.008)], r,
                  strike_noise=0.25, strike_lp=5000)
        mix_at(x, c, at, 0.18 + 0.35 * at / 0.6)
        at += max(0.03, 0.09 - 0.008 * k)
        k += 1
    held = _litho(mf(86), 0.75, r, decay=0.8, strike=0.1)  # the held glint, trembling
    m = len(held)
    held = held * (1 + 0.35 * np.sin(2 * np.pi * 13 * np.arange(m) / SR))
    mix_at(x, held * 0.35, 0.55)
    return _soft(_finish(x, r, 0.12), 5000)


def tell_serpiente_sweep():
    """Sweep tell (roadmap 0t): the tail coils out of the water and its crystal plates rattle, quickening (the old shared
    tell's rattle, alone and drier), over a drip of water running off the tail."""
    r = rng(24020)
    dur = 1.1
    n = samples(dur)
    x = np.zeros(n)
    k, at = 0, 0.0
    while at < dur - 0.1:
        c = modal(samples(0.08), [(r.uniform(1100, 1500), 1.0, 0.015), (r.uniform(2300, 2900), 0.45, 0.01)], r,
                  strike_noise=0.35, strike_lp=4500)
        mix_at(x, c, at, 0.3 + 0.5 * at / dur)
        at += max(0.03, 0.1 - 0.01 * k)
        k += 1
    for _ in range(7):  # water running off the rising tail
        mix_at(x, _gloop(r, r.uniform(600, 900), r.uniform(1100, 1500), 0.04) * 0.12, r.uniform(0.05, 0.5))
    return _soft(_finish(x, r, 0.12), 6000)


def tell_serpiente_spit():
    """Spit tell (roadmap 0t): the throat swells: a rising glassy hum (two crystal partials sliding up a fourth) over
    a deep wet intake of breath, ending in a held, bright note just before the spit."""
    r = rng(24030)
    dur = 1.2
    n = samples(dur)
    t = np.arange(n) / SR
    f = mf(62) * (1 + (2 ** (5 / 12) - 1) * np.clip(t / (dur * 0.8), 0, 1) ** 1.5)
    hum = (np.sin(phase_from_freq(f)) * 0.6 + np.sin(phase_from_freq(f * 2.01)) * 0.3 + np.sin(phase_from_freq(f * 3.03)) * 0.12)
    hum *= env_points(n, [(0, 0), (0.6, 0.6), (1.05, 1), (dur, 0.2)])
    breath = bp(white(n, r), 250, 1200) * env_points(n, [(0, 0), (0.5, 1), (1.0, 0.3), (dur, 0)])
    x = hum * 0.5 + breath * 0.25
    mix_at(x, _gloop(r, 120, 260, 0.12) * 0.35, 0.05)
    mix_at(x, _litho(mf(86), 0.3, r, decay=0.25, strike=0.04), 1.02, 0.2)
    return _soft(_finish(x, r, 0.12), 6000)


def tell_serpiente_lunge():
    """Lunge tell (roadmap 0t): a wake pushed through the water toward the golem: a low rushing swell that grows and
    nears (rising band), with the slap of the bow wave."""
    r = rng(24040)
    dur = 1.2
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 120), (0.9, 260), (dur, 200)], [(0, 500), (0.9, 1400), (dur, 900)],
                [(0, 0), (0.95, 1), (dur, 0.2)]) * 0.8
    for i in range(6):  # the bow wave slapping, ever closer
        mix_at(x, _gloop(r, 200 + 30 * i, 420 + 50 * i, 0.06) * (0.15 + 0.05 * i), 0.15 + 0.17 * i)
    return _soft(_finish(x, r, 0.14), 4500)


def serpiente_dive():
    """The serpent breaks the water (dive in or out): a deep plunge, a spray of drops, and a rumble under the lake."""
    r = rng(24100)
    dur = 1.5
    n = samples(dur)
    t = np.arange(n) / SR
    x = _boom(r, dur, 75, 35, 0.35) * 0.7
    plunge = sweep_bp(white(n, r), [(0, 300), (0.3, 200), (dur, 150)], [(0, 3500), (0.3, 1500), (dur, 600)])
    x += plunge * env_points(n, [(0, 0), (0.02, 1), (0.25, 0.3), (dur, 0)]) ** 1.5 * 0.5
    for _ in range(16):  # drops falling back
        at = abs(r.normal(0.35, 0.18))
        mix_at(x, _gloop(r, r.uniform(500, 800), r.uniform(900, 1400), 0.05) * r.uniform(0.05, 0.15), min(at, dur - 0.1))
    rumble = lp(shaped_noise(n, r, -6), 140) * (1 + 0.5 * np.sin(2 * np.pi * 9 * t)) * env_points(n, [(0, 0), (0.1, 1), (dur, 0)])
    x += rumble * 0.55
    return _soft(_finish(x, r, 0.18, 1.4), 6000)


def serpiente_sweep():
    """The crystal sweep: a wide low whoosh with the crystal plates singing a falling D-minor chime along it, a magenta
    detuned shadow underneath (it is still corrupted)."""
    r = rng(24200)
    dur = 1.1
    n = samples(dur)
    x = _whoosh(dur, r, [(0, 150), (0.25, 400), (dur, 150)], [(0, 800), (0.25, 2200), (dur, 600)],
                [(0, 0), (0.22, 1), (dur, 0)]) * 0.7
    for i, m in enumerate((81, 77, 74, 69)):  # A5 F5 D5 A4: the chime falls as the body passes
        mix_at(x, _litho(mf(m), 0.8, r, decay=0.6, strike=0.05), 0.05 + 0.07 * i, 0.22)
        mix_at(x, bell(mf(m), 0.8, r, model=HANDBELL, decay_scale=0.6, strike=0.04), 0.05 + 0.07 * i, 0.06)
    mix_at(x, _magenta(0.6, r, 520, 0.8) * env_points(samples(0.6), [(0, 0), (0.1, 1), (0.6, 0)]) * 0.3, 0.05)
    return _soft(_finish(x, r, 0.2, 1.3), 6000)


def serpiente_spit():
    """The serpent spits a crystal shard: a wet throat pop, a short crystal ping and a soft whirr away."""
    r = rng(24300)
    dur = 0.6
    n = samples(dur)
    x = _thump(n, r, 260, 120, 0.02, 2000, 0.7) * 0.6
    mix_at(x, _gloop(r, 160, 360, 0.08) * 0.5, 0.0)
    mix_at(x, _litho(mf(86), 0.4, r, decay=0.3, strike=0.05), 0.02, 0.18)
    tw = samples(0.35)
    whirr = bp(white(tw, r), 700, 2600) * (0.5 + 0.5 * np.sin(2 * np.pi * 34 * np.arange(tw) / SR)) * env_points(tw, [(0, 0), (0.05, 1), (0.35, 0)])
    mix_at(x, whirr * 0.25, 0.04)
    return _soft(_finish(x, r, 0.12), 6000)


# ------------------------------------------------------------------ El Capataz (Hornos boss)
def capataz_raise():
    """He raises the hammer: a deep throaty roar (a rough low voice) and the creak of his basalt arms and the haft."""
    r = rng(24400)
    dur = 0.95
    n = samples(dur)
    t = np.arange(n) / SR
    f = 62 + 18 * np.clip(t / 0.6, 0, 1) - 8 * np.clip((t - 0.6) / 0.35, 0, 1)
    rough = 1 + 0.35 * np.sin(2 * np.pi * 23 * t + 2 * smooth_random(n, 6, r))
    voice = additive(f, 14, lambda k: 1 / k ** 1.1, r, detune_cents=8) * rough
    voice = bp(voice, 80, 1400) * env_points(n, [(0, 0), (0.15, 0.8), (0.6, 1), (dur, 0)]) * 0.55
    creak = _grind(n, r, 180, 1500, 11) * env_points(n, [(0, 0), (0.1, 0.8), (0.5, 0.5), (0.8, 0), (dur, 0)]) * 0.4
    return _soft(_finish(voice + creak, r, 0.18, 1.4), 5000)


def capataz_slam():
    """The hammer hits the forge floor: a huge low boom, a dull anvil-like knock of stone on basalt and slag spattering
    and hissing around (warmer and wetter than the Guardian's boss_slam)."""
    r = rng(24500)
    dur = 2.2
    n = samples(dur)
    x = _boom(r, dur, 55, 24, 0.5) * 1.0
    x += _thump(n, r, 120, 45, 0.09, 1000, 1.1) * 0.9
    knock = modal(samples(0.8), [(310.0, 1.0, 0.12), (520.0, 0.5, 0.08), (845.0, 0.3, 0.05)], r, strike_noise=0.6, strike_lp=3000)
    mix_at(x, knock * 0.35, 0.0)
    for _ in range(10):
        mix_at(x, _gloop(r, r.uniform(110, 160), r.uniform(220, 320), 0.08) * r.uniform(0.1, 0.25), r.uniform(0.05, 0.4))
    mix_at(x, _sizzle(1.4, r, 1000, 4000, 0.4) * 0.35, 0.08)
    x += rubble(dur, r, 18, 0.2, 0.2, 200, 1600) * 0.35
    return _soft(_finish(x, r, 0.25, 1.6), 5500)


def capataz_shockwave():
    """The slag waves roll out along the floor: a travelling low rumble with molten crackle riding on it."""
    r = rng(24600)
    dur = 1.6
    n = samples(dur)
    t = np.arange(n) / SR
    shape = env_points(n, [(0, 0), (0.12, 1), (dur, 0)])
    rumble = lp(shaped_noise(n, r, -6), 200) * (1 + 0.5 * np.sin(2 * np.pi * 10 * t)) * shape * 0.35
    gust = _whoosh(dur, r, [(0, 100), (0.4, 300), (dur, 120)], [(0, 500), (0.4, 1500), (dur, 500)],
                   [(0, 0), (0.35, 1), (dur, 0)]) * 0.6
    crk = crackle(dur, r, rate_hz=160, lo=500, hi=3500, tau=0.0015) * shape * 0.25
    return _soft(_finish(rumble + gust + crk, r, 0.15), 5000)


def capataz_scrape():
    """Before the charge he paws the floor: two heavy basalt foot scrapes back, the second longer, and a low snort."""
    r = rng(24700)
    dur = 1.0
    n = samples(dur)
    x = np.zeros(n)
    for at, ln, g in ((0.0, 0.3, 0.7), (0.38, 0.45, 1.0)):
        m = samples(ln)
        s = bp(shaped_noise(m, r, -3), 130, 1500) * env_points(m, [(0, 0), (0.03, 1), (ln, 0)]) * (0.7 + 0.3 * smooth_random(m, 35, r))
        mix_at(x, s * g * 0.7, at)
        mix_at(x, _thump(samples(0.2), r, 100, 50, 0.04, 500, 0.4) * 0.3 * g, at)
        mix_at(x, rubble(ln, r, 5, 0.4, 0.3, 300, 1500) * 0.2, at)
    m = samples(0.3)
    snort = bp(white(m, r), 200, 1200) * env_points(m, [(0, 0), (0.05, 1), (0.3, 0)]) ** 2
    mix_at(x, snort * 0.35, 0.62)
    return _soft(_finish(x, r, 0.15), 5000)


def capataz_slag_whistle():
    """Slag about to rain from the forge ceiling: low falling whistles of molten lumps (three, staggered) over a
    rumble from above."""
    r = rng(24800)
    dur = 1.4
    n = samples(dur)
    t = np.arange(n) / SR
    x = lp(shaped_noise(n, r, -6), 170) * env_points(n, [(0, 0), (0.2, 1), (1.1, 0.8), (dur, 0)]) * 0.4
    for i, f0 in enumerate((1150.0, 1000.0, 1250.0)):
        m = samples(0.75)
        tt = np.arange(m) / SR
        f = f0 * (1 - 0.45 * tt / 0.75)
        w = np.sin(phase_from_freq(f)) + 0.3 * bp(white(m, r), 500, 2500)
        mix_at(x, w * env_points(m, [(0, 0), (0.4, 1), (0.75, 0)]) * 0.18, 0.15 + 0.22 * i)
    x += crackle(dur, r, rate_hz=40, lo=400, hi=2500, tau=0.002) * 0.25
    return _soft(_finish(x, r, 0.18), 5000)


def capataz_cool():
    """He cools on defeat: a long steam hiss that falls and fades, ticks and small cracks of stone cooling, and a deep
    settle under it."""
    r = rng(24900)
    dur = 3.4
    n = samples(dur)
    hiss = sweep_bp(white(n, r), [(0, 1200), (dur, 500)], [(0, 4500), (dur, 1800)])
    x = hiss * (0.7 + 0.3 * smooth_random(n, 8, r)) * env_points(n, [(0, 0), (0.15, 1), (1.4, 0.6), (dur, 0)]) * 0.4
    for _ in range(18):
        at = r.uniform(0.3, dur - 0.2)
        c = modal(samples(0.06), [(r.uniform(600, 1400), 1.0, 0.01), (r.uniform(1700, 2500), 0.4, 0.006)], r,
                  strike_noise=0.4, strike_lp=3500)
        mix_at(x, c, at, r.uniform(0.06, 0.18) * (1 - at / dur * 0.6))
    for at in (0.5, 1.2, 2.0):
        mix_at(x, _crack(r, 0.1, 300, 3000) * 0.12, at)
    mix_at(x, _boom(r, 1.6, 50, 32, 0.6) * 0.45, 0.1)
    return _soft(_finish(x, r, 0.2, 1.6), 5000)
