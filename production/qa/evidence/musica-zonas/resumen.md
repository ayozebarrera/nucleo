# Música de exploración por zona (rama musica-zonas, 2026-12-04)

**Nada de esto se ha escuchado** (no se puede oír desde aquí): solo medidas de los WAV y registro de eventos
(`-nucleoAudioLog`) en partidas ocultas y mudas (`open -g -j`, `-nucleoMute`). Todo sintetizado por código
(`tools/audio/synth/gen_zonas_musica.py`, semillas fijas), sin muestras ni IA generativa.

## Qué faltaba
Lagos, Hornos, Ruinas y Aguas muertas sonaban con `theme_bosque`; La Sima, El Núcleo y El Pozo (bioma `nucleo`) con
`theme_grieta` (por defecto); La Cornisa con `prologue_theme` (el del pueblo y el título). Siete temas nuevos:
`theme_lagos`, `theme_hornos`, `theme_ruinas`, `theme_aguas`, `theme_sima`, `theme_cornisa`, `theme_nucleo` (este
lo comparten Núcleo y Pozo, que usan el mismo bioma). Carácter de cada uno: `tools/audio/README.md`. Todos sobre el
motivo (5, 2', 1', 6) con su respuesta, misma paleta y estructura que `theme_grieta`/`theme_bosque`.

Asignación: `Assets/Nucleo/Data/audio-mix.json` `zoneMusic` y el campo `music` de `Biomes/*.json` (coinciden).

## Medidas (`check_music.py`, completas en `medidas.md`)
| Clip | Dur. (s) | LUFS int. | dBTP | Costura / p99,9 |
|---|---|---|---|---|
| `theme_lagos` | 34,29 | −20,0 | −5,9 | 0,06 |
| `theme_hornos` | 36,00 | −20,0 | −4,3 | 0,16 |
| `theme_ruinas` | 37,89 | −20,0 | −5,8 | 0,05 |
| `theme_aguas` | 41,14 | −20,0 | −5,1 | 0,10 |
| `theme_sima` | 34,29 | −20,0 | −5,7 | 0,02 |
| `theme_cornisa` | 33,88 | −20,0 | −6,8 | 0,17 |
| `theme_nucleo` | 36,00 | −20,0 | −2,8 | 0,14 |
Sin recorte (pico verdadero ≤ −2,8 dBTP), mismo nivel que `theme_grieta`/`theme_bosque`, costura dentro de los saltos
normales de la propia música (< 1). En la primera versión `theme_aguas` salía limitada 6 dB: los lechos de ruido marrón
llevaban deriva infrasónica (< 20 Hz, distinta en cada canal) que se comía el margen; ahora todo pasa por un paso alto
circular a 30 Hz y el lecho de la ciénaga está más bajo.

## Tamaño
12 compases por tema (no 16): 33,9–41,1 s, 22,05 kHz estéreo, +22 MB en total. `Assets/Audio` pasa de ~105 a ~127 MB
en el repositorio (WAV). En la build, la música ya se importaba en Vorbis (calidad 1,0); ahora toda la música (26
clips) va a calidad 0,7, que en Vorbis no suele dar pérdida apreciable (sin escuchar). Load Type sin tocar
(Decompress On Load): pasar la música a Compressed In Memory ahorraría RAM, queda propuesto.

## Tests
`Assets/Tests/EditMode/ZoneMusicTests.cs` (3): cada zona (por su bioma) tiene un tema propio, que existe, no es de jefe
ni prestado de otra zona, y el bioma coincide con `audio-mix.json`; tras vencer a cada uno de los 7 jefes vuelve el tema
de su zona (nunca `theme_bosque` fuera del Bosque); los 7 temas son bucles estéreo de 30–45 s sin recorte, con costura
limpia, importados en Vorbis 0,7. `tools/qa/run-tests.sh`: **619/619 OK**.

## Partidas ocultas y mudas (`partidas/`, build `Builds/macOS-test`)
- Entrada en zona (`-nucleoRoom`): L1 `theme_lagos`, F1 `theme_hornos`, R1 `theme_ruinas`, M0 `theme_aguas`, S1
  `theme_sima`, K1 `theme_cornisa`, N1 y H1 `theme_nucleo`. Sin excepciones.
- Vuelta tras jefe (`-nucleoBossKillAt 5`): M3 `boss_ahogado` → apagada 7,6 s → `theme_aguas` 11,6 s; L8
  `boss_serpiente` → apagada 6,8 s → `theme_lagos` 10,8 s. F6 no despertó al Capataz en esta partida (sonó
  `theme_hornos`); la vuelta de F6 y del resto la cubre el test con la tabla real.

## Pase (`tools/qa/pase.sh --out Builds/pase-musica-zonas`)
Todo OK: lint de salas, tests, build, galerías, comparación, recorrido G1 → B1 (llegada t=218, 5 golpes en G11, como
antes) y prólogo (G1 t=122,5). La comparación solo difiere 0,0–0,5 % (mapa 1,6 %, igual que en el pase anterior, por
la build "antes" de main más vieja); la rama no toca nada visual.

## Sin comprobar
Cómo suena: timbre, si el carácter de cada zona se reconoce al oído, si el bucle de ~35 s cansa, y si Vorbis 0,7 se nota.
