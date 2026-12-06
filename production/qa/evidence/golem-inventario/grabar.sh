#!/usr/bin/env bash
# Records the clips of the golem-inventario evidence with the test build, hidden (open -g -j) and muted, one launch at a
# time: Builds/rec-golem/<name>/f00000.jpg (30 fps, 1920x1080). Emits frames only.
# Usage: production/qa/evidence/golem-inventario/grabar.sh <inventario-antes|inventario-despues|juego>
#   inventario-*: the inventory page (-nucleoMap 2) with 4 vetas set, a free crack and two closed ones; the cursor
#                 walks the cracks, then the nudillos and the coraza (-nucleoInvTour).
#   juego:        the same golem walking in La Grieta (G1).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../../../.." && pwd)"
APP="$(cd "$ROOT/Builds/macOS-test/Nucleo.app" && pwd)"; PAT="$APP/Contents/MacOS"
NAME="${1:?usage: grabar.sh <name>}"; DIR="$ROOT/Builds/rec-golem/$NAME"
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$ROOT/tools/qa/identidad-unica.sh" "$APP"
rm -rf "${DIR:?}"; mkdir -p "$DIR"
V=G1,G2,G3,G4,G5,G6,G7,G8,G9,G11,G12,B1,B2,B3,B5,L1,L2,L3,F1,F2,K1,K2
case "$NAME" in
  inventario-*) ARGS=(-nucleoRoom G3 -nucleoMap 2 -nucleoInv full -nucleoVisited $V
      -nucleoVetas talon_de_roca,latido_breve,enjambre,savia,zancada,eco_hondo,brasa -nucleoEquip talon_de_roca,latido_breve,enjambre,savia
      -nucleoInvSel talon_de_roca -nucleoInvTour "latido_breve@1.2,enjambre@2.2,savia@3.2,FreeSlot@4.2,LockedSlot@5.2,Knuckles@6.2,Carapace@7.2"
      -nucleoRecord "$DIR" 8.5 -nucleoRecordFrom 1.5) ;;
  juego) ARGS=(-nucleoRoom G1 -nucleoKeys PURIFICAR -nucleoPilot guion -nucleoGuion "Wait:1.5,WalkTo:22,Wait:1.2,WalkTo:16,Wait:2"
      -nucleoRecord "$DIR" 8.5 -nucleoRecordFrom 1.5) ;;
  *) echo "unknown clip $NAME"; exit 1 ;;
esac
open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute \
  -nucleoNewGame -logFile "$DIR.log" "${ARGS[@]}"
sleep 2
for _ in $(seq 1 120); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
pgrep -f "$PAT" >/dev/null && { pkill -f "$PAT" || true; echo "hung, killed"; }
echo "$NAME: $(find "$DIR" -name 'f*.jpg' | wc -l | tr -d ' ') frames"
