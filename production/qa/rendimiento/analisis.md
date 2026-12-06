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

1. **Mapa e inventario sin IMGUI por letra:** pintar el mapa en una textura o malla que solo se rehaga cuando cambia
   (sala, cursor, página), y quitar la basura por frame de su dibujo. Es lo más caro del juego ahora.
2. **Texto de PixelUi agrupado:** cada letra (y su sombra) es un draw call; agrupar el HUD en una malla por frame
   bajaría ~500 draw calls en pausa y menús.
3. **Sombras:** distancia 80 m y mapa de 2048 para una vista lateral; ajustarlas a lo que ve la cámara bajaría GPU,
   pero puede cambiar el borde de las sombras: probar con comparación antes | después.
4. **Calentar shaders** al arrancar (colección de variantes) para evitar tirones la primera vez que sale un efecto, sobre
   todo en D3D11/D3D12.
5. **Cachés de jefes y zonas:** revisar qué se queda en memoria al salir (heap 42 → 166 MB en el recorrido).
6. **Decidir** si mapa e inventario pausan el mundo (ver arriba).
7. **Windows:** icono de la aplicación (no hay ninguno: Windows mostrará el de Unity), y el exe sin firmar hará que
   SmartScreen avise al abrirlo la primera vez.

### Qué NO se ha verificado

- **No se ha ejecutado en Windows** (no hay Windows ni wine aquí): la build compila, sus shaders compilan para D3D11 y
  D3D12 sin errores y el zip está completo, nada más.
- La medida con vsync y ventana visible, la entrada con teclas reales durante los menús, el sonido (va silenciado) y el
  rendimiento real en un portátil con gráfica integrada (todo lo de arriba sobre portátiles es estimación).
