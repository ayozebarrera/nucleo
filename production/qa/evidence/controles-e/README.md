# Controles: E para interactuar (2026-12-02)

Build `--test`, ejecución oculta y muda: `-nucleoNewGame -nucleoRoom G1 -nucleoPilot controles -nucleoShots ...`
(1920x1018, zoom real del juego).

| Captura | Qué muestra |
|---|---|
| `01-pulsa-e-para-hablar.png` | Junto al amigo: placa "Pulsa E para hablar" abajo en el centro y el cristal sobre él |
| `02-dialogo-e-seguir.png` | Caja de diálogo con "E: seguir" |
| `03-tras-cerrar-sin-reinicio.png` | 0,45 s después de cerrar el diálogo con E: no se reabre; el aviso vuelve tras el enfriamiento de 0,4 s |
| `04-toast-guardado-y-vetas.png` | Descansando en el altar: aviso pequeño "Guardado" abajo a la izquierda (antes era un texto gigante en el centro) y "Pulsa E para ver las vetas" |

`log-controles.txt`: talk start 2.88, talk end 8.05 y ningún reinicio hasta el descanso (11.20), aunque el piloto
siguió pulsando E.

No comprobado en captura: el mando (glifo Y), la puerta antigua ("Pulsa E para leer", B1), la pantalla de vetas
cerrada con E y los mensajes de llaves ya en tamaño pequeño.
