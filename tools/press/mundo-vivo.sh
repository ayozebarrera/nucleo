#!/usr/bin/env bash
# "Life of the world" videos (production/press/mundo-vivo/<clip>.mp4 1920x1080 and <clip>-vertical.mp4 1080x1920):
# each tools/press/mundo-vivo/<clip>.txt is one shot in the trailer's format, a living room crossed by the camera with
# the golem hidden (-nucleoPaseo, ZoneGame.Paseo.cs), recorded and edited by tools/press/trailer.sh with the zone's
# music and the room's own sounds. The vertical one is a 540x960 window of the frame (its centre, where the pan is)
# blown up 2x with nearest neighbour, so the game's pixels stay square, with the game's logo at the end (production/press/
# itch/logo.png, the transparent "Ambar vivo" logo of tools/art/logo2d.py --press); a plan with "#dia NN" is also the
# calendar's reel production/press/redes/reels/dNN-vida-<zone>.mp4 (a hard link).
# Usage: tools/press/mundo-vivo.sh [--app <Nucleo.app>] [--only <clip>] [--rerecord] [--keep] [--vertical-only]
#   --vertical-only  only lays out the vertical one again from the horizontal <clip>.mp4 already in the output folder
# Emits files only; it never judges them.
set -euo pipefail
export TRAILER_LUFS="${TRAILER_LUFS:--14}" # social media: Instagram plays around -14 LUFS
export LC_ALL=C
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; ONLY=""; REREC=0; KEEP=0; VONLY=0
FF=/opt/homebrew/bin/ffmpeg; FP=/opt/homebrew/bin/ffprobe
PYA="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}" # numpy, for the lettering
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --only) ONLY="$2"; shift;; --rerecord) REREC=1;; --keep) KEEP=1;; --vertical-only) VONLY=1;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
FRAMES="$ROOT/Builds/press-tmp/frames"; OUTD="$ROOT/production/press/mundo-vivo"; WORK="$ROOT/Builds/press-tmp"; REELS="$ROOT/production/press/redes/reels"; mkdir -p "$OUTD" "$WORK"
for PLAN in "$ROOT"/tools/press/mundo-vivo/*.txt; do
  clip="$(basename "$PLAN" .txt)"
  [[ -n "$ONLY" && "$clip" != *"$ONLY"* ]] && continue
  shot="$(grep '^plano|' "$PLAN" | head -1 | cut -d'|' -f2)"
  O="$OUTD/$clip.mp4"; echo "== $clip ($shot)"
  if [[ $VONLY -eq 1 ]]; then [[ -f "$O" ]] || { echo "no $O"; exit 1; }; D=$("$FP" -v error -show_entries format=duration -of csv=p=0 "$O")
  elif [[ $REREC -eq 1 || -z "$(find "$FRAMES/$shot" -name 'f*.jpg' 2>/dev/null | head -1)" ]]; then
    "$ROOT/tools/press/trailer.sh" --app "$APP" --plan "$PLAN" --out "$O" --keep | grep -E -e "frames|hung|->" || true
  else
    "$ROOT/tools/press/trailer.sh" --plan "$PLAN" --out "$O" --keep --skip-record | grep -e "->" || true
  fi
  if [[ $VONLY -eq 0 ]]; then
  # the zone's ambience bed under the music, as the game lays it (ZoneGame.RoomAudio; "#ambiente <wav> <volume>..." in
  # the plan), then the whole levelled again to $TRAILER_LUFS (two-pass), faded in 0.3 s and out over the last 1.5 s
  read -r -a amb <<< "$(grep '^#ambiente' "$PLAN" | cut -d' ' -f2-)"
  D=$("$FP" -v error -show_entries format=duration -of csv=p=0 "$O")
  ins=(-i "$O"); f=""; n=1; mixl="[0:a]"
  for ((k = 0; k < ${#amb[@]}; k += 2)); do
    ins+=(-stream_loop -1 -i "$ROOT/Assets/Audio/Ambience/${amb[k]}.wav")
    f+="[$n:a]aresample=48000,aformat=channel_layouts=stereo,volume=$(echo "${amb[k+1]} * 0.35" | bc -l),atrim=0:$D[b$n];"
    mixl+="[b$n]"; n=$((n + 1))
  done
  f+="${mixl}amix=inputs=$n:normalize=0:duration=first"
  "$FF" -nostdin -loglevel error -y "${ins[@]}" -filter_complex "$f" -t "$D" "$WORK/mv-mix.wav"
  ln=$("$FF" -nostdin -hide_banner -i "$WORK/mv-mix.wav" -af loudnorm=I=$TRAILER_LUFS:TP=-1.5:LRA=11:print_format=json -f null - 2>&1 | tr -d ' "\t,')
  g() { echo "$ln" | grep "^$1:" | cut -d: -f2; }
  "$FF" -nostdin -loglevel error -y -i "$O" -i "$WORK/mv-mix.wav" -map 0:v -map 1:a -c:v copy -af \
    "loudnorm=I=$TRAILER_LUFS:TP=-1.5:LRA=11:measured_I=$(g input_i):measured_TP=$(g input_tp):measured_LRA=$(g input_lra):measured_thresh=$(g input_thresh):offset=$(g target_offset):linear=true,afade=t=in:d=0.3,afade=t=out:st=$(echo "$D - 1.5" | bc -l):d=1.5,aresample=48000" \
    -c:a aac -b:a 192k -movflags +faststart "$WORK/mv-out.mp4"
  mv "$WORK/mv-out.mp4" "$O"; echo "-> $O ($(printf '%.1f' "$D") s, ambience: ${amb[*]:-none})"
  fi
  # vertical: the 540x960 window blown up 2x; the game's logo fades in over the soil for the last seconds
  "$FF" -nostdin -loglevel error -y -i "$ROOT/production/press/itch/logo.png" -vf "scale=640:-2:flags=lanczos,format=rgba" "$WORK/mv-name.png"
  "$FF" -nostdin -loglevel error -y -i "$O" -loop 1 -t "$D" -i "$WORK/mv-name.png" -filter_complex \
    "[0:v]crop=540:960:690:60,scale=1080:1920:flags=neighbor[v0];[1:v]format=rgba,fade=t=in:st=$(echo "$D - 5.5" | bc -l):d=1.2:alpha=1,fade=t=out:st=$(echo "$D - 1.7" | bc -l):d=1.2:alpha=1[nm];[v0][nm]overlay=(W-w)/2:1630,format=yuv420p[v]" \
    -map "[v]" -map 0:a -c:v libx264 -preset slow -crf 19 -tune animation -c:a copy -movflags +faststart "$OUTD/$clip-vertical.mp4"
  echo "-> $OUTD/$clip-vertical.mp4"
  day="$(grep '^#dia' "$PLAN" | cut -d' ' -f2)"
  if [[ -n "$day" ]]; then mkdir -p "$REELS"; ln -f "$OUTD/$clip-vertical.mp4" "$REELS/d$day-vida-${clip#*-}.mp4"; echo "-> $REELS/d$day-vida-${clip#*-}.mp4"; fi
done
if [[ $KEEP -eq 0 ]]; then rm -rf "${FRAMES:?}"; echo "frames deleted"; fi
