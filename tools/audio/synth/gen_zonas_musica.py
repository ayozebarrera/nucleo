"""Nucleo exploration themes, one per zone that borrowed another's (Story: musica-zonas).

Before this set Lagos, Hornos, Ruinas and Aguas muertas played theme_bosque, La Sima and El Nucleo (and El Pozo, which
shares the nucleo biome) played theme_grieta, and La Cornisa the village's prologue_theme. Same rules and the same
palette as theme_grieta / theme_bosque (gen_music.py, gen_new.py): the game's motif (degrees 5, 2', 1', 6) stated on a
lithophone and answered, a soft pad that changes chord every bar, a sparse ostinato, a few high sparkles, and a wide
circular reverb; each zone adds its own colour layer. Loops follow gen_music.py (events wrap around, continuous layers
through _cont, circular reverb): seamless. To keep Assets/Audio small every theme is 12 bars (three turns of a
four-chord cycle, 33-38 s) instead of 16. All synthesised by code: no samples, no generative AI.

  theme_lagos   - Lagos Turquesa: 84 BPM, D major (Dmaj7 Bm9 Gmaj7 A6sus). The lake breathing, a rippling pluck in
                  triplets sweeping across, water droplets that bend up, the motif on lithophone and glass handbell.
  theme_hornos  - Los Hornos: 80 BPM, C minor (Cm Ab Fm G). Furnace roar and bellows, a soft stone anvil on 1 with a
                  distant hammer, low bowed fifths, the motif (G D C Ab) on a dark lithophone doubled by low strings.
  theme_ruinas  - Ruinas del gigante: 76 BPM, A minor (Am F Dm E). A choir drone, a low stone bell tolling every two
                  bars, faint clockwork, the motif (E B A F) on the rune tone of the Ultimo Centinela, answered by strings.
  theme_aguas   - Aguas muertas: 70 BPM, F minor (Fm Db Bbm C). A murky bed with slow bubbles, a pad that sags out of
                  tune, sparse falling drips, a croak drum every two bars, the motif (C G F Db) on a muffled bell.
  theme_sima    - La Sima: 84 BPM, E minor (Em C Am B). Hollow root knocks, a low drone, the motif (B F# E C) on the
                  lithophone with a ping-pong echo (the "Grieta del eco"), a kalimba answer.
  theme_cornisa - La Cornisa: 85 BPM, G major (G Em C D). Wind with gusts, wind chimes, a wide harp arpeggio, the motif
                  (D A G E) on an airy flute and the answer on the lithophone. Open sky at dusk.
  theme_nucleo  - El Nucleo / El Pozo: 80 BPM, D major over a D pedal (D Bm G A, theme_grieta's family). A slow stone
                  heartbeat, a warm choir, the motif in its first form (A E D B), the answer in the choir, a faint
                  detuned magenta shimmer: the corruption still lives here.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_points, smooth_random, mix_at, bell,
                 HANDBELL, CHURCHBELL, membrane, bowed, choir, pan, modal, phase_from_freq)
from dsp import _mag_hp, _mag_lp
from gen_sfx import mf
import gen_music as GM
import gen_jefes_musica as JM

BARS = 12


def _grid(bpm, bars=BARS):
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    assert samples(L) % 2 == 0, f"{bpm} BPM: loop length must be an even number of samples (_half_rate)"
    return beat, bar_s, L


def _motif(root_midi, minor=True):
    """The motif on the key of root: 5, 2', 1', b6 (6 in major). The answer ends on the third instead."""
    m = JM._motif(root_midi, minor)
    return m, (m[0], m[1], m[2], root_midi + (15 if minor else 16))


def _pads(out, r, chords, bar_s, gain=0.09, root_gain=0.12, att=1.5, rel=2.5, harm=6, width=0.4, sag=0.0, root_shift=-12):
    """One pad chord per bar (root an octave down). sag > 0: each note drifts that many cents flat (stagnant water)."""
    for bar in range(BARS):
        root, upper = chords[bar % len(chords)]
        t = bar * bar_s
        for i, m in enumerate(upper):
            x = GM.pad_note(mf(m), bar_s + rel, r, att, rel, harm=harm)
            if sag:
                n = len(x)
                k = 2 ** (-sag * np.linspace(0, 1, n) ** 2 / 1200)  # resample along a slowly falling pitch
                x = np.interp(np.cumsum(k) - k[0], np.arange(n), x)
            mix_at(out, pan(x, (-width, 0.0, width, -width / 2)[i % 4]) * gain, t, wrap=True)
        mix_at(out, pan(GM.pad_note(mf(root + root_shift), bar_s + rel, r, att, rel, harm=3), 0.0) * root_gain, t, wrap=True)


def _tone(x, lo, hi):
    """Circular zero-phase band limit of a whole loop: high-pass at lo (the brown-noise beds carry infrasonic drift
    that differs between channels and eats headroom) and low-pass at hi. Circular, so the seam stays exact."""
    X = np.fft.rfft(x, axis=0)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    g = _mag_hp(f, lo, 2) * _mag_lp(f, hi, 2)
    return np.fft.irfft(X * g[:, None], len(x), axis=0)


def _sparkles(out, r, L, notes, count, gain=0.03, decay=1.3):
    for _ in range(count):
        mix_at(out, pan(bell(mf(int(r.choice(notes))), 2.5, r, decay_scale=decay, strike=0.05), r.uniform(-0.8, 0.8))
               * gain, r.uniform(0, L), wrap=True)


def _wood(f, r, g=1.0):
    """A hollow root knock: a short wooden modal tone, dull."""
    n = samples(0.5)
    x = modal(n, [(f, 1.0, 0.09), (f * 2.76, 0.35, 0.04), (f * 5.4, 0.12, 0.02)], r, strike_noise=0.5, strike_lp=2500)
    return lp(x, 3000) * g


# ================================================================== Lagos Turquesa
def theme_lagos():
    r = rng(41000)
    beat, bar_s, L = _grid(84.0)
    out = GM._buf(L)
    chords = [(50, (66, 69, 73, 76)), (47, (62, 66, 69, 73)), (43, (62, 66, 71, 74)), (45, (64, 66, 69, 74))]

    def lake(T):  # the lake breathing every two bars, airy and bright (not the boss's dark swell)
        n = samples(T)
        t = np.arange(n) / SR
        sw = np.sin(np.pi * (t % (2 * bar_s)) / (2 * bar_s)) ** 2
        ch = [bp(shaped_noise(n, r, -3), 300, 2400) * (0.25 + 0.75 * sw) for _ in range(2)]
        return np.stack(ch, axis=1)
    out += GM._cont(lake, L, 3.0) * 0.035
    _pads(out, r, chords, bar_s, gain=0.07, root_gain=0.11)
    for bar in range(BARS):  # ripples: a pluck in eighth-note triplets sweeping left to right and back
        root, upper = chords[bar % 4]
        tones = [upper[0] + 12, upper[1] + 12, upper[2] + 12, upper[3] + 12, upper[2] + 12, upper[1] + 12]
        for s in range(12):
            if bar % 4 == 0 and s >= 6:
                continue  # leave room for the motif's long note
            p = np.sin(np.pi * (s / 11.0) - np.pi / 2) * 0.6 * (1 if bar % 2 == 0 else -1)
            mix_at(out, pan(GM.pluck(mf(tones[s % 6]), 1.4, r, tau=0.45, bright=1.8), p) * (0.075 if s % 3 else 0.1),
                   bar * bar_s + s * beat / 3, wrap=True)
    for _ in range(14):  # droplets: a sine that bends up, then a tiny ring
        n = samples(0.25)
        t = np.arange(n) / SR
        f0 = mf(int(r.choice([79, 81, 83, 86])))
        x = np.sin(phase_from_freq(f0 * (1 + 0.5 * (1 - np.exp(-t / 0.03))))) * np.exp(-t / 0.05)
        mix_at(out, pan(x, r.uniform(-0.7, 0.7)) * 0.05, r.uniform(0, L), wrap=True)
    motif, answer = _motif(62, minor=False)   # A E D B: the game's own motif in D major
    lit = lambda f, rr: GM.litho(f, 3.5, rr, decay=1.4)
    glass = lambda f, rr: bell(f * 2, 3.0, rr, model=HANDBELL, decay_scale=1.4, strike=0.06)
    flute = lambda f, rr: bowed(f * 2, 2.0, rr, voices=2, attack=0.12, release=0.7, vib_cents=10, bright=0.35, bow_noise=0.04)
    GM._place_motif(out, motif, 0.0, beat, r, lit, 0.45, -0.15)
    GM._place_motif(out, motif, 0.0, beat, r, glass, 0.08, 0.35)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, lit, 0.38, 0.15)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, flute, 0.11, 0.1)
    GM._place_motif(out, answer, 8 * bar_s + 2 * bar_s, beat, r, glass, 0.12, -0.25)
    _sparkles(out, r, L, [86, 88, 90, 93, 95], 8)
    return GM._verb(_tone(out, 30, 9500), r, rt=3.6, wet=0.4, damp=5200)


# ================================================================== Los Hornos del gigante
def theme_hornos():
    r = rng(42000)
    beat, bar_s, L = _grid(80.0)
    out = GM._buf(L)
    chords = [(48, (63, 67, 72)), (44, (63, 68, 72)), (41, (60, 65, 68)), (43, (62, 67, 71))]

    def furnace(T):  # the roar breathing like bellows every two bars, a low C rumble, a slow flicker
        n = samples(T)
        t = np.arange(n) / SR
        sw = 0.35 + 0.65 * np.sin(np.pi * (t % (2 * bar_s)) / (2 * bar_s)) ** 2
        fl = smooth_random(n, 3.0, r, 0.7, 1.0)
        ch = [lp(shaped_noise(n, r, -6), 420) * sw * fl for _ in range(2)]
        hiss = [bp(white(n, r), 900, 2600) * sw ** 2 * 0.06 for _ in range(2)]
        sub = np.sin(2 * np.pi * mf(36) * t) * (0.5 + 0.5 * sw)
        return np.stack(ch, axis=1) * 0.8 + np.stack(hiss, axis=1) + sub[:, None] * 0.3
    out += GM._cont(furnace, L, 3.0) * 0.16
    _pads(out, r, chords, bar_s, gain=0.065, root_gain=0.13, harm=5)
    for bar in range(BARS):
        root, _ = chords[bar % 4]
        t0 = bar * bar_s
        mix_at(out, pan(JM._anvil(r), -0.25) * (0.16 if bar % 2 == 0 else 0.11), t0, wrap=True)  # the forge, unhurried
        if bar % 2 == 1:
            mix_at(out, pan(JM._anvil(r), 0.5) * 0.05, t0 + 2.5 * beat, wrap=True)                # a far hammer answering
        mix_at(out, pan(GM._kick(r), 0.0) * 0.16, t0, wrap=True)
        for b, iv in ((0.0, 0), (2.0, 7)):  # low bowed fifths, half notes
            x = bowed(mf(root - 12 + iv), 2 * beat + 0.3, r, voices=2, attack=0.12, release=0.3, vib_cents=3, bright=0.8,
                      bow_noise=0.04)
            mix_at(out, pan(x, 0.2) * 0.13, t0 + b * beat, wrap=True)
    for _ in range(10):  # sparks: tiny metal ticks over the roar
        n = samples(0.08)
        x = bp(white(n, r), 3000, 7000) * env_exp(n, 0.008)
        mix_at(out, pan(x, r.uniform(-0.7, 0.7)) * 0.05, r.uniform(0, L), wrap=True)
    motif, answer = _motif(60)   # G D C Ab
    dark = lambda f, rr: GM.litho(f, 3.5, rr, decay=1.2, strike=0.12) + 0.25 * bell(f / 2, 3.5, rr, model=HANDBELL, decay_scale=0.8)
    low = lambda f, rr: bowed(f / 2, 2.2, rr, voices=3, attack=0.25, release=0.8, vib_cents=6, bright=0.85, bow_noise=0.03)
    GM._place_motif(out, motif, 0.0, beat, r, dark, 0.42, -0.1)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, dark, 0.36, 0.15)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, low, 0.2, 0.0)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, dark, 0.18, -0.3)
    _sparkles(out, r, L, [84, 87, 91], 4, gain=0.02)
    return GM._verb(_tone(out, 30, 8000), r, rt=2.6, wet=0.32, damp=3600)


# ================================================================== Ruinas del gigante
def theme_ruinas():
    r = rng(43000)
    beat, bar_s, L = _grid(76.0)
    out = GM._buf(L)
    chords = [(45, (60, 64, 69)), (41, (60, 65, 69)), (38, (62, 65, 69)), (40, (59, 64, 68))]
    out += GM._cont(JM._drone(r, (57, 64), 33, "oh", g=(0.4, 0.3)), L) * 0.09
    _pads(out, r, chords, bar_s, gain=0.06, root_gain=0.1)
    for bar in range(BARS):
        root, upper = chords[bar % 4]
        t0 = bar * bar_s
        if bar % 2 == 0:  # a low stone bell tolls every two bars
            mix_at(out, pan(bell(mf(45), 5.0, r, model=CHURCHBELL, decay_scale=1.0, strike=0.1), -0.2) * 0.12, t0, wrap=True)
        b = bowed(mf(upper[0] - 12), bar_s + 1.0, r, voices=3, attack=0.8, release=1.2, vib_cents=4, bright=0.6, bow_noise=0.01)
        mix_at(out, pan(b, 0.3) * 0.08, t0, wrap=True)
        for s in range(8):  # faint clockwork: the ruins still turning
            n = samples(0.05)
            tick = bp(white(n, r), 1800, 4200) * env_exp(n, 0.006)
            mix_at(out, pan(tick, 0.55 if s % 2 else 0.45) * (0.03 if s % 2 else 0.045), t0 + s * beat / 2, wrap=True)
    motif, answer = _motif(57)   # E B A F
    answer = (answer[0], answer[1], answer[2], 72)  # ends on C, over F
    rune = lambda f, rr: JM._rune(f, rr, dur=2.6)
    strings = lambda f, rr: bowed(f, 2.6, rr, voices=3, attack=0.35, release=0.9, vib_cents=8, bright=0.7, bow_noise=0.015)
    GM._place_motif(out, motif, 0.0, beat, r, rune, 0.26, -0.1)
    GM._place_motif(out, motif, 0.0, beat, r, lambda f, rr: GM.litho(f, 3.5, rr), 0.18, 0.25)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, strings, 0.2, 0.1)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, strings, 0.18, -0.1)
    GM._place_motif(out, motif, 8 * bar_s + beat / 2, beat, r, rune, 0.12, 0.35)   # an echo from the walls
    _sparkles(out, r, L, [81, 84, 88], 5, gain=0.025)
    return GM._verb(_tone(out, 30, 8500), r, rt=4.5, wet=0.44, damp=3600)


# ================================================================== Aguas muertas
def theme_aguas():
    r = rng(44000)
    beat, bar_s, L = _grid(70.0)
    out = GM._buf(L)
    chords = [(41, (60, 65, 68)), (37, (61, 65, 68)), (34, (61, 65, 70)), (36, (60, 64, 67))]

    def bog(T):  # dead water: a murky low bed, an F1 sine, slow bubbles rising out of it
        n = samples(T)
        t = np.arange(n) / SR
        ch = [lp(shaped_noise(n, r, -6), 260) * smooth_random(n, 0.3, r, 0.5, 1.0) for _ in range(2)]
        x = np.stack(ch, axis=1) * 0.8 + (np.sin(2 * np.pi * mf(41) * t) * 0.15)[:, None]
        for _ in range(int(T * 0.8)):
            m = samples(0.12)
            tt = np.arange(m) / SR
            f0 = r.uniform(180, 420)
            bub = np.sin(phase_from_freq(f0 * (1 + 0.8 * tt / 0.12))) * np.exp(-tt / 0.035)
            mix_at(x, pan(bub, r.uniform(-0.6, 0.6)) * 0.35, r.uniform(0, T - 0.2))
        return x
    out += GM._cont(bog, L, 3.0) * 0.06
    _pads(out, r, chords, bar_s, gain=0.075, root_gain=0.12, att=2.0, rel=3.0, harm=4, sag=18.0, root_shift=0)  # no sub roots: they eat the headroom
    for bar in range(BARS):
        root, upper = chords[bar % 4]
        t0 = bar * bar_s
        if bar % 2 == 0:
            mix_at(out, pan(JM._croak(r), 0.0) * 0.16, t0, wrap=True)
        for s in (3, 5):  # sparse drips falling down the chord
            if r.random() < 0.6:
                mix_at(out, pan(JM._drip(mf(upper[-1] + 12 - 3 * (s == 5)), r), r.uniform(-0.6, 0.6)) * 0.06,
                       t0 + s * beat / 2, wrap=True)
    motif, answer = _motif(53)   # C G F Db
    murky = lambda f, rr: lp(JM._sick_bell(f, rr, cents=12), 2200)
    low = lambda f, rr: choir(f / 2, 2.4, rr, vowel="oo", voices=3, attack=0.4, release=1.0)
    GM._place_motif(out, motif, 0.0, beat, r, murky, 0.2, -0.15)
    GM._place_motif(out, motif, 0.0, beat, r, lambda f, rr: GM.litho(f, 3.5, rr, decay=1.0), 0.2, 0.2)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, low, 0.16, 0.1)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, murky, 0.16, 0.2)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, low, 0.12, -0.1)
    return GM._verb(_tone(out, 30, 6500), r, rt=3.8, wet=0.38, damp=2600)


# ================================================================== La Sima
def theme_sima():
    r = rng(45000)
    beat, bar_s, L = _grid(84.0)
    out = GM._buf(L)
    chords = [(40, (59, 64, 67)), (36, (60, 64, 67)), (45, (60, 64, 69)), (47, (59, 63, 66))]
    out += GM._cont(JM._drone(r, (52, 59), 28, "oo", g=(0.35, 0.25)), L) * 0.08
    _pads(out, r, chords, bar_s, gain=0.06, root_gain=0.12, harm=4)
    knock = (0.0, 1.5, 2.5, 3.0)
    for bar in range(BARS):
        root, upper = chords[bar % 4]
        t0 = bar * bar_s
        for i, b in enumerate(knock):  # hollow root knocks, the same figure every bar, low then high
            mix_at(out, pan(_wood(mf(root + (0, 12, 7, 12)[i]), r), (-0.3, 0.3, -0.1, 0.4)[i]) * (0.2, 0.1, 0.12, 0.08)[i],
                   t0 + b * beat, wrap=True)
    motif, answer = _motif(52)   # B F# E C
    answer = (answer[0], answer[1], answer[2], 67)  # ends on G
    lit = lambda f, rr: GM.litho(f, 3.5, rr, decay=1.5)
    kal = lambda f, rr: GM.pluck(f, 2.0, rr, tau=0.7, bright=1.6)
    for start, inst, g in ((0, lit, 0.42), (4, kal, 0.3), (8, lit, 0.36)):
        mot = answer if start == 4 else motif
        GM._place_motif(out, mot, start * bar_s, beat, r, inst, g, -0.2)
        for k, (d, p) in enumerate(((0.75, 0.55), (1.5, -0.55), (2.25, 0.4))):  # the cave answers back
            GM._place_motif(out, mot, start * bar_s + d * beat, beat, r, inst, g * 0.45 ** (k + 1), p)
    _sparkles(out, r, L, [83, 86, 88], 4, gain=0.025)
    return GM._verb(_tone(out, 30, 8500), r, rt=4.0, wet=0.42, damp=3400)


# ================================================================== La Cornisa
def theme_cornisa():
    r = rng(46000)
    beat, bar_s, L = _grid(85.0)
    out = GM._buf(L)
    chords = [(43, (62, 67, 71)), (40, (62, 67, 71)), (36, (60, 64, 67)), (38, (60, 62, 66))]

    def wind(T):  # wind on the cliff: a band of noise whose centre wanders, swelling into gusts
        n = samples(T)
        gust = smooth_random(n, 0.18, r, 0.15, 1.0) ** 2
        ch = []
        for _ in range(2):
            x = shaped_noise(n, r, -3)
            ch.append(0.6 * bp(x, 250, 900) * gust + 0.4 * bp(x, 900, 3000) * gust ** 1.5)
        return np.stack(ch, axis=1)
    out += GM._cont(wind, L, 3.0) * 0.12
    _pads(out, r, chords, bar_s, gain=0.07, root_gain=0.1, att=1.8)
    for bar in range(BARS):  # a wide harp arpeggio rising over two octaves in eighths
        root, upper = chords[bar % 4]
        arp = [root + 12, upper[0], upper[1], upper[2], upper[0] + 12, upper[1] + 12, upper[2] + 12, upper[1] + 12]
        for s in range(8):
            if bar % 4 == 0 and s >= 4:
                continue
            mix_at(out, pan(GM.pluck(mf(arp[s]), 1.8, r, tau=0.8, bright=1.4), -0.6 + 1.2 * s / 7) * (0.08 if s % 2 else 0.1),
                   bar * bar_s + s * beat / 2, wrap=True)
    for _ in range(12):  # wind chimes, more of them inside the gusts' range
        m = int(r.choice([86, 88, 91, 93, 95, 98]))
        mix_at(out, pan(bell(mf(m), 3.0, r, model=HANDBELL, decay_scale=1.5, strike=0.04), r.uniform(-0.9, 0.9)) * 0.03,
               r.uniform(0, L), wrap=True)
    motif, answer = _motif(55, minor=False)   # D A G E
    flute = lambda f, rr: bowed(f * 2, 2.4, rr, voices=2, attack=0.15, release=0.9, vib_cents=12, bright=0.3, bow_noise=0.06)
    lit = lambda f, rr: GM.litho(f, 3.5, rr, decay=1.4)
    GM._place_motif(out, motif, 0.0, beat, r, flute, 0.13, 0.1)
    GM._place_motif(out, motif, 0.0, beat, r, lit, 0.2, -0.2)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, lit, 0.4, 0.15)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, flute, 0.12, -0.1)
    GM._place_motif(out, answer, 8 * bar_s + 2 * bar_s, beat, r, lit, 0.3, 0.2)
    return GM._verb(_tone(out, 30, 10000), r, rt=3.0, wet=0.34, damp=5500)


# ================================================================== El Nucleo (and El Pozo)
def theme_nucleo():
    r = rng(47000)
    beat, bar_s, L = _grid(80.0)
    out = GM._buf(L)
    chords = [(50, (62, 66, 69)), (47, (62, 66, 71)), (43, (62, 67, 71)), (45, (61, 64, 69))]
    out += GM._cont(JM._drone(r, (50, 57), 38, "oh", g=(0.45, 0.3)), L) * 0.1  # the D pedal under everything
    _pads(out, r, chords, bar_s, gain=0.065, root_gain=0.1)
    for bar in range(BARS):
        t0 = bar * bar_s
        for b, g in ((0.0, 0.3), (0.45, 0.2)):  # the planet's heart: a slow lub-dub of stone on each bar
            x = membrane(44, 1.2, r, drop=1.5, tau=0.3, slap=0.15) + lp(shaped_noise(samples(1.2), r, -6), 110) * env_exp(samples(1.2), 0.25) * 0.3
            mix_at(out, pan(x, 0.0) * g, t0 + b * beat, wrap=True)
    motif, answer = _motif(62, minor=False)   # A E D B: the motif in its first form
    lit = lambda f, rr: GM.litho(f, 4.0, rr, decay=1.6)
    hb = lambda f, rr: bell(f * 2, 4.0, rr, model=HANDBELL, decay_scale=1.6, strike=0.08)
    voice = lambda f, rr: choir(f, 2.4, rr, vowel="ah", voices=4, attack=0.3, release=1.0)
    GM._place_motif(out, motif, 0.0, beat, r, lit, 0.45, -0.15)
    GM._place_motif(out, motif, 0.0, beat, r, hb, 0.1, 0.3)
    GM._place_motif(out, answer, 4 * bar_s, beat, r, voice, 0.16, 0.1)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, voice, 0.14, -0.1)
    GM._place_motif(out, answer, 10 * bar_s, beat, r, lit, 0.3, 0.2)
    out += GM._cont(JM._shimmer(r, (75, 82), 3 * bar_s, 0.5), L) * 0.012  # magenta: the minor 2nd over the pedal
    _sparkles(out, r, L, [86, 90, 93], 5)
    return GM._verb(_tone(out, 30, 9000), r, rt=4.5, wet=0.44, damp=3800)


THEMES = ("lagos", "hornos", "ruinas", "aguas", "sima", "cornisa", "nucleo")
