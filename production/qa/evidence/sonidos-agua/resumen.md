# Sonidos del agua y de la red de raíces (rama sonidos-agua, 2026-12-04)

**Nada de esto se ha escuchado** (no se puede oír desde aquí) y **no se ha abierto Unity ni el juego** (el equipo iba
cargado): ni tests, ni build, ni pase, ni partida. Solo síntesis en Python, medidas numéricas de los WAV y grep.
Sin audio descargado ni de IA generativa: todo sale de `tools/audio/synth/gen_agua_sfx.py` (semillas fijas;
`tools/audio/build.sh cangrejo medusa raices` los regenera).

## Medidas (`medidas.md`, de `analyse_sfx.py`)

**16 de 16 OK**: sin NaN/inf, pico ≤ −1 dBFS (los más altos −1,0: `cangrejo_pinch`, `cangrejo_shell`), 0,56–3,2 s,
RMS de −30,6 a −19,3 dBFS (dentro del rango de los 142 one-shots existentes, −35,4…−8,8), centroides de 66 Hz a
1,4 kHz (nada agudo). Objetivos de sonoridad: avisos −21 LUFS (como los demás `tell_*`), ataques, golpes y derrotas
−19 (como `enemy_defeat`), pasos −26, pantalla de raíces −26 / −28 (como `ui_open` / `ui_move`), hundirse y despertar
−21. `cangrejo_pinch` necesitó suavizar el chasquido (el limitador le quitaba 4 dB y salía 3 dB bajo).

## Conectados (en datos, `Assets/Nucleo/Data/enemigos.json`)

| Criatura | Clave (código) | Antes | Ahora | Volumen |
|---|---|---|---|---|
| cangrejo | `telegraphSound` | `tell_escarabajo` | `tell_cangrejo` | 0,6 |
| cangrejo | `attackSound` | `ram` | `cangrejo_pinch` | 0,5 |
| cangrejo | `deflectSound` (`CangrejoTuning`) | `deep_reject` 0,35 | `cangrejo_shell` | 0,4 |
| cangrejo | `defeatSound` | `enemy_defeat` | `cangrejo_defeat` | 0,6 |
| medusa | `telegraphSound` | `tell_polilla` | `tell_medusa` | 0,5 |
| medusa | `attackSound` | `""` (el pulso no sonaba) | `medusa_discharge` | 0,5 |
| medusa | `defeatSound` | `enemy_defeat` | `medusa_defeat` | 0,6 |

Comprobado con grep: `telegraphSound`/`attackSound`/`defeatSound` (+ `*Volume`) existen en `EnemyTuning`
(`EnemyLogic.cs`), `deflectSound`/`deflectVolume` en `CangrejoTuning` (`LakeEnemyLogic.cs`); `CangrejoEnemy.cs` y
`MedusaEnemy.cs` los tocan en el aviso, el pellizco/pulso y el rebote, `Enemy.cs` la derrota. Los 7 WAV existen.
`NucleoBuild.cs` recoge todos los WAV de `Assets/Audio` al construir; los `.wav.meta` se escribieron a mano (GUID nuevos,
mismo importador que el resto).

## Generados sin gancho en el código (para conectar después)

- `cangrejo_step_1`, `_2`, `_3`: pasitos de lado (no hay evento de paso de enemigo).
- `cangrejo_hit`, `medusa_hit`: golpe recibido (no hay `hitSound` en `EnemyTuning`; la medusa muere de 1 golpe, así que
  el suyo solo sonaría si un día aguanta más).
- Red de raíces (rama `red-raices`, aún no en `main`; hoy usa `ui_open` / `ui_move` / `ui_confirm` y solo un fundido):

| Momento | Clip | Dur. (s) | Dónde iría en `red-raices` |
|---|---|---|---|
| Abrir la pantalla | `raices_open` | 1,94 | `RootScreen.cs` en lugar de `NucleoAudio.Ui("ui_open")` |
| Elegir destino | `raices_select` | 0,56 | `RootScreen.cs` al mover la selección (en lugar de `ui_move`) |
| Hundirse / viajar | `raices_sink` | 2,74 | al confirmar el viaje, con el fundido a negro (`fadeOut` 0,6 s + carga) |
| Despertar | `raices_wake` | 3,19 | al despertar acurrucado en el altar de destino (`fadeIn` 0,7 s) |

Recomendación al conectarlos: ponerlos en `red-raices.json` (`openSound`, `selectSound`, `travelSound`, `wakeSound` y
volúmenes), no en el código.

## Sin comprobar

- Cómo suena nada: timbre, si los dos chasquidos del aviso del cangrejo se leen como pinzas, si la descarga de la
  medusa se distingue de su aviso, la mezcla con `water_flow` y la música de los Lagos.
- Que el juego compile y cargue los clips nuevos (no se abrió Unity). `CreatureSoundTests` ahora incluye las 7 claves del
  cangrejo y la medusa (existen, no son prestadas, one-shots sanos), pero **no se ha ejecutado**.
- Si `raices_sink` (2,7 s) encaja con lo que dura de verdad el fundido y la carga de sala.
