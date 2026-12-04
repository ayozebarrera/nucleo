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
- **Logo de piedra con musgo, no tipografía** (corrección del desarrollador: la primera versión de tres líneas "parecía
  una simple tipografía"). Una sola pieza: HEART escalado al ancho de TELLUR; OF pequeño entre dos barras de piedra que
  unen las dos palabras; TELLUR asentado sobre una losa. Trazos gruesos; cada línea se arquea un poco y cada letra va
  algo inclinada, subida y de tamaño distinto (tallada a mano). Musgo solo en lo alto de cada pieza, para que se lean
  los pies de las L y las barras de la E.
- **Volumen:** canto de piedra hondo (0,55) y el logo girado unos grados (7° desde abajo, 10° de lado) para que se vea
  la extrusión: la cara lateral, con su propia luz clave, sale más oscura que la frontal.
- **Venas doradas del gólem** en la piedra: el mismo efecto que el gólem cuando coge energía (`_CrackGlow` de
  `Nucleo/Toon`, color ámbar `f5b45c`), que late con el periodo del núcleo (3,6 s). La piedra apenas se oscurece
  alrededor (`_CrackDarken` 0,08 en vez del 0,45 del gólem): con el valor del gólem el gris pasaba a verde oliva al
  ajustarse a la paleta y las letras se leían peor (captura `intermedio-logo-venas-oscuras`).
- **Menú principal: solo texto** (corrección del desarrollador; antes eran losas con icono, captura
  `intermedio-menu-losas`): la fuente del kit con su contorno, la opción elegida en ámbar entre dos cristales, las demás
  en hueso, sin cajas. Empezar partida, Opciones, Logros, Salir.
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
  - Logo: HEART al ancho de TELLUR, OF a escala 0,5 entre dos barras, TELLUR sobre una losa; arco por línea (`ARCH`),
    inclinación, altura y tamaño al azar por letra (`JITTER`), trazos de 0,28 x 0,25, canto de 0,55. El bloque
    (5,19 x 2,84) queda centrado en el origen. Determinista con `--seed` (7 por defecto); `--preview <dir>` deja un render de Workbench.
- **Juego:** `TitleProps` (`Assets/Nucleo/Scripts/World/TitleProps.cs`) carga las letras y las sujeta a la rejilla
  640x360 (siguen a la cámara ya ajustada al texel, sin temblor). Van con `Nucleo/Toon` (rampas de la paleta) bajo su
  **propia luz clave** (`_OwnKey`), sin la luz ni la niebla de la zona; `rotation` en `titulo.json` gira el logo y
  `crackGlow`/`crackDarken`/`crackPulse` por material ponen las venas.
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
  `despues-menu`, `despues-menu-en`, `despues-ranuras`, `despues-logros`, `despues-sin-menu`; e intermedias:
  `intermedio-logros-solapado` (el menú asomaba bajo Logros; corregido), `intermedio-menu-losas` (menú con losas,
  sustituido por solo texto), `intermedio-logo-venas-oscuras` (venas con el oscurecido del gólem).

## Notas

- Sin IA generativa y sin fuente tipográfica: las letras se modelan en el script.
- Retirado con esta versión (sin estilos paralelos): la ladera, las matas, las flores, el cielo, el bioma `titulo` y
  su bloque de luz, el gólem del título y el sitio fijo `TITULO`.
