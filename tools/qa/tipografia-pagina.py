#!/usr/bin/env python3
"""Writes production/qa/evidence/tipografia/index.html: the same screens with each font side by side (rama tipografia).

Usage: tipografia-pagina.py <evidence dir>   (it holds actual/, A/, B/, C/ with the same PNG names and hoja.png each)
Click a picture: full screen at the game's real size (1920x1080, one image pixel per screen pixel); left/right change
the font, up/down the screen, Esc closes. Emits a page, never a verdict.
"""
import html, os, sys

D = os.path.abspath(sys.argv[1])
FONTS = [("actual", "Actual", "la 5x7 de ahora"),
         ("A", "A · Tallada", "cortes de cincel: esquinas sesgadas arriba-izquierda y abajo-derecha, pies en cuña, mayúsculas de 8"),
         ("B", "B · Raíz", "redonda y baja: mayúsculas de 6, minúsculas de 4, astas que brotan y se enroscan como raíces"),
         ("C", "C · Columna", "inscripción alta y estrecha: mayúsculas de 8 y 4 de ancho, cinturas altas, líneas ~20 % más cortas")]
SCREENS = [("hoja", "Hoja de muestra (ampliada x4)"), ("1-menu", "Menú principal"), ("2-hud-aviso", "HUD + «Pulsa ↑ para hablar»"),
           ("3-dialogo", "Diálogo del amigo"), ("4-mapa", "Mapa (Zona)"), ("4b-inventario", "Inventario"),
           ("5-controles", "Controles"), ("x1-tienda", "Más: tienda"), ("x2-logros", "Más: logros"),
           ("x3-opciones", "Más: opciones"), ("x4-pausa", "Más: pausa"), ("x5-mapa-mundo", "Más: mapa del mundo"),
           ("x6-ingles-1", "Más: inglés, aviso"), ("x6-ingles-2", "Más: inglés, diálogo")]
SCREENS = [(n, t) for n, t in SCREENS if any(os.path.exists(os.path.join(D, f, n + ".png")) for f, _, _ in FONTS)]

rows = []
for i, (n, t) in enumerate(SCREENS):
    cells = "".join(
        f'<figure><img loading="lazy" src="{f}/{n}.png" data-s="{i}" data-f="{j}"><figcaption>{html.escape(name)}</figcaption></figure>'
        if os.path.exists(os.path.join(D, f, n + ".png")) else f"<figure class=none>{html.escape(name)}: sin captura</figure>"
        for j, (f, name, _) in enumerate(FONTS))
    rows.append(f'<section><h2>{html.escape(t)}</h2><div class=row>{cells}</div></section>')

legend = "".join(f"<li><b>{html.escape(name)}</b>: {html.escape(desc)}</li>" for _, name, desc in FONTS)
page = f"""<!doctype html><html lang=es><meta charset=utf-8><title>Nucleo · tipografía A/B/C</title>
<style>
body{{background:#17151a;color:#ece3cc;font:15px/1.4 system-ui,sans-serif;margin:24px}}
h1{{color:#f5b45c;font-size:22px;margin:0 0 6px}} h2{{color:#f2d27a;font-size:16px;margin:28px 0 8px}}
.row{{display:grid;grid-template-columns:repeat(4,1fr);gap:10px}}
figure{{margin:0}} img{{width:100%;image-rendering:pixelated;cursor:zoom-in;border:1px solid #3d3a33;display:block}}
figcaption{{color:#8f8a78;font-size:13px;margin-top:3px}} .none{{color:#8f8a78;border:1px dashed #3d3a33;padding:20px}}
ul{{color:#c9c0a8}} code{{color:#f2d27a}}
#v{{position:fixed;inset:0;background:#000;display:none;overflow:auto;z-index:9}} #v img{{width:auto;max-width:none;border:0;cursor:zoom-out;margin:auto}}
#v .tag{{position:fixed;left:12px;top:10px;background:#000c;color:#f5b45c;padding:4px 10px;font-size:15px}}
</style>
<h1>Tipografía de Nucleo: actual, A, B y C</h1>
<p>Las mismas pantallas con cada fuente, capturadas con la build de prueba a 1920x1080 (zoom real del juego). Se arranca con
<code>-nucleoFont A|B|C</code>; sin el flag, la actual. Ninguna es la de serie todavía: al elegir, se queda solo la elegida.</p>
<ul>{legend}</ul>
<p>Pulsa una imagen para verla a pantalla completa al tamaño real; <b>← →</b> cambian de fuente, <b>↑ ↓</b> de pantalla, <b>Esc</b> cierra.
Ninguna letra es más ancha que la actual, así que ningún texto maquetado crece (las líneas de B son un 1 % más cortas y las de C un 20 %).</p>
{''.join(rows)}
<div id=v><span class=tag></span><img></div>
<script>
const F={[name for _, name, _ in FONTS]!r}, K={[f for f, _, _ in FONTS]!r}, S={[n for n, _ in SCREENS]!r}, T={[t for _, t in SCREENS]!r};
const v=document.getElementById('v'), vi=v.querySelector('img'), tag=v.querySelector('.tag'); let s=0,f=0;
function show(){{vi.src=K[f]+'/'+S[s]+'.png'; tag.textContent=T[s]+' · '+F[f]; v.style.display='flex';}}
document.querySelectorAll('img[data-s]').forEach(i=>i.onclick=()=>{{s=+i.dataset.s;f=+i.dataset.f;show();}});
vi.onclick=()=>v.style.display='none';
document.onkeydown=e=>{{if(v.style.display!=='flex')return;
 if(e.key==='Escape')v.style.display='none'; else if(e.key==='ArrowRight'){{f=(f+1)%K.length;show();}}
 else if(e.key==='ArrowLeft'){{f=(f+K.length-1)%K.length;show();}} else if(e.key==='ArrowDown'){{s=(s+1)%S.length;show();}}
 else if(e.key==='ArrowUp'){{s=(s+S.length-1)%S.length;show();}} else return; e.preventDefault();}};
</script></html>
"""
open(os.path.join(D, "index.html"), "w", encoding="utf-8").write(page)
print(os.path.join(D, "index.html"))
