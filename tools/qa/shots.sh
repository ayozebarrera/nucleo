#!/usr/bin/env bash
# Launches the built player hidden and muted (open -g -j), captures timeline shots at 1920x1080 and waits for it to quit.
# Usage: tools/qa/shots.sh <out_dir> "<t:name,t:name,...>" [extra player args...]
# Emits images only; it never judges them.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="${NUCLEO_APP:-$ROOT/Builds/macOS-test/Nucleo.app}"   # tests run the separate test build
OUT="$(mkdir -p "$1" && cd "$1" && pwd)"; SHOTS="$2"; shift 2
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh)"; exit 1; }
APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"   # absolute: other worktrees run their own copies
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$(dirname "$0")/identidad-unica.sh" "$APP"
open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow \
  -nucleoMute -nucleoOut "$OUT" -nucleoShots "$SHOTS" -logFile "$OUT/player.log" "$@"
sleep 2
for _ in $(seq 1 90); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
pgrep -f "$PAT" >/dev/null && { echo "player still running after 90 s"; pkill -f "$PAT"; }
grep -E "\[VisualTest\]|\[PixelCameraRig\]|Exception|error" "$OUT/player.log" | head -30 || true
ls "$OUT"/*.png 2>/dev/null
