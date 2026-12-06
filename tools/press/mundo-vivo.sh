#!/usr/bin/env bash
# "Life of the world" videos (production/press/mundo-vivo/<clip>.mp4 1920x1080 and <clip>-vertical.mp4 1080x1920):
# each tools/press/mundo-vivo/<clip>.txt is one shot in the trailer's format, a living room crossed by the camera with
# the golem hidden (-nucleoPaseo, ZoneGame.Paseo.cs), recorded and edited by tools/press/trailer.sh with the zone's
# music and the room's own sounds. The vertical one is a 540x960 window of the frame (its centre, where the pan is)
# blown up 2x with nearest neighbour, so the game's pixels stay square.
# Usage: tools/press/mundo-vivo.sh [--app <Nucleo.app>] [--only <clip>] [--rerecord] [--keep]
# Emits files only; it never judges them.
set -euo pipefail
export LC_ALL=C
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; ONLY=""; REREC=0; KEEP=0
FF=/opt/homebrew/bin/ffmpeg
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --only) ONLY="$2"; shift;; --rerecord) REREC=1;; --keep) KEEP=1;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
FRAMES="$ROOT/Builds/press-tmp/frames"; OUTD="$ROOT/production/press/mundo-vivo"; mkdir -p "$OUTD"
for PLAN in "$ROOT"/tools/press/mundo-vivo/*.txt; do
  clip="$(basename "$PLAN" .txt)"
  [[ -n "$ONLY" && "$clip" != *"$ONLY"* ]] && continue
  shot="$(grep '^plano|' "$PLAN" | head -1 | cut -d'|' -f2)"
  O="$OUTD/$clip.mp4"; echo "== $clip ($shot)"
  if [[ $REREC -eq 1 || -z "$(find "$FRAMES/$shot" -name 'f*.jpg' 2>/dev/null | head -1)" ]]; then
    "$ROOT/tools/press/trailer.sh" --app "$APP" --plan "$PLAN" --out "$O" --keep | grep -E -e "frames|hung|->" || true
  else
    "$ROOT/tools/press/trailer.sh" --plan "$PLAN" --out "$O" --keep --skip-record | grep -e "->" || true
  fi
  "$FF" -nostdin -loglevel error -y -i "$O" -vf "crop=540:960:690:60,scale=1080:1920:flags=neighbor,format=yuv420p" \
    -c:v libx264 -preset slow -crf 19 -tune animation -c:a copy -movflags +faststart "$OUTD/$clip-vertical.mp4"
  echo "-> $OUTD/$clip-vertical.mp4"
done
if [[ $KEEP -eq 0 ]]; then rm -rf "${FRAMES:?}"; echo "frames deleted"; fi
