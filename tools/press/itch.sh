#!/usr/bin/env bash
# Rebuilds the itch.io page art in production/press/itch/ (texts: itch-es.md, itch-en.md, descripcion.html, tema-itch.md):
#   capturas/  8 screenshots, 1920x1080, no HUD, captured by the test build (tools/qa/galeria.sh with
#              tools/qa/galeria-itch.txt), copied under their page names (SHOTS below)
#   portada.png 630x500, banner.png 960x300, fondo.png 1920x1080: tools/press/itch.py over those captures, with the
#              in-game logo (production/press/itch/logo.png)
#   gifs/      3 loops, 640x360, 12 fps, 48 colours, under 3 MB: the takes of tools/press/itch-gifs.txt (tools/press/trailer.sh --keep)
# The game runs hidden and muted (galeria.sh, trailer.sh). Work files go to Builds/press-tmp (ignored by git).
# Usage: tools/press/itch.sh [--app <Nucleo.app>] [--skip-capture] [--skip-gifs]
# Emits files only; it never judges them.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; CAP=1; GIFS=1
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --skip-capture) CAP=0;; --skip-gifs) GIFS=0;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
FF=/opt/homebrew/bin/ffmpeg
OUT="$ROOT/production/press/itch"; WORK="$ROOT/Builds/press-tmp"; G="$WORK/itch-galeria"
PYA="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}" # numpy

# page name <- gallery capture (tools/qa/galeria-itch.txt)
SHOTS=(
  "01-pueblo:01-pueblo"
  "02-campamento-con-orin:15-campamento-con-orin"
  "03-grieta:20-grieta-cristales"
  "04-jefe-guardian:22-jefe-guardian-grieta-2"
  "05-bosque:10-bosque-setas-gigantes"
  "06-lagos:04-lagos"
  "07-jefe-guardiana:23-jefe-guardiana-1"
  "08-jefe-capataz:06-capataz-2"
)

if [[ $CAP -eq 1 ]]; then
  rm -rf "${G:?}"; mkdir -p "$G"
  "$ROOT/tools/qa/galeria.sh" --manifest "$ROOT/tools/qa/galeria-itch.txt" --app "$APP" --dest "$G" --jobs 2
fi
mkdir -p "$OUT/capturas"
find "$OUT/capturas" -name '*.png' -delete
for s in "${SHOTS[@]}"; do cp "$G/${s#*:}.png" "$OUT/capturas/${s%%:*}.png"; done

# cover: the golem by Orin's camp (1:1), the logo across the top; banner: the rift at 1x, logo on the right; background
"$PYA" "$ROOT/tools/press/itch.py" portada "$G/${PORTADA_SRC:-15-campamento-con-orin}.png" "$OUT/portada.png" ${PORTADA:-775 400 1 560 0}
"$PYA" "$ROOT/tools/press/itch.py" banner "$G/${BANNER_SRC:-20-grieta-cristales}.png" "$OUT/banner.png" ${BANNER:-560 540 960 300 1 420 680 20}
"$PYA" "$ROOT/tools/press/itch.py" fondo "$G/${FONDO_SRC:-21-grieta-raiz-madre}.png" "$OUT/fondo.png"

# GIFs: a 1280x720 window of each take (whole game pixels), halved to 640x360 with nearest neighbour, 12 fps, 48 colours (3 MB), one
# palette per GIF
if [[ $GIFS -eq 1 ]]; then
  "$ROOT/tools/press/trailer.sh" --app "$APP" --plan "$ROOT/tools/press/itch-gifs.txt" --keep --out "$WORK/itch-gifs.mp4" >/dev/null
  mkdir -p "$OUT/gifs"; find "$OUT/gifs" -name '*.gif' -delete
  # name|take|start s|seconds|crop x|crop y
  while IFS='|' read -r name take ss secs cx cy; do
    "$FF" -nostdin -loglevel error -y -framerate 30 -i "$WORK/frames/$take/f%05d.jpg" -ss "$ss" -t "$secs" -filter_complex \
      "fps=12,crop=1280:720:$cx:$cy,scale=640:360:flags=neighbor,split[a][b];[a]palettegen=max_colors=48:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" \
      -loop 0 "$OUT/gifs/$name.gif"
    echo "-> $OUT/gifs/$name.gif ($(du -h "$OUT/gifs/$name.gif" | cut -f1))"
  done <<'EOF'
lagos-pelea|g-golpes|0.0|3.2|320|130
jefe-aviso|g-jefe|0.3|4.0|100|200
trepar|g-trepar|0.5|4.0|640|60
EOF
fi
ls -la "$OUT" "$OUT/capturas"
