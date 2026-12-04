# Sonidos propios del murciélago, la escoria, el centinela, la Serpiente y el Capataz

**Nada de esto se ha escuchado** (no se puede oír desde aquí). Todo es medida numérica de los WAV y registro de eventos en partidas ocultas y sin sonido.

Recetas: `tools/audio/synth/gen_criaturas.py` (registradas en `build.py`, `tools/audio/build.sh murcielago escoria centinela serpiente capataz`). Medidas: `tools/audio/.venv/bin/python tools/audio/synth/analyse_sfx.py <salida> <nombres…>` (tabla completa con bandas en `medidas.md`). Test: `Assets/Tests/EditMode/CreatureSoundTests.cs`.

Referencia (los 76 one-shots ya existentes): RMS de -35.4 a -8.8 dBFS; máxima parte de energía por encima de 5 kHz 68.3 %.

Todas: receta sin NaN/inf, pico ≤ −1 dBFS, 0,3–6 s, RMS dentro del rango existente, energía por encima de 5 kHz ≤ la del sonido existente más brillante; además todas pasan por un paso bajo suave (4,5–7 kHz) y un paso alto a 35 Hz.

| Clip | Criatura | Campo | Qué es | Dur. (s) | Pico (dBFS) | RMS (dBFS) | Centroide (Hz) | Banda dominante | Veces en las partidas |
|---|---|---|---|---|---|---|---|---|---|
| `tell_murcielago` | murciélago | telegraphSound | Despierta: 3 aleteos de cuero que aceleran (9→18 Hz, banda 300–2500 Hz) y 2 chillidos redondos (1,65 y 1,85 kHz) | 1.19 | -6.0 | -24.8 | 1156 | medio 500-2k | 4 |
| `murcielago_swoop` | murciélago | attackSound | Picado: whoosh grave que sube y baja (200–2400 Hz) con aleteos al inicio | 1.26 | -9.1 | -26.1 | 1566 | medio 500-2k | 3 |
| `tell_escoria` | escoria | telegraphSound | Se calienta: siseo 0,9–4,2 kHz y crepitar que crecen, burbujeo de escoria a 70–95 Hz | 1.50 | -8.3 | -24.1 | 648 | grave 120-500 | 5 |
| `escoria_hop` | escoria | attackSound | Salto: despegue húmedo (gloop 70→180 Hz y chasquido pegajoso) y empuje de aire | 0.85 | -7.7 | -21.5 | 174 | grave 120-500 | 4 |
| `escoria_land` | escoria / Capataz | landSound / slagLandSound | Aterrizaje: golpe húmedo grave, salpicadura de goterones y chisporroteo que decae | 1.03 | -3.3 | -21.0 | 321 | sub <120 | 7 |
| `escoria_embers` | escoria | emberSound | Brasas: crepitar escaso y tics de escoria enfriándose sobre un zumbido de 62 Hz, 1,6 s (lo que arde la mancha) | 1.76 | -7.7 | -28.0 | 576 | sub <120 | 4 |
| `centinela_turn` | centinela | turnSound | Giro: rechinar de piedra con trinquete (16 dientes/s) y zumbido de servo 70→95 Hz, asiento al final | 1.41 | -10.5 | -24.8 | 250 | sub <120 | 1 |
| `tell_centinela` | centinela | telegraphSound | Lente rúnica cargando: zumbido cálido que sube una quinta (Re2→La2) con brillo turquesa suave y crujido de la pierna | 1.47 | -10.3 | -24.0 | 161 | sub <120 | 4 |
| `centinela_kick` | centinela | attackSound | Patada: barrido corto y golpe sordo de piedra (boom 70→38 Hz) | 1.03 | -2.0 | -18.7 | 114 | sub <120 | 4 |
| `centinela_tink` | centinela | deflectSound | Puño que rebota en el frente: "tink" apagado (modos 860/1310/2150 Hz amortiguados), sin campaneo | 0.78 | -1.7 | -21.3 | 633 | medio 500-2k | 0 |
| `tell_serpiente` | Serpiente | tellSound | Aviso de cualquier ataque: placas de cristal que tabletean cada vez más rápido sobre un oleaje grave | 1.49 | -8.0 | -25.6 | 1229 | medio 500-2k | 9 |
| `serpiente_dive` | Serpiente | diveSound (salto 0,9; chapuzones 0,5) | Rompe el agua: zambullida grave (boom 75→35 Hz), rocío de gotas y retumbo bajo el lago | 2.02 | -3.8 | -20.7 | 227 | sub <120 | 13 |
| `serpiente_sweep` | Serpiente | sweepSound | Barrido: whoosh ancho y campanilla de cristal que cae La5–Fa5–Re5–La4 con sombra magenta desafinada | 1.65 | -8.2 | -23.6 | 875 | medio 500-2k | 3 |
| `serpiente_spit` | Serpiente | spitSound | Escupitajo: pop húmedo de garganta, ping de cristal (Re6) y zumbido que se aleja | 0.90 | -4.3 | -22.6 | 591 | grave 120-500 | 9 |
| `capataz_raise` | Capataz | raiseSound | Alza el martillo: rugido áspero grave (62→80 Hz, 14 armónicos) y crujido de brazos | 1.72 | -7.1 | -21.0 | 171 | sub <120 | 6 |
| `capataz_slam` | Capataz | slamSound | Martillazo: boom enorme 55→24 Hz, golpe sordo de yunque (310/520/845 Hz), salpicadura y siseo de escoria. Propio (boss_slam es del Guardián y no tiene la escoria) | 2.47 | -1.2 | -17.6 | 82 | sub <120 | 5 |
| `capataz_shockwave` | Capataz | shockSound (+0,12 s) | Ondas de escoria: retumbo que rueda con crepitar fundido encima | 2.17 | -5.3 | -23.6 | 802 | medio 500-2k | 5 |
| `capataz_scrape` | Capataz | scrapeSound | Antes de embestir: dos raspados del pie de basalto hacia atrás y un resoplido | 1.46 | -6.5 | -24.1 | 548 | grave 120-500 | 5 |
| `capataz_slag_whistle` | Capataz | slagWarnSound | Lluvia de escoria: tres silbidos graves que caen (1,0–1,25 kHz → −45 %) sobre retumbo del techo | 2.07 | -9.6 | -23.9 | 649 | medio 500-2k | 1 |
| `capataz_cool` | Capataz | coolSound (+0,4 s) | Derrota: siseo de vapor largo que baja y se apaga, tics y grietas de piedra que se enfría, asiento grave | 3.64 | -6.1 | -24.2 | 1184 | sub <120 | 1 |

Envolventes (ataque hasta el máximo y caída a −20 dB) y reparto por bandas: ver `medidas.md`.

## Partidas ocultas y sin sonido (`-nucleoMute -nucleoAudioLog`, `Builds/macOS-test`)

Carpetas con capturas y `player.log`: `capataz-slam` (F6, slam), `capataz-charge` (F6, charge), `capataz-fase2-derrota` (F6, vida 40 y derrota a los 9 s), `serpiente-dive`, `serpiente-sweep` (desde la repisa 23,15), `serpiente-spit` (L8), `murcielago` (S2), `escoria` (F2), `centinela` (R2). Ninguna excepción en ningún `player.log`. Cada clip nuevo aparece en el registro en su evento (columna de la tabla).

Se siguen reutilizando a propósito: `ram` al empezar la embestida del Capataz (el raspado es su aviso), `land_heavy` cuando la cabeza de la Serpiente golpea la repisa y en el choque del Capataz contra la pared, `boss_slam` en el golpe de derrota de ambos jefes y `crystal_fall` cuando estallan sus cristales (son cristal) y al romperse los fragmentos escupidos.

`centinela_tink` sale 0 veces porque en las partidas nadie golpea (son capturas sin piloto): el campo `deflectSound` lo comprueba `CreatureSoundTests` y lo reproduce el mismo `OnDeflect` que antes tocaba `deep_reject`.
