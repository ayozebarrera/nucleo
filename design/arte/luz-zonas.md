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
  que el Bosque, el Pueblo sin haces, los Lagos tan claros como el Bosque y el Núcleo oscuro).
- Capturas de referencia: `production/qa/evidence/luz-zonas/` (P2, G1, G2, G7, B1, B3, B10, título, mapa).

## Zonas construidas

| Zona | Fuente | Carácter | Valores clave |
|---|---|---|---|
| **Pueblo** | Luna | Plata suave y fría, sin abanico de haces; sombras azul noche, borde plateado | `exposure 0.95`, `shaftStrength 0`, `rimK 0.6` |
| **Grieta** | Grietas del techo | Penumbra, la zona más oscura de las tres; el gólem y las plataformas se siguen leyendo por el borde de luz | `exposure 0.32`, `colorK 0.18`, haces finos `0.25` |
| **Bosque** | Último sol | Cálido, haces de luz dorada, borde ámbar | `exposure 1.0`, `shaftStrength 0.55`, `rimK 0.85` |
| **Sima** | Setas que brillan desde abajo | Verde oscuro; luz clave bajo la pantalla (`keyY -0.25`), sin haces; raíces muertas colgando y esporas que suben. Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.55`, `colorK 0.55`, `shaftStrength 0` |
| **El Pozo y El Núcleo** | Rojo desde el fondo: el corazón del gigante | Roca rojiza sin vegetación, vetas de ámbar, brasas que suben; el musgo de las caras de arriba es rojo oscuro (`moss`), no el verde de cueva por defecto. Salas flojas 3 (2026-12-04): la roca y la hierba tienen rampas rojas propias (`rock`, `rockFront`, `rockBack`, `rockDark`, `grass`; antes heredaban las de la Grieta), sin setas, flores ni árboles colgando; brasas en el suelo (`play.glow`, `play.accents`), cúmulos de cristal rojo que brillan de pie en la banda media (`proc:heart`, material `heartCrystal`) y colgando del techo (`ceil.crystals`, `coreCrystal`, con su luz roja debajo, `rays ff8a4a`). El Pozo (H2, escena `pozo`) deja vacía la banda de fondo | `exposure 0.6`, `keyY -0.35` |
| **La Cornisa** | Atardecer frío y luna, al aire libre | Acantilado ventoso: cielo violeta a naranja, crestas con nieve, árboles sueltos doblados, viento que arrastra hojas. Sin casas del pueblo. Dentro de la piedra (K2 ermita, K6 torre, K8 ascensor): sillería oscura, columnas enteras rotas a distinta altura y luz por saeteras | `exposure 0.85`, luz cálida rasante `keyX 0.85` |
| **Las Ruinas** | Haces fríos entre columnas | Ciudad del pueblo de piedra: columnas y muros rotos de piedra clara, runas turquesa en piedras caídas | `exposure 0.68`, `shaftStrength 0.5`, borde lateral en banda (`rimSideWidth 5`) |
| **Los Hornos** | Brasas que suben desde abajo | Forja del pueblo de piedra: humo marrón, pilares perdidos en la oscuridad, escoria que brilla en el suelo, chispas que suben. Sombra cálida (no morada). Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.85`, `colorK 0.85`, `keyY -0.15`, `shadow 2a0e06` |
| **Aguas muertas** | Casi ninguna: el núcleo del gigante | Agua negra azulada, árboles muertos ahogados, niebla espesa; pocos destellos de alga azul pálido. Decidido por mí siguiendo la línea elegida (2026-12-03, noche). Tanda 2 de salas flojas (2026-12-04): se distinguen los planos (antes casi negro), troncos ahogados que rompen la superficie con su reflejo roto | `exposure 0.68` (antes 0.36), `keySteps 8`, `keyFalloff 0.3`, `colorK 0.35`, `shaftStrength 0`, `rimSideWidth 6` |
| **Lagos** | **De día bajo tierra** (2026-12-04, idea del desarrollador): una bóveda de cristales con luz propia | Como en los animes de mazmorras hondas con cristales en el techo: se viene de zonas oscuras (Aguas muertas, la Grieta) y de pronto hay mucha luz. Luz clave arriba (`keyY 1.2`) en blanco turquesa (`bff5ec`), haces que bajan de la bóveda (`shaftStrength 0.45`, 7), borde de luz claro; las sombras índigo de la dirección C se quedan (`shadow 142a5c`). Cúmulos de cristal compuestos (un cristal grande y 4–6 menores de un mismo pie, `ProcMesh.CrystalCluster`) colgando del techo de cada sala (`ceil.crystals`, emisivos, cada uno con su haz de luz debajo) y en la bóveda del fondo (`proc:crystal` en `far.trees` y `mid.trees`, material en `leaves`). Fondo un par de escalones más claro en la misma paleta turquesa (dos tonos claros nuevos en `backPalette`), haces del color del cristal (`rays c8fff4`), agua con más cáusticas (`causticGlow 0.16`). Siguen las estalagmitas, arcos, juncos, setas y nenúfares de arte-lagos. Capturas: `production/qa/evidence/lagos-dia/` | `exposure 1.0`, `keyY 1.2`, `shaftStrength 0.45`, `colorK 0.45` |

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
  (`edge` 0,35); dentro, exposición `1.0` (la Grieta está a `0.32`), tinte ámbar `f5b45c` (`colorK 0.3`) y el borde de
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
