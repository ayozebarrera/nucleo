"""Nucleo boss music, second set: one battle theme per remaining boss, phase 1 and phase 2 (the Sombra also phase 3).

Same rules as gen_bosses.py: the phases of one boss share tempo, length and every phase-1 layer sample for sample;
the extra layers of a later phase come from their own rng and the reverb impulse is drawn from the phase-1 rng after
the shared layers, so NucleoAudio can switch phase at the same playback position (sync) and the change lands on the
beat. Loops follow gen_music.py (events wrap around, continuous layers through _cont, circular reverb). Every theme
is built on the game's motif (degrees 5, 2', 1', 6/b6), like theme_grieta, boss_guardian and boss_guardiana: the
palette is the same (stone drums, lithophone, bowed strings, choir, the detuned magenta bell for the corruption).
All synthesised by code: no samples, no generative AI.

  boss_serpiente(_2)  - Serpiente de cristal (L8, Lagos): 90 BPM, B minor (Bm G A F#). Lake swell, wave drums, a
                        crystal handbell arpeggio, the motif (F# C# B G) on the lithophone. Phase 2: backbeat, shaker,
                        high bowed tremolo, the motif in a choir.
  boss_capataz(_2)    - El Capataz (F6, Hornos): 108 BPM, C minor with the Phrygian Db (C C Ab Db). Furnace roar, a dull
                        stone anvil on 2 and 4, heavy kicks, the motif (G D C Ab) on low bowed octaves. Phase 2:
                        hammer runs, anvil on the off-beats, a high choir.
  boss_centinela(_2)  - El Ultimo Centinela (R9, Ruinas): 96 BPM, A minor (Am F G E). A rune hum with a machine
                        tremolo, quiet clockwork ticks, a mechanical lithophone arpeggio in fourths, the motif (E B A F)
                        on a pure rune tone. Phase 2: the pillars' pulse (sub hits walking up), snare, a choir drone.
  boss_ahogado(_2)    - El Ahogado (M3, Aguas muertas): 84 BPM, F minor (F F Db C). A boggy drone with bubbles, a low
                        croaking drum, drippy falling plucks, the motif (C G F Db) on a murky detuned bell. Phase 2:
                        taiko, plucks in sixteenths, a low choir and the magenta shimmer.
  boss_sombra(_2,_3)  - La Sombra del nucleo (N2): 100 BPM, theme_grieta's own chords bent (Bm G D A over a D drone with
                        the minor second). The golem's motif (A E D B) on its lithophone with a detuned shadow, answered
                        by the twisted motif (A Eb D Bb). Phase 2: snare, taiko and the heavy bowed motif. Phase 3: kick
                        runs, a high dissonant choir, and both motifs at once.
"""
import numpy as np

from dsp import (SR, samples, rng, white, shaped_noise, lp, hp, bp, env_exp, env_points, smooth_random, mix_at, bell,
                 HANDBELL, membrane, bowed, choir, pan, additive, metal_click, modal)
from gen_sfx import mf, _pebble
import gen_music as GM


def _grid(bpm, bars):
    beat = 60.0 / bpm
    bar_s = 4 * beat
    L = bars * bar_s
    assert samples(L) % 2 == 0, "loop length must be an even number of samples (_half_rate)"
    return beat, bar_s, L


def _motif(root_midi, minor=True):
    """The motif on the minor key of root: degrees 5, 2', 1', b6 (or 6 when not minor)."""
    return (root_midi + 7, root_midi + 14, root_midi + 12, root_midi + (8 if minor else 9))


def _drone(r, notes, sub, vowel="oh", g=(0.5, 0.35)):
    def fn(T):
        x = choir(mf(notes[0]), T, r, vowel=vowel, voices=3, attack=2.0, release=2.0) * g[0]
        x += choir(mf(notes[1]), T, r, vowel=vowel, voices=3, attack=2.0, release=2.0) * g[1]
        t = np.arange(samples(T)) / SR
        x += 0.35 * np.sin(2 * np.pi * mf(sub) * t) * smooth_random(samples(T), 0.5, r, 0.7, 1.0)
        return x
    return fn


def _ostinato(out, r, roots, pat, bars, bar_s, beat, gain=(0.26, 0.19), p=-0.25, bright=0.9, step=0.5, dur=0.34):
    per = int(round(4 / step))
    for bar in range(bars):
        root = roots[(bar // 2) % len(roots)]
        for s in range(per):
            iv = pat[s % len(pat)]
            x = bowed(mf(root + iv), dur, r, voices=2, attack=0.015, release=0.08, vib_cents=3, bright=bright, bow_noise=0.05)
            mix_at(out, pan(x, p) * (gain[0] if s % 2 == 0 else gain[1]), bar * bar_s + s * step * beat, wrap=True)


def _heavy(f, r):
    return (bowed(f, 1.6, r, voices=3, attack=0.05, release=0.4, vib_cents=6, bright=1.0, bow_noise=0.04)
            + 0.7 * bowed(f / 2, 1.6, r, voices=2, attack=0.05, release=0.4, vib_cents=4, bright=1.0))


def _sick_bell(f, r, cents=35):
    a = bell(f, 3.0, r, model=HANDBELL, decay_scale=1.2, strike=0.1)
    return a + 0.8 * bell(f * 2 ** (cents / 1200), 3.0, r, model=HANDBELL, decay_scale=1.2, strike=0.1)


def _shimmer(r, notes, period, gain=1.0):
    def fn(T):
        n = samples(T)
        t = np.arange(n) / SR
        x = np.zeros(n)
        for m in notes:
            x += np.sin(2 * np.pi * mf(m) * t + r.uniform(0, 6.28))
        trem = 0.5 + 0.5 * np.sin(2 * np.pi * 6.0 * t)
        sw = np.clip(np.sin(2 * np.pi * t / period), 0, 1) ** 3
        return x * trem * sw * gain
    return fn


def _shaker(out, r, t0, beat, gain=(0.05, 0.08), lo=3500, hi=8000):
    for s in range(16):
        n = samples(0.06)
        sh = bp(white(n, r), lo, hi) * env_exp(n, 0.012)
        mix_at(out, pan(sh, r.uniform(-0.5, 0.5)) * (gain[0] if s % 4 else gain[1]), t0 + s * beat / 4, wrap=True)


# ================================================================== Serpiente de cristal (L8)
def _serpiente(phase):
    r = rng(31000)
    beat, bar_s, L = _grid(90.0, 16)
    bars = 16
    out = GM._buf(L)

    def lake(T):  # the lake swell: low noise breathing every two bars, with a B1 sine under it
        n = samples(T)
        t = np.arange(n) / SR
        sw = np.sin(np.pi * (t % (2 * bar_s)) / (2 * bar_s)) ** 2
        ch = [lp(shaped_noise(n, r, -6), 320) * (0.3 + 0.7 * sw) for _ in range(2)]
        sub = np.sin(2 * np.pi * mf(35) * t) * (0.6 + 0.4 * sw)
        return np.stack(ch, axis=1) * 0.7 + sub[:, None] * 0.35
    out += GM._cont(lake, L, 3.0) * 0.18
    out += GM._cont(_drone(r, (47, 54), 35, "oo"), L) * 0.12
    roots = (35, 31, 33, 30)  # Bm G A F#
    uppers = ((71, 74, 78), (71, 74, 79), (69, 73, 76), (70, 73, 78))
    for bar in range(bars):
        t0 = bar * bar_s
        mix_at(out, pan(GM._taiko(r), 0.0) * 0.42, t0, wrap=True)  # a wave breaking on 1
        mix_at(out, pan(GM._kick(r), 0.0) * 0.4, t0 + 1.5 * beat, wrap=True)
        mix_at(out, pan(GM._kick(r), 0.0) * 0.32, t0 + 2.5 * beat, wrap=True)
        for b in (1.0, 3.0):
            mix_at(out, pan(membrane(210, 0.4, r, drop=1.3, tau=0.06, slap=0.8), 0.15) * 0.18, t0 + b * beat, wrap=True)
        up = uppers[(bar // 2) % 4]
        arp = (up[0], up[1], up[2], up[1] + 12, up[2], up[1])
        for s in range(8):  # crystal handbell arpeggio, the serpent's plates
            f = mf(arp[s % len(arp)])
            mix_at(out, pan(bell(f, 1.4, r, model=HANDBELL, decay_scale=0.7, strike=0.05), (-0.45, 0.45)[s % 2])
                   * (0.045 if s % 2 else 0.06), t0 + s * beat / 2, wrap=True)
    _ostinato(out, r, roots, (0, 7, 12, 7), bars, bar_s, beat, gain=(0.24, 0.18), step=1.0, dur=0.6)
    motif = _motif(66)  # F# C# B G in B minor
    lith = lambda f, rr: GM.litho(f, 3.0, rr, decay=1.3, strike=0.1)
    for bar in (2, 10):
        GM._place_motif(out, motif, bar * bar_s, beat, r, lith, 0.36, -0.15)
    GM._place_motif(out, motif, 6 * bar_s, beat, r, _sick_bell, 0.1, 0.3)
    GM._place_motif(out, motif, 14 * bar_s, beat, r, _heavy, 0.12, 0.1)
    if phase >= 2:
        r2 = rng(31500)
        for bar in range(bars):
            t0 = bar * bar_s
            for b in (1.0, 3.0):
                mix_at(out, pan(GM._stone_snare(r2), 0.1) * 0.26, t0 + b * beat, wrap=True)
            _shaker(out, r2, t0, beat)
            root = roots[(bar // 2) % 4]
            for s in range(8):  # high bowed tremolo on the fifth, the lake glittering
                x = bowed(mf(root + 31 + (0 if s % 4 < 2 else 5)), 0.2, r2, voices=2, attack=0.01, release=0.06,
                          vib_cents=4, bright=0.8, bow_noise=0.05)
                mix_at(out, pan(x, 0.35) * 0.06, t0 + s * beat / 2, wrap=True)
        voice = lambda f, rr: choir(f, 1.6, rr, vowel="ah", voices=3, attack=0.08, release=0.5)
        for bar in (4, 12):
            GM._place_motif(out, motif, bar * bar_s, beat, r2, voice, 0.16, -0.05)
    return GM._verb(lp(out, 10000), r, rt=2.4, wet=0.28, damp=5000)


def boss_serpiente():
    """Phase 1 of the Serpiente de cristal's theme (42.7 s loop)."""
    return _serpiente(1)


def boss_serpiente_2():
    """Phase 2: phase 1 plus the extras, same grid."""
    return _serpiente(2)


# ================================================================== El Capataz (F6)
def _anvil(r, g=1.0):
    """A dull stone anvil: the Capataz's knock (310/520/845 Hz) with a short ring an octave up, kept warm."""
    n = samples(0.7)
    x = modal(n, [(310.0, 1.0, 0.12), (520.0, 0.5, 0.08), (845.0, 0.3, 0.05), (1240.0, 0.18, 0.04)], r,
              strike_noise=0.6, strike_lp=3500)
    return lp(x, 4500) * g


def _capataz(phase):
    r = rng(32000)
    beat, bar_s, L = _grid(108.0, 16)
    bars = 16
    out = GM._buf(L)

    def furnace(T):  # the furnace roar: dark noise breathing, a C2 rumble, a slow flicker
        n = samples(T)
        t = np.arange(n) / SR
        fl = smooth_random(n, 1.5, r, 0.6, 1.0)
        ch = [bp(shaped_noise(n, r, -5), 60, 600) * fl for _ in range(2)]
        sub = np.sin(2 * np.pi * mf(36) * t) * 0.8
        return np.stack(ch, axis=1) * 0.6 + sub[:, None] * 0.4
    out += GM._cont(furnace, L, 3.0) * 0.32
    out += GM._cont(_drone(r, (48, 55), 36, "ah"), L) * 0.14
    roots = (36, 36, 32, 37)  # C C Ab Db
    for bar in range(bars):
        t0 = bar * bar_s
        for b in (0.0, 2.0):
            mix_at(out, pan(GM._kick(r), 0.0) * 0.55, t0 + b * beat, wrap=True)
        mix_at(out, pan(GM._kick(r), 0.0) * 0.35, t0 + 2.75 * beat, wrap=True)
        for b in (1.0, 3.0):
            mix_at(out, pan(_anvil(r), -0.15) * 0.3, t0 + b * beat, wrap=True)
            mix_at(out, pan(GM._stone_snare(r), 0.1) * 0.18, t0 + b * beat, wrap=True)
        if bar % 2 == 0:
            mix_at(out, pan(GM._taiko(r), 0.0) * 0.55, t0, wrap=True)
        for s in range(8):
            mix_at(out, pan(_pebble(r, 900, 3500), r.uniform(-0.5, 0.5)) * (0.06 if s % 2 else 0.09), t0 + s * beat / 2, wrap=True)
    _ostinato(out, r, roots, (0, 0, 7, 0, 1, 0, 7, 12), bars, bar_s, beat, gain=(0.3, 0.22), bright=1.0)
    motif = _motif(67)  # G D C Ab in C minor
    for bar in (4, 12):
        GM._place_motif(out, motif, bar * bar_s, beat, r, _heavy, 0.17, 0.15)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, _sick_bell, 0.09, -0.3)
    out += GM._cont(_shimmer(r, (84, 85, 91), 8 * bar_s), L) * 0.012
    if phase >= 2:
        r2 = rng(32500)
        for bar in range(bars):
            t0 = bar * bar_s
            for b in (0.5, 1.5, 2.5, 3.5):
                mix_at(out, pan(_anvil(r2), 0.3) * 0.14, t0 + b * beat, wrap=True)
            if bar % 2 == 1:  # a hammer run of kicks into the next bar
                for k in range(4):
                    mix_at(out, pan(GM._kick(r2), (-0.2, 0.2)[k % 2]) * (0.25 + 0.06 * k), t0 + (3 + k * 0.25) * beat, wrap=True)
            mix_at(out, pan(GM._taiko(r2), 0.0) * 0.4, t0 + 2.0 * beat, wrap=True)

        def high(T):
            x = choir(mf(72), T, r2, vowel="ah", voices=3, attack=1.5, release=1.5) * 0.5
            x += choir(mf(79), T, r2, vowel="eh", voices=3, attack=1.5, release=1.5) * 0.3
            x += choir(mf(73), T, r2, vowel="eh", voices=2, attack=1.5, release=1.5) * 0.18  # the b2 grinding
            return x
        out += GM._cont(high, L) * 0.08
        for bar in (0, 8):
            GM._place_motif(out, tuple(m + 12 for m in motif), bar * bar_s, beat, r2, _heavy, 0.08, -0.2)
    return GM._verb(lp(out, 9500), r, rt=2.0, wet=0.24, damp=4400)


def boss_capataz():
    """Phase 1 of El Capataz's theme (35.6 s loop)."""
    return _capataz(1)


def boss_capataz_2():
    """Phase 2: phase 1 plus the extras, same grid."""
    return _capataz(2)


# ================================================================== El Ultimo Centinela (R9)
def _rune(f, r, dur=2.0):
    """A pure rune tone: a sine with a soft third harmonic, a slow vibrato and a glassy attack (the lens)."""
    n = samples(dur)
    t = np.arange(n) / SR
    ff = f * (1 + 0.004 * np.sin(2 * np.pi * 4.5 * t) * np.clip(t / 0.4, 0, 1))
    x = additive(ff, 4, lambda k: (1.0, 0.0, 0.25, 0.08)[k - 1], r)
    x *= env_points(n, [(0, 0), (0.02, 1), (0.4, 0.75), (dur, 0)])
    x += bell(f * 2, dur, r, model=HANDBELL, decay_scale=0.6, strike=0.05) * 0.2
    return x


def _centinela(phase):
    r = rng(33000)
    beat, bar_s, L = _grid(96.0, 16)
    bars = 16
    out = GM._buf(L)

    def hum(T):  # the rune machine: A1 + E2 with a slow machine tremolo, a little detuned
        n = samples(T)
        t = np.arange(n) / SR
        trem = 0.75 + 0.25 * np.sin(2 * np.pi * (1.0 / beat) * t) ** 2
        x = additive(np.full(n, mf(33)), 6, lambda k: 1 / k ** 1.4, r, detune_cents=3) * 0.5
        x += additive(np.full(n, mf(40)), 4, lambda k: 1 / k ** 1.6, r, detune_cents=3) * 0.3
        return x * trem
    out += GM._cont(hum, L) * 0.2
    out += GM._cont(_drone(r, (45, 52), 33, "oh"), L) * 0.1
    roots = (33, 29, 31, 28)  # Am F G E
    for bar in range(bars):
        t0 = bar * bar_s
        for b, g in ((0.0, 0.55), (1.5, 0.35), (2.0, 0.5)):
            mix_at(out, pan(GM._kick(r), 0.0) * g, t0 + b * beat, wrap=True)
        mix_at(out, pan(GM._stone_snare(r), 0.1) * 0.22, t0 + 3.0 * beat, wrap=True)
        for s in range(16):  # clockwork: quiet stone ticks on the sixteenths
            mix_at(out, pan(_pebble(r, 1200, 3200), (-0.3, 0.3)[s % 2]) * (0.035 if s % 4 else 0.06), t0 + s * beat / 4, wrap=True)
        root = roots[(bar // 2) % 4]
        arp = (0, 5, 10, 15, 10, 5, 12, 7)  # stacked fourths, mechanical
        for s, iv in enumerate(arp):
            mix_at(out, pan(GM.litho(mf(root + 36 + iv), 0.9, r, decay=0.5, strike=0.06), (-0.35, 0.35)[s % 2])
                   * (0.08 if s % 2 else 0.1), t0 + s * beat / 2, wrap=True)
    _ostinato(out, r, roots, (0, 12, 0, 7), bars, bar_s, beat, gain=(0.24, 0.18), step=1.0, dur=0.55, bright=0.85)
    motif = _motif(64)  # E B A F in A minor
    for bar in (4, 12):
        GM._place_motif(out, motif, bar * bar_s, beat, r, lambda f, rr: _rune(f, rr), 0.16, -0.1)
    GM._place_motif(out, motif, 8 * bar_s, beat, r, _heavy, 0.13, 0.2)
    if phase >= 2:
        r2 = rng(33500)
        for bar in range(bars):
            t0 = bar * bar_s
            for k in range(4):  # the pillars pulsing in sequence: sub hits walking up the chord
                x = membrane(mf(33 + (0, 3, 7, 12)[k]), 0.6, r2, drop=1.2, tau=0.18, slap=0.2)
                mix_at(out, pan(x, (-0.4, -0.13, 0.13, 0.4)[k]) * 0.22, t0 + k * beat + 0.5 * beat, wrap=True)
            mix_at(out, pan(GM._stone_snare(r2), -0.1) * 0.22, t0 + 1.0 * beat, wrap=True)
            mix_at(out, pan(GM._taiko(r2), 0.0) * 0.3, t0, wrap=True)

        def voices(T):
            x = choir(mf(57), T, r2, vowel="oh", voices=3, attack=1.5, release=1.5) * 0.5
            x += choir(mf(64), T, r2, vowel="ah", voices=3, attack=1.5, release=1.5) * 0.35
            return x
        out += GM._cont(voices, L) * 0.08
        for bar in (0, 8):
            GM._place_motif(out, tuple(m + 12 for m in motif), bar * bar_s, beat, r2, lambda f, rr: _rune(f, rr, 1.6), 0.09, 0.35)
    return GM._verb(lp(out, 10000), r, rt=2.6, wet=0.3, damp=4800)


def boss_centinela():
    """Phase 1 of El Ultimo Centinela's theme (40 s loop)."""
    return _centinela(1)


def boss_centinela_2():
    """Phase 2: phase 1 plus the pillars' pulse, same grid."""
    return _centinela(2)


# ================================================================== El Ahogado (M3)
def _croak(r, f0=62.0):
    """A low croaking drum: a membrane with a long pitch drop and a rough buzz on the skin."""
    x = membrane(f0, 0.9, r, drop=2.4, tau=0.22, slap=0.3)
    n = len(x)
    t = np.arange(n) / SR
    buzz = np.sign(np.sin(2 * np.pi * f0 * 1.5 * t)) * env_exp(n, 0.06) * 0.15
    return x + lp(buzz, 900)


def _drip(f, r):
    """A drippy pluck that bends down a little (water dripping on stone in the dark)."""
    n = samples(0.8)
    t = np.arange(n) / SR
    ff = f * (1 - 0.06 * (1 - np.exp(-t / 0.05)))
    x = np.sin(np.cumsum(2 * np.pi * ff / SR)) * np.exp(-t / 0.18) + 0.3 * np.sin(np.cumsum(4 * np.pi * ff / SR)) * np.exp(-t / 0.08)
    return x


def _ahogado(phase):
    r = rng(34000)
    beat, bar_s, L = _grid(84.0, 16)
    bars = 16
    out = GM._buf(L)

    def bog(T):  # dead water: a murky low bed with slow bubbles and an F1 sine
        n = samples(T)
        t = np.arange(n) / SR
        ch = [lp(shaped_noise(n, r, -7), 260) * smooth_random(n, 0.8, r, 0.5, 1.0) for _ in range(2)]
        x = np.stack(ch, axis=1) * 0.6
        x += (np.sin(2 * np.pi * mf(29) * t) * 0.4)[:, None]
        return x
    out += GM._cont(bog, L, 3.0) * 0.32
    out += GM._cont(_drone(r, (41, 48), 29, "oo"), L) * 0.12
    roots = (29, 29, 25, 24)  # F F Db C
    pent = (65, 68, 70, 72, 75, 77)
    for bar in range(bars):
        t0 = bar * bar_s
        for b, g in ((0.0, 0.5), (2.75, 0.35), (3.5, 0.3)):
            mix_at(out, pan(_croak(r), 0.0) * g, t0 + b * beat, wrap=True)
        mix_at(out, pan(membrane(150, 0.5, r, drop=1.5, tau=0.09, slap=0.6), 0.1) * 0.2, t0 + 2.0 * beat, wrap=True)
        for s in range(4):  # drips, irregular, on a minor pentatonic
            if r.uniform() < 0.7:
                mix_at(out, pan(_drip(mf(pent[r.integers(0, len(pent))]), r), r.uniform(-0.6, 0.6)) * r.uniform(0.04, 0.08),
                       t0 + (s + r.choice((0.0, 0.5))) * beat, wrap=True)
        for b in (1, 3):  # bubbles
            mix_at(out, pan(_pebble(r, 250, 900), r.uniform(-0.4, 0.4)) * 0.08, t0 + (b + 0.25) * beat, wrap=True)
    # the low ostinato slides by half steps, sluggish
    _ostinato(out, r, roots, (12, 12, 13, 12, 11, 12, 7, 12), bars, bar_s, beat, gain=(0.22, 0.16), bright=0.75, dur=0.4)
    motif = _motif(60)  # C G F Db in F minor
    murk = lambda f, rr: lp(_sick_bell(f, rr, 28), 3000)
    for bar in (4, 12):
        GM._place_motif(out, motif, bar * bar_s, beat, r, murk, 0.16, -0.2)
    GM._place_motif(out, tuple(m - 12 for m in motif), 8 * bar_s, beat, r, _heavy, 0.13, 0.15)
    if phase >= 2:
        r2 = rng(34500)
        for bar in range(bars):
            t0 = bar * bar_s
            mix_at(out, pan(GM._taiko(r2), 0.0) * 0.42, t0, wrap=True)
            mix_at(out, pan(GM._taiko(r2), 0.0) * 0.26, t0 + 2.0 * beat, wrap=True)
            for s in range(16):
                if s % 3 != 1:
                    mix_at(out, pan(_drip(mf(pent[(s * 5 + bar) % len(pent)] + 12), r2), (-0.4, 0.4)[s % 2]) * 0.035,
                           t0 + s * beat / 4, wrap=True)

        def low(T):
            x = choir(mf(41), T, r2, vowel="oo", voices=3, attack=1.5, release=1.5) * 0.5
            x += choir(mf(42), T, r2, vowel="oo", voices=2, attack=1.5, release=1.5) * 0.2  # a minor second, sour water
            return x
        out += GM._cont(low, L) * 0.1
        out += GM._cont(_shimmer(r2, (89, 90, 96), 8 * bar_s), L) * 0.012
    return GM._verb(lp(out, 8500), r, rt=3.0, wet=0.32, damp=3800)


def boss_ahogado():
    """Phase 1 of El Ahogado's theme (45.7 s loop)."""
    return _ahogado(1)


def boss_ahogado_2():
    """Phase 2: phase 1 plus the extras, same grid."""
    return _ahogado(2)


# ================================================================== La Sombra del nucleo (N2)
def _sombra(phase):
    r = rng(35000)
    beat, bar_s, L = _grid(100.0, 16)
    bars = 16
    out = GM._buf(L)

    def rot(T):  # the corruption hum: D1 with a minor second beating, a hiss that swells
        n = samples(T)
        t = np.arange(n) / SR
        x = np.sin(2 * np.pi * mf(26) * t) * 0.5 + np.sin(2 * np.pi * mf(38) * t) * 0.3 + np.sin(2 * np.pi * mf(39) * t) * 0.2
        h = bp(shaped_noise(n, r, -3), 2500, 6000) * smooth_random(n, 0.3, r, 0.0, 1.0) * 0.08
        return x * smooth_random(n, 0.4, r, 0.75, 1.0) + h
    out += GM._cont(rot, L) * 0.25
    out += GM._cont(_drone(r, (50, 57), 26, "ah"), L) * 0.12
    roots = (35, 31, 38, 33)  # theme_grieta's Bm G D A, now under a D drone that will not move
    for bar in range(bars):
        t0 = bar * bar_s
        for b in (0.0, 2.0):  # the golem's own footsteps, heavy
            mix_at(out, pan(GM._kick(r), 0.0) * 0.55, t0 + b * beat, wrap=True)
        mix_at(out, pan(GM._kick(r), 0.0) * 0.3, t0 + 3.5 * beat, wrap=True)
        for s in range(8):
            mix_at(out, pan(_pebble(r, 1500, 5000), r.uniform(-0.5, 0.5)) * (0.06 if s % 2 else 0.09), t0 + s * beat / 2, wrap=True)
        if bar % 4 == 0:
            mix_at(out, pan(GM._taiko(r), 0.0) * 0.55, t0, wrap=True)
    _ostinato(out, r, roots, (0, 7, 12, 7, 1, 7, 13, 7), bars, bar_s, beat, gain=(0.26, 0.19))  # fifths bent by the b2
    golem = lambda f, rr: GM.litho(f, 3.0, rr, decay=1.3, strike=0.1) + 0.6 * GM.litho(f * 2 ** (-40 / 1200), 3.0, rr, decay=1.3, strike=0.1)
    for bar in (2, 10):  # the golem's motif, with its shadow 40 cents under it
        GM._place_motif(out, (69, 76, 74, 71), bar * bar_s, beat, r, golem, 0.3, -0.2)
    for bar in (6, 14):  # answered by the twisted motif
        GM._place_motif(out, GM.TWISTED, bar * bar_s, beat, r, _sick_bell, 0.1, 0.3)
        GM._place_motif(out, GM.TWISTED, bar * bar_s + beat * 0.5, beat, r, _sick_bell, 0.05, -0.4)
    out += GM._cont(_shimmer(r, (87, 88, 94), 8 * bar_s), L) * 0.012
    if phase >= 2:
        r2 = rng(35500)
        for bar in range(bars):
            t0 = bar * bar_s
            for b in (1.0, 3.0):
                mix_at(out, pan(GM._stone_snare(r2), 0.1) * 0.3, t0 + b * beat, wrap=True)
            if bar % 2 == 1:
                mix_at(out, pan(GM._taiko(r2), 0.0) * 0.4, t0, wrap=True)
            _shaker(out, r2, t0, beat, (0.04, 0.07))
        for bar in (4, 12):
            GM._place_motif(out, GM.TWISTED, bar * bar_s, beat, r2, _heavy, 0.16, 0.15)
    if phase >= 3:
        r3 = rng(35700)
        for bar in range(bars):
            t0 = bar * bar_s
            for k in range(4):
                mix_at(out, pan(GM._kick(r3), (-0.2, 0.2)[k % 2]) * (0.22 + 0.06 * k), t0 + (3 + k * 0.25) * beat, wrap=True)
            mix_at(out, pan(GM._taiko(r3), 0.0) * 0.35, t0 + 2.0 * beat, wrap=True)

        def high(T):
            x = choir(mf(69), T, r3, vowel="ah", voices=3, attack=1.5, release=1.5) * 0.5
            x += choir(mf(75), T, r3, vowel="eh", voices=3, attack=1.5, release=1.5) * 0.35
            x += choir(mf(74), T, r3, vowel="ah", voices=2, attack=1.5, release=1.5) * 0.25
            return x
        out += GM._cont(high, L) * 0.08
        for bar in (0, 8):  # both motifs at once: the golem and its shadow
            GM._place_motif(out, (81, 88, 86, 83), bar * bar_s, beat, r3, lambda f, rr: GM.litho(f, 3.0, rr, decay=1.2, strike=0.1), 0.14, -0.35)
            GM._place_motif(out, tuple(m + 12 for m in GM.TWISTED), bar * bar_s, beat, r3, _sick_bell, 0.06, 0.35)
    return GM._verb(lp(out, 10000), r, rt=2.4, wet=0.27, damp=4500)


def boss_sombra():
    """Phase 1 of La Sombra's theme (38.4 s loop)."""
    return _sombra(1)


def boss_sombra_2():
    """Phase 2: phase 1 plus snare, taiko and the heavy twisted motif, same grid."""
    return _sombra(2)


def boss_sombra_3():
    """Phase 3: phase 2 plus kick runs, the high choir and both motifs at once, same grid."""
    return _sombra(3)
