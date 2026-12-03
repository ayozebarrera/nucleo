#!/usr/bin/env python3
"""Observations on looping WAVs (no verdicts): duration, integrated LUFS, true peak, and the loop seam.

Usage: tools/audio/.venv/bin/python tools/audio/synth/check_music.py Assets/Audio/Music/*.wav

Seam: the sample step from the last sample to the first (|x[0] - x[-1]|) compared with the 99.9th percentile of all
sample-to-sample steps inside the clip, and the RMS of the last 5 ms against the first 5 ms. A seam step well above the
clip's own large steps would be a click; a seam step inside the clip's ordinary range is not distinguishable from music.
"""
import sys
import wave
import os

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dsp  # noqa: E402


def load(path):
    with wave.open(path, "rb") as w:
        sr, ch, n = w.getframerate(), w.getnchannels(), w.getnframes()
        x = np.frombuffer(w.readframes(n), dtype="<i2").astype(np.float64) / 32768.0
    return sr, x.reshape(-1, ch)


def main(paths):
    print(f"{'clip':22s} {'dur s':>7s} {'LUFS':>6s} {'dBTP':>6s} {'seam step':>10s} {'p99.9 step':>10s} {'ratio':>6s} {'rms end/start dB':>17s}")
    for p in paths:
        sr, x = load(p)
        mono = x.mean(axis=1)
        dsp_sr = dsp.SR
        dsp.SR = sr  # the loudness meter reads dsp.SR for its block sizes and K-weighting
        try:
            lufs = dsp.lufs_integrated(x if x.shape[1] > 1 else mono)
            tp = dsp.true_peak_db(x if x.shape[1] > 1 else mono)
        finally:
            dsp.SR = dsp_sr
        steps = np.abs(np.diff(x, axis=0)).max(axis=1)
        seam = np.abs(x[0] - x[-1]).max()
        p999 = np.percentile(steps, 99.9)
        k = int(sr * 0.005)
        rms = lambda a: np.sqrt(np.mean(a ** 2)) + 1e-12
        drms = 20 * np.log10(rms(mono[-k:]) / rms(mono[:k]))
        print(f"{os.path.basename(p):22s} {len(x) / sr:7.2f} {lufs:6.1f} {tp:6.1f} {seam:10.5f} {p999:10.5f} {seam / max(p999, 1e-9):6.2f} {drms:17.2f}")


if __name__ == "__main__":
    main(sys.argv[1:])
