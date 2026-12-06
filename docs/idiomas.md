# Idiomas (ES / EN)

Parte 1 (2026-12-03, rama `idiomas`); parte 2 (2026-12-06, rama `idiomas-2`). El título "HEART OF TELLUR" no se traduce nunca.

## Sistema

- Tablas: `Assets/Nucleo/Data/Resources/loc/es.json` y `en.json`, planas (`"clave": "texto"`), claves con puntos
  por área: `ui.pause.*`, `ui.title.*`, `hud.*`, `map.*`, `lang.name.*`.
- `Nucleo.Gameplay.LocTable` (puro, testeado): búsqueda, fallback idioma -> español -> la propia clave (un aviso por
  clave), `string.Format` invariante, lectura de placeholders y parser de JSON plano.
- `Nucleo.World.Loc` (Unity): carga las tablas, `Loc.T(key)` / `Loc.T(key, args)`, `Loc.Language`,
  `Loc.SetLanguage`, `Loc.Cycle`, evento `Loc.LanguageChanged`.
- Idioma guardado en `settings.json` en `Application.persistentDataPath` (antes no había ningún ajuste persistido).
  Primer arranque: idioma del sistema (español -> es, cualquier otro -> en). `-nucleoLang es|en` lo fuerza para una
  ejecución sin guardarlo (capturas).
- Selector: opción "Idioma: Español" / "Language: English" en la pausa (Intro, clic o A/D lo cambian); Tab en el título.
- Las pantallas actuales se redibujan cada frame con `Loc.T`, así que el cambio es inmediato; el evento queda para
  pantallas que cacheen texto.

## Añadir un texto

1. Elegir una clave con contexto (`area.pantalla.que`), p. ej. `hud.toast.saved`.
2. Añadirla a `es.json` (texto original) y a `en.json` (traducción) con los mismos placeholders `{0}`, `{1}`.
3. En el código: `Loc.T("hud.toast.saved")` o `Loc.T("ui.title.slot_stats", a, b)`. Nunca texto literal.
4. `tools/qa/run-tests.sh`: `LocTests` comprueba mismas claves, mismos placeholders, ningún valor vacío y que cada
   `Loc.T("...")` literal del código existe en es.json.
5. Captura de la pantalla en los dos idiomas (`-nucleoLang en`) y comprobar que el inglés cabe en las cajas.

## Migrado en la parte 1

Título (subtítulo, ranuras, "Nueva partida", borrar, ayuda), pausa (opciones, título, ayuda de controles), HUD
("Pulsa E para ...", verbos hablar/descansar/leer/ver las vetas, avisos "Guardado" y "Libre", "E: seguir" del
diálogo), mapa (pestañas, leyenda, controles, encabezados del progreso, "Ninguna...").

## Dos tipos de texto

- **Texto de interfaz y de juego** (`ui.*`, `hud.*`, `map.*`, `inv.*`, `veta.*`, `shop.*`, `ach.*`, `boss.*`, `say.*`,
  `prologue.*`, `final.*`, `rastro.*`, `press.*`...): en `es.json` y `en.json`, siempre por `Loc.T` / `Loc.Or`. Los JSON
  de datos que lo muestran guardan la clave con el prefijo `loc:` (`"text": "loc:prologue.v2"`) o la construyen con
  su id (`veta.<id>.name`, `shop.item.<id>.desc`, `say.key.<KEY>`, `hud.verb.<verbo>`).
- **Texto de datos** (`DataText`, `Assets/Nucleo/Scripts/Gameplay/LocTable.cs`): nombres de salas y zonas
  (`room.<id>`, `zone.<id>`), líneas de Orin (`dlg.amigo.<entrada>.<n>`, `dlg.amigo.speaker`) y el panel de poder
  nuevo (`ability.<KEY>.<campo>`). El español es el propio fichero de datos (`Zones/*.json`, `Dialogue/amigo.json`,
  `abilities.json`, que escriben los scripts de `tools/design`); `en.json` lleva la traducción. Estas claves son las
  únicas que pueden estar solo en `en.json`.

## Estado (parte 2, 2026-12-06, rama `idiomas-2`)

Todo el texto que ve el jugador sale en inglés con el idioma en inglés: título, ranuras, opciones, controles, pausa,
logros, prólogo y finales, créditos, diálogos de Orin (presentación y "Musgo" / "Moss"), carteles de sala al cambiar
de sala y de zona, nombres y subtítulos de jefes y su barra, mapa (zona, mundo, leyenda, nombres de zonas), inventario
(poderes, objetos, recuerdos, esquirlas, núcleos, ámbar, mejoras), panel de poder nuevo, aviso de piedra de corazón,
vetas, taller, red de raíces, rastros e inscripciones, avisos ("Guardado", "Libre", mensajes de jefe vencido),
rótulos del tráiler. La parte 1 (pausa, título, HUD, mapa) y el trabajo de `textos-arreglos` y `orin-musgo` ya
habían migrado casi todo; esta pasada auditó código y datos y arregló lo que quedaba:

- `mapa-progreso.json`: `how`, el nombre de AGUA y el texto de los recuerdos eran español viejo (con teclas fijas
  "Mantén K", "L o Mayús"); ahora apuntan a `loc:inv.power.*` / `loc:inv.memory.*`. La página de inventario ya
  dibujaba esas claves, así que no se veía, pero quedaba como trampa.
- `en.json`: "Q vetas" en los controles de la red de raíces; el control de Lanzar decía "to throw up"
  ({up} + {throw} *aims up*); "any more" con la ortografía británica del resto; la grieta de G1 es "the rift".
- Auditoría del código: ningún literal visible sin `Loc` (los que salían en el escáner eran comentarios, logs y
  nombres internos). Los `Biomes/*.json` tienen un `name` en español que el jugador no ve (el nombre que sale es el
  de `Zones/*.json`).

Sin pendientes conocidos. Lo que no se traduce a propósito: "HEART OF TELLUR", los créditos de terceros (nombres
y licencias, ya en inglés) y "Español" / "English" en el selector.

## Comprobaciones (LocTests)

- Mismas claves en las dos tablas (salvo las de datos), mismos marcadores `{0}` `{charge}`..., ningún valor vacío.
- Cada `Loc.T("...")` literal del código existe; cada `loc:` de los datos existe en las dos tablas; cada texto de
  datos (sala, zona, línea, poder) tiene inglés y ninguna clave sobra.
- `DataFiles_NoPlayerTextBypassesLoc`: recorre todos los JSON de `Assets/Nucleo/Data` y falla si un campo de texto
  (`name`, `desc`, `text`, `lines`, `title`, `how`...) o cualquier cadena con pinta de español no es `loc:`, una clave,
  un texto de datos con su inglés o el original de una clave traducida. Las notas van en campos `_...` o `note`;
  lo que no se ve se declara en `NotShown` con el motivo.
- `Code_PixelUiTextCalls_HaveNoLiteralWords`: ninguna llamada de texto de `PixelUi` recibe un literal con palabras.
- `English_HasNoSpanishLeft`: ni tildes, ni ñ, ni ¿¡, ni palabras como "vetas" o "grieta" en `en.json`.
- Fuente: `BitmapFontTests.Font_CoversEveryCharacterOfTheLocTablesAndGameTexts` comprueba que "Tallada" tiene cada
  carácter de las dos tablas y de los textos de datos (á é í ó ú ñ ü ¿ ¡ … — · ← → y la puntuación inglesa). La fuente
  no tiene comillas tipográficas: en inglés, apóstrofo recto `'`.

## Glosario ES → EN

Tono: Orin habla llano y cálido, frases cortas; el inglés sigue la ortografía británica (colour, mould, recognise,
any more). Los nombres de lugar son descriptivos y se traducen; "Tellur" y "Orin" no.

| Español | English | Nota |
|---|---|---|
| Heart of Tellur | Heart of Tellur | título, igual en los dos |
| Orin | Orin | el amigo; sin nombre sobre sus líneas hasta que se presenta |
| Musgo | Moss | Orin le pone el nombre por el musgo de la cabeza ("I'll call you Moss") |
| gólem / el gigante | golem / the giant | |
| Núcleo (zona, el corazón del mundo) | The Core | "núcleo del pecho" = chest core; "núcleo de guardián" = guardian core |
| veta | vein | grieta del cuerpo = crack; "Grieta nueva" = New crack |
| esquirla de memoria / losa | memory shard / tablet | |
| piedra de corazón | heart stone | |
| ámbar | amber | |
| costra / corrupción profunda | crust / deep corruption | |
| purificar / recogerse | purify / gather (yourself) | |
| Purificación profunda, Lianas, Glifos, Pisotón, Setas, Agua, Lanzar, Embestida, Trepar | Deep purification, Vines, Glyphs, Stomp, Mushrooms, Water, Throw, Ram, Climb | poderes |
| rastros / ecos / losas | traces / echoes / slabs | |
| altar de descanso / red de raíces / el taller | rest altar / root network / the workshop | |
| La Grieta | The Rift | |
| Bosque Hundido | Sunken Forest | |
| Lagos Turquesa | Turquoise Lakes | |
| Aguas muertas | Dead Waters | |
| Los Hornos del gigante | The Giant's Furnaces | |
| La Sima | The Chasm | |
| La Cornisa | The Ledge | |
| Ruinas del gigante | The Giant's Ruins | |
| El Pozo del gigante | The Giant's Well | |
| El Núcleo | The Core | |
| El Pueblo | The Village | |
| Guardián de la grieta | Rift Guardian | jefe G11 |
| Guardiana del bosque | Forest Guardian | jefe B10 |
| Serpiente de cristal | Crystal Serpent | jefe L8 |
| El Ahogado | The Drowned One | jefe M3 |
| El Capataz | The Foreman | jefe F6 |
| El Último Centinela | The Last Sentinel | jefe R9 |
| La Sombra del núcleo | Shadow of the Core | jefe N2 |
| Científico / Científica | Scientist | prólogo |

## Vídeos de comprobación

`production/qa/evidence/idiomas/ingles.mp4` y `espanol.mp4`: el mismo recorrido en los dos idiomas (título, inicio
del prólogo, Orin en el campamento con su presentación y el taller, mapa de zona y del mundo, inventario con
descripciones, panel de poder nuevo, cartel al pasar de La Cornisa a La Grieta, presentación y barra del jefe R9).
Grabados con la build de prueba, ocultos y sin sonido, `-nucleoLang en|es` y `-nucleoRecord`.

## Nombre de la app y carpeta de guardado

`productName` es ahora "Heart of Tellur" en ProjectSettings y en `NucleoBuild.ApplyPlayerSettings` (que antes lo
forzaba a "Nucleo" en cada build). La build sigue saliendo como `Builds/macOS/Heart of Tellur.app` (ejecutable
`Contents/MacOS/Nucleo`), así que build-macos.sh y tools/qa no cambian; `CFBundleName` pasa a "Heart of Tellur".
`persistentDataPath` pasa de `~/Library/Application Support/Capua Studios/Nucleo` a `.../Heart of Tellur`.
`Loc.MigrateSaveFolder` (al arrancar, antes de `TitleScreen.MigrateLegacy`) copia, nunca borra, las
`nucleo-save*.json` de la carpeta hermana "Nucleo" solo si la nueva no tiene ninguna partida. Verificado en el
reproductor de prueba el 2026-12-03: copió nucleo-save-1 y nucleo-save-3; la carpeta vieja sigue intacta.
