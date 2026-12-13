#!/usr/bin/env bash
# The expedition: the WHOLE world walked in the game, in the order the player wins the powers, hidden and muted, no
# enemies and every boss room already beaten (-nucleoSinEnemigos). Planned by tools/qa/expedicion_plan.py and cut KEY TO
# KEY into tramos (developer's design, 2026-12-13): each tramo starts from its checkpoint (its first room and door, the
# keys and world flags held there, as a save would have them) and ends at the item that gives the next key. Tramos are
# independent, so they run in parallel (one copy of the player each, cloned with APFS) and one can be re-run alone.
# A room the pilot cannot get through is logged ATASCO (the tramo goes on from its next room); an item that did not give
# its key is logged NO DA (and given). Bug 2026-12-13: G10 and M1 had items out of reach and a buried door, and no
# check walked them in the game.
#
# Usage: tools/qa/expedicion.sh [--app <Nucleo.app>] [--out <dir>] [--planes <dir>] [--paralelo N] [--velocidad N]
#                               [--tramos "00 07 12"] [--salas "G10,M1"]
#   --planes   tramos already planned (<dir>/tramos.txt); default: plan now into <out>/planes (~2 min)
#   --tramos   only these tramos;  --salas  only the tramos that walk any of these rooms
# Exit 0 when every tramo run reaches its end with no ATASCO and no NO DA; 1 otherwise. Writes <out>/resumen.txt.
# The script counts; the planner and the game only observe.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; OUT="$ROOT/Builds/expedicion"; PLANES=""; PAR=4; SPEED=1; ONLY=""; ROOMS=""
while [[ $# -gt 0 ]]; do case "$1" in --app) APP="$2"; shift;; --out) OUT="$2"; shift;; --planes) PLANES="$2"; shift;;
  --paralelo) PAR="$2"; shift;; --velocidad) SPEED="$2"; shift;; --tramos) ONLY="$2"; shift;; --salas) ROOMS="$2"; shift;;
  *) echo "unknown arg $1"; exit 2;; esac; shift; done
[[ -d "$APP" ]] || { echo "no player at $APP"; exit 2; }
APP="$(cd "$APP" && pwd)"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
if [[ -z "$PLANES" ]]; then
  PLANES="$OUT/planes"; mkdir -p "$PLANES"
  echo "planning (salas_lib model)..."
  python3 -I "$ROOT/tools/qa/expedicion_plan.py" "$PLANES" > "$PLANES/plan.txt" 2>&1 || { cat "$PLANES/plan.txt"; exit 2; }
fi
PLANES="$(cd "$PLANES" && pwd)"
[[ -s "$PLANES/tramos.txt" ]] || { echo "no tramos in $PLANES"; exit 2; }
grep -E "^Expedición|^Tramos|nunca" "$PLANES/plan.txt" 2>/dev/null

# the tramos to run
SEL=()
while read -r plan room door keys flags rooms; do
  [[ -z "$plan" ]] && continue
  name="$(basename "$plan" .json)"; n="${name#tramo-}"
  if [[ -n "$ONLY" && ! " $ONLY " == *" $n "* ]]; then continue; fi
  if [[ -n "$ROOMS" ]]; then
    hit=0; for r in ${ROOMS//,/ }; do [[ ",$rooms," == *",$r,"* ]] && hit=1; done
    [[ $hit -eq 0 ]] && continue
  fi
  SEL+=("$plan $room $door $keys $flags")
done < "$PLANES/tramos.txt"
[[ ${#SEL[@]} -eq 0 ]] && { echo "ningún tramo que lanzar"; echo "EXPEDICION OK: 0 tramos (nada cambiado)" > "$OUT/resumen.txt"; exit 0; }
echo "=== expedición: ${#SEL[@]} tramos, $PAR a la vez, velocidad x$SPEED"

# one clone of the player per slot (APFS clone: instant, no space), each with its own identity
mkdir -p "$OUT/copias" "$OUT/logs" "$OUT/capturas"
for s in $(seq 1 "$PAR"); do
  C="$OUT/copias/p$s.app"
  if [[ ! -d "$C" || "$APP/Contents/Info.plist" -nt "$C/Contents/Info.plist" || "$APP" -nt "$C" ]]; then
    rm -rf "${C:?}"; cp -cR "$APP" "$C"
  fi
  "$(dirname "$0")/identidad-unica.sh" "$C"
done
for s in $(seq 1 "$PAR"); do pgrep -qf "$OUT/copias/p$s.app/Contents/MacOS" && { echo "a copy is still running (p$s); close it first"; exit 2; }; done

launch() {   # slot, plan, room, door, keys, flags
  local s=$1 plan=$2 room=$3 door=$4 keys=$5 flags=$6 name; name="$(basename "$plan" .json)"
  local args=(-screen-width 960 -screen-height 540 -screen-fullscreen 0 -popupwindow -nucleoMute -nucleoNewGame
    -nucleoRoom "$room" -nucleoDoor "$door" -nucleoPilot mundo -nucleoPlan "$plan" -nucleoInvulnerable -nucleoSinEnemigos
    -nucleoVelocidad "$SPEED" -nucleoPanelSeconds 0.5 -nucleoOut "$OUT/capturas" -logFile "$OUT/logs/$name.log")
  [[ "$keys" != "-" ]] && args+=(-nucleoKeys "$keys")
  [[ "$flags" != "-" ]] && args+=(-nucleoFlags "$flags")
  open -g -j -n "$OUT/copias/p$s.app" --args "${args[@]}"
}

start=$(date +%s); next=0; declare -a BUSY START LIMIT
for s in $(seq 1 "$PAR"); do BUSY[$s]=""; done
while :; do
  for s in $(seq 1 "$PAR"); do
    if [[ -n "${BUSY[$s]}" ]]; then
      if pgrep -qf "$OUT/copias/p$s.app/Contents/MacOS"; then
        (( $(date +%s) - START[$s] > LIMIT[$s] )) && { echo "  ${BUSY[$s]}: límite de tiempo, cerrado"; pkill -f "$OUT/copias/p$s.app/Contents/MacOS"; }
        continue
      fi
      echo "  ${BUSY[$s]} terminado ($(( $(date +%s) - START[$s] )) s)"; BUSY[$s]=""
    fi
    if (( next < ${#SEL[@]} )); then
      read -r plan room door keys flags <<< "${SEL[$next]}"; next=$((next + 1))
      legs=$(python3 -c "import json,sys; print(len(json.load(open(sys.argv[1]))['legs']))" "$plan")
      BUSY[$s]="$(basename "$plan" .json)"; START[$s]=$(date +%s); LIMIT[$s]=$(( 90 + legs * 60 / SPEED ))
      launch "$s" "$plan" "$room" "$door" "$keys" "$flags"
      echo "  ${BUSY[$s]} ($legs tramos de sala, desde $room.$door) en p$s"
      sleep 3
    fi
  done
  busy=0; for s in $(seq 1 "$PAR"); do [[ -n "${BUSY[$s]}" ]] && busy=1; done
  (( busy == 0 && next >= ${#SEL[@]} )) && break
  sleep 2
done
wall=$(( $(date +%s) - start ))

python3 - "$OUT" "$wall" "${SEL[@]}" <<'PY'
import os, re, sys
out, wall, sel = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
rep, bad = [], 0
for s in sel:
    name = os.path.basename(s.split()[0])[:-5]
    log = os.path.join(out, "logs", name + ".log")
    lines = open(log, errors="replace").read().splitlines() if os.path.exists(log) else []
    ok = sum(1 for l in lines if "[Mundo] sala " in l and " OK " in l)
    stuck = [l for l in lines if "[Mundo] sala " in l and "ATASCO" in l]
    nogive = [l for l in lines if "[Expedicion] NO DA" in l]
    exc = [l for l in lines if "Exception" in l]
    end = any(l.startswith("MUNDO FIN") for l in lines)
    good = end and not stuck and not nogive
    bad += not good
    rep.append(f"{'OK   ' if good else 'FALLO'} {name}: {ok} salas bien, {len(stuck)} atascos, {len(nogive)} no dan, "
               f"{len(exc)} excepciones{'' if end else ', SIN LLEGAR AL FINAL'}")
    rep += ["      " + re.sub(r"^.*?\[(Mundo|Expedicion)\] ", "", r) for r in stuck + nogive + exc[:3]]
head = f"EXPEDICION {'OK' if not bad else 'FALLO'}: {len(sel) - bad}/{len(sel)} tramos limpios; tiempo real {wall} s"
open(os.path.join(out, "resumen.txt"), "w").write(head + "\n" + "\n".join(rep) + "\n")
print(head); print("\n".join(rep))
sys.exit(1 if bad else 0)
PY
