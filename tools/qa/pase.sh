#!/usr/bin/env bash
# The pre-delivery pass in one command (production/qa/README.md). In order:
#   1. tools/design/check_rooms.sh   room lint (regenerates the zone JSON from tools/design/salas_*.py)
#   2. tools/qa/run-tests.sh         EditMode tests (batch Unity: close the Editor first)
#   3. tools/build/build-macos.sh --test   -> Builds/macOS-test/Nucleo.app (the "after" player)
#   4. tools/qa/galeria.sh           the full gallery from the after player          -> <out>/despues
#      and, without --antes, the same gallery from the developer's main build        -> <out>/antes
#   5. tools/qa/comparar.sh          before | after contact sheet                    -> <out>/comparacion/index.html
#   6. tools/qa/recorrido.sh         the main route G1 -> B1, hits per room          -> <out>/recorrido/resumen.txt
#   7. tools/qa/recorrido.sh --prologo  the told prologue P1 -> G1, watched to the end     -> <out>/prologo/resumen.txt
#   8. tools/qa/primera-visita.sh  every room with the keys held on arriving: no trap, every item reachable on the
#      first visit or a designed return (design/mapa/vuelta-luego.json)           -> <out>/primera-visita.txt
#   (8 since 2026-12-13: G10's buried canal and out-of-reach islets passed every earlier step. tools/qa/expedicion.sh,
#   the whole world walked in the game, joins as step 9 once its checkpoint version has no false stops)
# Every step runs even if an earlier one fails (except the gallery/route when there is no player); the summary at the
# end lists each step OK/FALLO with its time and the exit code is 1 if any failed. Look at the comparison yourself:
# the scripts never judge images.
#
# Usage: tools/qa/pase.sh [--antes <dir>] [--app-antes <Nucleo.app>] [--out <dir>] [--sin-build] [--sin-tests]
#   --antes      a gallery already captured as "before" (skips capturing it)
#   --app-antes  the player for the "before" gallery (default: the main checkout's Builds/macOS/Heart of Tellur.app)
#   --out        default Builds/pase-<date-time>
#   --sin-build / --sin-tests   skip steps 3 / 2 (to re-run only the captures)
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
MAIN="$(cd "$(git -C "$ROOT" rev-parse --git-common-dir)/.." && pwd)"   # the main checkout (worktrees share it)
ANTES=""; APP_ANTES="$MAIN/Builds/macOS/Heart of Tellur.app"; OUT="$ROOT/Builds/pase-$(date +%Y%m%d-%H%M)"; BUILD=1; TESTS=1
while [[ $# -gt 0 ]]; do case "$1" in
  --antes) ANTES="$2"; shift;; --app-antes) APP_ANTES="$2"; shift;; --out) OUT="$2"; shift;;
  --sin-build) BUILD=0;; --sin-tests) TESTS=0;; *) echo "unknown arg $1"; exit 2;;
esac; shift; done
"$ROOT/tools/qa/espacio.sh" || { echo "pase.sh: not enough disk space, aborting before Unity fills it"; exit 1; }
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"
SUMMARY=(); FAILED=0; T0=$(date +%s)

step() { # name, command...
  local name="$1"; shift; local s; s=$(date +%s)
  echo; echo "=== $name"
  "$@" 2>&1 | tee "$OUT/$(echo "$name" | tr ' /' '__').log"
  local code=${PIPESTATUS[0]}; local d=$(( $(date +%s) - s ))
  if [[ $code -eq 0 ]]; then SUMMARY+=("OK     ${d}s  $name"); else SUMMARY+=("FALLO  ${d}s  $name (código $code)"); FAILED=1; fi
}

step "lint de salas" "$ROOT/tools/design/check_rooms.sh"
step "primera visita" "$ROOT/tools/qa/primera-visita.sh" "$OUT/primera-visita.txt"
[[ $TESTS -eq 1 ]] && step "tests EditMode" "$ROOT/tools/qa/run-tests.sh"
[[ $BUILD -eq 1 ]] && step "build de prueba" "$ROOT/tools/build/build-macos.sh" --test
if [[ -d "$APP" ]]; then
  step "galeria despues" "$ROOT/tools/qa/galeria.sh" --app "$APP" --dest "$OUT/despues"
  if [[ -z "$ANTES" ]]; then
    if [[ -d "$APP_ANTES" ]]; then step "galeria antes" "$ROOT/tools/qa/galeria.sh" --app "$APP_ANTES" --dest "$OUT/antes"; ANTES="$OUT/antes"
    else SUMMARY+=("FALLO  0s  galeria antes (no hay player en $APP_ANTES)"); FAILED=1; fi
  fi
  [[ -n "$ANTES" ]] && step "comparar" "$ROOT/tools/qa/comparar.sh" "$ANTES" "$OUT/despues" "$OUT/comparacion"
  step "recorrido" "$ROOT/tools/qa/recorrido.sh" --app "$APP" --out "$OUT/recorrido"
  step "prologo" "$ROOT/tools/qa/recorrido.sh" --prologo --app "$APP" --out "$OUT/prologo"
  # step "expedicion" (tools/qa/expedicion.sh) joins once its checkpoint version reports no false stops (2026-12-13)
else
  SUMMARY+=("FALLO  0s  galeria/recorrido (no hay player en $APP)"); FAILED=1
fi

{
  echo "PASE $(date '+%Y-%m-%d %H:%M') ($(git -C "$ROOT" rev-parse --short HEAD)), $(( $(date +%s) - T0 )) s en total"
  printf '%s\n' "${SUMMARY[@]}"
  [[ -f "$OUT/recorrido/resumen.txt" ]] && { echo; echo "--- recorrido"; cat "$OUT/recorrido/resumen.txt"; }
  [[ -f "$OUT/prologo/resumen.txt" ]] && { echo; echo "--- prologo"; cat "$OUT/prologo/resumen.txt"; }
  [[ -f "$OUT/primera-visita.txt" ]] && { echo; echo "--- primera visita"; sed -n '/^PROBLEMAS/,$p' "$OUT/primera-visita.txt"; }
  [[ -f "$OUT/expedicion/resumen.txt" ]] && { echo; echo "--- expedicion"; cat "$OUT/expedicion/resumen.txt"; }
  [[ -f "$OUT/comparacion/index.html" ]] && { echo; echo "Mira la comparación: $OUT/comparacion/index.html"; }
} | tee "$OUT/pase.txt"
exit $FAILED
