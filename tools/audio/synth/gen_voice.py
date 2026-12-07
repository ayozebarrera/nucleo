"""Nucleo character voices: non-verbal, all by code (no samples, no generative AI).

Orin (the friend) no longer speaks an invented language (developer, 2026-12-07: the babble is gone). Each of his
dialogue lines opens with ONE soft non-verbal sound instead: a warm "heartbeat" double tap on a hollow wooden body,
with a faint breath under it. Statements: the second tap is softer and a touch lower (it settles). Questions: the
second tap rises a minor third. The game also shifts the pitch per line (DialogueVoice.PitchFor), so consecutive lines
never sound identical.

The giant keeps its old one-syllable stone hum (voice_giant_NN).
"""
import numpy as np

from dsp import (SR, samples, rng, white, lp, bp, formant, env_points, smooth_random, additive,
                 phase_from_freq, mix_at, crackle, convolve, make_ir, trim_tail, VOWELS)

# ---------------------------------------------------------------- Orin: the heartbeat murmur
FRIEND_BODY_HZ = 118.0     # fundamental of the thump (low and soft, but still heard on laptop speakers)
# Wooden body modes: (frequency ratio to the thump, relative amplitude, decay seconds). Inharmonic, short: hollow wood.
WOOD_MODES = ((2.3, 0.65, 0.055), (4.1, 0.30, 0.036), (6.7, 0.12, 0.022))
SECOND_TAP_GAIN = 0.62     # the "dub" after the "lub"
# Variants: (semitones from FRIEND_BODY_HZ, gap between the two taps in seconds).
FRIEND_STATEMENTS = [(0.0, 0.165), (2.0, 0.180), (-1.0, 0.150), (3.0, 0.195),
                     (1.0, 0.170), (-2.0, 0.185), (4.0, 0.155), (0.5, 0.175)]
FRIEND_QUESTIONS = [(1.0, 0.160), (2.5, 0.175)]


def _tap(r, f_body, amp):
    """One soft knock: a low sine thump that settles in pitch, wooden body modes, a felt-mallet click."""
    dur = 0.24
    n = samples(dur)
    t = np.arange(n) / SR
    att = np.minimum(1.0, t / 0.004)
    f = f_body * (1.0 + 0.25 * np.exp(-t / 0.012))                     # slight pitch drop, like a skin settling
    x = np.sin(phase_from_freq(f)) * np.exp(-t / 0.050) * att
    for ratio, a, decay in WOOD_MODES:
        fm = f_body * ratio * (1.0 + r.uniform(-0.02, 0.02))
        x += a * np.sin(2 * np.pi * fm * t + r.uniform(0, 2 * np.pi)) * np.exp(-t / decay) * np.minimum(1.0, t / 0.002)
    x += 0.12 * lp(white(n, r), 900, 2) * np.exp(-t / 0.006)             # felt mallet, no bright click
    return x * amp


def murmur(semitones, gap, question=False, seed=7300):
    """Orin's sound for one line: two soft taps (lub-dub) and a faint breath; ~0.45 s with the room."""
    r = rng(seed)
    f0 = FRIEND_BODY_HZ * 2 ** (semitones / 12.0)
    second = f0 * (2 ** (3 / 12.0) if question else 0.94)
    total = gap + 0.42
    x = np.zeros(samples(total))
    mix_at(x, _tap(r, f0, 1.0), 0.01)
    mix_at(x, _tap(r, second, SECOND_TAP_GAIN), 0.01 + gap)
    nb = samples(0.40)
    breath = bp(white(nb, r), 250, 1100, 2)
    breath *= env_points(nb, [(0, 0), (0.07, 1), (0.22, 0.55), (0.40, 0)]) / (np.std(breath) + 1e-12)
    peak = np.max(np.abs(x)) + 1e-12
    mix_at(x, breath * 0.05 * peak * (1 + 0.1 * (smooth_random(nb, 8.0, r) - 0.5)), 0.0)
    x = lp(x, 3000, 2)
    x = np.concatenate([x, np.zeros(samples(0.2))])
    x = convolve(x, make_ir(0.4, r, rt60=0.3, stereo=False, damp_hz=3000, predelay=0.006, early=4), wet=0.10)
    return trim_tail(x, -48, total * 0.8, 0.04)


def voice_friend(v):
    """Statement sound v of the friend (voice_friend_NN)."""
    st, gap = FRIEND_STATEMENTS[v]
    return murmur(st, gap, seed=7300 + v)


def voice_friend_question(v):
    """Question sound v of the friend (voice_friend_q_NN): the second tap rises."""
    st, gap = FRIEND_QUESTIONS[v]
    return murmur(st, gap, question=True, seed=7400 + v)


# ---------------------------------------------------------------- the giant (unchanged: a one-syllable stone hum)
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


# giant: (f0 Hz, glide, vowel, duration)
GIANT = [(58, -1.0, "oh", 0.34), (52, -2.0, "mm", 0.40), (64, +1.0, "uh", 0.30)]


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
