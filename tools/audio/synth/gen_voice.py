"""Nucleo character voices: wordless syllable blips (Hollow Knight style), one short syllable per file.

The game plays one random syllable of the speaking character every few typed characters, so each clip is short, has a
soft attack and no words. Source: the glottal + formant model from The Pilgrim's Penance gen_sfx.py (_glottal, VOWELS).
"""
import numpy as np

from dsp import (SR, samples, rng, white, lp, hp, bp, formant, env_points, smooth_random, additive, phase_from_freq,
                 mix_at, crackle, convolve, make_ir, trim_tail, VOWELS)


def _glottal(f, r, jitter=0.01, breathy=0.15, fry=0.0):
    n = len(f)
    f = f * (1 + jitter * (smooth_random(n, 30, r) - 0.5))
    src = additive(f, 50, lambda k: 1.0 / k ** 1.4, r)
    ph = phase_from_freq(f)
    out = src + white(n, r) * (0.5 + 0.5 * np.sin(ph)) * breathy * 3
    if fry > 0:  # irregular low pulses (vocal fry): the giant's stone grain
        pulses = np.zeros(n)
        t = 0.0
        while t < n / SR - 0.03:
            mix_at(pulses, np.exp(-np.arange(samples(0.012)) / (0.002 * SR)) * r.uniform(0.5, 1), t)
            t += r.uniform(0.018, 0.035)
        out = out * (1 - fry) + fry * 4 * lp(pulses, 2500, 1)
    return out


# friend: (f0 Hz, glide semitones over the syllable, vowel, duration s, nasal onset)
FRIEND = [(300, +1.5, "ah", 0.10, False), (330, -1.0, "eh", 0.085, False), (285, -2.0, "oh", 0.11, True),
          (350, +2.5, "eh", 0.08, False), (310, -0.5, "oo", 0.10, True), (270, -3.0, "uh", 0.12, False)]
# giant: (f0 Hz, glide, vowel, duration)
GIANT = [(58, -1.0, "oh", 0.34), (52, -2.0, "mm", 0.40), (64, +1.0, "uh", 0.30)]


def voice_friend(v):
    """A warm, small human: soft vowel-ish blip, slightly breathy, gentle pitch glide, a touch of a small room."""
    f0, glide, vowel, dur, nasal = FRIEND[v]
    r = rng(5000 + v)
    n = samples(dur)
    t = np.arange(n) / SR
    f = f0 * 2 ** (glide / 12.0 * (t / dur)) * (1 + 0.006 * np.sin(2 * np.pi * 5.5 * t))
    src = _glottal(f, r, jitter=0.012, breathy=0.12)
    fm = [(fc * 1.12, bw * 1.1, g) for fc, bw, g in VOWELS[vowel]]   # smaller vocal tract
    x = formant(src, fm, floor_db=-40)
    if nasal:  # starts as a soft hum and opens into the vowel
        hum = formant(src, [(fc * 1.12, bw, g) for fc, bw, g in VOWELS["mm"]], floor_db=-40)
        w = np.clip(t / 0.035, 0, 1)
        x = hum * (1 - w) + x * w
    x = lp(x, 5500, 2)
    x *= env_points(n, [(0, 0), (0.012, 1), (dur * 0.6, 0.85), (dur, 0)])
    x = np.concatenate([x, np.zeros(samples(0.15))])
    x = convolve(x, make_ir(0.3, r, rt60=0.22, stereo=False, damp_hz=4500, predelay=0.004, early=4), wet=0.08)
    return trim_tail(x, -50, dur, 0.03)


def voice_giant(v):
    """A very low stone rumble-hum: fry-heavy glottal source, dark formants, a grain of grinding grit."""
    f0, glide, vowel, dur = GIANT[v]
    r = rng(5100 + v)
    n = samples(dur)
    t = np.arange(n) / SR
    f = f0 * 2 ** (glide / 12.0 * (t / dur))
    src = _glottal(f, r, jitter=0.03, breathy=0.05, fry=0.35)
    fm = [(fc * 0.72, bw, g) for fc, bw, g in VOWELS[vowel]]          # enormous chest
    x = formant(src, fm, floor_db=-36)
    x += 0.3 * np.sin(phase_from_freq(f * 0.5))                       # sub-octave weight
    x += crackle(dur, r, rate_hz=120, lo=300, hi=2500, tau=0.002) * 0.25
    x = lp(x, 1800, 2)
    x *= env_points(n, [(0, 0), (0.04, 1), (dur * 0.6, 0.8), (dur, 0)])
    x = np.concatenate([x, np.zeros(samples(0.4))])
    x = convolve(x, make_ir(0.9, r, rt60=0.7, stereo=False, damp_hz=2500, predelay=0.012, early=6), wet=0.15)
    return trim_tail(x, -50, dur, 0.06)
