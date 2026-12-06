# Pantalla de título (2026-12-04, rama `titulo-piedra`)

## Decisión

Encargo del desarrollador: una pasada visual al título con letras de piedra en 3D, sin tipografía. Tras dos versiones
descartadas (el gólem de frente en primerísimo plano; las letras en una ladera de césped con cielo y el gólem pequeño),
el desarrollador dio una dirección concreta, que es la versión vigente:

- **Fondo: una sala del juego, difuminada.** Primero se probaron cuatro (capturas `fondo-prueba-*`: G1, G4, B2, B6) y
  se eligió B6. El desarrollador pidió después más luz y más verde: con el filtro menos oscuro se probaron B1, B2, B3,
  B4, B6, B7, B8 y B11 (capturas `fondo-claro-*`, las más claras). Se queda **B1, Fondo del descenso**: el haz de luz
  cae justo detrás del logo y abajo hay un claro de musgo verde; B4 y B11 eran parecidas pero con columnas oscuras que
  partían el centro.
  La sala se ve como la encuentra el jugador, sin gólem ni enemigos, con su bioma y su luz de zona, a la deriva lenta
  de lado, **difuminada** y apenas **oscurecida** (`backBrightness` 0,92; antes 0,72); el logo y el texto se leen por su
  contorno.
- **Sin gólem** por ahora.
- **Logo de piedra con musgo, no tipografía** (correcciones del desarrollador del 2026-12-04): HEART escalado al ancho
  de TELLUR y OF pequeño centrado entre las dos, sin adornos (se quitaron las barras junto a OF y la losa bajo TELLUR,
  captura `intermedio-logo-barras`). Trazos gruesos. Las dos palabras siguen la misma lógica: base recta, sin arco, con
  pequeñas irregularidades por letra (inclinación, altura y tamaño). El bloque entero lleva la misma rotación.
- **Piedra limpia** (el desarrollador amplió la R: la cara frontal era un mosaico de triángulos claros y oscuros,
  "en mi vida he visto piedras así"; captura `intermedio-recorte-R-mosaico`). Causa: remesh de vóxel, ruido y diezmado
  dejaban la cara llena de triángulos con normales algo distintas, y con sombreado plano cada triángulo tomaba su propio
  tono de la rampa. Ahora cada letra son prismas con chaflán fundidos con booleanas exactas (las redondas: contorno
  menos contrapunzón), así que **la cara frontal es un solo plano** y da un solo tono. La piedra está en los bordes:
  chaflán de anchura irregular alrededor de cada letra (los vértices del frente se mueven dentro de su plano), unos
  pocos desconchones grandes y planos en los cantos exteriores, y el canto lateral más oscuro. Musgo solo arriba.
  Recorte ampliado: `despues-recorte-R-ampliado`.
- **Volumen:** canto de piedra hondo (0,55) y el bloque girado unos grados (7° desde abajo, 10° de lado) para que se
  vea la extrusión: la cara lateral, con su propia luz clave, sale más oscura que la frontal.
- **Venas doradas del gólem** en la piedra: el mismo efecto que el gólem cuando coge energía (`_CrackGlow` de
  `Nucleo/Toon`, color ámbar `f5b45c`), que late con el periodo del núcleo (3,6 s). Dos parámetros nuevos del shader,
  con valores por defecto que dejan al gólem como estaba: `_CrackDarken` (en el título 0,08 en vez de 0,45: con el del
  gólem el gris pasaba a verde oliva al ajustarse a la paleta, captura `intermedio-logo-venas-oscuras`) y
  `_CrackScale` (2,5 en vez de 5: con el del gólem las venas formaban un mosaico denso).
- **Sin subtítulo:** bajo el logo solo el menú; la ayuda de teclas, abajo, en `Dim`.
- **Menú principal: solo texto** (corrección del desarrollador; antes eran losas con icono, captura
  `intermedio-menu-losas`): la fuente del kit con su contorno, la opción elegida en ámbar entre dos cristales, las demás
  en hueso, sin cajas. Empezar partida, Opciones, Logros, Salir.
  - Empezar partida abre las tres ranuras de siempre (con los iconos de final visto); Esc vuelve al menú.
  - Opciones abre la pantalla existente (`OptionsScreen`).
  - Logros abre la pantalla nueva (abajo).
  - Salir cierra el juego (`Application.Quit`).
  - Con Opciones o Logros abiertos, el título solo deja ver el logo (sin menú ni ayuda detrás).
- **Logros** (`AchievementsScreen`): ver `design/sistemas/logros.md` (2026-12-04, rama `logros`): una sola rejilla de
  losetas de icono, sin grupos, y el elegido a la derecha, como el inventario. Los logros son del jugador (perfil global), no de
  una ranura.

### Logros que existen

Desde la rama `logros` son 29, en una sola rejilla sin grupos, con aviso en partida; la lista, las condiciones
y el perfil están en `design/sistemas/logros.md`. Al principio solo había LIBRE (`P1:libre`) y PURIFICADOR
(`PURIFICAR`); siguen igual.

## Método

- **Modelo:** `tools/art/titulo_piedra.py`, Blender sin ventana:
  `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 -P tools/art/titulo_piedra.py`.
  Escribe `Assets/Art/Models/Titulo/Resources/titulo-letras.obj.txt` (formato `.obj.txt` del juego, lo lee `ObjLoader`).
  - Cada letra son unos pocos trazos (polígonos convexos en una celda de altura 1) escritos en el script, **sin
    fuente**; extrusión con chaflán frontal irregular, fusión con booleanas exactas y unos pocos desconchones con
    booleanas de diferencia. Musgo (material `moss`) solo en las caras hacia arriba cerca de lo alto de cada letra.
  - Logo: HEART al ancho de TELLUR, OF a escala 0,5 centrado; base recta (`ARCH` a cero), inclinación, altura y
    tamaño un poco al azar por letra (`JITTER`), trazos de 0,28 x 0,25, canto de 0,55. Geometría limpia: booleanas
    exactas, `dissolve_limit` para fundir caras coplanarias, normales recalculadas hacia fuera.
    El bloque (4,91 x 2,86) queda centrado en el origen. Determinista con `--seed` (7 por defecto); `--preview <dir>` deja un render de Workbench.
- **Juego:** `TitleProps` (`Assets/Nucleo/Scripts/World/TitleProps.cs`) carga las letras y las sujeta a la rejilla
  640x360 (siguen a la cámara ya ajustada al texel, sin temblor). Van con `Nucleo/Toon` (rampas de la paleta) bajo su
  **propia luz clave** (`_OwnKey`), sin la luz ni la niebla de la zona; `rotation` en `titulo.json` gira el logo y
  `crackGlow`/`crackDarken`/`crackScale`/`crackPulse` por material ponen las venas.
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
  sustituido por solo texto), `intermedio-logo-venas-oscuras` (venas con el oscurecido del gólem),
  `intermedio-logo-barras` (logo con barras, losa y HEART arqueado).

## Notas

- Sin IA generativa y sin fuente tipográfica: las letras se modelan en el script.
- Retirado con esta versión (sin estilos paralelos): la ladera, las matas, las flores, el cielo, el bioma `titulo` y
  su bloque de luz, el gólem del título y el sitio fijo `TITULO`.
- Logo del cierre del tráiler (2026-12-06, rama `trailer-logo`): el logo se leía poco sobre el haz claro del bosque.
  Tres tratamientos solo para el tráiler, con `-nucleoTitleLogoStyle A|B|C` (la pantalla de título del juego no cambia
  sin el flag): A el bosque se hunde en una banda oscura de teal profundo a la altura de las letras; B contorno grueso
  en el negro de cueva, sombra dura abajo a la derecha y el ámbar del núcleo en los bordes de abajo; C sobre la sala
  del corazón (N3, el corazón bajo el logo, `-nucleoTitleRoom N3:10.5,16` y su latido), las letras se encienden de
  ámbar en el golpe final y se quedan templadas. Todo pasa por la paleta (NucleoComposite.shader, `TitleLogo`);
  `-nucleoTitleLogoP a,b,c,d` ajusta los parámetros (TitleProps.LogoParams). Pruebas en production/press/logo-pruebas/.
- Letras alternativas del logo (2026-12-06, rama `trailer-logo`): el desarrollador eligió C (sala del corazón, N3) pero
  no le convencían las letras. Cinco construcciones nuevas, solo con `-nucleoTitleLogo 1..5` (sin el flag el título no
  cambia), hechas por `tools/art/titulo_logos.py` (Blender sin ventana, `--variant N`) en
  `Resources/titulo-logo-N.obj.txt`, con sus rampas, tamaño, giro y parámetros del estilo C (`logoP`) en
  `Resources/titulo-logo-N.json`, que se pone encima de `titulo.json` (solo cambian los campos que nombra):
  1 dos capas: HEART sobre TELLUR sin hueco y delante, sobre la junta, un rombo de basalto con "of" en ámbar;
  2 basalto corrompido partido por grietas que dejan ver un núcleo ámbar; 3 mampostería de gólem: bloques separados
  por luz ámbar y el travesaño de la A es la gema del corazón; 4 la escritura de los glifos tallada en ámbar en un
  monolito con musgo (la O de OF es el glifo "núcleo"); 5 cristal tallado: trazos con arista, HEART ámbar, TELLUR
  pizarra. Capturas en production/press/logo-pruebas/ (`logo-v1..5`, `logo-variantes`).
