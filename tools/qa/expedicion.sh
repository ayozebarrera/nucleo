#!/usr/bin/env bash
# The expedition: one unattended run of the WHOLE world in the order the player wins the powers, hidden and muted, no
# enemies and every boss room already beaten (-nucleoSinEnemigos), the game clock sped up (-nucleoVelocidad). Planned by
# tools/qa/expedicion_plan.py (every room entered, every altar, node, trace and pickup the model reaches, the powers
# taken from their altars as the player would), walked by the NavPilot (-nucleoPilot mundo).
# A room the pilot cannot get through is logged ATASCO and the run goes on from the next room of the plan; an item
# that did not give what it should is logged NO DA (and given, so the run goes on). Bug 2026-12-13: G10 and M1 had
# items out of reach and a buried door, and no check walked them in the game.
#
# Usage: tools/qa/expedicion.sh [--app <Nucleo.app>] [--out <dir>] [--plan <expedicion.json>] [--velocidad N]
# Exit 0 when the run reaches its end with no ATASCO and no NO DA; 1 otherwise. Writes <out>/resumen.txt.
# The script counts; the planner and the game only observe.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; OUT="$ROOT/Builds/expedicion"; PLAN=""; SPEED=2
while [[ $# -gt 0 ]]; do case "$1" in --app) APP="$2"; shift;; --out) OUT="$2"; shift;; --plan) PLAN="$2"; shift;;
  --velocidad) SPEED="$2"; shift;; *) echo "unknown arg $1"; exit 2;; esac; shift; done
[[ -d "$APP" ]] || { echo "no player at $APP"; exit 2; }
APP="$(cd "$APP" && pwd)"; BIN="$APP/Contents/MacOS"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
if [[ -z "$PLAN" ]]; then
  echo "planning (salas_lib model)..."
  python3 -I "$ROOT/tools/qa/expedicion_plan.py" "$OUT" > "$OUT/plan.txt" 2>&1 || { cat "$OUT/plan.txt"; exit 2; }
  PLAN="$OUT/expedicion.json"
fi
PLAN="$(cd "$(dirname "$PLAN")" && pwd)/$(basename "$PLAN")"   # the player runs elsewhere: an absolute path
cat "$OUT/plan.txt" 2>/dev/null | head -40
pgrep -qf "$BIN" && { echo "this player is already running ($BIN); close it first"; exit 2; }
"$(dirname "$0")/identidad-unica.sh" "$APP"
LOG="$OUT/expedicion.log"
legs=$(python3 -c "import json,sys; print(len(json.load(open(sys.argv[1]))['legs']))" "$PLAN")
limit=$(( 120 + legs * 40 / SPEED ))
echo "=== expedición: $legs tramos (límite ${limit}s)"
start=$(date +%s)
open -g -j -n "$APP" --args -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -popupwindow -nucleoMute \
  -nucleoNewGame -nucleoRoom G1 -nucleoDoor P -nucleoPilot mundo -nucleoPlan "$PLAN" -nucleoInvulnerable \
  -nucleoSinEnemigos -nucleoVelocidad "$SPEED" -nucleoPanelSeconds 0.5 -nucleoOut "$OUT" -logFile "$LOG"
for _ in $(seq 1 40); do pgrep -qf "$BIN" && break; sleep 0.25; done
while pgrep -qf "$BIN"; do
  (( $(date +%s) - start > limit )) && { echo "timeout ${limit}s: killing the player"; pkill -f "$BIN" || true; sleep 1; break; }
  sleep 2
done
wall=$(( $(date +%s) - start ))

python3 - "$LOG" "$OUT/resumen.txt" "$wall" <<'PY'
import re, sys
log, out, wall = sys.argv[1], sys.argv[2], int(sys.argv[3])
lines = open(log, errors="replace").read().splitlines()
ok = [l for l in lines if "[Mundo] sala " in l and " OK " in l]
stuck = [l for l in lines if "[Mundo] sala " in l and "ATASCO" in l]
nogive = [l for l in lines if "[Expedicion] NO DA" in l]
story = [l for l in lines if "[Expedicion] historia" in l]
exc = [l for l in lines if "Exception" in l]
end = next((l for l in lines if l.startswith("MUNDO FIN")), None)
rep = [f"EXPEDICION {'OK' if end and not stuck and not nogive else 'FALLO'}: {len(ok)} tramos bien, {len(stuck)} atascos, "
       f"{len(nogive)} objetos que no dan lo suyo, {len(exc)} excepciones; {'fin: ' + end if end else 'SIN LLEGAR AL FINAL'}; "
       f"tiempo real {wall} s"]
for title, rows in (("Atascos (sala, motivo, dónde)", stuck), ("No dan lo suyo", nogive), ("Dado por la historia (no es fallo)", story),
                    ("Excepciones", exc[:10])):
    if rows:
        rep.append(f"\n{title}:")
        rep += ["  " + re.sub(r"^.*?\[(Mundo|Expedicion)\] ", "", r) for r in rows]
open(out, "w").write("\n".join(rep) + "\n")
print("\n".join(rep))
sys.exit(0 if end and not stuck and not nogive else 1)
PY
