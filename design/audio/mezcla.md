# Mezcla de Nucleo: auditoría objetiva y especificación

Fecha: 2026-12-02. Autor: sound-designer (subagente). Estado: **borrador para revisión de audio-director**.

> **Nadie ha escuchado este audio.** Todo lo que sigue se deduce leyendo el código (`tools/audio/synth/build.py`,
> `tools/audio/synth/dsp.py`, `Assets/Nucleo/Scripts/Audio/NucleoAudio.cs`, las llamadas `Sfx(...)`/`Play(...)` de
> `Assets/Nucleo/Scripts/World/*.cs` y los datos de `Assets/Nucleo/Data/`). No se ha ejecutado `build.sh` ni medido
> ningún WAV: los niveles de cada fichero son los **objetivos** de `build.py`, no medidas. Un clip limitado por pico
> (`peak-limited` en la salida de `build.py`) acabará por debajo de su objetivo y eso no se puede saber sin ejecutarlo.

## 1. Cómo se calcula el nivel efectivo

1. **Nivel del fichero** (`build.py:38-40`, `dsp.normalise`): BS.1770, pico real ≤ −1 dBTP.
   - One-shots (Sfx, Voice): **máximo momentáneo** (ventana de 400 ms).
   - Bucles (Music, Ambience, `charge_loop`): **integrado**.

   | Constante | LUFS | Uso |
   |---|---|---|
   | `T_BIG` | −17 | impactos grandes |
   | `T_ACT` | −19 | acción |
   | `T_PHRASE` | −19 | frase del amigo |
   | `T_STEP` | −23 | pasos |
   | `T_SOFT` / `T_UI` | −26 | lianas, puerta de sala, UI (`ui_move` −28) |
   | `T_VOICE` | −24 | voz del gigante |
   | `T_DRIP` | −30 | gotas |
   | `T_MUSIC` / `T_PROLOGUE` | −20 / −22 | música (integrado) |
   | `T_AMB` | −29 (`water_flow` −28) | ambientes (integrado) |
   | `T_LOOP` | −26 | `charge_loop` (integrado) |

2. **Ganancias de bus** (`NucleoAudio.cs:31-34`): `sfxVolume` 1,0 · `musicVolume` 0,55 (−5,2 dB) · `ambienceVolume`
   0,8 (−1,9 dB) · `voiceVolume` 0,7 (−3,1 dB). No hay mixer de Unity, ni ducking, ni buses reales: son
   multiplicadores en el `AudioSource.volume` (limitado a 1,0 por `Mathf.Clamp01`, línea 254).
3. **Multiplicador por llamada** (tablas abajo, con fichero:línea).
4. **Espacialización**: `spatialBlend` 0,1 con caída lineal 10–80 m (`NucleoAudio.cs:35, 233-235`): como mucho
   ~−1 dB de diferencia. Se ignora.

**Nivel efectivo ≈ LUFS del fichero + 20·log10(bus × llamada).** Tabla de conversión: 0,9 = −0,9 dB; 0,8 = −1,9;
0,7 = −3,1; 0,6 = −4,4; 0,55 = −5,2; 0,5 = −6,0; 0,45 = −6,9; 0,4 = −8,0; 0,35 = −9,1; 0,3 = −10,5; 0,25 = −12,0;
0,2 = −14,0.

**Dos sesgos a tener en cuenta (no verificados):**
- **Mono frente a estéreo.** `dsp._block_powers` suma la potencia de L+R. Sfx, Voice y Ambience son mono y se miden
  como un solo canal; la música es estéreo. Si Unity reproduce un clip mono 2D a amplitud completa en los dos
  altavoces (lo habitual con `panStereo` 0), todo lo mono sonará **hasta +3 dB más alto** respecto a la música de lo
  que dicen las tablas. Afecta por igual a sfx, voz y ambiente; solo cambia la relación con la música.
- **Momentáneo frente a integrado.** Un one-shot a −19 (máximo momentáneo) no es comparable 1:1 con una música a −20
  integrado: el máximo momentáneo de una música suele estar 2–4 dB por encima de su integrado.

## 2. Tabla de clips

Columnas: objetivo del fichero (LUFS), multiplicadores encontrados (bus × llamada) y nivel efectivo resultante. Las
categorías siguen el encargo.

### Golem (gigante)

| Clip | Obj. | Llamada (fichero:línea) | Mult. | Efectivo |
|---|---|---|---|---|
| `step_stone_1..3` | −23 | `ZoneGame.cs:1463` (0,55–1,0 según velocidad) | 0,55–1,0 | −28,2 … −23 |
| `jump` | −19 | `ZoneGame.cs:375` | 0,8 | −20,9 |
| `land` | −19 | `ZoneGame.cs:367` clamp(0,4 + v/14) | 0,4–1,0 | −27 … −19 |
| `land_heavy` | −17 | `ZoneGame.cs:363` | 1,0 | −17 |
| `punch_swing` | −19 | `ZoneGame.cs:376` | 0,8 | −20,9 |
| `punch_hit` | −19 | `ZoneGame.cs:369` | 1,0 | −19 |
| `ram` | −19 | `ZoneGame.cs:370` | 1,0 | −19 |
| `charge_loop` | −26 int. | `ZoneGame.cs:1467` `StartLoop(…, 0.6f)` | 0,6 | −30,4 int. |
| `purify_slam` | −17 | `ZoneGame.cs:1050` (0,55 + 0,45·carga) | 0,55–1,0 | −22,2 … −17 |
| `climb_1..2` | −26 | `ZoneGame.cs:372` (uno por mano) | 0,6 | −30,4 |
| `hurt` | −19 | `ZoneGame.cs:381` | 1,0 | −19 |
| `death` | −17 | `ZoneGame.cs:1073` | 1,0 | −17 |
| `rest` | −19 | `ZoneGame.cs:939` (descanso) | 1,0 | −19 |
| `rest` (regeneración) | −19 | `ZoneGame.cs:1005` (un corazón recuperado) | 0,3 | −29,5 por instancia |
| `altar_pickup` | −19 | `ZoneGame.cs:804`, `:853` | 1,0 | −19 |
| `door_transition` | −26 | `ZoneGame.cs:777` | 0,6 | −30,4 |

### Entorno y bloqueos

| Clip | Obj. | Llamada | Mult. | Efectivo |
|---|---|---|---|---|
| `wall_break` | −17 | `RoomEntities.cs:97` | 1,0 | −17 |
| `resist` | −19 | `RoomEntities.cs:74` | 0,8 | −20,9 |
| `resist` (carro del prólogo) | −19 | `Prologue.cs:400` (`CartEntity`) | 0,4 | −27 |
| `deep_reject` | −19 | `RoomEntities.cs:74/175` (pared profunda) | 0,8 | −20,9 |
| `crust_dissolve` | −19 | `RoomEntities.cs:250` (costra) | 0,8 | −20,9 |
| `crust_dissolve` | −19 | `RoomEntities.cs:760` (`NodeEntity`) | 0,9 | −19,9 |
| `crust_dissolve` | −19 | `ForestLocks.cs:130` (`PlugEntity`) | 0,7 | −22,1 |
| `crust_dissolve` | −19 | `ForestLocks.cs:230` (`SourceKnotEntity`) | 0,8 | −20,9 |
| `land` (seta que rebota) | −19 | `RoomEntities.cs:941` | 0,8 | −20,9 |
| `gate_open` (puerta antigua / de glifos) | −19 | `RoomEntities.cs:993` (`AncientDoorEntity`) | 1,0 | −19 |
| `gate_open` (barrotes de la celda) | −19 | `Prologue.cs:477` (`CellBarsEntity`) | 0,8 | −20,9 |
| `hatch_break` | −17 | `Prologue.cs:635` (`PrologueScene`) | 0,6 | −21,4 |
| `drip_1..3` | −30 | `ZoneGame.cs:297` (35 % de las gotas) | 0,35 | −39,1 |
| `node_break` | −17 | **ninguna llamada** | — | no suena |

### Combate y jefes

| Clip | Obj. | Llamada | Mult. | Efectivo |
|---|---|---|---|---|
| `boss_slam` | −17 | `Guardian.cs:149` | 0,8 | −18,9 |
| `boss_slam` | −17 | `Guardian.cs:298, 312, 413` | 1,0 | −17 |
| `boss_slam` | −17 | `Guardian.cs:397` (con `land_heavy` 1,0) | 0,9 | −17,9 (suma ≈ −14,4) |
| `boss_slam` | −17 | `ZoneGame.cs:1346` | 0,8 | −18,9 |
| `boss_slam` | −17 | `ForestGuardian.cs:164 / 256 / 412` | 0,5 / 0,9 / 0,3 | −23 / −17,9 / −27,5 |
| `boss_shockwave` | −19 | `Guardian.cs:298 / 312` (con `boss_slam` 1,0) | 0,7 / 0,8 | −22,1 / −20,9 (suma ≈ −15,5) |
| `boss_shockwave` | −19 | `ForestGuardian.cs:490` | 0,8 | −20,9 |
| `boss_rain_warning` | −19 | `Guardian.cs:216 / 237` | 0,8 / 1,0 | −20,9 / −19 |
| `boss_rain_warning` | −19 | `ForestGuardian.cs:224 / 464 / 544` | 0,8 / 0,5 / 0,6 | −20,9 / −25 / −23,4 |
| `crystal_fall` | −19 | `Guardian.cs:554→592` (rocas del derrumbe) | 0,8 | −20,9 |
| `crystal_fall` | −19 | `ForestGuardian.cs:517` | 0,5 | −25 |
| (cristales de la lluvia) | — | `Guardian.cs:534`: `InitFalling` **sin sonido** | — | no suena |
| `punch_swing` (barrido del Guardián) | −19 | `Guardian.cs:328` | 1,0 | −19 |
| `step_stone` (Guardián) | −23 | `Guardian.cs:352 / 449` | 1,0 / 0,6 | −23 / −27,4 |
| `ram` (Guardián) | −19 | `Guardian.cs:353` | 1,0 | −19 |
| `land_heavy` (Guardián) | −17 | `Guardian.cs:368 / 397` | 0,8 / 1,0 | −18,9 / −17 |
| `jump` (Guardián) | −19 | `Guardian.cs:382` | 1,0 | −19 |
| `boss_defeat` | −17 | `ZoneGame.cs:1012` | 1,0 | −17 |
| `purify_slam` (final del jefe) | −17 | `ZoneGame.cs:1018`, a la vez que `boss_defeat` | 1,0 | −17 (suma ≈ −14) |
| `gate_close` | −17 | `ZoneGame.cs:1101` | 1,0 | −17 |
| `gate_open` (sala del jefe) | −19 | `ZoneGame.cs:1131` | 1,0 | −19 |

### Enemigos (`Assets/Nucleo/Data/enemigos.json`, por `Enemy.Sound`, `Enemy.cs:412-414`)

| Enemigo | Telegrafía | Ataque | Derrota | Otros |
|---|---|---|---|---|
| larva (l. 9-10) | — (vacío) | — (vacío) | `crust_dissolve` 0,6 → −23,4 | |
| polilla (l. 20-21) | `boss_rain_warning` 0,25 → −31 | `ram` 0,35 → −28,1 | `crust_dissolve` 0,6 → −23,4 | |
| brote (l. 30-31) | `deep_reject` 0,3 → −29,5 | `drip` 0,7 → −33,1 | `crust_dissolve` 0,6 → −23,4 | |
| escarabajo (l. 41-43) | `deep_reject` 0,25 → −31 | `ram` 0,4 → −27 | `crust_dissolve` 0,6 → −23,4 | desvío `deep_reject` 0,35 → −28,1 |
| raíz (l. 52-53) | `deep_reject` 0,3 → −29,5 | `ram` 0,45 → −25,9 | `crust_dissolve` 0,6 → −23,4 | |
| enjambre (l. 64-65) | `boss_rain_warning` 0,2 → −33 | `ram` 0,3 → −29,5 | `crust_dissolve` 0,45 → −25,9 | ×5 individuos |

Valores por defecto en código si falta la clave: `EnemyLogic.cs:29-31` (defeat 0,7) y `ForestEnemyLogic.cs:27-29`.

### Voz

| Clip | Obj. | Llamada | Mult. | Efectivo |
|---|---|---|---|---|
| `voice_friend_01..10`, `_q_01..02` | −19 | `ZoneGame.cs:880` → `Utter` (`NucleoAudio.cs:186`) | 0,7 | −22,1 |
| `voice_giant_01..03` | −24 | ninguna (`"voice": "giant"` no se usa) | — | no suena |

### Lechos de ambiente (`ZoneGame.cs:593-598`, integrado)

| Clip | Obj. | Llamada | Mult. (llamada × bus 0,8) | Efectivo |
|---|---|---|---|---|
| `cave_drone` (24 s) | −29 | `SetAmbience` 0,8 (Grieta y Bosque) | 0,64 | −32,9 |
| `night_village` | −29 | `SetAmbience` 0,5 (`pueblo.json:46`) | 0,4 | −37 |
| `water_flow` (12 s) | −28 | `SetAmbience2` 0,7 | 0,56 | −33 (con la cueva debajo ≈ −30) |
| `corruption_hum` (12 s) | −29 | `SetAmbience2` 0,35, **fijo** (no depende de la distancia) | 0,28 | −40,1 |

### Música (integrado, estéreo)

| Clip | Obj. | Dónde | Mult. | Efectivo |
|---|---|---|---|---|
| `theme_grieta` | −20 | Grieta y **también Bosque** (`ZoneGame.cs:599`: `bosque.json` no define `music`) | 0,55 | −25,2 |
| `boss_guardian` | −20 | `ZoneGame.cs:1102` (ambos jefes) | 0,55 | −25,2 |
| `prologue_theme` | −22 | Pueblo (`pueblo.json:45`) | 0,55 | −27,2 |

Nota: `SetMusic(name, fade)` no tiene volumen; el `0.5f` de `ZoneGame.cs:1102` y del README es el fundido, no el
nivel. El README (`tools/audio/README.md:174`) lo describe mal.

### UI

| Clip | Obj. | Llamada | Efectivo |
|---|---|---|---|
| `ui_open`, `ui_confirm` | −26 | **ninguna** | no suena |
| `ui_move` | −28 | **ninguna** | no suena |

## 3. Anomalías

### 3.1 Demasiado bajo para su función
1. **Telegrafías de enemigos (−29,5 a −33).** Están al nivel del lecho de cueva (−32,9; ~−30 con el sesgo mono) y
   por debajo de la música (−25,2). Una telegrafía es información de juego: tiene que oírse. La del enjambre (−33) y
   la de polilla y escarabajo (−31) son prácticamente inaudibles en la mezcla.
2. **Ataque del brote = `drip` a −33,1.** El clip es una gota con eco a −30 de origen; no comunica un escupitajo y
   queda enterrado bajo el lecho.
3. **`drip` ambiental a −39,1.** 6 dB por debajo del lecho que ya contiene "gotas lejanas". Inaudible: o subirlo o
   quitarlo (gasta voces del pool sin aportar).
4. **`resist` del carro del prólogo (−27)**: el único rechazo a 0,4; los demás están a 0,8.

### 3.2 Demasiado alto o acumulado
1. **Derrota del jefe: `boss_defeat` + `purify_slam` a 1,0 a la vez** (`ZoneGame.cs:1012, 1018`): suma ≈ −14, el
   evento más fuerte del juego. Es el clímax, pero los dos llevan barrido brillante en Re mayor que se tapan entre sí y
   el motivo de `boss_defeat` queda enmascarado por las campanas de `purify_slam`.
2. **Golpes compuestos del Guardián**: `boss_slam` 1,0 + `boss_shockwave` 0,8 (≈ −15,5) y `land_heavy` 1,0 +
   `boss_slam` 0,9 (≈ −14,4) (`Guardian.cs:298, 312, 397`). Tapan `hurt` (−19), que es la señal más importante del
   jugador en esa pelea.
3. **Regeneración con `rest` (`ZoneGame.cs:1005`).** `rest` dura 6,1 s y suena cada vez que se recupera un corazón.
   Si `regenPerSecond` > ~0,16 las instancias se solapan (con 6 a la vez la suma sube ~+7,8 dB → ≈ −21,7 continuo) y
   ocupan voces del pool de 16. El valor de `regenPerSecond` está en los datos de la veta; no lo he podido leer, así
   que el solape **no está determinado**.
4. **Pasos del Guardián a 1,0 (−23) en la carrera** frente a los del gigante (−28 … −23): coherente con el tamaño,
   sin problema; se anota solo por consistencia.

### 3.3 Enmascaramiento de la voz y la música
1. **Voz del amigo (−22,1) frente a `theme_grieta` (−25,2 integrado, ~−22 momentáneo):** apenas 0–3 dB de margen. La
   voz (f0 196 Hz, formantes 300 Hz–3 kHz) comparte banda con el litófono y las cuerdas del tema. Riesgo alto de que
   la frase se pierda en Grieta y Bosque. En el pueblo (`prologue_theme` −27,2, ambiente −37) el margen es suficiente.
2. **No hay ducking.** Nada baja la música ni el ambiente durante una frase, un `altar_pickup` (cuyo motivo en Re
   mayor compite con el tema en la misma tonalidad) ni un `rest`.
3. **`boss_rain_warning` reutilizado** como telegrafía de polilla y enjambre: es el aviso del jefe. A −31/−33 no tapa
   nada, pero confunde el significado del sonido.

### 3.4 Lechos que pueden cansar
1. **`water_flow`**: ruido de banda ancha, bucle de 12 s, a −33 sobre una cueva a −32,9 (suma ≈ −30). Es el lecho
   más fuerte y el más uniforme del juego; en una sala larga cansa.
2. **`corruption_hum`**: batido de segunda menor y silbido. A −40 no molesta por volumen, pero es fijo en toda la
   sala (el README prevé volumen por distancia y el código no lo hace) y el bucle es de 12 s.
3. **`charge_loop`** (−30,4, Shepard sin fin): solo mientras se carga; aceptable.

### 3.5 Clips existentes que no suenan
`node_break` (el `NodeEntity` usa `crust_dissolve` 0,9 en `RoomEntities.cs:760`), `ui_open`, `ui_move`,
`ui_confirm`, `voice_giant_01..03`. Los cristales de la lluvia del Guardián de Grieta (`Guardian.cs:534`) caen en
silencio; solo las rocas del derrumbe tienen sonido.

## 4. Sonidos que faltan para lo nuevo

Ninguno de estos ficheros llama a `NucleoAudio` (búsqueda de `NucleoAudio` en `Assets/Nucleo/Scripts`):

| Función | Fichero | Qué falta | Propuesta (nombre, objetivo, multiplicador) |
|---|---|---|---|
| Telegrafías de enemigos | `enemigos.json` | Un aviso propio (no prestado del jefe ni del rechazo) | `enemy_tell_small` (polilla, enjambre, larva) y `enemy_tell_ground` (escarabajo, raíz, brote): −21 (`T_ACT`−2), mult. 0,6 → −25,4 |
| Ataque del brote | `enemigos.json:30` | Escupitajo de semilla | `seed_spit`: −21, 0,6 → −25,4 |
| Ataque de la larva | `enemigos.json:9` | Nada (vacío) | puede seguir mudo si no telegrafía; si lo hace, `enemy_tell_small` |
| Derrota de enemigo | `enemigos.json` | Todos usan `crust_dissolve` (lo mismo que una costra) | `enemy_defeat`: −19, 0,6 → −23,4; enjambre 0,4 → −27 (son 5) |
| Golpe a enemigo | `Enemy.cs:388` | Solo VFX `hit-spark`; el impacto lo cubre `punch_hit` solo si es puñetazo | revisar con el programador si `PunchConnected` cubre enemigos |
| Puerta de glifos | `RoomEntities.cs:993`, `GlyphArt.cs` | Usa `gate_open` del jefe; ningún sonido al leer/activar los glifos | `glyph_wake` (campanilla de piedra, Re mayor): −22, 1,0; `gate_open` a 0,8 |
| Campamento del amigo | `Friend.cs`, `FriendEntity` | Sin sonido propio (ni fuego, ni presencia) | `camp_fire` bucle en `SetAmbience2`: −31 integrado, 0,6 |
| Guardias del prólogo | `Prologue.cs:101` (`GuardEntity`) | Sin pasos, sin alerta, sin derrota | `guard_step` (−26, 0,6), `guard_alert` (−21, 0,8) |
| Carros del prólogo | `Prologue.cs:349` (`CartEntity`) | Solo `resist` 0,4 | `cart_roll` (bucle corto o one-shot −23, 0,8); `resist` a 0,8 |
| Pantalla de título | `TitleScreen.cs` | Ni música ni UI | `SetMusic("prologue_theme")` y cablear `ui_move`/`ui_confirm` |
| Pausa, mapa, veta, habilidades | `PauseMenu.cs`, `MapScreen.cs`, `VetaScreen.cs`, `AbilityPanel.cs` | Sin UI | cablear `ui_open`/`ui_move`/`ui_confirm` (ya existen) |
| Florecer del Corazón | `HeartBloom.cs` | Ningún sonido | `heart_bloom`: −19 (`T_ACT`), 1,0, con ducking de música 0,5 durante 3 s; usar el motivo como `altar_pickup` |
| Música del Bosque | `bosque.json` | Usa `theme_grieta` y `cave_drone` | decisión de audio-director: tema y lecho propios |

Los nombres nuevos son propuestas: el proyecto no tiene guía de nombres de audio de audio-director; siguen el patrón
`snake_case` de los existentes y `_N` para variantes (que `NucleoAudio.Init` agrupa).

## 5. Especificación de mezcla propuesta

### 5.1 Objetivos por categoría (nivel efectivo en juego)

| Categoría | Objetivo efectivo | Comentario |
|---|---|---|
| Voz | −19 momentáneo | 6 dB por encima del momentáneo de la música |
| Golem, acción | −19 … −23 | |
| Golem, pasos/lianas | −27 … −30 | |
| Combate grande (jefe, rotura) | −17 … −19; suma de capas ≤ −15 | |
| Enemigo, telegrafía | −24 … −26 | por encima de música integrada |
| Enemigo, ataque | −24 … −27 | |
| Enemigo, derrota | −22 … −25 | |
| Entorno | −19 … −23 | |
| UI | −28 … −30 | |
| Música | −25 integrado (sin cambios) | ducking −6 dB bajo voz y habilidades |
| Lechos | −33 … −36 integrado; segundo lecho ≤ −35 | |
| Gotas ambientales | −33 … −35 | o quitarlas |

### 5.2 Cambios concretos

**`NucleoAudio.cs`**
| Línea | Ahora | Propuesta | Efecto |
|---|---|---|---|
| 34 `voiceVolume` | 0,7 | **1,0** | voz −22,1 → −19 |
| nuevo | — | ducking: `music` × 0,5 (−6 dB) mientras suena una frase (`Utter`), 0,1 s de ataque y 0,4 s de vuelta | margen voz/música ≈ 9 dB |
| 33 `ambienceVolume` | 0,8 | 0,8 (sin cambio) | |

**`ZoneGame.cs`**
| Línea | Ahora | Propuesta | Efecto |
|---|---|---|---|
| 297 `drip` | 0,35 | **0,7** (o eliminar la llamada) | −39,1 → −33,1 |
| 596 `water_flow` | 0,7 | **0,5** | −33 → −35,9 |
| 597 `corruption_hum` | 0,35 fijo | 0,35–0,6 según la distancia a la corrupción más cercana (lo que ya dice el README) | −40 … −35,3 |
| 1005 `rest` en regeneración | `rest` 0,3 | clip corto nuevo `regen_tick` (≤ 0,8 s, −26) a 0,6, o `ui_confirm` 0,5 mientras no exista | sin solapes de 6 s |
| 1018 `purify_slam` del jefe | 1,0 | **0,6** y retrasarlo ~0,8 s respecto a `boss_defeat` | suma −14 → ≈ −15; el motivo se oye |
| 804, 853 `altar_pickup` | sin ducking | ducking de música 0,5 durante 4,3 s | el motivo no choca con el tema |

**`Guardian.cs`**
| Línea | Ahora | Propuesta |
|---|---|---|
| 298, 312 `boss_shockwave` | 0,7 / 0,8 | **0,55** (suma ≈ −16) |
| 397 `boss_slam` junto a `land_heavy` 1,0 | 0,9 | **0,6** (suma ≈ −15,3) |
| 534 cristales de la lluvia | sin sonido | `crystal_fall` 0,5 (−25) por cristal, máx. 3 a la vez |

**`Prologue.cs`**
| Línea | Ahora | Propuesta |
|---|---|---|
| 400 `resist` del carro | 0,4 | **0,8** (igual que el resto de rechazos) |

**`RoomEntities.cs`**
| Línea | Ahora | Propuesta |
|---|---|---|
| 760 `NodeEntity` | `crust_dissolve` 0,9 | **`node_break` 0,9** (−17,9): el clip existe y está pensado para esto |

**`enemigos.json`** (hasta que existan los clips propios; luego, los de §4)
| Enemigo | Telegrafía | Ataque | Derrota |
|---|---|---|---|
| polilla | 0,25 → **0,6** | 0,35 → 0,5 | 0,6 |
| brote | 0,3 → **0,7** | `drip` 0,7 → **1,0** (provisional; sustituir por `seed_spit`) | 0,6 |
| escarabajo | 0,25 → **0,7** | 0,4 → 0,5 | 0,6 |
| raíz | 0,3 → **0,7** | 0,45 → 0,55 | 0,6 |
| enjambre | 0,2 → **0,5** | 0,3 | 0,45 → 0,4 |

Con `deep_reject` a 0,7 la telegrafía queda en −22,1 y con `boss_rain_warning` a 0,5–0,6 en −23,4 … −25.

**`tools/audio/synth/build.py`**
| Línea | Ahora | Propuesta |
|---|---|---|
| 38 `T_DRIP` | −30 | −27 si se mantienen las gotas ambientales |
| 91 `water_flow` | `T_AMB + 1` (−28) | `T_AMB` (−29) |
| 40 `T_AMB` | −29 | sin cambio |

### 5.3 Concurrencia (no hay límites hoy)
`NucleoAudio` no limita instancias por clip: el pool de 16 roba la más antigua. Propuesta para el programador:
máximo 2 instancias de `boss_slam`, 3 de `crystal_fall`, 2 de `crust_dissolve` dentro de 100 ms (enjambre), 1 de
`rest`, y que el robo nunca quite `hurt`, `death`, `boss_defeat` ni la voz (la voz ya va por fuentes aparte).

## 6. Qué no se ha podido determinar
- Los LUFS reales de cada WAV y qué clips salieron `peak-limited` (hay que ejecutar `tools/audio/build.sh` y leer su
  salida; los impactos graves a −17 son los candidatos).
- Si Unity suma +3 dB a los clips mono 2D en esta versión (6.6) y configuración de salida.
- `regenPerSecond` y por tanto si `rest` se solapa.
- El volumen del sistema de lecho en el pueblo comparado con la cueva más allá de los multiplicadores (el contenido
  de `night_village` no se ha leído).
- Si `GiantController.PunchConnected` se dispara al golpear enemigos (si no, los golpes a enemigos no suenan).

## 7. Siguiente paso
Llevar este documento a **audio-director** para validar los objetivos por categoría y los clips nuevos de §4 (decisión
de paleta). Los cambios de §5.2 en `.cs` son del programador de gameplay/audio; los de `enemigos.json` y `build.py`
son ajustes de datos.
