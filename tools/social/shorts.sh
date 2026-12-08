#!/usr/bin/env bash
# Records and encodes the vertical Bluesky shorts (production/press/bluesky/NN-name.mp4: 1080x1920, 60 fps, H.264 + AAC).
# Every line of tools/social/shorts-planos.txt is one continuous take played by the test build, hidden (open -g -j),
# muted and without HUD, recorded natively in portrait (-screen-width 1080 -screen-height 1920: the PixelCameraRig
# renders a 216x384 low-res frame at scale 5, so the pixel art stays exact with no crop or rescale) as lossless 60 fps
# PNG frames (-nucleoRecordFps 60 -nucleoRecordPng). Sound: one of the game's synthesized tracks (Assets/Audio/Music,
# tools/audio/synth; no generative AI) from an offset, faded in and out, plus the game's own sound effects from the
# take's sonidos.tsv (tools/press/sonidos.py) 8 dB under the music, ducking it lightly; the whole normalised to -14 LUFS.
# One encode per short: libx264 crf 16, yuv420p, BT.709 tagged, AAC 256k. No text over the picture.
#
# Usage: tools/social/shorts.sh [--app <Nucleo.app>] [--only <name,name>] [--skip-record] [--keep] [--out <dir>]
#   --only         only the shorts whose name contains one of these (comma-separated)
#   --skip-record  encode from the frames already recorded (Builds/shorts-tmp/<name>)
#   --keep         keep the frames (default: deleted after the encode; ~3 MB each)
# Work files go to Builds/shorts-tmp (ignored by git). Emits files only; it never judges them.
set -euo pipefail
export LC_ALL=C
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; PLAN="$ROOT/tools/social/shorts-planos.txt"; ONLY=""; SKIP=0; KEEP=0
OUTD="$ROOT/production/press/bluesky"; FPS=60; W=1080; H=1920
FF=/opt/homebrew/bin/ffmpeg; FP=/opt/homebrew/bin/ffprobe
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --only) ONLY="$2"; shift;; --out) OUTD="$2"; shift;; --plan) PLAN="$2"; shift;;
  --skip-record) SKIP=1;; --keep) KEEP=1;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
WORK="$ROOT/Builds/shorts-tmp"; mkdir -p "$WORK" "$OUTD"

# The powers each zone is reached with (as in tools/press/trailer.sh).
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS,ESQUIVE; K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
keys() { case "$1" in @G) echo $K_G;; @B) echo $K_B;; @S) echo $K_S;; @M) echo $K_M;; @F) echo $K_F;; @L) echo $K_L;;
  @K) echo $K_K;; @R) echo $K_R;; *) echo "$1";; esac; }

if [[ $SKIP -eq 0 ]]; then
  [[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 1; }
  APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
  pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
  "$ROOT/tools/qa/identidad-unica.sh" "$APP"
fi

while IFS='|' read -r name room k from secs track toff extra; do
  [[ -z "$name" || "$name" == \#* ]] && continue
  if [[ -n "$ONLY" ]]; then hit=0; IFS=, read -r -a wants <<< "$ONLY"; for w in "${wants[@]}"; do [[ "$name" == *"$w"* ]] && hit=1; done
    [[ $hit -eq 1 ]] || continue; fi
  dir="$WORK/$name"
  read -r -a ex <<< "${extra:-}"
  if [[ $SKIP -eq 0 ]]; then
    rm -rf "${dir:?}"; mkdir -p "$dir"
    kk="$(keys "$k")"; ka=(); [[ -n "$kk" ]] && ka=(-nucleoKeys "$kk")
    rs=$(printf '%.3f' "$(echo "$secs + 0.2" | bc -l)")
    echo "rec $name ($room, ${rs}s from ${from}s)"
    open -g -j -n "$APP" --args -screen-width "$W" -screen-height "$H" -screen-fullscreen 0 -popupwindow -nucleoMute \
      -nucleoNoSave -nucleoNewGame -nucleoLang en -logFile "$dir.log" -nucleoRoom "$room" ${ka[@]+"${ka[@]}"} -nucleoNoHud \
      -nucleoInvulnerable ${ex[@]+"${ex[@]}"} -nucleoRecord "$dir" "$rs" -nucleoRecordFrom "$from" -nucleoRecordFps "$FPS" -nucleoRecordPng
    sleep 2
    for _ in $(seq 1 240); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
    if pgrep -f "$PAT" >/dev/null; then pkill -f "$PAT" || true; sleep 1; echo "  hung, killed"; fi
  fi
  have=$(find "$dir" -name 'f*.png' 2>/dev/null | wc -l | tr -d ' ')
  [[ "$have" -gt 0 ]] || { echo "  no frames for $name: skipped"; continue; }
  n=$(printf '%.0f' "$(echo "$secs * $FPS" | bc -l)"); sn=2
  [[ $((have - sn)) -lt "$n" ]] && echo "  only $((have - sn)) of $n frames, last one held"
  d=$(echo "$n / $FPS" | bc -l)
  T="$WORK/$name-a"; mkdir -p "$T"
  # music: the track from its offset (looped if short), faded, levelled to -18 LUFS
  "$FF" -nostdin -loglevel error -y -stream_loop -1 -ss "$toff" -i "$ROOT/Assets/Audio/Music/$track.wav" -t "$d" -ac 2 -ar 48000 \
    -af "afade=t=in:d=0.4,afade=t=out:st=$(echo "$d - 1.2" | bc -l):d=1.2" "$T/music.wav"
  # the game's sounds of this take
  echo "$dir 0 $n $((sn + 1))" > "$T/montaje.txt"
  python3 "$ROOT/tools/press/sonidos.py" "$T/montaje.txt" "$ROOT/Assets/Audio/Sfx" "$T" "$FPS"
  if [[ -s "$T/sfx-inputs.txt" ]]; then
    sin=(); while read -r w; do sin+=(-i "$w"); done < "$T/sfx-inputs.txt"
    "$FF" -nostdin -loglevel error -y "${sin[@]}" -/filter_complex "$T/sfx-filter.txt" -map "[sfx]" -ar 48000 -t "$d" "$T/sfx.wav"
    lm=$("$FF" -nostdin -hide_banner -i "$T/music.wav" -af ebur128 -f null - 2>&1 | awk '/I:/{v=$2} END{print v}')
    lsx=$("$FF" -nostdin -hide_banner -i "$T/sfx.wav" -af ebur128 -f null - 2>&1 | awk '/I:/{v=$2} END{print v}')
    sg=$(echo "$lm - 8 - ($lsx)" | bc -l)
    "$FF" -nostdin -loglevel error -y -i "$T/music.wav" -i "$T/sfx.wav" -filter_complex \
      "[1]apad,volume=${sg}dB,afade=t=out:st=$(echo "$d - 0.6" | bc -l):d=0.6,asplit[s1][s2];[0][s1]sidechaincompress=threshold=0.05:ratio=2.5:attack=5:release=250[md];[md][s2]amix=inputs=2:normalize=0:duration=first[o]" \
      -map "[o]" -ar 48000 "$T/mix.wav"
  else
    cp "$T/music.wav" "$T/mix.wav"
  fi
  ln=$("$FF" -nostdin -hide_banner -i "$T/mix.wav" -af loudnorm=I=-14:TP=-1.5:LRA=11:print_format=json -f null - 2>&1 | tr -d ' "\t,')
  mi=$(sed -n 's/^input_i://p' <<< "$ln"); mtp=$(sed -n 's/^input_tp://p' <<< "$ln"); mlra=$(sed -n 's/^input_lra://p' <<< "$ln")
  mth=$(sed -n 's/^input_thresh://p' <<< "$ln"); moff=$(sed -n 's/^target_offset://p' <<< "$ln")
  "$FF" -nostdin -loglevel error -y -i "$T/mix.wav" -af \
    "loudnorm=I=-14:TP=-1.5:LRA=11:measured_I=$mi:measured_TP=$mtp:measured_LRA=$mlra:measured_thresh=$mth:offset=$moff:linear=true,alimiter=limit=0.8:level=false,aresample=48000" \
    -c:a pcm_s24le "$T/audio.wav"
  # picture: the frames as recorded (exact pixels), a short fade from and to black, one encode
  O="$OUTD/$name.mp4"
  "$FF" -nostdin -loglevel error -y -framerate "$FPS" -start_number "$sn" -i "$dir/f%05d.png" -i "$T/audio.wav" -filter_complex \
    "[0:v]tpad=stop_mode=clone:stop=$n,trim=end_frame=$n,fade=t=in:st=0:d=0.25,fade=t=out:st=$(echo "$d - 0.5" | bc -l):d=0.5,scale=flags=neighbor+accurate_rnd+full_chroma_int:out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv[v]" \
    -map "[v]" -map 1:a -c:v libx264 -preset slow -tune animation -profile:v high -level:v 4.2 -crf 16 -r "$FPS" -g "$((FPS * 2))" \
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv \
    -c:a aac -b:a 256k -ar 48000 -t "$d" -movflags +faststart "$O"
  mkdir -p "$WORK/check"
  for k in 0.15 0.5 0.85; do
    fr=$(printf '%05d' "$(printf '%.0f' "$(echo "$sn + $n * $k" | bc -l)")")
    [[ -f "$dir/f$fr.png" ]] && cp "$dir/f$fr.png" "$WORK/check/$name-$k.png"
  done
  printf -- "-> %s (%s, %.2f s)\n" "$O" "$(du -h "$O" | cut -f1)" "$("$FP" -v error -show_entries format=duration -of csv=p=0 "$O")"
  if [[ $KEEP -eq 0 ]]; then rm -rf "${dir:?}"; fi
done < "$PLAN"
