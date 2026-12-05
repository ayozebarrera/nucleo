"""Nucleo trailer music (tools/press/trailer.sh, act 2 and the title): an action cue built from the game's own palette
(stone drums and taikos, bowed strings, choir, lithophone, the magenta bell) and THE MOTIF of theme_grieta (A - E - D - B,
onsets 0, 1, 2, 4 beats) restated loud. 120 BPM (a beat is exactly 15 frames at 30 fps), 4/4, D major family
(Bm - G - D - A, one chord per bar). Not a loop: a one-off, rendered start to end. All synthesised by code (dsp.py):
no samples, no generative AI.

Structure (bars of 2 s, counted from 1 at the start of act 2; the trailer's shots are cut to this grid):
  1-4    pulse: kick on every beat, bass ostinato in eighths, low strings; the motif on lithophone and strings (bar 1)
  5-8    + taikos on 1 and 3, shaker sixteenths; the motif an octave up (bar 5)                     (zones)
  9-12   + stone snare on 2 and 4, choir pad; the motif on strings and choir (bar 9)
  13-14  + taikos in eighths, tom-toms in sixteenths through bar 14                                 (abilities)
  15     a breath: bass, kick and string tremolo only                                               (traces)
  16     riser on the first half (noise sweep, rising tone, accelerating toms), a half-bar of silence
  17-24  climax: everything, an orchestra hit (strings + choir stab + metal) on every downbeat, taikos in eighths,
         tom runs in bars 20 and 24, the motif fortissimo on strings, choir and low octaves (bars 17, 21)   (bosses)
  25-27  peak: the hopeful answer (A - E - D - F#) and the motif, sixteenth toms all through bar 27  (the world wakes)
  28.1   the final hit, cut dead after ~0.3 s (no orchestra tail); under it only a low, neutral sound: the planet's core
         humming on a low D with a very slow lub-dub, about 22 dB under the music, dropping fast then dying away over ~5 s.

  trailer_theme - 54 s of music + the hit and the 5 s hum = 59 s, stereo.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_ar, env_points, mix_at, bell,
                 membrane, bowed, choir, make_ir, convolve, pan, additive, metal_click, smooth_random, CHURCHBELL)
from gen_sfx import LITHO, MOTIF, mf
import gen_music as GM

BPM = 120.0
BEAT = 60.0 / BPM
BAR = 4 * BEAT
BARS = 27                 # bars of music before the hit
HIT = BARS * BAR          # the final hit (54 s)
TAIL = 5.0                # the hum after it
ANSWER = (69, 76, 74, 78)
CHORDS = [(47, (59, 62, 66)), (43, (59, 62, 67)), (38, (57, 62, 66)), (45, (57, 61, 64))]  # Bm G D A


def t_of(bar, beat=0.0):
    """Start time of 1-based <bar> plus <beat> beats."""
    return (bar - 1) * BAR + beat * BEAT


def _tom(f, r):
    return membrane(f, 0.5, r, drop=1.35, tau=0.16, slap=0.6)


def _shaker(r):
    n = samples(0.08)
    return hp(white(n, r), 6000) * env_exp(n, 0.018)


def _metal(r):
    x = bell(mf(50), 1.2, r, model=CHURCHBELL, decay_scale=0.35, strike=0.5)
    c = metal_click(r, 2000, 9000, 6, 0.03, 0.2)
    x[: len(c)] += c
    return x


def _stab(root, upper, r, dur=0.45):
    """Orchestra hit: a short bright string chord, a choir 'ah' and a low octave, all with a fast attack."""
    n = samples(dur)
    out = np.zeros((n, 2))
    for i, m in enumerate(upper):
        s = bowed(mf(m), dur, r, voices=3, attack=0.01, release=0.12, vib_cents=0, bright=1.25, bow_noise=0.05)
        out += pan(s, (-0.5, 0.0, 0.5)[i]) * 0.35
    out += pan(bowed(mf(root), dur, r, voices=3, attack=0.01, release=0.12, vib_cents=0, bright=1.2), 0.0) * 0.5
    out += pan(choir(mf(upper[1]), dur, r, vowel="ah", voices=6, attack=0.02, release=0.15), 0.0) * 0.4
    return out


def _riser(dur, r):
    n = samples(dur)
    t = np.arange(n) / SR
    k = (t / dur) ** 2
    noise = bp(white(n, r), 300, 9000) * (0.05 + 0.6 * k)
    tone = additive(mf(50) * 2 ** (2.0 * k), 8, lambda h: 1.0 / h, r) * (0.05 + 0.35 * k)
    return pan(noise + tone, 0.0)


def _hum(dur, r):
    """The core's low hum: a soft D (36.7 Hz and its octave), a faint breath of low wind, a very slow lub-dub."""
    n = samples(dur)
    t = np.arange(n) / SR
    out = np.sin(2 * np.pi * mf(26) * t) * 0.6 + np.sin(2 * np.pi * mf(38) * t + 0.4) * 0.35
    out += additive(np.full(n, mf(38)), 5, lambda h: 0.4 / h ** 2, r) * 0.4
    out += lp(shaped_noise(n, r, -6), 220) * 0.25
    for b0 in (0.6, 2.9):  # two slow heartbeats (lub-dub), the second softer
        for off, g in ((0.0, 1.0), (0.28, 0.6)):
            mix_at(out, membrane(42, 1.2, r, drop=1.2, tau=0.35, slap=0.0) * 0.5 * g * (1.0 if b0 < 1 else 0.55), b0 + off)
    env = env_points(n, [(0.0, 1.0), (0.5, 0.45), (1.5, 0.3), (dur, 0.0)])
    return pan(out * env, 0.0)


def trailer_theme():
    r = rng(9100)
    L = HIT + TAIL
    music = np.zeros((samples(HIT + 1.0), 2))
    drums = np.zeros_like(music)

    def level(bar):  # 0 pulse, 1 zones, 2 build, 3 abilities, 4 breath, 5 riser, 6 climax, 7 peak
        return (0 if bar <= 4 else 1 if bar <= 8 else 2 if bar <= 12 else 3 if bar <= 14 else 4 if bar == 15
                else 5 if bar == 16 else 6 if bar <= 24 else 7)

    kick, taiko, snare = GM._kick(r), GM._taiko(r), GM._stone_snare(r)
    toms = [_tom(f, r) for f in (150, 120, 96, 78)]
    for bar in range(1, BARS + 1):
        lv = level(bar)
        root, upper = CHORDS[(bar - 1) % 4]
        t0 = t_of(bar)
        half = bar == 16
        # ---- harmony
        if lv not in (5,):
            strings = bowed(mf(root), BAR + 0.3, r, voices=3, attack=0.05, release=0.25, vib_cents=6, bright=0.9 + 0.05 * min(lv, 6))
            mix_at(music, pan(strings, -0.15) * (0.25 + 0.03 * lv), t0)
            if lv >= 1:
                for i, m in enumerate(upper):
                    s = bowed(mf(m), BAR + 0.3, r, voices=2, attack=0.08, release=0.3, vib_cents=8, bright=0.8)
                    mix_at(music, pan(s, (-0.5, 0.05, 0.5)[i]) * (0.08 + 0.015 * lv), t0)
            if lv in (2, 3, 6, 7):
                mix_at(music, pan(choir(mf(upper[1]), BAR + 0.4, r, vowel="ah", voices=5, attack=0.3, release=0.4), 0.2)
                       * (0.12 if lv < 6 else 0.2), t0)
        # ---- bass ostinato in eighths: root, root, octave, root ...
        if lv != 5:
            for e in range(8):
                m = root - 12 + (12 if e in (2, 6) else 0)
                b = bowed(mf(m), BEAT / 2 * 0.95, r, voices=2, attack=0.005, release=0.04, vib_cents=0, bright=1.1, bow_noise=0.02)
                mix_at(music, pan(b, 0.0) * (0.22 if lv < 6 else 0.3) * (1.15 if e % 2 == 0 else 0.85), t0 + e * BEAT / 2)
        # ---- drums
        if lv != 5:
            for q in range(4):
                mix_at(drums, pan(kick, 0.0) * (0.55 if lv < 6 else 0.7), t0 + q * BEAT)
        if lv >= 1 and lv != 4 and lv != 5:
            steps = (0, 2) if lv < 3 else range(0, 8)
            for s in steps:
                tt = t0 + (s * BEAT if lv < 3 else s * BEAT / 2)
                mix_at(drums, pan(taiko, (-0.2, 0.2)[int(s) % 2]) * (0.5 if lv < 6 else 0.6) * (1.0 if int(s) % 2 == 0 else 0.7), tt)
            for s in range(16):
                mix_at(drums, pan(_shaker(r), 0.4) * (0.10 if s % 4 == 0 else 0.06), t0 + s * BEAT / 4)
        if lv >= 2 and lv not in (4, 5):
            for q in (1, 3):
                mix_at(drums, pan(snare, 0.1) * (0.4 if lv < 6 else 0.5), t0 + q * BEAT)
        roll = bar == 14 or bar == 27 or (lv == 6 and bar % 4 == 0)
        if roll:
            for s in range(16):
                g = 0.25 + 0.45 * s / 15
                mix_at(drums, pan(toms[min(3, s // 4)], (-0.6 + 1.2 * s / 15)) * g, t0 + s * BEAT / 4)
        if lv == 4:  # the breath: string tremolo
            trem = bowed(mf(upper[0] + 12), BAR, r, voices=4, attack=0.3, release=0.2, vib_cents=4, bright=1.0)
            trem *= (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 8 * np.arange(len(trem)) / SR)))
            mix_at(music, pan(trem, 0.3) * 0.12, t0)
        if half:  # riser through the first half, then a half-bar of silence
            mix_at(music, _riser(BAR / 2, r) * 0.6, t0)
            for s in range(8):
                tt = t0 + (BAR / 2) * (1 - (1 - s / 8) ** 1.6)
                mix_at(drums, pan(toms[3 - s // 2], 0.0) * (0.3 + 0.08 * s), tt)
        if lv >= 6:  # orchestra hit on every downbeat
            mix_at(music, _stab(root, [m + 12 for m in upper], r) * 0.55, t0)
            mix_at(drums, pan(_metal(r), 0.25) * 0.18, t0)
    # ---- the motif, restated louder each time
    lit = lambda f, rr: GM.litho(f, 2.5, rr, decay=1.0)
    strings_hi = lambda f, rr: bowed(f, 1.6, rr, voices=4, attack=0.03, release=0.5, vib_cents=10, bright=1.1)
    low8 = lambda f, rr: bowed(f / 2, 1.6, rr, voices=3, attack=0.03, release=0.5, vib_cents=6, bright=1.2)
    ch = lambda f, rr: choir(f, 1.6, rr, vowel="ah", voices=6, attack=0.06, release=0.5)
    GM._place_motif(music, MOTIF, t_of(1), BEAT, r, lit, 0.5, -0.2)
    GM._place_motif(music, MOTIF, t_of(1), BEAT, r, strings_hi, 0.18, 0.2)
    GM._place_motif(music, [m + 12 for m in MOTIF], t_of(5), BEAT, r, strings_hi, 0.2, 0.0)
    GM._place_motif(music, MOTIF, t_of(9), BEAT, r, strings_hi, 0.24, -0.1)
    GM._place_motif(music, MOTIF, t_of(9), BEAT, r, ch, 0.16, 0.2)
    for b in (17, 21):
        GM._place_motif(music, MOTIF, t_of(b), BEAT, r, strings_hi, 0.32, -0.1)
        GM._place_motif(music, MOTIF, t_of(b), BEAT, r, ch, 0.22, 0.15)
        GM._place_motif(music, MOTIF, t_of(b), BEAT, r, low8, 0.3, 0.0)
    GM._place_motif(music, ANSWER, t_of(25), BEAT, r, strings_hi, 0.36, -0.1)
    GM._place_motif(music, ANSWER, t_of(25), BEAT, r, ch, 0.26, 0.15)
    GM._place_motif(music, ANSWER, t_of(25), BEAT, r, low8, 0.32, 0.0)
    GM._place_motif(music, [m + 12 for m in MOTIF], t_of(26, 2), BEAT, r, strings_hi, 0.3, 0.0)
    # ---- the final hit (no tail): taikos, a sub drop, a stab and the metal
    hit = np.zeros((samples(1.0), 2))
    for _ in range(3):
        mix_at(hit, pan(GM._taiko(r), r.uniform(-0.3, 0.3)) * 0.6, r.uniform(0, 0.01))
    mix_at(hit, pan(kick, 0.0) * 0.9, 0.0)
    n = samples(1.0)
    tt = np.arange(n) / SR
    mix_at(hit, pan(np.sin(2 * np.pi * (60 * np.exp(-tt / 0.25) + 30) * tt) * env_exp(n, 0.4), 0.0) * 0.8, 0.0)
    mix_at(hit, _stab(38, (62, 66, 69), r, 0.5) * 0.8, 0.0)
    mix_at(hit, pan(_metal(r), 0.0) * 0.35, 0.0)
    # room on the music, not on the hit; everything stops dead ~0.3 s after the hit
    ir = make_ir(2.2, r, rt60=1.6, stereo=True, damp_hz=5000)
    wet = convolve(music, ir, wet=0.25, circular=False)[: len(music)]
    dr = convolve(drums, make_ir(1.0, r, rt60=0.7, stereo=True, damp_hz=6000), wet=0.18, circular=False)[: len(drums)]
    out = np.zeros((samples(L), 2))
    m = min(len(out), len(wet))
    out[:m] += wet[:m] + dr[:m]
    h0 = samples(HIT)
    out[h0:] = 0.0                               # the music stops on the hit's frame
    mix_at(out, hit, HIT)
    gate = np.ones(len(out))
    g0, g1 = samples(HIT + 0.28), samples(HIT + 0.34)
    gate[g0:g1] = np.linspace(1, 0, g1 - g0)
    gate[g1:] = 0.0
    out *= gate[:, None]                         # cut dead: no orchestra tail
    # level the music before the hum goes in under it
    peak = np.max(np.abs(out)) + 1e-9
    out *= 0.89 / peak
    rms = np.sqrt(np.mean(out[: h0] ** 2))
    hum = _hum(TAIL + 0.3, r)
    hum *= (rms * 10 ** (-22 / 20)) / (np.sqrt(np.mean(hum[: samples(1.0)] ** 2)) + 1e-9)
    mix_at(out, hum, HIT + 0.02)
    return out


if __name__ == "__main__":
    import sys
    from dsp import write_wav
    x = trailer_theme()
    write_wav(sys.argv[1] if len(sys.argv) > 1 else "trailer_theme.wav", x)
    print(f"trailer_theme: {len(x) / SR:.2f} s")
