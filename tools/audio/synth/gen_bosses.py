"""Nucleo boss music: one theme per boss, two intensities each (design/audio/mezcla.md, Musica por zona y por jefe).

Each pair shares tempo, length and every phase-1 layer sample for sample: phase 2 is phase 1 plus extra layers drawn
from their own rng, and the reverb impulse comes from the phase-1 rng after the shared layers. So NucleoAudio can start
phase 2 at the playback position of phase 1 (same timeSamples) and crossfade in a few tenths of a second: the change
lands on the same beat, nothing jumps. Loops follow gen_music.py: events wrap around, continuous layers go through
_cont, the reverb is circular. All synthesised by code: no samples, no generative AI.

  boss_guardian / boss_guardian_2   - Guardian de la Grieta (G11): the existing 96 BPM D Phrygian stone-drum theme; phase 2
                                      adds a taiko on every bar, an octave-up ostinato, amber lithophone answers and a
                                      high dissonant choir.
  boss_guardiana / boss_guardiana_2 - the Bosque's Guardiana (B10): 100 BPM, 16 bars, E minor (the bosque's G major
                                      relative). Frame drums and a log drum, a low breath, a kalimba ostinato, the motif in
                                      minor (B - F# - E - C) on a wooden lithophone. Phase 2 adds a deep drum, a shaker in
                                      sixteenths, low bowed eighths and turquoise high bells on the motif.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, bp, env_exp, smooth_random, mix_at, bell, HANDBELL,
                 membrane, bowed, choir, pan)
from gen_sfx import mf
import gen_music as GM

MINOR_MOTIF = (71, 78, 76, 72)  # the motif's degrees 5, 2', 1', b6 in E minor


# ------------------------------------------------------------------ Guardian de la Grieta, phase 2
def _guardian_extra(out, L, bar_s, beat):
    r = rng(8500)
    bars = int(round(L / bar_s))
    for bar in range(bars):
        t0 = bar * bar_s
        mix_at(out, pan(GM._taiko(r), 0.0) * 0.45, t0, wrap=True)
        mix_at(out, pan(GM._taiko(r), 0.0) * 0.3, t0 + 2.5 * beat, wrap=True)
        if bar % 2 == 1:  # a run of low kicks in sixteenths into the next bar
            for k in range(4):
                mix_at(out, pan(GM._kick(r), (-0.2, 0.2)[k % 2]) * (0.25 + 0.05 * k), t0 + (3 + k * 0.25) * beat, wrap=True)
    roots = (50, 50, 46, 51)  # the ostinato an octave up, brighter, on the off-beats
    pat = (0, 7, 12, 7, 1, 7, 3, 7)
    for bar in range(bars):
        root = roots[(bar // 2) % 4]
        for s, iv in enumerate(pat):
            x = bowed(mf(root + iv), 0.3, r, voices=2, attack=0.01, release=0.08, vib_cents=3, bright=1.1, bow_noise=0.06)
            mix_at(out, pan(x, 0.3) * (0.1 if s % 2 == 0 else 0.13), bar * bar_s + s * beat / 2, wrap=True)
    amber = lambda f, rr: GM.litho(f * 2, 3.0, rr, decay=1.2, strike=0.12)
    for bar in range(2, bars, 4):
        GM._place_motif(out, GM.TWISTED, bar * bar_s, beat, r, amber, 0.22, -0.35)

    def high(T):
        x = choir(mf(69), T, r, vowel="ah", voices=3, attack=1.5, release=1.5) * 0.5
        x += choir(mf(75), T, r, vowel="eh", voices=3, attack=1.5, release=1.5) * 0.35
        return x
    out += GM._cont(high, L) * 0.09


def boss_guardian_2():
    """Phase 2 of boss_guardian: the same 60 s grid and layers plus the extras above."""
    return GM.boss_guardian(extra=_guardian_extra)


# ------------------------------------------------------------------ the Bosque's Guardiana
def _wood_drum(r, f0=120.0):
    return membrane(f0, 0.6, r, drop=1.4, tau=0.12, slap=0.7)


def _log(f, r):
    """Log drum: a short, dark pluck with a knock."""
    n = samples(0.7)
    x = GM.pluck(f, 0.7, r, tau=0.16, bright=2.2)
    x += bp(white(n, r), 300, 1800) * env_exp(n, 0.008) * 0.3
    return x


def _guardiana(phase2):
    r = rng(17000)
    bpm, bars = 100.0, 16
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    out = GM._buf(L)
    breath_T = 2 * bar_s  # one breath every two bars; divides L, so the swell meets itself at the seam

    def breath(T):
        n = samples(T)
        t = np.arange(n) / SR
        sw = np.sin(np.pi * (t % breath_T) / breath_T) ** 2
        chans = [bp(shaped_noise(n, r, -4), 70, 420) * (0.25 + 0.75 * sw) for _ in range(2)]
        drone = (np.sin(2 * np.pi * mf(28) * t) * 0.5 + np.sin(2 * np.pi * mf(40) * t) * 0.25) * (0.6 + 0.4 * sw)
        return np.stack(chans, axis=1) * 0.6 + drone[:, None] * 0.35
    out += GM._cont(breath, L, 3.0) * 0.3
    chords = [(40, (64, 67, 71)), (36, (64, 67, 72)), (38, (62, 66, 69)), (35, (63, 66, 71))]  # Em C D B
    for bar in range(bars):
        t0 = bar * bar_s
        root, upper = chords[(bar // 2) % 4]
        for b, g in ((0.0, 0.42), (1.5, 0.3), (2.5, 0.34)):
            mix_at(out, pan(_wood_drum(r, 110), 0.0) * g, t0 + b * beat, wrap=True)
        for b in (1.0, 3.0):
            mix_at(out, pan(_wood_drum(r, 190), 0.2) * 0.22, t0 + b * beat, wrap=True)
        for s, iv in enumerate((0, 12, 7, 0, 12, 7, 10, 7)):  # log-drum ostinato
            mix_at(out, pan(_log(mf(root + 12 + iv), r), -0.2) * (0.3 if s % 2 == 0 else 0.22), t0 + s * beat / 2, wrap=True)
        arp = (upper[0] + 12, upper[1] + 12, upper[2] + 12, upper[1] + 12)
        for s in range(8):
            mix_at(out, pan(GM.pluck(mf(arp[s % 4]), 1.2, r, tau=0.45, bright=1.6), (-0.4, 0.4)[s % 2]) * (0.06 if s % 2 else 0.08),
                   t0 + s * beat / 2, wrap=True)
    wood = lambda f, rr: GM.litho(f, 3.0, rr, decay=1.0, strike=0.1)
    flute = lambda f, rr: bowed(f * 2, 1.8, rr, voices=2, attack=0.1, release=0.6, vib_cents=10, bright=0.35, bow_noise=0.05)
    GM._place_motif(out, MINOR_MOTIF, 4 * bar_s, beat, r, wood, 0.4, -0.15)
    GM._place_motif(out, MINOR_MOTIF, 12 * bar_s, beat, r, wood, 0.36, 0.15)
    GM._place_motif(out, MINOR_MOTIF, 8 * bar_s, beat, r, flute, 0.11, 0.1)
    if phase2:
        r2 = rng(17500)
        for bar in range(bars):
            t0 = bar * bar_s
            mix_at(out, pan(GM._taiko(r2), 0.0) * 0.4, t0, wrap=True)
            if bar % 2 == 1:
                mix_at(out, pan(GM._taiko(r2), 0.0) * 0.25, t0 + 2 * beat, wrap=True)
            for s in range(16):
                n = samples(0.06)
                sh = bp(white(n, r2), 4000, 9000) * env_exp(n, 0.012)
                mix_at(out, pan(sh, r2.uniform(-0.5, 0.5)) * (0.05 if s % 4 else 0.08), t0 + s * beat / 4, wrap=True)
            root = chords[(bar // 2) % 4][0]
            for s, iv in enumerate((0, 0, 7, 0, 3, 0, 7, 10)):
                x = bowed(mf(root + iv), 0.3, r2, voices=2, attack=0.012, release=0.08, vib_cents=3, bright=0.9, bow_noise=0.05)
                mix_at(out, pan(x, 0.25) * (0.2 if s % 2 == 0 else 0.14), t0 + s * beat / 2, wrap=True)
        teal = lambda f, rr: bell(f * 2, 2.5, rr, model=HANDBELL, decay_scale=1.0, strike=0.08)
        for bar in (0, 4, 8, 12):
            GM._place_motif(out, MINOR_MOTIF, bar * bar_s, beat, r2, teal, 0.07, -0.4)
            GM._place_motif(out, MINOR_MOTIF, bar * bar_s + beat * 0.5, beat, r2, teal, 0.04, 0.45)
    return GM._verb(lp(out, 10000), r, rt=2.0, wet=0.26, damp=4800)


def boss_guardiana():
    """Phase 1 of the Guardiana's theme (38.4 s loop)."""
    return _guardiana(False)


def boss_guardiana_2():
    """Phase 2 of the Guardiana's theme: phase 1 plus the extras, same grid."""
    return _guardiana(True)
