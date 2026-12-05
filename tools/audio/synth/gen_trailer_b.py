"""Nucleo trailer music B (tools/press/trailer.sh, act 2 and the title): a dark, driving action cue, different in kind from
gen_trailer.py. 150 BPM (a beat is exactly 12 frames at 30 fps, a bar 1.6 s), D minor, i - VI - III - VII (Dm Bb F C),
one chord per bar. Less melody, more push: spiccato strings in sixteenths from the first bar, low synthesised brass
(horns and trombones) with a short heroic call of four notes (D - A - C - D, onsets 0, 3/4, 1 1/2, 2 beats), syncopated
taikos, low "braam" hits at the section changes, a sustained "aah" choir in the climax, risers and whooshes into every
claim. All synthesised by code (dsp.py): no samples, no generative AI.

Bars (counted from 1 at the start of act 2; the trailer's shots are cut to this grid):
  1-2    strings and kick; braam on 1
  3-10   + taikos (syncopated), the call on trombones every 4 bars                        (zones, the map)
  11-18  braam; + snare, kick on every beat, the call on horns an octave up, tom fills    (abilities, inventory)
  19     the breath: strings alone, softer
  20     riser and whoosh; its last beat is silent (the drop)                             (traces)
  21-30  braam; everything: choir, taikos in sixteenths on fills, the call doubled         (bosses)
  31-34  braam; the call on choir and brass at the top, toms all through bar 34            (the world wakes)
  35     the final hit (54.4 s): braam, taikos, cymbal, a timpani ring. The music does not stop dead: it falls fast but
         audibly (about 2 s of reverb and drums ringing), and under it the core's low hum takes over, sinking slowly for
         8 s with one last soft heartbeat.

  trailer_theme_b - 62.6 s, stereo.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_ar, env_points, mix_at, membrane,
                 choir, make_ir, convolve, pan, additive, smooth_random, write_wav)
from gen_sfx import mf
import gen_music as GM

BPM = 150.0
BEAT = 60.0 / BPM
BAR = 4 * BEAT
S16 = BEAT / 4
HIT_BAR = 35
HIT = (HIT_BAR - 1) * BAR      # 54.4 s
TAIL = 8.2
CHORDS = [(50, (62, 65, 69)), (46, (62, 65, 70)), (53, (60, 65, 69)), (48, (60, 64, 67))]  # Dm Bb F C (root, upper)
CALL = ((0, 0.0, 1.0), (7, 0.75, 0.9), (10, 1.5, 0.8), (12, 2.0, 2.2))                    # (semitones, beat, length)


def t_of(bar, beat=0.0):
    return (bar - 1) * BAR + beat * BEAT


_cache = {}


def spic(m, r):
    """A short spiccato string note (two detuned saw voices, fast decay, a little bow noise). Cached per pitch."""
    if m in _cache:
        return _cache[m]
    f = mf(m)
    n = samples(0.16)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for c in (-5.0, 5.0):
        ff = f * 2 ** (c / 1200)
        for k in range(1, 24):
            if k * ff > SR * 0.45:
                break
            out += np.sin(2 * np.pi * k * ff * t + r.uniform(0, 6.28)) / k * np.exp(-t * (6 + 1.2 * k))
    out += bp(white(n, r), 1500, 6000) * env_exp(n, 0.01) * 0.25
    out[: samples(0.004)] *= np.linspace(0, 1, samples(0.004))
    _cache[m] = out * 0.5
    return _cache[m]


def brass(f, dur, r, bright=1.0, attack=0.07, release=0.18, growl=0.0):
    """Synthesised brass: a saw whose upper harmonics open with the swell (the lips buzzing harder), a slow vibrato."""
    n = samples(dur)
    t = np.arange(n) / SR
    env = env_ar(n, attack, release)
    open_ = 2.0 + 14.0 * bright * np.clip(t / (attack * 2.5), 0, 1) ** 0.7
    vib = 1 + 0.003 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    out = np.zeros(n)
    for k in range(1, 40):
        if k * f > SR * 0.45:
            break
        out += np.sin(k * ph + r.uniform(0, 6.28)) / k * np.exp(-((k - 1) / open_) ** 2)
    if growl > 0:
        out = np.tanh(out * (1 + 3 * growl)) / (1 + growl)
    return out * env


def braam(r, dur=2.6, root=26):
    """The trailer 'braam': a low brass cluster (root, octave, fifth), overdriven, swelling open, a sub under it."""
    n = samples(dur)
    out = np.zeros(n)
    for m, g in ((root, 1.0), (root + 12, 0.8), (root + 19, 0.6), (root + 24, 0.4)):
        for c in (-8.0, 0.0, 8.0):
            out += brass(mf(m) * 2 ** (c / 1200), dur, r, bright=1.4, attack=0.05, release=1.2, growl=0.8) * g / 3
    t = np.arange(n) / SR
    out += np.sin(2 * np.pi * mf(root) * t) * env_exp(n, 1.2) * 0.8
    return lp(np.tanh(out * 1.6), 2600)


def whoosh(dur, r):
    """A noise sweep rising into the next downbeat (it ends exactly at dur)."""
    n = samples(dur)
    t = np.arange(n) / SR
    k = (t / dur) ** 2
    x = white(n, r)
    lo = bp(x, 200, 900) * (1 - k)
    hi = bp(x, 1500, 8000) * k
    return (lo + hi) * (0.05 + 0.95 * k ** 1.5)


def riser(dur, r):
    n = samples(dur)
    t = np.arange(n) / SR
    k = t / dur
    tone = sum(np.sin(2 * np.pi * np.cumsum(mf(m) * 2 ** (2.0 * k ** 2)) / SR) for m in (50, 57, 62)) / 3
    return (tone * 0.6 + bp(white(n, r), 400, 9000) * k * 0.6) * (0.05 + 0.95 * k ** 2)


def cymbal(r, dur=3.0):
    n = samples(dur)
    return hp(white(n, r), 3500) * env_exp(n, 0.9) * 0.6


def hum(dur, r):
    """The core's low hum: a soft low D and its octave, a breath of deep wind, sinking slowly to nothing; one last soft
    heartbeat (lub-dub) near the end."""
    n = samples(dur)
    t = np.arange(n) / SR
    drift = 1 - 0.03 * t / dur                                    # sinks a little in pitch as it fades
    out = np.sin(2 * np.pi * np.cumsum(mf(26) * drift) / SR) * 0.6
    out += np.sin(2 * np.pi * np.cumsum(mf(38) * drift) / SR) * 0.3
    out += lp(shaped_noise(n, r, -6), 200) * 0.3 * smooth_random(n, 0.4, r, 0.6, 1.0)
    for off, g in ((5.4, 1.0), (5.68, 0.6)):
        mix_at(out, membrane(42, 1.2, r, drop=1.2, tau=0.35, slap=0.0) * 0.45 * g, off)
    env = env_points(n, [(0.0, 0.0), (0.15, 1.0), (1.5, 0.7), (dur * 0.75, 0.35), (dur, 0.0)])
    return pan(out * env, 0.0)


def level(bar):
    return ("intro" if bar <= 2 else "zones" if bar <= 10 else "abil" if bar <= 18 else "breath" if bar == 19
            else "riser" if bar == 20 else "boss" if bar <= 30 else "peak")


def trailer_theme_b():
    r = rng(9300)
    music = np.zeros((samples(HIT + 1.0), 2))
    drums = np.zeros_like(music)
    kick, taiko, snare = GM._kick(r), GM._taiko(r), GM._stone_snare(r)
    toms = [membrane(f, 0.6, r, drop=1.35, tau=0.18, slap=0.7) for f in (160, 125, 98, 76)]
    taiko_pat = (0, 3, 6, 8, 11, 12, 14)                     # syncopated, in sixteenths
    for bar in range(1, HIT_BAR):
        lv = level(bar)
        root, upper = CHORDS[(bar - 1) % 4]
        t0 = t_of(bar)
        last_beat_silent = bar == 20
        # ---- spiccato ostinato: root, root, fifth, root, octave, root, fifth, root (x2), two octaves
        if lv != "riser":
            pat = (0, 0, 7, 0, 12, 0, 7, 0, 0, 0, 7, 0, 12, 7, 3, 0)
            g = {"intro": 0.30, "zones": 0.30, "abil": 0.34, "breath": 0.22, "boss": 0.38, "peak": 0.4}[lv]
            for s, iv in enumerate(pat):
                acc = 1.25 if s % 4 == 0 else 1.0
                iv = iv + (1 if iv == 3 and root != 50 else 0)  # the chord's own third: minor on Dm, major on Bb, F, C
                mix_at(music, pan(spic(root - 12 + iv, r), -0.35) * g * acc, t0 + s * S16)
                if lv in ("abil", "boss", "peak"):
                    mix_at(music, pan(spic(root + iv, r), 0.35) * g * 0.6 * acc, t0 + s * S16)
        else:  # the riser bar: the ostinato only for the first half
            for s in range(8):
                mix_at(music, pan(spic(root - 12 + (0, 0, 7, 0, 12, 0, 7, 0)[s], r), -0.35) * 0.3, t0 + s * S16)
        # ---- low brass pad on the chord (trombones), from the zones on
        if lv in ("zones", "abil", "boss", "peak"):
            gpad = {"zones": 0.05, "abil": 0.07, "boss": 0.09, "peak": 0.1}[lv]
            for m in (root - 12, root - 5):
                mix_at(music, pan(brass(mf(m), BAR + 0.1, r, bright=0.5, attack=0.25, release=0.25), 0.0) * gpad, t0)
        # ---- choir in the climax
        if lv in ("boss", "peak"):
            for i, m in enumerate(upper):
                c = choir(mf(m), BAR + 0.5, r, vowel="ah", voices=5, attack=0.2, release=0.5)
                mix_at(music, pan(c, (-0.5, 0.0, 0.5)[i]) * (0.10 if lv == "boss" else 0.13), t0)
        # ---- drums
        beats = range(4) if lv in ("abil", "boss", "peak") else (0, 2) if lv in ("zones", "intro") else ()
        for q in beats:
            if last_beat_silent and q == 3:
                continue
            mix_at(drums, pan(kick, 0.0) * 0.7, t0 + q * BEAT)
        if lv in ("zones", "abil", "boss", "peak"):
            for s in taiko_pat:
                gt = (0.45 if lv == "zones" else 0.55 if lv == "abil" else 0.65) * (1.0 if s in (0, 6, 12) else 0.7)
                mix_at(drums, pan(taiko, (-0.25, 0.25)[s % 2]) * gt, t0 + s * S16)
        if lv in ("abil", "boss", "peak"):
            for q in (1, 3):
                mix_at(drums, pan(snare, 0.1) * (0.45 if lv == "abil" else 0.55), t0 + q * BEAT)
        fill = (lv in ("abil", "boss") and bar % 4 == 2) or bar == 34
        if fill:
            for s in range(16):
                mix_at(drums, pan(toms[min(3, s // 4)], -0.6 + 1.2 * s / 15) * (0.3 + 0.45 * s / 15), t0 + s * S16)
        if lv == "riser":
            mix_at(music, pan(riser(3 * BEAT, r), 0.0) * 0.5, t0)
            for s in range(10):  # accelerating toms into the silent beat
                tt = t0 + 3 * BEAT * (1 - (1 - s / 10) ** 1.7)
                mix_at(drums, pan(toms[3 - min(3, s // 3)], 0.0) * (0.3 + 0.05 * s), tt)
    # ---- the call: D - A - C - D on the chord's root
    def call(bar, octave, gain, inst="brass"):
        root = CHORDS[(bar - 1) % 4][0] + 12 * octave
        for iv, b, ln in CALL:
            f = mf(root + iv)
            d = ln * BEAT + 0.1
            if inst == "brass":
                x = brass(f, d, r, bright=1.1, attack=0.04, release=0.15, growl=0.3)
                x += brass(f * 2 ** (6 / 1200), d, r, bright=1.0, attack=0.05, release=0.15, growl=0.3)
                mix_at(music, pan(x * 0.5, 0.0) * gain, t_of(bar, b))
            else:
                mix_at(music, pan(choir(f, d + 0.2, r, vowel="ah", voices=6, attack=0.05, release=0.3), 0.0) * gain, t_of(bar, b))
    for b in (3, 7):
        call(b, -1, 0.30)
    for b in (11, 13, 15, 17):
        call(b, -1, 0.30); call(b, 0, 0.22)
    for b in (21, 23, 25, 27, 29):
        call(b, -1, 0.34); call(b, 0, 0.28)
    for b in (31, 32, 33, 34):
        call(b, -1, 0.36); call(b, 0, 0.30); call(b, 1, 0.20, "choir")
    # ---- braams at the section changes, whooshes into every claim
    for b in (1, 11, 21, 31):
        mix_at(music, pan(braam(r), 0.0) * 0.55, t_of(b))
    for b in (11, 19, 31, HIT_BAR):  # not into bar 21: the beat before it is the drop, silent
        mix_at(music, pan(whoosh(1.2, r), 0.0) * 0.35, t_of(b) - 1.2)
    # ---- the final hit
    hit = np.zeros((samples(3.5), 2))
    for _ in range(3):
        mix_at(hit, pan(GM._taiko(r), r.uniform(-0.3, 0.3)) * 0.7, r.uniform(0, 0.012))
    mix_at(hit, pan(kick, 0.0) * 0.9, 0.0)
    mix_at(hit, pan(braam(r, 3.2), 0.0) * 0.8, 0.0)
    mix_at(hit, pan(cymbal(r), 0.2) * 0.5, 0.0)
    mix_at(hit, pan(membrane(46, 3.0, r, drop=1.15, tau=1.3, slap=0.3), 0.0) * 0.7, 0.0)  # the timpani ringing
    # ---- room: the music and the hit ring out (no dead stop)
    L = HIT + TAIL
    dry = np.zeros((samples(L), 2))
    m = min(len(dry), len(music))
    dry[:m] += music[:m] + drums[:m]
    h0 = samples(HIT)
    dry[h0:] = 0.0                                 # nothing scheduled carries past the hit, only the room does
    mix_at(dry, hit, HIT)
    ir = make_ir(3.0, r, rt60=1.9, stereo=True, damp_hz=4500)
    out = convolve(dry, ir, wet=0.28, circular=False)[: len(dry)]
    # the fall: full until 0.35 s after the hit, then down audibly over ~2 s (a curve, not a cut)
    n = len(out)
    env = np.ones(n)
    a, b = samples(HIT + 0.35), samples(HIT + 2.4)
    env[a:b] = np.linspace(1, 0, b - a) ** 2
    env[b:] = 0.0
    out *= env[:, None]
    out *= 0.89 / (np.max(np.abs(out)) + 1e-9)
    rms = np.sqrt(np.mean(out[:h0] ** 2))
    hm = hum(TAIL, r)
    hm *= (rms * 10 ** (-20 / 20)) / (np.sqrt(np.mean(hm[samples(0.2): samples(1.5)] ** 2)) + 1e-9)
    mix_at(out, hm, HIT)
    return out


if __name__ == "__main__":
    import sys
    x = trailer_theme_b()
    write_wav(sys.argv[1] if len(sys.argv) > 1 else "trailer_theme_b.wav", x)
    print(f"trailer_theme_b: {len(x) / SR:.2f} s")
