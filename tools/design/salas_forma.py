"""Shape helpers for the world-C blockout rooms (design/mapa/mundo-c.html): caves whose floor and ceiling wander a
little, so rooms stop reading as boxes. Deterministic (no random): the same arguments always carve the same cells."""
import math


def _wave(x, seed, amp):
    """Smooth offset in 0..amp for column x (two slow sines, rounded)."""
    v = 0.5 + 0.35 * math.sin(x * 0.21 + seed * 1.7) + 0.15 * math.sin(x * 0.53 + seed * 3.1)
    return int(round(max(0.0, min(1.0, v)) * amp))


def cave(r, x0, y0, x1, y1, ch=".", top=1, bottom=1, seed=0):
    """Carve columns x0..x1 from y0..y1, the ceiling lowered by up to `top` rows and the floor raised by up to `bottom`
    rows, both changing at most one row between neighbouring columns (always walkable with a 2 m jump)."""
    for x in range(x0, x1 + 1):
        t = y0 + _wave(x, seed, top)
        b = y1 - _wave(x, seed + 11, bottom)
        if b >= t:
            r.carve(x, t, x, b, ch)
    return r


def flood(r, x0, x1, surface, y1):
    """Turn every open cell ('.') of columns x0..x1 from row `surface` down to y1 into deep water '~'."""
    for y in range(surface, y1 + 1):
        for x in range(x0, x1 + 1):
            if r.g[y][x] == ".":
                r.g[y][x] = "~"
    return r


def sketch(r, rows, x0=0, y0=0):
    """Paint a hand-drawn block of rows (salas_lib legend) at column x0, row y0; a space keeps the cell under it. For
    rooms whose shape is drawn, not carved (design/mapa/salas-repetitivas.md: the Hornos and Cornisa shafts)."""
    for dy, row in enumerate(rows):
        assert x0 + len(row) <= r.w, f"{r.rid}: sketch row {y0 + dy} is {len(row)} wide"
        for dx, ch in enumerate(row):
            if ch != " ":
                r.g[y0 + dy][x0 + dx] = ch
    return r
