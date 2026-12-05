# Luz por zona

Decidido por el desarrollador el 2026-12-03 (ronda 3, opción **B**): cada zona tiene su propia fuente de luz y es el
aspecto normal del juego, no una variante. El juego es un descenso, así que la luz cuenta el viaje: de la luna y el sol de
arriba a la luz que sube desde abajo, cada vez más fuerte, hasta el propio núcleo.

## Cómo funciona

- Datos: `Assets/Nucleo/Data/Resources/luz-zonas.json`, un bloque `lights` por id de bioma. Todos los números están ahí.
- Código: `ZoneLight` / `ZoneLightDriver` (`Assets/Nucleo/Scripts/Rendering/`) empujan cada frame la luz del bioma actual
  al composite (`NucleoComposite.shader`, función `ZoneLight`): luz clave escalonada, haces opcionales, contraste, sombras
  teñidas, luces teñidas, oscurecer la corrupción, borde de luz (rim) en el plano de juego y exposición de zona.
- Un bioma **sin bloque** se dibuja sin el pase de luz.
- Test: `Assets/Tests/EditMode/ZoneLightTests.cs` (los biomas construidos tienen luz, rangos sanos, la Grieta más oscura
  que el Bosque pero no más que la Sima ni el Núcleo, el Pueblo sin haces, los Lagos tan claros como el Bosque y el Núcleo oscuro).
- Capturas de referencia: `production/qa/evidence/luz-zonas/` (P2, G1, G2, G7, B1, B3, B10, título, mapa).

## Zonas construidas

| Zona | Fuente | Carácter | Valores clave |
|---|---|---|---|
| **Pueblo** | Luna | Plata suave y fría, sin abanico de haces; sombras azul noche, borde plateado | `exposure 0.95`, `shaftStrength 0`, `rimK 0.6` |
| **Grieta** | Grietas del techo | Penumbra fría de cueva; el gólem y las plataformas se leen por el borde de luz. arte-zonas (2026-12-05): era la zona más oscura del juego siendo la 2.ª menos honda; sube a 0,6 (igual que el Núcleo, por encima de la Sima) y los haces de las grietas del techo ganan fuerza (está cerca de la superficie) | `exposure 0.6` (antes 0.32), `colorK 0.18`, haces `0.38` (antes 0.25), `shaftWidth 0.15`, curada `0.5` |
| **Bosque** | Último sol | Cálido, haces de luz dorada, borde ámbar | `exposure 1.0`, `shaftStrength 0.55`, `rimK 0.85` |
| **Sima** | Setas que brillan desde abajo | Verde oscuro; luz clave bajo la pantalla (`keyY -0.25`), sin haces; raíces muertas colgando y esporas que suben. Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.55`, `colorK 0.55`, `shaftStrength 0` |
| **El Pozo y El Núcleo** | Rojo desde el fondo: el corazón del gigante | Roca rojiza sin vegetación, vetas de ámbar, brasas que suben; el musgo de las caras de arriba es rojo oscuro (`moss`), no el verde de cueva por defecto. Salas flojas 3 (2026-12-04): la roca y la hierba tienen rampas rojas propias (`rock`, `rockFront`, `rockBack`, `rockDark`, `grass`; antes heredaban las de la Grieta), sin setas, flores ni árboles colgando; brasas en el suelo (`play.glow`, `play.accents`), cúmulos de cristal rojo que brillan de pie en la banda media (`proc:heart`, material `heartCrystal`) y colgando del techo (`ceil.crystals`, `coreCrystal`, con su luz roja debajo, `rays ff8a4a`). El Pozo (H2, escena `pozo`) deja vacía la banda de fondo. **arte-final (2026-12-05)**: el Pozo pasa a su propio bioma de ceniza y N3 es el corazón del gigante, ver abajo | Núcleo `exposure 0.6`, `keyY -0.35`; Pozo `exposure 0.5` |
| **La Cornisa** | Atardecer frío y luna, al aire libre | Acantilado ventoso: cielo violeta a naranja, crestas con nieve, árboles sueltos doblados, viento que arrastra hojas. Sin casas del pueblo. Dentro de la piedra (K2 ermita, K6 torre, K8 ascensor): sillería oscura, columnas enteras rotas a distinta altura y luz por saeteras | `exposure 0.85`, luz cálida rasante `keyX 0.85` |
| **Las Ruinas** | Haces fríos entre columnas | Ciudad del pueblo de piedra: columnas y muros rotos de piedra clara, runas turquesa en piedras caídas | `exposure 0.68`, `shaftStrength 0.5`, borde lateral en banda (`rimSideWidth 5`) |
| **Los Hornos** | Brasas que suben desde abajo | Forja del pueblo de piedra: humo marrón, pilares perdidos en la oscuridad, escoria que brilla en el suelo, chispas que suben. Sombra cálida (no morada). Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.85`, `colorK 0.85`, `keyY -0.15`, `shadow 2a0e06` |
| **Aguas muertas** | Casi ninguna: el núcleo del gigante | Agua negra azulada, árboles muertos ahogados, niebla espesa; pocos destellos de alga azul pálido. Decidido por mí siguiendo la línea elegida (2026-12-03, noche). Tanda 2 de salas flojas (2026-12-04): se distinguen los planos (antes casi negro), troncos ahogados que rompen la superficie con su reflejo roto Rehecha en arte-zonas (2026-12-05), ver abajo | `exposure 0.72` (antes 0.36, 0.68), `keySteps 8`, `keyFalloff 0.3`, `colorK 0.35`, `shaftStrength 0.2` (3 haces desde la superficie), `rimSideWidth 6` |
| **Lagos** | **De día bajo tierra** (2026-12-04, idea del desarrollador): una bóveda de cristales con luz propia | Como en los animes de mazmorras hondas con cristales en el techo: se viene de zonas oscuras (Aguas muertas, la Grieta) y de pronto hay mucha luz. Luz clave arriba (`keyY 1.2`) en blanco turquesa (`bff5ec`), haces que bajan de la bóveda (`shaftStrength 0.45`, 7), borde de luz claro; las sombras índigo de la dirección C se quedan (`shadow 142a5c`). Cúmulos de cristal compuestos (un cristal grande y 4–6 menores de un mismo pie, `ProcMesh.CrystalCluster`) colgando del techo de cada sala (`ceil.crystals`, emisivos, cada uno con su haz de luz debajo) y en la bóveda del fondo (`proc:crystal` en `far.trees` y `mid.trees`, material en `leaves`). Fondo un par de escalones más claro en la misma paleta turquesa (dos tonos claros nuevos en `backPalette`), haces del color del cristal (`rays c8fff4`), agua con más cáusticas (`causticGlow 0.16`). Siguen las estalagmitas, arcos, juncos, setas y nenúfares de arte-lagos. Capturas: `production/qa/evidence/lagos-dia/`. arte-zonas (2026-12-05): bóveda densa de cristales iridiscentes, ver abajo | `exposure 1.08` (antes 1.0), `keyY 1.2`, `shaftStrength 0.5` (antes 0.45), `colorK 0.45` |

### Borde lateral en banda (salas-flojas-2, 2026-12-04)

El borde de luz del lado de las cosas cercanas que mira a la luz clave (el borde interior de una pared, el lado de un
saliente) era una línea de un píxel: en las zonas oscuras se leía como un contorno blanco dentado. Ahora cada zona elige
su fuerza (`rimSide`, 0,6 por defecto, como antes) y su anchura en píxeles (`rimSideWidth`, 1 por defecto, como antes): con
más de 1 es una banda en tres escalones (entero, 0,55 y 0,25), la luz que coge un canto redondeado. Lo usan Aguas muertas
(6 px), las Ruinas (5), los Hornos (2) y el Núcleo (6). Las demás zonas no cambian. El borde hacia la abertura de
las siluetas del fondo (`NucleoOpeningRim`) también es una banda y no una línea (umbral 0,35).

## Luz local

Una zona oscura puede tener un sitio con su propia luz sin aclarar el resto (2026-12-04, rama `luz-g1`). Primer caso: el
**campamento del amigo en G1**. La Grieta sigue igual de oscura (decisión del desarrollador); el fuego del amigo levanta la
exposición solo alrededor del campamento, para que se lea lo pequeño (tarros, dibujos, clavo y brújula, cantimplora, mata).

- Código: `LightPool` (`Assets/Nucleo/Scripts/Rendering/LightPool.cs`) empuja un charco de luz al composite
  (`NucleoComposite.shader`, dentro de `ZoneLight`, antes de la exposición de zona). Un charco a la vez en pantalla.
- Datos: `Assets/Nucleo/Data/campamento.json`, bloque `light` (lo crea `CampSet`, en el set del campamento de G1: no sale en
  el título; desde 2026-12-04 el amigo está siempre en G1, también en E0, con el farol que tiró por la grieta). Sin bloque, no hay charco.
- Aspecto: una elipse en anillos escalonados (`steps` 3, no un degradado: pixel art), plana por dentro y con borde
  (`edge` 0,35); dentro, exposición `1.15` (la Grieta está a `0.6`; antes 1,0 sobre 0,32), tinte ámbar `f5b45c` (`colorK 0.34`) y el borde de
  luz del plano de juego pasa a ámbar y más fuerte (`rim 0.65`) y salta con escalones más pequeños (`rimGap 0.4` m): los
  objetos pequeños ganan un contorno de luz de fuego. Detrás del plano de juego el charco casi no llega (`far 0.15`): el
  fondo de la cueva sigue oscuro. Centro `x 0.6`, semiejes `6.6 x 2.8` m: del palo de la brújula a la mata.
- La cantimplora en el cinto pasó al lado de la cámara (donde va el morral) y brilla un poco (`cueroCinto`): en el otro
  lado la tapaba su cuerpo.
- Test: `Assets/Tests/EditMode/LightPoolTests.cs`. Capturas antes y después de cada fase: `production/qa/evidence/luz-g1/`.

### Luz propia de una sala (arte-salas-dia, 2026-12-04)

El mismo charco de luz, por sala, desde `Assets/Nucleo/Data/Resources/luz-salas.json` (`RoomView.Lights.cs`): un
`LightPoolDef` fijo en la sala (`at` en metros de sala) o que va con el gólem (`follow`, `at` desde sus pies).

- **M5 (Aguas muertas, el ascensor de agua)**: la zona sigue casi negra; una luz pálida pequeña (`a8d4ec`, exposición
  `1.1`, `5 x 4.4` m) va con el gólem, como el farol de las zonas oscuras de la referencia, y su borde de luz lo recorta
  dentro del agua.
- **R9 (Ruinas, sala del Centinela)**: el suelo de la arena en anillos anchos (exposición `1.2`, `34 x 13` m centrado
  bajo la pelea); la bóveda y la columnata del fondo se quedan en la penumbra de la zona.
- **F3 (Hornos, la fragua; salas-flojas-2)**: toda la nave en anillos anchos (exposición `1.4`, `46 x 19` m, `far 1.0`,
  algo de luz cálida en las sombras, `lift 0.02`): la forja se lee sin aclarar el resto de los Hornos.
- **F3 otra vez (salas-flojas-4)**: la exposición se queda en 1,4; la luz viene de las piezas: halos escalonados a lo largo
  de las coladas y en el charco donde caen y sobre los braseros (`fallGlow ff7a24`, `fallGlowK 0.4` en `hornos.json`).
- **F3 otra vez (salas-flojas-5)**: la luz sale de piezas de forja (`mid.forge@fragua`): resplandor escalonado detrás de
  hornos, yunques y crisoles, que recorta sus siluetas; bocas de horno y crisoles encendidos; humo en capas que oscurece.
- Lagos (salas-flojas-5): las matas grandes de la banda media ya no llegan al borde de luz (`MidBushFront`).
- Lagos (salas-flojas-4): el borde de luz superior llega solo a `rimMaxDepth 32.2` (antes 33,5), para que la cresta del
  suelo del fondo no dibuje líneas en zigzag.
- Las columnas del fondo de Ruinas y Hornos son `proc:column` (`ProcMesh.RuinColumn`: diez caras, plinto, tambores con
  junta gastada, mellas y la rotura arriba), no el pilar cuadrado del kit.
- Lagos: la roca subió dos escalones en su misma familia (`rock`, `rockFront`, `rockDark`) para leerse como roca bajo la
  luz de día; un pilar o bloque colgante con aire a los dos lados (L5) enseña sus bloques también junto a sus lados
  (`RoomView.BuildRock`, `PillarMaxWidth`).
- Capturas antes y después a zoom real: `production/qa/evidence/arte-salas-dia/`.

## Zonas previstas (sin bloque todavía)

| Zona | Fuente | Plan |
|---|---|---|
| **Ruinas** | Vetas de ámbar | Luz ámbar desde abajo que sale de las vetas; sombras frías para que el ámbar destaque. |
| **Núcleo** | El propio núcleo | La luz más fuerte del juego, desde abajo; el final del descenso. |

Luz desde abajo: basta con `keyY < 0` y sin haces (Sima, Hornos); los haces siguen pensados para caer desde
arriba.

## Lagos: de día bajo tierra (2026-12-04, idea del desarrollador)

Aprobada por el desarrollador: los Lagos parecen "de día bajo tierra", como las mazmorras muy hondas de los animes con el
techo lleno de cristales. Sustituye a la luz desde abajo de arte-lagos (que queda en el historial de git). El Núcleo se
queda oscuro y la paleta turquesa elegida para los Lagos se mantiene (solo se aclaran sus escalones y se añaden dos tonos
claros de la misma familia).

- Luz: bloque `lagos` de `luz-zonas.json` (tabla de arriba).
- Cristales: `ProcMesh.CrystalCluster` (un cristal grande y un anillo de 4–6 menores de un mismo pie, una sola malla de
  caras planas: una pieza compuesta, no espigas sueltas). En el techo de las salas (`ceil.crystals` en `Biomes/lagos.json`):
  solo en el techo de la sala (no bajo plataformas), separados ~9 celdas, como mucho el 42 % del hueco libre, entre 0,9 y
  2,2 m detrás del plano de juego (el gólem pasa por delante), sin colisión; bajo cada uno un haz (`rays` del bioma). En la
  bóveda del fondo: `proc:crystal` en `far.trees` y `mid.trees`, con el material de `leaves`.
- Haces: el campo nuevo `rays` / `raysIntensity` del bioma tiñe los haces (`far.rays` y los de los cristales); sin él,
  los de siempre (`d4e3a0`, 0,07).
- Test: `ZoneLightTests` (Lagos tan claro como el Bosque, más que Grieta, Aguas y Núcleo; Núcleo ≤ 0,6) y `LakeLookTests`
  (cúmulo de cristal y bóveda del bioma).
- Capturas antes y después: `production/qa/evidence/lagos-dia/` (B11, L11, L1, L2, L3, L4, L5, L7, L8, G10, y M6 → L13
  para el contraste al entrar desde Aguas muertas).

## Haces vivos (luz-rayos, 2026-12-05, petición del desarrollador)

Los haces ya no están pegados a la pantalla: se mueven un poco con la cámara y tienen vida propia. Todo en el shader
(`Assets/Nucleo/Shaders/NucleoShaft.hlsl`), sin transforms por frame; los valores en `luz-zonas.json`, bloque global
`shaftLife` y un bloque `shaftLife` por bioma que solo sustituye lo que pone (`ShaftLifeDef`, `ShaftLife.cs`).

- **Paralaje** (`parallax`, `parallaxMax`): el abanico de la luz de zona (composite) desliza su origen contra la cámara
  una fracción de lo que la cámara se aleja del centro de la sala (tope suave, tanh, para que en salas largas no se pare
  en seco). Los haces del mundo (far.rays, rayos de cristal, aspilleras, rayos de luna; modo 0 de NucleoLight) dejan el
  extremo alto anclado y su pie se desliza contra la cámara (tope duro): se leen como luz que entra desde el techo.
- **Balanceo** (`sway`, grados de pico) con periodos por haz entre `periodMin` y `periodMax` (6–12 s), desfasados.
- **Respiración** (`breath`): ±15 % de intensidad por haz, también desfasada. La media de los haces del mundo es la de
  antes; el abanico respira alrededor de su valor de siempre.
- **Motas** (`moteGlow`): las luciérnagas/esporas (modo 1) que cruzan una franja del abanico brillan más.
- **Menos movimiento** (`reducedMotion`): con la opción de temblor de cámara apagada, paralaje y balanceo se multiplican
  por este factor (0 = quietos); la respiración y las motas siguen (son luz, no movimiento). No hay una opción propia de
  "reducir movimiento": se usa la de temblor de cámara.
- **Polvo delante de la fuente** (`streak`, `streakSpeed`, `streakLength`, `drift`): franjas suaves de sombra (y alguna
  de más luz) que bajan despacio por cada haz, y líneas finas a lo largo que derivan de lado. Se ven con la cámara quieta.
  Con menos movimiento se paran (queda la sombra).
- Segunda pasada (2026-12-05, el desarrollador: "sutil, pero que se note un poquito más, sin pasarse"): global parallax
  0.28, parallaxMax 4.5 m, sway 1.8°, breath ±20 %, moteGlow 2.5, streak 0.3 (0.8 m/s, 2.5 m), drift 0.04.
- Ajuste por bioma: Grieta más quieta (sway 1.4, breath 0.18, periodos 8–12), Bosque más vivo (sway 2.0, breath 0.22),
  Lagos respiración algo más marcada (0.22, 7–11 s).
- Las cascadas que usan el mismo shader en modo 0 llevan `_ShaftStill` = 1 y no se mueven.

### Una sola dirección (luces-emisor, 2026-12-05, auditoría nº 1)
Al desarrollador le gustan los rayos («Me gustan los rayos de luz, ahora sí»): se mantienen su aspecto, su movimiento
y su presencia. Solo se arregla lo que la auditoría vio programado:
- **Nada de X.** Había tres familias cruzándose: el abanico del composite (radial desde la clave), los haces de la
  abertura (−12° a −17°) y los rayos de los cristales (casi verticales). Ahora todos los rayos de una zona son paralelos
  al `shaftTilt` de su bloque (grados, el giro z de un haz; negativo: el pie va a la izquierda, la luz entra por arriba a
  la derecha): Grieta −14, Bosque −15, Lagos −12, Aguas −12, Ruinas −13, el resto −14,5. El composite dibuja franjas
  paralelas de anchos distintos (`ShaftFan`, NucleoShaft.hlsl); cada haz del mundo se desvía como mucho ±1,5°
  (`RayDirection`).
- **Rayos de cristal cortos** (`crystalRayK` 1,6 × el tamaño del racimo) y solo con su cristal a la vista
  (`crystalRayInView`, `_CrystalRayTop`). **Excepción, Lagos:** los haces que bajan de los cristales del techo hasta el
  suelo o el agua son petición del desarrollador (la luz de día en azul): allí `crystalRayK` 0 (hasta el suelo) y
  `crystalRayInView` false (bajan también de cristales fuera de cuadro); solo se ordenan, paralelos a −12°.
- **Se paran en el suelo.** Las franjas del composite no pintan nada más cerca que `shaftDepth` (31,5 m de vista, justo
  detrás del plano de juego): ni el suelo ni la tierra bajo él (`shaftNear` 0). El fondo y la banda media las conservan
  todas, como antes. `shaftDensity` 1,6 deja las franjas paralelas igual de juntas que el abanico de antes en pantalla.
  (Primera pasada con 37 m: se comía casi todos los rayos de Bosque y Lagos; corregido el mismo día.)
- Tests: `EmitterLightTests` (una familia por zona, rayos de cristal cortos, profundidad de corte).

## Más hondo, más oscuro (arte-zonas, 2026-12-05, aprobado por el desarrollador)

Regla: cuanto más hondo, más oscuro, salvo dos respiros de luz a propósito: el **Bosque** (el último sol; no se toca) y los
**Lagos** (de día bajo tierra). Profundidades de `mundo.json`: P 0, K 0,05, G 0,2, B 0,3, L 0,4, M 0,5, R 0,55, S 0,68,
F 0,76, H 0,9, N 1. Hoja de una captura por zona en ese orden: `production/qa/evidence/arte-zonas/profundidad.png`.

### Grieta
`exposure` 0,32 → 0,6; haces de las grietas 0,25 → 0,38 (`shaftWidth` 0,15; curada 0,5). Sigue siendo penumbra fría y
claramente más oscura que el Bosque. El charco de luz del campamento de G1 se reajustó al nuevo fondo (`exposure` 1,15,
`colorK` 0,34) para seguir leyéndose como un charco cálido. Tests: `ZoneLightTests` (Grieta ≥ Sima y Núcleo, < Bosque),
`LivingWorldTests` (la cura solo hace crecer los haces: 0,38 → 0,5).

### Lagos: una bóveda de luz
El desarrollador: "muchos cristales acumulados en el techo y cada uno con sus luces, y que salgan rayos de luz de ahí mismo";
un respiro de luz distinta tras ir oscureciendo. Referencia visual que dio (solo referencia, licencia desconocida, no entra en
el juego): `production/qa/evidence/arte-zonas/referencia-cristal.jpg`. La versión del juego es procedural.

- **Techo** (`ceil.crystals`, `RoomDressing.Vault.cs`): grupos con ritmo, no una fila: un cúmulo grande y 2–4 menores en las
  celdas de techo de al lado, a su propia profundidad, cada ~7 celdas. Cada cúmulo con su halo escalonado (`halo b8f4ff`,
  `haloK 0.22`; modo 7 de NucleoLight, tres anillos planos) y el grande de cada grupo con su haz cayendo al suelo (mismo
  sistema de haces vivos de luz-rayos). Menos estalactitas (0,25) y algas colgantes (0,45): el techo es de los cristales.
- **Bóveda del fondo** (`proc:crystal` en `far.trees`, `mid.trees`): grupos de 4–6 cúmulos colgando de la bóveda; en salas
  altas los del fondo bajan por una estalactita hasta ~15 m sobre su suelo, para que la bóveda de luz se vea desde abajo
  (L4, L8). Los de la banda media se quedan arriba (bajarlos tapaba el plano de juego). Halos más suaves (0,4) y la mitad
  con haz.
- **Cristal iridiscente** (como la referencia): `ProcMesh.CrystalCluster` con 3 cristales cortos al pie (solo Lagos) y las
  coordenadas baricéntricas de cada faceta en el color de vértice (`ProcMesh.FlatEdges`; la diagonal de cada cara no cuenta
  como arista). `NucleoToon` `_Iris`: arista de un píxel cuyo tono va, en 5 escalones, de rosa (`ff7ad9`, caras giradas a la
  izquierda) a cian (`6fe8ff`) y menta (`7affc0`, a la derecha), con una línea fina dentro de cada faceta; las caras de canto
  cogen un poco del tono. Cuerpo azul lavanda con facetas índigo (`2c2c80`…`8aa0f0`). Datos: `iris`, `irisColors` en el
  material del bioma. El rosa es acento de los cristales, no de la zona; la paleta de fondo de los Lagos ganó esos tonos
  para que los cristales del fondo no se pierdan al ajustarse a ella.
- Los haces y halos toman el blanco cian del cristal (`rays c4f2ff`, `raysIntensity` 0,12). `exposure` 1,08.
- Los biomas sin `halo` (el Núcleo, con sus cristales rojos en el techo) siguen como antes: un cúmulo cada 9 celdas.
- **Segunda pasada (L8)**: los cúmulos del fondo flotaban (la estalactita, del color pálido del cristal, se perdía en la
  bruma) y sus halos eran discos grandes. Ahora la estalactita es de roca oscura mojada (material `vaultStalk`,
  `060f1c`…`1f5466`, más gruesa: `VaultStalkR 0.12`, 1,1–2,2 m) y entra en el cúmulo; los cúmulos menores se agarran a su
  punta; un solo halo por grupo, más pequeño (`VaultHaloK 0.26`, `VaultHaloSpan 0.85`).

#### Cristales que vibran (petición del desarrollador, 2026-12-05)
"Que el ambiente se sienta vivo, como que vibran". Todo en el shader y en escalones (nunca un fundido suave), con la fase de
cada cúmulo sacada de su `x` (el cúmulo, su halo y su haz están en la misma `x` y laten juntos). Datos: bloque
`crystalLife` del bioma (`lagos.json`; `Nucleo.Rendering.CrystalLifeDef`); funciones en `NucleoCommon.hlsl` (`Crystal*`),
usadas por `NucleoToon` (`_Iris`) y por `NucleoLight` (halos modo 7 y haces de cristal, `_CrystalPulse 1`).

| Parámetro | Valor | Qué hace |
|---|---|---|
| `pulse`, `pulseLevels` | 0,2, 2 | El brillo (emisión, aristas, halo) late ±20 % en 2 niveles planos por lado |
| `periodMin`, `periodMax` | 6, 10 s (2026-12-05: el desarrollador lo vio muy rápido; todo a la mitad de velocidad y el zumbido casi quieto) | Periodo del latido, uno por cúmulo, desfasados |
| `shimmerStep`, `shimmerSteps` | 3,5 s, 1 | La rampa rosa → cian → menta de las aristas se corre un escalón entero y vuelve, como luz que corre por las facetas |
| `glint`, `glintEveryMin/Max` | 1, 8–14 s | Un destello: banda dura de 1–2 píxeles que sube por una familia de aristas de cada cúmulo |
| `glintSpeed`, `glintBand`, `glintTravel` | 2,5 m/s, 0,08 m, 3 m | Velocidad, grosor y recorrido del destello (de la punta a la bóveda) |
| `hum`, `humRate` | 0,02, 3 Hz | Zumbido: parpadeo de ±2 % en escalones en las aristas (la luz más viva) |
| `rayFollow` | 0,5 | Parte del latido de su cúmulo que sigue cada haz de cristal (encima de su respiración de luz-rayos) |

La malla no se mueve. Con menos movimiento (opción de vibración de cámara apagada, como `ShaftLife`) la luz queda quieta.
Sin bloque o todo a 0: cristales quietos (el Núcleo). Tests: `CrystalLifeTests`. Pruebas: clip
`production/qa/evidence/arte-zonas/cristales-vivos-L1.mp4` (techo de L1, 10 s) y tira de fotogramas
`cristales-vivos-tira.png` (latido y deslizamiento del tono cada 0,4 s; ampliado 2x, un destello subiendo por una arista).

### Aguas muertas: los salones ahogados del gigante
El desarrollador: "no encaja con el resto del juego" (se leía como azul plano con cuatro árboles muertos). Se conserva su
identidad (agua negra azulada, poca luz, niebla) y se le da un motivo y profundidad como al resto (`RoomDressing.Drowned.cs`):

- **Salones ahogados** (`proc:hall`): tramos de un salón del pueblo de piedra, dos columnas (`ProcMesh.RuinColumn`, las de
  las Ruinas) y el arco entre ellas (`ProcMesh.ArchRib`, sección redondeada, nunca una barra cuadrada), hundidos en el agua
  (12–30 %); el 40 % rotos (una columna partida y el arco a medias). En el fondo (`far.trees`, piedra clara `drownedStone`)
  con ritmo de columnata, y más cerca y más oscuros en la banda media (`mid.boulders`, `drownedMid`). Cada sala con escena
  sigue teniendo su ancla (M1 arboleda, M2 galería, M4 raíces, M6 lago) con los salones detrás.
- **Niebla en capas** (`air.mist`): tres capas de bancos anchos entre los planos (3,4, 8,3 y 13,8 m), que se deslizan
  despacio; el pie de cada plano se hunde en ella.
- **Algas que brillan** (`mid.algae`): mechones azul pálido colgando de los hombros de los arcos, de los troncos ahogados de
  la banda media y de los que rompen el agua; con halo escalonado (`halo 9fd6ee`, `haloK 0.12`) salvo en el fondo (allí un
  halo bajo un arco se leía como un ojo).
- **Motas** pálidas a la deriva (`air.fireflies` 0,7, color `motes b8dcf0`: campo nuevo del bioma, sin él las luciérnagas
  verdes de siempre).
- **La superficie, muy arriba**: el resplandor del fondo (`far.opening`) sube a `openingHeight 0.8` y algo más fuerte
  (0,14) y recorta las siluetas desde arriba.
- Exposición sin cambios (0,68): entre los Lagos (1,08) y las Ruinas (0,68), como pide su profundidad.

**Segunda pasada (2026-12-05)**: seguía plana y turbia. Con la idea de Fog Canyon / Royal Waterways de Hollow Knight:

- **Contraluz de bruma fría**: el resplandor del fondo pasa a `a8c8e0` (`openingIntensity` 0,35, `openingHeight` 0,55) y el
  muro del fondo a la rampa pálida (`farWall 4a6a84`…`a8c8e0`); los salones ahora son oscuros (`drownedStone 0a1118`…`263848`,
  `drownedMid 080d13`…`1d2c3a`) y se leen como siluetas contra la bruma. Niebla `34506a`. `backPalette` + 8 tonos (rampa
  pálida y verde cian de las algas).
- **Bioluminiscencia verde cian pálida** (`algae 0f3a34`…`c0fff0`, emisión `a0f0d8` 0,6; `halo a0f0d8`, `haloK` 0,25):
  mechones en los arcos y troncos; **vainas que brillan** como farolillos en los troncos (60 %, 2–3 bolas blandas y un halo,
  `RoomView.Pods`); **medusas** grandes y lentas en la banda media (`mid.jellies`: halo y núcleo escalonados, tres hebras;
  ~1 cada 11 m, suben y bajan y derivan despacio, `JellyDrift`).
- **Luz bajo el agua**: cáusticas más vivas (`causticGlow` 0,04 → 0,12, `causticDepth` 4) y tres haces pálidos desde las
  aberturas de la superficie (`shaftStrength` 0,2, `shaftCount` 3, `shaftWidth` 0,14; el sistema de haces vivos).
- **Pozos M0 y M5**: columnas de los salones sobre las masas de las paredes entre los árboles (`back.shaft@pozo`
  `proc:column`) y algas con vainas en ellas (`RoomView.ShaftAlgae`).
- `exposure` 0,68 → 0,72 (curada 0,8): sigue más oscura que los Lagos (1,08) y negro azulada.

Capturas antes | después a zoom real (1920x1080, galería `tools/qa/arte-zonas-manifiesto.txt`):
`production/qa/evidence/arte-zonas/` (`antes-despues-*.png`, `profundidad.png`, `cristal-detalle.png`).

## Arte final: el Pozo de ceniza y el corazón del gigante (arte-final, 2026-12-05, aprobado por el desarrollador)

El Pozo y el Núcleo se leían igual (roca roja oscura). Ahora el descenso da un salto: ceniza parda y gris en el Pozo, y
al llegar al Núcleo el rojo intenso, con el corazón del gigante en N3 como clímax.

### El Pozo (H1, H2): ceniza con brasas
- Bioma propio `pozo` (`Biomes/pozo.json`; la zona H ya no usa `nucleo`). Roca y fondo pardo-grises (`backPalette`
  `070605`…`8a7a68` más dos tonos de brasa `c8582a`, `ff9a48`; `rock 1a1714`…`665a4c`; niebla `1c1814`), sin cristales del
  corazón (`ceil.crystals` 0, `mid.trees` solo agujas de roca de ceniza), guijarros de ceniza (`play.accents`), brasas
  pequeñas en el suelo (`play.glow` 1,3) y en el aire (`air.fireflies` 1,6, `motes ff8a3a`). Las vetas de las paredes de
  H2 (`amberVein`) quedan como brasa tenue (`emissionK 0.35`).
- Luz: bloque `pozo` de `luz-zonas.json`: `exposure 0.5` (más hondo que la Sima, 0,55; por debajo del Núcleo, 0,6),
  `color c89068` (segunda pasada: `d07a40`, 0,55), `colorK 0.5`, sombras `140c0a`, borde `c8a888`. Los charcos de luz de H1 y H2 (`luz-salas.json`) no cambian.
- Sigue sonando `theme_nucleo` (`audio-mix.json`, zona `pozo`); vida en `vida.json` (polvo de ceniza al golpear).

### N3, el corazón del gigante (escena `latido`)
Código: `RoomDressing.Heart.cs` (con `ProcMesh.Vein`/`VeinPath` en `ProcMesh.Heart.cs`). Todo procedural, sin primitivas.
- **El corazón** (primera pasada; ver la segunda abajo) (`far.heart@latido`, radio `minH 3.8`, en el 55–75 % del ancho, detrás del altar, a 12 m de fondo y a media
  altura): núcleo brillante (`heartCore`, `5a1006`…`ffd08a`, emisión `ff6a24` 0,9) con 15 cristales que brotan en abanico
  por arriba y los lados, una cuna de piedra que lo sostiene por abajo (`heartShell`, roca roja con emisión tenue `ff4a1c`
  0,18: la piedra iluminada por dentro), cinco arterias de piedra (3 al techo, 2 al suelo) con una veta de luz encima, y
  detrás dos discos de luz escalonada (modo 7: `ff4a1c` 0,45 y `ff7a30` 0,95) más un centro caliente `ffd08a` 0,38. Las
  masas de la banda de fondo y las rocas de la banda media se apartan delante de él (`BeforeHeart`).
- **Vetas de luz** (`back.veins@latido`, `heartVein`, emisión `ff6a2a` 1,2): 10 vetas que salen del corazón, quebradas y con
  ramas, y vienen hacia delante sobre la roca, hasta las paredes y el techo.
- **Luz desde abajo** (`air.underglow@latido`): halos anchos y planos escalonados detrás de la colina de la banda media (su
  mitad inferior tapada: la luz sube de debajo del suelo). Sin bancos de niebla pálida en el suelo (`air.fog@latido` 0) y
  más brasas (`air.fireflies@latido` 3).
- **El latido, al máximo**: todo lo que brilla es emisivo o halo modo 7, así que late con `_NucleoBeat`. En `mundo.json`
  (`heartbeat.peakRooms ["N3"]`) late más a menudo (`peakEvery 3–3,6 s`, en el resto 5,2–6,4), con más brillo
  (`peakGlow 1.5`) y más rojo en la sala (`peakRoomGlow 1.8`); la sacudida sigue siendo la misma, leve.
- Se conserva todo lo de juego: el altar K y su despertar, las raíces grises que tiran hacia él y la luz cálida de la puerta
  (`FinalAltarLook`; por eso N3 no tiene charco de luz propio: un charco a la vez en pantalla).

#### Segunda pasada del corazón (2026-12-05, petición del coordinador; sustituida por «El núcleo en el pilar»)
La primera versión se leía como un sol o una flor salmón, plana y apagada por la niebla. Ahora:
- **Forma**: una masa facetada grande (`ProcMesh.Rock`) con solo 7 cristales gruesos (`ProcMesh.HeartPrism`, prismas de
  seis caras), sujeta por costillas de roca tallada muy oscura que suben desde la cuna por los dos lados (`ProcMesh.ArchRib`,
  arcos parciales: nunca un anillo cerrado), piedra oscura en las grietas del borde entre cristales, la cuna y las arterias.
  Radio 4 m, a 11 m de fondo: ocupa en torno al 45 % del alto de pantalla.
- **Rampa escalonada**: `heartCore` `5a0a10` → `e03a1a` → `ffb040` → `fff0c0` con luz propia hacia la cámara (NucleoToon
  `_OwnKey`: sin sol, sin niebla) y las bandas del toon más altas (0,3 / 0,66 / 0,93), así que solo las caras de frente
  son blanco-amarillas. Las costillas (`heartShell` `0a0204`…`6a1a12`) llevan luz propia desde arriba: oscuras con canto claro.
- **Fuera de la paleta de fondo y de la gradación de zona**: la escena `latido` añade esos tonos a la paleta de fondo
  (`scenePalettes` del bioma, `BiomeDef.BackPaletteFor`; cada sala empuja su propia paleta al cargar) y el composite deja
  sin gradación de zona los píxeles brillantes del corazón (`_NucleoHeroGlow`: rango de profundidad del corazón, luminancia
  lineal > 0,12), igual que los fragmentos de los jefes se libran del tinte de la corrupción. Es el punto más brillante de la sala.
- **Latido visible**: los tres halos del corazón (`e03a1a` 0,5, `ffb040` 0,85, centro `fff0c0` 0,42) crecen con cada latido
  en 3 escalones (NucleoLight `_BeatSteps 3`, `_BeatSwell` brillo +1,2 y tamaño +12 %; sin parpadeo). El resto de halos
  del juego no cambian (`_BeatSteps 0`).
- **Las raíces grises del altar** (`FinalAltarLook`, no se mueven) quedaban sobre el núcleo: el corazón pasa al 22–44 % del
  ancho (centro x ≈ 10), entre las raíces del lado de la puerta y las que bajan del techo hacia el altar, que lo enmarcan.
  Los cúmulos de cristal de la banda media quedan a la derecha (`mid.trees@latido`, 50–100 %).
- Prueba del latido: `n3-latido.mp4` y `n3-latido-tira.png` (fotogramas antes, en y después de un latido).

#### El núcleo en el pilar (corazon-n3, 2026-12-05, elegido por el desarrollador)
El desarrollador veía el corazón anterior «aleatorio y mal conectado, circunferencias solapándose». Se hicieron tres
propuestas (A geoda partida, B corazón de piedra con costillas, C núcleo en el pilar; `hoja-propuestas.png`); eligió C
(B se leía como un corazón infantil). Es el único corazón: el anterior y las variantes se borraron, sin flag.
Código: `RoomDressing.Heart.cs` (piezas en `ProcMesh.HeartDesign.cs`: `FacetSlab`, `FlatPoly`, `Ribbon`, `Dilate`).
- **Forma**: un objeto simétrico con proporciones escritas como datos (unidades del radio, `minH` 4). La columna del
  gigante, tambores macizos tallados (cuerpo y disco alternos, juntas oscuras) que siguen por encima de la bóveda y por
  debajo del suelo; a media altura, un cristal grande facetado sujeto por dos anillos de ocho bloques de piedra maciza
  (el exterior girado medio bloque), con luz en las juntas: roja entre los de fuera, ámbar entre los de dentro y en el
  hueco entre anillos, blanca alrededor del cristal. Cristal y anillos: ~40 % del alto de pantalla.
- **Profundidad**: a 8,4 m (antes 11), delante de la colina de la banda de fondo, para que se vea entero entre la roca
  delantera de la bóveda y la banda media. Sigue entre las raíces del altar (22–44 % del ancho).
- **Luz desde la forma**: nada de halos redondos. Detrás de los anillos, el octógono crecido en dos escalones (rojo,
  carmesí). Dos acanaladuras de luz ámbar con labio oscuro bajan y suben por la columna; donde llegan a la bóveda y al
  suelo siguen como 4 vetas gruesas (grieta con labio oscuro, tronco y dos ramas, sin ramitas), rojas: un paso por
  debajo del cristal, que es lo más brillante de la sala.
- **Colores exactos de la paleta** (`fff0c0`, `ffb040`, `e03a1a`, `5a0a10` y la paleta de fondo): un color intermedio se
  tramea a rosa o verde en el composite. La piedra va un paso más clara de lo que se ve (la gradación de zona oscurece lo
  tenue ×0,6).
- **Latido** (mismo ritmo, pico en N3): `WorldMotion` publica `_NucleoBeatClock` (tiempo desde el latido, segundo golpe,
  fuerza) y NucleoToon `_BeatWave`/`_BeatOrigin` hace correr una onda en 3 escalones: desde el cristal por las
  acanaladuras (distancia en `uv.x`, no un anillo) y luego por las vetas (11 m/s). El cristal, las juntas y el brillo de
  detrás suben un paso de la rampa (rojo a ámbar, ámbar a blanco), nunca fuera de ella.
- N1 (vetas que vienen de la puerta de N2) y el resplandor bajo del Pozo no cambian.
Capturas antes | después (`tools/qa/corazon-n3-manifiesto.txt`): `production/qa/evidence/corazon-n3/`
(`hoja-antes-despues.png`, `antes-despues-*.png`, `latido.mp4`).

#### H1 (segunda pasada)
Más brasas y más vivas (`play.glow` 3, 0,2–0,35 m, rampa `2a0804`…`ff8a30`, emisión `ff5a10` 0,9; `air.fireflies` 3,2),
guijarros de ceniza más oscuros, y un resplandor bajo y cálido de brasas en un par de sitios (`air.underglow` del bioma
`pozo`: color `c8582a` en `material`, fuerza 1,4, `lift` 1,6 m; H2 sin él, `air.underglow@pozo` 0). La luz del Pozo
`color d07a40`, `colorK 0.55` (las brasas se leían crema). Sigue siendo ceniza oscura (`exposure 0.5`).

### N1 Antecámara (escena `antecamara`)
Era casi negra. Charco de luz roja amplio hacia la puerta de N2 (`luz-salas.json`: `exposure 1.15`, `color ff6a34`,
`colorK 0.35`, centro x 28), vetas de luz que vienen de la puerta de N2 y cruzan la sala hacia el jugador
(`back.veins@antecamara`, 7 vetas de 20–34 m) y un resplandor bajo más débil que en N3 (`air.underglow@antecamara` 0,5,
fuerza 0,6). Sigue más oscura que el clímax de N3.

### N2
Sin cambios (las nuevas ranuras son por escena y no tocan `corazon`); comprobado en las capturas antes | después.

Capturas a zoom real (1920x1080, `tools/qa/arte-final-manifiesto.txt`): `production/qa/evidence/arte-final/`
(`antes-despues-*.png`, `hoja-antes-despues.png`) y clip del latido `n3-latido.mp4` (12 s, 4 latidos). Tests:
`ZoneLightTests` (el Pozo, ceniza, no más claro que la Sima ni el Núcleo), `WorldMotionTests` (el latido culmina en N3),
`ZoneMusicTests` (el Pozo comparte el tema del Núcleo).

## Luz desde el emisor (luces-emisor, 2026-12-05, auditoría nº 2 y nº 3)
La auditoría vio el mismo disco redondo de tres escalones con borde tramado (NucleoLight modo 7) en todo lo que emite
luz. Como en el corazón de N3, la luz sale ahora de la forma del emisor y cae sobre lo que tiene cerca. Código:
`EmitterLight.cs` (formas y ritmos puros, con tests), `RoomView.Emitters.cs`, modo 13 de NucleoLight. Datos:
`luz-zonas.json`, bloque `emitters` (uno por tipo).
- **Resplandor = silueta crecida.** La silueta frontal del emisor (sus vértices, por sectores de ángulo: las puntas de
  un cristal siguen siendo puntas) crecida en 2 o 3 escalones planos (`steps`, m) que se suman (`gains`). Nunca un
  círculo ni anillos apilados.
- **Faroles y lámparas** (`lamp`): la cabeza del farol crecida, detrás de él (el borde iluminado de lo que tiene detrás),
  y una banda baja de luz en el suelo a sus pies (`pool*`), no una elipse. Lámparas de pared, campana y velas igual.
  La ventana del laboratorio (`window`): el contorno de su piso, turquesa.
- **Hoguera del campamento (G1)** (`fire`): las dos llamas crecidas (forma de llama, no la semicúpula de antes) y una
  banda cálida en el suelo; la luz en las caras sigue siendo la del charco local (`LightPool`).
- **Cristales** (`crystal`): un resplandor con la silueta del racimo, uno por grupo (el racimo grande); los pequeños sin
  halo. Respira con su racimo (`CrystalPulse`).
- **Reliquias** (`relic`) y **barreras de jefe** (`barrier`): la bipirámide, el racimo del núcleo y la costura del borde
  crecidos; la barrera echa una banda baja en el suelo.
- **Fragua** (sin diana): la boca del horno es un arco de fuego (colores exactos del fondo `ffd08a`, `f0963a`) con su
  contorno crecido en la cara del horno y luz en el suelo delante; el crisol tiene metal fundido en el labio (lente plana
  con costra `7a3814` y veta caliente) y calor que tiembla hacia arriba (`heat`, `sway`); la colada es su propia cinta
  crecida a los lados y acaba en un charco con costra; el fuego de detrás sube por la cresta de la colina (`forge`); la
  erupción es una lengua que nace del suelo y una banda en el suelo, no discos en el aire.
- **Ritmo por material** (`rhythm`): llama (rápida, irregular), cristal (el pulso del racimo), respiración (lenta,
  desigual), metal fundido (oleadas lentas), fijo. Cada emisor saca su propio periodo (`period ± periodSpread`) y su
  fase de donde está: dos faroles nunca laten a la vez.
- **Sin tocar**: el resplandor bajo del Pozo y del Núcleo, el latido de N3 y la luz del altar final (siguen con el modo
  7; el latido de N3 ya lo aprobó el desarrollador).
- Capturas antes | después: `production/qa/evidence/luces-emisor/`.

**Aguas muertas (halos-agua, 2026-12-05, auditoría nº 2)**: ya no queda ningún disco en la zona (`HaloMat` borrado).
Emisores `algae`, `pod` y `jelly` en `luz-zonas.json`; color el `halo` del bioma (`a0f0d8`, de su `backPalette`) a `haloK`.
- **Algas** (`algae`): la luz vive en la hebra. Un núcleo claro por el centro de cada tallo (`coreWidth`, `coreGain`) y la
  hebra crecida en dos escalones planos detrás (`steps`), cortado en 3 tramos (`along` 0,35 · 0,6 · 1): **más brillo en
  las puntas**. Cada tramo va `ripple` de periodo por detrás del de arriba: la respiración baja por el tallo. La luz se
  mece con la misma corriente que la hebra (NucleoLight `_Current`, la fórmula de NucleoToon). Donde el mechón cruza la
  línea del agua, o se queda a menos de `glintReach` (1,2 m), un brillo bajo y roto sobre la línea (`pool*`), a la mitad
  si solo se acerca. En el fondo lejano, sin luz propia (bajo un arco se leía como un ojo).
- **Vainas** (`pod`): la silueta del racimo crecida en dos escalones, una por racimo.
- **Medusas** (`mid.jellies`, `jelly`): una campana de verdad (cúpula blanda, plana por debajo) con luz por dentro (su
  contorno encogido a 0,8 y 0,45 y bajado hacia el borde: dos escalones planos, lo más claro dentro), la silueta de la
  campana crecida detrás en dos escalones (`steps` en partes del ancho) y las hebras con un núcleo tenue que se apaga hacia
  la punta. Cada medusa, alga y vaina saca su periodo y su fase de donde está (`period ± periodSpread`). La medusa
  enemiga no llevaba halo (brilla por sus partes), no cambia.
- Capturas antes | después y clip: `production/qa/evidence/halos-agua/`.


## Venas de la corrupción (venas-corrupcion, 2026-12-05; auditoría fila 4 y fila 11)
Antes las venas eran isolíneas de un campo de ruido en `NucleoCommon.hlsl` (`step(abs(n1-0.5),0.02)`): a baja resolución
se rompían en puntos magenta, como pistas de circuito, sin origen ni forma. Se quitaron del shader (el drenaje de color de
la corrupción sigue igual) y ahora son geometría con el lenguaje de N3. Un solo estilo, sin flag.
Segunda pasada tras la revisión del coordinador (la primera eran trazos rosa neón de grosor fijo, como un rotulador):
- **Origen**: lo corrupto que sigue en pie (costra, nodo, raíz, espinas, agua turbia: `cDNXwnaf`) y el jefe sin vencer.
  Como mucho 3 orígenes por sala, separados 7 m. Nacen justo bajo el pie del origen, a 0,5 m bajo la superficie que pisa el
  jugador (no en la franja de tierra del borde inferior ni en el techo).
- **Jerarquía**: por origen, un tronco a cada lado que sigue la roca bajo su superficie, dos ramas algo más hondas y una
  ramita por rama, adelgazando claramente (hasta el 22 %). Los quiebros van en tramos irregulares de 2 a 5 pasos con
  semilla, nunca una onda. Nunca a menos de 0,3 m del aire ni fuera de la sala (no cruzan siluetas) y nunca se cruzan.
  En roca fina (la losa de M3 sobre el agua) solo una grieta corta con espolones, nunca una barra.
- **Valor**: casi todo es grieta oscura: labio `1a0d1f` y cuerpo `4a2156`. Solo el tronco lleva un núcleo fino `d055c9`, y
  solo en sus primeros 5 m desde el origen, adelgazando hasta desaparecer. Las ramitas son grietas oscuras sin pulso.
- **Pulso**: sale del origen y viaja por troncos y ramas (`uv.x` = metros desde el origen), subiendo el cuerpo a `9c3c9e` y
  `d055c9` en su frente; cada origen con su periodo (3,4–4,6 s) y su fase. Nada cerca del blanco: la gradación de zona
  convertía `ffd6f7` en lavanda.
- **Purificar**: solo se dibujan donde la sala sigue corrupta (NucleoToon `_CorruptVein`, el mismo campo que el drenaje),
  así que la onda las borra y una sala limpia no tiene ninguna; lo ya purificado no hace crecer venas.
- **N1** (fila 11): las vetas rojas ya no son un paseo aleatorio: 4 surcos gruesos del corazón (labio oscuro, tronco y dos
  ramas, como en N3) convergen en la puerta de N2, más gruesos allí, y el latido sale de esa puerta y corre por ellos.
Código: `CorruptVeins.cs` (crecimiento, lógica pura), `RoomView.Veins.cs`, `ProcMesh.VeinStrip`, `RoomDressing.Heart.PutVeins`.
Datos: `Resources/venas-corrupcion.json`. Tests: `CorruptVeinsTests`. Capturas: `production/qa/evidence/venas-corrupcion/`.
