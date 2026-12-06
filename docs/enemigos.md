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
(créditos en `Assets/Art/CREDITS.md`). Leyenda de salas: `e` larva, `o` polilla, `b` brote, `q` escarabajo, `g` raíz, `j` enjambre, `z` cangrejo, `u` medusa, `y` anguila, `W` draco de cornisa, `s` murciélago de raíz, `x` escoria, `d` centinela (tools/design/salas_lib.py).

**Jefes (7 salas de jefe, al día 2026-12-04):** G11 Guardián de la grieta (gólem guardián, `guardian-grieta.json`),
B10 Guardiana del bosque (`ForestGuardian`, `guardian-bosque.json`), L8 Serpiente de cristal, F6 El Capataz, R9 Último
Centinela, M3 El Ahogado y N2 Sombra del núcleo (secciones abajo). Cada jefe vencido da un núcleo de guardián
(`design/sistemas/economia-y-mejoras.md` § 12). Piloto de combates: `production/qa/jefes.md`.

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

`anguila` (`AnguilaTuning`, letra `y`, `AnguilaEnemy`; lógica `EelBrain`/`EelRules`): vive en una madriguera de roca
alrededor de su celda, que tiene que tocar roca (pared, suelo o techo; lint `anguila-sin-roca`). `triggerRange` (avisa
si el punto más cercano del cuerpo del gólem está a menos de esto del agujero, 4 m); `telegraph` (dos ojos se encienden
en la madriguera, 0,6 s; el lado queda fijado aquí: hacia el agua si el agujero está en una pared, hacia el gólem si
hay agua a los dos lados); `lungeLength`, `lungeTime` (dardo recto, 4 m o el agua que haya, 0,28 s); `stripHeight`
(franja de 1 m: se pasa por encima o por debajo); `extended` (estirada y gastada, 0,8 s: la ventana de castigo);
`retreatSpeed`, `cooldown` (se recoge a 3,5 m/s y espera 1,2 s dentro); `lurkOut`, `rippleRate` (motas del aviso).
Dentro de la madriguera no se la toca ni hace daño; un golpe durante el dardo lo corta. 2 golpes. El cuerpo va sujeto
por la cola al agujero y se estira con el alcance (la vista escala el modelo a lo largo).

Modelos (Quaternius, CC0; `Assets/Art/CREDITS.md`): cangrejo = "Crab Enemy" aplanado y partido en caparazón, pinzas y
patas; medusa = sombrero de "Mushroom" más cinco "Tentacle", compuesta y animada por `tools/art/compose_medusa.py`;
anguila = "Piranha" estirada. Sonidos (enemigos.json, 2026-12-04): los tres tienen los suyos. Anguila: `tell_anguila`,
`anguila_dart`. Cangrejo (`tools/audio/synth/gen_agua_sfx.py`): `tell_cangrejo` (pinzas arriba, dos chasquidos),
`cangrejo_pinch` (pellizco), `cangrejo_shell` (puñetazo que rebota, `deflectSound`), `cangrejo_defeat`. Medusa:
`tell_medusa` (la luz se carga), `medusa_discharge` (el pulso; antes sonaba en silencio), `medusa_defeat`. Generados
pero sin gancho en el código todavía: `cangrejo_step_1..3`, `cangrejo_hit`, `medusa_hit`
(`production/qa/evidence/sonidos-agua/resumen.md`). Ninguno escuchado. Dónde viven hoy en los Lagos: `design/zonas/lagos-turquesa.md`, "Construido (2026-12-04)". Evidencia: `production/qa/evidence/enemigos-agua/`.

## Enemigo de La Cornisa (tools/design/salas_cornisa.py, K1, K3 y K5)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/CornisaEnemyLogic.cs` (tests:
`Assets/Tests/EditMode/CornisaEnemyLogicTests.cs`).

`draco` (`DracoTuning`, letra `W`, `DracoEnemy`; modelo Quaternius "Dragon", CC0): monta el viento a la altura de su
celda (ponerlo 4 m o más sobre la cornisa). `sightRange`, `sightDepth` (ve al gólem a menos de 9 m en x y hasta 9 m por
debajo, nunca por encima); `followSpeed`, `leash` (lo sigue desde arriba a 3,2 m/s, más lento que el gólem, hasta 8 m
de su sitio); `alignRange` (avisa cuando está a 0,8 m de su vertical); `telegraph` (se inclina de morro y se enciende,
0,65 s, quieto: el picado no gira, basta apartarse); `stoopSpeed`, `maxDrop` (picado vertical a 16 m/s hasta la roca o
10 m); `recover` (aturdido donde cayó, 1,2 s: la ventana de castigo); `riseSpeed`, `cooldown` (sube a 4 m/s y espera
1,4 s); `bobY`, `bobPeriod` (vaivén del viento, solo aspecto). Solo pica desde su altura. 2 golpes. Sonidos propios:
`tell_draco` y `draco_stoop` (sin escuchar).

## Enemigo de La Sima (tools/design/salas_sima.py, S2 y S4)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/SimaEnemyLogic.cs` (`BatBrain`, `BatRules`, `Swoop`; tests:
`Assets/Tests/EditMode/SimaEnemyLogicTests.cs`); en juego `MurcielagoEnemy`.

`murcielago` (`MurcielagoTuning`, letra `s`): cuelga boca abajo del techo (se pone en la celda de aire justo bajo el
techo; se agarra al primer techo sobre ella). Ciclo: colgado → despierta (aviso: abre las alas y las pliega hacia atrás
contra el cuerpo, se recoge hacia la percha con la cabeza vuelta al gólem y los ojos se encienden, ≥ 0,4 s) → se suelta
y cae de cabeza con las alas plegadas; el cuerpo sigue la U del picado (giro limitado, nunca una voltereta en el sitio)
y abre las alas para remontar desde el fondo →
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

## Serpiente de cristal (jefa de los Lagos, L8; `Assets/Nucleo/Data/serpiente.json`)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/SerpentLogic.cs` (`SerpentConfig`, `SerpentArena`, `SerpentChain`,
`SerpentPaths`, `SerpentBrain`; tests: `Assets/Tests/EditMode/SerpentLogicTests.cs`); vista en
`Assets/Nucleo/Scripts/World/CrystalSerpent.cs`. Sustituye al gólem guardián provisional; la recompensa y la bandera
`flag:L8:boss` siguen igual (`ZoneGame.OnBossDefeated`).

**Cuerpo por segmentos** (prueba del método para jefes no humanoides): cadena *follow-the-leader*: la cabeza deja un
rastro y cada segmento va a una distancia fija detrás de ella sobre ese rastro, así el cuerpo repite exactamente el
camino de la cabeza; los segmentos se estrechan hasta la cola (`SegmentScale`). Modelos CC0 del proyecto, recoloreados
con la paleta del cangrejo: espina = Quaternius `Rock_Medium_1..3` (piedra oscura del lago); placas de cristal turquesa
= Kenney `rock_tallA/B/C` (cresta dorsal inclinada hacia la cola, placas de flanco alternas, aleta de la cola);
cabeza = `Rock_Medium_3` (cráneo) y `Rock_Medium_2` (mandíbula con bisagra) con corona de `rock_tall` y colmillos;
ojos = Quaternius `Pebble_Round_1` en magenta de corrupción que brilla. Ninguna primitiva de Unity visible.

Campos: `punchDamage` (vida por puñetazo en la cabeza, 2,4 → 42 golpes), `damage` (1 corazón), `phase2Health` (50),
`phase2TelegraphMult`, `phase2GapMult` (fase 2: avisos ×0,85 y esperas ×0,7; nunca por debajo de
`EnemyCatalog.MinTelegraph`), `defeatPurifyDelay`; cuerpo `segments`, `segmentSpacing`, `tailScale`, `headSize`,
`neckSize`; nado `swimSpeed`, `swimDepth`, `swimBob`, `swimBobRate`, `keepDistance`, `rushSpeed`, `wakeDistance` (20 m en horizontal desde su sitio, a cualquier altura o profundidad: despierta al acercarse al borde de la orilla de llegada o al cruzar por el fondo); ritmo
`firstAttackDelay`, `attackGap`; `seed` (sus elecciones se repiten igual cada partida).

Ataques (nunca el mismo dos veces seguidas):
- **Salto** (`dive*`): ondas y salpicaduras en la superficie donde va a salir (aviso 1 s), sale justo detrás del héroe
  y cruza en arco por encima (`diveSpan` 9 m, `diveTime` 1,25 s). Respuesta: apartarse de las ondas hacia atrás.
- **Barrido** (`sweep*`, solo si el héroe está en una orilla o islote con borde al agua): se alza junto al borde más
  lejano, echa la cabeza atrás brillando con la boca abierta (aviso 1 s) y barre bajo sobre la repisa
  (`sweepHeight` 1 m sobre ella, 0,45 s). Respuesta: saltarlo.
- **Escupitajo** (`spit*`): se alza en agua abierta a 5–9 m, por encima de la repisa del héroe, boca brillando (aviso
  0,9 s), y escupe 3 esquirlas de cristal en arco (5 en fase 2) que caen alrededor del héroe. Respuesta: moverse.

Tras cada ataque la cabeza **descansa aturdida** en el borde de una repisa (`restTime` 1,5 s, `restOut`, `restAbove`):
la ventana de castigo. Solo la cabeza recibe golpes; un puñetazo al cuerpo rebota en las placas con una chispa (como el
caparazón del cangrejo). Contacto: la cabeza mientras avisa o ataca; todo el cuerpo fuera del agua durante el salto y el
barrido. Derrota: la armadura de cristal estalla (corona y placas de flanco salen volando), la espina se hunde al fondo
y, a `defeatPurifyDelay`, la purificación cierra el combate. Al volver a la sala, su esqueleto purificado yace en el
fondo del lago. Mientras dura el combate la cámara baja para que se vea la superficie del agua (las ondas son el aviso).

Capturas (QA): `-nucleoBossAttack dive|sweep|spit` fuerza un ataque; `-nucleoBossKillAt <s>` la derrota a los s segundos
de despertar. Evidencias: `production/qa/evidence/serpiente/`.

## El Capataz (jefe de Los Hornos, F6; `Assets/Nucleo/Data/capataz.json`)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/ForemanLogic.cs` (`ForemanConfig`, `ForemanRules`, `ForemanBrain`; tests:
`Assets/Tests/EditMode/ForemanLogicTests.cs`); vista en `Assets/Nucleo/Scripts/World/ForemanBoss.cs`. Sustituye al gólem
guardián provisional de F6; la recompensa (CARGA en el altar), la bandera `flag:F6:boss` y el núcleo de guardián siguen
igual (`ZoneGame.OnBossDefeated`).

**Cuerpo**: el capataz corrupto de la forja del pueblo de piedra, un bruto de 4,4 m. Modelo CC0 animado: Quaternius
"Giant" (`Assets/Art/Models/Creatures/capataz.bytes`; `Assets/Art/CREDITS.md`), horneado con sus clips (Idle, Attack→Slam,
Run, Walk, Death, HitRecieve→Hit), partido por huesos en cabeza, brazos, piernas y cuerpo, con la cabeza más pequeña y
brazos de bruto (`reshape_creature.py --grow Arms=1.1,1.3`), a media escala para que las grietas del shader salgan
grandes. Basalto oscuro con **grietas de brasa** que laten (`_CrackGlow` de NucleoToon), ojos fundidos (Quaternius
`Pebble_Round_1`), cristales violeta de corrupción en hombros y espalda (los mismos que los enemigos), y el **puño-maza de
escoria** (Kenney `rock_largeB` con una esquirla de brasa) clavado al vértice del puño derecho; costra de escoria en el
izquierdo. Se ve de tres cuartos hacia la cámara (`FacingYaw` 145°). Ninguna primitiva de Unity.

Campos: `punchDamage` (2,8 → 36 puñetazos), `damage` (1 corazón: ondas y escoria), `slamHearts` 2 y `chargeHearts` 2 (el martillazo y la embestida, `economia-y-mejoras.md` § 13.3), `phase2Health` (50), `phase2TelegraphMult` 0,85,
`phase2GapMult` 0,75 (avisos nunca por debajo de `EnemyCatalog.MinTelegraph`), `defeatPurifyDelay` 2,4; cuerpo `height`,
`bodyWidth`; paso `walkSpeed` 1,8, `keepDistance` 4,5, `firstAttackDelay` 1,4, `attackGap` 1; `slamRange` 6,5 y
`chargeMinDistance` 5 (qué ataque se abre según la distancia: si valen los dos, al azar y nunca el mismo dos veces
seguidas); `seed`.

Ataques:
- **Martillazo** (`slam*`): levanta los puños, el puño-maza brilla y suelta chispas (aviso 0,9 s), y los baja delante de
  él (`slamReach` 2,4 m, caja `slamWidth` 2,6 × `slamHeight` 2,4, 0,18 s). Del golpe salen **dos ondas de escoria** por el
  suelo, una a cada lado (`shockSpeed` 9 m/s, `shockHeight` 0,7 m, hasta `shockRange` 16 m). Respuesta: no estar bajo el
  puño y saltar la onda. Castigo: se queda doblado con los puños en el suelo `slamRecover` 1,4 s.
- **Embestida** (`charge*`): rasca el suelo con los pies como un toro, con polvo y brasas detrás (aviso 1 s), y cruza la
  sala con el hombro por delante hasta `chargeOvershoot` 5 m más allá del héroe (parado a `chargeWallMargin` 1,6 m del
  muro) a `chargeSpeed` 11 m/s; su caja de daño mide `chargeHurtHeight` 1,7 m (se salta por encima). Castigo: aturdido
  `chargeRecover` 1,2 s, o `chargeCrashRecover` 1,8 s si se estrelló contra el muro.
- **Escoria** (fase 2, ≤ 50 %): cada martillazo suelta escoria del techo sobre `slagCount` 3 puntos alrededor del héroe
  (`slagSpacing` 3,4 m, bultos de `slagWidth` 1,3 m: huecos de 2,1 m para quedarse). Aviso: gotas fundidas y chispas en
  el suelo, polvo que cae y el bulto que tiembla arriba (`slagWarn` 1 s, cada uno `slagStagger` 0,22 s después del
  anterior); luego cae a `slagFallSpeed` 22 m/s.

Contacto: solo el martillo al caer, las ondas, la embestida y la escoria; atravesarle andando no hace daño. Todo puñetazo
cuenta (barra de vida). Derrota: se enfría (las grietas de brasa se apagan a fisuras oscuras), se agrieta (estallidos por
el cuerpo), los cristales salen volando, cae, y la luz de la fragua pasa de brasa a un cálido más tranquilo
(`cool*`, mezcla `ZoneLight.SetOverride` en `coolFade` 3 s). A `defeatPurifyDelay`, la purificación cierra el combate. Al
volver a la sala yace frío y purificado, con la luz templada.

**Arena con forma** (`design/mapa/salas-repetitivas.md` P10, tanda D): F6 tiene **dos crisoles** hundidos en el suelo
(1 m, a los lados; `ForemanBoss` los lee de la fila del suelo con `Gameplay/ArenaFloor.cs`) y una **pasarela alta** en
medio, colgada de dos cadenas, 5 m sobre el suelo (pasa por debajo; libra la embestida y las ondas, no la escoria del
techo). Los crisoles se llenan de escoria fundida y se vacían a **ritmo fijo** mientras dura el combate
(`ForemanRules.Crucible`): cada `crucibleCycle` 7 s, `crucibleWarn` 1,2 s de aviso (burbujas, chispas, el brillo
sube) y `crucibleBurn` 2,6 s quemando (`crucibleHearts` 1, hasta `crucibleHeat` 1,4 m sobre su fondo; echa hacia el
centro); el segundo empieza `crucibleOffset` 0,5 ciclos después: se alternan, nunca queman a la vez. Fríos antes de
empezar y después de vencerle. Él no pisa los crisoles (su suelo es el de entre ellos).
- **Empujón** (`shove*`, a ≤ `shoveRange` 3,6 m): clava los pies con el hombro bajo, echándose atrás (aviso 0,8 s) y
  empuja con el hombro (`shoveLunge` 1,2 m, caja `shoveReach` 2 × `shoveHeight` 2,4, 0,22 s). Sin corazones: lanza al
  gólem `shoveSpeed` 12 m/s hacia fuera (hacia los crisoles) y `shoveLift` 3,5 hacia arriba. **Plantado** (en el suelo
  y sin andar: el stick por debajo de `plantedDeadZone` 0,2) el gólem no se mueve: el Capataz rebota en su peso y queda
  aturdido `shoveBlockedRecover` 1,9 s (castigo largo; si empuja, `shoveRecover` 0,8 s). Respuesta: quedarse quieto, o
  saltar lejos del crisol.

Capturas (QA): `-nucleoBossAttack slam|charge|shove` fuerza un ataque; `-nucleoBossKillAt <s>` la derrota; `-nucleoBossHealth
<h>` empieza el combate con esa vida (fase 2). Evidencias: `production/qa/evidence/capataz/`.

## El Último Centinela (jefe de Las Ruinas del gigante, R9; `Assets/Nucleo/Data/centinela-jefe.json`)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/WardenLogic.cs` (`WardenConfig`, `WardenRules`, `WardenBrain`; tests:
`Assets/Tests/EditMode/WardenLogicTests.cs`); vista en `Assets/Nucleo/Scripts/World/WardenBoss.cs`. Sustituye al gólem
guardián provisional de R9; la recompensa (MEMORIA_4), la bandera `flag:R9:boss` y el núcleo de guardián siguen igual
(`ZoneGame.OnBossDefeated`).

**Cuerpo**: el último guardián del templo del gigante, el abuelo antiguo del centinela `d`: un vigía de piedra clara de
4,4 m. Modelo CC0 animado: Quaternius "Animated Robot" (`Assets/Art/Models/Creatures/centinela_jefe.bytes`;
`Assets/Art/CREDITS.md`), horneado con `bake_creature.py --rigid` (sus piezas van pegadas a los huesos sin piel), clips
Idle, Punch, Walk, Death, Sit, No; casco reducido a la mitad y asentado sobre el torso, cuerpo estirado en alto
(`reshape_creature.py --scale y=1.3`). Piedra tallada con **runas turquesa** que laten (`_CrackGlow` en turquesa), visor
convertido en la **lente de runa**, cresta de piedra en el casco (Kenney `rock_tallB`), **escudo-torre** de losa del templo
(Kenney `stone_largeA` con una runa de `rock_tallC`) en el brazo cercano a la cámara, costra de piedra en el otro puño y
cristales violeta de corrupción en la espalda. Ninguna primitiva de Unity.

Campos: `punchDamage` (3 → 34 puñetazos que entran), `damage` (1 corazón: rayo y pilares), `bashHearts` 2 y `leapHearts` 2 (el escudazo y el salto, § 13.3 de la economía), `phase2Health` (50), `phase2TelegraphMult`
0,85, `phase2GapMult` 0,75, `defeatPurifyDelay` 3; cuerpo `height` 4,4, `bodyWidth` 1,9; paso `walkSpeed` 1,5,
`keepDistance` 5, `firstAttackDelay` 1,5, `attackGap` 1,1; `turnDelay` 0,6, `aboveMargin` 0,4; `seed`. Camina solo por el
suelo que lo sostiene (el foso de R9 queda fuera); su rayo llega hasta los muros de la sala.

**Escudo de runas**: de frente, el puñetazo rebota con una chispa y un golpe sordo (como el `d`). Entra por la **espalda**
(el héroe pega mirando hacia donde mira él: atravesarle andando no hace daño y tarda `turnDelay` en girarse), desde
**arriba** o en cualquier **castigo**.

Ataques (nunca el mismo dos veces seguidas; cuáles se abren depende de la distancia):
- **Rayo de runa** (`beam*`, desde `beamMinDistance` 3 m): la lente se carga y una **línea tenue** marca la altura del
  rayo (aviso 1 s); el rayo corre de la lente al muro 0,45 s. **Bajo** (`beamLowBottom` 0,15, grosor 0,85): saltarlo.
  **Alto** (`beamHighBottom` 2,55, por encima del héroe de pie, 2,3 m): quedarse en el suelo. Castigo: la lente se
  recalienta y humea `beamRecover` 1,3 s.
- **Golpe de escudo** (`bash*`, hasta `bashRange` 4,5 m): echa atrás el guantelete con las runas encendidas (aviso 0,8 s)
  y embiste `bashLunge` 1,2 m (caja `bashWidth` 2,4 × `bashHeight` 2,8 a `bashReach` 2,2). Castigo `bashRecover` 1,1 s.
- **Salto** (`leap*`, desde `leapMinDistance` 6 m): se agacha y un **círculo de runas** marca dónde caerá, sobre el héroe
  (aviso 1 s); salta en arco (`leapTime` 0,75, `leapHeight` 4) y cae con caja `leapLandWidth` 3 × `leapLandHeight` 1,6.
  Cae mirando hacia donde saltó: de espaldas al héroe que se apartó. Castigo agachado `leapRecover` 1,3 s.
- **Pilares de runa** (fase 2, ≤ 50 %): planta el puño y despierta `pillarCount` 4 pilares de piedra (Kenney
  `pillar-stone` con remate de runa) repartidos a `pillarMargin` 3,5 m de los muros (`awakenTime` 1,6 s, sin atacar).
  Cada `pillarCycle` 6,5 s laten **en secuencia** (`pillarStagger` 0,7 s; el orden alterna de un lado al otro): cada uno
  se enciende de abajo arriba (`pillarWarn` 0,9 s) y suelta un pulso de luz (`pillarPulseWidth` 2,6 × `pillarPulseHeight`
  3,2, `pillarPulseTime` 0,3 s). Entre pilares quedan ~6,7 m para estar a salvo.

Contacto: solo el rayo, el golpe, el salto (al caer) y los pulsos. Derrota: las runas se apagan **una a una** (lente,
casco, brazos, escudo, cuerpo, piernas; `runeOutStep` 0,35 s, y con ellas los pilares), los cristales salen volando, se
**arrodilla** y queda en **estatua** de piedra gris. Al volver a la sala sigue arrodillado, estatua.

Capturas (QA): `-nucleoBossAttack beamlow|beamhigh|bash|leap` fuerza un ataque; `-nucleoBossKillAt <s>` la derrota;
`-nucleoBossHealth <h>` empieza con esa vida (fase 2). Evidencias: `production/qa/evidence/centinela-jefe/`.

## La Sombra del núcleo (jefe final, N2; `Assets/Nucleo/Data/sombra.json`)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/ShadowLogic.cs` (`ShadowConfig`, `ShadowRules`, `ShadowBrain`; tests:
`Assets/Tests/EditMode/ShadowLogicTests.cs`); vista en `Assets/Nucleo/Scripts/World/ShadowBoss.cs`. Sustituye al gólem
guardián provisional de N2; la recompensa, la bandera `flag:N2:boss`, el núcleo de guardián y el paso a N3 (y al final)
siguen igual (`ZoneGame.OnBossDefeated`).

**Cuerpo** (`design/narrativa/final.md`: una sombra del gigante hecha de corrupción): el **propio gólem del jugador**
(`StoneGiant`, modelo CC-BY "Golem" de Darwin Yamamoto, ya acreditado) a 6 m (2,5 × los 2,4 m del jugador), en violeta
casi negro con **venas de corrupción** violeta que laten (`_CrackGlow` de NucleoToon), **cristales violeta-magenta** de
Kenney `rock_tallA/B/C` (CC0) saliendo de la espalda, los hombros y los antebrazos (crecen al cambiar de fase), ojos y
núcleo que brillan (Quaternius `Pebble_Round_1`), gotas de corrupción que caen de su cuerpo. Sin musgo: se distingue del
jugador por el color (violeta frente a gris y verde) y el tamaño. Está 2,6 m por detrás del plano del héroe para que su
brazo cercano no lo tape. Ninguna primitiva de Unity.

**Imita los movimientos del jugador** con sus mismas poses (`StoneGiant.GiantPose`): puñetazo, pisotón, embestida y
lanzar (orbes oscuros: la piedra lanzada del jugador, `ProcMesh.Rock`, con púas de cristal).

Campos: `punchDamage` 2,2 (→ 46 puñetazos), `damage` 1 corazón (ondas, orbes y pinchos), `punchHearts`, `stompHearts` y `chargeHearts` 2 (puñetazo, pisotón y embestida, § 13.3 de la economía), `phase2Health` 66, `phase3Health` 33, avisos ×0,92 / ×0,85
y esperas ×0,85 / ×0,7 en fases 2 / 3 (avisos nunca por debajo de `EnemyCatalog.MinTelegraph`), `phaseShiftTime` 1,4
(rugido al entrar en fase: no ataca), `defeatPurifyDelay` 3,2; cuerpo `height` 6, `bodyWidth` 2,8; paso `walkSpeed` 2,2,
`keepDistance` 6, `firstAttackDelay` 1,5, `attackGap` 1,1; `seed`. Nunca el mismo ataque dos veces seguidas; el primer
ataque de cada fase es el nuevo (embestida en la 2, o lanzar si el héroe está cerca; suelo en la 3).

Fase 1 (100–66):
- **Puñetazo** (`punch*`, a ≤ `punchRange` 7,5 m): echa el puño atrás y arriba, inclinado hacia atrás, con chispas en el
  puño (aviso 0,8 s); se lanza `punchLunge` 2,4 m y golpea bajo, a la altura del héroe (caja `punchReach` 2,6 ×
  `punchHeight` 2,6, 0,22 s). Respuesta: retroceder. Castigo: queda volcado con el puño en el suelo `punchRecover` 1,1 s.
- **Pisotón** (`stomp*`): se agacha, brazos recogidos, el núcleo arde; en el suelo aparece la marca violeta de donde
  caerá (el sitio del héroe al avisar) (aviso 0,9 s); salta (`stompApex` 3,6 m, `stompAir` 0,75 s, cae deprisa, pies
  primero) y al caer suelta **dos ondas de cristal** (`shockSpeed` 8,5, alto 0,7, hasta 14 m). Respuesta: salir de la
  marca y saltar la onda. Castigo: aplastado, manos en el suelo `stompRecover` 1,3 s.

Fase 2 (66–33), además:
- **Embestida** (`charge*`, a ≥ 5 m): se echa atrás con el hombro bajo y rasca el suelo (aviso 1 s) y cruza la sala a
  `chargeSpeed` 12 m/s hasta 5 m más allá del héroe; caja de 1,8 m (se salta). Castigo 1,2 s (1,8 s si choca con el muro).
- **Lanzar** (`throw*`, a ≥ 3 m): levanta la mano y un orbe oscuro crece en ella (aviso 0,9 s); lanza `throwCount` 3 orbes
  (4 en fase 3) en arco sobre el héroe y a ±`throwSpacing` 3,2 m; cada uno marca su sitio en el suelo al salir y tarda
  `throwFlight` 1,1 s (+0,12 s cada uno). Respuesta: ponerse entre marcas. Castigo `throwRecover` 1,1 s.

Fase 3 (33–0), además: se **fragmenta** (trozos de su cuerpo se desprenden y flotan) y
- **Suelo corrupto** (`floor*`): se arrodilla y clava los dos puños en el suelo (0,7 s); el suelo se divide en tramos de
  `sectionWidth` 4 m y uno de cada dos (siempre el del héroe) **late en violeta** `floorWarn` 1,2 s; luego salen púas de
  cristal (`spikeHeight` 1,2 m) durante `floorActive` 0,6 s. Los tramos seguros son igual de anchos. Él sigue arrodillado
  todo ese tiempo y `floorRecover` 1,8 s más: la mayor ventana de castigo.

Contacto: solo el puño al golpear, la caída del pisotón, la embestida, las ondas, los orbes y las púas; atravesarlo
andando no hace daño. Derrota: se alza abriendo los brazos, sus venas pasan de violeta a luz cálida, los cristales salen
volando, se hunde en sí mismo como una columna de luz y **motas de luz fluyen hacia la puerta del núcleo** (N3); a
`defeatPurifyDelay` la purificación cierra el combate. Al volver a la sala no queda nada de la sombra.

**El suelo del núcleo** (`design/mapa/salas-repetitivas.md` P10, tanda D): en medio de N2 hay un foso de 6 m y 2 de
hondo bajo **tres losas** que `ShadowBoss` pone encima (la losa `M` comparte bandera con todas, `mech:G2-G8`: la rotura
va en código). Al **pasar a la fase 3** (`floorBreakPhase` 3, `ShadowBrain.FloorBroke`) las rompe con el rugido: caen
al foso, abajo se ve el **resplandor rojo del núcleo** y él salta a la orilla más cercana (`pitLeapApex` 2,6 m). La fase
3 se pelea en **dos orillas**: andando y con el puñetazo se para en el borde (`ShadowRules.KeepBank`); la embestida
cruza el foso (una zancada para él) y ni ella ni el pisotón acaban dentro (`ShadowRules.OffPit`). El foso abierto quema
(`pitHearts` 1 hasta `pitHeat` 1,2 m sobre su fondo; echa hacia la orilla): se salta o se sale trepando (2 m). Vencida,
el foso queda abierto con el resplandor cálido. Captura: `-nucleoBossHealth 25` (la rotura con el rugido).

Capturas (QA): `-nucleoBossAttack punch|stomp|charge|throw|floor` fuerza un ataque; `-nucleoBossKillAt <s>` la derrota;
`-nucleoBossHealth <h>` empieza con esa vida (con el rugido de entrada en esa fase). Evidencias:
`production/qa/evidence/jefe-final/` (idle, punch, stomp, charge, throw, shift, floor, defeat).

## El Ahogado (jefe de Aguas muertas, M3; `Assets/Nucleo/Data/ahogado.json`)

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/DrownedLogic.cs` (`DrownedConfig`, `DrownedRules`, `DrownedBrain`; tests:
`Assets/Tests/EditMode/DrownedLogicTests.cs`); vista en `Assets/Nucleo/Scripts/World/DrownedBoss.cs`. Sustituye al gólem
guardián provisional de M3; la recompensa (LANZAR), la bandera `flag:M3:boss` y el núcleo de guardián siguen igual
(`ZoneGame.OnBossDefeated`).

**Cuerpo**: algo que se ahogó hace mucho en las salas inundadas del gigante y que la corrupción tomó; vive en el pozo
inundado bajo la rejilla de la arena. Modelo CC0 animado: Quaternius "Frog" (`Assets/Art/Models/Creatures/ahogado.bytes`;
`Assets/Art/CREDITS.md`), horneado con sus clips (Idle, Walk, Punch→Slam, Duck, Jump, Land, Death, Hit, Weapon→Spit), con la
tripa hinchada (`--bone-scale Abdomen=1.18`) y el cuerpo más ancho y hondo (`reshape_creature.py --scale`), 3,6 m de alto,
encorvado. Carne ahogada gris verdosa con la tripa más pálida, **ojos pálidos verde agua que brillan**, cristales violeta
de corrupción en la espalda (los mismos que los enemigos), algas que cuelgan de la mandíbula y gotea siempre. Los
tentáculos del barrido son Quaternius "Tentacle" (`tentaculo.bytes`) en violeta ahogado. Ninguna primitiva de Unity.

Campos: `punchDamage` (2,6 → 39 puñetazos), `damage` (1 corazón: barrido y escupitajos), `riseHearts` 2 (al emerger bajo el gigante, § 13.3 de la economía), `phase2Health` (50), `phase2TelegraphMult` 0,85,
`phase2GapMult` 0,7 (avisos nunca por debajo de `EnemyCatalog.MinTelegraph`), `defeatPurifyDelay` 2,6; cuerpo `height`,
`bodyWidth`; paso `walkSpeed` 1,6, `keepDistance` 4, `firstAttackDelay` 1,2, `attackGap` 1; `spitMinDistance` 4 (la
subida y el barrido siempre valen; elige al azar y nunca el mismo dos veces seguidas); `seed`.

Ataques:
- **Subida** (`sink*`, `rise*`): se deja caer por la rejilla (`sinkTime` 0,55 s; mientras está sumergido los puñetazos
  pasan por encima), y donde va a salir —bajo el héroe, dentro del pozo— **hierven burbujas y salpicaduras** cada vez más
  anchas (aviso `riseTelegraph` 1 s); revienta hacia arriba con los brazos en alto (`riseTime` 0,22 s, caja `riseWidth`
  2,4 × `riseHeight` 3,2). Respuesta: apartarse de las burbujas. Castigo: se queda colgado sobre la rejilla, cabeza abajo,
  boqueando `riseRecover` 1,6 s.
- **Barrido** (`sweep*`): levanta los brazos para golpear la rejilla; en el muro del lado del héroe el agua hierve y asoma
  la punta de un tentáculo (aviso 1 s). Luego **una fila de tentáculos azota el suelo desde ese muro hacia él**
  (`sweepSpeed` 11 m/s, frente de `sweepHeight` 1,1 m: se salta), llega por la espalda del héroe. Castigo: doblado
  `sweepRecover` 1,3 s.
- **Escupitajo** (`spit*`): la garganta se hincha de luz verde pálida y se echa atrás (aviso 0,9 s), y escupe 2 gotas de
  agua ahogada (3 en fase 2) en arco (`spitFlight` 0,85 s, `spitArc` 2,2 m) alrededor del héroe (`spitSpacing` 3,2 m). Cada
  gota deja un **charco** (`puddleWidth` 2,2 m, `puddleTime` 4 s, 5,5 s en fase 2) que **frena la carrera** a
  `puddleSlow` ×0,6 mientras se pisa (`GiantMotor.SpeedScale`); en el aire no frena, y nunca hace daño. Castigo
  `spitRecover` 1,1 s.
- **Fase 2** (≤ 50 %): el pozo rebosa: cada subida tira dos charcos a los lados (`risePuddleSpread` 3 m), escupe 3 gotas,
  avisos ×0,85 y esperas ×0,7; los cristales brillan más.

Contacto: solo la subida, el frente del barrido y las gotas en vuelo; atravesarle andando no hace daño. Derrota: se
estremece, los cristales salen volando, cae y **se hunde despacio por la rejilla** entre burbujas; los charcos se secan y la
luz verde ahogada se aclara a un agua tranquila (`calm*`, `ZoneLight.SetOverride` en `calmFade` 3 s). Al volver a la sala
queda hundido en la rejilla, purificado, con la luz calmada.

Capturas (QA): `-nucleoBossAttack rise|sweep|spit` fuerza un ataque; `-nucleoBossKillAt <s>` la derrota;
`-nucleoBossHealth <h>` empieza en fase 2; `-nucleoFlags "M3:boss"` la sala ya vencida. Evidencias:
`production/qa/evidence/ahogado/`.

## Enemigos de Los Hornos y Las Ruinas

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/ZoneEnemyLogic.cs` (tests: `Assets/Tests/EditMode/ZoneEnemyLogicTests.cs`).
Cada zona tiene su enemigo propio; se colocan en `tools/design/salas_hornos.py` (F1, F2, F3 ×2, F4 ×2, F7) y
`tools/design/salas_ruinas.py` (R1, R2 ×2, R3, R4, R6 ×2). Reparto por zona (repaso 2026-12-03, rama detalles-zonas):
la polilla de F2 pasó a una escoria en un rellano (la chimenea es obra, no una cueva: sin murciélago), los brotes de F3 a
dos escorias sobre los yunques; en las Ruinas la larva de R2, la polilla de R3 y el brote de R4 pasaron a centinelas y la
polilla de R6 se quitó (ya hay dos centinelas). Fuera de su zona solo se usan donde encajan: un centinela guarda el sello
del Pozo en K5 (La Cornisa es del pueblo de piedra), una escoria en el brocal del Pozo (H1) y dos murciélagos colgados bajo
los rellanos rotos de H2 (cavidad natural). En Aguas muertas, cangrejos en el fondo y medusas sobre el agua (M1, M2, M6;
anguilas `y` en agujeros del fondo de M2, M4 y M6). La Cornisa conserva polillas, escarabajo, larva y brote, bichos de
acantilado al aire libre, y tiene su enemigo propio: el draco de cornisa `W` (K1, K3 y K5).

`escoria` (`EscoriaTuning`, letra `x`, `EscoriaEnemy`; Los Hornos): un terrón de escoria de la forja con esquirlas
enfriadas en el lomo y un ojo fundido. Repta por su suelo (`speed`); si los pies del gólem están a menos de
`triggerRange` en x y `triggerHeight` en y se **echa atrás y se calienta** (`telegraph`, ≥ 0,4 s: se mece hacia atrás con
el ojo alzado hacia él, su clip «attack» sostenido; las esquirlas y el ojo se encienden a brasa; su tamaño no cambia), y **salta** hacia donde estaba el gólem (`hopTime`, `hopHeight`, como mucho
`hopMax`; se acorta ante un muro o el borde de su suelo). Donde cae deja **brasas** (`emberWidth` × `emberHeight`) que
queman 1 corazón al tocarlas durante `emberLife` y se apagan en su último tercio. Tras caer rueda hacia atrás `recoil` (1,2 m) para dejar ver sus brasas y queda **enfriada** (`recover`,
oscura y quieta: la ventana para pegarle), luego `cooldown`. Un golpe durante la hinchazón la cancela. 2 golpes.
Valores: 0,6 m/s, 6 m (más que el salto: suele caer corto y deja las brasas entre los dos), aviso 0,7 s, salto 0,5 s y hasta 4 m, brasas 1,8 m durante 1,6 s, enfriada 0,9 s, espera 1,2 s.

`centinela` (`CentinelaTuning`, letra `d`, `CentinelaEnemy`; Las Ruinas): un guardián de piedra de las columnatas, con
una lente de runa turquesa. Anda su tramo (`speed`) con el frente hacia donde va; cuando ve al gólem (`sightRange`,
`sightHeight`) **lo mantiene delante**: si el gólem pasa a su espalda se gira, **despacio** (`turnTime`: mientras gira
está abierto por los dos lados). Los puñetazos **de frente rebotan** con chispa (`deflectSound`); **por detrás, desde
arriba** (caerle encima rebota al gólem, `stompMargin`, `stompBounce`, y cuenta como golpe) **o mientras se recupera**
de la patada, entran. Si el gólem está delante y a menos de `attackRange` **levanta la pierna** y la lente brilla
(`telegraph`, ≥ 0,4 s) y **patea** (`kick`, alcance `kickReach` × `kickHeight` por delante); luego `recover` (abierto)
y `cooldown`. 3 golpes. Valores: 0,7 m/s, vista 7 m, giro 0,7 s, ataque a 2,4 m, aviso 0,6 s, patada 0,3 s y 1,2 m,
recuperación 0,8 s, espera 1 s.

Modelos (CC0, `Assets/Art/CREDITS.md`): escoria = Quaternius "Green Spiky Blob" (Ultimate Monsters), escoria oscura con
esquirlas de brasa y el ojo fundido (`tools/art/reshape_creature.py --rename 2=Spikes`: las esquirlas venían con el
mismo material que el blanco del ojo); centinela = Quaternius "Mech" (Animated Mech Pack, el de la abeja), sin la
cabeza y antenas del piloto (`bake_creature.py --split Head=Drop`) y partido por huesos en cuerpo, piernas, pies y la
cúpula (lente de runa) para pintarlo en piedra clara. Sonidos propios (enemigos.json, 2026-12-04): escoria
`tell_escoria` y `escoria_hop`; centinela `tell_centinela` y `centinela_kick` (sin escuchar).

## Jefes de la Grieta y del bosque (G11 y B10)

Datos: `Assets/Nucleo/Data/guardian-grieta.json` (G11) y `Assets/Nucleo/Data/guardian-bosque.json` (B10). No tienen
sección propia más larga porque son anteriores al mundo C; resumen de lo que dicen los JSON (comprobado leyendo):

- **G11, Guardián de la grieta** (gólem guardián, `Guardian`): `punchDamage` 1,6, dos fases (`phase2Health` 50, avisos
  ×0,8, esperas ×0,65, anda ×1,5, combos 60 %). Ataques en los datos: martillazo con onda (`slam*`), lluvia
  (`rain*`), barrido (`sweep*`), embestida (`charge*`), salto (`leap*`) y derrumbe (`cave*`, 5 bloques). Da la veta
  *Corteza*. Música `boss_guardian` / `boss_guardian_2`.
- **B10, Guardiana del bosque** (`ForestGuardian`, la cierva): `punchDamage` 1,6, tres fases (`phaseThresholds` 66 y
  33). Ataques: embestida (`charge*`), raíz que corre por el suelo (`root*`), esporas que caen y flotan (`spore*`),
  salto (`leap*`) y abanico de erupciones (`fan*`). Da SETAS y la veta *Zancada*. Música `boss_guardiana` /
  `boss_guardiana_2`.

Qué ataque se abre en cada fase está en el código (`Guardian.cs`, `ForestGuardian.cs`): sin comprobar aquí. Ninguno de
los dos declara sus ataques al piloto de combates, así que no tienen datos en `production/qa/jefes.md`.

**Mecánicas propias (2026-12-05, `design/combate/jefes-mecanicas.md`).** Lógica pura en
`Assets/Nucleo/Scripts/Gameplay/GuardianArena.cs` y `ForestArena.cs` (pruebas: `GuardianArenaTests`, `ForestArenaTests`);
vistas `CaveBlockView.cs` y `SetaView.cs`. Todo daño nuevo, 1 corazón.

- **G11, escombros y núcleo.** Cada roca del derrumbe que cae en el suelo de la arena se queda como **bloque** sólido
  (`caveBlockWidth` 1,6 × `caveBlockHeight` 1,5 m; se sube de un salto y la onda del martillazo pasa por debajo) durante
  `caveBlockLife` 6 s; el último `caveCrumbleWarn` 1,5 s se agrieta (vetas magenta en tres pasos, tiembla, suelta polvo)
  y se deshace en `caveCrumbleTime` 0,3 s. Nunca atrapa: si cae sobre el gólem no es sólido hasta que sale; nunca dos
  bloques en el mismo sitio; nada a menos de `caveDoorClear` 2 m de una barrera, en el pozo, sobre el pilar ni dentro del
  guardián; si él anda, embiste o aterriza sobre uno, lo rompe; al vencerle se deshacen todos. El derrumbe va **siempre
  seguido de un martillazo** (`caveThenSlam`), entra ya en la fase 1 (`caveInPhase1`) y el **segundo ataque** del combate
  es un derrumbe sin desplazamiento (`caveTeachAt` 2). Tras el martillazo se queda doblado (`slamRecover` 1,6 s, del todo
  doblado `slamBentHold` 1 s) con el **núcleo del pecho abierto** `coreWindow` 1,6 s: un cristal magenta que late; un
  puñetazo que llega a menos de `coreRadius` 1,4 m hace ×`coreMult` 2. La onda del martillazo es ahora una cresta de
  esquirlas de cristal (antes un cubo). El guardián está un paso más al fondo (z 1,7) para que su torso doblado no tape al
  gólem.
- **B10, setas.** Desde la fase 2 (`setaFromPhase` 1, ≤ 66 %) brotan setas vivas en `setaSpots` 19,5 · 29,5 · 39,5 (aviso
  `setaWarn` 1,2 s: bulto de tierra y esporas; `setaStagger` 0,35 s entre ellas; crecen en `setaGrow` 0,35 s). Si el gólem
  o la cierva ocupan el sitio (ancho `setaWidth` 3 + `setaClear` 0,4 m), esperan. Lanzan al gólem como la seta `m`
  (aunque aún no tenga SETAS), no son sólidas y se marchitan al vencerla. **Desde arriba**: tras un rebote, caerle sobre el
  lomo (`landBand` 0,9 m; cuenta como puñetazo y el gólem sale despedido a `landHopSpeed` 9 m/s) o pegarle con los pies a
  menos de `staggerAboveMargin` 1,2 m bajo su centro la hace **tropezar** `staggerTime` 1 s (cancela el ataque que
  preparaba; en el suelo, no en la repisa ni saltando; una vez por vuelo y cada `staggerCooldown` 5 s).
- **QA.** `-nucleoBossAttack slam|rain|sweep|charge|leap|cave` (G11) y `charge|root|spore|leap` (B10) fuerzan un ataque;
  `-nucleoBossHealth 60` empieza a B10 en la fase 2. Paso de guion nuevo `JumpTo:<x>` (salta y aterriza en x); el paso
  `Follow` salta lo que le corta el paso. Manifiesto: `tools/qa/jefes-mecanicas-manifiesto.txt`. Pruebas:
  `production/qa/evidence/jefes-mecanicas/` (capturas y un mp4 por jefe).


## Entrada, muerte y barreras de los jefes

Un sistema común a los siete jefes (G11, B10, L8, M3, R9, F6, N2). La lógica pura está en
`Assets/Nucleo/Scripts/Gameplay/BossStage.cs` (probada en `Assets/Tests/EditMode/BossStageTests.cs`), y la parte de
juego en `ZoneGame.Jefes.cs`, `ArenaBarrier.cs` y `BossBurst.cs`. Cada jefe pone sus números en el bloque `"stage"` de su
JSON (`BossStageDef`); los valores por defecto están en esa clase.

- **Entrada larga** (primera vez). Cuando el jefe ve al gólem: el gólem se queda quieto `introSeconds` (2,8 s), la
  cámara se acerca para encuadrar al jefe (`cameraBias`) y entran las barras de cine. En `roarAt` (0,7 s) el jefe
  hace la pose de rugido (`IntroRoar` de `IZoneBoss`), suena el rugido sintetizado (`boss_roar_stone|beast|shadow`),
  la cámara tiembla (opción de temblor respetada) y **arranca la música del jefe**. Entre 0,85 y 2,4 s aparece el
  rótulo PixelUi: nombre grande en ámbar, subtítulo y línea tallada con cristal (claves `boss.<sala>.name` y
  `.sub` en es/en). Al final salen las barras y empieza el combate (`Engaged`). La IA, la barra de vida y el piloto
  esperan a que termine.
- **Entrada corta** (revancha). Si ya se ha visto (bandera `BOSSINTRO:<sala>` en la partida, que también cubre
  reintentar tras morir): un rugido de 0,8 s sin rótulo ni barras de cine.
- **Muerte** (golpe final). Parón de 0,15 s, cámara lenta de 0,6 s a 0,3x, destello blanco escalonado (más suave sin
  temblor de cámara) y temblor fuerte. La música se corta sobre `boss_death_boom` y, en `burstAt`, el cuerpo
  estalla (`boss_burst`, `BossBurst`) en la explosión lila original (vuelve el 2026-12-06 a petición del
  desarrollador): la hoja `node-break` con sus propios colores y su centro brillante, esquirlas de piedra y cristal
  en la paleta del jefe (`palette`, `burstShards`, `burstSpread`), la chispa de golpe, temblor y parón cortos
  (`bossDeath` en `fx-materiales.json`). Debajo, como capa sutil (`bossDeath.debris`, `bits`, `debrisSpeed`), unos
  pocos fragmentos del material del jefe (`deathMaterial` del bloque `stage`): G11 piedra, B10 corteza, L8 cristal
  que cae al agua, M3 lodo, F6 escoria que se enfría, R9 piedra tallada, N2 roca y núcleo; caen, rebotan, se
  asientan y se deshacen en bits de píxel. La estrella dentada de colores por jefe (`BossFlare`) se quitó.
  Motas de luz en el color del jefe. Después siguen la
  animación de derrota de cada jefe y `OnBossDefeated`; la purificación final ya no pinta la cúpula ni el anillo de
  `purify-slam`, solo motas y un estallido del material de la zona.
- **Barreras** (`ArenaBarrierRules`). Cada salida de la sala del jefe (`exits`, incluidos los pozos de G11 y R9)
  se sella con una puerta de arena al estilo Hollow Knight. Es un muro macizo que llena todo el hueco de la puerta:
  - una losa oscura de roca corrupta y barrotes densos (`rock_tall` de Kenney, CC0) en violeta oscuro, con cristales
    de corrupción;
  - un núcleo violeta que late en tres escalones;
  - un borde brillante del lado de la arena;
  - luz violeta escalonada derramada en el suelo de delante (NucleoLight, modo 7).

  En las puertas laterales sube desde el suelo. En los pozos, una celosía crece desde las dos paredes y se cierra en el
  borde del suelo. Sube o baja en 0,35 s (`barrierRise`, `barrierSink`), con golpe, polvo y un temblor pequeño. Se
  mueve por posición, nunca por escala: cada pieza se desliza dentro de la roca con su propio retraso y un plano de
  recorte (`_ClipPlane` de NucleoToon) la corta en el borde de la roca; mientras se hunde suelta gravilla y polvo
  (`barrier` en `fx-materiales.json`). Se
  dibuja delante de la roca de primer plano, proyectada sobre los mismos rayos de cámara que el plano de juego: tapa
  la puerta en pantalla aunque esté en el borde y las jambas no la ocultan. El colisionador está en el plano de juego.
  Si una puerta queda detrás de un muro rompible (`k` o `F`, la puerta derecha de G11), la barrera se pone del lado
  de la arena de ese muro y con su altura.

  Solo están cerradas mientras el jefe vive y el combate ha empezado. Si el gólem está dentro de una puerta, esa
  barrera espera a que salga (Waiting), así que nunca queda atrapado ni se cierra antes de que empiece el combate. Al
  caer el jefe se hunden (`barrier_open`, en `barriersOpenAt` de la muerte) y no vuelven a cerrarse. Si el gólem
  muere se recarga la sala y todo vuelve a empezar; al cargar una partida, las barreras están abiertas.
- **QA**:
  - `-nucleoBossIntro long|short` fuerza el tipo de entrada.
  - `-nucleoBossIntroAt <s>` retrasa el despertar.
  - `-nucleoBossWake <m>` hace que el jefe despierte desde más lejos.
  - `-nucleoBossKillAt` y `-nucleoBossHealth` ya valen para los siete jefes.
  - Manifiesto: `tools/qa/jefes-intro-manifiesto.txt`.
  - Pruebas: `production/qa/evidence/jefes-intro/`.

## Avisos de ataque (auditoría fila 15, 2026-12-06)

Cada especie anuncia su ataque con **su propia pose de anticipación**, tomada de los clips de su modelo (`anim.Seek`
sobre el fotograma de preparación, sostenido), y con **su propia luz de aviso**: la parte marcada `"tell": true` en su
`paint` (ojos, lente, linterna, pinzas, núcleo) se aviva una sola vez en su color `high` (`look.tellEmission`), sin
parpadeo. Ya no hay temblor senoidal común ni parpadeo de 5 Hz. Ritmo compartido en `EnemyTells` (Gameplay): pose
completa al 60 % del aviso y sostenida, avisos entre 0,4 y 0,6 s, inclinaciones de 30° como mucho.

| Especie | Pose | Luz |
|---|---|---|
| Escarabajo | se encabrita (cabeza atrás, frente arriba), escarba hacia atrás levantando polvo dos veces | ojos magenta |
| Draco | se encabrita en el aire: alas arriba y atrás, cabeza alta, un tirón hacia arriba; luego picado | ojos |
| Murciélago | abre las alas y las pliega hacia atrás, se recoge hacia la percha mirando al gólem | ojos |
| Polilla | pliega las alas sobre el lomo, se eleva y se inclina hacia el gólem | manchas de esporas verdes |
| Luciérnaga (enjambre) | se aparta del gólem con las alas plegadas y el cuerpo inclinado hacia él | linterna |
| Escoria | se mece hacia atrás con el ojo alzado | ojo y esquirlas a brasa |
| Cangrejo | alza el frente y las pinzas hacia arriba y atrás; el pellizco sigue el mismo clip | pinzas de cristal |
| Centinela | se echa atrás y recoge la pierna; el giro lento es un balanceo con peso, sin temblor | lente turquesa |
| Brote | toma aire: cabeza atrás y arriba, se inclina lejos del gólem; escupe al soltarla | ojo violeta, como la semilla |
| Medusa | contrae la campana con su propio clip (forma, no tamaño) y sube un poco; se abre de golpe al soltar el pulso | núcleo |

Regla del desarrollador (2026-12-06): **nunca encoger, hinchar ni girar** a un enemigo o jefe como pose de ataque
(`EnemyTellTests`).

