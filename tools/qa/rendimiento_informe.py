#!/usr/bin/env python3
"""Writes production/qa/rendimiento/informe.md (Spanish) from the runs of tools/qa/rendimiento.sh.

Usage: rendimiento_informe.py <production/qa/rendimiento> <tag>
Reads <dir>/<tag>/*.rooms.csv, *.info.txt, *.wall, *.log and build.txt; when <dir>/antes exists and <tag> is another run,
adds an "antes | después" table. <dir>/analisis.md (written by a person) is included verbatim at the end.
It flags numbers against the budgets; it never decides whether the game is fast enough.
"""
import csv, os, re, sys

D, TAG = sys.argv[1], sys.argv[2]
RUN = os.path.join(D, TAG)
MIN_FPS = 200.0      # uncapped on the M4: under this the room has little headroom for a modest laptop
BUDGET = 1000 / 60   # ms


def rows(path):
    if not os.path.exists(path):
        return []
    with open(path, newline="") as f:
        return list(csv.DictReader(f))


def kv(path):
    out = {}
    if os.path.exists(path):
        for line in open(path, errors="replace"):
            for m in re.finditer(r"(\w+)=(\S+)", line):
                out.setdefault(m.group(1), m.group(2))
    return out


def num(r, k, d=-1.0):
    try:
        return float(r.get(k, d))
    except (TypeError, ValueError):
        return d


def flags(r):
    f = []
    if num(r, "avg_fps") < MIN_FPS: f.append("<200 fps")
    if num(r, "max_ms") > BUDGET: f.append(f"pico {num(r, 'max_ms'):.0f} ms")
    if num(r, "gc_frame_share") > 0.5: f.append("GC cada frame")
    return ", ".join(f)


def fmt(v, p=0):
    return "—" if v < 0 else f"{v:.{p}f}"


HEAD = "| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|---|"


def line(r):
    return (f"| {r['label']} | {fmt(num(r,'avg_fps'))} | {fmt(num(r,'low1_fps'))} | {fmt(num(r,'avg_ms'),2)} | {fmt(num(r,'max_ms'),1)} | "
            f"{int(num(r,'spikes_over_16_7ms',0))} | {fmt(num(r,'main_ms'),2)} | {fmt(num(r,'render_ms'),2)} | {fmt(num(r,'gpu_ms'),2)} | "
            f"{fmt(num(r,'gc_bytes_per_frame'))} | {fmt(num(r,'draw_calls'))} | {fmt(num(r,'setpass'))} | {fmt(num(r,'triangles'))} | {flags(r)} |")


def table(rs):
    return HEAD + "\n" + "\n".join(line(r) for r in rs) if rs else "_(sin datos)_"


out = []
info_t = kv(os.path.join(RUN, "titulo.info.txt"))
info_r = kv(os.path.join(RUN, "recorrido.info.txt"))
build = kv(os.path.join(RUN, "build.txt"))
tour = rows(os.path.join(RUN, "recorrido.rooms.csv"))
bosses = [r for b in ["G11", "B10", "M3", "F6", "L8", "R9", "N2"] for r in rows(os.path.join(RUN, f"jefe-{b}.rooms.csv"))]
bosses += [r for b in ["G11", "B10", "F6"] for r in rows(os.path.join(RUN, f"activo-{b}.rooms.csv"))]
vs = rows(os.path.join(RUN, "vsync-salas.rooms.csv")) + rows(os.path.join(RUN, "vsync-jefe.rooms.csv"))
modals = rows(os.path.join(RUN, "pantallas-jefe.rooms.csv")) + rows(os.path.join(RUN, "pantallas-guardian.rooms.csv")) + rows(os.path.join(RUN, "pantallas-forja.rooms.csv")) + rows(os.path.join(RUN, "pantallas-sala.rooms.csv"))
title_rows = rows(os.path.join(RUN, "titulo.rooms.csv"))

out.append("# Rendimiento: medidas (Apple M4, 16 GB)\n")
out.append(f"Generado por `tools/qa/rendimiento.sh` + `tools/qa/rendimiento_informe.py` (corrida `{TAG}`). Datos crudos en "
           f"`production/qa/rendimiento/{TAG}/` (CSV por frame y por sección, `*.info.txt`, logs). Solo observaciones: los "
           "avisos marcan números frente a los presupuestos, no deciden nada.\n")
out.append("**Presupuestos.** Objetivo: 60 fps estables en un portátil Windows modesto. En el M4 sin límite (vsync off) se "
           f"marca toda sección con media < {MIN_FPS:.0f} fps, con algún frame > 16,7 ms o con asignaciones de GC en más de la "
           "mitad de los frames. Los primeros 0,75 s de cada sección (la carga de la sala) no cuentan en la media: van en "
           "«carga».\n")
out.append("**Contadores.** " + (f"Ventana {info_r.get('screen', info_t.get('screen', '?'))}, GPU {info_r.get('gpu', '?')} ({info_r.get('api', '?')}), "
           f"build de desarrollo: {info_r.get('development_build', info_t.get('development_build', '?'))}. "
           f"Válidos en esta build: GC en frame={info_t.get('gc_in_frame', '?')}, Main Thread={info_t.get('main_thread', '?')}, "
           f"draw calls={info_t.get('draw_calls', '?')}, batches={info_t.get('batches', '?')}, SetPass={info_t.get('setpass', '?')}, "
           f"triángulos={info_t.get('triangles', '?')}, memoria total={info_t.get('total_used', '?')}; tiempos CPU/GPU por "
           f"FrameTimingManager: {info_t.get('frame_timing_stats', '?')}. Sin el contador de GC (no existe en builds de release) "
           "los bytes por frame salen del crecimiento del heap gestionado (`GC.GetTotalMemory`); un frame con recolección cuenta como desconocido.\n"))

# startup
wall = kv(os.path.join(RUN, "titulo.wall")).get("wall_first_frame_s", "?")
out.append("## Arranque, carga de salas, memoria y tamaño\n")
out.append(f"- **Arranque hasta el título:** {wall} s de reloj desde `open` hasta el primer frame del título "
           f"({info_t.get('first_frame_s', '?')} s según el propio motor, `realtimeSinceStartup`).")
if title_rows:
    t = title_rows[0]
    out.append(f"- **Pantalla de título:** {fmt(num(t,'avg_fps'))} fps de media, 1% low {fmt(num(t,'low1_fps'))}, "
               f"frame más lento {fmt(num(t,'max_ms'))} ms, {fmt(num(t,'draw_calls'))} draw calls.")
loads = []
for l in open(os.path.join(RUN, "recorrido.info.txt"), errors="replace") if os.path.exists(os.path.join(RUN, "recorrido.info.txt")) else []:
    m = re.match(r"load=(\S+),([\d.]+)", l)
    if m: loads.append((m.group(1), float(m.group(2))))
if loads:
    ls = sorted(v for _, v in loads)
    worst = sorted(loads, key=lambda x: -x[1])[:5]
    out.append(f"- **Carga de sala (LoadRoom síncrono, {len(loads)} salas):** mediana {ls[len(ls)//2]:.0f} ms, máximo {ls[-1]:.0f} ms. "
               "Las más lentas: " + ", ".join(f"{k} {v:.0f} ms" for k, v in worst) + ". La transición de puerta del juego tapa la carga con el fundido a negro.")
if tour:
    mem0 = next((num(r, "mem_start_mb") for r in tour if num(r, "mem_start_mb") > 0), -1)
    mem1 = num(tour[-1], "mem_end_mb")
    peak = max(num(r, "mem_end_mb") for r in tour)
    out.append(f"- **Memoria en el recorrido largo ({len(tour)} salas):** {mem0:.0f} MB al empezar, {mem1:.0f} MB al acabar, pico {peak:.0f} MB "
               f"(memoria total usada por el player). Recolecciones gen0 en el recorrido: {info_r.get('gc_collections_gen0', '?')}.")
if build:
    out.append(f"- **Tamaño:** app de macOS (test) {int(build.get('app_kb', 0))/1024:.0f} MB" +
               (f"; zip de Windows {int(build['windows_zip_kb'])/1024:.0f} MB" if "windows_zip_kb" in build else "") + ".")
out.append("")

# tour
if tour:
    out.append("## Recorrido: todas las salas (sin límite de fps)\n")
    worst = sorted(tour, key=lambda r: num(r, "avg_fps"))[:10]
    out.append("**Las 10 salas más lentas (fps medio):**\n")
    out.append(table(worst) + "\n")
    out.append("<details><summary>Todas las salas</summary>\n")
    out.append(table(tour) + "\n")
    out.append("</details>\n")
if bosses:
    out.append("## Jefes (~30 s de pelea con el piloto de combate, invulnerable, sin límite)\n")
    out.append("El piloto de combate no llega a pelear con G11, B10 ni F6 (se queda a la entrada y el jefe sigue quieto): sus filas "
               "`jefe-…` miden la sala del jefe en reposo. Las filas `jefe-activo-…` repiten esas tres con `-nucleoBossWake 60` "
               "(el jefe despierta al momento y va a por el gólem).\n")
    out.append(table(bosses) + "\n")
if vs:
    out.append("## Ajustes reales (vsync 1, tope de 60 fps)\n")
    info_v = kv(os.path.join(RUN, "vsync-salas.info.txt"))
    out.append(f"Ajustes en esa corrida: vsync={info_v.get('vsync', '?')}, targetFrameRate={info_v.get('targetFrameRate', '?')} "
               "(los pone `ZoneGame.Awake`; `QualitySettings` trae vSyncCount 0 en sus dos niveles). La ventana va oculta "
               "(`open -g -j`): macOS puede no sincronizar una ventana tapada igual que una visible.\n")
    out.append(table(vs) + "\n")
if modals:
    out.append("## Pantallas abiertas (pausa, mapa, inventario, opciones)\n")
    out.append("Cada pantalla se abre 4 s (la sección «+pantalla»), en las peleas con L8 y con G11 (esta solo desde la corrida `despues`) y en la sala G3.\n")
    out.append(table(modals) + "\n")
    for name in ["pantallas-jefe", "pantallas-guardian", "pantallas-forja", "pantallas-sala"]:
        lp = os.path.join(RUN, name + ".log")
        if not os.path.exists(lp): continue
        snaps = [l.strip()[len("[Perf] modal "):] for l in open(lp, errors="replace") if l.startswith("[Perf] modal ")]
        if snaps:
            out.append(f"Estado del mundo al abrir y cerrar cada pantalla ({name}; `time` es el reloj del juego):\n")
            out.append("```\n" + "\n".join(snaps) + "\n```\n")

# before / after
if TAG != "antes" and os.path.isdir(os.path.join(D, "antes")):
    out.append("## Antes | después\n")
    out.append("| Sección | fps antes | fps después | 1% low antes | 1% low después | ms máx antes | después | CPU main antes | después | GPU antes | después | GC B/frame antes | después |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|")
    for f in ["recorrido", "jefe-G11", "jefe-B10", "jefe-M3", "jefe-F6", "jefe-L8", "jefe-R9", "jefe-N2", "titulo", "pantallas-jefe", "pantallas-sala", "vsync-salas", "vsync-jefe"]:
        a = {r["label"]: r for r in rows(os.path.join(D, "antes", f + ".rooms.csv"))}
        b = {r["label"]: r for r in rows(os.path.join(RUN, f + ".rooms.csv"))}
        keys = list(a)
        if f == "recorrido":  # the 10 slowest before, and the tour's mean
            keys = [r["label"] for r in sorted(a.values(), key=lambda r: num(r, "avg_fps"))[:10]]
        for k in keys:
            if k not in b: continue
            x, y = a[k], b[k]
            out.append(f"| {f + ': ' if f.startswith('vsync') else ''}{k} | {fmt(num(x,'avg_fps'))} | {fmt(num(y,'avg_fps'))} | {fmt(num(x,'low1_fps'))} | {fmt(num(y,'low1_fps'))} | "
                       f"{fmt(num(x,'max_ms'),1)} | {fmt(num(y,'max_ms'),1)} | {fmt(num(x,'main_ms'),2)} | {fmt(num(y,'main_ms'),2)} | "
                       f"{fmt(num(x,'gpu_ms'),2)} | {fmt(num(y,'gpu_ms'),2)} | {fmt(num(x,'gc_bytes_per_frame'))} | {fmt(num(y,'gc_bytes_per_frame'))} |")
        if f == "recorrido" and a and b:
            def mean(d): return sum(num(r, "avg_fps") for r in d.values()) / len(d)
            out.append(f"| (media de las {len(a)} salas) | {mean(a):.0f} | {mean(b):.0f} | | | | | | | | | | |")
            def m0(d): return next((num(r, "mem_start_mb") for r in d.values() if num(r, "mem_start_mb") > 0), -1)
            ma = (m0(a), num(list(a.values())[-1], "mem_end_mb"))
            mb = (m0(b), num(list(b.values())[-1], "mem_end_mb"))
            mem_note = f"Memoria del recorrido: antes {ma[0]:.0f} → {ma[1]:.0f} MB; después {mb[0]:.0f} → {mb[1]:.0f} MB."
    out.append("")
    if "mem_note" in dir(): out.append(mem_note + "\n")

an = os.path.join(D, "analisis.md")
if os.path.exists(an):
    out.append(open(an).read())
open(os.path.join(D, "informe.md"), "w").write("\n".join(out) + "\n")
print("informe:", os.path.join(D, "informe.md"))
