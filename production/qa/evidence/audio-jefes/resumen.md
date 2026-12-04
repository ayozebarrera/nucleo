# Audio de jefes: sonidos propios y música de combate (rama audio-jefes, 2026-12-04)

**Nada de esto se ha escuchado** (no se puede oír desde aquí). Todo son medidas numéricas de los WAV y registro de
eventos (`-nucleoAudioLog`) en partidas ocultas y sin sonido (`open -g -j`, `-nucleoMute`). Sin audio descargado ni de
IA generativa: todo sale de `tools/audio/synth/gen_jefes_sfx.py` y `gen_jefes_musica.py` (semillas fijas).

## 1. Sonidos propios (46 one-shots)

Medidas completas (pico, RMS, LUFS, centroide, bandas, envolvente): `medidas.md`, generada con
`analyse_sfx.py production/qa/evidence/audio-jefes/medidas.md <nombres>`. **46 de 46 OK**: sin NaN/inf, pico ≤ −1 dBFS
(el más alto −1,0: `ultimo_land`, `sombra_stomp`), 0,95–5,2 s (`sombra_defeat` se recortó de 7,7 a 5,2 s para entrar
en 0,3–6 s), RMS de −28,6 a −16,1 dBFS (dentro del rango de los sonidos que ya había, −35,4…−8,8), centroides de 49 Hz a
1,4 kHz (nada agudo ni chillón).

| Jefe / criatura | Clips | Sustituye a |
|---|---|---|
| El Último Centinela (R9) | `ultimo_shield`, `tell_ultimo_beam_low`, `tell_ultimo_beam_high`, `ultimo_beam`, `tell_ultimo_bash`, `ultimo_bash`, `tell_ultimo_leap`, `ultimo_land`, `ultimo_awaken`, `ultimo_pillars_rise` (antes nada), `ultimo_pillar_warn`, `ultimo_pillar_pulse`, `ultimo_defeat`, `ultimo_rune_out`, `ultimo_kneel` | `deep_reject`, `glyph_wake` (los dos avisos de rayo eran el mismo), `boss_shockwave`, `tell_escarabajo`, `ram`, `tell_brote`, `land_heavy`, `boss_rain_warning`, `boss_slam` |
| El Ahogado (M3) | `ahogado_sink`, `tell_ahogado_rise`, `ahogado_emerge`, `tell_ahogado_sweep`, `ahogado_sweep`, `tell_ahogado_spit`, `ahogado_spit`, `ahogado_glob`, `ahogado_phase` (antes nada), `ahogado_defeat` | `splash` (**no existía**: sonaba en silencio), `tell_escarabajo`, `tell_brote`, `tell_polilla`, `boss_slam`, `ram` |
| La Sombra del núcleo (N2) | `tell_sombra_punch`, `sombra_punch`, `tell_sombra_stomp`, `sombra_jump`, `sombra_stomp`, `tell_sombra_charge`, `sombra_charge`, `sombra_crash`, `tell_sombra_throw`, `sombra_throw`, `sombra_orb`, `tell_sombra_floor`, `sombra_floor`, `sombra_spikes`, `sombra_phase`, `sombra_defeat`, `sombra_shatter` | `tell_escarabajo`, `punch_swing`, `stomp_windup`, `jump`, `stomp_land`+`boss_slam`, `tell_brote`, `ram`, `land_heavy`, `charge_loop`, `seed_spit`, `crystal_fall`, `boss_rain_warning`, `resist` |
| Anguila / draco | `tell_anguila`, `anguila_dart` / `tell_draco`, `draco_stoop` | `tell_murcielago`, `murcielago_swoop` / `tell_polilla`, `murcielago_swoop` |

Cableado por datos (`*Sound`/`*Volume` en `centinela-jefe.json`, `ahogado.json`, `sombra.json`; `enemigos.json`).
Se mantiene a propósito `crystal_fall` cuando estallan los cristales del Centinela y del Ahogado en la derrota.

## 2. Música de combate (11 bucles, 22,05 kHz estéreo)

`check_music.py Assets/Audio/Music/boss_*.wav` (observaciones; costura = salto de la última muestra a la primera
frente al percentil 99,9 de los saltos del propio clip: < 1 = indistinguible de la música):

| Sala | Clip | Dur. (s) | LUFS int. | dBTP | Costura / p99,9 |
|---|---|---|---|---|---|
| L8 | `boss_serpiente` / `_2` | 42,67 | −20,0 / −18,5 | −2,2 / −1,0 | 0,01 / 0,54 |
| F6 | `boss_capataz` / `_2` | 35,56 | −20,0 / −18,5 | −5,3 / −3,4 | 0,05 / 0,07 |
| R9 | `boss_centinela` / `_2` | 40,00 | −20,0 / −18,5 | −4,7 / −3,3 | 0,05 / 0,30 |
| M3 | `boss_ahogado` / `_2` | 45,71 | −20,0 / −18,5 | −5,1 / −2,4 | 0,36 / 0,15 |
| N2 | `boss_sombra` / `_2` / `_3` | 38,40 | −20,0 / −18,5 / −17,0 | −5,2 / −3,4 / −2,2 | 0,20 / 0,09 / 0,10 |
| (ya había) G11, B10 | `boss_guardian`, `boss_guardiana` (+`_2`) | 60 / 38,4 | −20,0 / −18,5 | −1,4…−5,7 | 0,13…0,34 |

Sin recorte: pico verdadero ≤ −1 dBTP en todos (el normalizador limitó 0,0 dB `boss_serpiente_2`). Niveles iguales a
los de los temas de jefe que ya había. Las fases de cada jefe miden lo mismo muestra a muestra (lo comprueba
`BossAudioTests`), así el cambio de fase arranca en la misma posición. En la primera versión los subgraves de los
drones (21–31 Hz) se comían el margen y la Serpiente salía 2 dB baja: se subieron a 41–65 Hz.

## 3. Lógica y tests

`BossMusicTracker` (`Assets/Nucleo/Scripts/Gameplay/AudioMix.cs`, puro) + `audio-mix.json` `bossMusic` (con `phase3`
para La Sombra y `fallbackBossMusic`). `Assets/Tests/EditMode/BossAudioTests.cs` (10 tests): fase 3 nunca antes de la 2,
el tracker arranca en fase 1 y solo cambia cuando cambia la pista, tres fases de la Sombra, salto directo de fase,
sala sin entrada → reserva, victoria → tema de zona y fin del combate, reset; la tabla real: cada sala de jefe (las 7)
tiene temas propios que existen y fases de igual longitud; los 46 sonidos cableados existen, no son prestados y son
one-shots sanos. `tools/qa/run-tests.sh`: **616/616 OK**.

## 4. Partidas ocultas y mudas (`Builds/macOS-test`, carpeta `partidas/`)

Piloto de combate (`-nucleoPilot combate -nucleoPilotReaction 0.2 -nucleoInvulnerable -nucleoAudioLog`):

| Sala | Resultado | Música registrada (t en s) |
|---|---|---|
| L8 | victoria 146,5 s | `boss_serpiente` 1,1 → `boss_serpiente_2` 77,3 |
| F6 | victoria 20,1 s | `boss_capataz` 2,5 → `boss_capataz_2` 13,2 |
| R9 | victoria 14,1 s | `boss_centinela` 0,5 → `boss_centinela_2` 7,8 |
| M3 | victoria 17,2 s | `boss_ahogado` 1,3 → `boss_ahogado_2` 11,2 |
| N2 | victoria 19,9 s | `boss_sombra` 2,5 → `boss_sombra_2` 10,3 → `boss_sombra_3` 18,0 |

Ninguna excepción. El piloto sale en cuanto cae el jefe, así que la vuelta a la música de zona se vio en otra partida:
F6 con `-nucleoFeet 22,24 -nucleoBossKillAt 5` → `boss_capataz` al despertar, `capataz_cool` 5,4, `boss_defeat` y música
apagada 7,4, `theme_bosque` 11,4 (4 s de silencio, `victorySilence`). Sonidos nuevos registrados en esas partidas: 29 de los 46 sonaron al menos una vez (p. ej. `ultimo_pillar_pulse` ×4,
`sombra_spikes` ×7, `ahogado_emerge` ×2, `ahogado_phase` ×1, `sombra_defeat` ×1). No salieron, porque el piloto no
los provocó o salió antes: los avisos y el rayo del Centinela (`tell_ultimo_beam_low/high`, `ultimo_beam`),
`ultimo_shield`, `tell_ultimo_leap`, `ultimo_land`, `ultimo_kneel`, el escupitajo del Ahogado (`tell_ahogado_spit`,
`ahogado_spit`, `ahogado_glob`), `tell_sombra_charge`, `sombra_charge`, `sombra_crash`, y anguila y draco (no se
jugaron). Están en el mismo punto del código que antes tocaba el sonido prestado y `BossAudioTests` comprueba que
existen y están cableados. G11 y B10: el piloto no los despierta ("no-despierta"), su música no ha cambiado.

## 5. Pase (`tools/qa/pase.sh --out Builds/pase-audio-jefes`)

Todo OK: lint de salas, tests, build, galerías, comparación, recorrido G1 → B1 (llegada t=218, 5 golpes en G11, como
antes) y prólogo. La comparación antes | después solo difiere en el mapa (1,6 %) y G11 (0,5 %): la build "antes" es la
de main del 3 dic 19:55, anterior al último cambio del mapa en main; esta rama no toca nada visual (es solo audio).

## Sin comprobar

- Cómo suena nada de esto: ni timbre, ni mezcla con la música, ni si los avisos se distinguen al oído.
- Si la música de cada jefe "encaja" con la de su zona: hoy Lagos, Hornos, Ruinas y Aguas muertas usan `theme_bosque`
  (no tienen tema de zona propio); el Núcleo usa `theme_grieta`.
- El tamaño: `Assets/Audio` pasa de ~56 MB a ~105 MB en el repositorio (11 bucles de 35–46 s). Unity los comprime al
  importar; si pesa demasiado, acortar los bucles a 16 compases más cortos o bajar a mono la fase 1.
