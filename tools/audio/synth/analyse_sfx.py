#!/usr/bin/env python3
"""Objective check of synthesised one-shots (nobody can listen from here). For each named clip in Assets/Audio/Sfx:
duration, sample peak (dBFS), RMS over the part above -40 dB of the peak (dBFS), momentary-max loudness, spectral
centroid, the share of energy per band and the dominant band, plus an envelope sketch (attack to peak, time to -20 dB).
Also re-renders each recipe to check it has no NaN/inf before normalisation. The RMS range and the high-band share of
the existing Sfx set (every one-shot not in the list) are the reference the new clips are checked against.

Usage: tools/audio/.venv/bin/python tools/audio/synth/analyse_sfx.py OUT.md name [name ...]
Exits 1 when any clip fails a check.
"""
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import dsp  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SFX = os.path.join(REPO, "Assets", "Audio", "Sfx")
BANDS = [("sub <120", 0, 120), ("grave 120-500", 120, 500), ("medio 500-2k", 500, 2000),
         ("presencia 2-5k", 2000, 5000), ("agudo >5k", 5000, 30000)]


def read(path):
    with wave.open(path, "rb") as w:
        sr, n, ch = w.getframerate(), w.getnframes(), w.getnchannels()
        x = np.frombuffer(w.readframes(n), dtype=np.int16).astype(float) / 32768.0
    if ch > 1:
        x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


def stats(x, sr):
    peak = np.max(np.abs(x))
    active = np.abs(x) > peak * 0.01
    seg = x[np.argmax(active): len(x) - np.argmax(active[::-1])]
    rms = np.sqrt(np.mean(seg ** 2))
    spec = np.abs(np.fft.rfft(x)) ** 2
    f = np.fft.rfftfreq(len(x), 1 / sr)
    tot = spec.sum() + 1e-20
    shares = [spec[(f >= lo) & (f < hi)].sum() / tot for _, lo, hi in BANDS]
    env = np.sqrt(np.convolve(x ** 2, np.ones(441) / 441, mode="same"))
    ip = int(np.argmax(env))
    after = np.nonzero(env[ip:] < env[ip] * 0.1)[0]
    return dict(dur=len(x) / sr, peak=20 * np.log10(peak + 1e-12), rms=20 * np.log10(rms + 1e-12),
                lufs=dsp.lufs_momentary_max(x) if sr == dsp.SR else float("nan"),
                centroid=float((f * spec).sum() / tot), shares=shares, dom=BANDS[int(np.argmax(shares))][0],
                attack=ip / sr, decay=(after[0] / sr) if len(after) else len(x) / sr - ip / sr)


def main(argv):
    out, names = argv[0], argv[1:]
    import build  # the recipe list, to re-render and check for NaN
    recipes = {e[1]: e[2] for e in build.E}
    ref = []
    for fn in sorted(os.listdir(SFX)):
        nm = fn[:-4]
        if fn.endswith(".wav") and nm not in names and "loop" not in nm:
            x, sr = read(os.path.join(SFX, fn))
            ref.append((nm, stats(x, sr)))
    rms_lo, rms_hi = min(s["rms"] for _, s in ref), max(s["rms"] for _, s in ref)
    hi_ref = max(s["shares"][4] for _, s in ref)
    rows, fails = [], 0
    for nm in names:
        x, sr = read(os.path.join(SFX, nm + ".wav"))
        s = stats(x, sr)
        raw = np.asarray(recipes[nm]())
        finite = bool(np.all(np.isfinite(raw)))
        checks = {"finito": finite, "pico<=-1": s["peak"] <= -1.0, "dur 0,3-6 s": 0.3 <= s["dur"] <= 6.0,
                  "RMS en rango": rms_lo - 0.5 <= s["rms"] <= rms_hi + 0.5, "agudos<=ref": s["shares"][4] <= hi_ref}
        ok = all(checks.values())
        fails += 0 if ok else 1
        rows.append((nm, s, ok, [k for k, v in checks.items() if not v]))
        print(f"{nm:22s} {s['dur']:5.2f}s pico {s['peak']:6.1f} RMS {s['rms']:6.1f} cent {s['centroid']:6.0f} Hz {s['dom']:16s} {'OK' if ok else 'FALLO ' + str(rows[-1][3])}")
    with open(out, "w") as fh:
        fh.write("# Sonidos propios de criaturas y jefes: resumen objetivo\n\n")
        fh.write("Generado por `tools/audio/synth/analyse_sfx.py`. **Nada de esto se ha escuchado**: son medidas numéricas "
                 "de los WAV en `Assets/Audio/Sfx/` (44,1 kHz, 16 bits, mono).\n\n")
        fh.write(f"Referencia (los {len(ref)} one-shots ya existentes): RMS de {rms_lo:.1f} a {rms_hi:.1f} dBFS; "
                 f"máxima parte de energía por encima de 5 kHz {hi_ref * 100:.1f} %.\n\n")
        fh.write("Comprobaciones por clip: receta sin NaN/inf, pico de muestra ≤ −1 dBFS, duración 0,3–6 s, RMS dentro del "
                 "rango de referencia, energía >5 kHz no mayor que la del sonido existente más brillante.\n\n")
        fh.write("| Clip | Dur. (s) | Pico (dBFS) | RMS (dBFS) | LUFS mom. máx | Centroide (Hz) | Banda dominante | "
                 "sub/grave/medio/pres./agudo (%) | Ataque (s) | Caída a −20 dB (s) | Resultado |\n")
        fh.write("|---|---|---|---|---|---|---|---|---|---|---|\n")
        for nm, s, ok, bad in rows:
            sh = "/".join(f"{v * 100:.0f}" for v in s["shares"])
            fh.write(f"| `{nm}` | {s['dur']:.2f} | {s['peak']:.1f} | {s['rms']:.1f} | {s['lufs']:.1f} | {s['centroid']:.0f} | "
                     f"{s['dom']} | {sh} | {s['attack']:.2f} | {s['decay']:.2f} | {'OK' if ok else 'FALLO: ' + ', '.join(bad)} |\n")
    print(f"{len(rows)} clips, {fails} con fallo -> {os.path.relpath(out, REPO)}")
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
