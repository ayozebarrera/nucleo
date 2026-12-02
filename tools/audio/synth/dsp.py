"""Shared offline DSP for Nucleo's synthesised audio (adapted from The Pilgrim's Penance audio staging synth).

numpy only (no scipy). 44.1 kHz float64 internally, written as 16-bit PCM WAV (or Ogg Vorbis via build.py).
Mono signals are 1-D arrays; stereo signals are (n, 2) arrays.

Filters are applied in the frequency domain (zero-phase magnitude shaping) or,
for time-varying filters, by short-time FFT overlap-add. Loudness is measured
with an ITU-R BS.1770-4 implementation (K-weighting from the standard 48 kHz
biquads, evaluated as a magnitude response).
"""
import math
import wave

import numpy as np

SR = 44100
_KSR = 48000  # the BS.1770 K-weighting biquads are specified at 48 kHz


# ---------------------------------------------------------------- basics
def secs(n):
    return n / SR


def samples(t):
    return int(round(t * SR))


def tvec(dur):
    return np.arange(samples(dur)) / SR


def db(x):
    return 20.0 * math.log10(max(x, 1e-12))


def undb(d):
    return 10.0 ** (d / 20.0)


def rng(seed):
    return np.random.default_rng(seed)


def pad_to(x, n):
    if len(x) >= n:
        return x[:n]
    shape = (n - len(x),) + x.shape[1:]
    return np.concatenate([x, np.zeros(shape)])


def mix_at(buf, x, t, gain=1.0, wrap=False):
    """Add x into buf starting at time t (s). wrap=True folds overflow to the start (loops)."""
    i0 = samples(t)
    n = len(buf)
    if wrap:
        i0 %= n
        idx = (np.arange(len(x)) + i0) % n
        np.add.at(buf, idx, x * gain)
        return buf
    if i0 >= n:
        return buf
    m = min(len(x), n - i0)
    buf[i0:i0 + m] += x[:m] * gain
    return buf


# ---------------------------------------------------------------- envelopes
def env_exp(n, tau_s):
    return np.exp(-np.arange(n) / (tau_s * SR))


def env_ad(n, a_s, d_tau_s):
    a = max(1, samples(a_s))
    e = env_exp(n, d_tau_s)
    ramp = np.ones(n)
    ramp[:min(a, n)] = 0.5 - 0.5 * np.cos(np.pi * np.arange(min(a, n)) / a)
    return ramp * e


def env_ar(n, a_s, r_s):
    """Raised-cosine attack and release over a sustain of 1."""
    e = np.ones(n)
    a = min(max(1, samples(a_s)), n)
    r = min(max(1, samples(r_s)), n)
    e[:a] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    e[n - r:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(r) / r)
    return e


def env_points(n, pts):
    """Piecewise-linear envelope from [(t_s, value), ...]."""
    ts = np.array([p[0] for p in pts]) * SR
    vs = np.array([p[1] for p in pts])
    return np.interp(np.arange(n), ts, vs)


def fade(x, fin_s=0.002, fout_s=0.01):
    x = x.copy()
    n = len(x)
    a = min(samples(fin_s), n)
    r = min(samples(fout_s), n)
    if a > 0:
        w = np.sin(0.5 * np.pi * np.arange(a) / a) ** 2
        x[:a] = (x[:a].T * w).T
    if r > 0:
        w = np.cos(0.5 * np.pi * np.arange(r) / r) ** 2
        x[n - r:] = (x[n - r:].T * w).T
    return x


def smooth_random(n, rate_hz, r, lo=0.0, hi=1.0):
    """Band-limited random control signal (cosine-interpolated random points)."""
    k = max(2, int(n / SR * rate_hz) + 3)
    pts = r.uniform(lo, hi, k)
    pos = np.arange(n) / SR * rate_hz
    i = np.floor(pos).astype(int)
    f = pos - i
    f = 0.5 - 0.5 * np.cos(np.pi * f)
    return pts[i] * (1 - f) + pts[i + 1] * f


# ---------------------------------------------------------------- noise
def white(n, r):
    return r.standard_normal(n)


def shaped_noise(n, r, slope_db_oct=-3.0):
    """Coloured noise: -3 dB/oct = pink, -6 = brown."""
    x = r.standard_normal(n)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1] if n > 1 else 1.0
    X *= (f / 1000.0) ** (slope_db_oct / 6.0206)
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)


# ---------------------------------------------------------------- static filters (FFT)
def _mag_lp(f, fc, order):
    return 1.0 / np.sqrt(1.0 + (f / fc) ** (2 * order))


def _mag_hp(f, fc, order):
    ff = np.maximum(f, 1e-6)
    return 1.0 / np.sqrt(1.0 + (fc / ff) ** (2 * order))


def peak_curve(f, fc, q, gain_db):
    """Smooth log-frequency bell (dB) for EQ / formants."""
    bw_oct = 1.0 / q
    x = np.log2(np.maximum(f, 1.0) / fc) / (bw_oct / 2.0)
    return undb_arr(gain_db * np.exp(-0.5 * x * x * 1.386))


def undb_arr(d):
    return 10.0 ** (d / 20.0)


def fft_filter(x, curve):
    """Apply magnitude curve(freqs)->gain to mono or stereo x (zero-phase)."""
    if x.ndim == 2:
        return np.stack([fft_filter(x[:, c], curve) for c in range(x.shape[1])], axis=1)
    n = len(x)
    nfft = 1 << int(math.ceil(math.log2(max(n, 2) + 4096)))
    X = np.fft.rfft(x, nfft)
    f = np.fft.rfftfreq(nfft, 1 / SR)
    X *= curve(f)
    return np.fft.irfft(X, nfft)[:n]


def lp(x, fc, order=2):
    return fft_filter(x, lambda f: _mag_lp(f, fc, order))


def hp(x, fc, order=2):
    return fft_filter(x, lambda f: _mag_hp(f, fc, order))


def bp(x, lo, hi, order=2):
    return fft_filter(x, lambda f: _mag_hp(f, lo, order) * _mag_lp(f, hi, order))


def eq(x, bands):
    """bands = [(fc, q, gain_db), ...]"""
    def c(f):
        g = np.ones_like(f)
        for fc, q, gd in bands:
            g *= peak_curve(f, fc, q, gd)
        return g
    return fft_filter(x, c)


def formant(x, formants, floor_db=-30.0):
    """Vocal/body formant filter: formants=[(freq, bw_hz, gain_db), ...]."""
    def c(f):
        g = np.full_like(f, undb(floor_db))
        for fc, bw, gd in formants:
            g += undb(gd) / (1.0 + ((f - fc) / (bw / 2.0)) ** 2)
        return g
    return fft_filter(x, c)


# ---------------------------------------------------------------- time-varying filter (STFT OLA)
def tv_filter(x, curve_t, frame=1024):
    """curve_t(freqs, t_seconds) -> gain. sqrt-Hann analysis/synthesis, 50 % overlap."""
    if x.ndim == 2:
        return np.stack([tv_filter(x[:, c], curve_t, frame) for c in range(x.shape[1])], axis=1)
    hop = frame // 2
    n = len(x)
    xp = np.concatenate([np.zeros(frame), x, np.zeros(frame * 2)])
    win = np.sqrt(0.5 - 0.5 * np.cos(2 * np.pi * np.arange(frame) / frame))
    out = np.zeros_like(xp)
    f = np.fft.rfftfreq(frame, 1 / SR)
    for start in range(0, len(xp) - frame, hop):
        seg = xp[start:start + frame] * win
        t = (start + frame / 2 - frame) / SR
        S = np.fft.rfft(seg) * curve_t(f, max(t, 0.0))
        out[start:start + frame] += np.fft.irfft(S, frame) * win
    return out[frame:frame + n]


def sweep_bp(x, lo_pts, hi_pts, order=2):
    """Band-pass whose edges follow [(t, hz), ...] point lists."""
    lt = np.array([p[0] for p in lo_pts]); lv = np.log(np.array([p[1] for p in lo_pts]))
    ht = np.array([p[0] for p in hi_pts]); hv = np.log(np.array([p[1] for p in hi_pts]))

    def c(f, t):
        lo = math.exp(np.interp(t, lt, lv))
        hi = math.exp(np.interp(t, ht, hv))
        return _mag_hp(f, lo, order) * _mag_lp(f, hi, order)
    return tv_filter(x, c)


# ---------------------------------------------------------------- oscillators / models
def phase_from_freq(freq):
    """freq: array of instantaneous Hz -> phase (radians)."""
    return 2 * np.pi * np.cumsum(freq) / SR


def additive(freq, n_harm, amp_fn, r=None, detune_cents=0.0, nyq_guard=0.45):
    """Band-limited additive tone. freq is an array (Hz per sample).
    amp_fn(k) -> amplitude of harmonic k (1-based). Random phases if r given."""
    out = np.zeros(len(freq))
    base_phase = phase_from_freq(freq)
    fmax = float(np.max(freq))
    for k in range(1, n_harm + 1):
        if k * fmax > SR * nyq_guard:
            break
        a = amp_fn(k)
        if a == 0:
            continue
        ph0 = r.uniform(0, 2 * np.pi) if r is not None else 0.0
        dt = 1.0
        if r is not None and detune_cents:
            dt = 2 ** (r.uniform(-detune_cents, detune_cents) / 1200.0)
        out += a * np.sin(base_phase * k * dt + ph0)
    return out


def modal(n, modes, r, strike_noise=0.0, strike_lp=6000.0):
    """Modal resonator bank. modes=[(hz, amp, tau_s), ...]."""
    t = np.arange(n) / SR
    out = np.zeros(n)
    for hz, amp, tau in modes:
        if hz >= SR * 0.45:
            continue
        ph = r.uniform(0, 2 * np.pi)
        out += amp * np.sin(2 * np.pi * hz * t + ph) * np.exp(-t / tau)
    if strike_noise > 0:
        m = min(n, samples(0.012))
        s = np.zeros(n)
        s[:m] = white(m, r) * env_exp(m, 0.0025)
        out += strike_noise * lp(s, strike_lp, 2)
    a = min(n, samples(0.0015))
    out[:a] *= np.linspace(0, 1, a)
    return out


HANDBELL = [(1.0, 1.0, 1.0), (2.0, 0.10, 0.55), (3.0, 0.45, 0.45), (4.07, 0.12, 0.25),
            (5.15, 0.18, 0.18), (6.6, 0.08, 0.12), (8.3, 0.05, 0.08)]
CHURCHBELL = [(0.5, 0.55, 2.2), (1.0, 0.65, 1.3), (1.19, 0.55, 0.9), (1.5, 0.30, 0.7),
              (2.0, 1.0, 0.75), (2.51, 0.35, 0.45), (3.0, 0.22, 0.35), (4.0, 0.12, 0.22),
              (5.33, 0.06, 0.12)]


def bell(f0, dur, r, model=HANDBELL, decay_scale=1.0, strike=0.15, detune_cents=3.0,
         beating_hz=0.0):
    """Struck bell from a partial table [(ratio, amp, tau_rel), ...]; tau scaled by decay_scale.
    Each partial is split into a degenerate pair (beating) for realism."""
    n = samples(dur)
    modes = []
    for ratio, amp, tau in model:
        hz = f0 * ratio * 2 ** (r.uniform(-detune_cents, detune_cents) / 1200)
        beat = beating_hz if beating_hz else r.uniform(0.3, 1.6) * (ratio ** 0.5)
        modes.append((hz, amp * 0.6, tau * decay_scale))
        modes.append((hz + beat, amp * 0.4, tau * decay_scale * 0.92))
    x = modal(n, modes, r, strike_noise=strike, strike_lp=min(12000, f0 * 12))
    return fade(x, 0.0, dur * 0.3)  # never truncate a ringing partial


def metal_click(r, f_lo=2500, f_hi=8000, n_modes=5, tau=0.012, dur=0.06):
    n = samples(dur)
    modes = [(r.uniform(f_lo, f_hi), r.uniform(0.3, 1.0), tau * r.uniform(0.6, 1.5))
             for _ in range(n_modes)]
    return modal(n, modes, r, strike_noise=0.4, strike_lp=10000)


def chain_jingle(dur, r, density=60.0, center=0.5, spread=0.25, f_lo=2200, f_hi=7500):
    """Cluster of chain-link clicks with a gaussian time density around `center` (fraction)."""
    n = samples(dur)
    out = np.zeros(n)
    count = max(3, int(density * dur))
    for _ in range(count):
        t = np.clip(r.normal(center * dur, spread * dur), 0, dur - 0.05)
        c = metal_click(r, f_lo, f_hi, n_modes=r.integers(3, 6), tau=r.uniform(0.006, 0.02))
        mix_at(out, c, t, r.uniform(0.25, 1.0))
    return out


def crackle(dur, r, rate_hz=30.0, lo=800, hi=6000, tau=0.002):
    """Ember / fire crackle: Poisson micro-impulses through a band-pass."""
    n = samples(dur)
    out = np.zeros(n)
    k = r.poisson(rate_hz * dur)
    for _ in range(k):
        i = r.integers(0, max(1, n - 400))
        m = samples(r.uniform(0.002, 0.008))
        burst = white(m, r) * env_exp(m, tau * r.uniform(0.5, 2.0))
        out[i:i + m] += burst[:max(0, min(m, n - i))] * r.uniform(0.2, 1.0) ** 2
    return bp(out, lo, hi, 2)


def membrane(f0, dur, r, drop=1.6, tau=0.35, slap=0.4):
    """Frame drum: pitch-dropping fundamental + circular-membrane modes + skin slap."""
    n = samples(dur)
    t = np.arange(n) / SR
    fcurve = f0 * (1 + (drop - 1) * np.exp(-t / 0.04))
    ph = phase_from_freq(fcurve)
    out = np.sin(ph) * np.exp(-t / tau)
    for ratio, amp, tr in [(1.59, 0.45, 0.35), (2.14, 0.30, 0.25), (2.30, 0.22, 0.2),
                           (2.65, 0.15, 0.15), (2.92, 0.1, 0.12)]:
        out += amp * np.sin(ph * ratio + r.uniform(0, 6.28)) * np.exp(-t / (tau * tr))
    m = min(n, samples(0.03))
    s = np.zeros(n)
    s[:m] = white(m, r) * env_exp(m, 0.006)
    out += slap * bp(s, 150, 1800, 2)
    return fade(out, 0.001, 0.02)


# ---------------------------------------------------------------- instruments
def bowed(freq_hz, dur, r, voices=3, vib_rate=5.0, vib_cents=12.0, attack=0.12, release=0.25,
          bright=1.0, body=None, bow_noise=0.03, detune=6.0):
    """Bowed string section: per-voice saw-like additive tone with vibrato, bow noise, body formants."""
    n = samples(dur)
    out = np.zeros(n)
    t = np.arange(n) / SR
    for v in range(voices):
        cents = r.uniform(-detune, detune)
        vr = vib_rate * r.uniform(0.85, 1.15)
        vib_depth = np.clip(t / 0.35, 0, 1) * vib_cents
        f = freq_hz * 2 ** ((cents + vib_depth * np.sin(2 * np.pi * vr * t + r.uniform(0, 6.28))) / 1200)
        f = f * (1 + 0.0015 * (smooth_random(n, 3, r) - 0.5))
        out += additive(f, 48, lambda k: (1.0 / k) * (1.0 if k == 1 else bright ** (k / 8.0)), r)
    out /= voices
    noise = bp(white(n, r), freq_hz * 2, min(9000, freq_hz * 20), 1) * bow_noise
    out += noise * smooth_random(n, 6, r, 0.5, 1.0)
    body = body or [(280, 160, 4), (520, 260, 2), (1100, 500, 3), (2600, 1200, -2)]
    out = formant(out, body, floor_db=-6)
    out *= env_ar(n, attack, release)
    return out


def hurdy_gurdy(freq_hz, dur, r, drones=(1.0, 1.5, 0.5), buzz_pattern=None, buzz_gain=0.35,
                bpm=60.0):
    """Hurdy-gurdy: wheel-bowed nasal drone strings + trompette buzz on given beat positions."""
    n = samples(dur)
    t = np.arange(n) / SR
    out = np.zeros(n)
    wheel = 1 + 0.06 * np.sin(2 * np.pi * 2.3 * t) + 0.04 * (smooth_random(n, 4, r) - 0.5)
    for i, ratio in enumerate(drones):
        f = freq_hz * ratio * 2 ** (r.uniform(-3, 3) / 1200) * (1 + 0.001 * (smooth_random(n, 2, r) - 0.5))
        tone = additive(f, 60, lambda k: (1.0 / k ** 0.85), r)
        out += tone * (1.0 if i == 0 else 0.6)
    out *= wheel
    out = formant(out, [(420, 220, 6), (1150, 300, 8), (2400, 600, 5), (3600, 900, 1)], floor_db=-10)
    out += 0.02 * bp(white(n, r), 2000, 7000, 2) * wheel
    if buzz_pattern:
        beat = 60.0 / bpm
        buzz = np.zeros(n)
        f = np.full(n, freq_hz * 2.0)
        raw = additive(f, 80, lambda k: 1.0 / k ** 0.5, r)
        raw = np.sign(raw) * np.abs(raw) ** 0.5
        for pos, length in buzz_pattern:
            i0 = samples(pos * beat)
            m = samples(length * beat)
            if i0 >= n:
                continue
            m = min(m, n - i0)
            e = env_ar(m, 0.008, 0.06)
            rattle = 0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 34 * np.arange(m) / SR))
            buzz[i0:i0 + m] += raw[i0:i0 + m] * e * rattle
        out += buzz_gain * bp(buzz, 600, 6000, 2)
    return out


VOWELS = {
    "ah": [(730, 90, 0), (1090, 110, -5), (2440, 160, -16), (3400, 250, -24)],
    "oh": [(500, 80, 0), (850, 100, -7), (2500, 160, -20), (3300, 250, -26)],
    "oo": [(320, 70, 0), (800, 100, -10), (2300, 160, -24), (3200, 250, -30)],
    "uh": [(600, 90, 0), (1150, 110, -6), (2500, 160, -18), (3300, 250, -26)],
    "eh": [(530, 80, 0), (1840, 120, -8), (2480, 160, -14), (3400, 250, -22)],
    "mm": [(280, 60, 0), (1000, 200, -26), (2200, 300, -34), (3200, 300, -40)],
}


def choir(freq_hz, dur, r, vowel="ah", voices=4, attack=0.6, release=0.8, breath=0.04,
          vib_rate=5.2, vib_cents=18.0):
    """Choir vowel: glottal-ish additive sources, detuned voices, formant envelope, breath."""
    n = samples(dur)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for v in range(voices):
        cents = r.uniform(-9, 9)
        vd = np.clip(t / 0.8, 0, 1) * vib_cents * r.uniform(0.7, 1.2)
        f = freq_hz * 2 ** ((cents + vd * np.sin(2 * np.pi * vib_rate * r.uniform(0.9, 1.1) * t
                                                + r.uniform(0, 6.28))) / 1200)
        f *= 1 + 0.003 * (smooth_random(n, 4, r) - 0.5)
        out += additive(f, 40, lambda k: 1.0 / k ** 1.1, r) * smooth_random(n, 1.5, r, 0.8, 1.0)
    out /= voices
    out += breath * white(n, r) * 6
    fm = [(fc * r.uniform(0.97, 1.03), bw, g) for fc, bw, g in VOWELS[vowel]]
    out = formant(out, fm, floor_db=-42)
    out *= env_ar(n, attack, release)
    return out


# ---------------------------------------------------------------- space
def make_ir(dur, r, rt60=1.8, stereo=True, damp_hz=4500, predelay=0.012, early=8, bright_rt=0.5):
    """Synthetic room IR: early taps + exponentially decaying noise whose highs decay faster."""
    n = samples(dur)
    ch = 2 if stereo else 1
    out = np.zeros((n, ch))
    t = np.arange(n) / SR
    for c in range(ch):
        lo = shaped_noise(n, r, -1.5) * np.exp(-6.91 * t / rt60)
        hi = hp(white(n, r), damp_hz, 2) * np.exp(-6.91 * t / (rt60 * bright_rt))
        tail = lp(lo, damp_hz, 1) + 0.5 * hi
        ramp = np.clip((t - predelay) / 0.03, 0, 1)
        out[:, c] = tail * ramp * 0.25
        for _ in range(early):
            i = samples(predelay + r.uniform(0.002, 0.06))
            if i < n:
                out[i, c] += r.uniform(0.2, 0.6) * r.choice([-1, 1])
    out /= np.sqrt(np.sum(out ** 2, axis=0, keepdims=True)) + 1e-12
    return out if stereo else out[:, 0]


def convolve(x, ir, wet=0.3, dry=1.0, circular=False):
    """FFT convolution. x mono or stereo; ir mono or stereo. circular=True for seamless loops."""
    if x.ndim == 1 and ir.ndim == 2:
        x = np.stack([x, x], axis=1)
    if x.ndim == 2 and ir.ndim == 1:
        ir = np.stack([ir, ir], axis=1)
    n = len(x)
    if circular:
        nfft = n
        if len(ir) > n:
            ir = ir[:n]
    else:
        nfft = 1 << int(math.ceil(math.log2(n + len(ir))))

    def conv1(a, b):
        A = np.fft.rfft(a, nfft)
        B = np.fft.rfft(b, nfft)
        return np.fft.irfft(A * B, nfft)

    if x.ndim == 1:
        w = conv1(x, ir)
        y = np.zeros(max(n, len(w)) if not circular else n)
        y[:n] += dry * x
        y[:len(w)] += wet * w[:len(y)]
        return y
    outs = []
    for c in range(2):
        w = conv1(x[:, c], ir[:, c])
        y = np.zeros(n if circular else len(w))
        y[:n] += dry * x[:, c]
        y += wet * w[:len(y)]
        outs.append(y)
    return np.stack(outs, axis=1)


def trim_tail(x, thresh_db=-70.0, min_len_s=0.05, fade_s=0.03):
    """Trim trailing silence below thresh (relative to peak) and fade the end."""
    mono = np.abs(x) if x.ndim == 1 else np.max(np.abs(x), axis=1)
    pk = mono.max() + 1e-12
    above = np.where(mono > pk * undb(thresh_db))[0]
    end = max(samples(min_len_s), (above[-1] + 1) if len(above) else len(x))
    y = x[:min(len(x), end + samples(fade_s))]
    return fade(y, 0.0005, fade_s)


def pan(x, p):
    """Equal-power pan of mono x, p in [-1, 1]."""
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], axis=1)


def loop_crossfade(x, loop_len_s, xfade_s):
    """x must be at least loop_len + xfade long. Returns a seamless loop of loop_len."""
    L = samples(loop_len_s)
    X = samples(xfade_s)
    y = x[:L].copy()
    w = np.linspace(0, 1, X)
    win = np.sin(0.5 * np.pi * w)
    wout = np.cos(0.5 * np.pi * w)
    if x.ndim == 2:
        win = win[:, None]; wout = wout[:, None]
    y[:X] = x[:X] * win + x[L:L + X] * wout
    return y


# ---------------------------------------------------------------- loudness (BS.1770-4)
_K1_B = [1.53512485958697, -2.69169618940638, 1.19839281085285]
_K1_A = [1.0, -1.69065929318241, 0.73248077421585]
_K2_B = [1.0, -2.0, 1.0]
_K2_A = [1.0, -1.99004745483398, 0.99007225036621]


def _biquad_mag(b, a, f):
    w = 2 * np.pi * np.minimum(f, _KSR / 2) / _KSR
    z = np.exp(-1j * w)
    num = b[0] + b[1] * z + b[2] * z * z
    den = a[0] + a[1] * z + a[2] * z * z
    return np.abs(num / den)


def k_weight(x):
    return fft_filter(x, lambda f: _biquad_mag(_K1_B, _K1_A, f) * _biquad_mag(_K2_B, _K2_A, f))


def _block_powers(x, block_s=0.4, hop_s=0.1):
    if x.ndim == 1:
        x = x[:, None]
    y = k_weight(x)
    sq = np.sum(y ** 2, axis=1)  # L+R weights 1.0
    B = samples(block_s); H = samples(hop_s)
    if len(sq) < B:
        sq = pad_to(sq, B)
    cs = np.concatenate([[0.0], np.cumsum(sq)])
    starts = np.arange(0, len(sq) - B + 1, H)
    return (cs[starts + B] - cs[starts]) / B


def lufs_integrated(x):
    p = _block_powers(x, 0.4, 0.1)
    l = -0.691 + 10 * np.log10(p + 1e-20)
    g = p[l > -70]
    if len(g) == 0:
        return -99.0
    rel = -0.691 + 10 * np.log10(np.mean(g)) - 10
    g2 = p[(l > -70) & (l > rel)]
    if len(g2) == 0:
        return -99.0
    return float(-0.691 + 10 * np.log10(np.mean(g2)))


def lufs_momentary_max(x):
    """Max 400 ms momentary loudness; clip padded with 400 ms silence each side (10 ms hop)."""
    padn = samples(0.4)
    shape = (padn,) + x.shape[1:]
    xp = np.concatenate([np.zeros(shape), x, np.zeros(shape)])
    p = _block_powers(xp, 0.4, 0.01)
    return float(-0.691 + 10 * np.log10(p.max() + 1e-20))


def true_peak_db(x):
    """4x oversampled peak (FFT interpolation)."""
    if x.ndim == 1:
        x = x[:, None]
    pk = 0.0
    for c in range(x.shape[1]):
        a = x[:, c]
        n = len(a)
        A = np.fft.rfft(a)
        up = np.fft.irfft(A, 4 * n) * 4
        pk = max(pk, float(np.max(np.abs(up))), float(np.max(np.abs(a))))
    return db(pk)


def normalise(x, target, mode="momentary", ceiling_dbtp=-1.0):
    """Gain x so its loudness hits target LUFS; back off if true peak would exceed ceiling.
    Returns (y, measured_after, true_peak, note)."""
    meas = lufs_momentary_max(x) if mode == "momentary" else lufs_integrated(x)
    g = undb(target - meas)
    y = x * g
    tp = true_peak_db(y)
    note = ""
    if tp > ceiling_dbtp:
        back = ceiling_dbtp - tp
        y = y * undb(back)
        note = f"peak-limited {back:+.1f} dB"
    after = lufs_momentary_max(y) if mode == "momentary" else lufs_integrated(y)
    return y, after, true_peak_db(y), note


# ---------------------------------------------------------------- io
def write_wav(path, x, bits=16, seed=0, sr=None):
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        x = x[:, None]
    ch = x.shape[1]
    scale = 2 ** (bits - 1) - 1
    r = np.random.default_rng(seed)
    d = (r.uniform(-0.5, 0.5, x.shape) + r.uniform(-0.5, 0.5, x.shape))  # TPDF dither (1 LSB)
    q = np.clip(np.round(x * scale + d), -scale - 1, scale).astype(np.int32)
    if bits == 24:
        b = q.astype("<i4").view(np.uint8).reshape(-1, 4)[:, :3].tobytes()
    else:
        b = q.astype("<i2").tobytes()
    with wave.open(path, "wb") as w:
        w.setnchannels(ch)
        w.setsampwidth(bits // 8)
        w.setframerate(sr or SR)
        w.writeframes(b)
