#!/usr/bin/env bash
# First-visit gate (tools/qa/primera_visita.py): every room the world walk enters, with the keys the player holds at
# that point, must let them reach a door (no trap), and every altar, rest altar, pickup and trace must be reachable
# on the first visit, or listed in design/mapa/vuelta-luego.json as a designed return (with its reason).
# Usage: tools/qa/primera-visita.sh [out.txt]    exit 0 clean, 1 if PROBLEMAS
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${1:-/dev/stdout}"
python3 -I "$ROOT/tools/qa/primera_visita.py" > "$OUT.tmp" 2>&1; code=$?
cat "$OUT.tmp" > "$OUT"; rm -f "${OUT:?}.tmp"
[[ $code -ne 0 ]] && exit 2
grep -q "^PROBLEMAS:" "$OUT" && exit 1
exit 0
