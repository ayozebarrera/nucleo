#!/usr/bin/env bash
# Records the playable golem's animation shots (tools/qa/golem-anim-planos.txt) with a test build, hidden and muted,
# at the real game zoom (-nucleoRecord: 30 fps frames, no HUD), and encodes one mp4 per shot. With --compare it also
# lays two recorded tags side by side (the centre 960 px of each frame, no scaling: real zoom) under a label.
# Batch 1 of the golem animation pass (production/qa/evidence/golem-anim/plan.md).
#
# Usage: tools/qa/golem-anim.sh --tag antes|despues [--app <Nucleo.app>] [--only a,b] [--plan <file>]
#        tools/qa/golem-anim.sh --compare antes despues [--only a,b] [--cropx <left px of the 960 px window, default 480>]
# --out <repo-relative dir> writes the videos there instead (e.g. production/qa/evidence/final-nuevo).
# Plan lines: name|room|keys|from (s)|seconds|extra args   (keys: comma list or @G/@B/... as in trailer.sh)
# Videos go to production/qa/evidence/golem-anim/<tag>-<name>.mp4 and comparar-<name>.mp4; frames to Builds/golem-anim
# (deleted after encoding). Emits files only; it never judges them.
set -euo pipefail
export LC_ALL=C
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; PLAN="$ROOT/tools/qa/golem-anim-planos.txt"; TAG=""; ONLY=""; CMP=(); CX=480
OUT="$ROOT/production/qa/evidence/golem-anim"; FF=/opt/homebrew/bin/ffmpeg
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --tag) TAG="$2"; shift;; --only) ONLY="$2"; shift;; --plan) PLAN="$2"; shift;; --cropx) CX="$2"; shift;; --out) OUT="$ROOT/$2"; shift;;
  --compare) CMP=("$2" "$3"); shift 2;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
mkdir -p "$OUT"
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS,ESQUIVE; K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
keys() { case "$1" in @G) echo $K_G;; @B) echo $K_B;; @S) echo $K_S;; @M) echo $K_M;; @F) echo $K_F;; @L) echo $K_L;;
  @K) echo $K_K;; @R) echo $K_R;; *) echo "$1";; esac; }
wanted() { [[ -z "$ONLY" ]] && return 0; local w; IFS=, read -r -a ws <<< "$ONLY"; for w in "${ws[@]}"; do [[ "$1" == *"$w"* ]] && return 0; done; return 1; }

if [[ ${#CMP[@]} -eq 2 ]]; then
  A="${CMP[0]}"; B="${CMP[1]}"; PY="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}"
  [[ -x "$PY" ]] || PY="$ROOT/../nucleo/tools/audio/.venv/bin/python"
  LBL="$ROOT/Builds/golem-anim/labels"; mkdir -p "$LBL"
  "$PY" "$ROOT/tools/press/rotulo.py" "$LBL/a.png" 960 "bone:3:$(echo "$A" | tr a-z A-Z)" >/dev/null
  "$PY" "$ROOT/tools/press/rotulo.py" "$LBL/b.png" 960 "bone:3:$(echo "$B" | tr a-z A-Z)" >/dev/null
  while IFS='|' read -r name room k from secs extra; do
    [[ -z "$name" || "$name" == \#* ]] && continue; wanted "$name" || continue
    [[ -f "$OUT/$A-$name.mp4" && -f "$OUT/$B-$name.mp4" ]] || { echo "comparar $name: missing a side"; continue; }
    "$FF" -nostdin -loglevel error -y -i "$OUT/$A-$name.mp4" -i "$OUT/$B-$name.mp4" -i "$LBL/a.png" -i "$LBL/b.png" -filter_complex \
      "[0:v]crop=960:1080:$CX:0[l];[1:v]crop=960:1080:$CX:0[r];[l][2:v]overlay=0:24[l2];[r][3:v]overlay=0:24[r2];[l2][r2]hstack=inputs=2,format=yuv420p[v]" \
      -map "[v]" -c:v libx264 -preset slow -crf 20 -tune animation -r 30 -shortest "$OUT/comparar-$name.mp4"
    echo "comparar-$name.mp4"
  done < "$PLAN"
  exit 0
fi

[[ -n "$TAG" ]] || { echo "--tag needed" >&2; exit 1; }
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 1; }
APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$ROOT/tools/qa/identidad-unica.sh" "$APP"
WORK="$ROOT/Builds/golem-anim/$TAG"; mkdir -p "$WORK"
while IFS='|' read -r name room k from secs extra; do
  [[ -z "$name" || "$name" == \#* ]] && continue; wanted "$name" || continue
  dir="$WORK/$name"; rm -rf "${dir:?}"; mkdir -p "$dir"
  ka=(); kk="$(keys "$k")"; [[ -n "$kk" ]] && ka=(-nucleoKeys "$kk")
  read -r -a ex <<< "${extra:-}"
  echo "$TAG $name ($room, ${secs}s from ${from}s)"
  open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute \
    -nucleoNewGame -nucleoNoSave -nucleoLang es -logFile "$dir.log" -nucleoRoom "$room" ${ka[@]+"${ka[@]}"} -nucleoNoHud \
    ${ex[@]+"${ex[@]}"} -nucleoRecord "$dir" "$secs" -nucleoRecordFrom "$from"
  sleep 2
  for _ in $(seq 1 240); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
  pgrep -f "$PAT" >/dev/null && { pkill -f "$PAT" || true; sleep 1; echo "  hung, killed"; }
  n=$(find "$dir" -name 'f*.jpg' | wc -l | tr -d ' ')
  echo "  $n frames"
  [[ "$n" -gt 0 ]] && "$FF" -nostdin -loglevel error -y -framerate 30 -i "$dir/f%05d.jpg" -vf format=yuv420p \
    -c:v libx264 -preset slow -crf 20 -tune animation -r 30 "$OUT/$TAG-$name.mp4"
  rm -rf "${dir:?}"
done < "$PLAN"
