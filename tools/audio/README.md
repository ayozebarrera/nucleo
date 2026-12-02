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

Tarda ~30 s. Escribe en `Assets/Audio/` y al final imprime el tamaño total (ahora **24,5 MB**). Las semillas son fijas:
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
`synth/gen_music.py` (música y ambientes).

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

**Voice** (`Assets/Audio/Voice/`): sílabas sin palabras, estilo Hollow Knight.

| Clip | Dur. | Qué es |
|---|---|---|
| `voice_friend_01..06` | 0,23–0,30 s | Humano pequeño y cálido: vocales suaves (a, e, o, u), variación de tono leve |
| `voice_giant_01..03` | 0,8–0,9 s | Zumbido-retumbo de piedra muy grave (para más adelante) |

**Ambience** (`Assets/Audio/Ambience/`, bucles): `cave_drone` (24 s: cueva de musgo, viento suave, gotas lejanas),
`water_flow` (12 s: arroyo), `corruption_hum` (12 s: dron grave con batido de segunda menor, silbido magenta, chisporroteo).

**Music** (`Assets/Audio/Music/`, bucles de 60 s): `theme_grieta` (64 BPM, Si m – Sol – Re – La, litófono, cuerdas
suaves, pulsado escaso), `boss_guardian` (96 BPM, Re frigio, tambores de piedra, ostinato grave, motivo retorcido),
`prologue_theme` (64 BPM, el motivo solo y lento con un dron casi inaudible).

## Componente de Unity

`Assets/Nucleo/Scripts/Audio/NucleoAudio.cs` (namespace `Nucleo.Audio`, ensamblado `Nucleo.Runtime`). `Init(clips)`
registra los clips por nombre; los nombres `x_1`, `x_01`... forman el grupo `x`, así que `Play("step_stone", pos)` elige
una variante al azar sin repetir la anterior. `SetMusic`, `SetAmbience`/`SetAmbience2` hacen crossfade;
`StartLoop`/`StopLoop` para `charge_loop`; `Voice("friend")` reproduce una sílaba. `-nucleoMute` en la línea de comandos
pone `NucleoAudio.Muted = true` (`AudioListener.volume = 0`). `NucleoAudio.Create(clips)` crea el objeto ya
inicializado; `NucleoAudio.Current` es la última instancia.

Ajustes de importación recomendados en Unity: Music y Ambience con *Load Type* = Streaming (o Compressed In Memory) y
*Compression* = Vorbis; Sfx y Voice cortos con *Decompress On Load*. Los bucles ya están cortados a la muestra: no hace
falta activar nada en el importador, el componente pone `loop = true`.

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
| `voice_friend` | `Voice("friend")` cada 2–3 caracteres que aparecen en el diálogo del amigo (`Friend`/`FriendEntity`) |
| `voice_giant` | `Voice("giant")` si algún día habla el gigante |
| `cave_drone` | `SetAmbience("cave_drone", 0.8f)` al entrar en la zona |
| `water_flow` | `SetAmbience2("water_flow", v)` en salas con `WaterEntity`; `SetAmbience2(null, 0)` al salir |
| `corruption_hum` | `SetAmbience2("corruption_hum", v)` cerca de corrupción, `v` según la distancia; 0 al purificarla |
| `theme_grieta` | `SetMusic("theme_grieta")` en la zona Grieta |
| `boss_guardian` | `SetMusic("boss_guardian", 0.5f)` al cerrarse la sala del jefe |
| `prologue_theme` | Prólogo (futuro) |

Nota: el audio no se ha escuchado (no se puede oír desde aquí). Se ha comprobado de forma numérica: formato, sonoridad,
picos, costura de los bucles y espectrogramas de `theme_grieta` y `purify_slam`.
