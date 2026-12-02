#!/usr/bin/env bash
# Plays the main route G1 -> B1 (all of La Grieta: G1 crust, G2, G3, G4, G6 root, G7, G11 guardian, G12) with the
# autopilot "recorrido", hidden and muted, invulnerable (every hit is logged, not taken), and prints a summary:
# rooms in order, seconds per room, hits per room. Exit 0 = "RECORRIDO OK"; exit 1 = "RECORRIDO FALLO: <motivo>"
# (stuck, dead, no way forward, or the player ended/timed out without a verdict).
#
# Usage: tools/qa/recorrido.sh [--app <Nucleo.app>] [--out <dir>] [--timeout <s>] [--prologo]
#   --prologo  the told prologue instead (PrologueStory, ~2 min): P1 -> P2 -> P3 -> G1, watched from start to finish
#              with -nucleoPilot prologo ("PROLOGO OK" when it arrives in G1)
#   --app      default Builds/macOS-test/Nucleo.app of this worktree
#   --out      where player.log and resumen.txt go (default Builds/recorrido)
#   --timeout  hard limit for the whole run (default 720 s: the friend loop of GD1/GD2 doubles the route)
# Emits observations only (the verdict is the game's own watchdog line).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$ROOT/Builds/macOS-test/Nucleo.app"; OUT="$ROOT/Builds/recorrido"; LIMIT=720; ROOM=G1; PILOT=recorrido; LABEL=RECORRIDO
while [[ $# -gt 0 ]]; do case "$1" in --app) APP="$2"; shift;; --out) OUT="$2"; shift;; --timeout) LIMIT="$2"; shift;; --prologo) ROOM=P1; PILOT=prologo; LABEL=PROLOGO;; *) echo "unknown arg $1"; exit 2;; esac; shift; done
[[ -d "$APP" ]] || { echo "no player at $APP"; exit 2; }
APP="$(cd "$APP" && pwd)"; BIN="$APP/Contents/MacOS"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"; LOG="$OUT/player.log"; SUM="$OUT/resumen.txt"
# Only this app counts (other worktrees may run their own copy at the same time).
pgrep -qf "$BIN" && { echo "this player is already running ($BIN); close it first"; exit 2; }
rm -f "${LOG:?}"
start=$(date +%s)
"$(dirname "$0")/identidad-unica.sh" "$APP"
open -g -j -n "$APP" --args -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow \
  -nucleoMute -nucleoNewGame -nucleoRoom "$ROOM" -nucleoPilot "$PILOT" -nucleoInvulnerable -logFile "$LOG"
for _ in $(seq 1 40); do pgrep -qf "$BIN" && break; sleep 0.25; done
while pgrep -qf "$BIN"; do
  (( $(date +%s) - start > LIMIT )) && { echo "timeout ${LIMIT}s: killing the player"; pkill -f "$BIN" || true; sleep 1; break; }
  sleep 1
done
wall=$(( $(date +%s) - start ))

python3 - "$LOG" "$SUM" "$wall" "$LABEL" <<'PY'
import re, sys
log, summ, wall, label = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
try:
    lines = open(log, errors="replace").read().splitlines()
except FileNotFoundError:
    lines = []
rooms = []            # (room, t_enter)
hits = {}             # room -> list of "x=.. y=.. de x=.."
verdict = None; end_t = None
for l in lines:
    m = re.search(r"\[Recorrido\] sala (\S+) t=([\d.\-]+)", l)
    if m: rooms.append((m.group(1), float(m.group(2))))
    m = re.search(r"\[Zone\] hit \(invulnerable\) room=(\S+) from x=([\d.\-]+) at x=([\d.\-]+) y=([\d.\-]+)", l)
    if m: hits.setdefault(m.group(1), []).append(f"x={m.group(3)} y={m.group(4)} (golpe desde x={m.group(2)})")
    m = re.search(r"\[Zone\] t=([\d.\-]+) ", l)
    if m: end_t = float(m.group(1))
    if l.startswith(label + " OK") or l.startswith(label + " FALLO"): verdict = l.strip()
    m = re.search(label + r" \S+: .*t=([\d.]+)", l)
    if m and verdict == l.strip(): end_t = float(m.group(1))
if verdict is None:
    verdict = label + " FALLO: el juego terminó sin veredicto (timeout o cierre)" + (f"; última sala {rooms[-1][0]}" if rooms else "; ni siquiera entró en una sala")
out = [verdict, f"Tiempo real: {wall} s", "", "Sala   entra(s)  dura(s)  golpes"]
for i, (r, t) in enumerate(rooms):
    nxt = rooms[i + 1][1] if i + 1 < len(rooms) else (end_t if end_t is not None else t)
    n = sum(1 for _ in hits.get(r, [])) if r not in [x[0] for x in rooms[:i]] else 0
    out.append(f"{r:<6} {t:>8.1f} {nxt - t:>8.1f}  {n}")
total = sum(len(v) for v in hits.values())
out += ["", f"Golpes recibidos en total: {total}"]
for r, v in hits.items():
    out.append(f"  {r}: {len(v)}")
    out += [f"    - {h}" for h in v]
open(summ, "w").write("\n".join(out) + "\n")
print("\n".join(out))
sys.exit(0 if verdict.startswith(label + " OK") else 1)
PY
