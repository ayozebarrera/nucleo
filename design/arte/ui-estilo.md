# Estilo de interfaz (marca de Nucleo)

Decisión del desarrollador (2026-12-02): el juego tiene que tener una marca, un estilo y una consistencia. **Toda**
pantalla, menú, HUD, aviso o diálogo usa el mismo kit; nada se dibuja con la fuente o las cajas por defecto de Unity.

## Reglas

1. **Un solo kit:** `Assets/Nucleo/Scripts/World/PixelUi.cs`. Prohibido `GUIStyle`, `GUI.skin`, `GUI.Label`,
   `GUI.Box` y `GUI.DrawTexture` con colores sueltos en pantallas del juego. Si falta algo (un icono, un marco), se
   añade al kit y se reutiliza.
2. **Rejilla de píxel:** todo se dibuja entre `PixelUi.Begin()` y `PixelUi.End()`, en la rejilla 640x360 del juego a
   escala entera. Un píxel de UI es un píxel del juego.
3. **Materiales:** piedra cincelada con grietas ámbar.
   - `Frame.Panel` para paneles grandes (pausa, vetas, mapa, título).
   - `Frame.Slab` / `Frame.SlabLit` para opciones y ranuras; la elegida lleva `SlabLit` y el cursor de cristal.
   - `Frame.Plaque` para avisos pequeños (HUD, "Pulsa E…", "Guardado").
4. **Tipografía:** la fuente bitmap del kit, la **Tallada** (elegida por el desarrollador el 2026-12-04 entre tres
   direcciones; comparativa en `production/qa/evidence/tipografia/index.html`). Inspirada en los glifos de las losas:
   curvas cortadas en sesgo arriba a la izquierda y abajo a la derecha, pies en cuña, mayúsculas de 8 filas y
   minúsculas de 6 en la misma celda de 11 (`PixelUi.LineHeight`; fila 8 = línea base). Cada letra está dibujada a mano
   en `Assets/Nucleo/Data/Resources/font.txt` (formato en su cabecera; tildes como marcas compuestas) y PixelUi la
   carga siempre; no hay otra fuente. Una letra nueva se añade ahí en el mismo estilo; `BitmapFontTests` falla si un
   carácter de las tablas `loc` o de los datos del juego no está, y `tools/qa/fuente.py` saca la hoja de muestra
   (`hoja`), lo que falta (`cobertura`) y los anchos frente a la 5x7 anterior (`anchos`: ninguna letra es más ancha,
   así que ningún texto maquetado crece). Escala 1 para texto normal, escala 2 para títulos de panel, escala mayor
   solo para el título del juego y el cambio de zona.
5. **Paleta del kit**, sin colores inventados por pantalla:
   - `Bone` para el texto;
   - `Dim` para la ayuda de controles;
   - `Amber` / `AmberLight` para títulos y selección;
   - `Teal` para estado activo ("puesta", sala actual);
   - `Danger` solo para peligro;
   - `Ink` para las líneas talladas.
6. **Marcas pequeñas del kit** (se leen al zoom real, de un vistazo):
   - Corazón en formación (`PixelUi.HeartPart`): mismo tamaño y contorno que un corazón; el hueco va en `Ink` (más oscuro que un corazón perdido, sin grieta) y se llena desde abajo en ámbar liso hasta un nivel por piedra, con una línea clara de 1 px en la superficie.
   - Pasadizo del mapa (`PixelUi.Passage`): rombo hueco de 7x7 px en `Bone`, pared de 2 px, con contorno y centro en `Ink`; en la leyenda el texto empieza 1 px más a la derecha que tras una muestra de bloqueo.
7. **Composición:**
   - El título del panel va en ámbar, centrado, con una línea tallada debajo y un cristal en el centro.
   - La ayuda de controles va en `Dim`, centrada bajo el panel.
   - El mundo sigue viéndose detrás, oscurecido.
8. **Tamaño de los mensajes:** los avisos son pequeños (placa). Lo grande se reserva al título y al cambio de zona.
9. **Verificación:** cada pantalla nueva o tocada lleva una captura retenida en `production/qa/evidence/` y se compara
   con la pausa (`PauseMenu.cs`), que es la pantalla de referencia.

## Piezas de la marca (2026-12-04)

Todo lo que sigue se dibuja con el kit; ninguna pantalla define marcos, colores ni iconos propios.

10. **Dibujos en datos:** los iconos y piezas de la interfaz son píxel a píxel, escritos a mano como texto en
    `Assets/Nucleo/Data/Resources/ui-sprites.txt` (una paleta de un carácter por color y un dibujo por nombre; el
    formato está en la cabecera del archivo). `SpriteSheet` los lee y `PixelUi.Icon` los dibuja. Un icono nuevo se
    añade ahí, con la paleta del archivo y la marca `outline` (contorno `Ink` de 1 px); nunca como textura suelta.
11. **HUD de vida** (`HudLife`): una sola pieza, sin panel detrás, arriba a la izquierda.
    - El núcleo del gólem es una vasija redonda en un aro de piedra con musgo; se llena con la carga del núcleo.
    - Del aro sale un brazo de piedra hacia la derecha; cada corazón va engastado en su montura sobre el brazo. Un
      corazón perdido deja la montura oscura y agrietada. El corazón en formación va el último.
    - El ámbar (gota y número con contorno) cuelga bajo el brazo, junto a la vasija. Sin placa.
    - Al recibir un golpe la pieza tiembla 0,32 s y el corazón perdido se ve pálido un instante; al recuperar un
      corazón lo cruza un destello. El último corazón late.
    - Todas las partes llevan contorno `Ink` para leerse sobre cualquier bioma. No se dibuja con el mapa abierto.
12. **Barra de jefe** (`BossBar`): la misma para todos los jefes; se dibuja desde `IZoneBoss` (vida, en combate,
    derrotado), así que un jefe nuevo no tiene que hacer nada.
    - Marco de piedra con musgo y dos remates con una gema ámbar; dentro, un cristal de corrupción violeta que se
      vacía hacia la izquierda y se agrieta según baja la vida.
    - El daño reciente queda un momento en un tono pálido y luego se escurre; el golpe da un destello corto.
    - Una muesca de piedra marca cada cambio de fase; se apaga al cruzarla. Los umbrales van por sala en
      `Assets/Nucleo/Data/Resources/barra-jefe.json` (por defecto, una al 50 %).
    - El nombre va encima, con contorno, entre dos cristales de corrupción. Al caer el jefe la barra se parte en dos y
      cae.
13. **Losetas de icono** (`PixelUi.Tile`, `PixelUi.TileCursor`): un objeto, una loseta.
    - 26 px para objetos, 22 px para las grietas y los guardianes, 44 px en el taller (icono a escala 2).
    - Lo que aún no se tiene es su silueta tallada en oscuro (`Icon(..., locked: true)`), sin nombre.
    - La elegida lleva la loseta encendida y las cuatro esquinas ámbar del cursor. El texto (nombre y una o dos
      líneas) solo aparece para la elegida, en la columna o la placa de descripción.
    - Los niveles se cuentan con puntos (`PixelUi.Pip`) bajo la loseta; el precio va debajo, con la gota de ámbar o el
      cristal de núcleo. Escala 2 solo para enseñar un único objeto (el elegido, el taller).
14. **Inventario** (`InventoryPage`, tercera pestaña del mapa): a la izquierda el gólem con sus grietas en arco, los
    nudillos, la coraza, el ámbar y los núcleos. El gólem es el mismo que se juega: su dibujo (`golem`) se hornea del
    modelo real con `tools/art/golem-retrato.sh` (de pie en tres cuartos, musgo en la cabeza y los hombros, la piedra
    con la paleta del juego, la luz ámbar en sus grietas, contorno `Ink`), y se vuelve a hornear si cambia el modelo.
    El mapa `golem_cracks` marca en su cuerpo la grieta de cada ranura del arco: una veta puesta brilla en ella, una
    grieta abierta espera oscura con una brasa, una cerrada está sellada; la ranura elegida se une a su grieta con un
    hilo de puntos de luz; en el centro los poderes, los objetos, la losa de la memoria (se
    recompone trozo a trozo con las esquirlas), los recuerdos, el corazón en formación y los guardianes; a la derecha
    la descripción. El porcentaje va pequeño, abajo a la derecha.
15. **Mapa** (Zona y Mundo): el mapa va tallado en un lecho de piedra oscura hundido (`PixelUi.Well`), no sobre negro
    liso. Las salas son bloques de piedra con sombra, canto claro arriba y a la izquierda y canto oscuro abajo y a la
    derecha. Las marcas son iconos del archivo de dibujos: `map_rest` (descanso), `map_guardian` (guardián en pie),
    `map_golem` (el gólem). Los colores de zona y de bloqueo no cambian.
16. **Textos:** todo texto de interfaz sale de `Loc.T` (`Resources/loc/es.json` y `en.json`); los nombres que vienen de
    datos (vetas, objetos del taller) usan `Loc.Or` con el dato como reserva. Los textos de datos con id (salas y
    jefes, zonas, diálogo del amigo, panel de poder nuevo) tienen el español en el propio dato y el inglés en `en.json`
    con claves `room.`, `zone.`, `dlg.`, `ability.` (`DataText`; `LocTests` falla si falta una). Las escenas contadas
    (prólogo, final, créditos) usan `loc:clave` en su json.
17. **Nombre de sala** (al entrar): sin placa, escala 2 en `Bone` con el contorno `Ink` y la sombra de píxel del kit
    (`PixelUi.TextOutlinedCentered`), para leerse sobre fondos claros (claro de setas, cielo de los lagos).
18. **Opciones** (`OptionsScreen`, desde la pausa y desde el título): panel de la pausa con una losa por opción,
    cada una con su icono (`opt_*` en el archivo de dibujos). Los volúmenes son diez cristales ámbar (`opt_gem_on` /
    `opt_gem_off`) entre flechas; pantalla y sacudida son dos losetas de icono, la vigente encendida; el idioma va
    entre flechas. Solo la opción elegida se nombra, bajo las losas. Se guarda en `settings.json` (`GameSettings`) y
    se aplica al momento; `-nucleoMute` manda sobre los volúmenes.
19. **Controles** (`ControlsScreen`, desde la losa de Controles de Opciones): el mismo panel; arriba dos losetas de
    icono (teclado, mando), debajo una losa por acción en dos columnas con su icono (`ctl_*`, o el del poder para
    purificar, embestida y lanzar) y la tecla en ámbar sobre una placa; "Restablecer" y "Volver" al pie. Solo la acción
    elegida se nombra, bajo las losas. Una tecla repetida pone las dos placas en `Danger` y la línea de abajo ofrece
    intercambiarlas. Toda tecla que se nombra en pantalla sale de `ControlKeys` (fichas `{jump}`, `{charge}`… en los
    textos), nunca escrita a mano.
20. **Logros** (`AchievementsScreen` en el título, `AchievementToast` en partida; `design/sistemas/logros.md`): la
    pantalla es el panel de la pausa con una sola rejilla de losetas de icono (sin grupos ni encabezados) y el elegido a la derecha como en el
    inventario (icono a escala 2, nombre, descripción, progreso "12 / 20"); los ocultos sin conseguir son una piedra
    con "?" (`ach_hidden`). El aviso es una placa (`Frame.Plaque`) arriba a la derecha con el icono en su loseta,
    "Logro conseguido" en `Dim` y el nombre en `AmberLight`; entra y sale deslizándose, ~3 s, sin tapar el HUD.
