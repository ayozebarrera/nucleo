# QA de Nucleo: cómo se prueba antes de entregar

Igual que en The Pilgrim's Penance: cada pase se mira en una galería capturada del juego real (oculto, sin sonido, al
zoom del juego), comparada **antes | después**, y además el juego se juega solo de principio a fin de La Grieta.

## El pase completo (una orden)

```
tools/qa/pase.sh                       # antes = la build principal (nucleo/Builds/macOS/Heart of Tellur.app)
tools/qa/pase.sh --antes <carpeta>     # antes = una galería ya capturada
```

Hace, en orden (si un paso falla sigue con los demás y al final dice cuáles fallaron; código de salida 1):

| Paso | Script | Qué comprueba | Salida |
|---|---|---|---|
| 1 | `tools/design/check_rooms.sh` | lint de salas (lianas al aire, daño forzado, bloqueos sin anclar...) | `lint_de_salas.log` |
| 2 | `tools/qa/run-tests.sh` | tests EditMode (cierra el Editor antes) | `tests_EditMode.log` |
| 3 | `tools/build/build-macos.sh --test` | build de prueba `Builds/macOS-test/Nucleo.app` | `build_de_prueba.log` |
| 4 | `tools/qa/galeria.sh` | galería completa de la build de prueba (después) y de la principal (antes) | `despues/`, `antes/` |
| 5 | `tools/qa/comparar.sh` | hoja de contactos antes \| después | `comparacion/index.html` |
| 6 | `tools/qa/recorrido.sh` | la ruta principal G1 → B1 jugada sola | `recorrido/resumen.txt` |

Todo va a `Builds/pase-<fecha>/` (o `--out`); `pase.txt` es el resumen. Tarda unos 6-7 minutos (tests y build
unos 3, cada galería ~1, recorrido ~2,5). **Después hay que abrir `comparacion/index.html` y mirarla**: los scripts no
juzgan imágenes; las cifras de diferencia solo ayudan a encontrar qué cambió.

## Galería: `tools/qa/galeria.sh`

```
tools/qa/galeria.sh --dest <carpeta> [--app <Nucleo.app>] [--manifest <archivo>] [--jobs 3] [--only <texto>]
```

- Manifiesto por defecto `tools/qa/galeria-todas.txt`: **todas las salas de las dos zonas** en su estado de llegada
  por la ruta principal (las llaves que se tienen al entrar la primera vez) y momentos clave: panel de PURIFICAR,
  purificar la costra de G1 (3 tiempos), pantalla de vetas, panel de LIANAS, el guardián de G11 en combate, la
  guardiana de B10 en combate, mapa, menú de pausa y título.
- Formato de línea: `nombre|sala|llaves|tiempos|extra` (detalles en la cabecera del manifiesto). Sin tiempos, las
  salas con las mismas llaves se encadenan en un solo lanzamiento (`-nucleoTour`: carga la sala, 3 s de cámara
  asentada, captura, siguiente). Con tiempos, un lanzamiento con `-nucleoShots` y el piloto que se indique.
- Paralelo y seguro con otros worktrees: cada lanzamiento se reconoce por la ruta completa de la app más su propio
  log; nunca se busca el proceso por nombre.
- Para un pase concreto se puede escribir otro manifiesto (`tools/qa/<pase>-manifiesto.txt`) con solo lo que cambia.

## Comparación: `tools/qa/comparar.sh`

```
tools/qa/comparar.sh <antes> <despues> <salida>
```

Escribe `<salida>/index.html` con una fila por nombre: ANTES a la izquierda, DESPUÉS a la derecha (clic = tamaño
real), y copia los PNG para que la carpeta se pueda mover. Cada fila lleva la diferencia media de color y el % de
píxeles cambiados en una miniatura 160x90 (`diferencias.txt`). Lo animado (luciérnagas, hojas) siempre cambia un poco.

## Recorrido automático: `tools/qa/recorrido.sh`

```
tools/qa/recorrido.sh [--app <Nucleo.app>] [--out <carpeta>] [--timeout 420]
```

Lanza el juego con `-nucleoPilot recorrido -nucleoInvulnerable`: un piloto por sala (`ZoneGame.RouteSegments`,
`RoutePilot`) juega G1 (altar y costra) → G2 → G3 → G4 → G6 (raíz madre) → G7 → G11 (guardián, bajada a G7 y vuelta)
→ G12 → B1. Los golpes no se reciben pero se registran (`[Zone] hit (invulnerable) room=...`), así que el daño forzado
en la ruta principal salta a la vista en el resumen por sala.

El propio juego vigila el recorrido y escribe `RECORRIDO OK` al llegar a B1 o `RECORRIDO FALLO: <motivo>` si:
el gólem no se mueve en 20 s, pasa más de 150 s en una sala, muere, o se acaban los pasos fuera de B1 (sin salida).
El script sale con 1 si no hay `RECORRIDO OK`.

Si un cambio de sala rompe el recorrido, se arregla el tramo de esa sala en `RouteSegments` (posiciones en
coordenadas locales de la sala).

## Combates de jefe: `tools/qa/jefes.sh`

```
tools/qa/jefes.sh [--out <dir>] [--reactions "0.2 0.3 0.45"] [--cauto] [sala ...]
```

Lanza el jugador oculto y mudo una vez por combate (`-nucleoPilot combate`) y deja en `<out>/combates.txt` una línea
`[Combate]` por pelea: resultado (`victoria`, `derrota`, `tiempo`, `no-despierta`), duración, corazones, golpes
recibidos, puñetazos y saltos. Por defecto los cinco jefes nuevos (L8, F6, R9, M3, N2), 5 corazones, sin vetas.

El piloto (`Assets/Nucleo/Scripts/Gameplay/BossPilot.cs`, tests en `BossPilotTests`) **no es un jugador**: no mira la
pantalla, lee lo que cada jefe declara (`BossHazards`: dónde va a doler, cuándo, y dónde se le pega). Se aparta
andando, salta ondas y barridos y pega; `--cauto` pega solo en las ventanas de castigo; `-nucleoPilotReaction` es su
tiempo de reacción. Sus números son un suelo ("¿se puede esquivar y castigar?"), no dicen cómo se siente la pelea. No
entra en `pase.sh`. Resultados y lectura: `production/qa/jefes.md`.

Para capturas, `-nucleoPilotTerco` hace que el piloto pegue siempre que llega, aunque el jefe esté en guardia (para ver
los golpes rebotar en un cambio de fase). No sirve para medir peleas.

## Ejemplo

`production/qa/evidence/pase-ejemplo/`: la primera ejecución completa (hoja de contactos, resumen del recorrido y
`pase.txt`).
