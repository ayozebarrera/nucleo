"""Nucleo character voices.

The friend speaks an invented language ("the friend's tongue"): one short phrase of phonetic gibberish per dialogue line
(Hollow Knight style), played when the line starts, then silence while the text types. Each file is one phrase.

Model: a parallel-free *harmonic* formant synthesiser. The voiced sound is a sum of glottal harmonics; every harmonic's
amplitude is read from the vocal-tract response at that instant (a cascade of 2-pole resonators F1..F4 whose
frequencies follow per-sample tracks), so vowels glide into each other and consonants bend the formants (loci) the way a
real tract does. Aspiration and breath are white noise filtered through the same moving formants (STFT); fricatives and
plosive bursts are band-limited noise events. A fixed phoneme inventory and syllable rules make every phrase sound like
the same language. All by code: no samples, no generative AI.

The giant keeps its old one-syllable stone hum (voice_giant_NN); it does not talk yet.
"""
import numpy as np

from dsp import (SR, samples, rng, white, lp, hp, bp, eq, formant, env_points, smooth_random, additive,
                 phase_from_freq, mix_at, crackle, convolve, make_ir, trim_tail, tv_filter, fade, VOWELS)

# ---------------------------------------------------------------- the friend's tongue: inventory
# Vowel formants F1..F4 (Hz) for an adult, gentle, slightly small speaker. Five cardinal vowels plus two "exotic" ones
# that Spanish does not have and that give the language its colour: oe = front rounded [ø], ih = central high [ɨ].
VOWEL_F = {
    "a": (760, 1250, 2550, 3550),
    "e": (480, 1880, 2560, 3500),
    "i": (300, 2250, 2950, 3650),
    "o": (480, 860, 2500, 3400),
    "u": (330, 780, 2300, 3350),
    "oe": (420, 1560, 2350, 3400),
    "ih": (340, 1450, 2400, 3450),
}
VOWEL_W = {"a": 4.0, "o": 3.0, "e": 3.0, "u": 2.0, "i": 2.0, "oe": 1.6, "ih": 1.0}
DIPHTHONGS = {"a": "i", "o": "i", "e": "u"}          # second target of the few gliding vowels (ai, oi, eu)
BW = (100.0, 120.0, 170.0, 250.0)                   # formant bandwidths: a touch wide = soft, slightly breathy

# Consonants. locus = F1..F3 the formants start from when the vowel opens (place of articulation).
CONS = {
    "m": dict(kind="nasal", locus=(250, 1000, 2300), dur=0.065),
    "n": dict(kind="nasal", locus=(250, 1650, 2600), dur=0.060),
    "l": dict(kind="liquid", locus=(360, 1150, 2750), dur=0.055),
    "r": dict(kind="tap", locus=(420, 1500, 1900), dur=0.030),
    "v": dict(kind="vfric", locus=(280, 1100, 2400), dur=0.060, band=(2200, 7000)),
    "s": dict(kind="fric", locus=(330, 1700, 2700), dur=0.085, band=(4300, 9500)),
    "h": dict(kind="aspirate", locus=None, dur=0.055),
    "k": dict(kind="plosive", voiced=False, locus=(300, 2000, 2400), closure=0.045, band=(1400, 3200), vot=0.035),
    "t": dict(kind="plosive", voiced=False, locus=(300, 1750, 2700), closure=0.040, band=(3200, 8000), vot=0.028),
    "b": dict(kind="plosive", voiced=True, locus=(300, 900, 2200), closure=0.045, band=(250, 1600), vot=0.0),
}
# Phonotactics: (C)V(n|l). Onsets weighted towards the soft sonorants; the tap r only between vowels; a vowel-initial
# syllable only at the start of a word; codas only n or l, and only word-final.
ONSET_W = {"m": 3.0, "n": 3.0, "l": 3.0, "v": 2.0, "b": 1.5, "h": 1.5, "s": 1.4, "k": 1.4, "t": 1.1, "r": 2.2, "": 1.4}
CODA_P = {"n": 0.16, "l": 0.07}

FRIEND_F0 = 196.0          # Hz: a gentle, slightly low adult voice (G3)
FRIEND_TRACT = 1.05        # formant scale: a slightly small vocal tract
SYL = 0.072                # base vowel length (s); gentle, unhurried


def _choose(r, weights):
    keys = list(weights)
    p = np.array([weights[k] for k in keys], float)
    return keys[r.choice(len(keys), p=p / p.sum())]


def make_words(r, n_syl):
    """Splits n_syl syllables into words of 1-3 syllables and draws each syllable from the inventory.
    Returns [[(onset, vowel, vowel2 or None, coda), ...], ...]."""
    sizes = []
    left = n_syl
    while left > 0:
        s = min(left, int(r.choice([1, 2, 2, 3, 3])))
        sizes.append(s)
        left -= s
    words = []
    prev_c = None
    for size in sizes:
        w = []
        for j in range(size):
            ow = dict(ONSET_W)
            if j == 0:
                ow.pop("r")                       # no tap at the start of a word
            else:
                ow.pop("")                        # inside a word every syllable has an onset
            if prev_c in ow:
                ow.pop(prev_c)                    # never the same consonant twice in a row
            c = _choose(r, ow)
            v = _choose(r, VOWEL_W)
            v2 = DIPHTHONGS.get(v) if r.uniform() < 0.12 else None
            coda = ""
            if j == size - 1 and v2 is None:
                u = r.uniform()
                coda = "n" if u < CODA_P["n"] else ("l" if u < CODA_P["n"] + CODA_P["l"] else "")
            w.append((c, v, v2, coda))
            prev_c = c or prev_c
        words.append(w)
    return words


# ---------------------------------------------------------------- timeline -> control tracks
class _Track:
    """Breakpoint tracks for F1..F4, voiced amplitude VA, high-frequency damping HI (Hz) and aspiration AS."""

    def __init__(self, tract):
        self.tract = tract
        self.pts = [(0.0, dict(F1=500.0, F2=1500.0, F3=2500.0, F4=3500.0, VA=0.0, HI=6500.0, AS=0.0))]
        self.events = []        # noise events (t, dur, band, amp, shape)
        self.vowels = []        # (vowel, t_start, t_end) for the analysis report
        self.syllables = []     # (t_start, t_end, stressed)

    def at(self, t, **kw):
        last_t, last = self.pts[-1]
        t = max(t, last_t + 1e-4)
        d = dict(last)
        for k, v in kw.items():
            d[k] = float(v)
        self.pts.append((t, d))
        return t

    def formants(self, f, scale=True):
        s = self.tract if scale else 1.0
        return {"F1": f[0] * s, "F2": f[1] * s, "F3": f[2] * s, "F4": (f[3] if len(f) > 3 else 3450.0) * s}

    def arrays(self, n):
        t = np.arange(n) / SR
        ts = np.array([p[0] for p in self.pts])
        return {k: np.interp(t, ts, np.array([p[1][k] for p in self.pts])) for k in self.pts[0][1]}


def build_timeline(words, r, tract=FRIEND_TRACT, syl=SYL):
    tr = _Track(tract)
    t = 0.03
    n_words = len(words)
    for wi, w in enumerate(words):
        if wi > 0:  # a short breath gap between words: voicing closes, a little silence
            t = tr.at(t + 0.025, VA=0.0, AS=0.0)
            t += r.uniform(0.015, 0.045)
            tr.at(t)
        for si, (c, v, v2, coda) in enumerate(w):
            last_syl = wi == n_words - 1 and si == len(w) - 1
            stressed = si == 0
            vf = tr.formants(VOWEL_F[v])
            syl_t0 = t
            spec = CONS.get(c)
            if spec is None:                                  # vowel onset: soft glottal start
                tr.at(t, VA=0.0, AS=0.08, **vf)
                t = tr.at(t + 0.03, VA=1.0, AS=0.0, HI=6500)
            else:
                k = spec["kind"]
                loc = tr.formants(spec["locus"] + (3450,)) if spec["locus"] else vf
                d = spec.get("dur", 0.0) * r.uniform(0.9, 1.1)
                if k == "nasal":
                    tr.at(t + 0.008, VA=0.32, HI=900, AS=0.0, **loc)
                    t = tr.at(t + d, VA=0.32, HI=900)
                    tr.at(t + 0.012, VA=0.9, HI=6000)
                    t = tr.at(t + 0.038, VA=1.0, HI=6500, **vf)
                elif k == "liquid":
                    tr.at(t + 0.012, VA=0.55, HI=3200, AS=0.0, **loc)
                    t = tr.at(t + d, VA=0.55, HI=3200)
                    t = tr.at(t + 0.038, VA=1.0, HI=6500, **vf)
                elif k == "tap":
                    tr.at(t + 0.008, VA=0.22, HI=2500, **loc)
                    t = tr.at(t + d, VA=0.3)
                    t = tr.at(t + 0.035, VA=1.0, HI=6500, **vf)
                elif k == "vfric":
                    tr.at(t + 0.012, VA=0.38, HI=2000, AS=0.0, **loc)
                    tr.events.append((t, d + 0.01, spec["band"], 0.10, "flat"))
                    t = tr.at(t + d, VA=0.38, HI=2000)
                    t = tr.at(t + 0.038, VA=1.0, HI=6500, **vf)
                elif k == "fric":
                    tr.at(t + 0.015, VA=0.0, AS=0.0, **loc)
                    tr.events.append((t, d, spec["band"], 0.26, "swell"))
                    t = tr.at(t + d, VA=0.0)
                    tr.at(t + 0.015, VA=0.85)
                    t = tr.at(t + 0.05, VA=1.0, HI=6500, **vf)
                elif k == "aspirate":
                    tr.at(t + 0.012, VA=0.0, AS=0.45, **vf)
                    t = tr.at(t + d, VA=0.0, AS=0.45)
                    t = tr.at(t + 0.03, VA=1.0, AS=0.0, HI=6500)
                elif k == "plosive":
                    cl = spec["closure"] * r.uniform(0.9, 1.1)
                    bar = 0.12 if spec["voiced"] else 0.0
                    tr.at(t + 0.01, VA=bar, HI=500, AS=0.0, **loc)
                    t = tr.at(t + cl, VA=bar)
                    tr.events.append((t, 0.012, spec["band"], 0.55 if not spec["voiced"] else 0.3, "burst"))
                    if spec["vot"] > 0:                       # voiceless: an aspirated puff before voicing
                        tr.at(t + 0.006, VA=0.0, AS=0.32)
                        t = tr.at(t + spec["vot"], VA=0.0, AS=0.25)
                    tr.at(t + 0.01, VA=0.85, AS=0.0, HI=6000)
                    t = tr.at(t + 0.038, VA=1.0, HI=6500, **vf)
            # the vowel itself
            vd = syl * (1.3 if stressed else 1.0) * (1.45 if last_syl else 1.0) * r.uniform(0.88, 1.12)
            v_start = t
            if v2:
                t = tr.at(t + vd * 0.45, VA=1.0)
                t = tr.at(t + vd * 0.55, **tr.formants(VOWEL_F[v2]))
            else:
                t = tr.at(t + vd, VA=1.0 if not last_syl else 0.9)
            tr.vowels.append((v, v_start, v_start + (vd * 0.45 if v2 else vd)))
            if coda == "n" or coda == "l":
                spec = CONS[coda]
                hi = 900 if coda == "n" else 3200
                tr.at(t + 0.04, VA=0.32 if coda == "n" else 0.5, HI=hi, **tr.formants(spec["locus"] + (3450,)))
                t = tr.at(t + spec["dur"], VA=0.28)
            tr.syllables.append((syl_t0, t, stressed))
    # phrase end: the voice relaxes into a soft exhale
    tr.at(t + 0.03, VA=0.45, AS=0.12)
    t = tr.at(t + 0.09, VA=0.0, AS=0.0)
    return tr, t + 0.02


# ---------------------------------------------------------------- pitch
def pitch_contour(tr, n, r, f0=FRIEND_F0, question=False):
    """Semitone contour: gentle declination, a pitch accent on each word's first syllable, a fall at the end of a
    statement or a rise at the end of a question; vibrato and a slow tremor (an old, warm voice). Returns Hz/sample."""
    t = np.arange(n) / SR
    T = n / SR
    decl = 1.5 - (1.5 if question else 3.0) * t / T
    st = decl.copy()
    first = True
    for (a, b, stressed) in tr.syllables:
        if stressed:
            c = a + 0.6 * (b - a)
            amp = r.uniform(2.2, 3.0) if first else r.uniform(1.0, 2.2)
            st += amp * np.exp(-0.5 * ((t - c) / 0.07) ** 2)
            first = False
    a, b, _ = tr.syllables[-1]
    if question:  # final rise across the last vowel, about a fifth by its end
        _, va, vb = tr.vowels[-1]
        st += 7.0 * np.clip((t - va) / max(vb - va, 0.05), 0, 1) ** 1.3
    else:         # final fall
        st -= 3.0 * np.clip((t - a) / max(b - a + 0.1, 0.05), 0, 1)
    tracks = tr.arrays(n)
    st -= 0.8 * np.clip(1.0 - tracks["VA"], 0, 1) * (tracks["VA"] > 0.05)    # microprosody: dips in voiced consonants
    vib = (14.0 * np.sin(2 * np.pi * 5.1 * t + r.uniform(0, 6.28))
           + 10.0 * (smooth_random(n, 4.0, r) - 0.5)) / 100.0                 # cents -> semitones
    f = f0 * 2 ** ((st + vib) / 12.0)
    f *= 1 + 0.004 * (smooth_random(n, 60.0, r) - 0.5)                        # jitter
    return f, tracks


# ---------------------------------------------------------------- synthesis
def _resonator(f, fc, bw):
    """|H(f)| of a 2-pole resonator at fc with bandwidth bw, normalised to 1 at DC (cascade formant model)."""
    b2 = (bw / 2.0) ** 2
    return (fc * fc + b2) / np.sqrt(((f - fc) ** 2 + b2) * ((f + fc) ** 2 + b2))


def _tract(f, tracks, idx, bw_scale=1.0):
    g = np.ones_like(f)
    for i, key in enumerate(("F1", "F2", "F3", "F4")):
        g = g * _resonator(f, tracks[key][idx], BW[i] * bw_scale)
    return g


def render_phrase(seed, n_syl, question=False, f0=FRIEND_F0, tilt=1.25, breath=0.06, fmax=7500.0):
    """One phrase of the friend's tongue. Returns (signal, info) where info has the vowel timings for the report."""
    r = rng(seed)
    words = make_words(r, n_syl)
    tr, T = build_timeline(words, r)
    n = samples(T)
    f, tk = pitch_contour(tr, n, r, f0=f0, question=question)
    idx = slice(None)
    # voiced part: harmonics weighted by the moving vocal-tract response
    ph = phase_from_freq(f)
    shimmer = 1 + 0.05 * (smooth_random(n, 25.0, r) - 0.5)
    voiced = np.zeros(n)
    k = 1
    while k * f.min() < fmax:
        fk = k * f
        a = k ** -tilt * _tract(fk, tk, idx) / np.sqrt(1 + (fk / tk["HI"]) ** 4)
        a = np.where(fk < 0.45 * SR, a, 0.0)
        voiced += a * np.sin(k * ph + r.uniform(0, 2 * np.pi))
        k += 1
    voiced *= tk["VA"] * shimmer
    ref = np.sqrt(np.mean(voiced[tk["VA"] > 0.9] ** 2)) if np.any(tk["VA"] > 0.9) else np.std(voiced) + 1e-9
    # aspiration + breath: noise through the same moving formants (wider), pulsed by the glottis while voiced
    ts = np.array([p[0] for p in tr.pts])

    def curve(fr, t):
        sub = {key: np.array([np.interp(t, ts, [p[1][key] for p in tr.pts])]) for key in ("F1", "F2", "F3", "F4")}
        return _tract(fr, sub, 0, bw_scale=1.6) * (1.0 / np.sqrt(1 + (fr / 6000.0) ** 2))

    noise = tv_filter(white(n, r), curve, frame=512)
    noise *= ref / (np.std(noise) + 1e-12)
    glot = 0.55 + 0.45 * np.sin(ph)
    asp = noise * (tk["AS"] + breath * tk["VA"] * glot)
    # fricative and burst events
    ev = np.zeros(n)
    for (t0, d, band, amp, shape) in tr.events:
        m = samples(d)
        z = bp(white(m + samples(0.02), r), band[0], band[1], 2)[:m]
        z /= np.std(z) + 1e-12
        if shape == "burst":
            e = np.exp(-np.arange(m) / (0.003 * SR))
        elif shape == "swell":
            e = env_points(m, [(0, 0), (d * 0.45, 1), (d * 0.85, 0.8), (d, 0)])
        else:
            e = env_points(m, [(0, 0), (d * 0.3, 1), (d * 0.8, 1), (d, 0)])
        mix_at(ev, z * e * amp * ref, t0)
    x = voiced + asp + ev
    x = eq(x, [(240, 0.9, 2.0), (3200, 1.2, -1.5)])        # warm chest, softened presence
    x = lp(x, 8000, 2)
    x = np.concatenate([x, np.zeros(samples(0.2))])
    x = convolve(x, make_ir(0.35, r, rt60=0.25, stereo=False, damp_hz=4500, predelay=0.005, early=4), wet=0.07)
    x = trim_tail(x, -44, T * 0.8, 0.04)
    info = dict(words=words, vowels=[(v, a, b) for v, a, b in tr.vowels], duration=len(x) / SR, question=question,
                tract=tr.tract)
    return x, info


# Phrase variants: (seed, syllables). ~0.22 s per syllable + ~0.27 s of onset/exhale/room: 1 syllable ~0.5 s,
# 4 syllables ~1.1 s. Lengths cover ~0.45-1.15 s so the game can match the line length.
FRIEND_STATEMENTS = [(7101, 1), (7102, 1), (7103, 2), (7104, 2), (7105, 2), (7106, 3), (7107, 3), (7108, 3),
                     (7109, 4), (7110, 4)]
FRIEND_QUESTIONS = [(7201, 2), (7202, 3)]


def friend_phrase(v, question=False):
    seed, n_syl = (FRIEND_QUESTIONS if question else FRIEND_STATEMENTS)[v]
    return render_phrase(seed, n_syl, question=question)


def voice_friend(v):
    """Statement phrase v of the friend (voice_friend_NN)."""
    return friend_phrase(v)[0]


def voice_friend_question(v):
    """Question phrase v of the friend (voice_friend_q_NN): ends in a rise."""
    return friend_phrase(v, question=True)[0]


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
