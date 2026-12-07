#!/usr/bin/env bash
# Vertical reels for social media (production/press/redes/reels/d<day>-<clip>-<lang>.mp4, 1080x1920, 30 fps, H.264 + AAC).
# Each clip of tools/press/redes/clips.txt is a shot list in the trailer's format (tools/press/redes/<clip>.txt): the
# trailer's tool records it (hidden, muted, no HUD) and edits it at 1920x1080 with the game's music and sounds; this
# script then lays it out for a phone: a 1080x1080 window of the frame at 1:1 (the game's pixels untouched; it can slide,
# see clips.txt) over a blurred copy of itself, the hook line from the first frame above it in the game's own lettering
# (tools/press/rotulo.py), the game's logo under it (production/press/itch/logo.png, the transparent "Ambar vivo" logo of
# tools/art/logo2d.py --press), and at the end the title screen (the game draws the logo) with "en desarrollo": the
# centred title over the heart room N3 beating, as the trailer ends (each clip's "titulo" line names the room and the beat).
# The shots carry no text, so one recording serves both languages; only the lettering changes.
#
# Usage: tools/press/redes.sh [--app <Nucleo.app>] [--only <clip,clip>] [--lang es,en] [--rerecord] [--keep]
#   --rerecord  record every shot again (default: shots whose frames are already in Builds/press-tmp are reused)
#   --keep      keep the frames afterwards (default: deleted at the end, ~0.45 MB each)
# Work files go to Builds/press-tmp (ignored by git). Emits files only; it never judges them.
set -euo pipefail
export TRAILER_LUFS="${TRAILER_LUFS:--14}" # social media: Instagram plays around -14 LUFS
export LC_ALL=C
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; ONLY=""; LANGS="es,en"; REREC=0; KEEP=0
FF=/opt/homebrew/bin/ffmpeg; FP=/opt/homebrew/bin/ffprobe
PYA="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}" # numpy
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --only) ONLY="$2"; shift;; --lang) LANGS="$2"; shift;;
  --rerecord) REREC=1;; --keep) KEEP=1;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
WORK="$ROOT/Builds/press-tmp"; FRAMES="$WORK/frames"; RW="$WORK/redes"; OUTD="$ROOT/production/press/redes/reels"
mkdir -p "$RW" "$OUTD"
[[ -x "$PYA" ]] || { echo "no numpy python at $PYA (set NUCLEO_AUDIO_PY)"; exit 1; }
LOGO="$ROOT/production/press/itch/logo.png"; LOGO_W=600; LOGO_Y=1488 # under the square (which ends at y 1500)
[[ -f "$LOGO" ]] || { echo "no logo at $LOGO (tools/art/logo2d.py --press production/press/itch)"; exit 1; }
"$FF" -nostdin -loglevel error -y -i "$LOGO" -vf "scale=$LOGO_W:-2:flags=lanczos,format=rgba" "$RW/logo.png"

# x expression for ffmpeg's crop: "420" or "420@0,300@6.5,420@9" (linear between keys, held outside them)
crop_expr() {
  local spec="$1"
  [[ "$spec" != *@* ]] && { echo "$spec"; return; }
  IFS=, read -r -a ks <<< "$spec"
  local n=${#ks[@]} e="${ks[n-1]%@*}" i
  for ((i = n - 2; i >= 0; i--)); do
    local x0="${ks[i]%@*}" t0="${ks[i]#*@}" x1="${ks[i+1]%@*}" t1="${ks[i+1]#*@}"
    e="if(lt(t\\,$t1)\\,$x0+($x1-$x0)*max(0\\,(t-$t0))/($t1-$t0)\\,$e)"
  done
  echo "$e"
}

# lettering: tries the scales from big to small until the lines fit the width
letter() { # <out.png> <width> <kind> <scales...> -- <text> [extra items...]
  local out="$1" w="$2" kind="$3"; shift 3; local scales=()
  while [[ "$1" != -- ]]; do scales+=("$1"); shift; done; shift
  local text="$1"; shift
  for s in "${scales[@]}"; do
    if "$PYA" "$ROOT/tools/press/rotulo.py" "$out" "$w" "$kind:$s:$text" "$@" >/dev/null 2>&1; then return 0; fi
  done
  echo "lettering does not fit: $text" >&2; exit 1
}
pngh() { "$FP" -v error -select_streams v -show_entries stream=height -of csv=p=0 "$1"; }

while IFS='|' read -r day clip crop hook_es hook_en sub_es sub_en; do
  [[ -z "$day" || "$day" == \#* ]] && continue
  if [[ -n "$ONLY" ]]; then hit=0; IFS=, read -r -a wants <<< "$ONLY"; for w in "${wants[@]}"; do [[ "$clip" == "$w" ]] && hit=1; done
    [[ $hit -eq 1 ]] || continue; fi
  PLAN="$ROOT/tools/press/redes/$clip.txt"
  echo "== $clip"
  # shots still to record
  missing=(); bpm=60; endlen=0
  while IFS='|' read -r kind name a b from secs fx extra; do
    [[ "$kind" == musica ]] && bpm="$fx"
    [[ "$kind" == plano || "$kind" == titulo ]] || continue
    if [[ $REREC -eq 1 || -z "$(find "$FRAMES/$name" -name 'f*.jpg' 2>/dev/null | head -1)" ]]; then missing+=("$name"); fi
    if [[ "$kind" == titulo ]]; then
      if [[ "$secs" == *b ]]; then endlen=$(echo "${secs%b} * 60 / $bpm" | bc -l); else endlen="$secs"; fi
    fi
  done < <(grep -v '^#' "$PLAN")
  H="$RW/$clip-h.mp4"
  if [[ ${#missing[@]} -gt 0 ]]; then
    only=$(IFS=,; echo "${missing[*]}")
    "$ROOT/tools/press/trailer.sh" --app "$APP" --plan "$PLAN" --out "$H" --keep --only "$only" | grep -E "^plano|^titulo|frames|hung|->" || true
  else
    "$ROOT/tools/press/trailer.sh" --plan "$PLAN" --out "$H" --keep --skip-record | grep -E "only|->" || true
  fi
  D=$("$FP" -v error -show_entries format=duration -of csv=p=0 "$H")
  S=$(echo "$D - $endlen" | bc -l)  # the end card's start
  CX="$(crop_expr "$crop")"
  IFS=, read -r -a langs <<< "$LANGS"
  for L in "${langs[@]}"; do
    if [[ "$L" == es ]]; then hook="$hook_es"; sub="$sub_es"; dev="En desarrollo"; else hook="$hook_en"; sub="$sub_en"; dev="In development"; fi
    letter "$RW/$clip-$L-hook.png" 1040 title 7 6 5 -- "$hook" "gap:18" "rule:6" "gap:18" "bone:4:$sub"
    letter "$RW/$clip-$L-dev.png" 1040 title 6 5 -- "$dev"
    hh=$(pngh "$RW/$clip-$L-hook.png"); hy=$(( 400 - hh )); [[ $hy -lt 110 ]] && hy=110
    O="$OUTD/d$day-$clip-$L.mp4"
    # bg: the frame blown up to fill the phone, blurred and dimmed; fg: the square window at 1:1 at y 420;
    # hook above and the logo under it until the end card, then "en desarrollo" under the title screen.
    "$FF" -nostdin -loglevel error -y -i "$H" \
      -loop 1 -t "$D" -i "$RW/$clip-$L-hook.png" -loop 1 -t "$D" -i "$RW/logo.png" -loop 1 -t "$D" -i "$RW/$clip-$L-dev.png" \
      -filter_complex "\
[0:v]split[a][b];\
[a]scale=-2:1920:flags=bilinear,crop=1080:1920,boxblur=28:2,eq=brightness=-0.20:saturation=0.85[bg];\
[b]crop=1080:1080:x='$CX':y=0[fg];\
[bg][fg]overlay=0:420[v0];\
[1:v]format=rgba,fade=t=out:st=$(echo "$S - 0.3" | bc -l):d=0.3:alpha=1[hk];\
[2:v]format=rgba,fade=t=out:st=$(echo "$S - 0.3" | bc -l):d=0.3:alpha=1[nm];\
[3:v]format=rgba,fade=t=in:st=$(echo "$S + 0.4" | bc -l):d=0.4:alpha=1,fade=t=out:st=$(echo "$D - 0.8" | bc -l):d=0.8:alpha=1[dv];\
[v0][hk]overlay=20:$hy[v1];[v1][nm]overlay=(W-w)/2:$LOGO_Y[v2];[v2][dv]overlay=20:1560,format=yuv420p[v]" \
      -map "[v]" -map 0:a -c:v libx264 -preset slow -crf 19 -tune animation -r 30 -c:a copy -movflags +faststart "$O"
    printf -- "-> %s (%s, %.2f s)\n" "$O" "$(du -h "$O" | cut -f1)" "$("$FP" -v error -show_entries format=duration -of csv=p=0 "$O")"
  done
done < "$ROOT/tools/press/redes/clips.txt"

if [[ $KEEP -eq 0 ]]; then rm -rf "${FRAMES:?}"; echo "frames deleted"; fi
