#!/usr/bin/env bash
# Captures of the UI pass (life HUD, boss bar, inventory, workshop, vetas, map), hidden and muted, at the game's real zoom.
# Usage: production/qa/evidence/ui-inventario/capturar.sh <out_dir> [name-prefix]   (player: NUCLEO_APP or Builds/macOS-test)
# The "antes" folder was captured from the commit before this branch with the lines marked (antes); the flags added by
# this branch (-nucleoInv, -nucleoInvSel, -nucleoShards, -nucleoBossBar, -nucleoBossBarBreak, -nucleoHudHit, -nucleoHudHeal) do nothing there.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../../../.." && pwd)"
OUT="$1"; ONLY="${2:-}"
export NUCLEO_APP="${NUCLEO_APP:-$ROOT/Builds/macOS-test/Nucleo.app}"
S() { local n="$1" t="$2"; shift 2; [[ -n "$ONLY" && "$n" != "$ONLY"* ]] && return 0; "$ROOT/tools/qa/shots.sh" "$OUT" "$t:$n" -nucleoNewGame "$@" >/dev/null 2>&1; [[ -f "$OUT/$n.png" ]] && echo "ok $n" || echo "FALTA $n"; }
V=G1,G2,G3,G4,G5,G6,G7,G8,G9,G11,G12,B1,B2,B3,B5,L1,L2,L3,F1,F2,K1,K2
ALL=PURIFICAR,LIANAS,LEER,INSCRIPCION,LOSA,PISOTON,CORAZON,SETAS,AGUA,LANZAR,CARGA
# --- life HUD over the biomes (antes)
S hud-grieta-llena 4 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoAmber 128
S hud-hornos-media 4 -nucleoRoom F2 -nucleoKeys PURIFICAR -nucleoHealth 3 -nucleoAmber 57 -nucleoCore 0.6
S hud-pueblo-baja 4 -nucleoRoom P2 -nucleoHealth 1 -nucleoAmber 9
S hud-lagos-piedras 4 -nucleoRoom L3 -nucleoKeys PURIFICAR,LIANAS -nucleoHealth 4 -nucleoHeartStones 2 -nucleoAmber 1204 -nucleoCore 1
S hud-bosque-vacio 4 -nucleoRoom B2 -nucleoKeys PURIFICAR,LIANAS -nucleoHealth 2 -nucleoAmber 0 -nucleoCore 0
S hud-cornisa 4 -nucleoRoom K2 -nucleoKeys PURIFICAR,LIANAS -nucleoHealth 5 -nucleoAmber 76 -nucleoCore 0.3
# the hit shake (a heart lost at 3.0 s) and the refill glint (a heart back at 3.0 s)
S hud-golpe-1 3.05 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHealth 4 -nucleoHudHit 3
S hud-golpe-2 3.15 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHealth 4 -nucleoHudHit 3
S hud-golpe-3 3.6 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHealth 4 -nucleoHudHit 3
S hud-cura-1 3.08 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHealth 4 -nucleoHudHeal 3
S hud-cura-2 3.3 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHealth 4 -nucleoHudHeal 3
# --- boss bar: full, mid (a hit draining), phase 2, near death, in two biomes; and the real fights (antes)
for B in F6 L8; do
  S jefe-$B-lleno 4 -nucleoRoom $B -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 100
  S jefe-$B-medio 4 -nucleoRoom $B -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 68,76,1
  S jefe-$B-fase2 4 -nucleoRoom $B -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 41
  S jefe-$B-casi 4 -nucleoRoom $B -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 7
done
S jefe-bosque 9 -nucleoRoom B10 -nucleoKeys PURIFICAR,LIANAS,CARGA -nucleoPilot jefa -nucleoInvulnerable
S jefe-grieta 14 -nucleoRoom G11 -nucleoKeys PURIFICAR,LIANAS -nucleoPilot jefe-ataques -nucleoInvulnerable
# --- inventory: empty / half / full, different tiles chosen (antes: mapa-progreso)
S mapa-progreso 4 -nucleoRoom G3 -nucleoKeys PURIFICAR,LIANAS,LEER,MEMORIA_1,FRAGMENTO,FRAGMENTO,FRAGMENTO -nucleoVisited $V -nucleoMap 2 -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca,latido_breve
S inv-vacio 3 -nucleoRoom G1 -nucleoMap 2
S inv-vacio-esquirlas 3 -nucleoRoom G1 -nucleoMap 2 -nucleoInvSel Shards
S inv-medio-esquirlas 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv half -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca,latido_breve -nucleoInvSel Shards
S inv-medio-veta 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv half -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca,latido_breve -nucleoInvSel latido_breve
S inv-medio-bloqueado 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv half -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca,latido_breve -nucleoInvSel LANZAR
S inv-lleno-poder 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv full -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,enjambre,savia,zancada,eco_hondo,brasa -nucleoEquip talon_de_roca,latido_breve,enjambre,savia,zancada -nucleoInvSel CARGA
S inv-lleno-esquirlas 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv full -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,enjambre,savia,zancada,eco_hondo,brasa -nucleoEquip talon_de_roca,latido_breve,enjambre,savia,zancada -nucleoInvSel Shards
S inv-lleno-nudillos 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv full -nucleoVisited $V -nucleoVetas talon_de_roca,latido_breve,enjambre,savia,zancada,eco_hondo,brasa -nucleoEquip talon_de_roca,latido_breve,enjambre,savia,zancada -nucleoInvSel Knuckles
S inv-en 3 -nucleoRoom G3 -nucleoMap 2 -nucleoInv half -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca,latido_breve -nucleoInvSel PISOTON -nucleoLang en
# --- workshop and vetas (antes)
S tienda 4 -nucleoRoom G1 -nucleoShop 2 -nucleoAmber 340 -nucleoCores 1 -nucleoFlags "dlg:hola" -nucleoKeys PURIFICAR,LIANAS
S tienda-nudillos 4 -nucleoRoom G1 -nucleoShop 2 -nucleoShopSel 5 -nucleoAmber 340 -nucleoCores 1 -nucleoKnuckles 2 -nucleoFlags "dlg:hola;G11:boss" -nucleoKeys PURIFICAR,LIANAS
S tienda-en 4 -nucleoRoom G1 -nucleoShop 2 -nucleoShopSel 1 -nucleoAmber 90 -nucleoFlags "dlg:hola" -nucleoKeys PURIFICAR,LIANAS -nucleoLang en
S vetas 6 -nucleoRoom G1 -nucleoPilot vetas -nucleoVetas talon_de_roca,latido_breve,corteza -nucleoEquip talon_de_roca
# --- map (antes)
S mapa-zona 4 -nucleoRoom G3 -nucleoKeys PURIFICAR,LIANAS -nucleoVisited $V -nucleoMap 0 -nucleoPurified G1,G2
S mapa-mundo 4 -nucleoRoom G3 -nucleoKeys PURIFICAR,LIANAS -nucleoVisited $V -nucleoMap 1 -nucleoPurified G1,G2
S mapa-zona-bosque 4 -nucleoRoom B2 -nucleoKeys PURIFICAR,LIANAS -nucleoVisited $V,B4,B6,B7,B8,B10 -nucleoMap 0 -nucleoPurified B1,B2 -nucleoMarkers "B1:0.5:0.5:0;B3:0.4:0.4:2"
S pausa 3 -nucleoRoom G2 -nucleoPause
# the bar breaking on defeat (at 3.0 s)
S jefe-rotura-1 3.05 -nucleoRoom F6 -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 4 -nucleoBossBarBreak 3
S jefe-rotura-2 3.4 -nucleoRoom F6 -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 4 -nucleoBossBarBreak 3
S jefe-rotura-3 3.8 -nucleoRoom F6 -nucleoKeys $ALL -nucleoInvulnerable -nucleoBossBar 4 -nucleoBossBarBreak 3
# --- the rest of the interface, for the consistency list (LISTA-UI.md)
S ui-titulo 4 -nucleoTitle
S ui-nombre-de-sala 1.6 -nucleoRoom B2 -nucleoKeys PURIFICAR,LIANAS
S ui-aviso 2 -nucleoRoom G1 -nucleoPilot controles
S ui-dialogo 4 -nucleoRoom G1 -nucleoPilot controles
S ui-guardado 10 -nucleoRoom G1 -nucleoPilot controles
S ui-piedra-corazon 3.6 -nucleoRoom G2 -nucleoKeys PURIFICAR -nucleoHeartStones 1 -nucleoHeartStonePickup 3
S ui-prologo 5 -nucleoPilot prologo
S ui-creditos 6 -nucleoRoom G2 -nucleoEnding credits
