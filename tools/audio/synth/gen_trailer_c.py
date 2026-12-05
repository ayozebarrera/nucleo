"""Nucleo trailer music C (tools/press/trailer.sh, act 2 and the title): epic AND moving. Its melody is grown from THE
MOTIF of theme_grieta (A - E - D - B, onsets 0, 1, 2 beats and a long last note), the thing the act 1 already plants, so
the trailer's tune is recognised the second time it comes. 1800/13 BPM (~138.5: a beat is exactly 13 frames at 30 fps,
a bar 1.733 s). All synthesised by code (dsp.py and the instruments of gen_music / gen_trailer_b): no samples, no AI.

THE THEME (4 bars, one chord each): the motif A E D | B (long) | its hopeful answer A E F# | E (long). The second phrase
reaches higher (A E A' | F#). Harmony that lifts:
  bars 1-18   B minor, i - VI - III - VII (Bm G D A)
  bars 21-30  a tone up, C# minor (C#m A E B): the same theme, louder, for the bosses
  bars 31-34  into E MAJOR, IV - V - I - I (A B E E): the motif comes home in major (B F# E | C#, then B F# G# | B'),
              the world waking
  bar 35      the final hit on E major, then the fall: ~2 s of room and drums ringing, and the core's low hum on E,
              sinking slowly for 8 s with one last soft heartbeat.

Sections (bars from 1 at the start of act 2; the trailer's shots are cut to this grid):
  1-2    a heartbeat pulse, low strings; the motif alone on the lithophone (as in act 1)
  3-10   the theme on horns over strings in eighths, taikos on the strong beats             (zones, the map)
  11-18  the theme on strings and "oo" choir, a lithophone counterline, snare on 2 and 4      (abilities, inventory)
  19     the breath: the motif on the lithophone over a held chord
  20     riser; its last beat is silent (the drop)                                           (traces)
  21-30  up a tone: the theme on brass, strings and "ah" choir, taikos in eighths, tom fills (bosses)
  31-34  E major, everything; toms through bar 34                                            (the world wakes)

  trailer_theme_c - 59 s of music + the hit and 8.9 s of hum, stereo.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_ar, env_points, mix_at, membrane,
                 bowed, choir, make_ir, convolve, pan, smooth_random, bell, HANDBELL, write_wav)
from gen_sfx import mf
import gen_music as GM
import gen_trailer_b as TB

BEAT = 13.0 / 30.0
BPM = 60.0 / BEAT
BAR = 4 * BEAT
HIT_BAR = 35
HIT = (HIT_BAR - 1) * BAR       # 58.93 s
TAIL = 8.9

BM = [(47, (59, 62, 66)), (43, (59, 62, 67)), (50, (62, 66, 69)), (45, (61, 64, 69))]    # Bm G D A
CSM = [(49, (61, 64, 68)), (45, (61, 64, 69)), (52, (64, 68, 71)), (47, (63, 66, 71))]   # C#m A E B (a tone up)
EMAJ = [(45, (61, 64, 69)), (47, (63, 66, 71)), (52, (64, 68, 71)), (52, (64, 68, 71))]  # A B E E (IV V I I)

# the theme in B minor: (midi, beat in the 4-bar phrase, length in beats)
PHRASE_1 = [(69, 0, 1), (76, 1, 1), (74, 2, 2), (71, 4, 4), (69, 8, 1), (76, 9, 1), (78, 10, 2), (76, 12, 4)]
PHRASE_2 = [(69, 0, 1), (76, 1, 1), (74, 2, 2), (71, 4, 4), (69, 8, 1), (76, 9, 1), (81, 10, 2), (78, 12, 4)]
# the motif come home in E major (degrees 5 2' 1' 6, then 5 2' 3' and the top)
PHRASE_E = [(71, 0, 1), (78, 1, 1), (76, 2, 2), (73, 4, 4), (71, 8, 1), (78, 9, 1), (80, 10, 2), (83, 12, 4)]


def t_of(bar, beat=0.0):
    return (bar - 1) * BAR + beat * BEAT


def chords_of(bar):
    if bar <= 20:
        return BM[(bar - 1) % 4]
    if bar <= 30:
        return CSM[(bar - 21) % 4]
    return EMAJ[bar - 31]


def level(bar):
    return ("intro" if bar <= 2 else "zones" if bar <= 10 else "abil" if bar <= 18 else "breath" if bar == 19
            else "riser" if bar == 20 else "boss" if bar <= 30 else "peak")


def hum(dur, r, root=28):
    """The core's low hum on <root> (E1 by default, the hit's key): as gen_trailer_b.hum, sinking slowly to nothing."""
    n = samples(dur)
    t = np.arange(n) / SR
    drift = 1 - 0.03 * t / dur
    out = np.sin(2 * np.pi * np.cumsum(mf(root) * drift) / SR) * 0.6
    out += np.sin(2 * np.pi * np.cumsum(mf(root + 12) * drift) / SR) * 0.3
    out += lp(shaped_noise(n, r, -6), 200) * 0.3 * smooth_random(n, 0.4, r, 0.6, 1.0)
    for off, g in ((5.6, 1.0), (5.88, 0.6)):
        mix_at(out, membrane(42, 1.2, r, drop=1.2, tau=0.35, slap=0.0) * 0.45 * g, off)
    env = env_points(n, [(0.0, 0.0), (0.15, 1.0), (1.5, 0.7), (dur * 0.75, 0.35), (dur, 0.0)])
    return pan(out * env, 0.0)


def trailer_theme_c():
    r = rng(9500)
    music = np.zeros((samples(HIT + 1.0), 2))
    drums = np.zeros_like(music)
    kick, taiko, snare = GM._kick(r), GM._taiko(r), GM._stone_snare(r)
    toms = [membrane(f, 0.6, r, drop=1.35, tau=0.18, slap=0.7) for f in (160, 125, 98, 76)]
    for bar in range(1, HIT_BAR):
        lv = level(bar)
        root, upper = chords_of(bar)
        t0 = t_of(bar)
        grow = {"intro": 0.6, "zones": 0.75, "abil": 0.9, "breath": 0.6, "riser": 0.5, "boss": 1.05, "peak": 1.2}[lv]
        # ---- strings: a held chord that grows, the low root an octave down
        if lv != "riser":
            for i, m in enumerate(upper):
                s = bowed(mf(m), BAR + 0.4, r, voices=3, attack=0.25 if lv != "peak" else 0.1, release=0.4, vib_cents=10,
                          bright=0.75 + 0.15 * grow)
                mix_at(music, pan(s, (-0.55, 0.0, 0.55)[i]) * 0.07 * grow, t0)
            lo = bowed(mf(root - 12), BAR + 0.4, r, voices=3, attack=0.15, release=0.4, vib_cents=4, bright=0.9)
            mix_at(music, pan(lo, -0.1) * 0.16 * grow, t0)
        # ---- moving strings in eighths (root, fifth, octave, fifth ...) from the zones on
        if lv in ("zones", "abil", "boss", "peak"):
            pat = (0, 7, 12, 7, 0, 7, 12, 14)
            for e, iv in enumerate(pat):
                mix_at(music, pan(TB.spic(root - 12 + iv, r), 0.35) * 0.20 * grow * (1.2 if e % 4 == 0 else 1.0), t0 + e * BEAT / 2)
        # ---- choir: "oo" in the abilities, "ah" in the bosses and the peak
        if lv in ("abil", "boss", "peak"):
            vowel = "oo" if lv == "abil" else "ah"
            for i, m in enumerate(upper):
                c = choir(mf(m), BAR + 0.6, r, vowel=vowel, voices=5, attack=0.3, release=0.6)
                mix_at(music, pan(c, (-0.4, 0.0, 0.4)[i]) * (0.07 if lv == "abil" else 0.11 if lv == "boss" else 0.14), t0)
        # ---- drums, serving the tune: weight on 1 and 3, more as it grows
        if lv in ("intro", "breath"):  # a heartbeat
            mix_at(drums, pan(kick, 0.0) * 0.5, t0)
            mix_at(drums, pan(kick, 0.0) * 0.3, t0 + 0.6 * BEAT)
        if lv in ("zones", "abil", "boss", "peak"):
            for q in (0, 2):
                mix_at(drums, pan(kick, 0.0) * 0.7, t0 + q * BEAT)
            hits = (0, 2, 3.5) if lv == "zones" else (0, 1.5, 2, 3, 3.5) if lv == "abil" else (0, 0.5, 1.5, 2, 2.5, 3, 3.5)
            for b in hits:
                g = (0.5 if lv == "zones" else 0.55 if lv == "abil" else 0.65) * (1.0 if b in (0, 2) else 0.65)
                mix_at(drums, pan(taiko, -0.2 if b % 1 else 0.2) * g, t0 + b * BEAT)
        if lv in ("abil", "boss", "peak"):
            for q in (1, 3):
                mix_at(drums, pan(snare, 0.1) * (0.4 if lv == "abil" else 0.5), t0 + q * BEAT)
        if (lv in ("boss",) and bar % 4 == 0) or bar in (18, 34):
            for s in range(16):
                mix_at(drums, pan(toms[min(3, s // 4)], -0.6 + 1.2 * s / 15) * (0.3 + 0.45 * s / 15), t0 + s * BEAT / 4)
        if lv == "riser":
            mix_at(music, pan(TB.riser(3 * BEAT, r), 0.0) * 0.45, t0)
            for s in range(10):
                tt = t0 + 3 * BEAT * (1 - (1 - s / 10) ** 1.7)
                mix_at(drums, pan(toms[3 - min(3, s // 3)], 0.0) * (0.3 + 0.05 * s), tt)
            mix_at(music, pan(GM.pad_note(mf(root), 3 * BEAT, r, 0.5, 0.2), 0.0) * 0.08, t0)
    # ---- the melody
    lit = lambda f, rr: GM.litho(f, 3.0, rr, decay=1.4)

    def phrase(notes, bar0, shift, inst, gain, p=0.0):
        for m, b, ln in notes:
            m += shift
            d = ln * BEAT + 0.15
            if inst == "lit":
                x = GM.litho(mf(m), 3.0, r, decay=1.4)
            elif inst == "horn":
                x = TB.brass(mf(m - 12), d, r, bright=0.7, attack=0.06, release=0.25) * 0.8
            elif inst == "brass":
                x = TB.brass(mf(m - 12), d, r, bright=1.0, attack=0.04, release=0.2, growl=0.2)
                x += TB.brass(mf(m), d, r, bright=0.8, attack=0.05, release=0.2) * 0.6
            elif inst == "strings":
                x = bowed(mf(m), d, r, voices=5, attack=0.05, release=0.35, vib_cents=14, bright=1.0)
            else:  # choir
                x = choir(mf(m), d + 0.2, r, vowel="ah", voices=6, attack=0.08, release=0.4)
            mix_at(music, pan(x, p) * gain, t_of(bar0, b))

    GM._place_motif(music, GM.MOTIF, t_of(1), BEAT, r, lit, 0.45, -0.1)          # the motif, as in act 1
    phrase(PHRASE_1, 3, 0, "horn", 0.28)
    phrase(PHRASE_2, 7, 0, "horn", 0.26)
    phrase(PHRASE_2, 7, 0, "strings", 0.12, 0.2)
    phrase(PHRASE_1, 11, 0, "strings", 0.22)
    phrase(PHRASE_1, 11, 0, "lit", 0.12, -0.4)
    phrase(PHRASE_2, 15, 0, "strings", 0.24)
    phrase(PHRASE_2, 15, -12, "horn", 0.22)
    GM._place_motif(music, GM.MOTIF, t_of(19), BEAT, r, lit, 0.5, 0.0)           # the breath: the motif alone again
    for b0 in (21, 25):                                                           # a tone up, for the bosses
        ph = PHRASE_1 if b0 == 21 else PHRASE_2
        phrase(ph, b0, 2, "brass", 0.30)
        phrase(ph, b0, 2, "strings", 0.24, 0.15)
        phrase(ph, b0, 2, "choir", 0.16, -0.15)
    phrase(PHRASE_E[:4], 29, 0, "strings", 0.2)                                   # bars 29-30 lean towards E major
    phrase(PHRASE_E, 31, 0, "brass", 0.34)
    phrase(PHRASE_E, 31, 0, "strings", 0.28, 0.15)
    phrase(PHRASE_E, 31, 0, "choir", 0.2, -0.15)
    phrase(PHRASE_E, 31, 12, "strings", 0.12, 0.3)
    # ---- braams and whooshes at the section changes (not into bar 21: the beat before it is the drop, silent)
    for b in (11, 21, 31):
        mix_at(music, pan(TB.braam(r, 2.4, 28 if b == 31 else 23 if b == 11 else 25), 0.0) * 0.4, t_of(b))
    for b in (11, 19, 31, HIT_BAR):
        mix_at(music, pan(TB.whoosh(1.2, r), 0.0) * 0.3, t_of(b) - 1.2)
    # ---- the final hit on E major
    hit = np.zeros((samples(3.5), 2))
    for _ in range(3):
        mix_at(hit, pan(GM._taiko(r), r.uniform(-0.3, 0.3)) * 0.7, r.uniform(0, 0.012))
    mix_at(hit, pan(kick, 0.0) * 0.9, 0.0)
    mix_at(hit, pan(TB.braam(r, 3.2, 28), 0.0) * 0.7, 0.0)
    mix_at(hit, pan(TB.cymbal(r), 0.2) * 0.45, 0.0)
    mix_at(hit, pan(membrane(41, 3.0, r, drop=1.15, tau=1.3, slap=0.3), 0.0) * 0.7, 0.0)
    for i, m in enumerate((64, 68, 71, 76)):
        s = bowed(mf(m), 2.5, r, voices=4, attack=0.02, release=1.5, vib_cents=10, bright=1.1)
        mix_at(hit, pan(s, (-0.5, -0.15, 0.15, 0.5)[i]) * 0.18, 0.0)
    mix_at(hit, pan(choir(mf(68), 2.5, r, vowel="ah", voices=6, attack=0.03, release=1.2), 0.0) * 0.2, 0.0)
    # ---- room, the fall and the hum (as in B: no dead stop)
    L = HIT + TAIL
    dry = np.zeros((samples(L), 2))
    m = min(len(dry), len(music))
    dry[:m] += music[:m] + drums[:m]
    h0 = samples(HIT)
    dry[h0:] = 0.0
    mix_at(dry, hit, HIT)
    out = convolve(dry, make_ir(3.0, r, rt60=2.0, stereo=True, damp_hz=4800), wet=0.3, circular=False)[: len(dry)]
    env = np.ones(len(out))
    a, b = samples(HIT + 0.4), samples(HIT + 2.6)
    env[a:b] = np.linspace(1, 0, b - a) ** 2
    env[b:] = 0.0
    out *= env[:, None]
    out *= 0.85 / (np.max(np.abs(out)) + 1e-9)
    rms = np.sqrt(np.mean(out[:h0] ** 2))
    hm = hum(TAIL, r, 28)
    hm *= (rms * 10 ** (-20 / 20)) / (np.sqrt(np.mean(hm[samples(0.2): samples(1.5)] ** 2)) + 1e-9)
    mix_at(out, hm, HIT)
    return out


if __name__ == "__main__":
    import sys
    x = trailer_theme_c()
    write_wav(sys.argv[1] if len(sys.argv) > 1 else "trailer_theme_c.wav", x)
    print(f"trailer_theme_c: {len(x) / SR:.2f} s")
