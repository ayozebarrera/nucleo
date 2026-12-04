# Controles estilo Hollow Knight (rama controles-hk, 2026-12-04)

Build `--test`, ejecución oculta y muda (`tools/qa/shots.sh`), 1920x1080, zoom real del juego.

| Captura | Qué muestra | Argumentos |
|---|---|---|
| `opciones-controles.png` | Opciones con la losa nueva de Controles (losetas Clásico / WASD), "Controles · Clásico (Hollow Knight)" | `-nucleoTitle -nucleoOptions 5` |
| `controles-teclado.png` | Opciones › Controles, pestaña Teclado: una losa por acción con icono y tecla (Z, X, A, C, S, E, Tab, I, flechas), Restablecer y Volver | `-nucleoTitle -nucleoControlsScreen` |
| `controles-mando.png` | Pestaña Mando: A, X, B, RT, LT, Y, LB, View | `-nucleoControlsScreen pad` |
| `pulsa-arriba.png` | Junto al amigo: "Pulsa ↑ para hablar" (esquema clásico) | `-nucleoNewGame -nucleoRoom G1 -nucleoPilot controles` |
| `panel-poder-clasico.png` | Panel de poder nuevo: "A mantén y suelta", "Pulsa Z para continuar" | `-nucleoNewGame -nucleoRoom G1 -nucleoPilot recorrido` |
| `panel-poder-alternativo.png` | El mismo con `-nucleoControls wasd`: "K mantén y suelta", "Pulsa J para continuar" | ídem + `-nucleoControls wasd` |
| `pausa-ayuda.png` | Ayuda de la pausa con las teclas del esquema clásico | `-nucleoNewGame -nucleoRoom G1 -nucleoPause` |

Pilotos: `tools/qa/recorrido.sh` RECORRIDO OK (B1 a los 218,6 s) y `--prologo` PROLOGO OK (G1 a los 122,5 s).

No comprobado: un mando real (la pestaña y los nombres A/B/X/Y se ven, pero no se ha pulsado un mando), la captura de
una tecla nueva y el aviso de choque con teclado real (cubiertos por los tests de `ControlMapTests`), y el mapa con
mantener/tocar Tab.
