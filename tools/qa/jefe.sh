#!/usr/bin/env bash
# Plays one boss straight away in the player build (window, sound on), with the powers that zone is reached with.
# Powers = what the player has on reaching that boss (key order from tools/design/grafo.py), never what the boss gives.
# The player's saves are never read or written (-nucleoNoSave). Usage: tools/qa/jefe.sh G11|B10|M3|F6|L8|R9|N2 [extra args]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="${NUCLEO_APP:-$ROOT/Builds/macOS/Heart of Tellur.app}"
K_G=PURIFICAR; K_B=PURIFICAR,LIANAS,ESQUIVE; K_S=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS
K_M=$K_S,AGUA; K_F=$K_M,LANZAR; K_L=$K_F,CARGA; K_K=$K_L,FUERZA; K_R=$K_K,TREPAR
K_H=$K_R,SELLO,MEMORIA_1,MEMORIA_2,MEMORIA_3,MEMORIA_4
case "${1:-}" in
  G11) K=PURIFICAR,LIANAS,LOSA,INSCRIPCION,LEER;; B10) K=PURIFICAR,LIANAS,LEER,ESQUIVE,INSCRIPCION,LOSA,PISOTON,CORAZON;; M3) K=$K_M;; F6) K=$K_F;; L8) K=$K_L;; R9) K=$K_R;; N2) K=$K_H;;
  *) echo "uso: $0 G11|B10|M3|F6|L8|R9|N2"; exit 1;;
esac
ROOM="$1"; shift
open -n "$APP" --args -nucleoRoom "$ROOM" -nucleoKeys "$K" -nucleoNewGame -nucleoNoSave "$@"
