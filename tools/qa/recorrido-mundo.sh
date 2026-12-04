#!/usr/bin/env bash
# Walks the new zones IN THE GAME (Lagos, Aguas muertas, Hornos, Sima, Cornisa, Ruinas, Pozo, Núcleo), hidden and
# muted, invulnerable (hits are logged, not taken). tools/qa/recorrido_mundo_plan.py splits the world into tramos (one
# per zone and key sphere of tools/design/mundo_recorrido.py): each starts in the room outside the zone, enters
# through its real door with the powers of that sphere (-nucleoKeys / -nucleoFlags; bosses on the way set beaten, they
# are tools/qa/jefes.sh's) and crosses room by room with the NavPilot (-nucleoPilot mundo). A room the pilot cannot
# leave is logged ATASCO and the tramo goes on from the next room. One capture per zone at the real zoom.
# Prints one line per room (and writes <out>/resumen.tsv): tramo, room, OK/ATASCO, seconds, hits, exceptions, detail.
# Observations only: the pilot's stops still have to be told apart (pilot or room) by a person.
#
# Usage: tools/qa/recorrido-mundo.sh [--app <Nucleo.app>] [--out <dir>] [--planes <dir>] [zone ...]
#   --planes  plans already made (skips the planner, ~4 min); default <out>/planes, made if missing
#   zone      lagos aguas hornos sima cornisa ruinas pozo nucleo (default: all)
#   NUCLEO_TRAZA=1 in the environment: the pilot's line every 0.2 s in the logs ("[Mundo] traza")
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; OUT="$ROOT/Builds/recorrido-mundo"; PLANES=""; ZONES=()
while [[ $# -gt 0 ]]; do case "$1" in --app) APP="$2"; shift;; --out) OUT="$2"; shift;; --planes) PLANES="$2"; shift;; -*) echo "unknown arg $1"; exit 2;; *) ZONES+=("$1");; esac; shift; done
[[ -d "$APP" ]] || { echo "no player at $APP"; exit 2; }
APP="$(cd "$APP" && pwd)"; BIN="$APP/Contents/MacOS"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
[[ -n "$PLANES" ]] || PLANES="$OUT/planes"
if [[ ! -s "$PLANES/planes.txt" ]]; then
  mkdir -p "$PLANES"
  echo "planning (salas_lib model)..."
  python3 "$ROOT/tools/qa/recorrido_mundo_plan.py" "$PLANES" ${ZONES[@]+"${ZONES[@]}"} > "$PLANES/planes.txt" 2> "$PLANES/planes.log"
  cat "$PLANES/planes.log"
fi
pgrep -qf "$BIN" && { echo "this player is already running ($BIN); close it first"; exit 2; }
"$(dirname "$0")/identidad-unica.sh" "$APP"
mkdir -p "$OUT/logs" "$OUT/capturas"
while read -r plan room door keys flags purified; do
  [[ -z "$plan" || "$plan" == \#* ]] && continue
  [[ "$plan" == /* ]] || plan="$ROOT/$plan"
  name="$(basename "$plan" .json)"; zone="${name%-*}"
  if [[ ${#ZONES[@]} -gt 0 ]] && [[ ! " ${ZONES[*]} " == *" $zone "* ]]; then continue; fi
  log="$OUT/logs/$name.log"; rm -f "${log:?}"
  legs=$(python3 -c "import json,sys; print(len(json.load(open(sys.argv[1]))['legs']))" "$plan")
  limit=$(( 40 + legs * 100 ))
  echo "=== $name: $legs salas desde $room.$door (límite ${limit}s)"
  args=(-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -nucleoMute -nucleoNewGame
        -nucleoRoom "$room" -nucleoDoor "$door" -nucleoPilot mundo -nucleoPlan "$plan" -nucleoInvulnerable
        -nucleoKeys "$keys" -nucleoOut "$OUT/capturas" -logFile "$log")
  [[ "$flags" != "-" ]] && args+=(-nucleoFlags "$flags")
  [[ -n "${purified:-}" && "$purified" != "-" ]] && args+=(-nucleoPurified "$purified")
  [[ -n "${NUCLEO_TRAZA:-}" ]] && args+=(-nucleoPilotTrace)
  start=$(date +%s)
  open -g -j -n "$APP" --args "${args[@]}"
  for _ in $(seq 1 40); do pgrep -qf "$BIN" && break; sleep 0.25; done
  while pgrep -qf "$BIN"; do
    (( $(date +%s) - start > limit )) && { echo "timeout ${limit}s: killing the player"; pkill -f "$BIN" || true; sleep 1; break; }
    sleep 1
  done
done < "$PLANES/planes.txt"

python3 - "$OUT" "$PLANES/planes.txt" <<'PY'
import json, os, re, sys
out, planes = sys.argv[1], sys.argv[2]
rows = []
for line in open(planes):
    if not line.strip() or line.startswith("#"):
        continue
    plan = line.split()[0]; name = os.path.basename(plan)[:-5]
    log = os.path.join(out, "logs", name + ".log")
    if not os.path.exists(log):
        continue
    lines = open(log, errors="replace").read().splitlines()
    cur, exc, fin = None, {}, False
    for l in lines:
        m = re.search(r"\[Mundo\] entra (\S+)", l)
        if m: cur = m.group(1)
        if ("Exception" in l and not l.startswith(" ")) and cur:
            exc[cur] = exc.get(cur, 0) + 1
        m = re.search(r"\[Mundo\] sala (\S+) (OK|ATASCO)(.*?) t=([\d.]+).*golpes=(\d+)(.*)", l)
        if m:
            r, st, why, t, g, rest = m.groups()
            det = (why.strip() + " " + rest.strip()).strip()
            rows.append((name, r, st, t, g, str(exc.get(r, 0)), det))
        if l.startswith("MUNDO FIN"): fin = True
    if not fin:
        rows.append((name, cur or "-", "SIN FIN", "-", "-", "-", "el jugador terminó sin MUNDO FIN (timeout o cierre)"))
with open(os.path.join(out, "resumen.tsv"), "w") as f:
    f.write("tramo\tsala\testado\tsegundos\tgolpes\texcepciones\tdetalle\n")
    for r in rows: f.write("\t".join(r) + "\n")
for r in rows: print("  ".join(r))
bad = sum(1 for r in rows if r[2] != "OK")
print(f"\nSalas OK: {len(rows) - bad} / {len(rows)}; atascos: {bad}")
PY
