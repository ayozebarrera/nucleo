#!/usr/bin/env bash
# Records the shots of tools/qa/auditoria-manifiesto.txt with the test build, hidden (open -g -j) and muted, one launch
# at a time, without HUD and invulnerable: Builds/auditoria/<name>/f00000.jpg (30 fps). Emits frames only.
# Usage: tools/qa/auditoria-grabar.sh [--only <substring>]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; MAN="${MAN:-$ROOT/tools/qa/auditoria-manifiesto.txt}"; OUT="${OUT:-$ROOT/Builds/auditoria}"; ONLY=""
[[ "${1:-}" == "--only" ]] && ONLY="$2"
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS,ESQUIVE; K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
K_H=$K_R,SELLO,MEMORIA_1,MEMORIA_2,MEMORIA_3,MEMORIA_4
keys() { case "$1" in @G) echo $K_G;; @B) echo $K_B;; @S) echo $K_S;; @M) echo $K_M;; @F) echo $K_F;; @L) echo $K_L;;
  @K) echo $K_K;; @R) echo $K_R;; @H) echo $K_H;; *) echo "$1";; esac; }
APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$ROOT/tools/qa/identidad-unica.sh" "$APP"
mkdir -p "$OUT"
while IFS='|' read -r name room k from secs extra; do
  [[ -z "$name" || "$name" == \#* ]] && continue
  [[ -n "$ONLY" && "$name" != *"$ONLY"* ]] && continue
  dir="$OUT/$name"; rm -rf "${dir:?}"; mkdir -p "$dir"
  read -r -a ex <<< "${extra:-}"; kk="$(keys "$k")"; ka=(); [[ -n "$kk" ]] && ka=(-nucleoKeys "$kk")
  echo "$name ($room)"
  open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute \
    -nucleoNewGame -logFile "$dir.log" -nucleoRoom "$room" ${ka[@]+"${ka[@]}"} -nucleoNoHud -nucleoInvulnerable \
    ${ex[@]+"${ex[@]}"} -nucleoRecord "$dir" "$secs" -nucleoRecordFrom "$from"
  sleep 2
  for _ in $(seq 1 150); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
  pgrep -f "$PAT" >/dev/null && { pkill -f "$PAT" || true; sleep 1; echo "  hung, killed"; }
  echo "  $(find "$dir" -name 'f*.jpg' | wc -l | tr -d ' ') frames"
done < "$MAN"
