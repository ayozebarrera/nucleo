# Demo gratuita (itch.io)

Decisión del desarrollador (2026-12-07, `production/roadmap-pendientes.md` §5): una demo gratis en la misma página de
itch donde después se venderá el juego completo (4,99 $). Se construye desde el mismo proyecto.

## Qué tiene

- **El prólogo** (zona P) y **La Grieta entera** (zona G), hasta vencer al Guardián (G11) y su Mirador (G12).
- **El corte:** al caer de G12 al Bosque se llega a **B1, "Fondo del descenso"**: el bosque abierto con la luz dorada,
  los árboles y las setas. Es la primera vista del Bosque y la más bonita de la zona; se ve unos segundos.
- **Pantalla de cierre:** a los 5 s en B1, o antes si el gólem se acerca a menos de 11 m de una pared lateral (todas
  las puertas laterales de B1 quedan dentro de ese margen), se funde sobre el bosque oscurecido: el logo, "Gracias por
  jugar la demo de Heart of Tellur", "El juego completo, ya en itch.io" (antes "pronto en itch.io", cambiado al publicar el juego completo el 2026-12-08) y dos losas: **Volver al título** y
  **Salir** (kit PixelUi; claves `ui.demo.*` en es/en). Si por cualquier camino se tomara una salida a una sala que la
  demo no trae, sale esta misma pantalla en vez de "Continuará…".
- **Título:** una marca pequeña **DEMO** en ámbar bajo el final del logo. Detrás, el Mirador (G12), porque la sala del
  título del juego completo (N3) no va en la demo.
- **Logros:** solo los que se pueden conseguir en la demo (LIBRE, PURIFICADOR, MORIR_1, JEFE_G11, JEFE_INTACTO,
  MORIR_20, AIRE_100, ROMPER_50, QUIETO, PESADO). El resto ni se dan ni se muestran.
- **Mapa:** solo conoce La Grieta, el prólogo y B1; no hay datos de las demás zonas que revelar.

## Por qué no se sale

Todas las salidas de La Grieta a otras zonas piden una llave que la demo no da (lo comprueba `DemoTests`, con
`design/mapa/grafo-mundo-c.json`): G3 → S1 (`MURO:S1`, se rompe desde la Sima), G7 → B12 (`TAPON:B12`, su fuente está en
B12), G10 → M0 (`AGUA`) y G12 → K1 (`FUERZA`, pared reforzada). Son las mismas puertas cerradas del juego completo: no
hay muros invisibles. En B1, la pantalla de cierre llega antes que cualquier puerta (B1 → B2 a la derecha, B1 → B12 a
la izquierda).

## Qué se envía de otras zonas

- **No va:** ninguna sala de L, R, N, M, S, K, F, H; del Bosque solo B1 (el archivo de zona se recorta en la build,
  copiando la sala tal cual). Los biomas de las otras zonas tampoco, ni su música (solo `prologue_theme`,
  `theme_grieta`, `theme_grieta_viva`, `boss_guardian`, `boss_guardian_2`, `theme_bosque`).
- **Sí va (no merecía la pena quitarlo):** las tablas de textos (`Resources/loc`, con nombres de salas y diálogos de
  todo el juego), los ajustes en `Resources` (luces, mundo vivo, rastros, logros…), los modelos de criaturas y jefes, sus
  ajustes (`capataz.json`, `ahogado.json`…), los efectos de sonido y los datos del final y los créditos. Nada de eso
  se puede alcanzar jugando; quitarlo pediría tocar cómo se cargan.

## Partidas

- La demo usa **su propia carpeta de datos**, al lado de la del juego completo: en Windows
  `%USERPROFILE%\AppData\LocalLow\Capua Studios\Heart of Tellur Demo`, en macOS
  `~/Library/Application Support/com.capuastudios.nucleo.demo` (macOS nombra la carpeta por el identificador de la app).
  Así la demo nunca toca las partidas del juego completo.
- **El mismo formato.** Al arrancar, el juego completo copia **una vez** desde la carpeta de la demo: sus partidas
  (solo si el juego completo aún no tiene ninguna), el perfil de logros y los ajustes (si faltan). Deja la marca
  `demo-importada.txt` y no vuelve a copiar; no borra nada de la demo. La partida sigue donde se guardó (el último altar
  de La Grieta) y lleva la marca `demo:fin` si se vio el cierre. Las ejecuciones de QA no importan nada.

## Cómo se construye

```
tools/build/build-macos.sh --demo     # Builds/macOS-demo/Heart of Tellur Demo.app + HeartOfTellurDemo-macos.zip
tools/build/build-windows.sh --demo   # Builds/Windows-demo/HeartOfTellurDemo/ + HeartOfTellurDemo-windows.zip
```

`--demo` pasa `-nucleoDemo` a `NucleoBuild`, que compila el jugador con el símbolo `NUCLEO_DEMO`
(`BuildPlayerOptions.extraScriptingDefines`, sin tocar los ajustes del proyecto), le pone el nombre "Heart of Tellur
Demo" y el identificador `com.capuastudios.nucleo.demo`, recorta las zonas en `Assets/Nucleo/DemoGen/` (se borra al
terminar) y devuelve el proyecto al juego completo. Sin `--demo` la build es la de siempre (lo prueban `DemoTests`).

Los datos están en `Assets/Nucleo/Data/Resources/demo.json` (sala del corte, segundos, margen, fundido, zonas, música,
logros, sala del título); las reglas en `Assets/Nucleo/Scripts/Gameplay/Demo.cs`; el juego en `ZoneGame.Demo.cs` y
`DemoEndScreen.cs`.

## QA

- Capturas al zoom real en `production/qa/evidence/demo/`: título con DEMO, llegada a B1, el fundido, el cierre (es y
  en), el mapa de la zona y del mundo, y B1 en el juego completo (sin cierre).
- Para ir al corte: `-nucleoRoom B1 -nucleoDoor 9 -nucleoNewGame` (entra cayendo de G12, como al jugar).
- `tools/qa/recorrido.sh --app <demo.app>` recorre La Grieta entera en la demo hasta B1.
