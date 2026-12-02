#!/usr/bin/env bash
# Puts two galleries side by side: writes <out-dir>/index.html, a contact sheet with one row per capture name,
# ANTES (before) on the left and DESPUÉS (after) on the right, both at the game's real size (click = full size).
# The PNGs are copied into <out-dir>/antes and <out-dir>/despues so the sheet stands on its own.
# Each row also shows how much the two images differ (mean colour difference on a 160x90 thumbnail made with
# sips, in % of full scale) and the share of thumbnail pixels that changed visibly. Animated details (fireflies,
# swaying leaves) always move a little; the numbers are observations to sort by, never a verdict.
#
# Usage: tools/qa/comparar.sh <before-dir> <after-dir> <out-dir>
#   Typical: before = galeria.sh --app <main Nucleo.app>, after = galeria.sh on the branch build.
# Names present on only one side are listed too (new or removed captures). Needs only sips and /usr/bin/python3.
set -euo pipefail
[[ $# -eq 3 ]] || { echo "usage: $0 <before-dir> <after-dir> <out-dir>"; exit 2; }
exec /usr/bin/python3 - "$1" "$2" "$3" <<'PY'
import html, os, shutil, struct, subprocess, sys, tempfile
before, after, out = (os.path.abspath(p) for p in sys.argv[1:4])
os.makedirs(os.path.join(out, "antes"), exist_ok=True); os.makedirs(os.path.join(out, "despues"), exist_ok=True)
tmp = tempfile.mkdtemp(prefix="nucleo-comparar-")

def thumb(png):
    """160x90 RGB thumbnail via sips -> BMP (uncompressed, trivial to read)."""
    dst = os.path.join(tmp, f"{abs(hash(png))}.bmp")
    subprocess.run(["sips", "-s", "format", "bmp", "-z", "90", "160", png, "--out", dst], capture_output=True, check=True)
    d = open(dst, "rb").read()
    off = struct.unpack_from("<I", d, 10)[0]; w, h = struct.unpack_from("<ii", d, 18); bpp = struct.unpack_from("<H", d, 28)[0]
    step = bpp // 8; row = (w * step + 3) & ~3
    px = []
    for y in range(abs(h)):
        base = off + y * row
        for x in range(w):
            b, g, r = d[base + x * step: base + x * step + 3]
            px.append((r, g, b))
    return px

def diff(a, b):
    if len(a) != len(b) or not a:
        return None, None
    tot = 0; changed = 0
    for (r1, g1, b1), (r2, g2, b2) in zip(a, b):
        d = abs(r1 - r2) + abs(g1 - g2) + abs(b1 - b2)
        tot += d; changed += d > 48
    return 100.0 * tot / (len(a) * 765), 100.0 * changed / len(a)

names_b = {f[:-4] for f in os.listdir(before) if f.endswith(".png")}
names_a = {f[:-4] for f in os.listdir(after) if f.endswith(".png")}
rows = []
for n in sorted(names_b | names_a):
    b = os.path.join(before, n + ".png"); a = os.path.join(after, n + ".png")
    if n in names_b: shutil.copy(b, os.path.join(out, "antes", n + ".png"))
    if n in names_a: shutil.copy(a, os.path.join(out, "despues", n + ".png"))
    mean = share = None
    if n in names_b and n in names_a:
        mean, share = diff(thumb(b), thumb(a))
    rows.append((n, n in names_b, n in names_a, mean, share))
shutil.rmtree(tmp, ignore_errors=True)

def cell(side, n, present):
    if not present:
        return '<td class="none">(no existe)</td>'
    src = f"{side}/{html.escape(n)}.png"
    return f'<td><a href="{src}"><img src="{src}" loading="lazy"></a></td>'

h = ["<!doctype html><meta charset='utf-8'><title>Comparación ANTES | DESPUÉS</title><style>",
     "body{background:#111;color:#e8dcc0;font:14px monospace;margin:12px}",
     "table{border-collapse:collapse}td,th{padding:4px 6px;vertical-align:top}",
     "img{width:960px;image-rendering:pixelated;display:block}",
     "th{color:#f0b060;text-align:left}.none{color:#a55;width:960px}.n{color:#f0b060;font-size:16px;padding-top:18px}",
     "</style>",
     f"<h1>ANTES | DESPUÉS</h1><p>antes: {html.escape(before)}<br>después: {html.escape(after)}</p>",
     "<p>Diferencia = media de color en miniatura 160x90 (%) · píxeles cambiados (%). Observaciones, no veredicto: "
     "las luciérnagas y las hojas siempre se mueven un poco.</p>",
     "<p>Índice: " + " ".join(f'<a href="#{html.escape(r[0])}">{html.escape(r[0])}</a>' for r in rows) + "</p>",
     "<table>"]
txt = []
for n, hb, ha, mean, share in rows:
    tag = "solo antes" if not ha else "nueva" if not hb else f"diferencia {mean:.2f}% · {share:.1f}% píxeles" if mean is not None else "tamaños distintos"
    txt.append(f"{n:<34} {tag}")
    h.append(f'<tr><td colspan=2 class="n" id="{html.escape(n)}">{html.escape(n)} — {html.escape(tag)}</td></tr>')
    h.append("<tr>" + cell("antes", n, hb) + cell("despues", n, ha) + "</tr>")
h.append("</table>")
open(os.path.join(out, "index.html"), "w", encoding="utf-8").write("\n".join(h))
open(os.path.join(out, "diferencias.txt"), "w", encoding="utf-8").write("\n".join(txt) + "\n")
print("\n".join(txt))
print(f"comparar: {len(rows)} capturas -> {os.path.join(out, 'index.html')}")
PY
