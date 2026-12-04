# Pantalla de título (2026-12-04, rama `titulo-piedra`)

## Decisión

Encargo del desarrollador: una pasada visual al título con letras de piedra en 3D, sin tipografía. Tras dos versiones
descartadas (el gólem de frente en primerísimo plano; las letras en una ladera de césped con cielo y el gólem pequeño),
el desarrollador dio una dirección concreta, que es la versión vigente:

- **Fondo: una sala del juego, difuminada.** Se probaron cuatro (capturas `fondo-prueba-*`): La Grieta G1 (entrada) y
  G4 (galería de cristales), Bosque Hundido B2 (claro de setas) y B6 (corazón del bosque). Se queda **B6**: la más verde
  y llamativa, con el haz de luz del bosque detrás del nombre. G4 era la alternativa (más oscura y tranquila, se leía
  igual de bien); G1 tenía objetos del campamento abajo a la derecha que distraían y B2 era demasiado claro para el menú.
  La sala se ve como la encuentra el jugador, sin gólem ni enemigos, con su bioma y su luz de zona, a la deriva lenta
  de lado, **difuminada** y un poco **oscurecida** (`backBrightness` 0,72) para que destaquen las letras y el menú.
- **Sin gólem** por ahora.
- **Letras de piedra con musgo en tres líneas centradas:** HEART / OF (pequeño, pegado) / TELLUR, un bloque compacto
  con aire a los lados y arriba.
- **Menú principal** con el kit `PixelUi`: cuatro losas con icono y nombre, como las de Opciones (icono, línea tallada,
  nombre): Empezar partida (`menu_start`), Opciones (`opt_gear`), Logros (`menu_logros`), Salir (`menu_quit`).
  - Empezar partida abre las tres ranuras de siempre (con los iconos de final visto); Esc vuelve al menú.
  - Opciones abre la pantalla existente (`OptionsScreen`).
  - Logros abre la pantalla nueva (abajo).
  - Salir cierra el juego (`Application.Quit`).
  - Con Opciones o Logros abiertos, el título solo dibuja el nombre y el subtítulo (sin menú ni ayuda detrás).
- **Logros** (`AchievementsScreen`): el panel de la pausa con una losa por logro: el icono en su loseta (silueta tallada
  oscura si no se tiene), nombre, cómo se consigue y "Conseguido" (`Teal`) o "Sin conseguir" (`Dim`); abajo "n de N".
  Un logro cuenta como conseguido si lo tiene cualquiera de las tres ranuras.

### Logros que existen

El diseño solo define dos (no había sistema de logros en el código; se buscaron "logro", "achievement" y LIBRE):

| Id | Dónde se define | Se consigue con | Icono |
|---|---|---|---|
| LIBRE | `design/narrativa/prologo-escena.md` (romper la última cadena) | bandera `P1:libre` | `ach_libre` (nuevo: cadena rota) |
| PURIFICADOR | `design/concepto.md` (el amigo enseña a purificar) | llave `PURIFICAR` | `PURIFICAR` (el del poder) |

Están en `Assets/Nucleo/Data/Resources/logros.json`; los textos, en `loc/es.json` y `loc/en.json` (`ach.<id>.name`,
`ach.<id>.desc`). Un logro nuevo se añade ahí, sin tocar código, si se gana con una bandera o una llave. El aviso de
logro en partida ("aviso discreto del logro LIBRE" del prólogo) **no está hecho**: solo la lista del título.

## Método

- **Modelo:** `tools/art/titulo_piedra.py`, Blender sin ventana:
  `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 -P tools/art/titulo_piedra.py`.
  Escribe `Assets/Art/Models/Titulo/Resources/titulo-letras.obj.txt` (formato `.obj.txt` del juego, lo lee `ObjLoader`).
  - Cada letra son unos pocos trazos (polígonos convexos en una celda de altura 1) escritos en el script, **sin
    fuente**; extrusión con chaflán frontal irregular, fusión con remesh de vóxel, ruido de superficie, desconchones
    planos en las aristas convexas y diezmado a facetas. Musgo (material `moss`) en caras hacia arriba, colgando un
    poco por el frente y con cojines de musgo.
  - Tres líneas centradas cada una; "OF" a escala 0,56; 0,13 de interlineado. El bloque (4,47 x 2,82) queda centrado
    en el origen. Determinista con `--seed` (7 por defecto); `--preview <dir>` deja un render de Workbench.
- **Juego:** `TitleProps` (`Assets/Nucleo/Scripts/World/TitleProps.cs`) carga las letras y las sujeta a la rejilla
  640x360 (siguen a la cámara ya ajustada al texel, sin temblor). Van con `Nucleo/Toon` (rampas de la paleta) bajo su
  **propia luz clave** (`_OwnKey`), sin la luz ni la niebla de la zona.
- **Sala de fondo:** `ZoneGame.LoadTitleSet` construye la sala de `titulo.json` (`room`, encuadre `frame` o su centro)
  con el bioma de su zona, quita enemigos y deja al gólem oculto en el suelo bajo el encuadre.
- **Composite** (`NucleoComposite.shader`, global `_NucleoTitle`): lo más cercano que `heroDepth` son las letras (sin luz
  de zona ni viñeta); lo más lejano que `blurFrom` se difumina en un disco de `blurRadius` píxeles, se oscurece por
  `backBrightness` y luego se ajusta a la paleta (sigue siendo pixel art). Sin el título, `_NucleoTitle` es 0 y nada
  cambia.
- **Datos:** `Assets/Nucleo/Data/Resources/titulo.json` (letras: tamaño, posición, luz, rampas; sala y encuadre;
  desenfoque; sitio del menú) y `Resources/logros.json`.
- **QA:** `-nucleoTitleRoom ID[:x,y]` prueba otra sala; `-nucleoTitlePage slots|logros` abre las ranuras o los logros;
  `-nucleoTitleNoMenu` enseña la composición sola. En `tools/qa/galeria-textos.txt` están las ranuras y los logros.
- **Capturas:** `production/qa/evidence/titulo-piedra/`: `antes-*`, `fondo-prueba-*` (las cuatro salas),
  `despues-menu`, `despues-menu-en`, `despues-ranuras`, `despues-logros`, `despues-sin-menu`, e
  `intermedio-logros-solapado` (primera versión de Logros, con el menú del título asomando por debajo; corregido).

## Notas

- Sin IA generativa y sin fuente tipográfica: las letras se modelan en el script.
- Retirado con esta versión (sin estilos paralelos): la ladera, las matas, las flores, el cielo, el bioma `titulo` y
  su bloque de luz, el gólem del título y el sitio fijo `TITULO`.
