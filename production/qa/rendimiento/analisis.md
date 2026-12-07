## Análisis (escrito a mano, 2026-12-06, rama `windows-rendimiento`)

### Resumen

- **Antes:** ninguna sala bajaba de 60 fps en el M4, pero toda la partida tenía tres problemas que en un portátil modesto sí
  pesan: el composite (contornos, paleta, luz de zona) se calculaba **por píxel de pantalla** (9 veces de más a 1080p,
  36 a 4K), el juego generaba **31–41 KB de basura por frame** (392 recolecciones en el recorrido) y la memoria **crecía
  sin parar**: +540 MB en un recorrido por todo el mundo (cada sala dejaba vivas sus mallas y materiales).
- **Después:** media de las 89 salas **258 → 667 fps**, 1% low peor sala 133 → 350 fps, GPU (Metal) ~7,7 → ~2,9 ms,
  título 162 → 569 fps, jefes 250–268 → 600–704 fps, basura 31–41 KB → 1–3 KB por frame, y la memoria ya no crece al
  volver a salas visitadas (ver «Memoria»). **El aspecto no cambia:** capturas píxel a píxel iguales (abajo).

### Arreglos hechos (sin cambiar el aspecto)

1. **Composite a baja resolución** (`PixelCameraRig.cs`, `NucleoComposite.shader`). Todo lo que calcula el composite
   depende solo del texel de baja resolución (640x360 + margen), pero se ejecutaba por cada píxel de la pantalla, con un
   bucle de hasta 96 colores de paleta en OKLab, la luz de zona y, en el título, un desenfoque con bucle. Ahora una cámara
   lo calcula una vez por texel en una textura de baja resolución y la cámara de pantalla solo la amplía (mismo escalado
   entero, mismo desplazamiento sub-texel). GPU por frame en el M4 7,4–8,4 → 2,3–3,5 ms; título 12,2 → 3,3 ms.
2. **Línea de comandos leída una vez** (`ZoneGame.Arg/ArgValue`, `TitleScreen.NoMenu`): `Environment.GetCommandLineArgs()`
   copia el array y sus cadenas en cada llamada y se preguntaba muchas veces por frame (HUD, OnGUI, SeatTick…).
   El perfil profundo (`--perfil`) lo señaló como el 80 % de la basura.
3. **Colores hex en caché** (`NucleoPalette.Hex`, `PixelUi.Hex`, `ZoneLight.Lin`): se parseaban cada frame con `"#" + hex`.
4. **`useGUILayout = false`** en `ZoneGame`: toda la interfaz se pinta a mano (PixelUi), así que el evento Layout de IMGUI
   recorría todo el HUD y los menús por nada.
5. **Fuga de mallas y materiales al cambiar de sala** (`ZoneGame.Rendimiento.cs`, `UnloadTick`): destruir el GameObject de
   la sala no destruye sus `Mesh`/`Material` creados en ejecución. Prueba G1→G5 cinco veces: antes 608 → 5 665 mallas y
   207 → 604 materiales; después se queda en 330–545 mallas y 175–217 materiales. Ahora, el frame después de cambiar de
   sala, `Resources.UnloadUnusedAssets` libera lo que ya nada referencia (asíncrono, bajo el fundido de la puerta). Coste:
   +3–8 ms en el frame de carga (ya tapado por el fundido).
6. **Excepción en cada frame tras una sala inundada** (`UnderwaterFx.Configure`): al pasar a una sala seca, los grumos de
   limo seguían vivos y leían `look` (nulo): 1 864 `NullReferenceException` seguidas en el recorrido (L8 → F2). Ahora los
   grumos mueren con la sala. 0 excepciones en el recorrido de después.
7. **Windows, primera ventana** (`SettingsStore.FitFirstWindow`, solo en el player de Windows): la ventana por defecto de
   1920x1080 no cabe en un portátil 1920x1080 con barra de título y de tareas; en el primer arranque (sin modo elegido)
   se abre con el mismo tamaño que elegiría Opciones (`GameSettings.WindowSize`). macOS no cambia.

**Comprobación visual.** Mismas salas (G1, G3, B3, L5, F2, R4, N1, K5, M3) con la build de antes y la de después, por el
mismo recorrido determinista (`-nucleoTour`), comparadas píxel a píxel a 1920x1080: G1, G3 y L5 idénticas (0 píxeles);
en las otras cambian 504–3 276 píxeles, y dos corridas de la **misma** build de antes difieren igual o más (504 en F2 y K5,
6 129 en B3): es la animación del corazón del HUD y de algún bicho, que van con tiempo real. Mapa, inventario y pausa: 0
píxeles distintos. Capturas en `Builds/comparar-vis/` (no se suben).

### Pantallas abiertas: ¿se para el mundo? (pregunta del desarrollador)

Medido con `-nucleoPerfModals` (pausa, mapa, inventario y opciones 4 s cada una, en las peleas L8 y G11 y en la sala G3)
y revisado en el código:

- **Pausa y Opciones: sí, el mundo se para del todo.** `Time.timeScale = 0`: el reloj del juego avanza solo el primer
  frame (5,894 → 5,917 s en 4 s reales) y el jefe, los enemigos y el gólem siguen en la misma posición y vida. Enemigos,
  jefes, proyectiles, física (FixedUpdate no corre), animaciones y los shaders con `_Time` (agua, hierba, rayos, nubes) se
  congelan. Siguen, a propósito: la música y los sonidos ya lanzados (NucleoAudio usa tiempo real), las animaciones del
  HUD (vida, barra del jefe) y el propio menú. Ningún golpe entra (contador de golpes igual al abrir y al cerrar).
  Coste: +0,7 ms por frame en el M4 (la pausa pinta ~500 draw calls de IMGUI encima del mundo, que sigue dibujándose).
- **Mapa e inventario: no, el mundo sigue.** Es el diseño actual, al estilo Hollow Knight (`ZoneGame.MapKeys`): el reloj
  avanzó 4 s con cada uno, el gólem se queda quieto (`MapHeld` anula la entrada del jugador) y el jefe se movió (G11:
  x 36,5 → 22,0) y **le dio un golpe con el inventario abierto** (`hits` 0 → 1). El «recogerse» sí se congela
  (recogerse.md). **Decisión del desarrollador:** si el mapa y el inventario deben pausar como la pausa, es un cambio de
  una línea (`Time.timeScale = paused || showMap ? 0 : …`); no lo he hecho porque es diseño, no un fallo.
- **Coste del mapa y del inventario: lo más caro del juego ahora.** Con el mapa abierto el frame pasa de 1,5 a 5,0–5,4 ms
  (GPU 11–12 ms en Metal) y el inventario a 4,1–4,4 ms; además generan 21–37 KB de basura por frame y 1 900–2 400 draw
  calls (cada letra e icono de PixelUi es un draw call de IMGUI). En el M4 siguen a 185–245 fps; en un portátil es el
  primer sitio donde notaría bajadas (estimación). Recomendación abajo.
- **Entrada:** en el código no hay fuga: la pausa pone `InputLocked`, el mapa `MapHeld`, y la tecla que cierra un menú no
  llega al gólem (`pauseUnlockFrame`, `mapClosedFrame`, `panelUnlockFrame`). Los pilotos de QA (`ScriptInput`) se saltan
  esos bloqueos a propósito, por eso en la corrida el gólem del piloto se movió con el inventario abierto: es del piloto,
  no del jugador. **No probado con teclas reales.**

### Memoria

- Dentro de una zona ya no crece (G1–G5 cinco veces: estable). En el recorrido completo pasa de 330 a 648 MB (antes 343 →
  940 MB): lo que queda sube al entrar por primera vez en una zona o en la sala de un jefe (M2–M3, F6, K5, R9) y se queda
  en cachés (el heap gestionado pasa de 42 a 166 MB). No es una fuga por sala, pero conviene revisar qué guarda cada jefe
  al salir de su sala (recomendación).

### Estimación para un portátil Windows modesto (es una estimación, no una medida)

- **Salas:** 446–1 364 draw calls (media 731), 228–359 SetPass, hasta ~466 000 triángulos, todo dibujado dos veces (color
  y normales) más el mapa de sombras de 2048. En D3D11 son ~1–3 ms de CPU de render en un portátil: bien.
- **GPU:** en el M4, ~2,3–3,5 ms por frame (Metal, `FrameTimingManager`). Una Iris Xe tiene más o menos la mitad de
  potencia: ~5–7 ms, holgado para 60 fps. Una UHD 620 (portátiles viejos) es ~8–10 veces más lenta: ~20–30 ms, **justo o
  por debajo de 60 fps a 1080p**. Antes del arreglo del composite habría estado en ~60–80 ms (15 fps). A 1440p/4K el
  arreglo ahorra todavía más (el composite ya no crece con la pantalla).
- **Mapa e inventario:** 1 900–2 400 draw calls de IMGUI: el riesgo más claro en CPU (estimado 5–15 ms en D3D11).

### Otras observaciones

- **vsync (ajustes reales):** `ZoneGame.Awake` pone `vSyncCount = 1` y `targetFrameRate = 60` (con vsync, Unity ignora el
  segundo). Medido con la ventana oculta (`open -g -j`) no es fiable: media 60 fps pero frames de 33 ms y, en la pelea,
  frames de ~9 ms (vsync no se aplica a una ventana tapada) y una parada de 0,9 s (Metal esperando la ventana). Hay que
  mirarlo con la ventana visible. En monitores de 120/144 Hz el juego irá a 120/144 fps con vsync 1.
- **Un pico de 197 ms** en G11 con el jefe despierto, al empezar su primera embestida; repetida la misma pelea no salió.
  Parece del sistema (ventana oculta) o un primer uso (shader/PSO); no confirmado.
- **Carga de sala** (LoadRoom síncrono): mediana ~50 ms, P2 355 ms, salas de jefe 100–140 ms; queda bajo el fundido.
- **Arranque:** 3,1 s desde `open` hasta el primer frame del título; el primer frame cuesta ~2,5 s (construcción del
  mundo en `Awake`).

### Recomendaciones (no hechas)

1. *(Hecho: dibujo en caché, sección de abajo.)* **Mapa e inventario sin IMGUI por letra:** pintar el mapa en una textura o malla que solo se rehaga cuando cambia
   (sala, cursor, página), y quitar la basura por frame de su dibujo. Es lo más caro del juego ahora.
2. **Texto de PixelUi agrupado:** cada letra (y su sombra) es un draw call; agrupar el HUD en una malla por frame
   bajaría ~500 draw calls en pausa y menús.
3. **Sombras:** distancia 80 m y mapa de 2048 para una vista lateral; ajustarlas a lo que ve la cámara bajaría GPU,
   pero puede cambiar el borde de las sombras: probar con comparación antes | después.
4. **Calentar shaders** al arrancar (colección de variantes) para evitar tirones la primera vez que sale un efecto, sobre
   todo en D3D11/D3D12.
5. **Cachés de jefes y zonas:** revisar qué se queda en memoria al salir (heap 42 → 166 MB en el recorrido).
6. **Decidir** si mapa e inventario pausan el mundo (ver arriba). *Hecho: pausan (sección «Mapa e inventario: pausan…» abajo).*
7. **Windows:** icono de la aplicación (no hay ninguno: Windows mostrará el de Unity), y el exe sin firmar hará que
   SmartScreen avise al abrirlo la primera vez.

### Qué NO se ha verificado

- **No se ha ejecutado en Windows** (no hay Windows ni wine aquí): la build compila, sus shaders compilan para D3D11 y
  D3D12 sin errores y el zip está completo, nada más.
- La medida con vsync y ventana visible, la entrada con teclas reales durante los menús, el sonido (va silenciado) y el
  rendimiento real en un portátil con gráfica integrada (todo lo de arriba sobre portátiles es estimación).

## Mapa e inventario: pausan y se dibujan en caché (2026-12-06, rama `menus-pausa`)

**Decisión del desarrollador aplicada:** el mapa (páginas Zona y Mundo) y el inventario paran el mundo igual que la pausa.

### Qué para cada pantalla

| Pantalla | Mundo debajo | Notas |
|---|---|---|
| Pausa, Opciones (y Controles/Logros desde ella) | parado (ya lo estaba) | sin cambios de lógica; la pausa ahora se dibuja en caché |
| Mapa (Zona, Mundo) e inventario | **parado (nuevo)** | `ModalPause`: `timeScale` 0 como la pausa; música y animaciones del menú siguen en tiempo real; ningún golpe entra; el gólem sigue retenido el frame después de cerrar (B del mando también es Carga); el reloj de capturas sigue corriendo |
| Mapa abierto con `-nucleoMap` (capturas, galerías, tráiler) | sigue andando, como antes | es una «foto» de QA: así las capturas salen iguales |
| Panel de poder nuevo | parado (ya lo estaba) | sin cambios |
| Altar (vetas), red de raíces, taller del amigo | sigue andando (sin cambios) | solo se abren descansando en un altar o junto al amigo; en los datos ninguna sala con altar tiene enemigos ni jefe y el gólem está bloqueado; el fuego y el agua siguen, como los bancos de Hollow Knight. **Pregunta abierta:** ¿también deben parar? |
| Diálogo e inscripciones | sigue andando (sin cambios) | son texto dentro del mundo, como en Hollow Knight; el diálogo bloquea al gólem |
| Mapa desde la pausa | no existe | con el mapa abierto Esc lo cierra sin abrir la pausa |

También quedan parados bajo el mapa el golpe final de un jefe (cámara lenta, antes solo miraba la pausa) y las reliquias (no se recogen con el mapa abierto).

Comprobado con `-nucleoPerfModals` (`menus-despues/*.log`): al abrir el mapa o el inventario el reloj del juego avanza solo el frame de apertura y luego `scale=0.00`; jefe, enemigos, vida y contador de golpes iguales al abrir y al cerrar (antes, en G11 el jefe se movía y le daba un golpe al gólem con el inventario abierto).

### Dibujo en caché (mismo aspecto)

Cada letra, cada capa de color de un icono y cada capa de los marcos de piedra de PixelUi era una llamada de IMGUI por frame. Ahora el mapa, el inventario y la pausa **graban** sus llamadas: las fijas se pintan una vez en una textura sRGB del tamaño de la pantalla y solo se repintan si alguna cambia (otra página, otra selección, el coloreado de una sala); las que se mueven solas (cursores, el parpadeo del gólem) se pintan encima cada frame, en su orden (`PixelUi.Cache.cs`, `UiLayerPlan`). La piedra del panel es opaca, así que se copia sin mezclar (shader `NucleoUiLayer`; el camino de texturas de IMGUI añadía una codificación sRGB de más) y la textura se pinta en la misma orientación que la pantalla para que el rasterizador redondee igual. Además, el mapa ya no recalcula en cada evento lo que no cambia (posiciones de las salas, grupos de casillas, enlaces del mundo) y el inventario solo rehace sus casillas y textos si cambia algo del estado que lee. `-nucleoUiDirect` dibuja como antes (comparaciones A/B).

**Capturas:** `tools/qa/menus-cache-manifiesto.txt` (14: mapa de zona con pocas y muchas salas, purificadas, Bosque, inglés; mundo parcial y completo; inventario inicial, con rastros, a medias y completo con distintos objetos elegidos; pausa; opciones), build de main frente a esta rama, píxel a píxel a 1920x1080: fuera de los elementos que se animan con el reloj real (cursor de pestaña, cursor del mapa, parpadeo del gólem, cursor de casilla, cursor de la pausa) **0 píxeles distintos**. Dentro de esos elementos cambian 243–1 305 píxeles, igual que entre dos corridas de la misma build de main (la animación depende del momento real de la captura).

### Antes | después (Apple M4, ventana oculta, sin límite de fps)

Corridas `menus-antes` (app de main) y `menus-despues` (esta rama) con `tools/qa/rendimiento.sh --only pantallas` (ahora también F6). La app de main no tiene los contadores de hilo principal separados: su «CPU main» es el frame entero.

| Sección | fps | ms medio | CPU main ms | GC B/frame | draw calls |
|---|---|---|---|---|---|
| G3 (sala normal) | 664 → 636 | 1.51 → 1.57 | 1.50 → 0.95 | 1815 → 1859 | 589 → 590 |
| G3+mapa | 206 → 601 | 4.83 → 1.66 | 4.83 → 1.24 | 23407 → 11541 | 1072 → 589 |
| G3+inventario | 249 → 599 | 4.00 → 1.67 | 4.00 → 1.28 | 36554 → 5731 | 1628 → 500 |
| G3+pausa | 467 → 594 | 2.14 → 1.68 | 2.14 → 1.14 | 7187 → 7258 | 1105 → 750 |
| jefe-L8 | 696 → 663 | 1.44 → 1.51 | 1.44 → 1.07 | 2550 → 2590 | 1264 → 1269 |
| jefe-L8+mapa | 209 → 573 | 4.78 → 1.75 | 4.78 → 1.74 | 20830 → 8811 | 1872 → 1361 |
| jefe-L8+inventario | 255 → 580 | 3.91 → 1.72 | 3.91 → 1.72 | 35916 → 6268 | 2418 → 1261 |
| jefe-L8+pausa | 481 → 621 | 2.08 → 1.61 | 2.07 → 1.45 | 7845 → 8080 | 1858 → 1529 |
| jefe-G11 | 575 → 548 | 1.74 → 1.82 | 1.74 → 1.09 | 2553 → 2799 | 1215 → 1207 |
| jefe-G11+mapa | 198 → 517 | 5.05 → 1.93 | 5.05 → 1.72 | 22090 → 8969 | 1802 → 1280 |
| jefe-G11+inventario | 230 → 508 | 4.33 → 1.97 | 4.33 → 1.72 | 36364 → 6156 | 2343 → 1208 |
| jefe-G11+pausa | 425 → 528 | 2.35 → 1.89 | 2.35 → 1.45 | 7582 → 7800 | 1712 → 1356 |
| jefe-F6 | 661 → 627 | 1.51 → 1.59 | 1.51 → 1.01 | 2917 → 2731 | 906 → 907 |
| jefe-F6+mapa | 203 → 591 | 4.92 → 1.69 | 4.92 → 1.52 | 18476 → 9224 | 1445 → 947 |
| jefe-F6+inventario | 244 → 594 | 4.09 → 1.68 | 4.09 → 1.59 | 36594 → 6171 | 2001 → 864 |
| jefe-F6+pausa | 461 → 588 | 2.17 → 1.70 | 2.17 → 1.27 | 7835 → 8063 | 1494 → 1139 |

- Mapa e inventario: de 4–5 ms a 1,7–2,0 ms por frame (×2,5–3), draw calls a la mitad o menos, basura de 21–37 KB a 6–11 KB por frame. Ahora cuestan **lo mismo que la sala de debajo** (+0,1–0,2 ms); no bajan de ella porque el mundo, aunque parado, se sigue dibujando detrás.
- Pausa: 2,1–2,4 → 1,6–1,9 ms. Opciones no ha cambiado (2,5–3 ms, ~2 000 draw calls): es la siguiente candidata a la misma caché.
- Las salas sin pantalla no cambian (las diferencias de ±0,1 ms son ruido entre corridas).
- El primer frame que se abre el mapa en una partida tarda ~60 ms antes y después (se crean las texturas de las salas); la pausa 17–21 → 21–25 ms la primera vez (crea su textura). No es de esta rama arreglarlo.

### Qué NO se ha verificado

- Teclado y mando reales al abrir y cerrar el mapa (la retención de un frame del gólem está probada en tests, no a mano).
- El sonido (va silenciado): la música debería seguir bajo el mapa como bajo la pausa.
- La medida en Windows / gráfica integrada.

## Mapa e inventario más baratos que una sala (2026-12-07, rama `mapa-pausa`)

El mapa y el inventario ya paraban el mundo (sección de arriba, `ModalPause`), pero seguían costando lo mismo que la sala de debajo: el mundo, aunque quieto, se volvía a pintar entero cada frame (500–1 300 draw calls), y las páginas generaban 6–11 KB de basura por frame. Objetivo del roadmap: más baratos que un frame de juego, sin basura propia, mismo aspecto.

### Qué se ha hecho

1. **El mundo parado se pinta una vez** (`PixelCameraRig.Hold`, regla en `WorldHold`, con tests): con el mapa o el inventario abiertos (y el mundo parado) las cámaras del mundo pintan un frame más y luego descansan; la textura de baja resolución se queda con esa imagen y solo la cámara de pantalla la amplía. Mismos píxeles (a escala de tiempo 0 nada se mueve). Si la ventana cambia de tamaño, se vuelve a pintar una vez. No se aplica a la pausa (Opciones puede cambiar el aspecto del mundo) ni al mapa de QA `-nucleoMap` (ahí el mundo sigue). `-nucleoWorldLive` lo desactiva (comparaciones A/B).
2. **Sin basura de las páginas** (perfil profundo `rendimiento.sh --perfil`, ahora con `perfil-mapa`, `perfil-mundo` y `perfil-inventario`): el estado de cada sala (purificada, corrupta), las salas vistas y los nombres se guardan mientras no cambie nada de lo que vigila `StateSignature` (y se rehacen al volver a abrir el mapa); la página Mundo repite sus dibujos de una lista (`PixelUi.Memo`) en vez de recalcular bloques, enlaces y cajas cada frame; la línea de controles, las pestañas, los textos «3 / 7» del inventario y los puntos de las grietas se calculan una vez; fuera los arrays de tuplas por frame, la clave «nombre|locked» de los iconos y la lambda de `MapColorsDef.Find`.
3. **Lectura de teclas sin basura** (toda la partida): `ControlMap` ya no hace `Enum.ToString` ni crea listas por cada tecla leída (`KeysInto`, nombres en caché, arrays de menú estáticos), los botones del mando se buscan una vez, las claves de nombres de sala y zona se construyen una vez, y `VetaLoadout.Modifiers`, `VetaCatalog.Find` y el ámbar del HUD dejan de crear iteradores, lambdas y cierres cada frame.
4. **`UiLayerPlan.Split`**: comprobación previa con la caja que envuelve a los dibujos que se mueven (el bucle por pares era O(n²) con ~500 dibujos); mismo resultado (test contra la regla por pares).

### Antes | después (Apple M4, ventana oculta, sin límite de fps)

`tools/qa/rendimiento.sh --only pantallas`, corridas `mapa-antes` (app de main) y `mapa-despues` (esta rama). Cada pantalla 4 s; `+mundo` es la página Mundo del mapa (nueva en la corrida; main no la sabe abrir, por eso sin «antes»; antes costaba como `+mapa`).

| Sección | fps | ms medio | CPU main ms | GPU ms | GC B/frame | draw calls | SetPass |
|---|---|---|---|---|---|---|---|
| G3 | 632 → 631 | 1.58 → 1.58 | 0.96 → 0.96 | 2.96 → 2.97 | 1918 → 469 | 592 → 593 | 216 → 216 |
| G3+mapa | 600 → 1632 | 1.67 → 0.61 | 1.22 → 0.60 | 3.12 → 0.36 | 11271 → 447 | 591 → 188 | 213 → 188 |
| G3+mundo | – → 1633 | – → 0.61 | – → 0.60 | – → 0.37 | – → 478 | – → 188 | – → 188 |
| G3+inventario | 596 → 1195 | 1.68 → 0.84 | 1.34 → 0.83 | 3.13 → 0.51 | 5721 → 443 | 502 → 101 | 126 → 101 |
| G3+pausa | 590 → 591 | 1.70 → 1.69 | 1.13 → 1.11 | 3.25 → 3.26 | 7158 → 5263 | 748 → 748 | 372 → 372 |
| jefe-L8 | 641 → 645 | 1.56 → 1.55 | 1.08 → 1.07 | 2.82 → 2.81 | 2570 → 1251 | 1251 → 1249 | 444 → 444 |
| jefe-L8+mapa | 588 → 1112 | 1.70 → 0.90 | 1.70 → 0.89 | 2.02 → 0.57 | 8923 → 1245 | 1362 → 455 | 478 → 455 |
| jefe-L8+mundo | – → 1106 | – → 0.90 | – → 0.90 | – → 0.57 | – → 976 | – → 455 | – → 455 |
| jefe-L8+inventario | 555 → 894 | 1.80 → 1.12 | 1.80 → 1.12 | 1.82 → 0.61 | 6309 → 1258 | 1297 → 368 | 391 → 368 |
| jefe-L8+pausa | 605 → 607 | 1.65 → 1.65 | 1.35 → 1.32 | 2.97 → 2.98 | 7946 → 5922 | 1527 → 1518 | 637 → 637 |
| jefe-G11 | 535 → 555 | 1.87 → 1.80 | 1.11 → 1.09 | 3.49 → 3.37 | 2837 → 1423 | 1191 → 1171 | 457 → 457 |
| jefe-G11+mapa | 504 → 1216 | 1.98 → 0.82 | 1.69 → 0.82 | 3.62 → 0.51 | 8681 → 1192 | 1281 → 455 | 486 → 455 |
| jefe-G11+mundo | – → 1220 | – → 0.82 | – → 0.82 | – → 0.50 | – → 1036 | – → 455 | – → 455 |
| jefe-G11+inventario | 467 → 950 | 2.14 → 1.05 | 2.09 → 1.05 | 2.71 → 0.62 | 6271 → 1419 | 1191 → 368 | 397 → 368 |
| jefe-G11+pausa | 517 → 526 | 1.93 → 1.90 | 1.42 → 1.35 | 3.64 → 3.60 | 7644 → 6461 | 1353 → 1365 | 645 → 645 |
| jefe-F6 | 651 → 655 | 1.54 → 1.53 | 0.98 → 0.95 | 2.83 → 2.83 | 2927 → 1582 | 861 → 857 | 379 → 379 |
| jefe-F6+mapa | 616 → 1234 | 1.62 → 0.81 | 1.52 → 0.80 | 2.74 → 0.49 | 9257 → 1178 | 989 → 351 | 400 → 351 |
| jefe-F6+mundo | – → 1293 | – → 0.77 | – → 0.77 | – → 0.46 | – → 1337 | – → 351 | – → 351 |
| jefe-F6+inventario | 576 → 971 | 1.74 → 1.03 | 1.74 → 1.03 | 1.77 → 0.61 | 6305 → 1219 | 858 → 264 | 313 → 264 |
| jefe-F6+pausa | 613 → 613 | 1.63 → 1.63 | 1.17 → 1.15 | 3.07 → 3.05 | 8074 → 6067 | 1015 → 1015 | 551 → 551 |

- **Mapa y Mundo:** 1,6–2,0 → 0,6–0,9 ms por frame; ahora cuestan **la mitad que la sala de debajo** (1,5–1,8 ms). GPU 2–3,6 → 0,4–0,6 ms. Draw calls de 590–1 360 a 188–455 (lo que queda es el HUD y la propia interfaz).
- **Inventario:** 1,7–2,1 → 0,8–1,1 ms, también por debajo de la sala.
- **Basura:** mapa 8,7–11,3 KB → 0,4–1,3 KB por frame, inventario 5,7–6,3 KB → 0,4–1,4 KB: lo mismo que la sala parada debajo. Lo que queda **no es del mapa**: son los ticks del juego que siguen corriendo con el mundo parado (perfil: `GiantController.Update`, `RoomLife.Critters`, `GolemLife.Gaze`, `TickBarriers`, `ThrowTick`, ~0,5 KB). No es cero; la parte del mapa sí (en el perfil solo quedan ~40 B de `EndLayer`).
- **Salas y jefes sin pantalla:** la basura baja también (G3 1,9 → 0,5 KB, jefes 2,6–2,9 → 1,3–1,6 KB por frame) por la lectura de teclas; el tiempo de frame no cambia.
- **Pausa:** igual (no se toca su dibujo; basura 7–8 → 5–6 KB por la lectura de teclas). Opciones y pausa siguen siendo candidatas a lo mismo.
- **El mundo parado:** al abrir el mapa o el inventario el reloj del juego avanza solo el frame de apertura y después `scale=0.00` (logs `mapa-despues/*.log`, no se suben).

**Mismo aspecto.** `tools/qa/mapa-pausa-manifiesto.txt`, capturas a 1920x1080 en `production/qa/evidence/mapa-pausa/` (`comparacion/`: main | rama; `comparacion-mundo-guardado/`: «antes» = mundo guardado, «después» = `-nucleoWorldLive`; `n2/`: la Sombra, roadmap 0o): mapa de zona, página Mundo e inventario, en español e inglés. (a) Main frente a la rama con el mapa de QA: 0 píxeles distintos en zona ES y Mundo EN; en las otras cambian 243–1 836 píxeles, todos dentro del cursor de pestaña y del cursor de casilla, que respiran con el reloj real (recortes comparados a ojo: es el cursor en su otra fase). (b) La rama con el mapa abierto como el jugador (`-nucleoMapPlay`, mundo guardado) frente a lo mismo con `-nucleoWorldLive` (mundo pintado cada frame): 0 píxeles distintos en 4 de 6; en las otras dos, 243–252 píxeles en el cursor de pestaña.

**No verificado:** teclado y mando reales abriendo y cerrando el mapa (probado en tests y con los pilotos), el sonido (todo silenciado), Windows y gráficas integradas, y un cambio de tamaño de ventana con el mapa abierto (el código vuelve a pintar el mundo una vez; sin probar a mano).
