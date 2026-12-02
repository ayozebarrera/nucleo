# Música por zona y por jefe: verificación (2026-12-02)

**No se ha escuchado nada.** Todo lo de abajo son medidas sobre los WAV y líneas del log del juego (oculto y en
silencio, `-nucleoMute -nucleoAudioLog`). Que suene bien, que el cambio de fase caiga a tempo de verdad y que los
temas encajen con la zona está **sin comprobar de oído**.

## Temas
| Uso | Clip | Estado |
|---|---|---|
| Pueblo (P1–P3) | `prologue_theme` | ya existía, se mantiene |
| La Grieta (G1–G12) | `theme_grieta` | ya existía (litófono de piedra, Si menor/Re), se mantiene |
| Bosque Hundido (B1–B12) | `theme_bosque` | ya existía (kalimba, litófono de madera), se mantiene |
| Guardián de la Grieta (G11) | `boss_guardian` → `boss_guardian_2` | fase 1 existía; fase 2 nueva (taiko en cada compás, ostinato una octava arriba, litófono ámbar, coro alto disonante) |
| Guardiana del Bosque (B10) | `boss_guardiana` → `boss_guardiana_2` | nuevos: 100 BPM, Mi menor, tambores de madera, log drum, respiración grave, kalimba, motivo en menor; fase 2 añade tambor grave, shaker, cuerdas graves y campanas turquesa |

Cada pareja comparte rejilla, duración y capas de fase 1 (misma semilla), así que la fase 2 arranca en la misma
posición de reproducción (`timeSamples`) con un fundido de 0,3 s.

## WAV (tools/audio/synth/check_music.py, ver wavs.txt)
- Duración: pares iguales (60,00 s y 38,40 s; mismas muestras).
- Integrado: fase 1 −20,0 LUFS (como `theme_grieta`/`theme_bosque`), fase 2 −18,5 LUFS (1,5 dB más, a propósito).
  Pico verdadero ≤ −1,4 dBTP.
- Costura del bucle: el salto entre la última y la primera muestra es 0,13–0,34 veces el percentil 99,9 de los saltos
  normales del propio clip (igual que `title_night`, 0,34). No se distingue de la música; no se ve clic.
  La RMS de los primeros 5 ms es mayor en los temas de jefe porque el compás 1 empieza con golpe de tambor (esperado).

## En el juego (recorrido-musica.log, piloto `recorrido`)
- G1: `theme_grieta`. G11: `boss engaged` → `boss_guardian` (t=152,1); rugido de fase 2 a t≈166,5 → `boss_guardian_2`
  (t=166,8); victoria → música fuera (t=180,5) → `theme_grieta` vuelve tras 4,0 s de silencio (t=184,5).
  B1: `theme_bosque` (t=218,9). `RECORRIDO OK`.
- B10: lanzado con `-nucleoRoom B10 -nucleoPilot mirador`, pero el piloto no se acerca lo bastante a la Guardiana y la
  pelea no empieza (b10-musica.log): **la música de la Guardiana y su fase 2 no se han comprobado en el juego**, solo
  el código (mismo camino que G11) y el test de `AudioMix.BossMusicFor`.

## Datos
`Assets/Nucleo/Data/audio-mix.json`: `zoneMusic`, `roomMusic` (vacío: mezcla.md no pide silencio en salas de
descanso ni altares), `bossMusic` (G11 y B10, `phase2At` 1: en la Guardiana, la primera bajada de fase, 66 %),
fundidos y `victorySilence`.
