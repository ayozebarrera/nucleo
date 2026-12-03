"""Nucleo SFX, ambience and music added by the mix pass (design/audio/mezcla.md section 4). Same palette as gen_sfx.py
and gen_music.py: stone is low, round and warm; corruption is glassy, detuned magenta; the living cave (forest, camp)
is wood, leaves and soft D major. All synthesised by code, fixed seeds.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_exp, env_ad, env_ar, env_points,
                 smooth_random, mix_at, bell, HANDBELL, crackle, modal, additive, phase_from_freq, pan, choir, bowed,
                 make_ir, convolve)
from gen_sfx import (mf, MOTIF, _thump, _boom, _crack, _grit, _glass, _magenta, _litho, _finish, _whoosh, rubble,
                     _pebble)
import gen_music as GM


# ------------------------------------------------------------------ enemy tells (one per enemy, never the boss's)
def tell_polilla():
    """Moth about to dive: a fast papery wing flutter that speeds up, with a thin rising magenta whine."""
    r = rng(5000)
    dur = 0.6
    n = samples(dur)
    t = np.arange(n) / SR
    rate = 22 + 30 * t / dur
    flap = (0.5 + 0.5 * np.sin(phase_from_freq(rate))) ** 3
    x = bp(white(n, r), 900, 5000) * flap * env_points(n, [(0, 0), (0.1, 0.6), (0.5, 1), (dur, 0)]) * 0.8
    whine = np.sin(phase_from_freq(1300 + 900 * t / dur)) + 0.6 * np.sin(phase_from_freq((1300 + 900 * t / dur) * 1.06))
    x += whine * env_points(n, [(0, 0), (0.35, 0.15), (0.55, 0.3), (dur, 0)]) * 0.25
    return _finish(x, r, 0.12)


def tell_brote():
    """Sprout about to spit: the pod swells (a woody creak rising) and draws a short wet breath."""
    r = rng(5100)
    dur = 0.7
    n = samples(dur)
    t = np.arange(n) / SR
    ph = phase_from_freq(150 + 120 * t / dur)
    creak = (np.sin(ph) + 0.5 * np.sin(2 * ph)) * (1 + np.sign(np.sin(2 * np.pi * 38 * t))) * 0.5
    x = bp(creak, 200, 2200) * env_points(n, [(0, 0), (0.1, 0.5), (0.55, 1), (dur, 0)]) * 0.35
    breath = sweep_bp(white(n, r), [(0, 500), (dur, 1500)], [(0, 1500), (dur, 4500)])
    x += breath * env_points(n, [(0, 0), (0.45, 0.6), (0.62, 0.2), (dur, 0)]) * 0.35
    return _finish(x, r, 0.1)


def tell_escarabajo():
    """Beetle about to charge: two hard shell clicks and a foot scraping the floor back, low and heavy."""
    r = rng(5200)
    dur = 0.6
    n = samples(dur)
    x = np.zeros(n)
    for k, at in enumerate((0.0, 0.12)):
        c = modal(samples(0.08), [(r.uniform(900, 1300), 1.0, 0.012), (r.uniform(2200, 2900), 0.5, 0.008)], r,
                  strike_noise=0.6, strike_lp=5000)
        mix_at(x, c, at, 0.6)
    scrape = bp(shaped_noise(n, r, -3), 150, 1400) * env_points(n, [(0, 0), (0.25, 0), (0.32, 1), (dur, 0)])
    x += scrape * (0.7 + 0.3 * smooth_random(n, 30, r)) * 0.6
    x += _thump(n, r, 110, 55, 0.04, 500, 0.6) * 0.4
    return _finish(x, r, 0.1)


def tell_raiz():
    """Root about to erupt: the ground cracks under the golem, a rising subterranean rumble with grit."""
    r = rng(5300)
    dur = 0.9
    n = samples(dur)
    t = np.arange(n) / SR
    rumble = bp(shaped_noise(n, r, -4), 80, 700) * (1 + 0.5 * np.sin(2 * np.pi * 14 * t)) * env_points(n, [(0, 0), (0.7, 1), (dur, 0)])
    x = rumble * 0.9 + _grit(dur, r, 260, 400, 3000) * env_points(n, [(0, 0), (0.6, 1), (dur, 0)]) * 0.5
    for at in (0.25, 0.55, 0.75):
        mix_at(x, _crack(r, 0.08, 300, 4000) * 0.08, at)
    return _finish(x, r, 0.12)


def tell_enjambre():
    """Swarm about to dive: many tiny magenta wings swelling into a high buzz."""
    r = rng(5400)
    dur = 0.55
    n = samples(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for k in range(5):
        f = r.uniform(170, 260) * (1 + 0.25 * t / dur)
        saw = np.sin(phase_from_freq(f)) + 0.5 * np.sin(2 * phase_from_freq(f)) + 0.33 * np.sin(3 * phase_from_freq(f))
        x += saw * r.uniform(0.5, 1.0)
    x = bp(x, 400, 5000) * env_points(n, [(0, 0), (0.4, 1), (dur, 0)]) * 0.3
    x += bp(white(n, r), 3000, 9000) * env_points(n, [(0, 0), (0.45, 0.25), (dur, 0)]) * 0.2
    return _finish(x, r, 0.1)


def seed_spit():
    """The sprout spits a seed: a wet pop and a short airy whistle away."""
    r = rng(5500)
    dur = 0.5
    n = samples(dur)
    x = _thump(n, r, 420, 180, 0.012, 3000, 0.8) * 0.7
    t = np.arange(samples(0.3)) / SR
    whistle = np.sin(phase_from_freq(1800 - 700 * t / 0.3)) * env_points(len(t), [(0, 0), (0.03, 0.3), (0.3, 0)])
    mix_at(x, whistle * 0.3 + bp(white(len(t), r), 1500, 6000) * env_exp(len(t), 0.06) * 0.25, 0.02)
    return _finish(x, r, 0.1)


def enemy_defeat():
    """A corrupted creature lets go: a soft body thump, its magenta shell cracking, then a small clean D major chime
    (the living thing is freed, not destroyed). Distinct from crust_dissolve (no long fizz)."""
    r = rng(5600)
    dur = 1.4
    n = samples(dur)
    x = _thump(n, r, 160, 70, 0.04, 1200, 0.8) * 0.6
    x += _glass(dur, r, 18, 0.06, 0.08, 2000, 8000) * 0.5
    mix_at(x, _magenta(0.4, r, 760, 0.55) * env_points(samples(0.4), [(0, 1), (0.4, 0)]) * 0.8, 0.0)
    for i, m in enumerate((81, 86)):
        mix_at(x, bell(mf(m), 1.0, r, model=HANDBELL, decay_scale=0.8, strike=0.06), 0.28 + 0.07 * i, 0.12)
    return _finish(x, r, 0.18)


# ------------------------------------------------------------------ world cues
def glyph_wake():
    """The friend's glyphs wake on an ancient door: three stone chimes rising (D A D), a warm hum under them."""
    r = rng(5700)
    x = np.zeros(samples(2.2))
    for i, m in enumerate((74, 81, 86)):
        mix_at(x, _litho(mf(m), 1.6, r, decay=1.0, strike=0.1), 0.14 * i, 0.55)
    hum = additive(np.full(samples(1.8), mf(50)), 5, lambda k: 1 / k ** 2, r) * env_points(samples(1.8), [(0, 0), (0.4, 1), (1.8, 0)])
    mix_at(x, hum * 0.25, 0.05)
    return _finish(x, r, 0.25, 1.4, -52, 0.8, 0.2)


def heart_bloom():
    """The forest Heart heals and blooms: a breath of leaves, the motif on lithophone and handbell, and a rising choir
    in D major (the same family as altar_pickup and boss_defeat)."""
    r = rng(5800)
    dur = 4.5
    n = samples(dur)
    x = np.zeros(n)
    leaves = crackle(dur, r, rate_hz=500, lo=1800, hi=8000, tau=0.0015) * env_points(n, [(0, 0), (0.6, 0.6), (2.0, 0.2), (dur, 0)])
    x += leaves * 0.3
    for (m, t) in zip(MOTIF, (0.4, 0.6, 0.8, 1.2)):
        mix_at(x, _litho(mf(m + 12), 2.2, r, decay=1.1, strike=0.1), t, 0.5)
        mix_at(x, bell(mf(m + 24), 2.2, r, model=HANDBELL, decay_scale=1.2, strike=0.06), t, 0.12)
    mix_at(x, choir(mf(62), 3.4, r, vowel="ah", voices=3, attack=1.0, release=1.6) * 0.25, 0.6)
    mix_at(x, choir(mf(66), 3.2, r, vowel="ah", voices=3, attack=1.2, release=1.6) * 0.18, 0.8)
    return _finish(x, r, 0.3, 1.8, -52, 2.0, 0.4)


def _fade_cut(x, dur, fade=0.08):
    """Cuts x at dur seconds with a short fade-out, so a reverb tail longer than the clip never ends in a click."""
    x = np.array(x[:samples(dur)], dtype=float)
    k = min(len(x), samples(fade))
    if k > 0:
        x[-k:] *= np.linspace(1.0, 0.0, k)
    return x


def heart_stone():
    """A heart stone picked up (design/sistemas/piedras-de-corazon.md 8): one warm lithophone note with its fifth and a
    soft low stone knock under it, as if the piece settled in the chest. Short (about 1.1 s), in D like altar_pickup."""
    r = rng(19100)
    x = np.zeros(samples(1.2))
    knock = np.sin(phase_from_freq(np.geomspace(110, 70, samples(0.25)))) * env_exp(samples(0.25), 0.06)
    mix_at(x, lp(knock, 900) * 0.5, 0.0)
    mix_at(x, _litho(mf(74), 1.1, r, decay=0.6, strike=0.1), 0.02, 0.6)
    mix_at(x, _litho(mf(81), 0.9, r, decay=0.5, strike=0.08), 0.1, 0.35)
    return _fade_cut(_finish(x, r, 0.15, 1.1, -55, 0.5, 0.15), 1.2)


def heart_stone_full():
    """The stone that completes a heart: the same knock, then the motif climbing on the lithophone with a handbell on
    the last note and a low hum that swells like a heartbeat taking hold (about 2.6 s; family of altar_pickup)."""
    r = rng(19200)
    dur = 2.6
    x = np.zeros(samples(dur))
    knock = np.sin(phase_from_freq(np.geomspace(110, 62, samples(0.3)))) * env_exp(samples(0.3), 0.07)
    mix_at(x, lp(knock, 900) * 0.6, 0.0)
    for i, m in enumerate((74, 78, 81, 86)):
        mix_at(x, _litho(mf(m), 1.4, r, decay=0.8, strike=0.1), 0.05 + 0.13 * i, 0.5)
    mix_at(x, bell(mf(86), 1.8, r, model=HANDBELL, decay_scale=1.0, strike=0.06), 0.44, 0.14)
    hum = additive(np.full(samples(2.0), mf(50)), 5, lambda k: 1 / k ** 2, r) * env_points(samples(2.0), [(0, 0), (0.5, 1), (2.0, 0)])
    mix_at(x, hum * 0.25, 0.2)
    return _fade_cut(_finish(x, r, 0.25, 1.6, -52, 0.9, 0.25), dur)


def amber_pick(v):
    """A drop of amber reaching the golem (design/sistemas/economia-y-mejoras.md 2): a dry little click of hardened sap
    on stone and one short high lithophone note (D6, E6 or F#6 by variant), so a run of drops plays a tiny scale.
    Short (about 0.5 s) and soft: many of them can land in a row. Distinct from core_gain (a bell, no click)."""
    r = rng(19300 + v)
    x = np.zeros(samples(0.6))
    click = bp(white(samples(0.02), r), 2500, 9000) * env_exp(samples(0.02), 0.002)
    mix_at(x, click * 0.5, 0.0)
    mix_at(x, _thump(samples(0.08), r, 420, 260, 0.012, 3000, 0.4) * 0.35, 0.0)
    mix_at(x, _litho(mf((86, 88, 90)[v]), 0.45, r, decay=0.25, strike=0.04), 0.004, 0.55)
    return _fade_cut(_finish(lp(x, 9000), r, 0.08, 0.7, -55, 0.2, 0.05), 0.55)


def amber_recover():
    """The golem breaks its own fallen chunk and the amber comes back (economia-y-mejoras.md 11.1): a stone crack, the
    knock of heart_stone, then the amber pours back as a quick rising run of the pick notes, closed by a warm D-major
    shimmer (about 1.8 s; family of heart_stone and altar_pickup)."""
    r = rng(19400)
    dur = 1.8
    x = np.zeros(samples(dur))
    mix_at(x, _crack(r, 0.1, 400, 6000) * 0.6, 0.0)
    knock = np.sin(phase_from_freq(np.geomspace(120, 66, samples(0.3)))) * env_exp(samples(0.3), 0.06)
    mix_at(x, lp(knock, 900) * 0.6, 0.0)
    for i, m in enumerate((74, 78, 81, 83, 86, 88, 90)):
        mix_at(x, _litho(mf(m), 0.6, r, decay=0.35, strike=0.05), 0.08 + 0.055 * i, 0.32 + 0.03 * i)
    for m in (74, 78, 81):
        mix_at(x, _litho(mf(m), 1.2, r, decay=0.7, strike=0.1), 0.5, 0.18)
    return _fade_cut(_finish(x, r, 0.2, 1.3, -52, 0.6, 0.2), dur)


def regen_tick():
    """One heart regained by the regeneration veta: a short warm stone chime (≤ 0.8 s), never overlapping itself."""
    r = rng(5900)
    x = np.zeros(samples(0.8))
    mix_at(x, _litho(mf(78), 0.7, r, decay=0.4, strike=0.08), 0.0, 0.6)
    mix_at(x, _litho(mf(85), 0.6, r, decay=0.35, strike=0.08), 0.06, 0.35)
    return _finish(x, r, 0.1, 0.8, -55, 0.3, 0.1)[:samples(0.8)]


# ------------------------------------------------------------------ prologue (village, night)
def guard_step(v):
    """A guard's boot on the cobbles: small, leathery and dry (a human next to a stone giant)."""
    r = rng(6000 + v)
    dur = 0.3
    n = samples(dur)
    x = _thump(n, r, 260 + 20 * v, 120, 0.018, 3500, 1.0) * 0.6
    x += bp(white(n, r), 1500, 6000) * env_ad(n, 0.002, 0.03) * 0.25
    return _finish(x, r, 0.08)


def guard_alert():
    """The guard spots the giant: a sharp intake, a metal clank of his gear and a short brass-like alarm note."""
    r = rng(6100)
    dur = 1.0
    n = samples(dur)
    x = sweep_bp(white(n, r), [(0, 800), (0.15, 1500)], [(0, 3000), (0.15, 5000)]) * env_points(n, [(0, 0), (0.08, 0.5), (0.16, 0)]) * 0.5
    clank = modal(samples(0.4), [(r.uniform(700, 900), 1.0, 0.08), (r.uniform(1900, 2300), 0.6, 0.06), (3150, 0.3, 0.04)], r,
                  strike_noise=0.6, strike_lp=7000)
    mix_at(x, clank * 0.5, 0.12)
    t = np.arange(samples(0.6)) / SR
    note = additive(np.full(len(t), mf(64)), 8, lambda k: 1 / k, r) * env_points(len(t), [(0, 0), (0.04, 1), (0.4, 0.7), (0.6, 0)])
    mix_at(x, bp(note, 200, 3500) * 0.3, 0.2)
    return _finish(x, r, 0.15)


def cart_roll():
    """A wooden cart rolled a little: wheel rumble over cobbles (bumps), a creak of the axle."""
    r = rng(6200)
    dur = 0.8
    n = samples(dur)
    t = np.arange(n) / SR
    rumble = lp(shaped_noise(n, r, -6), 300) * env_points(n, [(0, 0), (0.1, 1), (0.6, 0.8), (dur, 0)]) * 0.6
    x = rumble
    for k in range(5):
        mix_at(x, _thump(samples(0.1), r, 200, 110, 0.015, 1500, 0.6) * r.uniform(0.25, 0.45), 0.05 + 0.14 * k + r.uniform(0, 0.03))
    ph = phase_from_freq(310 + 25 * np.sin(2 * np.pi * 2 * t))
    creak = bp(np.sin(ph) * (1 + np.sign(np.sin(2 * np.pi * 55 * t))), 300, 2500) * env_points(n, [(0, 0), (0.3, 0.12), (0.55, 0)])
    return _finish(x + creak, r, 0.12)


# ------------------------------------------------------------------ prologue told scene (design/narrativa/prologo-escena.md)
def _clink(r, g=1.0):
    """One iron chain link knocking another: small, bright, very short (iron, not glass: no long ring)."""
    c = modal(samples(0.12), [(r.uniform(2300, 3100), 1.0, 0.018), (r.uniform(4700, 6100), 0.6, 0.011),
                              (r.uniform(7400, 8800), 0.3, 0.007)], r, strike_noise=0.5, strike_lp=9000)
    return c * g


def chain_rattle():
    """The giant's chains shift against the wall: a loose cluster of link clinks and a dry scrape of iron on stone."""
    r = rng(16000)
    dur = 1.0
    n = samples(dur)
    x = np.zeros(n)
    t = 0.02
    while t < 0.75:
        mix_at(x, _clink(r, r.uniform(0.15, 0.55)), t)
        t += r.exponential(0.04)
    scrape = bp(shaped_noise(n, r, -3), 700, 5000) * smooth_random(n, 12, r, 0.2, 1.0)
    x += scrape * env_points(n, [(0, 0), (0.08, 1), (0.6, 0.7), (dur, 0)]) * 0.12
    return _finish(x, r, 0.15)


def chain_drop():
    """The shackle is undone and the chain falls: a cascade of links slipping, a heavy iron thud on the stone floor,
    two small bounces and the links settling."""
    r = rng(16100)
    dur = 1.8
    n = samples(dur)
    x = np.zeros(n)
    t = 0.0
    while t < 0.42:  # slipping links, faster and louder as the weight goes
        mix_at(x, _clink(r, 0.2 + 0.6 * t / 0.42), t)
        t += 0.06 * (1 - t / 0.6) + r.uniform(0, 0.015)
    mix_at(x, _thump(samples(0.7), r, 150, 60, 0.09, 900, 0.8) * 0.9, 0.45)
    mix_at(x, _crack(r, 0.08, 400, 6000) * 0.12, 0.45)
    for at, g in ((0.47, 0.8), (0.6, 0.5), (0.71, 0.3)):
        mix_at(x, _clink(r, g), at + r.uniform(0, 0.02))
    t = 0.8
    while t < 1.25:  # settling
        mix_at(x, _clink(r, r.uniform(0.05, 0.2)), t)
        t += r.exponential(0.07)
    return _finish(x, r, 0.2)


def bars_lift():
    """The cell's bars are raised: an iron grind rising in pitch, a ratchet ticking up, a low rumble of the frame and
    a final clank as they lock open."""
    r = rng(16200)
    dur = 2.4
    n = samples(dur)
    grind = sweep_bp(shaped_noise(n, r, -3), [(0, 200), (2.0, 480)], [(0, 1200), (2.0, 2600)])
    x = grind * env_points(n, [(0, 0), (0.2, 0.8), (1.9, 1), (2.05, 0)]) * (0.6 + 0.4 * smooth_random(n, 20, r)) * 0.5
    x += lp(shaped_noise(n, r, -6), 160) * env_points(n, [(0, 0), (0.3, 1), (2.0, 0.8), (dur, 0)]) * 0.3
    t = 0.15
    while t < 1.95:
        tick = modal(samples(0.1), [(r.uniform(600, 800), 1.0, 0.02), (r.uniform(1500, 1800), 0.5, 0.012)], r,
                     strike_noise=0.6, strike_lp=6000)
        mix_at(x, tick, t, 0.22)
        t += 0.11 + r.uniform(-0.01, 0.01)
    lock = modal(samples(0.6), [(310, 1.0, 0.12), (720, 0.6, 0.08), (1530, 0.35, 0.05)], r, strike_noise=0.7,
                 strike_lp=7000)
    mix_at(x, lock * 0.7 + _thump(samples(0.6), r, 130, 65, 0.05, 900, 0.6) * 0.5, 2.05)
    return _finish(x, r, 0.25, 1.4)


def door_close(v):
    """A villager's wooden house door pulled shut: a short swing of air, the plank leaf against the frame and the
    latch dropping. Three variants, played by VillagerCrowd as each door closes."""
    r = rng(16300 + v)
    dur = 0.6
    n = samples(dur)
    x = bp(white(n, r), 300, 1500) * env_points(n, [(0, 0), (0.05, 0.25), (0.08, 0)]) * 0.5
    body = modal(samples(0.4), [(r.uniform(210, 260), 1.0, 0.05), (r.uniform(500, 600), 0.5, 0.03),
                                (r.uniform(1000, 1200), 0.25, 0.02)], r, strike_noise=0.5, strike_lp=3000)
    mix_at(x, body * 0.6 + _thump(samples(0.4), r, 180 + 15 * v, 90, 0.035, 1500, 0.7) * 0.5, 0.08)
    latch = modal(samples(0.08), [(r.uniform(1800, 2400), 1.0, 0.01), (r.uniform(3800, 4600), 0.5, 0.006)], r,
                  strike_noise=0.6, strike_lp=8000)
    mix_at(x, latch, 0.1 + r.uniform(0, 0.02), 0.3)
    return _finish(x, r, 0.1)


def door_slam():
    """A door slammed in fear: a hard wooden bang, the frame rattling and the latch bouncing twice."""
    r = rng(16400)
    dur = 1.0
    n = samples(dur)
    x = _thump(n, r, 130, 60, 0.06, 1400, 0.9) * 0.8
    body = modal(samples(0.6), [(190, 1.0, 0.08), (470, 0.6, 0.05), (930, 0.35, 0.03), (1700, 0.2, 0.02)], r,
                 strike_noise=0.7, strike_lp=5000)
    mix_at(x, body * 0.7, 0.0)
    mix_at(x, _grit(0.25, r, 250, 500, 4000) * env_points(samples(0.25), [(0, 1), (0.25, 0)]) * 0.3, 0.02)
    for at, g in ((0.03, 0.4), (0.11, 0.2)):
        latch = modal(samples(0.08), [(r.uniform(1900, 2300), 1.0, 0.01), (r.uniform(4000, 4500), 0.5, 0.006)], r,
                      strike_noise=0.6, strike_lp=8000)
        mix_at(x, latch, at, g)
    return _finish(x, r, 0.18)


def bell_toll():
    """The village bell, far off in its tower: two slow strokes of a low bronze bell with a long beating tail, softened
    by distance (low-passed). The village's alarm, not a church song."""
    r = rng(16500)
    x = np.zeros(samples(8.0))
    for k, at in enumerate((0.0, 2.8)):
        b = bell(mf(50), 5.2, r, model=HANDBELL, decay_scale=4.0, strike=0.12, beating_hz=1.2)
        mix_at(x, lp(b, 3200), at, 1.0 if k == 0 else 0.85)
    hum = np.sin(phase_from_freq(np.full(samples(7.5), mf(38)))) * env_points(samples(7.5), [(0, 0), (0.1, 1), (7.5, 0)])
    mix_at(x, hum * 0.08, 0.0)
    return _finish(x, r, 0.3, 2.2, -55, 6.0, 0.8)


def stone_roll():
    """The friend's glowing stone rolled across the cell floor: a small round rumble with a bump per turn, slowing
    down, grit under it and a faint warm stone hum (its glow)."""
    r = rng(16600)
    dur = 1.8
    n = samples(dur)
    x = lp(shaped_noise(n, r, -6), 260) * env_points(n, [(0, 0), (0.05, 1), (1.3, 0.6), (1.6, 0)]) * 0.5
    t = 0.03
    while t < 1.5:
        mix_at(x, _thump(samples(0.1), r, 160, 95, 0.02, 1200, 0.5), t, 0.3 * (1 - t / 1.8))
        t += 1.0 / (7.0 - 3.5 * t / 1.5)
    x += _grit(dur, r, 180, 500, 3000) * env_points(n, [(0, 0), (0.05, 1), (1.5, 0)]) * 0.12
    mix_at(x, _litho(mf(74), 1.8, r, decay=0.8, strike=0.05) * 0.12, 0.0)
    return _finish(x, r, 0.15)


# ------------------------------------------------------------------ ambience loops (mono, integrated loudness)
def camp_fire():
    """12 s: the friend's small camp fire. Soft roar of the flames, irregular crackles and pops, now and then a log
    settling. Warm, close, never louder than the cave bed."""
    r = rng(14000)
    L, X = 12.0, 3.0

    def bed(T):
        n = samples(T)
        roar = bp(shaped_noise(n, r, -4), 120, 1200) * smooth_random(n, 1.5, r, 0.5, 1.0) * 0.35
        hiss = bp(white(n, r), 2500, 7000) * smooth_random(n, 0.8, r, 0.0, 1.0) ** 2 * 0.03
        return np.stack([roar + hiss, roar + hiss], axis=1)
    out = GM._cont(bed, L, X)
    pops = GM._buf(L)
    t = 0.1
    while t < L:
        m = samples(r.uniform(0.004, 0.02))
        p = bp(white(m, r), 1000, 7000) * env_exp(m, 0.002)
        mix_at(pops, pan(p, r.uniform(-0.3, 0.3)) * r.uniform(0.05, 0.35), t, wrap=True)
        t += r.exponential(0.12)
    for t0 in (r.uniform(2, 5), r.uniform(7, 10)):  # a log settling
        mix_at(pops, pan(_thump(samples(0.3), r, 140, 70, 0.04, 900, 0.8) * 0.25, 0.0), t0, wrap=True)
    return GM._verb(out + pops, r, rt=0.8, wet=0.12, damp=5000)


def title_night():
    """16 s: the title's set, the friend's camp on the lip of La Grieta at blue hour. A cool wind over the chasm, the
    cave breathing far below (a low hum), sparse crickets and a single high night bird. Calm."""
    r = rng(15000)
    L, X = 16.0, 4.0

    def bed(T):
        n = samples(T)
        t = np.arange(n) / SR
        chans = []
        for c in range(2):
            wind = bp(shaped_noise(n, r, -4), 250, 1800) * smooth_random(n, 0.12, r, 0.3, 1.0) ** 2 * 0.3
            chans.append(wind)
        deep = (np.sin(2 * np.pi * 55 * t) + 0.5 * np.sin(2 * np.pi * 82.5 * t)) * smooth_random(n, 0.06, r, 0.3, 1.0) * 0.05
        deep += lp(shaped_noise(n, r, -6), 120) * 0.04
        return np.stack(chans, axis=1) + deep[:, None]
    out = GM._cont(bed, L, X)
    ins = GM._buf(L)
    f0, p = r.uniform(4200, 4600), r.uniform(-0.7, 0.7)
    t = r.uniform(0.5, 2.0)
    while t < L - 0.2:
        for k in range(int(r.integers(2, 4))):
            n = samples(0.03)
            tt = np.arange(n) / SR
            c = np.sin(2 * np.pi * f0 * tt) * np.sin(np.pi * tt / tt[-1]) ** 2
            mix_at(ins, pan(c, p) * 0.025, t + k * 0.065, wrap=True)
        t += r.uniform(1.2, 2.8)
    t0 = r.uniform(6, 10)
    for k, f in enumerate((2600.0, 2300.0)):
        n = samples(0.18)
        tt = np.arange(n) / SR
        h = np.sin(phase_from_freq(f * (1 + 0.08 * tt / tt[-1]))) * np.sin(np.pi * tt / tt[-1]) ** 2
        mix_at(ins, pan(h, -0.4) * 0.03, t0 + k * 0.25, wrap=True)
    return GM._verb(out + ins, r, rt=2.0, wet=0.3, damp=4500)


def _bark(r):
    """One distant dog bark: a short voiced yelp falling in pitch, a breath of noise, dulled by distance."""
    n = samples(0.18)
    tt = np.arange(n) / SR
    f = r.uniform(480, 560) * (1 - 0.35 * tt / tt[-1])
    v = additive(f, 10, lambda k: 1 / k, r)
    x = bp(v, 350, 2500) + bp(white(n, r), 500, 2500) * 0.4
    return lp(x * env_points(n, [(0, 0), (0.01, 1), (0.06, 0.6), (0.18, 0)]), 1800)


def village_dusk():
    """20 s: the village at dusk under the prologue. A soft wind between the houses, crickets far off in the fields
    (a sparse, even chirp), and once per loop a dog barking twice far away. Subtle: it sits under prologue_theme."""
    r = rng(16700)
    L, X = 20.0, 4.0

    def bed(T):
        n = samples(T)
        chans = []
        for c in range(2):
            wind = bp(shaped_noise(n, r, -4), 200, 1500) * smooth_random(n, 0.1, r, 0.35, 1.0) ** 2 * 0.28
            chans.append(wind)
        rustle = bp(white(n, r), 2500, 6500) * smooth_random(n, 0.3, r, 0.0, 1.0) ** 3 * 0.02
        return np.stack(chans, axis=1) + rustle[:, None]
    out = GM._cont(bed, L, X)
    ins = GM._buf(L)
    for f0, p, gap in ((r.uniform(4000, 4300), -0.6, (0.9, 2.0)), (r.uniform(4500, 4800), 0.5, (1.3, 2.6))):
        t = r.uniform(0.2, 1.5)
        while t < L:
            for k in range(int(r.integers(3, 5))):
                n = samples(0.025)
                tt = np.arange(n) / SR
                c = np.sin(2 * np.pi * f0 * tt) * np.sin(np.pi * tt / tt[-1]) ** 2
                mix_at(ins, pan(c, p) * 0.018, t + k * 0.055, wrap=True)
            t += r.uniform(*gap)
    t0 = r.uniform(7, 12)
    for k in range(2):
        mix_at(ins, pan(_bark(r), 0.35) * 0.05, t0 + k * r.uniform(0.35, 0.5), wrap=True)
    return GM._verb(out + ins, r, rt=1.6, wet=0.28, damp=4000)


# ------------------------------------------------------------------ music
def theme_bosque():
    """48 s, 80 BPM, 16 bars of 4/4: the Bosque Hundido variant of theme_grieta. Same motif and the same D major family,
    but greener and a little more awake: G - D - Em - A, plucked kalimba ostinato in eighths, soft wooden lithophone
    for the motif, an airy flute-like bowed line for the answer, and leaves of light (high bells). Still calm."""
    r = rng(16000)
    bpm, bars = 80.0, 16
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    out = GM._buf(L)
    chords = [(43, (59, 62, 67)), (38, (57, 62, 66)), (40, (59, 64, 67)), (45, (57, 61, 64))]
    for c in range(bars // 2):
        root, upper = chords[c % 4]
        t = c * 2 * bar_s
        for i, m in enumerate(upper):
            mix_at(out, pan(GM.pad_note(mf(m), 2 * bar_s + 2.5, r, 2.0, 3.0), (-0.4, 0.0, 0.4)[i]) * 0.09, t, wrap=True)
        mix_at(out, pan(GM.pad_note(mf(root - 12), 2 * bar_s + 2.0, r, 1.5, 2.5, harm=3), 0.0) * 0.13, t, wrap=True)
    for bar in range(bars):
        root, upper = chords[(bar // 2) % 4]
        arp = [upper[0] + 12, upper[1] + 12, upper[2] + 12, upper[1] + 12]
        for s in range(8):
            if bar % 8 in (0, 4) and s >= 4:
                continue
            m = arp[s % 4]
            mix_at(out, pan(GM.pluck(mf(m), 1.6, r, tau=0.6, bright=1.6), (-0.35, 0.35)[s % 2]) * (0.08 if s % 2 else 0.11),
                   bar * bar_s + s * beat / 2, wrap=True)
    lit = lambda f, rr: GM.litho(f, 3.5, rr, decay=1.4)
    flute = lambda f, rr: bowed(f * 2, 2.2, rr, voices=2, attack=0.12, release=0.7, vib_cents=10, bright=0.35, bow_noise=0.04)
    answer = (69, 76, 74, 78)
    GM._place_motif(out, MOTIF, 0.0, beat, r, lit, 0.45, -0.15)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, lit, 0.38, 0.15)
    GM._place_motif(out, MOTIF, 8 * bar_s, beat, r, flute, 0.12, 0.1)
    GM._place_motif(out, answer, 12 * bar_s, beat, r, flute, 0.11, -0.1)
    GM._place_motif(out, answer, 12 * bar_s, beat, r, lit, 0.2, 0.25)
    for _ in range(10):
        mix_at(out, pan(bell(mf(int(r.choice([86, 88, 90, 93, 95]))), 2.5, r, decay_scale=1.2, strike=0.05),
                        r.uniform(-0.8, 0.8)) * 0.03, r.uniform(0, L), wrap=True)
    return GM._verb(lp(out, 9000), r, rt=3.2, wet=0.35, damp=4200)


# ------------------------------------------------------------------ Recogerse (design/sistemas/recogerse.md § 3.10)
def core_gain():
    """A light mote reaches the chest: a soft little bell, amber and high (a fifth over its partner)."""
    r = rng(17000)
    x = np.zeros(samples(1.2))
    mix_at(x, bell(mf(81), 1.0, r, decay_scale=0.6, strike=0.05), 0.0, 0.55)
    mix_at(x, bell(mf(88), 0.8, r, decay_scale=0.5, strike=0.03), 0.035, 0.3)
    return _finish(lp(x, 7000), r, 0.2)


def core_full():
    """The core is full: a low stone heartbeat (two knocks) and a brief warm D-major chord."""
    r = rng(17100)
    x = np.zeros(samples(1.8))
    for at, g in ((0.0, 0.85), (0.22, 0.6)):
        mix_at(x, _thump(samples(0.4), r, 95, 45, 0.05, 900, 0.9) * g, at)
    for i, m in enumerate((62, 66, 69, 74)):
        mix_at(x, bell(mf(m), 1.3, r, decay_scale=0.8, strike=0.04) * 0.17, 0.42 + 0.02 * i)
    return _finish(x, r, 0.25, 1.4)


def recogerse_loop():
    """Curling up and gathering (~1 s): stone grinding as it crouches, then a warm hum that swells to the close."""
    r = rng(17200)
    dur = 1.1
    n = samples(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    g = _grit(0.3, r, 150, 400, 2500)
    mix_at(x, g * env_points(len(g), [(0, 0), (0.04, 1), (0.3, 0)]) * 0.35, 0.0)
    ph = phase_from_freq(mf(50) + 18 * t / dur)
    hum = np.sin(ph) + 0.45 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph) + 0.1 * np.sin(5 * ph)
    x += lp(hum, 1800) * env_points(n, [(0, 0), (0.15, 0.15), (0.95, 1.0), (dur, 0)]) * 0.3
    return _finish(x, r, 0.15)


def recogerse_heal():
    """The close (+1 heart): the core theme's chord, warm and short, the colour of the altar rest."""
    r = rng(17300)
    x = np.zeros(samples(2.0))
    for i, m in enumerate((50, 62, 69, 74, 78)):
        mix_at(x, bell(mf(m), 1.6, r, decay_scale=0.9, strike=0.05) * (0.3 if i == 0 else 0.2), 0.05 * i)
    mix_at(x, _thump(samples(0.4), r, 110, 55, 0.06, 1000, 0.8) * 0.4, 0.0)
    return _finish(x, r, 0.3, 1.6)


def recogerse_break():
    """Cut by a hit: a dry stone crack and the hum dropping in pitch, cut off (not faded)."""
    r = rng(17400)
    x = np.zeros(samples(0.7))
    crack = modal(samples(0.25), [(320, 1.0, 0.03), (780, 0.6, 0.02), (1500, 0.4, 0.012), (2900, 0.25, 0.008)], r,
                  strike_noise=0.9, strike_lp=6000)
    mix_at(x, crack * 0.8, 0.0)
    n2 = samples(0.32)
    ph = phase_from_freq(mf(62) * np.linspace(1.0, 0.5, n2))
    hum = (np.sin(ph) + 0.4 * np.sin(2 * ph)) * env_points(n2, [(0, 0.5), (0.28, 0.35), (0.32, 0)]) * 0.3
    mix_at(x, lp(hum, 2000), 0.01)
    return _finish(x, r, 0.1)


def ui_deny():
    """Recogerse cannot start: a tiny dull stone tap, barely there (confirms without scolding)."""
    r = rng(17500)
    x = modal(samples(0.25), [(220, 1.0, 0.05), (330, 0.4, 0.03), (560, 0.2, 0.015)], r, strike_noise=0.2,
              strike_lp=2000) * 0.5
    return _finish(lp(x, 2500), r, 0.08)


# ------------------------------------------------------------------ Pisotón (design/sistemas/pisoton.md 3.9)
def stomp_windup():
    """The golem curls in the air before the stomp: a very short, low intake of breath with a stone creak."""
    r = rng(18100)
    n = samples(0.2)
    breath = bp(white(n, r), 220, 900) * env_points(n, [(0, 0), (0.12, 1.0), (0.17, 0.3), (0.2, 0)]) * 0.35
    ph = phase_from_freq(np.linspace(58, 74, n))
    body = np.sin(ph) * env_points(n, [(0, 0), (0.1, 0.5), (0.2, 0)]) * 0.35
    x = breath + body
    mix_at(x, modal(samples(0.08), [(180, 0.5, 0.02), (410, 0.3, 0.012)], r, strike_noise=0.4, strike_lp=2500) * 0.4, 0.05)
    return _finish(x, r, 0.05)


def stomp_drop():
    """The plumb drop: a whistle of air that falls in pitch, with a rush of wind under it."""
    r = rng(18200)
    n = samples(0.38)
    ph = phase_from_freq(np.geomspace(1100, 260, n))
    whistle = np.sin(ph) * env_points(n, [(0, 0), (0.05, 0.25), (0.3, 0.18), (0.38, 0)])
    rush = lp(hp(white(n, r), 300), 2200) * env_points(n, [(0, 0), (0.08, 0.6), (0.3, 0.5), (0.38, 0)]) * 0.4
    return _finish(lp(whistle, 3000) * 0.5 + rush, r, 0.05)


def stomp_bounce():
    """The stomp bounces off corrupt root or an enemy: a damp wooden 'tum' whose pitch rises, like a springing root."""
    r = rng(18300)
    n = samples(0.45)
    ph = phase_from_freq(np.geomspace(95, 175, n))
    tum = (np.sin(ph) + 0.35 * np.sin(2 * ph)) * env_exp(n, 0.09) * 0.8
    knock = modal(samples(0.2), [(240, 1.0, 0.05), (520, 0.5, 0.03), (980, 0.25, 0.015)], r, strike_noise=0.5, strike_lp=3000)
    x = lp(tum, 1500)
    mix_at(x, knock * 0.45, 0.0)
    mix_at(x, bp(white(samples(0.06), r), 1500, 5000) * env_exp(samples(0.06), 0.012) * 0.2, 0.0)   # the spines' rasp
    return _finish(x, r, 0.08)


def stomp_land():
    """A stomp reaches the ground: a deep, short blow with gravel (lower and shorter than land_heavy)."""
    r = rng(18400)
    n = samples(0.55)
    ph = phase_from_freq(np.geomspace(62, 36, n))
    blow = np.sin(ph) * env_exp(n, 0.11) * 1.0
    thud = lp(white(n, r), 260) * env_exp(n, 0.05) * 0.8
    x = blow + thud
    gravel = crackle(0.35, r, rate_hz=70.0, lo=1200, hi=5000) * env_exp(samples(0.35), 0.1) * 0.35
    mix_at(x, gravel, 0.02)
    return _finish(x, r, 0.08)


def stomp_break():
    """A dry-root floor bursts under the stomp: a long dry crackle of dead roots splintering over a low thump."""
    r = rng(18500)
    n = samples(0.95)
    x = np.sin(phase_from_freq(np.geomspace(70, 45, n))) * env_exp(n, 0.1) * 0.7
    splinter = crackle(0.85, r, rate_hz=110.0, lo=500, hi=4500) * env_points(samples(0.85), [(0, 1.0), (0.3, 0.7), (0.85, 0)]) * 0.55
    mix_at(x, splinter, 0.0)
    for i, t in enumerate((0.0, 0.07, 0.19, 0.33)):
        snap = modal(samples(0.12), [(420 + 90 * i, 1.0, 0.018), (1100 + 200 * i, 0.5, 0.01)], r, strike_noise=0.8, strike_lp=5000)
        mix_at(x, snap * (0.5 - 0.08 * i), t)
    return _finish(x, r, 0.1)
