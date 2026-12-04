"""Nucleo music and ambience loops (stereo, seamless). Loop rules from The Pilgrim's Penance gen_music.py: discrete events
are mixed with wrap-around (tails fold onto the loop head), continuous layers use an equal-power crossfade, and reverb is a
CIRCULAR convolution over the loop length, so the end rings into the start with no seam.

THE MOTIF (the game's theme): A4 - E5 - D5 - B4 in D major (scale degrees 5, 2', 1', 6), rhythm quarter, quarter, half,
long (onsets 0, 1, 2, 4 beats). The leap up is the reach, the step down the calm, the 6 at the end a question that stays
open: melancholic but hopeful. Every track is built from it:
  theme_grieta   - the motif on a stone lithophone over a slow Bm - G - D - A cave pad, 64 BPM, 60 s.
  boss_guardian  - the motif twisted: A - Eb - D - Bb (tritone reach, minor-6 end) in D Phrygian over stone drums, 96 BPM, 60 s.
  prologue_theme - the motif alone, slowed (onsets 0, 2, 4, 8), almost nothing under it, 64 BPM, 60 s.
  ending_theme   - the motif answered and resolved on the tonic (the ending), 60 BPM, 60 s.
  ending_theme_gris - ending B: the motif and its answer bare, cut short on the dominant (unresolved, in major), 60 BPM, 60 s.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, sweep_bp, env_ad, env_ar, env_points, env_exp,
                 smooth_random, mix_at, bell, HANDBELL, crackle, membrane, bowed, choir, make_ir, convolve, pan,
                 loop_crossfade, additive, phase_from_freq, modal)
from gen_sfx import LITHO, MOTIF, mf, _pebble

MOTIF_RHYTHM = (0.0, 1.0, 2.0, 4.0)
TWISTED = (69, 75, 74, 70)


def _stereo(x):
    return x if x.ndim == 2 else np.stack([x, x], axis=1)


def _buf(L):
    return np.zeros((samples(L), 2))


def _cont(fn, L, X=2.0):
    """Render a continuous layer for L+X seconds and crossfade it into a seamless loop."""
    return _stereo(loop_crossfade(_stereo(fn(L + X)), L, X))


def _verb(x, r, rt=2.6, wet=0.3, damp=4200):
    ir = make_ir(min(rt * 1.5, 5.0), r, rt60=rt, stereo=True, damp_hz=damp)
    return convolve(x, ir, wet=wet, circular=True)


def litho(f, dur, r, decay=1.4, strike=0.08):
    return bell(f, dur, r, model=LITHO, decay_scale=decay, strike=strike, detune_cents=2)


def pluck(f, dur, r, tau=1.2, bright=1.3):
    """Soft harp/kalimba pluck: harmonics decaying faster the higher they are."""
    n = samples(dur)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for k in range(1, 14):
        if k * f > SR * 0.45:
            break
        out += (1.0 / k ** bright) * np.sin(2 * np.pi * k * f * t + r.uniform(0, 6.28)) * np.exp(-t * (1 + 0.45 * (k - 1)) / tau)
    a = samples(0.003)
    out[:a] *= np.linspace(0, 1, a)
    return out


def pad_note(f, dur, r, attack=2.0, release=3.0, harm=6, slope=2.0):
    """Warm sustained tone: two slightly detuned soft additive voices with a slow breathing swell."""
    n = samples(dur)
    out = np.zeros(n)
    for c in (-4.0, 4.0):
        out += additive(np.full(n, f * 2 ** (c / 1200)), harm, lambda k: 1.0 / k ** slope, r)
    out *= 0.5 * smooth_random(n, 0.3, r, 0.75, 1.0) * env_ar(n, attack, release)
    return out


def _place_motif(out, notes, t0, beat, r, inst, gain=1.0, p=0.0, rhythm=MOTIF_RHYTHM):
    for m, b in zip(notes, rhythm):
        mix_at(out, pan(inst(mf(m), r), p) * gain, t0 + b * beat, wrap=True)


# ================================================================== theme_grieta
def theme_grieta():
    """60 s, 64 BPM, 16 bars of 4/4. Bm - G - D - A, two bars each (8-bar cycle x 2). Calm, sparse, wide cave reverb.
    Cycle 1: the motif and its answer on the lithophone. Cycle 2: the motif on soft strings with a stone echo, then the
    answer with a handbell halo."""
    r = rng(7000)
    bpm, bars = 64.0, 16
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    out = _buf(L)
    chords = [(47, (59, 62, 66)), (43, (59, 62, 67)), (38, (57, 62, 66)), (45, (57, 61, 64))]  # root, upper voicing
    for c in range(bars // 2):
        root, upper = chords[c % 4]
        t = c * 2 * bar_s
        for i, m in enumerate(upper):
            mix_at(out, pan(pad_note(mf(m), 2 * bar_s + 3.0, r, 2.5, 3.5), (-0.4, 0.0, 0.4)[i]) * 0.11, t, wrap=True)
        b = bowed(mf(root), 2 * bar_s + 2.0, r, voices=2, attack=1.5, release=2.5, vib_cents=4, bright=0.6, bow_noise=0.01)
        mix_at(out, pan(b, -0.1) * 0.16, t, wrap=True)
        mix_at(out, pan(pad_note(mf(root - 12), 2 * bar_s + 2.0, r, 2.0, 3.0, harm=3), 0.0) * 0.12, t, wrap=True)
    lit = lambda f, rr: litho(f, 4.0, rr, decay=1.6)
    answer = (69, 76, 74, 78)                                                       # ends on F#: the hopeful answer
    hb = lambda f, rr: bell(f * 2, 4.0, rr, model=HANDBELL, decay_scale=1.6, strike=0.08)
    strings = lambda f, rr: bowed(f, 2.6, rr, voices=3, attack=0.35, release=0.9, vib_cents=9, bright=0.7, bow_noise=0.015)
    _place_motif(out, MOTIF, 0.0, beat, r, lit, 0.5, -0.15)
    _place_motif(out, answer, 4 * bar_s, beat, r, lit, 0.42, 0.15)
    _place_motif(out, MOTIF, 8 * bar_s, beat, r, strings, 0.22, 0.1)
    _place_motif(out, MOTIF, 8 * bar_s + beat / 2, beat, r, lit, 0.2, -0.35)        # a soft stone echo behind the strings
    _place_motif(out, answer, 12 * bar_s, beat, r, lit, 0.34, 0.0)
    _place_motif(out, answer, 12 * bar_s, beat, r, hb, 0.14, 0.3)
    # sparse plucked arpeggio on chord tones, leaving space under the motif statements
    for bar in range(bars):
        root, upper = chords[(bar // 2) % 4]
        tones = [m + 12 for m in upper] + [upper[0] + 24]
        prob = 0.18 if bar < 8 else 0.3
        for s in range(8):
            if bar % 4 == 0 or (bar % 4 == 1 and s < 4):
                continue
            if r.random() < prob:
                m = int(r.choice(tones))
                mix_at(out, pan(pluck(mf(m), 3.0, r, tau=1.1), r.uniform(-0.6, 0.6)) * r.uniform(0.07, 0.13),
                       bar * bar_s + s * beat / 2, wrap=True)
    for _ in range(7):  # occasional high sparkle, like light on wet stone
        mix_at(out, pan(bell(mf(int(r.choice([86, 88, 90, 93]))), 3.0, r, decay_scale=1.4, strike=0.05),
                        r.uniform(-0.8, 0.8)) * 0.035, r.uniform(0, L), wrap=True)
    return _verb(lp(out, 9000), r, rt=4.2, wet=0.42, damp=3800)


# ================================================================== boss_guardian
def _kick(r):
    return membrane(48, 0.9, r, drop=1.9, tau=0.28, slap=0.35)


def _stone_snare(r):
    n = samples(0.5)
    x = membrane(170, 0.5, r, drop=1.3, tau=0.07, slap=0.9) * 0.6
    x += bp(white(n, r), 500, 5000) * env_exp(n, 0.06) * 0.5
    return x


def _taiko(r):
    return membrane(36, 2.2, r, drop=1.6, tau=0.6, slap=0.5) + lp(shaped_noise(samples(2.2), r, -6), 120) * env_exp(samples(2.2), 0.4) * 0.4


def boss_guardian(extra=None):
    """60 s, 96 BPM, 24 bars of 4/4. D Phrygian. Stone drums, a low bowed ostinato with the b2 (Eb) dread, a choir drone,
    and the twisted motif (A - Eb - D - Bb) on heavy low strings and a detuned, magenta-tinted bell."""
    r = rng(8000)
    bpm, bars = 96.0, 24
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    out = _buf(L)
    # drone: choir 'ah' on D3 + A3 and a sub D1
    def drone(T):
        x = choir(mf(50), T, r, vowel="ah", voices=3, attack=2.0, release=2.0) * 0.5
        x += choir(mf(57), T, r, vowel="oh", voices=3, attack=2.0, release=2.0) * 0.35
        t = np.arange(samples(T)) / SR
        x += 0.35 * np.sin(2 * np.pi * mf(26) * t) * smooth_random(samples(T), 0.5, r, 0.7, 1.0)
        return x
    out += _cont(drone, L) * 0.22
    # drums
    kick_pat = (0.0, 1.5, 2.5)
    for bar in range(bars):
        t0 = bar * bar_s
        for b in kick_pat:
            mix_at(out, pan(_kick(r), 0.0) * 0.55, t0 + b * beat, wrap=True)
        for b in (1.0, 3.0):
            mix_at(out, pan(_stone_snare(r), 0.1) * 0.32, t0 + b * beat, wrap=True)
        for s in range(8):  # pebble shaker on the eighths
            mix_at(out, pan(_pebble(r, 1500, 5000), r.uniform(-0.5, 0.5)) * (0.07 if s % 2 else 0.11), t0 + s * beat / 2, wrap=True)
        if bar % 4 == 0:
            mix_at(out, pan(_taiko(r), 0.0) * 0.6, t0, wrap=True)
        if bar % 8 == 7:  # fill into the next phrase
            for k in range(4):
                mix_at(out, pan(_stone_snare(r), (-0.3, 0.3)[k % 2]) * (0.2 + 0.06 * k), t0 + (3 + k * 0.25) * beat, wrap=True)
    # ostinato: bowed low strings, eighths, roots D D Bb Eb (two bars each)
    roots = (38, 38, 34, 39)
    pat = (0, 0, 12, 0, 1, 0, 3, 0)
    for bar in range(bars):
        root = roots[(bar // 2) % 4]
        for s, iv in enumerate(pat):
            x = bowed(mf(root + iv), 0.34, r, voices=2, attack=0.015, release=0.08, vib_cents=3, bright=0.9, bow_noise=0.05)
            mix_at(out, pan(x, -0.25) * (0.28 if s % 2 == 0 else 0.2), bar * bar_s + s * beat / 2, wrap=True)
    # twisted motif
    heavy = lambda f, rr: (bowed(f, 1.6, rr, voices=3, attack=0.05, release=0.4, vib_cents=6, bright=1.0, bow_noise=0.04)
                           + 0.7 * bowed(f / 2, 1.6, rr, voices=2, attack=0.05, release=0.4, vib_cents=4, bright=1.0))
    def sick_bell(f, rr):
        a = bell(f, 3.0, rr, model=HANDBELL, decay_scale=1.2, strike=0.1)
        b = bell(f * 2 ** (35 / 1200), 3.0, rr, model=HANDBELL, decay_scale=1.2, strike=0.1)
        return a + 0.8 * b
    for bar in (4, 12, 20):
        _place_motif(out, TWISTED, bar * bar_s, beat, r, heavy, 0.16, 0.15)
    for bar in (8, 16):
        _place_motif(out, TWISTED, bar * bar_s, beat, r, sick_bell, 0.11, -0.3)
        _place_motif(out, TWISTED, bar * bar_s + beat * 0.5, beat, r, sick_bell, 0.06, 0.4)
    # magenta shimmer: a dissonant high tremolo that swells every 8 bars
    def shimmer(T):
        n = samples(T)
        t = np.arange(n) / SR
        x = np.zeros(n)
        for f in (mf(87), mf(88), mf(94)):
            x += np.sin(2 * np.pi * f * t + r.uniform(0, 6.28))
        trem = 0.5 + 0.5 * np.sin(2 * np.pi * 6.0 * t)
        sw = np.clip(np.sin(2 * np.pi * t / (8 * bar_s)), 0, 1) ** 3
        return x * trem * sw
    out += _cont(shimmer, L) * 0.015
    if extra is not None:  # phase 2 (gen_bosses.boss_guardian_2): extra layers on the same grid, its own rng, so the
        extra(out, L, bar_s, beat)  # shared layers and the reverb (drawn from r after this) stay sample-identical
    return _verb(out, r, rt=2.2, wet=0.25, damp=4500)


# ================================================================== prologue_theme
def prologue_theme():
    """60 s, 64 BPM, 16 bars. The motif alone and slow (onsets 0, 2, 4, 8 beats), twice: first on the lithophone, then
    lower with a handbell halo and the hopeful F# answer. A faint D drone breathes underneath; mostly space."""
    r = rng(9000)
    beat = 60.0 / 64.0
    L = 16 * 4 * beat
    out = _buf(L)
    slow = (0.0, 2.0, 4.0, 8.0)
    lit = lambda f, rr: litho(f, 6.0, rr, decay=2.2)
    halo = lambda f, rr: bell(f * 2, 6.0, rr, model=HANDBELL, decay_scale=2.0, strike=0.05)
    _place_motif(out, MOTIF, 4 * beat, beat, r, lit, 0.55, -0.1, slow)
    _place_motif(out, (57, 64, 62, 66), 36 * beat, beat, r, lit, 0.5, 0.1, slow)        # an octave down, ends on F#
    _place_motif(out, (57, 64, 62, 66), 36 * beat, beat, r, halo, 0.08, 0.35, slow)

    def drone(T):
        return (pad_note(mf(38), T, r, 4.0, 4.0, harm=4) + 0.6 * pad_note(mf(45), T, r, 4.0, 4.0, harm=3)
                + 0.25 * choir(mf(62), T, r, vowel="oo", voices=3, attack=4.0, release=4.0))
    out += _cont(lambda T: drone(T) * smooth_random(samples(T), 0.08, r, 0.4, 1.0), L, 4.0) * 0.12
    return _verb(lp(out, 8000), r, rt=5.0, wet=0.5, damp=3500)


# ================================================================== ending_theme
def ending_theme():
    """60 s, 60 BPM, 15 bars (design/narrativa/final.md). The ending: the motif answered and RESOLVED. Bars 1-4 the
    motif alone on the lithophone, slow as in prologue_theme (onsets 0, 2, 4, 8). Bars 5-8 the answer (A - E - D - F#)
    with a handbell halo over a D - G - D warm pad. Bars 9-12 the motif again, but it ends on the tonic D instead of the
    open 6 (A - E - F# - D): the question of the prologue finally closes; strings join. Bars 13-15 a held D major chord
    that breathes out. Mostly space, a long stone reverb."""
    r = rng(9100)
    beat = 60.0 / 60.0
    bar = 4 * beat
    L = 15 * bar
    out = _buf(L)
    slow = (0.0, 2.0, 4.0, 8.0)
    lit = lambda f, rr: litho(f, 6.0, rr, decay=2.4)
    halo = lambda f, rr: bell(f * 2, 6.0, rr, model=HANDBELL, decay_scale=2.2, strike=0.05)
    _place_motif(out, MOTIF, 1 * beat, beat, r, lit, 0.55, -0.1, slow)
    _place_motif(out, (69, 76, 74, 78), 4 * bar + beat, beat, r, lit, 0.5, 0.1, slow)
    _place_motif(out, (69, 76, 74, 78), 4 * bar + beat, beat, r, halo, 0.07, 0.35, slow)
    _place_motif(out, (69, 76, 78, 74), 8 * bar + beat, beat, r, lit, 0.55, 0.0, slow)       # resolves on D5
    _place_motif(out, (57, 64, 66, 62), 8 * bar + beat, beat, r, halo, 0.06, -0.3, slow)

    def chord(notes, t0, dur, gain, att=3.0, rel=4.0):
        for m in notes:
            mix_at(out, _stereo(pad_note(mf(m), dur, r, att, rel, harm=5)) * gain, t0, wrap=True)
    chord((38, 50, 57, 62), 4 * bar, 2 * bar, 0.05)          # D
    chord((43, 50, 55, 59), 6 * bar, 2 * bar, 0.05)          # G
    chord((38, 50, 54, 57, 62), 8 * bar, 4 * bar, 0.06)      # D
    chord((38, 50, 54, 57, 62, 66), 12 * bar, 3 * bar - 0.5, 0.07, 2.0, 5.0)   # the last D, held
    mix_at(out, _stereo(choir(mf(66), 4 * bar, r, vowel="oo", voices=4, attack=4.0, release=4.0)) * 0.05, 8 * bar, wrap=True)
    mix_at(out, _stereo(choir(mf(62), 3 * bar, r, vowel="oo", voices=4, attack=2.0, release=5.0)) * 0.06, 12 * bar, wrap=True)
    return _verb(lp(out, 8000), r, rt=5.5, wet=0.5, damp=3500)


# ================================================================== ending_theme_gris
def ending_theme_gris():
    """60 s, 60 BPM, 15 bars (design/narrativa/final.md, ending B). The same road as ending_theme with nothing added and
    no answer given: bars 1-4 the motif alone on the lithophone, slow (onsets 0, 2, 4, 8); bars 5-8 the answer
    (A - E - D - F#) bare, without bells; bars 9-12 the motif again, cut short on the dominant (A - E - D - A) instead of
    resolving; bars 13-15 an A major chord held (the dominant, in major, no dissonance): the world's question stays open,
    without sounding like the golem's punishment. No choir, no bells, a faint warm pad. Mostly space, the long stone
    reverb."""
    r = rng(9200)
    beat = 60.0 / 60.0
    bar = 4 * beat
    L = 15 * bar
    out = _buf(L)
    slow = (0.0, 2.0, 4.0, 8.0)
    lit = lambda f, rr: litho(f, 6.0, rr, decay=2.4)
    _place_motif(out, MOTIF, 1 * beat, beat, r, lit, 0.55, -0.1, slow)
    _place_motif(out, (69, 76, 74, 78), 4 * bar + beat, beat, r, lit, 0.45, 0.1, slow)
    _place_motif(out, (69, 76, 74, 69), 8 * bar + beat, beat, r, lit, 0.5, 0.0, slow)        # stays on the dominant

    def chord(notes, t0, dur, gain, att=3.0, rel=4.0):
        for m in notes:
            mix_at(out, _stereo(pad_note(mf(m), dur, r, att, rel, harm=4)) * gain, t0, wrap=True)
    chord((38, 50, 57, 62), 4 * bar, 2 * bar, 0.04)          # D
    chord((43, 50, 55, 59), 6 * bar, 2 * bar, 0.04)          # G
    chord((38, 50, 54, 57), 8 * bar, 4 * bar, 0.045)         # D
    chord((45, 52, 57, 61, 64), 12 * bar, 3 * bar - 0.5, 0.05, 2.0, 5.0)   # A major, held: unresolved, not dark
    return _verb(lp(out, 7000), r, rt=5.5, wet=0.5, damp=3200)


# ================================================================== ambience
def cave_drone():
    """24 s: a mossy cave. Low room tone, a soft wind breathing through the galleries (decorrelated L/R), a faint earth
    hum, and distant drips in a long stone reverb."""
    r = rng(10000)
    L, X = 24.0, 4.0

    def bed(T):
        n = samples(T)
        tone = lp(shaped_noise(n, r, -6), 160) * smooth_random(n, 0.12, r, 0.7, 1.0) * 0.6
        chans = []
        for c in range(2):
            wind = bp(shaped_noise(n, r, -3), 250, 1400) * smooth_random(n, 0.18, r, 0.1, 1.0) ** 2 * 0.25
            whistle = bp(white(n, r), 700, 900, 4) * smooth_random(n, 0.1, r, 0.0, 1.0) ** 4 * 0.06
            chans.append(tone + wind + whistle)
        t = np.arange(n) / SR
        hum = (np.sin(2 * np.pi * 55 * t) + 0.4 * np.sin(2 * np.pi * 82.5 * t)) * smooth_random(n, 0.07, r, 0.3, 1.0) * 0.06
        return np.stack(chans, axis=1) + hum[:, None]
    out = _cont(bed, L, X)
    drips = _buf(L)
    t = r.uniform(0.5, 2.0)
    while t < L - 0.2:
        n = samples(0.12)
        tt = np.arange(n) / SR
        f0 = r.uniform(800, 1600)
        d = np.sin(phase_from_freq(f0 * (1 + 0.9 * (1 - np.exp(-tt / 0.012))))) * env_ad(n, 0.0008, 0.022)
        mix_at(drips, pan(d, r.uniform(-0.8, 0.8)) * r.uniform(0.05, 0.2), t, wrap=True)
        t += r.uniform(1.5, 5.0)
    drips = convolve(drips, make_ir(3.0, r, rt60=2.4, stereo=True, damp_hz=3000, predelay=0.04, early=10),
                     wet=1.0, dry=0.15, circular=True)
    return out + drips


def water_flow():
    """12 s: a small stream over stones. Broadband rush with fast ripples, low gurgles and many tiny bubble chirps."""
    r = rng(11000)
    L, X = 12.0, 3.0

    def bed(T):
        n = samples(T)
        chans = []
        for c in range(2):
            rush = bp(shaped_noise(n, r, -2), 300, 7000) * smooth_random(n, 14, r, 0.55, 1.0) * 0.35
            low = lp(shaped_noise(n, r, -6), 300) * smooth_random(n, 3, r, 0.5, 1.0) * 0.5
            chans.append(rush + low)
        return np.stack(chans, axis=1)
    out = _cont(bed, L, X)
    bub = _buf(L)
    for _ in range(int(L * 28)):
        n = samples(r.uniform(0.015, 0.04))
        tt = np.arange(n) / SR
        f0 = r.uniform(500, 2500)
        b = np.sin(phase_from_freq(f0 * (1 + 0.6 * tt / tt[-1]))) * np.sin(np.pi * tt / tt[-1]) ** 2
        mix_at(bub, pan(b, r.uniform(-0.9, 0.9)) * r.uniform(0.02, 0.12), r.uniform(0, L), wrap=True)
    for _ in range(int(L * 1.2)):  # gurgles
        n = samples(r.uniform(0.08, 0.2))
        tt = np.arange(n) / SR
        g = np.sin(phase_from_freq(r.uniform(120, 260) * (1 + 0.5 * tt / tt[-1]))) * np.sin(np.pi * tt / tt[-1])
        mix_at(bub, pan(g, r.uniform(-0.6, 0.6)) * r.uniform(0.05, 0.15), r.uniform(0, L), wrap=True)
    return _verb(out + bub, r, rt=1.2, wet=0.2, damp=4000)


def night_village():
    """16 s: the village at night (the prologue, El Pueblo). A soft breeze over the roofs (decorrelated L/R), crickets
    in the grass (short trains of bright chirps, two or three voices), and now and then a distant owl, all in a little
    open-air reverb. Calm and a bit uneasy; never louder than the cave's bed."""
    r = rng(13000)
    L, X = 16.0, 4.0

    def bed(T):
        n = samples(T)
        chans = []
        for c in range(2):
            breeze = bp(shaped_noise(n, r, -4), 180, 1800) * smooth_random(n, 0.15, r, 0.15, 1.0) ** 2 * 0.22
            leaves = bp(white(n, r), 2500, 6000) * smooth_random(n, 0.3, r, 0.0, 1.0) ** 3 * 0.02
            chans.append(breeze + leaves)
        return np.stack(chans, axis=1)
    out = _cont(bed, L, X)
    ins = _buf(L)
    for voice in range(3):
        f0, p = r.uniform(3900, 4700), r.uniform(-0.8, 0.8)
        t = r.uniform(0.0, 1.5)
        while t < L - 0.1:
            for k in range(int(r.integers(2, 5))):        # one train: 2-4 chirps 60 ms apart
                n = samples(0.03)
                tt = np.arange(n) / SR
                c = np.sin(2 * np.pi * f0 * tt) * (0.6 + 0.4 * np.sin(2 * np.pi * 30 * tt)) * np.sin(np.pi * tt / tt[-1]) ** 2
                mix_at(ins, pan(c, p) * 0.035, t + k * 0.06, wrap=True)
            t += r.uniform(0.7, 1.6)
    for t0 in (r.uniform(3, 6), r.uniform(10, 13)):          # a distant owl: two soft hoots
        for k, (d, f) in enumerate(((0.25, 420.0), (0.45, 400.0))):
            n = samples(d)
            tt = np.arange(n) / SR
            h = np.sin(phase_from_freq(f * (1 - 0.04 * tt / tt[-1]))) * np.sin(np.pi * tt / tt[-1]) ** 1.5
            mix_at(ins, pan(h, r.uniform(-0.5, 0.5)) * 0.05, t0 + k * 0.42, wrap=True)
    return _verb(out + ins, r, rt=1.4, wet=0.25, damp=5000)


def corruption_hum():
    """12 s: the corruption, near. A low drone beating against a minor second, a thin magenta whine that slowly bends,
    and a fine glassy fizz. Unsettling and unnatural, never loud."""
    r = rng(12000)
    L, X = 12.0, 3.0

    def bed(T):
        n = samples(T)
        t = np.arange(n) / SR
        low = np.sin(2 * np.pi * 55.0 * t) + 0.8 * np.sin(2 * np.pi * 58.27 * t + 1.0) + 0.3 * np.sin(2 * np.pi * 116.5 * t)
        low *= 0.35
        bend = 1 + 0.015 * np.sin(2 * np.pi * 0.07 * t) + 0.006 * (smooth_random(n, 0.5, r) - 0.5)
        whine = np.sin(phase_from_freq(1318.5 * bend)) + 0.7 * np.sin(phase_from_freq(1396.9 * bend * 1.003))
        whine *= (0.5 + 0.5 * np.sin(2 * np.pi * 9.0 * t)) * smooth_random(n, 0.2, r, 0.2, 1.0) * 0.05
        chans = []
        for c in range(2):
            fizz = crackle(T, r, rate_hz=90, lo=3000, hi=11000, tau=0.001) * 0.25
            chans.append(low + whine * (1.0 if c == 0 else 0.8) + fizz)
        return np.stack(chans, axis=1)
    return _verb(_cont(bed, L, X), r, rt=1.8, wet=0.3, damp=4000)
