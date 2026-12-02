#!/usr/bin/env bash
# Regenerate every synthesised Nucleo sound into Assets/Audio/. Creates tools/audio/.venv (numpy) on first run.
# Usage: tools/audio/build.sh [name-filter ...]
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
VENV="$HERE/.venv"
if [ ! -x "$VENV/bin/python" ]; then
  python3 -m venv "$VENV"
  "$VENV/bin/pip" install -q numpy
fi
exec "$VENV/bin/python" "$HERE/synth/build.py" "$@"
