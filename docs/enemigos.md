# Enemigos pequeños: esquema de `Assets/Nucleo/Data/enemigos.json`

Implementa design/mapa/plan-v2.md ("Enemigos") y design/concepto.md ("Decisión de combate", "Decisiones sobre el plan
v2"). Lo lee `Nucleo.Gameplay.EnemyCatalog` (campos que falten = valores por defecto del código). Tiempos en segundos,
velocidades en m/s, distancias en metros (1 casilla = 1 m). Nombres en camelCase, como el resto de JSON del repo.

| Campo | Qué es |
|---|---|
| `pilotReach` | Solo el piloto del recorrido: golpea a un enemigo cuyo cuerpo esté a menos de esto. |

Comunes a `larva`, `polilla` y `brote` (`EnemyTuning`):

| Campo | Qué es |
|---|---|
| `hits` | Golpes que aguanta (larva 2, polilla 1, brote 3). |
| `slamHits` | Golpes que cuenta un golpe purificador cuya onda lo alcanza. |
| `damage` | Corazones que quita su cuerpo al tocarlo (y sus ataques). |
| `knockbackSpeed`, `knockbackTime` | Retroceso al recibir un golpe. |
| `hitFlash` | Duración del destello al recibir un golpe. |
| `hitCooldown` | Tras un golpe no se le puede volver a golpear durante esto (un puñetazo nunca cuenta dos veces). |
| `defeatSeconds` | Lo que tarda en deshacerse en corrupción al ser derrotado. |
| `bodyWidth`, `bodyHeight`, `bodyY` | Caja de golpe (m): ancho, alto y altura de su centro sobre los pies; igualada al tamaño visual (el contacto usa la misma caja al 70 %). |
| `telegraphSound`, `attackSound`, `defeatSound` | Ganchos de sonido: nombres de clip de `NucleoAudio` (vacío = silencio). |
| `telegraphVolume`, `attackVolume`, `defeatVolume` | Volumen de cada gancho. |
| `size` | Tamaño visual (m): la medida de la pose de reposo que cada enemigo usa (largo, envergadura o altura). |
| `paint` | Colores por material del modelo: `material` (nombre en el modelo horneado; `*` = el resto), rampa `shadow`, `mid`, `light`, `high` (hex de la paleta global), `emission` (luz propia en reposo) y `corrupt` (parte corrupta: late y se enciende en el aviso). |

`altarShelterRadius` (raíz del archivo, 3,5 m; "Refugio del altar", regla pura `AltarShelter`): ningún enemigo **empieza** un ataque mientras el gólem está a esa distancia o menos de un altar de la sala (0 = sin refugio; un ataque ya empezado termina); dentro de ese radio tampoco hace daño el contacto con un enemigo (`Enemy.cs`); además, mientras el gólem descansa en el altar no recibe daño de nada que pase por `HurtPlayer` (espinas incluidas).

`look` (`EnemyLook`, común a todos; `design/arte/auditoria-salas.md`, "Enemigos"): `outlineRest` (ancho en metros del
contorno propio en reposo; 0 = ninguno, como el gólem y el amigo), `outlineTelegraph` (ancho del contorno mientras
avisa de un ataque, ~1 píxel de juego), `outlineColor` y `outlineShadow` (su color), `hitColor` (destello al recibir un golpe).

`larva` (`LarvaTuning`): `speed` (velocidad al reptar), `stunTime` (se enrosca y se para tras un golpe).

`polilla` (`PolillaTuning`): `driftX`, `driftY`, `driftPeriod` (la figura de su vuelo alrededor de su sitio);
`triggerRange` (avisa cuando el gólem está más cerca que esto); `telegraph` (aviso: se encoge y brilla, ≥ 0,4 s);
`diveSpeed`, `diveTime` (picado en línea recta hacia donde estaba el gólem); `recover` (descanso tras el picado:
la ventana para castigarla); `returnSpeed` (vuelta a su sitio); `cooldown` (espera antes del siguiente aviso).

`brote` (`BroteTuning`): `range` (solo dispara si el gólem está más cerca que esto en x); `telegraph` (aviso: la vaina
se hincha y brilla, ≥ 0,4 s); `interval` (espera entre disparos); `firstDelay` (primera espera); `spit`, `recover`
(el escupitajo y la pausa tras él); `seedFlight` (tiempo de vuelo de la semilla: el arco se calcula para caer donde
estaba el gólem), `seedGravity`, `seedRadius`, `seedLife`.

Regla comprobada por tests (`Assets/Tests/EditMode/EnemyLogicTests.cs`): ningún aviso por debajo de
`EnemyCatalog.MinTelegraph` (0,4 s), daño 1 corazón.

Modelos: Quaternius (CC0) horneados con `tools/art/bake_creature.py` y adaptados con `tools/art/reshape_creature.py`
(polilla: alas agrandadas a alas de polilla; brote: sin el sombrero; larva: más ancha y baja) a `Assets/Art/Models/Creatures/*.bytes`
(créditos en `Assets/Art/CREDITS.md`). Leyenda de salas: `e` larva, `o` polilla, `b` brote (tools/design/salas_lib.py).
