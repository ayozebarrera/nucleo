#!/usr/bin/env bash
# Launches the built player hidden and muted (open -g -j), captures timeline shots at 1920x1080 and waits for it to quit.
# Usage: tools/qa/shots.sh <out_dir> "<t:name,t:name,...>" [extra player args...]
# Emits images only; it never judges them.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS/Nucleo.app"
OUT="$(mkdir -p "$1" && cd "$1" && pwd)"; SHOTS="$2"; shift 2
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh)"; exit 1; }
pgrep -f "Nucleo.app/Contents/MacOS" >/dev/null && { echo "a Nucleo player is already running"; exit 1; }
open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow \
  -nucleoMute -nucleoOut "$OUT" -nucleoShots "$SHOTS" -logFile "$OUT/player.log" "$@"
sleep 2
for _ in $(seq 1 90); do pgrep -f "Nucleo.app/Contents/MacOS" >/dev/null || break; sleep 1; done
pgrep -f "Nucleo.app/Contents/MacOS" >/dev/null && { echo "player still running after 90 s"; pkill -f "Nucleo.app/Contents/MacOS"; }
grep -E "\[VisualTest\]|\[PixelCameraRig\]|Exception|error" "$OUT/player.log" | head -30 || true
ls "$OUT"/*.png 2>/dev/null
