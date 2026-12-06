# Pantalla de título y logo del juego (2026-12-04, rama `titulo-piedra`; logo 2D desde el 2026-12-06, rama `trailer-logo`)

## El logo: "Ámbar vivo" (elegido por el desarrollador el 2026-12-06)

Es **el** logo del juego, el mismo en todas partes: pantalla de título, créditos finales, cierre del tráiler y prensa
(itch). Sustituye a las letras de piedra en 3D (abajo, en Notas, la historia).

- **Letras:** "HEART OF" pequeño arriba, espaciado hasta ocupar el ancho de tinta de "TELLUR" (con un margen óptico),
  y "TELLUR" grande debajo. Cinzel SemiBold (peso 600, fuente variable instanciada) con la **T** y la **R** de
  Cinzel Decorative (los rasgos caligráficos: la T con su gancho y la R con la cola larga). Las dos fuentes son SIL OFL
  1.1, en `Assets/Art/Fonts/Cinzel/` y `Assets/Art/Fonts/CinzelDecorative/` con su `OFL.txt`, acreditadas en
  `Assets/Art/CREDITS.md` y en los créditos del juego. El juego no carga las fuentes: usa las capas ya dibujadas.
- **Luz:** las letras guardan la luz del corazón: relleno de blanco cálido `fffbe3` arriba a ámbar claro `f2d27a` y
  ámbar `f5b45c` abajo, un poco más cálidas en los bordes (`d97a3e` por dentro del trazo) y encendidas desde abajo (un
  filo de luz en el borde inferior). Alrededor, una bruma cálida alargada a lo largo de la línea (`d97a3e` y `f5b45c`,
  más ancha que alta: nunca un halo redondo). Bajo el nombre, **el núcleo**: un rombo pequeño de ámbar entre dos
  filetes finos que se afilan hacia fuera. Unas pocas **chispas** que suben.
- **Cama oscura:** bajo las letras, una sombra suave en la tinta de la cueva (`0b0e0d`), para que el logo se lea sobre
  un fondo claro (el haz de luz del bosque, B1). Sobre negro (créditos) no se dibuja.
- **Liso, no pixel art:** el logo es la única pieza que no va a la rejilla de 640x360. Se dibuja con el GUI a la
  resolución real de la pantalla encima del composite, filtrado (trilineal), así que ni se emborrona ni se pixela; a
  1080p, 1440p y 720p se ve nítido (capturas en `production/qa/evidence/logo-ori/`).
- **Animación:** al aparecer el título, tras 0,45 s (mientras se levanta el negro) las letras entran en 1,1 s con un
  destello blanco que llega a su pico a los 0,45 s y se asienta en ámbar; luego la bruma **respira con el núcleo**
  (3,6 s, el mismo pulso que el gólem en reposo) y las chispas suben despacio a los lados de las palabras y por encima
  de HEART OF, nunca cruzando las letras. Con `-nucleoTitleLogoHit` (el tráiler) no hay negro: las letras están en el
  primer fotograma grabado (el golpe de la música) con el destello en su pico, que se apaga a ámbar.

### Construcción

- **Generador:** `tools/art/logo2d.py` (Skia en vector a 2x, 3840x2160; sin imagen ni IA generativa). Necesita
  skia-python, numpy, Pillow y fontTools en un venv (ver la cabecera del script).
  - `--game` escribe las capas del juego en `Assets/Art/Logo/Resources/`: `logo-letras.bytes` (las letras y el núcleo,
    TELLUR a 1600 px), `logo-luz.bytes` (la bruma), `logo-destello.bytes` (las letras al blanco, para el encendido),
    `logo-sombra.bytes` (la cama oscura), `logo-chispa.bytes` (una chispa) y `logo.json` (dónde cae la tinta en las
    capas). Son PNG guardados como `.bytes`: el juego los lee como datos. Las capas suaves van en coma flotante y se
    pasan a 8 bits con un poco de ruido (sin bandas); su alfa se corrige para la mezcla lineal del juego (luz a^2,2,
    sombra 1-(1-a)^2,2), de modo que pesan como en el dibujo.
  - `--press <dir>` escribe los PNG transparentes de prensa (`logo.png` 1200 de ancho, `logo-630.png`, `logo-x3.png`
    1920); `--over <imagen> <salida>` pone el logo completo encima de una imagen (cabeceras de itch).
- **Juego:** `TitleLogo` (`Assets/Nucleo/Scripts/World/TitleLogo.cs`) carga las capas como texturas sRGB con mipmaps y
  las dibuja con `Graphics.DrawTexture` por el pase `NucleoUiLayer` (el dibujo de textura propio del IMGUI se salta la
  decodificación sRGB y las aclaraba). Orden: cama, bruma, letras, destello, chispas. `TitleScreen.LogoPlace` lo
  coloca por su tinta: en el título, `logoWidth` 330 px de rejilla con la parte de arriba en `logoTop` 56 (en una
  rejilla más alta que 360, como 1280x800, logo y menú bajan la mitad de lo que sobra); el menú empieza al menos
  `menuGap` por debajo (`MenuTopFor`). Centrado (`-nucleoTitleCentered`, el tráiler): `centredWidth` 336 px y el
  centro `centredDrop` 18 px por debajo de la mitad, sobre el corazón de N3. Datos en `Resources/titulo.json`.
- **Créditos** (`CreditsScreen`): el mismo logo, 260 px de rejilla, a la cabeza del rollo, sin cama.
- **Tráiler** (`tools/press/trailer-planos.txt`, plano `70-titulo`): la sala del corazón (N3, `-nucleoTitleRoom
  N3:10.5,16`) latiendo bajo el logo centrado, que se enciende en el golpe final (`-nucleoTitleLogoHit`).
- **Redes** (2026-12-06, rama `redes-logo`): los reels (`tools/press/redes.sh`) llevan `logo.png` de prensa bajo el
  cuadro y acaban en la pantalla de título centrada (el juego dibuja el logo); los verticales de mundo vivo
  (`tools/press/mundo-vivo.sh`) cierran con el mismo logo sobre el suelo, y el carrusel de regiones cierra con él sobre
  la sala del corazón (`tools/press/imagenes.py`, tipo `cierre`). Ya no queda el nombre en letra de píxel como marca.
- **Pruebas:** `TitleLogoTests` (capas en Resources, colocación por la tinta, encendido, respiración, chispas fuera de
  las letras, el menú siempre debajo del logo a 360, 400 y 450 de alto).

## Decisión (fondo y menú; el logo de piedra quedó sustituido, ver arriba)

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
  contorno (el logo 2D, además, por su cama oscura).
- **Sin gólem** por ahora.
- **Logo:** primero letras de piedra con musgo en 3D, sin tipografía (HEART al ancho de TELLUR, OF pequeño, piedra
  limpia de caras planas, bloque girado para ver el canto, venas doradas del gólem latiendo cada 3,6 s). Sustituido el
  2026-12-06 por el logo 2D "Ámbar vivo" (arriba); historia en Notas.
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

- **Sala de fondo:** `ZoneGame.LoadTitleSet` construye la sala de `titulo.json` (`room`, encuadre `frame` o su centro)
  con el bioma de su zona, quita enemigos y deja al gólem oculto en el suelo bajo el encuadre.
- **Composite** (`NucleoComposite.shader`, global `_NucleoTitle`, `TitleProps.Show`): lo más lejano que `blurFrom` se
  difumina en un disco de `blurRadius` píxeles, se oscurece por `backBrightness` y luego se ajusta a la paleta (sigue
  siendo pixel art); lo más cercano que `heroDepth` no lleva la luz de zona (se dejó como estaba con las letras de
  piedra para que la sala se vea como se eligió). Sin el título, `_NucleoTitle` es 0 y nada cambia.
- **Logo:** ver "El logo" arriba (`TitleLogo`, dibujado por el GUI encima del composite).
- **Datos:** `Assets/Nucleo/Data/Resources/titulo.json` (logo: ancho y altura; sala y encuadre; desenfoque; sitio del
  menú) y `Resources/logros.json`.
- **QA:** `-nucleoTitleRoom ID[:x,y]` prueba otra sala; `-nucleoTitlePage slots|logros` abre las ranuras o los logros;
  `-nucleoTitleNoMenu` enseña la composición sola; `-nucleoTitleCentered` el logo centrado (cierre del tráiler);
  `-nucleoTitleLogoHit` lo enciende en el primer fotograma grabado. En `tools/qa/galeria-textos.txt` están las ranuras
  y los logros.
- **Capturas:** logo 2D: `production/qa/evidence/logo-ori/` (título con menú en español e inglés a 1920x1080,
  1280x720, 2560x1440 y 1280x800; el cierre del tráiler; los créditos). Las del logo de piedra, en
  `production/qa/evidence/titulo-piedra/`: `antes-*`, `fondo-prueba-*` (las cuatro salas), `despues-menu`,
  `despues-menu-en`, `despues-ranuras`, `despues-logros`, `despues-sin-menu`, e intermedias.

## Notas

- Sin IA generativa: el logo se dibuja en vector desde fuentes OFL; las capas son las que escribe el script.
- **Historia del logo (retirado, sin estilos paralelos).** 2026-12-04: letras HEART / OF / TELLUR de piedra con musgo
  modeladas en Blender sin fuente tipográfica (`tools/art/titulo_piedra.py`, `titulo-letras.obj.txt`), con las venas
  doradas del gólem. 2026-12-06 (rama `trailer-logo`): para el cierre del tráiler se probaron tres tratamientos de esas
  letras (A banda oscura, B contorno y sombra, C encendido en ámbar sobre la sala del corazón; se eligió **C** como
  escena), cinco construcciones 3D alternativas (`titulo_logos.py`) y cuatro estudios 2D (`logo2d.py`: 1 Cinzel
  "Ámbar vivo", 2 Cormorant SC, 3 Cinzel tallada en V, 4 Marcellus SC en cartela). El desarrollador eligió el **2D
  número 1** y la escena **C**. Se borraron las letras de piedra y su script, las cinco variantes 3D, los tratamientos
  A y B (y el de C en el composite: el encendido ahora es del logo 2D), las variantes 2 a 4 del estudio 2D y las
  fuentes que solo usaban ellas (Cormorant SC, Marcellus SC). También el título tallado en la fuente del juego que
  abría los créditos (`PixelUi.CarvedTitle`).
- Retirado antes (versión de piedra, sin estilos paralelos): la ladera, las matas, las flores, el cielo, el bioma
  `titulo` y su bloque de luz, el gólem del título y el sitio fijo `TITULO`.

## Fondo (2026-12-06)
Con el logo 2D "Ámbar vivo" el haz claro de B1 se comía el contraste. El desarrollador eligió la **sala del corazón (N3)**,
encuadrada en 10,5 / 16 (`titulo.json`: `room` N3, `frame` [10.5, 16]), igual que el cierre del tráiler: el corazón late
bajo el menú y el ámbar del logo resalta sobre el fondo oscuro. Lo anterior sobre B1 queda como historia.
