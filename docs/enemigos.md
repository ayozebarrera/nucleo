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

Refugio del altar: ya no existe (quitado el 2026-12-03). **Salas de descanso** (decisión del desarrollador, 2026-12-03, como los bancos de Hollow Knight): cada altar de descanso `S` está en una sala propia, pequeña, sin enemigos ni peligros (espinas, jefe). Los de G4 y B4 pasaron a **G13** y **B13**. El lint de salas lo vigila (`descanso-con-peligro`); una partida guardada antes en G4 o B4 despierta en su sala de descanso (`restRoom` de la sala). Mientras el gólem descansa en el altar sigue sin recibir daño de nada que pase por `HurtPlayer`.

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
(créditos en `Assets/Art/CREDITS.md`). Leyenda de salas: `e` larva, `o` polilla, `b` brote, `q` escarabajo, `g` raíz, `j` enjambre, `z` cangrejo, `u` medusa, `s` murciélago de raíz (tools/design/salas_lib.py).

## Enemigos de los Lagos (design/zonas/lagos-turquesa.md, "Enemigos de los Lagos: de uno en uno")

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/LakeEnemyLogic.cs` (tests: `Assets/Tests/EditMode/LakeEnemyLogicTests.cs`).

`cangrejo` (`CangrejoTuning`, letra `z`, `CangrejoEnemy`): `speed` (anda de lado entre los dos bordes de su suelo,
orilla, repisa o fondo bajo el agua); `triggerRange`, `triggerHeight` (avisa si los pies del gólem están a menos de esto
en x y en y); `telegraph` (pinzas arriba, ≥ 0,5 s); `pinch` (el pellizco); `pinchReach`, `pinchHeight` (alcance del
pellizco por delante del cuerpo); `recover` (la única ventana en que se le pega, y solo de frente); `cooldown`;
`stompMargin`, `stompBounce` (caerle encima o el Pisotón: el gólem rebota y salta una chispa, **sin daño**: el
caparazón de cristal está arriba, `CrabRules.StompHits` = 0); `deflectSound`, `deflectVolume` (puñetazo que rebota).
Valores: 3 golpes, 0,9 m/s, 3 m, aviso 0,5 s, pellizco 0,25 s y 1,3 m, recogida 0,6 s, espera 1 s.

`medusa` (`MedusaTuning`, letra `u`, `MedusaEnemy`): `bobY`, `bobPeriod` (deriva vertical, 0,7 m y 3 s); `interval`
(ciclo de luz, 4 s: calma, brillo, pulso); `telegraph` (brilla más, 0,6 s); `pulse` (lo que dura el pulso, 0,3 s);
`pulseRadius` (2 m). Daña al tocarla; 1 golpe. Cada medusa lleva su propio desfase, nunca laten a la vez.

Modelos (sin modelos nuevos; los del proyecto, recoloreados en enemigos.json): cangrejo = el del escarabajo
(Quaternius "Spider", CC0) con caparazón turquesa cristal; medusa = el de la polilla (Quaternius "Wasp", CC0) de
frente y en turquesa pálido. Ninguno de los dos es un cangrejo o una medusa de verdad: pendiente de un modelo CC0
propio. `y` (anguila de las pozas) sigue sin implementar: RoomView no la coloca.

## Enemigo de La Sima (tools/design/salas_sima.py, S2 y S4)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/SimaEnemyLogic.cs` (`BatBrain`, `BatRules`, `Swoop`; tests:
`Assets/Tests/EditMode/SimaEnemyLogicTests.cs`); en juego `MurcielagoEnemy`.

`murcielago` (`MurcielagoTuning`, letra `s`): cuelga boca abajo del techo (se pone en la celda de aire justo bajo el
techo; se agarra al primer techo sobre ella). Ciclo: colgado → despierta (aviso: tiembla, abre y bate las alas, ojos y
membranas se encienden, ≥ 0,4 s) → se suelta y se da la vuelta en un picado en U que pasa por la altura del gólem →
aletea despacio donde acabó (la ventana para castigarlo) → vuelve volando y se cuelga otra vez. Solo despierta estando
colgado; un picado que toca roca acaba antes; un golpe que no lo derriba corta el aviso o el picado y vuelve a su sitio.
Campos: `hangDrop` (cuelga de su propia raíz muerta, esto por debajo del techo: pegado al techo quedaba en el borde de arriba del encuadre); `triggerRange` (despierta si el cuerpo del gólem está a menos de esto en x de su percha...), `triggerDepth`
(...y por debajo, a no más de esto); `telegraph` (el despertar); `swoopTime` (lo que dura el picado); `swoopMinHalf`,
`swoopMaxHalf` (media anchura de la U: la distancia al gólem, entre estos dos; con el gólem justo debajo sigue habiendo
picado); `endDrop` (el arco acaba esto por debajo de la percha, al otro lado); `recover` (aleteo tras el picado);
`returnSpeed` (vuelta a la percha); `cooldown` (colgado antes de poder despertar otra vez).
Valores: 1 golpe, 1 corazón, 1,6 m, 3 m, 14 m, aviso 0,6 s, picado 1,2 s, U de 2,5 a 5 m, 1,5 m, aleteo 1 s, 3,5 m/s, 1,6 s.
Cada murciélago empieza con su propia espera (0,4–1,2 s), así dos en la misma sala no despiertan a la vez.

Modelo: Quaternius "Bat" (CC0, vía Poly Pizza), horneado con `tools/art/bake_creature.py` (clips fly, attack, hit,
death) y con la pose `hang` añadida por `tools/art/reshape_creature.py --still fly@2=hang` (el fotograma de vuelo con
las alas abajo; el juego lo da la vuelta). Pintado en enemigos.json: cuerpo y vientre en la rampa de corteza (como la
polilla), membranas de las alas y ojos como partes corruptas (violeta y magenta que laten y se encienden en el aviso).
