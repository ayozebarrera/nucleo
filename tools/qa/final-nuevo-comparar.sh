#!/usr/bin/env bash
# Stacks the ending's ANTES (top) and DESPUÉS (bottom) recordings of tools/qa/final-nuevo-planos.txt into the developer's
# comparison videos (each side the whole 1920x1080 frame at the game's real zoom, stacked top/bottom, labelled; the
# shorter side holds its last frame): production/qa/evidence/final-nuevo/final-a.mp4, final-b.mp4 and eleccion.mp4 (the choice
# of A, then the choice of B). H.264. Emits files only; it never judges them.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; IN="$ROOT/Builds/final-nuevo"; OUT="$ROOT/production/qa/evidence/final-nuevo"
FF=/opt/homebrew/bin/ffmpeg; PY="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}"
[[ -x "$PY" ]] || PY="$ROOT/../nucleo/tools/audio/.venv/bin/python"
mkdir -p "$OUT" "$IN/labels"
"$PY" "$ROOT/tools/press/rotulo.py" "$IN/labels/antes.png" 1920 "bone:3:ANTES" >/dev/null
"$PY" "$ROOT/tools/press/rotulo.py" "$IN/labels/despues.png" 1920 "bone:3:DESPUÉS" >/dev/null
stack() { # antes.mp4 despues.mp4 out.mp4
  local da db d
  da=$({ "$FF" -i "$1" 2>&1 || true; } | sed -n 's/.*Duration: \([0-9:.]*\).*/\1/p' | awk -F: '{print $1*3600+$2*60+$3}')
  db=$({ "$FF" -i "$2" 2>&1 || true; } | sed -n 's/.*Duration: \([0-9:.]*\).*/\1/p' | awk -F: '{print $1*3600+$2*60+$3}')
  d=$(awk -v a="$da" -v b="$db" 'BEGIN{print (a>b)?a:b}')
  "$FF" -nostdin -loglevel error -y -i "$1" -i "$2" -i "$IN/labels/antes.png" -i "$IN/labels/despues.png" -filter_complex \
    "[0:v]tpad=stop_mode=clone:stop_duration=60[a];[1:v]tpad=stop_mode=clone:stop_duration=60[b];[a][2:v]overlay=0:6[a2];[b][3:v]overlay=0:6[b2];[a2][b2]vstack=inputs=2,format=yuv420p[v]" \
    -map "[v]" -t "$d" -c:v libx264 -preset slow -crf ${CRF:-27} -tune animation -r 30 "$3"
}
stack "$IN/antes-final-a.mp4" "$IN/despues-final-a.mp4" "$OUT/final-a.mp4"
stack "$IN/antes-final-b.mp4" "$IN/despues-final-b.mp4" "$OUT/final-b.mp4"
stack "$IN/antes-eleccion.mp4" "$IN/despues-eleccion.mp4" "$IN/el-a.mp4"
stack "$IN/antes-eleccion-b.mp4" "$IN/despues-eleccion-b.mp4" "$IN/el-b.mp4"
printf "file '%s'\nfile '%s'\n" "$IN/el-a.mp4" "$IN/el-b.mp4" > "$IN/el.txt"
"$FF" -nostdin -loglevel error -y -f concat -safe 0 -i "$IN/el.txt" -c copy "$OUT/eleccion.mp4"
ls -la "$OUT"/*.mp4
