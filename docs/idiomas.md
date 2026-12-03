# Idiomas (ES / EN)

Estado tras la parte 1 (2026-12-03, rama `idiomas`). El título "HEART OF TELLUR" no se traduce nunca.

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

## Pendiente (parte 2)

Diálogos, frases de aldeanos y PNJ, nombres de salas y zonas (salen en el título y el mapa en español), descripciones
de poderes y objetos (lista del progreso del mapa, `MapScreen.Abilities` y `Memories`, `AbilityPanel`,
`HeartStoneToast`, `VetaScreen`), cinemáticas (prólogo) y el cartel de cambio de zona.

Recuento aproximado de literales con texto (heurística: cadenas con palabras y espacios, sin comentarios ni logs;
incluye algunas que no ve el jugador, como mensajes de error o nombres internos):

    C#:
      Assets/Nucleo/Scripts/Audio/NucleoAudio.cs: ~16
      Assets/Nucleo/Scripts/Gameplay/AudioMix.cs: ~5
      Assets/Nucleo/Scripts/Gameplay/Camp.cs: ~7
      Assets/Nucleo/Scripts/Gameplay/EnemyLogic.cs: ~7
      Assets/Nucleo/Scripts/Gameplay/ForestGuardianConfig.cs: ~4
      Assets/Nucleo/Scripts/Gameplay/GuardianConfig.cs: ~7
      Assets/Nucleo/Scripts/Gameplay/HeartStones.cs: ~6
      Assets/Nucleo/Scripts/Gameplay/HumanProfile.cs: ~20
      Assets/Nucleo/Scripts/Gameplay/LocTable.cs: ~4
      Assets/Nucleo/Scripts/Gameplay/StompLogic.cs: ~11
      Assets/Nucleo/Scripts/Gameplay/StoryScene.cs: ~3
      Assets/Nucleo/Scripts/Gameplay/Vetas.cs: ~30
      Assets/Nucleo/Scripts/Gameplay/VillagerLogic.cs: ~7
      Assets/Nucleo/Scripts/Gameplay/ZoneModel.cs: ~3
      Assets/Nucleo/Scripts/Movement/MovementPrototypeScene.cs: ~5
      Assets/Nucleo/Scripts/VisualTest/VisualTestScene.cs: ~6
      Assets/Nucleo/Scripts/World/Biome.cs: ~8
      Assets/Nucleo/Scripts/World/CampSet.cs: ~5
      Assets/Nucleo/Scripts/World/GlyphArt.cs: ~3
      Assets/Nucleo/Scripts/World/HeartStoneToast.cs: ~3
      Assets/Nucleo/Scripts/World/MapScreen.cs: ~10
      Assets/Nucleo/Scripts/World/PixelUi.cs: ~15
      Assets/Nucleo/Scripts/World/Prologue.cs: ~6
      Assets/Nucleo/Scripts/World/PrologueSets.cs: ~26
      Assets/Nucleo/Scripts/World/PrologueStory.cs: ~11
      Assets/Nucleo/Scripts/World/RoomDecor.cs: ~5
      Assets/Nucleo/Scripts/World/RoomDressing.cs: ~15
      Assets/Nucleo/Scripts/World/RoomEntities.cs: ~6
      Assets/Nucleo/Scripts/World/RoomView.cs: ~3
      Assets/Nucleo/Scripts/World/TitleScreen.cs: ~3
      Assets/Nucleo/Scripts/World/TownLife.cs: ~6
      Assets/Nucleo/Scripts/World/Villager.cs: ~4
      Assets/Nucleo/Scripts/World/ZoneGame.cs: ~56
    JSON:
      Assets/Nucleo/Data/Biomes/bosque.json: ~22
      Assets/Nucleo/Data/Biomes/grieta.json: ~22
      Assets/Nucleo/Data/Biomes/pueblo.json: ~100
      Assets/Nucleo/Data/Dialogue/amigo.json: ~35
      Assets/Nucleo/Data/Zones/bosque.json: ~14
      Assets/Nucleo/Data/Zones/grieta.json: ~13
      Assets/Nucleo/Data/Zones/pueblo.json: ~4
      Assets/Nucleo/Data/abilities.json: ~14
      Assets/Nucleo/Data/campamento.json: ~29
      Assets/Nucleo/Data/prologo-escena.json: ~29
      Assets/Nucleo/Data/vetas.json: ~38

## Nombre de la app y carpeta de guardado

`productName` es ahora "Heart of Tellur" en ProjectSettings y en `NucleoBuild.ApplyPlayerSettings` (que antes lo
forzaba a "Nucleo" en cada build). La build sigue saliendo como `Builds/macOS/Nucleo.app` (ejecutable
`Contents/MacOS/Nucleo`), así que build-macos.sh y tools/qa no cambian; `CFBundleName` pasa a "Heart of Tellur".
`persistentDataPath` pasa de `~/Library/Application Support/Capua Studios/Nucleo` a `.../Heart of Tellur`.
`Loc.MigrateSaveFolder` (al arrancar, antes de `TitleScreen.MigrateLegacy`) copia, nunca borra, las
`nucleo-save*.json` de la carpeta hermana "Nucleo" solo si la nueva no tiene ninguna partida. Verificado en el
reproductor de prueba el 2026-12-03: copió nucleo-save-1 y nucleo-save-3; la carpeta vieja sigue intacta.
