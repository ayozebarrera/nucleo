#!/usr/bin/env bash
# Records and edits the Nucleo trailer: production/press/trailer.mp4 (3840x2160 master, the 1920x1080 cut doubled
# pixel for pixel), trailer-1080.mp4 (1920x1080) and, with --vertical, trailer-vertical.mp4 (1080x1920); 60 fps, H.264 +
# AAC 320k. Every shot of tools/press/trailer-planos.txt is played by the test build, hidden (open -g -j) and muted, one
# launch at a time, and recorded with -nucleoRecord (60 fps lossless PNG frames, -nucleoRecordFps 60 -nucleoRecordPng; no HUD). The claims and the corner labels are drawn by the
# game itself over the shot with the pixel kit (-nucleoCaptionOver, -nucleoLabel); the end card is the title screen
# without its menu. ffmpeg cuts it all together and lays the game's synthesized tracks under it (tools/audio/synth; no
# generative AI): one track per act, each starting on a "musica" line, the shots of an act cut on its beat ("<n>b");
# "sfx" lines lay one of the game's sound effects at that point (the title's hit).
#
# Usage: tools/press/trailer.sh [--app <Nucleo.app>] [--lang es|en] [--only <substring>] [--skip-record] [--keep]
#                               [--out <file.mp4>] [--vertical] [--plan <file>] [--endline <text>]
#   --only         record only the shots whose name contains one of these (comma-separated) (the others reuse their earlier frames)
#   --skip-record  edit from the frames already recorded
#   --keep         keep the frames (default: deleted after the edit; PNG, ~1-2 MB each)
#   --vertical     also write <out>-vertical.mp4 (1080x1920: the frame centred on a blurred copy of itself)
#   --fps          30 or 60 (default 60): recorded and edited frame rate
# Quality: the segments and the cut stay lossless (libx264rgb -qp 0, RGB) and every output is encoded once, from it.
# The 4K master keeps the full colour of the 1080 cut: its chroma planes are the 1080 cut's own (4:4:4 at 1080 = 4:2:0
# at 4K) and only the luma is doubled (nearest), so no pixel-art colour edge is averaged. BT.709, limited range, tagged.
#   --endline      a line in the game's title lettering (tools/press/rotulo.py) under the logo of the last "titulo" shot,
#                  fading in after the logo's hit (e.g. "Demo gratis en itch.io"); the vertical cut gets it bigger, under the frame
# fx may also carry "s<s>": skip the first s seconds of the recorded frames (recorded that much longer), so a long take
# can be trimmed to its best window in the edit without recording it again.
# "toma" lines record one long take that is never cut in itself; a plano whose room is "=<take name>" records nothing and
# cuts its window from that take ("s<s>" picks the window), so several shots share one recording (less disk, same game).
# Shots with a claim, a label or the boss bar (-nucleoCaptionOver, -nucleoLabel, -nucleoBossHud) are recorded per language; the rest are shared.
# Work files go to Builds/press-tmp (ignored by git). Emits files only; it never judges them.
set -euo pipefail
export LC_ALL=C # decimal points for bc, printf and ffmpeg
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; PLAN="$ROOT/tools/press/trailer-planos.txt"; LANG_ARG=es; ONLY=""; SKIP=0; KEEP=0; VERT=0; ENDLINE=
OUT="$ROOT/production/press/trailer.mp4"; FPS=60
FF=/opt/homebrew/bin/ffmpeg; FP=/opt/homebrew/bin/ffprobe
while [[ $# -gt 0 ]]; do case "$1" in
  --app) APP="$2"; shift;; --lang) LANG_ARG="$2"; shift;; --only) ONLY="$2"; shift;; --out) OUT="$2"; shift;; --plan) PLAN="$2"; shift;;
  --endline) ENDLINE="$2"; shift;;
  --skip-record) SKIP=1;; --keep) KEEP=1;; --vertical) VERT=1;; --fps) FPS="$2"; shift;;
  *) echo "unknown argument $1" >&2; exit 1;;
esac; shift; done
[[ "$FPS" == 30 || "$FPS" == 60 ]] || { echo "--fps is 30 or 60"; exit 1; }
WORK="$ROOT/Builds/press-tmp"; FRAMES="$WORK/frames"; SEG="$WORK/seg-$LANG_ARG"
# shots that carry text are recorded per language
fdir() { if [[ "$2" == *-nucleoCaptionOver* || "$2" == *-nucleoLabel* || "$2" == *-nucleoBossHud* || "$2" == *-nucleoMap* ]]; then echo "$FRAMES/$1-$LANG_ARG"; else echo "$FRAMES/$1"; fi; }
mkdir -p "$FRAMES" "$SEG" "$(dirname "$OUT")"
BPM=60
dur() { # "<n>b" -> seconds at the current section's BPM; plain seconds stay
  if [[ "$1" == *b ]]; then echo "${1%b} * 60 / $BPM" | bc -l; else echo "$1"; fi; }

# The powers each zone is reached with (as in tools/qa/galeria-*.txt).
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS,ESQUIVE; K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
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
  while IFS='|' read -r kind name a b from secs fx extra; do
    [[ -z "$kind" || "$kind" == \#* ]] && continue
    [[ "$kind" == musica ]] && { BPM="$fx"; continue; }
    [[ "$kind" == plano || "$kind" == titulo || "$kind" == toma ]] || continue
    [[ "$kind" == plano && "$a" == =* ]] && continue # cut from a take: nothing to record
    if [[ -n "$ONLY" ]]; then hit=0; IFS=, read -r -a wants <<< "$ONLY"; for w in "${wants[@]}"; do [[ "$name" == *"$w"* ]] && hit=1; done
      [[ $hit -eq 1 ]] || continue; fi
    dir="$(fdir "$name" "${extra:-}")"; rm -rf "${dir:?}"; mkdir -p "$dir"
    read -r -a ex <<< "${extra:-}"
    sk=0; [[ "$fx" =~ s([0-9.]+) ]] && sk="${BASH_REMATCH[1]}"
    rs=$(printf '%.3f' "$(echo "$(dur "$secs") + $sk + 0.2" | bc -l)")
    case "$kind" in
      plano|toma)
        echo "$kind $name ($a, ${rs}s from ${from}s)"
        k="$(keys "$b")"; ka=(); [[ -n "$k" ]] && ka=(-nucleoKeys "$k")
        launch "$dir.log" -nucleoRoom "$a" ${ka[@]+"${ka[@]}"} -nucleoNoHud -nucleoInvulnerable ${ex[@]+"${ex[@]}"} \
          -nucleoRecord "$dir" "$rs" -nucleoRecordFrom "$from" -nucleoRecordFps "$FPS" -nucleoRecordPng ;;
      titulo)
        echo "titulo $name"
        tc=(-nucleoTitleCentered); [[ ${#ex[@]} -gt 0 ]] && tc=("${ex[@]}") # extra args replace the centring (e.g. "-": the title as players see it)
        launch "$dir.log" -nucleoTitle -nucleoTitleNoMenu "${tc[@]}" -nucleoNoHud -nucleoRecord "$dir" "$rs" -nucleoRecordFrom "$from" \
          -nucleoRecordFps "$FPS" -nucleoRecordPng ;;
    esac
    n=$(find "$dir" -name 'f*.png' | wc -l | tr -d ' ')
    echo "  $n frames"
  done < "$PLAN"
fi

# ------------------------------------------------------------------ edit
# Each shot becomes a lossless segment of an exact number of frames (its fades from fx); "negro" lines are black, silent gaps.
LOSSLESS=(-c:v libx264rgb -preset medium -qp 0 -r "$FPS") # RGB, bit-exact: the only lossy step is each output's encode
# Music sections: <name> <track> <offset> <fade in> <fade out> <start frame> <end frame>.
: > "$SEG/lista.txt"; : > "$SEG/musica.txt"; : > "$SEG/sfx.txt"; : > "$SEG/montaje.txt"; frames=0; BPM=60; cur=""; last_title=""
close_section() { [[ -n "$cur" ]] && echo "$cur $1" >> "$SEG/musica.txt"; cur=""; }
while IFS='|' read -r kind name a b from secs fx extra; do
  [[ -z "$kind" || "$kind" == \#* ]] && continue
  seg="$SEG/$name.mkv"
  case "$kind" in
    musica)
      close_section "$frames"; BPM="$fx"; cur="$name $a $b $from $secs $frames"; continue ;;
    sfx)
      echo "$a $b $frames" >> "$SEG/sfx.txt"; continue ;;
    negro)
      close_section "$frames"
      n=$(printf '%.0f' "$(echo "$a * $FPS" | bc -l)")
      "$FF" -nostdin -loglevel error -y -f lavfi -i "color=c=black:s=1920x1080:r=$FPS" -frames:v "$n" \
        -vf format=rgb24 "${LOSSLESS[@]}" "$seg" ;;
    toma)
      fdir "$name" "${extra:-}" > "$SEG/toma-$name"; continue ;;
    plano|titulo)
      dir="$(fdir "$name" "${extra:-}")"
      [[ "$kind" == plano && "$a" == =* ]] && dir="$(cat "$SEG/toma-${a#=}")"
      have=0; [[ -d "$dir" ]] && have=$(find "$dir" -name 'f*.png' | wc -l | tr -d ' ')
      [[ "$have" -gt 0 ]] || { echo "no frames for $name: skipped"; continue; }
      n=$(printf '%.0f' "$(echo "$(dur "$secs") * $FPS" | bc -l)")
      [[ "$have" -lt "$n" ]] && { echo "  $name: only $have of $n frames, last one held"; }
      d=$(echo "$n / $FPS" | bc -l); fi_=0; fo=0
      [[ "$fx" =~ i([0-9.]+) ]] && fi_="${BASH_REMATCH[1]}"
      [[ "$fx" =~ o([0-9.]+) ]] && fo="${BASH_REMATCH[1]}"
      vf="scale=1920:1080:flags=neighbor,tpad=stop_mode=clone:stop=$n"
      [[ "$fi_" != 0 ]] && vf="$vf,fade=t=in:st=0:d=$fi_"
      [[ "$fo" != 0 ]] && vf="$vf,fade=t=out:st=$(echo "$d - $fo" | bc -l):d=$fo"
      sk=0; [[ "$fx" =~ s([0-9.]+) ]] && sk="${BASH_REMATCH[1]}"
      sn=$(printf '%.0f' "$(echo "$FPS / 30 + $sk * $FPS" | bc -l)") # the take's first used frame (as at 30 fps: the second 1/30 s)
      [[ $((have - sn + 1)) -lt "$n" ]] && echo "  $name: only $((have - sn + 1)) of $n frames after the skip, last one held"
      [[ "$kind" == titulo ]] && last_title="$frames $n"
      "$FF" -nostdin -loglevel error -y -framerate "$FPS" -start_number "$sn" -i "$dir/f%05d.png" -vf "$vf,format=rgb24" \
        -frames:v "$n" "${LOSSLESS[@]}" -an "$seg"
      echo "$dir $frames $n $sn" >> "$SEG/montaje.txt" ;;
    *) continue ;;
  esac
  echo "file '$seg'" >> "$SEG/lista.txt"
  frames=$((frames + n))
done < "$PLAN"
close_section "$frames"
printf "video %d frames (%.2f s at %d fps)\n" "$frames" "$(echo "$frames / $FPS" | bc -l)" "$FPS"
cat "$SEG/musica.txt"
"$FF" -nostdin -loglevel error -y -f concat -safe 0 -i "$SEG/lista.txt" -c copy "$SEG/video.mkv"
dur_all=$(echo "$frames / $FPS" | bc -l)

# Music: each section is its track from <offset>, trimmed to the section (looped if the section is longer), faded in
# and out, levelled to a target loudness (calm acts -18 LUFS, the central act -15: louder on purpose, but no jump
# beyond that) and placed at its start; the sum is normalised to -16 LUFS integrated (two-pass, linear).
MUS="$ROOT/Assets/Audio/Music"; inputs=(); filt=""; labels=""; i=0
while read -r sname track off fin fout f0 f1; do
  s0=$(echo "$f0 / $FPS" | bc -l); len=$(echo "($f1 - $f0) / $FPS" | bc -l)
  tgt=-18; [[ "$sname" == b ]] && tgt=-15
  src="$MUS/$track.wav"
  if [[ "$track" == @* ]]; then # a cue composed for the trailer (tools/audio/synth/gen_<name>.py), rendered here
    src="$WORK/${track#@}.wav"
    PYA="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}"
    [[ -x "$PYA" ]] || { echo "no numpy python at $PYA (tools/audio/build.sh creates it; or set NUCLEO_AUDIO_PY)"; exit 1; }
    (cd "$ROOT/tools/audio/synth" && "$PYA" "gen_${track#@}.py" "$src")
  fi
  "$FF" -nostdin -loglevel error -y -stream_loop -1 -ss "$off" -i "$src" -t "$len" -ac 2 -ar 48000 "$SEG/m-$sname.wav"
  lufs=$("$FF" -nostdin -hide_banner -i "$SEG/m-$sname.wav" -af ebur128 -f null - 2>&1 | awk '/I:/{v=$2} END{print v}')
  gain=$(echo "$tgt - ($lufs)" | bc -l)
  ms=$(printf '%.0f' "$(echo "$s0 * 1000" | bc -l)")
  st=$(echo "$len - $fout" | bc -l)
  inputs+=(-i "$SEG/m-$sname.wav")
  filt="$filt[$i]volume=${gain}dB,afade=t=in:d=$fin,afade=t=out:st=$st:d=$fout,adelay=${ms}|${ms}[s$i];"
  labels="$labels[s$i]"; i=$((i + 1))
  printf "  music %s: %s from %.2f s, %.2f s long, %s LUFS -> %s\n" "$sname" "$track" "$s0" "$len" "$lufs" "$tgt"
done < "$SEG/musica.txt"
while read -r fx_name fx_db f0; do # game sound effects on top (the title's hit)
  ms=$(printf '%.0f' "$(echo "$f0 * 1000 / $FPS" | bc -l)")
  inputs+=(-i "$ROOT/Assets/Audio/Sfx/$fx_name.wav")
  filt="$filt[$i]aformat=channel_layouts=stereo,aresample=48000,volume=${fx_db}dB,adelay=${ms}|${ms}[s$i];"
  labels="$labels[s$i]"; i=$((i + 1))
  printf "  sfx %s at %.2f s (%s dB)\n" "$fx_name" "$(echo "$f0 / $FPS" | bc -l)" "$fx_db"
done < "$SEG/sfx.txt"
"$FF" -nostdin -loglevel error -y "${inputs[@]}" -filter_complex \
  "${filt}${labels}amix=inputs=$i:normalize=0:duration=longest,apad,atrim=0:$dur_all[m]" -map "[m]" -ar 48000 "$SEG/mix.wav"
# The game's own sounds (tools/press/sonidos.py, from each shot's sonidos.tsv) under the music: the stem sits 8 dB below
# the music's loudness and lightly ducks it on each hit; then the whole is normalised (two-pass, linear).
python3 "$ROOT/tools/press/sonidos.py" "$SEG/montaje.txt" "$ROOT/Assets/Audio/Sfx" "$SEG" "$FPS"
if [[ -s "$SEG/sfx-inputs.txt" ]]; then
  sin=(); while read -r w; do sin+=(-i "$w"); done < "$SEG/sfx-inputs.txt"
  "$FF" -nostdin -loglevel error -y "${sin[@]}" -/filter_complex "$SEG/sfx-filter.txt" -map "[sfx]" -ar 48000 -t "$dur_all" "$SEG/sfx.wav"
  lm=$("$FF" -nostdin -hide_banner -i "$SEG/mix.wav" -af ebur128 -f null - 2>&1 | awk '/I:/{v=$2} END{print v}')
  lsx=$("$FF" -nostdin -hide_banner -i "$SEG/sfx.wav" -af ebur128 -f null - 2>&1 | awk '/I:/{v=$2} END{print v}')
  sg=$(echo "$lm - 8 - ($lsx)" | bc -l)
  printf "  sfx stem %s LUFS, music %s LUFS -> sfx gain %.1f dB\n" "$lsx" "$lm" "$sg"
  "$FF" -nostdin -loglevel error -y -i "$SEG/mix.wav" -i "$SEG/sfx.wav" -filter_complex \
    "[1]apad,volume=${sg}dB,asplit[s1][s2];[0][s1]sidechaincompress=threshold=0.05:ratio=2.5:attack=5:release=250[md];\
[md][s2]amix=inputs=2:normalize=0:duration=first[o]" -map "[o]" -ar 48000 "$SEG/mix2.wav"
  mv "$SEG/mix2.wav" "$SEG/mix.wav"
fi
ln=$("$FF" -nostdin -hide_banner -i "$SEG/mix.wav" -af loudnorm=I=${TRAILER_LUFS:--16}:TP=-1.5:LRA=11:print_format=json -f null - 2>&1 | tr -d ' "\t,')
mi=$(sed -n 's/^input_i://p' <<< "$ln"); mtp=$(sed -n 's/^input_tp://p' <<< "$ln"); mlra=$(sed -n 's/^input_lra://p' <<< "$ln")
mth=$(sed -n 's/^input_thresh://p' <<< "$ln"); moff=$(sed -n 's/^target_offset://p' <<< "$ln")
"$FF" -nostdin -loglevel error -y -i "$SEG/mix.wav" -af \
  "loudnorm=I=${TRAILER_LUFS:--16}:TP=-1.5:LRA=11:measured_I=$mi:measured_TP=$mtp:measured_LRA=$mlra:measured_thresh=$mth:offset=$moff:linear=true,alimiter=limit=0.75:level=false:attack=2:release=60,aresample=48000" \
  -c:a pcm_s24le "$SEG/music.wav"
PLAIN="$SEG/plain.mkv" # the lossless cut without the end line (the vertical one draws its own, bigger)
"$FF" -nostdin -loglevel error -y -i "$SEG/video.mkv" -i "$SEG/music.wav" -map 0:v -map 1:a -c:v copy -c:a copy -shortest "$PLAIN"
# the end line: in after the logo's hit (ENDLINE_AT s into the last title shot), out with the title's own fade
EL_AT="${ENDLINE_AT:-1.6}"; EL_OUT="${ENDLINE_OUT:-3.0}"
MASTER="$SEG/master.mkv" # the lossless 1080 cut with the end line: every 16:9 output is encoded once from it
if [[ -n "$ENDLINE" && -n "$last_title" ]]; then
  PYA="${NUCLEO_AUDIO_PY:-$ROOT/tools/audio/.venv/bin/python}"
  read -r tf0 tn <<< "$last_title"
  e0=$(echo "$tf0 / $FPS + $EL_AT" | bc -l); e1=$(echo "($tf0 + $tn) / $FPS - $EL_OUT" | bc -l)
  "$PYA" "$ROOT/tools/press/rotulo.py" "$SEG/endline.png" 1800 "title:${ENDLINE_SCALE:-6}:$ENDLINE" >/dev/null
  "$FF" -nostdin -loglevel error -y -i "$PLAIN" -framerate "$FPS" -loop 1 -i "$SEG/endline.png" -filter_complex \
    "[1:v]format=rgba,fade=t=in:st=$e0:d=0.5:alpha=1,fade=t=out:st=$e1:d=$EL_OUT:alpha=1[t];[0:v][t]overlay=(W-w)/2:${ENDLINE_Y:-790}:shortest=1:format=rgb,format=rgb24[v]" \
    -map "[v]" -map 0:a "${LOSSLESS[@]}" -c:a copy "$MASTER"
else
  cp "$PLAIN" "$MASTER"
fi
# One encode per output. BT.709 limited range, tagged; x264 high quality for animation; AAC 320k.
TAGS=(-colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv)
ENC=(-c:v libx264 -preset slow -tune animation -profile:v high -pix_fmt yuv420p -r "$FPS" -g "$((FPS * 2))" "${TAGS[@]}"
     -c:a aac -b:a 320k -ar 48000 -movflags +faststart)
TOYUV="scale=flags=neighbor+accurate_rnd+full_chroma_int:out_color_matrix=bt709:out_range=tv,format=yuv444p"
# 4K: the 1080 cut in 4:4:4; its luma doubled (nearest) and its chroma planes kept as they are = 4:2:0 at 3840x2160
"$FF" -nostdin -loglevel error -y -i "$MASTER" -filter_complex \
  "[0:v]$TOYUV,extractplanes=y+u+v[y][u][v];[y]scale=3840:2160:flags=neighbor[y2];[y2][u][v]mergeplanes=map1s=1:map2s=2:format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv[o]" \
  -map "[o]" -map 0:a "${ENC[@]}" -crf "${TRAILER_CRF_4K:-13}" -level:v 5.2 "$OUT"
echo "-> $OUT ($(du -h "$OUT" | cut -f1), $($FP -v error -show_entries format=duration -of csv=p=0 "$OUT") s)"
O1080="${OUT%.mp4}-1080.mp4" # 1920x1080 for social: the chroma halved by area (box) averaging
"$FF" -nostdin -loglevel error -y -i "$MASTER" -vf \
  "scale=flags=area+accurate_rnd:out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv" \
  "${ENC[@]}" -crf "${TRAILER_CRF_1080:-14}" -level:v 4.2 "$O1080"
echo "-> $O1080 ($(du -h "$O1080" | cut -f1))"

if [[ $VERT -eq 1 ]]; then
  V="${OUT%.mp4}-vertical.mp4"
  vin=(-i "$PLAIN"); vtx=""; vmap="v"
  if [[ -n "$ENDLINE" && -n "$last_title" ]]; then
    "$PYA" "$ROOT/tools/press/rotulo.py" "$SEG/endline-v.png" 1040 "title:${ENDLINE_VSCALE:-5}:$ENDLINE" >/dev/null
    vin+=(-framerate "$FPS" -loop 1 -i "$SEG/endline-v.png"); vmap="v2"
    vtx=";[1:v]format=rgba,fade=t=in:st=$e0:d=0.5:alpha=1,fade=t=out:st=$e1:d=$EL_OUT:alpha=1[t];[v][t]overlay=(W-w)/2:${ENDLINE_VY:-1340}:shortest=1:format=rgb[v2]"
  fi
  # the frame scaled to 1080 wide by area averaging (nearest at 0.5625 drops pixel columns unevenly)
  "$FF" -nostdin -loglevel error -y "${vin[@]}" -filter_complex \
    "[0:v]split[a][b];[a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=20:2,eq=brightness=-0.15,format=rgb24[bg];\
[b]scale=1080:-2:flags=area+accurate_rnd[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2:format=rgb[v]$vtx;\
[$vmap]scale=flags=area+accurate_rnd:out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv[o]" \
    -map "[o]" -map 0:a "${ENC[@]}" -crf "${TRAILER_CRF_V:-14}" -level:v 4.2 "$V"
  echo "-> $V"
fi

if [[ $KEEP -eq 0 ]]; then rm -rf "${FRAMES:?}"; echo "frames deleted"; fi
