"""Nucleo trailer music D (tools/press/trailer.sh, trailer v9): action from the first frame, a calm forest coda, the logo.
Same grid as C (1800/13 BPM, ~138.5: a beat is exactly 13 frames at 30 fps / 26 at 60, a bar 1.733 s), so every cut of
the plan lands on a beat. Same theme as C (grown from the Grieta motif A - E - D - B), so the tune is the game's; here it
is driven hard by drums and low brass instead of growing slowly. All synthesised by code (dsp.py and the instruments of
gen_music / gen_trailer_b): no samples, no AI.

Sections (bars from 1 at the first frame of the trailer; the shots are cut to this grid):
  1-2    OPEN: a braam and a taiko hit on the very first frame, taikos on every beat, low brass stabs in eighths,
         the motif's head on brass in bar 2                                                   (a boss, dodged and hit)
  3-10   DRIVE A, B minor (Bm G D A): kick on every beat, taikos syncopated, low brass and spiccato in eighths, the
         theme on horns; snare on 2 and 4 from bar 7                                          (abilities and enemies)
  11-18  DRIVE B: a braam, the theme on strings and "ah" choir, shaker in sixteenths, tom fills in 14 and 18
  19     LIFT: snare roll and riser; its last beat is silent (the drop)
  20-27  BOSSES, a tone up (C#m A E B): the theme on brass, strings and choir, taikos in eighths, tom fill every 4 bars
  28-29  PEAK into E major (A B): the motif comes home, everything                            (the world wakes)
  30     the big hit on E major, ringing into
  30-34  CODA: no drums; a soft E major string bed (E C#m A B E), "oo" choir, the motif slowly on the lithophone
         (the forest alive)
  35     LOGO: a soft deep hit and a bell chord on E, then the core's hum sinking for ~8 s.

  trailer_theme_d - 58.9 s to the logo + 8.5 s of tail, stereo, peak -1.4 dBFS (trailer.sh levels it).
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_ar, env_points, mix_at, membrane,
                 bowed, choir, make_ir, convolve, pan, smooth_random, bell, HANDBELL, write_wav)
from gen_sfx import mf
import gen_music as GM
import gen_trailer_b as TB

BEAT = 13.0 / 30.0
BAR = 4 * BEAT
HIT_BAR = 30          # the big hit: the action ends, the coda begins
LOGO_BAR = 35         # the logo's hit (the title shot starts here)
HIT = (HIT_BAR - 1) * BAR
LOGO = (LOGO_BAR - 1) * BAR
TAIL = 8.5

BM = [(47, (59, 62, 66)), (43, (59, 62, 67)), (50, (62, 66, 69)), (45, (61, 64, 69))]    # Bm G D A
CSM = [(49, (61, 64, 68)), (45, (61, 64, 69)), (52, (64, 68, 71)), (47, (63, 66, 71))]   # C#m A E B (a tone up)
PEAK = [(45, (61, 64, 69)), (47, (63, 66, 71))]                                           # A B (IV V of E)
CODA = [(40, (56, 59, 64)), (37, (56, 61, 64)), (45, (57, 61, 64)), (47, (59, 63, 66)), (40, (56, 59, 64))]  # E C#m A B E

# the theme (as in C): (midi, beat in the 4-bar phrase, length in beats)
PHRASE_1 = [(69, 0, 1), (76, 1, 1), (74, 2, 2), (71, 4, 4), (69, 8, 1), (76, 9, 1), (78, 10, 2), (76, 12, 4)]
PHRASE_2 = [(69, 0, 1), (76, 1, 1), (74, 2, 2), (71, 4, 4), (69, 8, 1), (76, 9, 1), (81, 10, 2), (78, 12, 4)]
PHRASE_E = [(71, 0, 1), (78, 1, 1), (76, 2, 2), (73, 4, 4)]          # the motif home in E major (5 2' 1' 6)


def t_of(bar, beat=0.0):
    return (bar - 1) * BAR + beat * BEAT


def level(bar):
    return ("open" if bar <= 2 else "driveA" if bar <= 10 else "driveB" if bar <= 18 else "lift" if bar == 19
            else "boss" if bar <= 27 else "peak" if bar < HIT_BAR else "coda" if bar < LOGO_BAR else "logo")


def chords_of(bar):
    lv = level(bar)
    if lv in ("open", "driveA", "driveB", "lift"):
        return BM[(bar - 1) % 4] if lv != "open" else BM[0]
    if lv == "boss":
        return CSM[(bar - 20) % 4]
    if lv == "peak":
        return PEAK[bar - 28]
    return CODA[min(4, bar - HIT_BAR)]


_stab = {}


def stab(m, r, dur=0.2):
    """A short low brass stab (the driving eighths): growling saw brass, quick swell, short release. Cached per pitch."""
    key = (m, dur)
    if key not in _stab:
        x = TB.brass(mf(m), dur, r, bright=0.9, attack=0.012, release=0.09, growl=0.6)
        x += TB.brass(mf(m + 12), dur, r, bright=0.6, attack=0.015, release=0.09) * 0.35
        _stab[key] = x
    return _stab[key]


def shaker(r):
    n = samples(0.09)
    return bp(white(n, r), 4000, 11000) * env_exp(n, 0.018) * 0.5


def hum(dur, r, root=28):
    """The core's low hum on E (as in C), sinking slowly to nothing, with one soft heartbeat."""
    n = samples(dur)
    t = np.arange(n) / SR
    drift = 1 - 0.03 * t / dur
    out = np.sin(2 * np.pi * np.cumsum(mf(root) * drift) / SR) * 0.6
    out += np.sin(2 * np.pi * np.cumsum(mf(root + 12) * drift) / SR) * 0.3
    out += lp(shaped_noise(n, r, -6), 200) * 0.3 * smooth_random(n, 0.4, r, 0.6, 1.0)
    for off, g in ((4.2, 1.0), (4.48, 0.6)):
        mix_at(out, membrane(42, 1.2, r, drop=1.2, tau=0.35, slap=0.0) * 0.45 * g, off)
    env = env_points(n, [(0.0, 0.0), (0.3, 1.0), (1.5, 0.75), (dur * 0.7, 0.35), (dur, 0.0)])
    return pan(out * env, 0.0)


def trailer_theme_d():
    r = rng(9600)
    L = LOGO + TAIL
    music = np.zeros((samples(L), 2))
    drums = np.zeros_like(music)
    coda = np.zeros_like(music)           # the calm part, mixed with its own (longer, softer) room
    kick, taiko, snare, shk = GM._kick(r), GM._taiko(r), GM._stone_snare(r), shaker(r)
    toms = [membrane(f, 0.6, r, drop=1.35, tau=0.18, slap=0.7) for f in (160, 125, 98, 76)]
    for bar in range(1, HIT_BAR):
        lv = level(bar)
        root, upper = chords_of(bar)
        t0 = t_of(bar)
        grow = {"open": 1.0, "driveA": 1.0, "driveB": 1.05, "lift": 0.7, "boss": 1.08, "peak": 1.2}[lv]
        # ---- held strings: the chord, the root an octave down
        if lv != "lift":
            for i, m in enumerate(upper):
                s = bowed(mf(m), BAR + 0.3, r, voices=3, attack=0.08, release=0.3, vib_cents=10, bright=0.8 + 0.15 * grow)
                mix_at(music, pan(s, (-0.55, 0.0, 0.55)[i]) * 0.06 * grow, t0)
            lo = bowed(mf(root - 12), BAR + 0.3, r, voices=3, attack=0.06, release=0.3, vib_cents=4, bright=0.9)
            mix_at(music, pan(lo, -0.1) * 0.13 * grow, t0)
        # ---- the drive: low brass stabs and spiccato in eighths (root root fifth root | octave root fifth flat-seventh)
        if lv in ("open", "driveA", "driveB", "boss", "peak"):
            pat = (0, 0, 7, 0, 12, 0, 7, 10) if lv != "peak" else (0, 7, 12, 7, 0, 7, 12, 14)
            for e, iv in enumerate(pat):
                acc = 1.25 if e % 4 == 0 else 1.0 if e % 2 == 0 else 0.8
                mix_at(music, pan(stab(root - 12 + iv, r), -0.15) * 0.10 * grow * acc, t0 + e * BEAT / 2)
                mix_at(music, pan(TB.spic(root + iv, r), 0.35) * 0.16 * grow * acc, t0 + e * BEAT / 2)
        # ---- choir
        if lv in ("driveB", "boss", "peak"):
            for i, m in enumerate(upper):
                c = choir(mf(m), BAR + 0.5, r, vowel="ah", voices=5, attack=0.15, release=0.5)
                mix_at(music, pan(c, (-0.4, 0.0, 0.4)[i]) * (0.06 if lv == "driveB" else 0.1 if lv == "boss" else 0.13), t0)
        # ---- drums: something on every beat, so every cut has its hit
        if lv == "open":
            for q in range(4):
                mix_at(drums, pan(taiko, 0.0) * (0.85 if q == 0 else 0.6), t0 + q * BEAT)
                mix_at(drums, pan(kick, 0.0) * 0.7, t0 + q * BEAT)
            for b in (1.5, 3.5):
                mix_at(drums, pan(taiko, -0.3) * 0.4, t0 + b * BEAT)
        if lv in ("driveA", "driveB", "boss", "peak"):
            for q in range(4):
                mix_at(drums, pan(kick, 0.0) * (0.75 if q in (0, 2) else 0.55), t0 + q * BEAT)
            hits = ((0, 1.5, 2, 3.5) if lv == "driveA" else (0, 0.75, 1.5, 2, 2.75, 3.5) if lv == "driveB"
                    else tuple(i / 2 for i in range(8)))
            for b in hits:
                g = (0.6 if lv == "driveA" else 0.6 if lv == "driveB" else 0.62) * (1.0 if b in (0, 2) else 0.6)
                mix_at(drums, pan(taiko, -0.2 if b % 1 else 0.2) * g, t0 + b * BEAT)
        if (lv == "driveA" and bar >= 7) or lv in ("driveB", "boss", "peak"):
            for q in (1, 3):
                mix_at(drums, pan(snare, 0.1) * (0.4 if lv == "driveA" else 0.5), t0 + q * BEAT)
        if lv in ("driveB", "boss", "peak"):
            for s in range(16):
                mix_at(drums, pan(shk, 0.5) * (0.25 if s % 4 == 0 else 0.13), t0 + s * BEAT / 4)
        if bar in (10, 14, 18, 23, 27, 29):
            for s in range(8, 16):
                k = (s - 8) / 7
                mix_at(drums, pan(toms[min(3, (s - 8) // 2)], -0.6 + 1.2 * k) * (0.35 + 0.4 * k), t0 + s * BEAT / 4)
        if lv == "lift":
            mix_at(music, pan(TB.riser(3 * BEAT, r), 0.0) * 0.75, t0)
            for s in range(12):  # a snare roll speeding up over three beats
                tt = t0 + 3 * BEAT * (1 - (1 - s / 12) ** 1.6)
                mix_at(drums, pan(snare, 0.0) * (0.2 + 0.04 * s), tt)
            mix_at(music, pan(GM.pad_note(mf(root), 3 * BEAT, r, 0.3, 0.2), 0.0) * 0.08, t0)
    # ---- the melody
    def phrase(notes, bar0, shift, inst, gain, p=0.0, buf=None):
        buf = music if buf is None else buf
        for m, b, ln in notes:
            m += shift
            d = ln * BEAT + 0.15
            if inst == "lit":
                x = GM.litho(mf(m), 3.5, r, decay=1.8)
            elif inst == "horn":
                x = TB.brass(mf(m - 12), d, r, bright=0.8, attack=0.05, release=0.22) * 0.8
            elif inst == "brass":
                x = TB.brass(mf(m - 12), d, r, bright=1.0, attack=0.03, release=0.2, growl=0.25)
                x += TB.brass(mf(m), d, r, bright=0.8, attack=0.04, release=0.2) * 0.6
            elif inst == "strings":
                x = bowed(mf(m), d, r, voices=5, attack=0.05, release=0.35, vib_cents=14, bright=1.0)
            elif inst == "soft":
                x = bowed(mf(m), d + 0.6, r, voices=4, attack=0.35, release=0.9, vib_cents=8, bright=0.6)
            else:  # choir
                x = choir(mf(m), d + 0.2, r, vowel="ah", voices=6, attack=0.08, release=0.4)
            mix_at(buf, pan(x, p) * gain, t_of(bar0, b))

    phrase(PHRASE_1[:4], 2, 0, "brass", 0.24)                      # the open: the motif's head on brass
    phrase(PHRASE_1, 3, 0, "horn", 0.26)
    phrase(PHRASE_2, 7, 0, "horn", 0.26)
    phrase(PHRASE_2, 7, 0, "strings", 0.10, 0.2)
    phrase(PHRASE_1, 11, 0, "strings", 0.22)
    phrase(PHRASE_1, 11, 0, "choir", 0.10, -0.2)
    phrase(PHRASE_2, 15, 0, "strings", 0.24)
    phrase(PHRASE_2, 15, -12, "horn", 0.22)
    for b0 in (20, 24):                                            # a tone up, for the bosses
        ph = PHRASE_1 if b0 == 20 else PHRASE_2
        phrase(ph, b0, 2, "brass", 0.30)
        phrase(ph, b0, 2, "strings", 0.22, 0.15)
        phrase(ph, b0, 2, "choir", 0.15, -0.15)
    phrase(PHRASE_E, 28, 0, "brass", 0.34)                         # the motif comes home
    phrase(PHRASE_E, 28, 0, "strings", 0.26, 0.15)
    phrase(PHRASE_E, 28, 0, "choir", 0.18, -0.15)
    phrase(PHRASE_E, 28, 12, "strings", 0.10, 0.3)
    # ---- braams and whooshes at the section changes (bar 1: the very first frame; not into 20: its beat before is the drop)
    mix_at(music, pan(TB.braam(r, 2.6, 23), 0.0) * 0.5, 0.0)
    mix_at(music, pan(TB.cymbal(r), 0.2) * 0.35, 0.0)
    for b in (11, 20, 24, 28):
        mix_at(music, pan(TB.braam(r, 2.4, 25 if b >= 20 else 23), 0.0) * 0.4, t_of(b))
    for b in (11, 19, 28, HIT_BAR):
        mix_at(music, pan(TB.whoosh(1.2, r), 0.0) * 0.3, t_of(b) - 1.2)
    # ---- the big hit on E major: the action ends
    hit = np.zeros((samples(4.0), 2))
    for _ in range(3):
        mix_at(hit, pan(GM._taiko(r), r.uniform(-0.3, 0.3)) * 0.7, r.uniform(0, 0.012))
    mix_at(hit, pan(kick, 0.0) * 0.9, 0.0)
    mix_at(hit, pan(TB.braam(r, 3.4, 28), 0.0) * 0.65, 0.0)
    mix_at(hit, pan(TB.cymbal(r, 3.5), 0.2) * 0.45, 0.0)
    for i, m in enumerate((64, 68, 71, 76)):
        s = bowed(mf(m), 2.5, r, voices=4, attack=0.02, release=1.5, vib_cents=10, bright=1.1)
        mix_at(hit, pan(s, (-0.5, -0.15, 0.15, 0.5)[i]) * 0.16, 0.0)
    mix_at(hit, pan(choir(mf(68), 2.5, r, vowel="ah", voices=6, attack=0.03, release=1.2), 0.0) * 0.18, 0.0)
    # ---- the coda: the forest alive (no drums)
    for k in range(LOGO_BAR - HIT_BAR):
        root, upper = CODA[k]
        t0 = t_of(HIT_BAR + k)
        for i, m in enumerate(upper):
            s = bowed(mf(m), BAR + 1.2, r, voices=4, attack=0.6 if k else 0.9, release=1.0, vib_cents=7, bright=0.55)
            mix_at(coda, pan(s, (-0.5, 0.0, 0.5)[i]) * 0.07, t0)
        mix_at(coda, pan(GM.pad_note(mf(root), BAR + 1.5, r, 0.8, 1.2), -0.1) * 0.10, t0)
        c = choir(mf(upper[1] + 12), BAR + 1.0, r, vowel="oo", voices=5, attack=0.8, release=1.0)
        mix_at(coda, pan(c, 0.15) * 0.035, t0)
    for b0, notes in ((HIT_BAR + 1, PHRASE_E), (HIT_BAR + 3, [(71, 0, 1), (78, 1, 1), (80, 2, 2), (76, 4, 4)])):
        for m, b, ln in notes:                                     # the motif, slowly, on the lithophone
            mix_at(coda, pan(GM.litho(mf(m), 3.5, r, decay=2.0), -0.25) * 0.30, t_of(b0, b))
            mix_at(coda, pan(GM.litho(mf(m + 12), 2.5, r, decay=1.2), 0.3) * 0.07, t_of(b0, b) + 0.02)
    # ---- the logo: a soft deep hit and a bell chord on E
    logo = np.zeros((samples(5.0), 2))
    mix_at(logo, pan(membrane(41, 3.0, r, drop=1.15, tau=1.3, slap=0.2), 0.0) * 0.55, 0.0)
    mix_at(logo, pan(GM._taiko(r), 0.0) * 0.35, 0.0)
    for i, m in enumerate((64, 71, 76, 80)):
        mix_at(logo, pan(bell(mf(m), 4.5, r, model=HANDBELL), (-0.4, -0.1, 0.15, 0.4)[i]) * 0.07, 0.01 * i)
        s = bowed(mf(m - 12), 4.0, r, voices=4, attack=0.15, release=2.5, vib_cents=8, bright=0.7)
        mix_at(logo, pan(s, (-0.5, -0.15, 0.15, 0.5)[i]) * 0.07, 0.0)
    mix_at(logo, pan(choir(mf(68), 4.0, r, vowel="ah", voices=6, attack=0.1, release=2.5), 0.0) * 0.08, 0.0)
    # ---- rooms, the cut at the hit, the fall into the coda, the hum
    h0 = samples(HIT)
    dry = music + drums
    dry[h0:] = 0.0
    mix_at(dry, hit, HIT)
    out = convolve(dry, make_ir(3.0, r, rt60=2.0, stereo=True, damp_hz=4800), wet=0.3, circular=False)[: len(dry)]
    env = np.ones(len(out))
    a, b = samples(HIT + 0.5), samples(HIT + 3.8)
    env[a:b] = np.linspace(1, 0, b - a) ** 2
    env[b:] = 0.0
    out *= env[:, None]
    calm = np.zeros_like(out)
    calm += coda
    mix_at(calm, logo, LOGO)
    calm = convolve(calm, make_ir(4.5, r, rt60=3.2, stereo=True, damp_hz=4000), wet=0.4, circular=False)[: len(out)]
    pre = np.sqrt(np.mean(out[samples(t_of(3)):h0] ** 2))
    cl = np.sqrt(np.mean(calm[samples(HIT + 1.0):samples(LOGO)] ** 2)) + 1e-9
    calm *= pre * 10 ** (-9 / 20) / cl                             # the coda sits ~9 dB under the action
    out += calm
    hm = hum(TAIL, r, 28)
    hm *= pre * 10 ** (-20 / 20) / (np.sqrt(np.mean(hm[samples(0.3): samples(1.5)] ** 2)) + 1e-9)
    mix_at(out, hm, LOGO + 0.2)
    out *= 0.85 / (np.max(np.abs(out)) + 1e-9)
    return out


if __name__ == "__main__":
    import sys
    x = trailer_theme_d()
    write_wav(sys.argv[1] if len(sys.argv) > 1 else "trailer_theme_d.wav", x)
    print(f"trailer_theme_d: {len(x) / SR:.2f} s")
