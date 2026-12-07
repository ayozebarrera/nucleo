#!/usr/bin/env bash
# Performance pass (nothing is judged here: tools/qa/rendimiento_informe.py writes the numbers and flags, a person reads them).
# Runs the test build hidden and muted with -nucleoPerf (Assets/Nucleo/Scripts/World/PerfProbe.cs), the player's save never
# touched (-nucleoNoSave / unattended runs), and writes production/qa/rendimiento/<tag>/ plus production/qa/rendimiento/informe.md:
#   titulo     startup to the title (wall clock from `open` to the first frame) and the title's own frames
#   recorrido  every room of every zone (-nucleoTour, -nucleoTourSettle s each, invulnerable), uncapped: fps, 1% low, spikes,
#              room load ms, memory at start vs end of the tour (leak check)
#   jefes      each boss fight for ~30 s played by the fight pilot (-nucleoPilot combate, invulnerable), uncapped
#   activos    G11, B10 and F6 again with -nucleoBossWake 60: the pilot does not reach those three (they stay idle in "jefes"),
#              so here the boss wakes at once and comes to the golem
#   vsync      a few rooms and one boss at the real settings (vsync 1, 60 fps cap): is it locked at 60?
#   pantallas  three boss fights (L8, G11, F6) and a normal room (G3) with the pause, map, inventory and options opened and closed on a script
#              (-nucleoPerfModals): frame cost with each screen open, and whether the world advanced under it
#   --perfil   instead of the above: a DEVELOPMENT build (tools/build/build-macos.sh --dev) records 120 frames of the deep profiler (every C# call)
#              in a room (G3), a boss fight (L8), the title and the map / inventory open over G3, and the Editor (batch) lists who allocates and the costliest
#              samples per frame: production/qa/rendimiento/<tag>/perfil-*.txt (development builds are slower: only for "where")
# Usage: tools/qa/rendimiento.sh [--tag antes|despues|...] [--no-build] [--settle 4] [--only titulo,recorrido,jefes,vsync,pantallas] [--perfil]
#   NUCLEO_APP=<Nucleo.app> uses that build (default Builds/macOS-test/Nucleo.app of this worktree; built unless --no-build).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
TAG=actual; BUILD=1; SETTLE=4; ONLY="titulo,recorrido,jefes,activos,vsync,pantallas"; PERFIL=0
while [[ $# -gt 0 ]]; do case "$1" in --tag) TAG="$2"; shift;; --no-build) BUILD=0;; --settle) SETTLE="$2"; shift;; --only) ONLY="$2"; shift;; --perfil) PERFIL=1;; *) echo "unknown arg $1"; exit 2;; esac; shift; done
if [[ $PERFIL -eq 1 ]]; then
  APP="${NUCLEO_APP:-$ROOT/Builds/macOS-perfdev/Nucleo.app}"
  if [[ $BUILD -eq 1 && -z "${NUCLEO_APP:-}" ]]; then "$ROOT/tools/build/build-macos.sh" --dev | tail -3; fi
else
  APP="${NUCLEO_APP:-$ROOT/Builds/macOS-test/Nucleo.app}"
  if [[ $BUILD -eq 1 && -z "${NUCLEO_APP:-}" ]]; then "$ROOT/tools/build/build-macos.sh" --test | tail -3; fi
fi
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 2; }
APP="$(cd "$APP" && pwd)"; BIN="$APP/Contents/MacOS"
OUT="$ROOT/production/qa/rendimiento/$TAG"; mkdir -p "$OUT"
pgrep -qf "$BIN" && { echo "this player is already running ($BIN); close it first"; exit 2; }
"$(dirname "$0")/identidad-unica.sh" "$APP"
du -sk "$APP" | awk '{print "app_kb=" $1}' > "$OUT/build.txt"
WIN="$ROOT/Builds/Windows/HeartOfTellur-windows.zip"; [[ -f "$WIN" ]] && du -sk "$WIN" | awk '{print "windows_zip_kb=" $1}' >> "$OUT/build.txt"
BASE=(-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute -nucleoNoSave)
want() { [[ ",$ONLY," == *",$1,"* ]]; }

# run <name> <limit s> args... : one hidden launch, waits for it to quit (killed past the limit); wall seconds to the first frame in <name>.wall
run() {
  local name="$1" limit="$2"; shift 2
  local log="$OUT/$name.log"; rm -f "${log:?}"
  local start; start=$(python3 -c 'import time; print(time.time())')
  open -g -j -n "$APP" --args "${BASE[@]}" -nucleoPerf "$OUT/$name.csv" -logFile "$log" "$@"
  local first=""
  for _ in $(seq 1 $((limit * 10))); do
    if [[ -z "$first" ]] && grep -qa "\[Perf\] first frame" "$log" 2>/dev/null; then first=$(python3 -c "import time; print(f'{time.time()-$start:.2f}')"); fi
    if ! pgrep -qf "$BIN" && [[ -s "$log" ]]; then break; fi
    sleep 0.1
  done
  pgrep -qf "$BIN" && { echo "  $name: still running after ${limit}s, killed"; pkill -f "$BIN" || true; sleep 1; }
  echo "wall_first_frame_s=${first:--1}" > "$OUT/$name.wall"
  echo "  $name: $(grep -ac '' "$OUT/$name.csv" 2>/dev/null || echo 0) frame rows, first frame after ${first:-?} s"
}

# Every room of every built zone, in file order (python reads the zone files).
ROOMS=$(python3 - "$ROOT/Assets/Nucleo/Data/Zones" <<'PY'
import json, os, sys
d = sys.argv[1]; order = ["pueblo", "grieta", "bosque", "sima", "aguas", "lagos", "hornos", "cornisa", "ruinas", "pozo", "nucleo"]
files = sorted((f[:-5] for f in os.listdir(d) if f.endswith(".json")), key=lambda z: order.index(z) if z in order else 99)
print(",".join(r["id"] for z in files for r in json.load(open(os.path.join(d, z + ".json")))["rooms"]))
PY
)
NROOMS=$(echo "$ROOMS" | tr ',' '\n' | wc -l | tr -d ' ')
# Powers on reaching each boss (tools/qa/jefe.sh)
K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS; K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
K_H=$K_R,SELLO,MEMORIA_1,MEMORIA_2,MEMORIA_3,MEMORIA_4
boss_keys() { case "$1" in G11) echo PURIFICAR,LIANAS,LOSA,INSCRIPCION,LEER;; B10) echo PURIFICAR,LIANAS,LEER,INSCRIPCION,LOSA,PISOTON,CORAZON;; M3) echo "$K_M";; F6) echo "$K_F";; L8) echo "$K_L";; R9) echo "$K_R";; N2) echo "$K_H";; esac; }
FIGHT=(-nucleoNewGame -nucleoPilot combate -nucleoInvulnerable)

echo "== rendimiento ($TAG) -> $OUT"
if [[ $PERFIL -eq 1 ]]; then
  UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
  run perfil-sala 40 -nucleoNewGame -nucleoInvulnerable -nucleoRoom G3 -nucleoKeys PURIFICAR -deepprofiling -nucleoPerfProfile "$OUT/perfil-sala.raw" -nucleoPerfSeconds 12
  run perfil-jefe 40 "${FIGHT[@]}" -nucleoRoom L8 -nucleoKeys "$(boss_keys L8)" -nucleoPerfLabel jefe- -deepprofiling -nucleoPerfProfile "$OUT/perfil-jefe.raw" -nucleoPerfSeconds 12
  run perfil-titulo 40 -nucleoTitle -deepprofiling -nucleoPerfProfile "$OUT/perfil-titulo.raw" -nucleoPerfSeconds 12
  # the map and the inventory open over G3 the whole time (the profile window is 6 s in)
  run perfil-mapa 40 -nucleoNewGame -nucleoInvulnerable -nucleoRoom G3 -nucleoKeys PURIFICAR -nucleoPerfModals "1:mapa" -deepprofiling -nucleoPerfProfile "$OUT/perfil-mapa.raw" -nucleoPerfSeconds 12
  run perfil-inventario 40 -nucleoNewGame -nucleoInvulnerable -nucleoRoom G3 -nucleoKeys PURIFICAR -nucleoPerfModals "1:inventario" -deepprofiling -nucleoPerfProfile "$OUT/perfil-inventario.raw" -nucleoPerfSeconds 12
  run perfil-mundo 40 -nucleoNewGame -nucleoInvulnerable -nucleoRoom G3 -nucleoKeys PURIFICAR -nucleoPerfModals "1:mundo" -deepprofiling -nucleoPerfProfile "$OUT/perfil-mundo.raw" -nucleoPerfSeconds 12
  for n in sala jefe titulo mapa mundo inventario; do
    "$UNITY" -batchmode -nographics -projectPath "$ROOT" -executeMethod Nucleo.EditorTools.PerfProfileReport.Run \
      -nucleoProfileIn "$OUT/perfil-$n.raw" -nucleoProfileOut "$OUT/perfil-$n.txt" -logFile "$OUT/perfil-$n-editor.log" || echo "  perfil-$n: the Editor could not read the log"
    rm -f "$OUT/perfil-$n.raw"
    head -25 "$OUT/perfil-$n.txt" 2>/dev/null || true
  done
  exit 0
fi
if want titulo; then
  echo "titulo"; run titulo 60 -nucleoTitle -nucleoPerfSeconds 8
fi
if want recorrido; then
  echo "recorrido: $NROOMS salas, ${SETTLE}s cada una"
  run recorrido $(( 60 + NROOMS * (SETTLE + 4) )) -nucleoNewGame -nucleoInvulnerable -nucleoKeys "$K_H" -nucleoTour "$ROOMS" -nucleoTourSettle "$SETTLE"
fi
if want jefes; then
  for b in G11 B10 M3 F6 L8 R9 N2; do
    echo "jefe $b"; run "jefe-$b" 90 "${FIGHT[@]}" -nucleoRoom "$b" -nucleoKeys "$(boss_keys "$b")" -nucleoPerfLabel jefe- -nucleoPerfSeconds 32
  done
fi
if want activos; then
  for b in G11 B10 F6; do
    echo "jefe $b (despierto)"; run "activo-$b" 90 "${FIGHT[@]}" -nucleoRoom "$b" -nucleoKeys "$(boss_keys "$b")" -nucleoBossWake 60 -nucleoPerfLabel jefe-activo- -nucleoPerfSeconds 32
  done
fi
if want vsync; then
  echo "vsync (ajustes reales)"
  run vsync-salas 120 -nucleoPerfVsync -nucleoNewGame -nucleoInvulnerable -nucleoKeys "$K_H" -nucleoTour "G1,B3,L5,F2,R4,N1" -nucleoTourSettle 5
  run vsync-jefe 90 -nucleoPerfVsync "${FIGHT[@]}" -nucleoRoom L8 -nucleoKeys "$(boss_keys L8)" -nucleoPerfLabel jefe- -nucleoPerfSeconds 25
fi
if want pantallas; then
  MODALS="6:pausa,10:-,14:mapa,18:-,22:inventario,26:-,30:opciones,34:-,36:mundo,40:-"
  echo "pantallas (jefes L8, G11 y F6, sala G3)"
  run pantallas-jefe 90 "${FIGHT[@]}" -nucleoRoom L8 -nucleoKeys "$(boss_keys L8)" -nucleoPerfLabel jefe- -nucleoPerfModals "$MODALS" -nucleoPerfSeconds 42
  run pantallas-guardian 90 "${FIGHT[@]}" -nucleoRoom G11 -nucleoKeys "$(boss_keys G11)" -nucleoBossWake 60 -nucleoPerfLabel jefe- -nucleoPerfModals "$MODALS" -nucleoPerfSeconds 42
  run pantallas-forja 90 "${FIGHT[@]}" -nucleoRoom F6 -nucleoKeys "$(boss_keys F6)" -nucleoBossWake 60 -nucleoPerfLabel jefe- -nucleoPerfModals "$MODALS" -nucleoPerfSeconds 42
  run pantallas-sala 90 -nucleoNewGame -nucleoInvulnerable -nucleoRoom G3 -nucleoKeys PURIFICAR -nucleoPerfModals "$MODALS" -nucleoPerfSeconds 42
fi
python3 "$ROOT/tools/qa/rendimiento_informe.py" "$ROOT/production/qa/rendimiento" "$TAG"
