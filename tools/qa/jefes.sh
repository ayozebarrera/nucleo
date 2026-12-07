#!/usr/bin/env bash
# Boss fights played by the QA fight pilot (-nucleoPilot combate; Assets/Nucleo/Scripts/Gameplay/BossPilot.cs).
# One hidden, muted launch per fight; prints the "[Combate] ..." line of each (result, time, hits taken, punches).
# Usage: tools/qa/jefes.sh [--out <dir>] [--reactions "0.2 0.3 0.45"] [--cauto] [--kill <s>] [room ...]
#   rooms default to the five new bosses: L8 F6 R9 M3 N2. The hero starts with 5 hearts and no vetas.
# The pilot reads the fight from what the bosses report, not from the screen: its numbers are a floor for "can this be
# dodged and punished", never a measure of feel. Emits observations only; it never judges them (production/qa/jefes.md).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="${NUCLEO_APP:-$ROOT/Builds/macOS-test/Nucleo.app}"
OUT="$ROOT/Builds/jefes"; REACTIONS="0.2 0.3 0.45"; EXTRA=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --out) OUT="$2"; shift 2 ;;
    --reactions) REACTIONS="$2"; shift 2 ;;
    --cauto) EXTRA+=(-nucleoPilotCauto); shift ;;
    # --kill <s>: the boss falls s s after waking and the hero cannot be hurt: checks only the reward (recompensa=...),
    # for bosses the pilot does not fight (G11, B10: they do not declare their attacks)
    --kill) EXTRA+=(-nucleoBossKillAt "$2" -nucleoInvulnerable); shift 2 ;;
    *) break ;;
  esac
done
ROOMS=("$@"); [[ ${#ROOMS[@]} -gt 0 ]] || ROOMS=(L8 F6 R9 M3 N2)
[[ -d "$APP" ]] || { echo "no player at $APP (tools/build/build-macos.sh --test)"; exit 1; }
APP="$(cd "$APP" && pwd)"; PAT="$APP/Contents/MacOS"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
pgrep -f "$PAT" >/dev/null && { echo "a test player is already running"; exit 1; }
"$(dirname "$0")/identidad-unica.sh" "$APP"
# After a win the pilot stands on the woken altar and the line ends in recompensa=OK | falta:<keys> | sin-altar:<keys> | -
# (roadmap 0k); with -nucleoOut it also keeps a capture recompensa-<room>.png of the NEW POWER panel. The keys never
# include what the room gives (F6 gives CARGA), so the reward is really handed over.
: > "$OUT/combates.txt"
for room in "${ROOMS[@]}"; do
  for r in $REACTIONS; do
    LOG="$OUT/$room-$r.log"; rm -f "$LOG"
    KEYS="PURIFICAR,LIANAS,LEER,SETAS,AGUA"; [[ "$room" == F6 ]] || KEYS="$KEYS,CARGA"
    # roadmap 0ab: the ESQUIVE is G11's reward, so every boss after it has it (G11 itself must hand it over)
    if [[ "$room" == G11 ]]; then KEYS="PURIFICAR,LIANAS,LEER"; else KEYS="$KEYS,ESQUIVE"; fi
    # L8 (roadmap 0w): the fight is played from the islets, so the pilot starts on the crown (it never leaves its ledge)
    AT=(); [[ "$room" == L8 ]] && AT=(-nucleoAt 28.5,17)
    # G11 (roadmap 0ab): the pilot never climbs the entry vines, so it starts on the arena floor, left of the guardian
    [[ "$room" == G11 ]] && AT=(-nucleoAt 25,3)
    open -g -j -n "$APP" --args -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -popupwindow -nucleoMute \
      -nucleoNewGame -nucleoRoom "$room" -nucleoKeys "$KEYS" -nucleoPilot combate -nucleoPilotReaction "$r" \
      -nucleoNoSave -nucleoOut "$OUT" ${AT[@]+"${AT[@]}"} ${EXTRA[@]+"${EXTRA[@]}"} -logFile "$LOG"
    sleep 2
    for _ in $(seq 1 330); do pgrep -f "$PAT" >/dev/null || break; sleep 1; done
    pgrep -f "$PAT" >/dev/null && { pkill -f "$PAT"; sleep 1; echo "[Combate] sala=$room resultado=colgado reaccion=$r" >> "$OUT/combates.txt"; continue; }
    grep -a "^\[Combate\]" "$LOG" >> "$OUT/combates.txt" || echo "[Combate] sala=$room resultado=sin-linea reaccion=$r" >> "$OUT/combates.txt"
  done
done
cat "$OUT/combates.txt"
