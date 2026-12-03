#!/usr/bin/env bash
# Room lint gate: runs the lint self-test, then both zone scripts (which regenerate Assets/Nucleo/Data/Zones/*.json and
# design/mapa/*-validacion.txt), and fails if any zone prints a "PROBLEMAS:" block.
#
# What the lint looks for (tools/design/salas_lib.py, "lint"):
#   liana-al-aire          a vine column whose top has air above (ends mid-room; its top plays as a perch)
#   bloqueo-sin-anclar     a c/D/F/k/w/M group touching neither floor+ceiling nor both walls (a floating square)
#   daño-forzado           with a plan's key set, a door/special reachable only by touching thorns X
#   repisa-en-liana        a thin rock ledge with vines above and below (a platform in the middle of the vines)
#   corriente-sin-columna  a strong current ^ < > with no calm water column (~ or {) beside it (lagos LD4)
#   descanso-con-peligro   a room with a rest altar S that also has enemies (e o b q g j y u z x d), thorns X or a boss B
#                          (decision 2026-12-03: rest altars live in their own rooms, like Hollow Knight benches)
#   solape en el mapa     two rooms overlap once laid out from their doors (tools/design/mapa_layout.py; printed, never fails)
#   mapa del mundo        rooms on the same world cell or doors that do not meet at their mapxy (tools/design/mapa_mundo.py; printed)
#   corrupción-sin-propósito  crust whose purifying opens nothing / thorns no path passes (printed, never fails)
# A room keeps a finding on purpose with save(..., accept={"check": "reason"}): printed as "aceptado", not counted.
#
# Usage: tools/design/check_rooms.sh        (exit 0 clean, 1 if PROBLEMAS)
# The helpers emit observations; this script is the gate that turns them into a failing exit code.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT" || exit 2
fail=0
python3 -I tools/design/test_salas_lib.py || fail=1
for zone in grieta bosque pueblo lagos aguas hornos sima cornisa ruinas pozo nucleo; do
  out="design/mapa/${zone}-validacion.txt"
  python3 -I "tools/design/salas_${zone}.py" > "$out"
  status=$?
  if [[ $status -ne 0 ]] || grep -q "^PROBLEMAS:" "$out"; then
    echo "== ${zone}: PROBLEMAS (detalle en $out)"
    sed -n '/^PROBLEMAS:/,$p' "$out"
    fail=1
  else
    echo "== ${zone}: sin problemas"
  fi
  grep -E "^  (aceptado|observación)" "$out" || true
done
# Map layout from the real door geometry (MapLayout / mapa_layout.py): overlapping rooms and doors a loop puts elsewhere
# are printed as observations to fix in salas_*.py; they do not fail the gate yet (the current rooms have several).
echo "== mapa (geometría real)"
python3 -I tools/design/mapa_layout.py Assets/Nucleo/Data/Zones/*.json | sed 's/^  /  observación /'
# The world page (WorldMap / mapa_mundo.py): every room at its mapxy; overlaps and doors that do not meet, observations.
echo "== mapa del mundo (mapxy)"
python3 -I tools/design/mapa_mundo.py | sed 's/^  /  observación /'
exit $fail
