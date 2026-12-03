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
(créditos en `Assets/Art/CREDITS.md`). Leyenda de salas: `e` larva, `o` polilla, `b` brote, `q` escarabajo, `g` raíz, `j` enjambre, `z` cangrejo, `u` medusa, `s` murciélago de raíz, `x` escoria, `d` centinela (tools/design/salas_lib.py).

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
`neckSize`; nado `swimSpeed`, `swimDepth`, `swimBob`, `swimBobRate`, `keepDistance`, `rushSpeed`; ritmo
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

## Enemigos de Los Hornos y Las Ruinas

Lógica pura en `Assets/Nucleo/Scripts/Gameplay/ZoneEnemyLogic.cs` (tests: `Assets/Tests/EditMode/ZoneEnemyLogicTests.cs`).
Cada zona tiene su enemigo propio; se colocan en `tools/design/salas_hornos.py` (F1, F2, F3 ×2, F4 ×2, F7) y
`tools/design/salas_ruinas.py` (R1, R2 ×2, R3, R4, R6 ×2). Reparto por zona (repaso 2026-12-03, rama detalles-zonas):
la polilla de F2 pasó a una escoria en un rellano (la chimenea es obra, no una cueva: sin murciélago), los brotes de F3 a
dos escorias sobre los yunques; en las Ruinas la larva de R2, la polilla de R3 y el brote de R4 pasaron a centinelas y la
polilla de R6 se quitó (ya hay dos centinelas). Fuera de su zona solo se usan donde encajan: un centinela guarda el sello
del Pozo en K5 (La Cornisa es del pueblo de piedra), una escoria en el brocal del Pozo (H1) y dos murciélagos colgados bajo
los rellanos rotos de H2 (cavidad natural). En Aguas muertas, cangrejos en el fondo y medusas sobre el agua (M1, M2, M6;
la anguila `y` sigue sin implementar y ya no se coloca allí). La Cornisa conserva polillas, escarabajo, larva y brote:
bichos de acantilado al aire libre.

`escoria` (`EscoriaTuning`, letra `x`, `EscoriaEnemy`; Los Hornos): un terrón de escoria de la forja con esquirlas
enfriadas en el lomo y un ojo fundido. Repta por su suelo (`speed`); si los pies del gólem están a menos de
`triggerRange` en x y `triggerHeight` en y se **hincha y se calienta** (`telegraph`, ≥ 0,4 s: más ancho y alto, tiembla,
las esquirlas y el ojo se encienden), y **salta** hacia donde estaba el gólem (`hopTime`, `hopHeight`, como mucho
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
cúpula (lente de runa) para pintarlo en piedra clara. Sonidos: reutilizan los ganchos existentes (`tell_brote`,
`tell_escarabajo`, `ram`, `deep_reject`); sin sonido propio todavía.

