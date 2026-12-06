#!/usr/bin/env bash
# Bakes the inventory's golem portrait from the real golem model (Nucleo.World.GolemPortraitBake): the test player
# builds the golem as in play (toon materials, moss, amber core, crack light), renders it with a colour and a
# normal/depth pass, applies the pixel rig's look (outline of the nearer part, creases, palette snap) and rewrites the
# "golem" picture and the "golem_cracks" map in Assets/Nucleo/Data/Resources/ui-sprites.txt.
# Run it again whenever the golem's model, pose or materials change (StoneGiant, GolemLook, Golem.obj.txt), then build
# again so the player carries the new picture.
# Usage: tools/art/golem-retrato.sh   (needs Builds/macOS-test/Nucleo.app: tools/build/build-macos.sh --test)
#   GOLEM_TUNE="yaw=70,pitch=-3,lean=2,out=0.45,glow=0.5,scale=2.5,kx=-0.42,ky=0.59,kz=-0.69" tries other values
#   without a build (then write the chosen ones into GolemPortraitBake and build again)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="${NUCLEO_APP:-$ROOT/Builds/macOS-test/Nucleo.app}"
SPRITES="$ROOT/Assets/Nucleo/Data/Resources/ui-sprites.txt"
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 1; }
APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$ROOT/tools/qa/identidad-unica.sh" "$APP"
LOG="$ROOT/Builds/golem-retrato.log"
open -g -j -n "$APP" --args -screen-width 640 -screen-height 360 -screen-fullscreen 0 -popupwindow \
  -nucleoMute -nucleoNewGame -nucleoRoom G1 -nucleoGolemPortrait "$SPRITES" -nucleoPortraitTune "${GOLEM_TUNE:-}" -logFile "$LOG"
sleep 2
for _ in $(seq 1 60); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
pgrep -f "$PAT" >/dev/null && { echo "player still running after 60 s"; pkill -f "$PAT"; }
grep -E "\[GolemPortrait\]|Exception" "$LOG" || true
grep -q "\[GolemPortrait\] baked" "$LOG" || { echo "no portrait baked (see $LOG)"; exit 1; }
