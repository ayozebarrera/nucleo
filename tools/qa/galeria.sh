#!/usr/bin/env bash
# Captures a manifest of scenes from a built Nucleo player, hidden (open -g -j) and muted, at the game's real zoom
# (1920x1080), and collects the PNGs under consistent names (<dest>/<name>.png) plus <dest>/estado.txt.
#
# Usage: tools/qa/galeria.sh [--manifest <file>] [--app <Nucleo.app>] --dest <dir> [--jobs N] [--only <substring>]
#   --manifest  default tools/qa/galeria-todas.txt (every room of both zones + key moments; format in its header)
#   --app       default Builds/macOS-test/Nucleo.app of this worktree ("after"); the developer's main build
#               /Users/.../nucleo/Builds/macOS/Heart of Tellur.app is the usual "before"
#   --jobs      launches at the same time (default 3); rooms with the same keys share a launch (-nucleoTour)
# Parallel-safe: each launch is found by the app's full path plus its own log file, never by name.
# Emits images only; it never judges them (tools/qa/comparar.sh puts two galleries side by side).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
MAN="$ROOT/tools/qa/galeria-todas.txt"; APP="$ROOT/Builds/macOS-test/Nucleo.app"; REST=()
while [[ $# -gt 0 ]]; do case "$1" in
  --manifest) MAN="$2"; shift;; --app) APP="$2"; shift;;
  *) REST+=("$1");;
esac; shift; done
exec /usr/bin/python3 "$ROOT/tools/qa/galeria.py" --manifest "$MAN" --app "$APP" ${REST[@]+"${REST[@]}"}
