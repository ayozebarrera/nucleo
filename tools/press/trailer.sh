#!/usr/bin/env bash
# Records and edits the Nucleo trailer (production/press/trailer.mp4, 1920x1080, 30 fps, H.264 + AAC).
# Every shot of tools/press/trailer-planos.txt is played by the test build, hidden (open -g -j) and muted, one launch
# at a time, and recorded with -nucleoRecord (30 fps frames, no HUD); caption cards are drawn by the game itself with the
# pixel font (-nucleoCaption <loc key>), the end card is the title screen without its menu. ffmpeg cuts it all together
# with short dips to black and lays one of the game's synthesized tracks under it (tools/audio/synth; no generative AI).
#
# Usage: tools/press/trailer.sh [--app <Nucleo.app>] [--lang es|en] [--only <substring>] [--skip-record] [--keep]
#                               [--out <file.mp4>] [--vertical]
#   --only         record only the shots whose name contains one of these (comma-separated) (the others reuse their earlier frames)
#   --skip-record  edit from the frames already recorded
#   --keep         keep the frames (default: deleted after the edit; they weigh ~0.45 MB each). Record and edit
#                  Spanish with --keep, then --lang en --only r1,r2,r3 --out .../trailer-en.mp4 reuses the shots.
#   --vertical     also write <out>-vertical.mp4 (1080x1920: the frame centred on a blurred copy of itself)
# Work files go to Builds/press-tmp (ignored by git). Emits files only; it never judges them.
set -euo pipefail
export LC_ALL=C # decimal points for bc, printf and ffmpeg
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; LANG_ARG=es; ONLY=""; SKIP=0; KEEP=0; VERT=0
OUT="$ROOT/production/press/trailer.mp4"
FF=/opt/homebrew/bin/ffmpeg
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --lang) LANG_ARG="$2"; shift;; --only) ONLY="$2"; shift;; --out) OUT="$2"; shift;;
  --skip-record) SKIP=1;; --keep) KEEP=1;; --vertical) VERT=1;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
PLAN="$ROOT/tools/press/trailer-planos.txt"
WORK="$ROOT/Builds/press-tmp"; FRAMES="$WORK/frames"; SEG="$WORK/seg-$LANG_ARG"
# shots and the title are shared by both languages; caption cards are recorded per language
fdir() { if [[ "$1" == rotulo ]]; then echo "$FRAMES/$2-$LANG_ARG"; else echo "$FRAMES/$2"; fi; }
mkdir -p "$FRAMES" "$SEG" "$(dirname "$OUT")"

# The powers each zone is reached with (as in tools/qa/galeria-*.txt).
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS; K_S=PURIFICAR,LIANAS,LEER,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
K_H=$K_R,SELLO,MEMORIA_1,MEMORIA_2,MEMORIA_3,MEMORIA_4
keys() { case "$1" in @G) echo $K_G;; @B) echo $K_B;; @S) echo $K_S;; @M) echo $K_M;; @F) echo $K_F;; @L) echo $K_L;;
  @K) echo $K_K;; @R) echo $K_R;; @H) echo $K_H;; *) echo "$1";; esac; }

# ------------------------------------------------------------------ recording
if [[ $SKIP -eq 0 ]]; then
  [[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 1; }
  APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
  pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
  "$ROOT/tools/qa/identidad-unica.sh" "$APP"
  launch() { # <log> <args...>: one hidden, muted launch; waits until the player quits (240 s at most)
    local log="$1"; shift; rm -f "$log"
    open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute \
      -nucleoNewGame -nucleoLang "$LANG_ARG" -logFile "$log" "$@"
    sleep 2
    for _ in $(seq 1 240); do pgrep -f "$PAT" >/dev/null || return 0; sleep 1; done
    pkill -f "$PAT" || true; sleep 1; echo "  hung, killed"
  }
  while IFS='|' read -r kind name a b from secs extra; do
    [[ -z "$kind" || "$kind" == \#* ]] && continue
    if [[ -n "$ONLY" ]]; then hit=0; IFS=, read -r -a wants <<< "$ONLY"; for w in "${wants[@]}"; do [[ "$name" == *"$w"* ]] && hit=1; done
      [[ $hit -eq 1 ]] || continue; fi
    dir="$(fdir "$kind" "$name")"; rm -rf "${dir:?}"; mkdir -p "$dir"
    read -r -a ex <<< "${extra:-}"
    case "$kind" in
      plano)
        echo "plano $name ($a, ${secs}s from ${from}s)"
        k="$(keys "$b")"; ka=(); [[ -n "$k" ]] && ka=(-nucleoKeys "$k")
        launch "$dir.log" -nucleoRoom "$a" ${ka[@]+"${ka[@]}"} -nucleoNoHud -nucleoInvulnerable ${ex[@]+"${ex[@]}"} \
          -nucleoRecord "$dir" "$secs" -nucleoRecordFrom "$from" ;;
      rotulo)
        echo "rotulo $name ($a)"
        launch "$dir.log" -nucleoRoom G1 -nucleoCaption "$a" -nucleoShots 1.0:card -nucleoOut "$dir" ;;
      titulo)
        echo "titulo $name"
        launch "$dir.log" -nucleoTitle -nucleoTitleNoMenu -nucleoNoHud -nucleoRecord "$dir" "$secs" -nucleoRecordFrom "$from" ;;
    esac
    n=$(find "$dir" -name '*.jpg' -o -name '*.png' | wc -l | tr -d ' ')
    echo "  $n frames"
  done < "$PLAN"
fi

# ------------------------------------------------------------------ edit
# Each shot becomes a segment with a short dip from and to black (0.15 s); cards fade in and out (0.4 s).
: > "$SEG/lista.txt"; total=0; TA=""; TB=""
while IFS='|' read -r kind name a b from secs extra; do
  [[ -z "$kind" || "$kind" == \#* ]] && continue
  dir="$(fdir "$kind" "$name")"; seg="$SEG/$name.mp4"
  case "$kind" in
    plano|titulo)
      n=$(find "$dir" -name 'f*.jpg' | wc -l | tr -d ' ')
      [[ "$n" -gt 0 ]] || { echo "no frames for $name: skipped"; continue; }
      want=$(printf '%.0f' "$(echo "$secs * 30" | bc -l)"); [[ "$want" -lt "$n" ]] && n=$want # shortened after recording
      d=$(echo "$n / 30" | bc -l); fi_=0.15; fo=0.15
      [[ "$kind" == titulo ]] && { fi_=0.8; fo=1.2; }
      st=$(echo "$d - $fo" | bc -l)
      "$FF" -nostdin -loglevel error -y -framerate 30 -i "$dir/f%05d.jpg" \
        -vf "scale=1920:1080:flags=neighbor,fade=t=in:st=0:d=$fi_,fade=t=out:st=$st:d=$fo,format=yuv420p" \
        -frames:v "$n" -c:v libx264 -preset slow -crf 19 -r 30 -an "$seg" ;;
    rotulo)
      d="$b"
      [[ -f "$dir/card.png" ]] || { echo "no card for $name: skipped"; continue; }
      st=$(echo "$d - 0.4" | bc -l)
      "$FF" -nostdin -loglevel error -y -loop 1 -framerate 30 -t "$d" -i "$dir/card.png" \
        -vf "scale=1920:1080:flags=neighbor,fade=t=in:st=0:d=0.4,fade=t=out:st=$st:d=0.4,format=yuv420p" \
        -c:v libx264 -preset slow -crf 19 -r 30 -an "$seg" ;;
    *) continue ;;
  esac
  # the music changes on the second and third cards: the climax and the close
  if [[ "$kind" == rotulo ]]; then if [[ -z "$TA" ]]; then TA=x; elif [[ "$TA" == x ]]; then TA="$total"; else TB="$total"; fi; fi
  echo "file '$seg'" >> "$SEG/lista.txt"
  total=$(echo "$total + $d" | bc -l)
done < "$PLAN"
printf "video %.1f s\n" "$total"
"$FF" -nostdin -loglevel error -y -f concat -safe 0 -i "$SEG/lista.txt" -c copy "$SEG/video.mp4"
dur=$(/opt/homebrew/bin/ffprobe -v error -show_entries format=duration -of csv=p=0 "$SEG/video.mp4")

# Music: the Grieta theme (the four-note motif) for the calm start and the growth, crossfading into La Sombra's boss
# theme for the climax, then the ending theme under the last shots and the title; 3 s fade out at the end.
MUS="$ROOT/Assets/Audio/Music"
[[ -n "$TB" && "$TA" != x ]] || { TA=$(echo "$dur * 0.55" | bc -l); TB=$(echo "$dur * 0.82" | bc -l); }
t2=$(echo "$TA + 1.5" | bc -l); t3=$(echo "$TB - $TA + 3" | bc -l); t1=$(echo "$dur - $TB + 1.5" | bc -l)
fo=$(echo "$dur - 3" | bc -l)
"$FF" -nostdin -loglevel error -y -i "$MUS/theme_grieta.wav" -i "$MUS/boss_sombra.wav" -i "$MUS/ending_theme.wav" -filter_complex \
  "[0]atrim=0:$t2,afade=t=in:d=1.5,aresample=48000[a];[1]atrim=0:$t3,aresample=48000[b];[2]atrim=0:$t1,aresample=48000[c];\
[a][b]acrossfade=d=3[ab];[ab][c]acrossfade=d=3,atrim=0:$dur,afade=t=out:st=$fo:d=3,loudnorm=I=-16:TP=-1.5,aresample=48000[m]" \
  -map "[m]" -ac 2 -c:a aac -b:a 192k "$SEG/music.m4a"
"$FF" -nostdin -loglevel error -y -i "$SEG/video.mp4" -i "$SEG/music.m4a" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 192k \
  -shortest -movflags +faststart "$OUT"
echo "-> $OUT ($(du -h "$OUT" | cut -f1), $(/opt/homebrew/bin/ffprobe -v error -show_entries format=duration -of csv=p=0 "$OUT") s)"

if [[ $VERT -eq 1 ]]; then
  V="${OUT%.mp4}-vertical.mp4"
  "$FF" -nostdin -loglevel error -y -i "$OUT" -filter_complex \
    "[0:v]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=20:2,eq=brightness=-0.15[bg];\
[0:v]scale=1080:-2:flags=neighbor[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2,format=yuv420p" \
    -c:v libx264 -preset slow -crf 19 -c:a copy -movflags +faststart "$V"
  echo "-> $V"
fi

if [[ $KEEP -eq 0 ]]; then rm -rf "${FRAMES:?}"; echo "frames deleted"; fi
