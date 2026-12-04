# Audio de Nucleo (sintetizado por código)

Todo el sonido del juego se genera con Python + numpy: sin muestras grabadas y sin IA generativa (regla del proyecto).
El sintetizador es una adaptación del de The Pilgrim's Penance (`tools/audio-staging/synth`): `dsp.py` está copiado y
ajustado (44,1 kHz, WAV de 16 bits, K-weighting evaluado a 48 kHz); las recetas (`gen_*.py`) son nuevas para el tono de
Nucleo: una cueva de musgo turquesa, tranquila y bonita, un gigante de piedra, y la corrupción como una capa magenta
antinatural (vidriosa, inarmónica, desafinada).

## Regenerar (un comando)

```sh
tools/audio/build.sh                 # todo (crea tools/audio/.venv con numpy la primera vez)
tools/audio/build.sh step drip       # solo los clips cuyo nombre contiene alguna de esas palabras
```

Tarda ~30 s. Escribe en `Assets/Audio/` y al final imprime el tamaño total (ahora **~129 MB**, sobre todo música; en la build ~15,5 MB en Vorbis). Las semillas son fijas:
cada ejecución produce los mismos ficheros.

| Carpeta | Formato |
|---|---|
| `Sfx/`, `Voice/` | WAV 44,1 kHz, 16 bits, mono |
| `Music/` | WAV 22,05 kHz, 16 bits, estéreo, bucle sin costura de 60 s |
| `Ambience/` | WAV 22,05 kHz, 16 bits, mono, bucle sin costura |

Música y ambiente se renderizan a 44,1 kHz y se bajan a 22,05 kHz con un paso bajo circular (la costura del bucle se
conserva exacta): a 44,1 kHz estéreo el conjunto pasaría de ~45 MB. No se usa Ogg: el codificador Vorbis de libsndfile
se colgaba en esta máquina. Cada clip se normaliza en sonoridad (BS.1770: máximo momentáneo en los one-shots, integrado
en los bucles), pico real ≤ −1 dBTP.

Ficheros: `build.sh` (entrada), `synth/build.py` (lista de clips, objetivos de sonoridad, escritura), `synth/dsp.py`
(filtros, envolventes, modelos modales, reverb, sonoridad), `synth/gen_sfx.py`, `synth/gen_voice.py`,
`synth/gen_music.py` (música y ambientes); recetas añadidas después: `gen_new.py`, `gen_bosses.py`, `gen_criaturas.py`, `gen_jefes_sfx.py`, `gen_jefes_musica.py`, `gen_zonas_musica.py`, `gen_agua_sfx.py`.

## El motivo

El tema del juego son cuatro notas: **La4 – Mi5 – Re5 – Si4** en Re mayor (grados 5, 2', 1', 6), ritmo negra, negra,
blanca, larga. El salto hacia arriba es el esfuerzo, el paso abajo la calma y el 6 final una pregunta abierta:
melancólico pero esperanzado. La "respuesta" termina en Fa#5. Aparece en `theme_grieta`, retorcido en `boss_guardian`
(La – Mib – Re – Sib: tritono y sexta menor), solo y lento en `prologue_theme`, y como firma corta en `altar_pickup` y
`boss_defeat`.

## Lista de ficheros

**Sfx** (`Assets/Audio/Sfx/`)

| Clip | Dur. | Qué es |
|---|---|---|
| `step_stone_1..3` | ~0,9 s | Paso pesado de piedra: golpe grave que cae de tono, grava y piedrecitas |
| `jump` | 0,9 s | Impulso del gigante: roce de piedra y empuje de aire |
| `land` | 1,0 s | Aterrizaje normal |
| `land_heavy` | 2,1 s | Aterrizaje de una caída larga: boom grave y escombros |
| `punch_swing` | 1,0 s | Puño por el aire (whoosh grave y ancho) |
| `punch_hit` | 0,85 s | Puñetazo que conecta |
| `wall_break` | 2,3 s | Pared rota: crujido, boom y cascada de escombros |
| `ram` | 1,3 s | Embestida: retumbo que raspa bajo una ráfaga que sube |
| `charge_loop` | 1,0 s, bucle | Zumbido que sube sin fin (glissando de Shepard) sobre un dron: carga del golpe |
| `purify_slam` | 3,8 s | Impacto profundo + barrido brillante de campanas en Re mayor (vuelve el color) |
| `crust_dissolve` | 1,7 s | Costra magenta que se disuelve: chisporroteo vidrioso y tono desafinado que cae |
| `resist` | 0,66 s | Golpe sordo cuando algo no cede (sin palabras) |
| `climb_1..2` | ~0,7 s | Manos en lianas: hojas y tallos |
| `hurt` | 1,3 s | El gigante recibe un golpe: impacto, grieta, gemido de piedra |
| `death` | 4,0 s | El gigante se desmorona |
| `rest` | 6,1 s | Se acurruca en piedra y conecta con el planeta: asentamiento grave + crecida cálida en Re mayor |
| `altar_pickup` | 4,3 s | Habilidad nueva: el motivo en litófono y campanilla, resuelve en acorde brillante |
| `hatch_break` | 1,8 s | Trampilla que cede bajo un golpe |
| `boss_slam` | 2,5 s | Golpe del Guardián |
| `boss_shockwave` | 2,1 s | Onda de choque que rueda por el suelo |
| `boss_rain_warning` | 1,9 s | Aviso de lluvia de cristales: temblor cristalino agudo sobre retumbo del techo |
| `crystal_fall` | 1,2 s | Cristal que cae (silbido) y se rompe |
| `node_break` | 2,4 s | Nodo de corrupción que estalla: vidrio magenta, acorde disonante que colapsa, brillo limpio |
| `boss_defeat` | 7,1 s | Caída del Guardián: derrumbe, se drena el magenta, crece Re mayor y suena el motivo |
| `gate_close` | 2,9 s | Rocas que caen y cierran la sala del jefe |
| `gate_open` | 2,9 s | Las rocas se apartan (arrastre largo de piedra) |
| `door_transition` | 1,2 s | Whoosh suave al cambiar de sala |
| `drip_1..3` | ~1,25 s | Gota en la cueva con su eco |
| `ui_open`, `ui_move`, `ui_confirm` | 0,4–1,4 s | Campanitas de piedra |
| `amber_pick_1..3` | 0,55 s | Gota de ámbar que llega al gigante: clic seco de savia y una nota de litófono (Re6, Mi6, Fa#6) |
| `amber_recover` | 1,8 s | El gigante rompe su lasca caída: crujido de piedra y escala subiendo de notas de ámbar en Re mayor |

**Voice** (`Assets/Audio/Voice/`): una frase corta por línea de diálogo, estilo Hollow Knight.

| Clip | Dur. | Qué es |
|---|---|---|
| `voice_friend_01..10` | 0,45–1,10 s | Frases afirmativas del amigo en su idioma inventado (1–4 sílabas), tono que cae al final |
| `voice_friend_q_01..02` | 0,6–0,9 s | Preguntas: el tono sube una quinta en la última vocal |
| `voice_giant_01..03` | 0,8–0,9 s | Zumbido-retumbo de piedra muy grave (para más adelante) |

### La voz del amigo (`synth/gen_voice.py`)

Cada clip es una frase de un idioma inventado, siempre con el mismo inventario para que suene a una sola lengua:

- **Vocales** (F1–F4 en Hz, `VOWEL_F`, escaladas ×1,05 por un tracto algo pequeño): a, e, i, o, u y dos "exóticas"
  que el castellano no tiene: `oe` [ø] (redondeada anterior, 420/1560) e `ih` [ɨ] (central cerrada, 340/1450). Pesos en
  `VOWEL_W`; un 12 % de diptongos `ai`, `oi`, `eu` (`DIPHTHONGS`).
- **Consonantes** (`CONS`): nasales m n, líquidas l y vibrante simple r, fricativas v s, aspirada h, oclusivas k t b.
  Cada una tiene su *locus* (de qué formantes parte la vocal: m/b graves en F2, n/t medios, k altos) y su ruido
  (explosión filtrada, fricción en banda, soplo aspirado entre oclusiva sorda y vocal).
- **Fonotaxis**: sílabas (C)V(n|l). Ataques con peso hacia las sonoras suaves (`ONSET_W`); la r solo entre vocales;
  vocal sin consonante solo al principio de palabra; coda n o l solo a final de palabra (`CODA_P`); nunca la misma
  consonante dos veces seguidas. Palabras de 1–3 sílabas separadas por pausas de 15–45 ms.
- **Síntesis**: armónicos glotales cuya amplitud se lee en cada muestra de la respuesta de una cascada de 4
  resonadores (F1–F4) que siguen pistas temporales, así las vocales se deslizan y las consonantes doblan los formantes.
  Aspiración y aliento: ruido filtrado por los mismos formantes (STFT). Fricativas y explosiones: ruido en banda.
- **Entonación**: f0 base 196 Hz (`FRIEND_F0`, voz adulta, suave, algo grave), declinación de 3 st a lo largo de la
  frase, acento tonal en la primera sílaba de cada palabra, caída final de 3 st (afirmación) o subida de 7 st en la
  última vocal (pregunta). Vibrato 5,1 Hz ±14 cents, temblor lento, jitter y shimmer pequeños: voz cálida, algo mayor.
- **Carácter**: pendiente espectral 1/k^1,25 y anchos de banda algo amplios (suave), +2 dB a 240 Hz y −1,5 dB a
  3,2 kHz (cálido), aliento constante del 6 %, exhalación al final, sala pequeña (8 % húmedo).
- **Nivel**: −19 LUFS de máximo momentáneo (`T_PHRASE`, como un sfx de acción): picos entre −6 y −10 dBFS.

Afinar: `FRIEND_F0` (altura), `FRIEND_TRACT` (tamaño: >1 más pequeño/joven), `SYL` (velocidad), `BW` (suavidad),
`breath`/`tilt` en `render_phrase`, los pesos de la fonotaxis, y `FRIEND_STATEMENTS`/`FRIEND_QUESTIONS` (semilla,
sílabas) para cambiar o añadir frases. Para otro personaje: llamar a `render_phrase` con otro f0, tracto y semillas y
añadir sus clips `voice_<id>_NN` en `build.py`.

Comprobación objetiva (nadie lo ha escuchado): `tools/audio/.venv/bin/python tools/audio/synth/analyse_voice.py
production/qa/evidence/voz` imprime duración, pico, RMS y sonoridad de cada clip, los formantes F1/F2 medidos por LPC
en cada vocal frente a los previstos, el tono de la primera y la última vocal y escribe espectrogramas PNG.

**Ambience** (`Assets/Audio/Ambience/`, bucles): `cave_drone` (24 s: cueva de musgo, viento suave, gotas lejanas),
`water_flow` (12 s: arroyo), `corruption_hum` (12 s: dron grave con batido de segunda menor, silbido magenta, chisporroteo).

**Music** (`Assets/Audio/Music/`, bucles de 60 s): `theme_grieta` (64 BPM, Si m – Sol – Re – La, litófono, cuerdas
suaves, pulsado escaso), `boss_guardian` (96 BPM, Re frigio, tambores de piedra, ostinato grave, motivo retorcido),
`prologue_theme` (64 BPM, el motivo solo y lento con un dron casi inaudible).

## Componente de Unity

`Assets/Nucleo/Scripts/Audio/NucleoAudio.cs` (namespace `Nucleo.Audio`, ensamblado `Nucleo.Runtime`). `Init(clips)`
registra los clips por nombre; los nombres `x_1`, `x_01`... forman el grupo `x`, así que `Play("step_stone", pos)` elige
una variante al azar sin repetir la anterior. `SetMusic`, `SetAmbience`/`SetAmbience2` hacen crossfade;
`StartLoop`/`StopLoop` para `charge_loop`; `Utter(voiceId, line)` dice una frase del personaje al empezar una línea de diálogo. `-nucleoMute` en la línea de comandos
pone `NucleoAudio.Muted = true` (`AudioListener.volume = 0`). `NucleoAudio.Create(clips)` crea el objeto ya
inicializado; `NucleoAudio.Current` es la última instancia.

Los bucles ya están cortados a la muestra: no hace falta activar nada en el importador, el componente pone
`loop = true`. La importación la fija una regla, no el Inspector: ver "Importación en Unity" más abajo.

## Qué evento dispara cada sonido (para cablearlo)

| Sonido | Evento |
|---|---|
| `step_stone` | Cada pisada del gigante en suelo (por animación o cada ~0,45 s andando); volumen 0,7–1 según velocidad |
| `jump` | Al empezar el salto |
| `land` / `land_heavy` | `GiantController.Landed(speed, heavy)`: `land_heavy` si `heavy`, si no `land` (volumen por velocidad) |
| `punch_swing` | Al lanzar el puño (`DoPunch`) |
| `punch_hit` | `GiantController.PunchConnected(pos)` |
| `wall_break` | Al romper un `BreakEntity` (puño o embestida) |
| `ram` | `GiantController.RamStarted`; si rompe algo (`RamBroke`), además `wall_break` |
| `charge_loop` | `StartLoop` al empezar a cargar el golpe purificador, `StopLoop` al soltarlo o cancelarlo |
| `purify_slam` | `GiantController.Purified(pos, radius, charge)`; volumen por `charge` |
| `crust_dissolve` | `CrustEntity` purificada |
| `resist` | Golpe o embestida contra algo que no cede (pared aún no rompible, costra con carga insuficiente) |
| `climb` | Cada agarre/movimiento en lianas (cada ~0,35 s trepando) |
| `hurt` | `GiantController.Hurt` |
| `death` | Muerte del gigante (antes de `Respawned`) |
| `rest` | Al descansar en un altar de descanso (`GiantController.Rest()` / `SaveEntity`) |
| `altar_pickup` | Al obtener una habilidad en un `AltarEntity` |
| `hatch_break` | La trampilla (G8) cede bajo un golpe |
| `boss_slam` / `boss_shockwave` | Golpe del Guardián / onda que sale de él |
| `boss_rain_warning` | Telegrafía de la lluvia de cristales (antes de que caigan) |
| `crystal_fall` | Cada cristal que impacta en el suelo |
| `node_break` | Un `NodeEntity` destruido |
| `boss_defeat` | `ZoneGame.OnBossDefeated` (y luego `SetMusic("theme_grieta")`) |
| `gate_close` / `gate_open` | Se cierra la sala del jefe al entrar (`BossSpawnEntity`) / se abre al vencerlo |
| `door_transition` | Al cambiar de sala |
| `drip` | Al azar cada 4–12 s en salas húmedas, con posición aleatoria cerca de la cámara y volumen bajo (0,3–0,6) |
| `ui_open` / `ui_move` / `ui_confirm` | Abrir menú o diálogo / mover selección / confirmar |
| `voice_friend` | `Utter("friend", línea)` una vez al empezar cada línea del amigo (`"voice": "friend"` en `amigo.json`). Elige por longitud (0,4–1,2 s según los caracteres, `DialogueVoice`) y usa `voice_friend_q` si la línea acaba en `?`. Mientras se escribe el texto, silencio |
| `voice_giant` | `Utter("giant", línea)` si algún día habla el gigante (`"voice": "giant"`) |
| `cave_drone` | `SetAmbience("cave_drone", 0.8f)` al entrar en la zona |
| `water_flow` | `SetAmbience2("water_flow", 0.5f)` en salas con `WaterEntity`; `SetAmbience2(null, 0)` al salir |
| `corruption_hum` | `SetAmbience2("corruption_hum", v)` en salas con corrupción; `v` = `AudioMix.CorruptionVolume(distancia)`: 0,6 a ≤ 3 m de la corrupción viva más cercana, 0,35 a ≥ 14 m (`audio-mix.json`), actualizado 4 veces por segundo (`ZoneGame.CorruptionBed`); se apaga al purificar la última |
| `theme_grieta` | `SetMusic("theme_grieta")` en la zona Grieta |
| `boss_guardian` | `SetMusic("boss_guardian", 0.5f)` al cerrarse la sala del jefe (el segundo argumento es el **fundido** en segundos, no el volumen: la música no tiene volumen por llamada, solo el bus `musicVolume`) |
| `prologue_theme` | Prólogo (futuro) |

### Añadidos en el pase de mezcla (2026-12-02, `design/audio/mezcla.md`; recetas en `synth/gen_new.py`)

| Sonido | Objetivo (LUFS) | Evento |
|---|---|---|
| `tell_polilla`, `tell_brote`, `tell_escarabajo`, `tell_raiz`, `tell_enjambre` | −21 | Telegrafía propia de cada enemigo (`telegraphSound` en `enemigos.json`, volumen 0,5–0,6 → −25…−27 en juego). Aleteo que acelera, vaina que se hincha, chasquidos de caparazón y raspado, suelo que cruje, zumbido de enjambre |
| `seed_spit` | −21 | Ataque del brote (antes `drip`) |
| `enemy_defeat` | −19 | Derrota de cualquier enemigo (antes `crust_dissolve`): golpe blando, caparazón magenta que se rompe y campanilla limpia en Re |
| `glyph_wake` | −22 | Puerta de glifos al leerla (`AncientDoorEntity`), seguida de `gate_open` a 0,8 a los 0,35 s |
| `heart_bloom` | −19 | Florecer del Corazón (`HeartBloom`), al empezar las flores; agacha la música 3 s |
| `regen_tick` | −26 | Un corazón recuperado por la veta de regeneración (antes `rest` 0,3, que se solapaba) |
| `heart_stone` | −26 | Piedra de corazón recogida (`ZoneGame.CollectHeartStone`), 0,8; nota de litófono con un golpe grave de piedra |
| `heart_stone_full` | −19 | La piedra que completa un corazón, 0,9; el motivo sube en litófono con campana y zumbido grave |
| `guard_step_1..3`, `guard_alert` | −26 / −21 | Pasos de los guardias del prólogo (cada 0,8 m) y alerta al ver al gigante (`prologo.json`/`GuardTuning`) |
| `cart_roll` | −23 | Carro empujado (cada 1,2 m, `CartTuning`) |
| `camp_fire` (bucle 12 s) | −31 int. | Segundo lecho en la sala del amigo (celda `A`) y en el título |
| `title_night` (bucle 16 s) | −29 int. | Lecho del título (viento sobre la grieta, grillos, un pájaro); música del título `prologue_theme` |
| `theme_bosque` (bucle 48 s) | −20 int. | Música del Bosque Hundido (`Biomes/bosque.json`): 80 BPM, Sol – Re – Mim – La, kalimba en corcheas, el motivo en litófono y la respuesta en una línea de flauta |
| `voice_giant` | −24 | `Utter("giant")` al cerrar una conversación con el amigo (`"replyVoice": "giant"` en `amigo.json`) |
| `ui_open` / `ui_move` / `ui_confirm` | −26/−28 | Pausa, título, mapa, vetas y panel de habilidad (`NucleoAudio.Ui`) |
| `node_break` | −17 | `NodeEntity` purificado (antes `crust_dissolve`) |

### Mezcla en el código (`Assets/Nucleo/Data/audio-mix.json` → `AudioMix`)

- Buses: `sfx` 1,0, `music` 0,55, `ambience` 0,8, `voice` **1,0** (antes 0,7).
- Ducking: la música baja a ×0,5 (−6 dB) mientras suena una frase (`Utter`), 0,1 s de ataque y 0,4 s de vuelta;
  `Duck(s)` lo pide a mano (`altar_pickup` 4,3 s, `heart_bloom` 3 s).
- Límite de instancias por clip (`limits`, por defecto 4): `boss_slam` 2, `crystal_fall` 3, `crust_dissolve` 2,
  `enemy_defeat` 2, `rest` 1… Al llegar al límite se reutiliza la instancia más antigua de ese clip. Si el pool de 16
  está lleno nunca se roba `hurt`, `death` ni `boss_defeat` (`protectedClips`).
- `PlayAfter(delay, …)`: el `purify_slam` de la derrota del jefe suena 0,8 s después de `boss_defeat`, a 0,6.
- `-nucleoAudioLog`: cada sonido, cambio de lecho/música y ducking va a Player.log (`[NucleoAudio] play …`), para
  comprobar en un pase sin sonido que cada evento dispara su clip.

Nota: el audio no se ha escuchado (no se puede oír desde aquí). Se ha comprobado de forma numérica: formato, sonoridad,
picos, costura de los bucles y espectrogramas de `theme_grieta` y `purify_slam`.

### Sonidos propios de las criaturas nuevas (2026-12-04, `synth/gen_criaturas.py`)

El murciélago de raíz, la escoria, el centinela, la Serpiente de cristal y El Capataz dejaron de tomar prestados
`tell_escarabajo`, `tell_brote`, `tell_polilla`, `ram`, `punch_swing`, `land_heavy`, `deep_reject` y `crystal_fall`.
Veinte recetas nuevas (`tell_murcielago`, `murcielago_swoop`, `tell_escoria`, `escoria_hop`, `escoria_land`,
`escoria_embers`, `centinela_turn`, `tell_centinela`, `centinela_kick`, `centinela_tink`, `tell_serpiente`,
`serpiente_dive`, `serpiente_sweep`, `serpiente_spit`, `capataz_raise`, `capataz_slam`, `capataz_shockwave`,
`capataz_scrape`, `capataz_slag_whistle`, `capataz_cool`), cableadas por nombre y volumen en `enemigos.json`
(`telegraphSound`, `attackSound`, `deflectSound`, y los nuevos `landSound`/`emberSound` de la escoria y `turnSound` del
centinela), `serpiente.json` (`tellSound`, `diveSound`, `sweepSound`, `spitSound` y volúmenes) y `capataz.json`
(`raiseSound`, `scrapeSound`, `chargeSound`, `slamSound`, `shockSound`, `slagWarnSound`, `slagLandSound`, `coolSound`,
volúmenes y retardos). Todas terminan en un paso bajo suave (4,5–7 kHz) y un paso alto a 35 Hz. Sin escuchar:
`synth/analyse_sfx.py` mide pico, RMS, bandas y envolvente; resumen en `production/qa/evidence/sonidos-jefes/resumen.md`.

### Sonidos propios de los tres últimos jefes, la anguila y el draco (2026-12-04, `synth/gen_jefes_sfx.py`)

El Último Centinela (R9), El Ahogado (M3) y La Sombra del núcleo (N2) dejaron de tomar prestados `glyph_wake`,
`boss_shockwave`, `tell_escarabajo`, `tell_brote`, `tell_polilla`, `ram`, `land_heavy`, `boss_slam`,
`boss_rain_warning`, `deep_reject`, `resist`, `punch_swing`, `jump`, `stomp_*`, `charge_loop`, `seed_spit` y
`crystal_fall` (el Ahogado pedía además un `splash` que no existía: sonaba en silencio). 46 recetas: 15 `ultimo_*` /
`tell_ultimo_*` (escudo rúnico, aviso de rayo bajo y alto distintos, rayo, escudazo, salto y aterrizaje, despertar de
fase 2, pilares que suben, aviso y pulso de cada pilar, derrota, runa que se apaga, se arrodilla), 10 `ahogado_*` /
`tell_ahogado_*` (hundirse, burbujas que suben, emerger, tentáculo que se enrosca y barre, garganta que se hincha,
escupitajo, goterón que cae, fase 2, derrota), 17 `sombra_*` / `tell_sombra_*` (el eco corrupto del gólem: sus propias
recetas `punch_swing`, `jump`, `ram`, `land_heavy`, `stomp_*`, `resist`, `death` más graves, con una copia desafinada,
un barrido invertido delante y la voz magenta detrás; orbe, suelo corrupto, púas, fase y derrota que acaba en Re mayor)
y 4 de la anguila y el draco (`tell_anguila`, `anguila_dart`, `tell_draco`, `draco_stoop`). Cableado por nombre y
volumen en `centinela-jefe.json`, `ahogado.json`, `sombra.json` (campos `*Sound` / `*Volume`) y `enemigos.json`. Se
siguen usando a propósito `crystal_fall` cuando estallan los cristales del Centinela y del Ahogado en la derrota.

### Sonidos propios del cangrejo, la medusa y la red de raíces (2026-12-04, `synth/gen_agua_sfx.py`)

El cangrejo dejó de usar `tell_escarabajo`, `ram` y `deep_reject`, y la medusa `tell_polilla` (su pulso sonaba en
silencio). 16 recetas: `cangrejo_step_1..3` (tres patitas sobre piedra mojada), `tell_cangrejo` (pinzas arriba: crujido
de caparazón y dos chasquidos), `cangrejo_pinch`, `cangrejo_shell` (puñetazo que rebota: golpe sordo y un anillo corto de
litófono), `cangrejo_hit`, `cangrejo_defeat`; `tell_medusa` (la luz se carga: tono cálido y redondo que sube una cuarta
con un latido que se acelera), `medusa_discharge` (la descarga: golpe de agua, florecer del tono, chisporroteo redondo
y burbujas, nunca un zumbido eléctrico), `medusa_hit`, `medusa_defeat`; `raices_open`, `raices_select`, `raices_sink`,
`raices_wake` (raíces que crujen, tierra, el zumbido en Re y los litófonos del altar). Cableado en `enemigos.json`
(cangrejo y medusa). Sin gancho en el código todavía: pasos y golpes recibidos; la red de raíces vive en la rama
`red-raices`. Detalle: `production/qa/evidence/sonidos-agua/resumen.md`.

### Música de jefe (2026-12-04, `synth/gen_jefes_musica.py`)

| Sala | Fase 1 / 2 (/ 3) | Tempo y tono | Qué es |
|---|---|---|---|
| L8 | `boss_serpiente`, `_2` | 90 BPM, Si m (Si m – Sol – La – Fa#), 42,7 s | Oleaje del lago, tambores de ola, arpegio de campanillas de cristal, el motivo en litófono. F2: contratiempo, sonajero, trémolo agudo, el motivo en coro |
| F6 | `boss_capataz`, `_2` | 108 BPM, Do m con Reb frigio, 35,6 s | Rugido de horno, yunque de piedra en 2 y 4, bombos, el motivo en cuerdas graves. F2: martilleos, yunque a contratiempo, coro agudo |
| R9 | `boss_centinela`, `_2` | 96 BPM, La m (La m – Fa – Sol – Mi), 40 s | Zumbido rúnico con trémolo de máquina, tictac de piedra, arpegio mecánico de cuartas, el motivo en tono rúnico. F2: el pulso de los pilares (golpes graves que suben), coro |
| M3 | `boss_ahogado`, `_2` | 84 BPM, Fa m (Fa – Fa – Reb – Do), 45,7 s | Ciénaga grave con burbujas, tambor que croa, goteos que caen, el motivo en campana turbia. F2: taiko, goteos en semicorcheas, coro grave y brillo magenta |
| N2 | `boss_sombra`, `_2`, `_3` | 100 BPM, los acordes de `theme_grieta` sobre un pedal de Re con la segunda menor, 38,4 s | El motivo del gólem en su litófono con una sombra desafinada, respondido por el motivo retorcido. F2: caja, taiko y el motivo retorcido en cuerdas. F3: redobles, coro disonante y los dos motivos a la vez |

Como en `gen_bosses.py`, las fases de un jefe comparten rejilla y capas muestra a muestra (las extras salen de otro
rng), así el cambio de fase arranca en la misma posición y cae a tiempo. Niveles: fase 1 −20 LUFS integrados, fase 2
−18,5, fase 3 −17. G11 y B10 ya tenían tema (`boss_guardian`, `boss_guardiana`).

En el juego: `audio-mix.json` `bossMusic` (sala → `phase1`, `phase2`/`phase2At`, y `phase3`/`phase3At` opcional) y
`fallbackBossMusic`. `BossMusicTracker` (`AudioMix.cs`, lógica pura) decide: al cerrarse la sala con el jefe despierto
suena la fase 1 (`bossMusicFade`); cuando el jefe cambia de fase, el tema de esa fase desde la misma posición
(`bossPhaseFade`, `sync`); al vencerlo, silencio `victorySilence` y vuelve el tema de la zona (`victoryFade`); al
cambiar de sala se olvida el combate. Tests: `Assets/Tests/EditMode/BossAudioTests.cs`. Sin escuchar: medidas en
`production/qa/evidence/audio-jefes/`.

### Temas de exploración por zona (2026-12-04, `synth/gen_zonas_musica.py`)
Lagos, Hornos, Ruinas y Aguas muertas sonaban con `theme_bosque`; La Sima, El Núcleo y El Pozo con `theme_grieta`
(por defecto); La Cornisa con `prologue_theme` (el del pueblo). Siete temas nuevos, mismo estilo que `theme_grieta` y
`theme_bosque` (el motivo en litófono y su respuesta, pad que cambia de acorde cada compás, ostinato escaso, brillos,
reverb circular) más una capa propia de la zona. 12 compases (tres vueltas de cuatro acordes) en vez de 16 para no
engordar `Assets/Audio`: 33,9–41,1 s, −20 LUFS integrados como los demás temas de zona.

| Clip | Zona | Tempo, tono | Carácter |
|---|---|---|---|
| `theme_lagos` | Lagos Turquesa | 84 BPM, Re M (Remaj7 Sim9 Solmaj7 La6sus) | El lago que respira, pulsado en tresillos que ondula de lado a lado, gotas que suben, el motivo en litófono y campanilla de cristal |
| `theme_hornos` | Los Hornos | 80 BPM, Do m (Dom Lab Fam Sol) | Rugido de horno y fuelle, yunque de piedra en el 1 y un martillo lejos, quintas graves de cuerda, chispas; el motivo (Sol Re Do Lab) en litófono oscuro y cuerdas graves |
| `theme_ruinas` | Ruinas del gigante | 76 BPM, La m (Lam Fa Rem Mi) | Dron de coro, campana grave de piedra cada dos compases, relojería tenue; el motivo (Mi Si La Fa) en el tono rúnico del Centinela, respuesta en cuerdas |
| `theme_aguas` | Aguas muertas | 70 BPM, Fa m (Fam Reb Sibm Do) | Lecho turbio con burbujas, pad que se desafina hacia abajo (estancado), goteos, tambor que croa; el motivo (Do Sol Fa Reb) en campana apagada y coro grave |
| `theme_sima` | La Sima | 84 BPM, Mi m (Mim Do Lam Si) | Golpes huecos de raíz, dron grave; el motivo (Si Fa# Mi Do) en litófono con eco de ida y vuelta ("Grieta del eco"), respuesta en kalimba |
| `theme_cornisa` | La Cornisa | 85 BPM, Sol M (Sol Mim Do Re) | Viento con ráfagas, campanillas de viento, arpa amplia; el motivo (Re La Sol Mi) en flauta y la respuesta en litófono |
| `theme_nucleo` | El Núcleo y El Pozo (bioma `nucleo`) | 80 BPM, Re M sobre pedal de Re | Latido lento de piedra, coro cálido, el motivo en su forma original y la respuesta en el coro, un brillo magenta desafinado muy bajo |

Todas las capas de ruido marrón pasan por un paso alto circular a 30 Hz (`_tone`): su deriva infrasónica, distinta en
cada canal, se comía el margen. En el juego: `audio-mix.json` `zoneMusic` (la clave es el bioma de la zona) y el campo
`music` de `Biomes/*.json`, que coinciden. Al vencer a un jefe vuelve `ZoneMusicFor(bioma)`: el tema de su zona.
Importación: toda la música en Vorbis calidad 0,7 (antes 1,0); Load Type sin cambiar. Tests: `ZoneMusicTests.cs`.

### Importación en Unity (2026-12-04, rama `audio-carga`)

Regla por carpeta en `Assets/Nucleo/Editor/AudioImport.cs` (`AudioImportRules` + un `AssetPostprocessor`): cada vez que
se importa o regenera un WAV de `Assets/Audio/` se le aplican estos ajustes, y los `.meta` del repositorio ya los
llevan. Cambiar una regla: editar `AudioImportRules` y subir `AudioImport.Version` (reimporta el audio). Comprobar o
reparar los `.meta`: menú *Nucleo > Audio > Apply import rules* o `-executeMethod Nucleo.EditorTools.AudioImport.ApplyAll`.
Tests: `Assets/Tests/EditMode/AudioImportTests.cs` (las reglas y que todos los clips del repo las cumplen).

| Carpeta | Load Type | Formato | Precarga | En segundo plano |
|---|---|---|---|---|
| `Music/` (26 bucles, 34–60 s, estéreo) | Compressed In Memory | Vorbis 0,7 | sí | no |
| `Ambience/` (7 bucles mono) | Compressed In Memory | Vorbis 1,0 | sí | no |
| `Sfx/`, `Voice/` (175 one-shots) | Decompress On Load | Vorbis 1,0 | sí | sí |

Por qué:
- **Música en Compressed In Memory y no Streaming.** Antes todo era *Decompress On Load* sin precarga: la primera vez
  que sonaba un tema se descomprimía entero en el hilo principal (un tirón al entrar en una zona o en la sala de un
  jefe, sin medir) y se quedaba en RAM como PCM: hasta ~94 MB tras recorrer el juego. Ahora la música ocupa su tamaño
  Vorbis (~12 MB en total) y se decodifica al sonar (como mucho dos pistas, durante un fundido: coste de CPU pequeño).
  Streaming ahorraría solo esos ~12 MB, pero lee del disco y el cambio de fase de los jefes arranca la pista nueva en
  la muestra de la anterior (`timeSamples`, `SetMusic(..., sync: true)`), que con datos en memoria es exacto e inmediato.
- **Precarga en todo.** Todos los clips los referencia `ZoneGame` en la escena: sin precarga, el primer `Play` de cada
  uno cargaba (y descomprimía) en el hilo principal. Con precarga se cargan con la escena; los one-shots en segundo
  plano (*Load In Background*), así no alargan la carga (~25 MB de PCM que antes también acababan en RAM al sonar).
- **One-shots en Decompress On Load**: suenan muchos a la vez (pool de 16) y en PCM no cuestan CPU al reproducirse.

Medidas (build de prueba `tools/build/build-macos.sh --test`, informe de build de Unity):

| | Antes | Después |
|---|---|---|
| `Nucleo.app` (`du`) | 180 MB (184 444 KB) | 180 MB (184 444 KB), igual |
| *Sounds* en la build | 15,5 MB (música 12,0, sfx 2,6, ambiente 0,7, voz 0,1) | 15,5 MB, igual |
| RAM de audio (estimada) | crece al sonar cada clip, hasta ~124 MB (PCM: música 94, sfx 24, ambiente 4,8, voz 1,1) | ~38 MB fijos desde la carga (música 12 + ambiente 0,7 comprimidos, sfx y voz 25 en PCM) |

El tamaño de la build no cambia: el *Load Type* no cambia los datos codificados, solo cómo se tienen en memoria. La RAM
es una estimación por tamaños (PCM = tamaño del WAV; comprimido = tamaño en la build). El RSS del proceso en una
partida oculta y muda de 25 s en L1 (`theme_lagos`) va de 126 a 492 MB en ambos casos (macOS comprime y libera memoria
por su cuenta, y había otras partidas de QA abiertas): demasiado ruido para ver una diferencia de decenas de MB. Sin
errores en el registro y la música, los lechos y los sonidos se disparan igual (`-nucleoAudioLog`). Sin comprobar: el
tirón al entrar en una zona (no se mide el tiempo de fotograma) y que suene igual (no se puede escuchar).

### Los WAV en el repositorio

Se quedan como están (WAV en `Assets/Audio/`, ~129 MB). Medido con numpy en los 208 clips: no hay silencio que
recortar (0 muestras nulas al principio o al final de los bucles, 1,4 KB en total), ninguna pista estéreo tiene los dos
canales iguales (diferencia máxima entre canales 12 000–31 000 de 32 767) y música y ambiente ya están a 22,05 kHz.
Reducir más sería perder calidad (frecuencia, bits o duración), y no se puede escuchar para decidirlo. Tampoco se
regeneran en la build: haría falta Python con numpy en cualquier máquina que compile, los tests leen los WAV, el
Editor quedaría sin sonido en un clon recién hecho y una versión distinta de numpy podría cambiar los ficheros.
Para que no crezca: temas nuevos de 12 compases (~35 s), como los de zona; los one-shots ya son mono.
