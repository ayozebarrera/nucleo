# Capas de vida: el contrato visual de cada sala

> 2026-12-02. Origen: `docs/referencias/idea-grieta-final.png` (repintado del desarrollador). Decisión del
> desarrollador: separar en capas y elementos todo lo que da vida a esa imagen y aplicar **la misma lista a todas las
> zonas**, cada una con su bioma. Una zona puede ser más pobre o más rica, pero a propósito (con la densidad), nunca
> porque le falte una capa.

## Las capas (de lejos a cerca)

| Capa | Profundidad (z) | Qué hace en la imagen |
|---|---|---|
| **Lejos** | 9 – 18 | Pared del fondo en niebla, una abertura de luz, siluetas de árboles, rayos de luz |
| **Medio** | 5 – 11 | Árboles retorcidos con raíces, rocas grandes con musgo, cascadas finas, lianas colgando |
| **Techo** | sobre los techos, -1.5 – 1.5 | Estalactitas con musgo, lianas gruesas con hojas, hierba colgante, raíces enormes |
| **Juego** | -1.5 – 1.5 | Franja de tierra, labio de hierba, plantas, acentos de flores, setas que brillan, piedras |
| **Cerca** | -4 – -7 | Setas grandes, helechos, piedras oscuras con musgo, brotes que brillan (en oscuro, desenfocados por la niebla cercana) |
| **Aire** | toda la sala | Luciérnagas, hojas que caen, motas de luz, gotas, bancos de niebla |

## Los huecos (slots)

Cada bioma rellena **todos** estos huecos en `Assets/Nucleo/Data/Biomes/<bioma>.json`. Un hueco tiene modelos, un
material de la paleta del bioma y una densidad (0 = vacío a propósito).

| Capa | Hueco | En La Grieta | En el Bosque Hundido |
|---|---|---|---|
| Lejos | `far.trees` | árboles retorcidos en silueta | árboles enormes, más altos y juntos |
| Lejos | `far.opening` | abertura turquesa | claro de luz verde-dorada |
| Lejos | `far.rays` | rayos (salas con luz) | rayos más cálidos y más salas con luz |
| Fondo | `back.wall` | masas de roca con musgo que enmarcan la abertura | menos masas: el bosque es más abierto |
| Fondo | `back.floor` | suelo detrás de la sala hasta la pared; todo lo de detrás se apoya en él | igual, más verde |
| Medio | `mid.trees` | árboles retorcidos | árboles con raíces aéreas |
| Medio | `mid.bushes` | matorral al pie de los árboles y entre ellos | más matorral |
| Medio | `mid.boulders` | rocas con musgo | tocones y rocas cubiertas de musgo |
| Medio | `mid.falls` | cascadas finas | hilos de agua entre raíces |
| Techo | `ceil.stalactites` | estalactitas con musgo | raíces que cuelgan en punta |
| Techo | `ceil.lianas` | lianas con hojas | cortinas de musgo colgante |
| Techo | `ceil.grass` | hierba colgante | hierba colgante |
| Techo | `ceil.roots` | raíces enormes | raíces enormes, más |
| Techo | `ceil.moss` | fleco de musgo colgando del borde de cada techo | fleco más largo |
| Suelo | `ground.soil` | franja de tierra con estratos bajo cada suelo (minH–maxH = grosor) | franja más gruesa |
| Suelo | `ground.stones` | piedras incrustadas en la tierra | menos piedras |
| Suelo | `ground.roots` | raíces que bajan por la tierra desde la hierba | más raíces |
| Juego | `play.plants` | helechos, plantas | helechos, plantas grandes |
| Juego | `play.back` | arbustos, hierba alta | arbustos, hierba alta |
| Juego | `play.accents` | flores cálidas | flores cálidas, más |
| Juego | `play.glow` | setas turquesa | setas turquesa y ámbar |
| Juego | `play.stones` | piedras con musgo | piedras y troncos caídos |
| Cerca | `near.big` | setas grandes | setas gigantes |
| Cerca | `near.plants` | helechos | helechos, hojas grandes |
| Cerca | `near.stones` | piedras oscuras | raíces oscuras |
| Aire | `air.fireflies` | luciérnagas | más luciérnagas |
| Aire | `air.leaves` | hojas que caen | hojas y esporas |
| Aire | `air.drips` | gotas | gotas |
| Aire | `air.fog` | bancos de niebla | bancos de niebla |

El labio de hierba y la pared del fondo existen siempre: son la sala misma. La cara frontal de la roca la pinta el
shader (`NucleoToon`, `_Detail`): masas de roca tranquilas (bloques grandes redondeados con sombreado suave en 2-3 valores, pocas grietas, repisas anchas, musgo en algunos lomos, más oscuras hacia dentro), y bajo cada suelo una franja de tierra de terrones suaves con pocas vetas cortas y onduladas, piedras todas distintas, raíces y hierba que cuelga del borde; las esquinas de la roca contra el aire se redondean en la malla (`RoomView.CornerRounding`); los huecos
`ground.*` y `ceil.moss` le dan colores y cantidades.

## Reglas

- Una zona nueva **copia** el JSON de otra y cambia modelos, colores y densidades; no se quita un hueco, se pone a 0
  con una nota de por qué.
- Todo lo que no se juega (Lejos, Medio, Cerca) no tiene colisión y nunca tapa al gigante: Cerca va por debajo de la
  línea del suelo o en los bordes.
- Nada flota: los árboles y rocas de Medio y Lejos se apoyan en `back.floor` con la base enterrada.
- Las siluetas lejanas son formas sólidas (sin recorte de hojas): con niebla, el recorte se rompe en fragmentos.
- **Fondo suave (2026-12-02).** Las tarjetas de hoja de los árboles de fondo se leían como cristal roto. `far.trees`,
  `mid.trees`, `mid.bushes` y `mid.boulders` usan ahora formas procedurales suaves (`ProcMesh.Soft.cs`), pedidas en el
  JSON con nombres `proc:`: `proc:round` (copa ancha), `proc:tall` (copa alta y estrecha), `proc:lean` (tronco inclinado),
  `proc:bush` (matorral de 3–4 bultos) y `proc:boulder` (roca lisa). Un árbol es tronco con dos ramas (`material`) y una
  copa de 5–6 bultos redondos (`leaves`) que comparten una normal de cúpula: 2–3 bandas de valor, luz arriba-izquierda.
  Lejos usa `farLeaves` (claro, poco contraste, hacia la niebla); Medio usa `midLeaves` (más oscuro, ya sin máscara).
  `back.wall` y la pared del fondo tienen normales suaves y `back.wall` va sin contorno. Pocas formas grandes y
  tranquilas: el matorral de Medio es la mitad de denso que antes. Las lianas con hojas (juego y `ceil.lianas`) no
  cambian. Evidencia: `production/qa/evidence/fondo-suave/` (antes/después).
- **Pase de fondo 3 (2026-12-02).** Profundidad y luz en vez de más ruido:
  - La niebla sigue una curva en S (`NucleoAtmosphere`): Medio queda bastante limpio; los árboles lejanos y la pared
    del fondo saltan a escalones de valor separados, más claros y más azules.
  - La niebla es más oscura lejos de la abertura (`_NucleoOpening`, que pone cada sala): centro claro y lados oscuros.
  - Un material de bioma puede llevar `rim` (0–1): un borde claro, teñido del color de la abertura, en el lado de la
    silueta que mira hacia ella. Lo llevan `farLeaves`, `midLeaves`, `treeSil`, `midBark`, `boulder` y `backWall`.
  - La corrupción detrás del plano de juego es solo un tinte apagado, sin venas ni brillo, y queda bajo la niebla
    (`NucleoCorruptApplyDepth`). En el plano de juego no cambia.
  - `far.rays` sale de la abertura y se coloca entre Medio y Lejos (z 7–11), así los árboles de Medio cortan los rayos:
    4 rayos en salas con luz y 2 tenues en el resto.
  - `mid.boulders` y `back.wall` tienen 5–6 caras grandes talladas, nunca planas arriba para que el musgo no se
    convierta en una mancha. Por eso el musgo de esas rocas baja a 0.22 y 0.28.
  - En salas más altas que los árboles, uno de cada dos árboles de Lejos y de Medio tiene un tronco largo, y su copa,
    del tamaño normal, llena la mitad de arriba hasta el techo.

  Evidencia: `production/qa/evidence/fondo-pase-3/` (antes/después: G1, G4, G6, G7, G11, B1, B4, B6).
- **Pase de fondos 4 (2026-12-02): nada flota y bandas de profundidad.**
  - *Nada flota (la regla, no casos sueltos).* Cada banda del fondo tiene **su propio suelo**: una loma que cruza toda
    la sala a la profundidad de la banda (`RoomDressing.BuildBandGround`), pintada con el material de la banda. Todo lo
    de la banda se apoya en la cima de su loma con la base enterrada (`BandTop`): árboles 0,6 m, matorral 0,3 m, rocas
    un 30 % de su alto; las cascadas acaban en ella. Como tronco y loma tienen el mismo material y la misma
    profundidad, la niebla les da el mismo valor y se leen como una sola silueta que crece de su suelo. Medio: loma en
    z 4,0–7,6 (alto 0,4–1,3 m sobre `back.floor`); Fondo: z 8,8–13,2 (0,8–2,6 m). Los bancos de niebla se pegan al suelo
    de su columna en vez de flotar a una altura fija.
  - *Una familia de color por banda.* Un material de bioma puede llevar `band` (`mid`, `back`, `far`): su musgo sale de
    su propia rampa (no del verde global), va sin contorno, y la rampa es casi plana (un valor por banda). Además el
    bioma tiene `backPalette`: todo píxel por detrás del plano de juego (desde 2,6 m detrás) se ajusta a esa paleta en
    vez de a la global, salvo que la global esté claramente más cerca (luciérnagas, rayos y flores conservan su color).
    Antes, la niebla dejaba tonos intermedios que el ajuste a la paleta global convertía en marrones, oliva y grises:
    de ahí la mezcla de colores.

  | Banda | Profundidad (z) | Qué hay | La Grieta (rampa) | Bosque Hundido (rampa) | Valor |
  |---|---|---|---|---|---|
  | Cerca | -4 – -7 | setas, helechos, piedras | `050c0b`–`17302c` (sin cambios) | igual | casi negro, silueta |
  | Juego | -1,5 – 1,5 | roca, tierra, hierba, plantas, gólem | sin cambios (el más contrastado) | sin cambios | todo el rango |
  | Medio | 4 – 7,6 | `mid.*`, `back.floor`, loma de Medio | `0b2225` `0f2b2e` `153a3c` `1d4a48`, tronco un paso más oscuro | `0c2218` `10291c` `163522` `1f4529` | oscuro, poca niebla |
  | Fondo | 8,8 – 13,2 | `far.trees`, `back.wall`, loma de Fondo | `0e3033` `10363a` `133c3f` `174446` | `10301f` `133624` `163c29` `1a4430` | medio: la niebla lo sube a mitad de camino |
  | Lejos | 16 – 19 | pared del fondo (`farWall`), abertura | `2b6c69`–`4a9088`, abertura `c9fff0` | `3a7a5e`–`5b9c7c`, abertura `d9f2d6` (antes amarilla `e8f7c0`) | claro, casi el color de la niebla |

  `backPalette` de La Grieta: `0a1f22 0f2b2e 17434a 1f5f63 2a5a58 2f7f7a 3c7a6c 5b9b85 5fb3a3 84b9a0 9fe0cf aacfc0
  c9fff0` (solo turquesas). Del Bosque: `0b1a12 1b2a24 1d4a2c 2f4438 2a5a58 3c7a6c 5b9b85 84b9a0 aacfc0 c9fff0` (verdes
  y verde-turquesa, sin oliva ni amarillo). Evidencia: `production/qa/evidence/fondos-pase-4/`.
- Los colores salen de la paleta global (`NucleoPalette`); un bioma nuevo añade su grupo de colores ahí.
- Comprobar cada bioma con capturas a tamaño real en `production/qa/evidence/` frente a la imagen de referencia.

- **Variedad por colocación (2026-12-06, auditoría del 2026-12-05, filas 8, 13 y 14).** Nada sale de una sola
  forma repetida ni de un reparto a paso fijo. Todo se decide con la semilla de la sala y el índice de cada pieza
  (`World/Variety.cs`): la misma sala se ve siempre igual y dos vecinas nunca comparten silueta.
  - *Pilares bajo las losas* (`RoomSupports.cs`): cinco siluetas (inclinado, de dos troncos, retorcido, con raíces que
    agarran la roca de abajo, partido), cada lado con su propia curva. Las losas flotantes son asimétricas: un extremo
    cuelga más, el otro se adelgaza y se socava, una o dos mellas abajo y el borde de atrás irregular. La parte de
    arriba (donde pisa el gólem) y los colisionadores no se mueven (test `PlataformasClonTests`). Los arcos de roca
    (`proc:arch`) tienen una pata más alta y la clave descentrada.
  - *Colgantes del techo* (`BuildCeiling`, `CeilingCrystals`, fleco del shader): en grupos (uno grande con uno o dos
    pequeños), con tramos de roca desnuda y huecos que cambian; como mucho un protagonista por pantalla. El techo
    grueso sube en huecos suaves entre grupos (solo hacia dentro de la roca).
  - *Árboles de fondo* (`ProcMesh.Trees.cs`): además de `round`, `tall` y `lean`, copas en pisos planos (`tiers`),
    tronco partido con una copa ladeada (`broken`), dos guías (`fork`), árbol pelado con pocos mechones (`sparse`) y
    caído (`fallen`, solo en Lejos). Lejos y Medio van en grupos con huecos de niebla. La Grieta y el Bosque tienen un
    árbol viejo por sala (`mid.hero`, `proc:ancient`), la masa protagonista de Medio, al borde del brillo de la abertura.
  Evidencia: `production/qa/evidence/plataformas-clon/` (vídeos antes | después).

## El mundo reacciona al gólem (2026-12-04)

Ambiente, sin combate ni daño: el peso del gigante (pilar "el peso", `design/concepto.md`) se nota en lo que le rodea.
Reglas puras en `Assets/Nucleo/Scripts/Gameplay/WorldLife.cs` (tests: `Assets/Tests/EditMode/WorldLifeTests.cs`), vista
en `World/RoomLife.cs` (una por sala, nace y muere con ella), valores en `Assets/Nucleo/Data/Resources/vida.json`.

- **Vegetación que cede.** Al andar, el gólem deja una estela (`WakeField`): cada 0,9 m un "empujón" en sus pies que es
  un muelle amortiguado (0,9 Hz, amortiguación 0,22: se dobla hacia donde va, vuelve despacio y se pasa un poco). Un
  aterrizaje fuerte o un Pisotón deja uno radial (las plantas se apartan del golpe y tiemblan). Son 16 vectores
  globales que el shader suma por raíz de planta (`NucleoWakeAt` en `NucleoCommon.hlsl`): lo usan todos los materiales
  de follaje con `sway` > 0 (`play.plants`, `play.back`, `play.accents`, `near.plants`, al 60 %) y la hierba del labio.
  Lejos, Medio y Fondo (z > 2,2) no se doblan. Coste fijo, no depende del número de plantas.
- **Peso.** Aterrizaje fuerte (`heavy` del motor o ≥ 12 m/s) y Pisotón (×1,5): cae lo que el bioma diga
  (`debris`: hojas que revolotean, polvo, arenilla) de las celdas de techo que hay encima (hasta 9 m, ±4 m), y en
  interiores unas piedrecitas que rebotan una vez. Un solo mesh de cuadros de píxel por golpe (máx. 80).
- **Bichos que huyen (`run`).** Escarabajos de piedra con manchas ámbar (Grieta, Bosque, Ruinas, Sima, Cornisa,
  Pueblo), escarabajos brasa (Hornos, Núcleo) y cangrejitos turquesa (Lagos, Aguas muertas): pasean por su suelo,
  huyen corriendo al acercarse el gólem (2,6 m) o al oír un golpe (8 m), se esconden al final de su suelo y vuelven
  cuando el gólem lleva 2,5 s lejos de su casa y no está en medio.
- **Murciélagos y pájaros (`fly`).** Murciélagos colgados del techo en interiores; en salas abiertas al cielo,
  vencejos que dan vueltas a 5–8 m sobre el suelo. Se espantan (3–4 m o un golpe), salen volando hacia arriba y lejos y
  vuelven a su sitio al rato. En salas abiertas vuela ahora un pájaro de verdad (`pajaro`, ver la fauna de cada zona);
  el vencejo que usaba el modelo del murciélago se ha quitado.
- **Polillas (`moth`).** Revolotean en su sitio; si el gólem se queda quieto 2 s cerca, van a la luz de su núcleo y le
  dan vueltas; al moverse (o con un golpe) se dispersan y vuelven a su sitio.
- **Modelos y paleta.** Las criaturas CC0 que ya usan los enemigos (`Assets/Art/Models/Creatures`, créditos en
  `Assets/Art/CREDITS.md`) a escala pequeña (0,4–0,7 m), con colores vivos de la paleta del juego (piedra y ámbar del
  gólem, turquesa en el agua), sin cristales de corrupción ni contorno propio.
- **Límites.** Como mucho 8 criaturas por sala (`maxCrittersPerRoom`); cuántas de cada especie con `per30m` (por cada
  30 m de ancho) y dónde (`where`: `any`, `sky`, `interior`).

**Añadir una especie**: una entrada en `species` (modelo, `motion`,
tamaño, clips, paleta por material, radios y tiempos) y una línea en la `life` del bioma. Una forma nueva de moverse
(nadar, colgar de una liana...) es un valor más de `CritterMotion` y su caso en `Critter.Tick`; la vista
(`RoomLife.CritterView`) ya sirve para cualquier modelo horneado.

**QA.** `-nucleoPilot vida -nucleoLifeWalk <x> -nucleoKeys PISOTON` (quieto 5,5 s, anda hasta x, Pisotón, quieto) y
`-nucleoLifeNear` (solo QA: vuelve a poner las criaturas de la sala alrededor de donde llega el gólem). Evidencia:
`production/qa/evidence/mundo-reacciona/` (`grieta/`: polillas en el núcleo, paso entre plantas, bicho que huye,
Pisotón con lo que cae del techo y el murciélago que se va, vuelven; `pueblo/`: vencejos dando vueltas y espantados).

## Fauna propia de cada zona (2026-12-04)

Mismo sistema (reglas en `WorldLife.cs`, vista en `RoomLife.cs`, datos en `vida.json`), solo ambiente: nadie hace daño.
Tests: `Assets/Tests/EditMode/FaunaZonasTests.cs`. Tope: 8 criaturas por sala entre todas las especies.

| Zona | Especie (`id`) | Modelo | Cómo vive |
|---|---|---|---|
| Lagos | `pez`, `medusita` | `pez` (Quaternius Fish, CC0), `medusa` | **Nadar** (`motion: swim`): dan vueltas por su poza (el cuerpo de la poza: las filas al menos al 60 % de la más ancha, no los pozos que la alimentan). Si el gólem entra en el agua a menos de `fearRadius`, se van a la esquina del fondo más lejana (cada uno a su hueco) y esperan; vuelven cuando el gólem sale del agua o se aleja. Desde la orilla no se asustan (`fearInWater`). El pez es ámbar (contra el turquesa del agua); la medusita, campana clara que brilla |
| Sima | `murcielago-racimo`, `murcielago-cruce` | `murcielago` | **Racimos** de 3 (`cluster`) colgados del techo, delante de las raíces (z -1,3), vientre claro, **balanceo** leve (`sway`) y **ojos que brillan** un instante cada pocos segundos (`blinkEvery`): se leen como animales, no como raíces. Al asustarse **se sueltan** (caen 0,3 s, `Critter.DropTime`) y luego vuelan. Uno o dos **cruzan** la sala volando (`perch: cross`) a 3–4 m del suelo |
| Hornos, Núcleo | `salamandra`, `salamandra-pared` | `lagarto` (propio) | Cuerpo oscuro con manchas y ojos ámbar que brillan. En el suelo y **en las paredes** (`surface: wall`: suben y bajan por la cara de roca, con la espalda hacia el aire); al acercarse el gólem **huyen a la grieta** del extremo de su pared o de su suelo y desaparecen en ella |
| Aguas muertas | `garza` | `garza` (propio) | **Quieta** (`perch: stand`) en la orilla; si no hay orilla seca, vadea en el agua junto a una roca. Mira al agua de vez en cuando. A 4,5 m del gólem **levanta el vuelo** (lenta, hacia arriba y lejos) y al rato vuelve a posarse en su sitio |
| Pueblo, salas abiertas | `pajaro` | `pajaro` (propio) | Pájaro pardo de pico ámbar que da vueltas alto y se espanta |
| Cornisa | `chova` | `pajaro` | El mismo pájaro, negro con pico y patas ámbar |
| Bosque | `ranita` | `ranita` (Quaternius Frog, CC0; 471 triángulos) | Ranita de ámbar con lomo oscuro que **salta** (`hop`: 0,22 m) al moverse y huye saltando |
| Ruinas | `lagartija`; curadas: `vencejo-ruinas` | `lagarto`; `vencejo` (propio) | Lagartija verde piedra en las paredes de roca (no en muros rompibles ni puertas); con la zona curada, vencejos negros que cruzan la sala a 3–5 m |

- **Modelos propios.** No hay pájaro, garza ni lagarto CC0 animado en Quaternius ni Kenney (los de Poly Pizza son de
  Google Poly, CC-BY y sin esqueleto). `tools/art/fauna_proc.py` los construye por código (elipsoides facetados, conos y
  placas posados por piezas en cada fotograma) y los escribe en el formato horneado de las criaturas; el shader toon y la
  paleta del juego hacen el resto. Créditos en `Assets/Art/CREDITS.md` y `creditos.json`.
- **Legibilidad en salas oscuras.** Escarabajos más grandes (0,8 m), caparazón más claro con algo de brillo propio y
  manchas ámbar a plena luz; los bichos de suelo van delante de la hierba del labio (z -1,3). Lo que cae del techo usa
  tonos más claros en Sima, Ruinas, Cornisa, Lagos y Aguas.
- **Pulido fauna-2 (2026-12-05).** Borde de luz por especie (`edge`, `edgeWidth`, `edgeGlow`: una carcasa de caras
  traseras empujada hacia fuera, como el casco de los enemigos, siempre encendida) en escarabajos, murciélagos,
  salamandras y lagartijas, en la familia ámbar del gólem; los peces llevan el borde oscuro (contra el agua clara). Peces
  de lomo oscuro y vientre ámbar; vencejos de las Ruinas con modelo propio (`vencejo`, alas en hoz, cruzan la sala:
  `perch: cross`); ranita reducida a 471 triángulos; salamandras de pared delante de las lianas (z -1,3). En el Núcleo
  el latido sube la emisión de todo: la fauna de allí brilla poco de base. Galería: `tools/qa/galeria-fauna-2.txt`.
- **Datos nuevos de especie:** `swim` en `motion`; `perch` `stand` y `cross`; `surface` (`floor`/`wall`), `hop`,
  `cluster`, `fearInWater`, `sway`, `blinkEvery`/`blinkTime`/`blinkGlow`; `where: water` en la vida del bioma. Las
  pozas, las orillas y las caras de pared las calcula `RoomView.Life.cs` a partir de la rejilla.
- **Evidencia** (build `--test`, zoom real): `production/qa/evidence/fauna-zonas/<zona>/` — `lagos/` (calma, el gólem
  entra, huyen, escondidos), `sima/` (racimos, se sueltan, huyen), `hornos/`, `aguas/` (garzas, se alzan), `pueblo/`,
  `cornisa/`, `bosque/`, `ruinas/` (lagartijas en la pared), `oscuras/` (Sima con Pisotón: restos). Captura con
  `-nucleoRoom <sala> -nucleoAt x,y -nucleoPilot vida -nucleoLifeWalk <x> -nucleoLifeNear -nucleoKeys PISOTON,AGUA`.

## El mundo se mueve solo (2026-12-04)

Eventos de ambiente que no necesitan al gólem: nadie hace daño y no tocan el juego (ni colisión, ni altura del agua,
ni enemigos, ni `WaterWake`). Reglas puras en `Assets/Nucleo/Scripts/Gameplay/WorldMotion.cs` (temporizadores con
semilla por sala y visita, envolventes, intensidad por profundidad; tests `Assets/Tests/EditMode/WorldMotionTests.cs`),
vista en `World/WorldMotion.cs` (se arranca sola con la escena, sigue a `ZoneGame.Room` y empieza de cero en cada sala),
valores en `Assets/Nucleo/Data/Resources/mundo.json` (qué biomas, cada cuánto `every`/`first`, sonido y volumen).

| Dónde | Evento | Cómo se ve | Sonido |
|---|---|---|---|
| Cornisa | **Ráfaga** (`wind`, cada 11–19 s) | Un frente que cruza la sala a 16 m/s: toda planta con `sway` y la hierba se inclinan juntas hacia el mismo lado (`lean` 0,45 m por m de altura, con temblor), hojas y motas en trazos cruzan la vista, la niebla corre más (`fogPush`) | `wind_gust` |
| Hornos | **Erupción** (`eruption`, cada 13–22 s) | Chorro de chispas desde el charco de una colada o un crisol (`FallPool`, `ForgeGlow`, `CrucibleFire`, `KilnMouth`; si no hay, un punto del suelo del fondo), un resplandor que sube por la colada, los halos de esa colada brillan más y la sala toma un poco de luz | `eruption_far` |
| Hornos | **Burbujeo** (cada 0,6–1,6 s) | Gotas de metal que saltan en los charcos de las coladas | `lava_bubble_1..3` (35 %) |
| Lagos | **El agua respira** (`breath`, continuo) | La línea de la superficie sube y baja 7 cm en 7,5 s (con un oleaje más corto encima), los reflejos brillan más arriba; nenúfares y destellos suben y bajan con ella. Solo shader (`_NucleoWaterBreath` en `WaterWaveAt`) y transformaciones sin colisión | — |
| Cuevas (todas las salas sin cielo) | **Piedras que caen** (`rockfall`, cada 14–26 s) | Polvo y unas piedrecitas que caen detrás del plano de juego (z 1,4–2,2), desde el techo (como mucho desde lo alto de la vista) hasta el suelo, rebotan y levantan un poco de polvo | `rockfall_far_1..3`, muy bajo |
| Núcleo, Pozo, Hornos, Sima | **Latido** (`heartbeat`, cada 5,2–6,4 s) | Doble pulso (lub-dub, 0,32 s) rojo-ámbar: lo que brilla (cristales, venas, braseros) brilla un poco más y enrojece, los halos escalonados laten y la sala toma una luz roja; vibración de cámara muy suave solo desde intensidad 0,5 | `core_heartbeat`, más fuerte cuanto más hondo |

- **Profundidad.** `zones` da a cada zona (letra de sus salas) una profundidad 0–1: Pueblo 0, Cornisa 0,05, Grieta 0,2,
  Bosque 0,3, Lagos 0,4, Aguas 0,5, Ruinas 0,55, Sima 0,68, Hornos 0,76, Pozo 0,9, Núcleo 1. El latido se siente desde
  `start` 0,6: intensidad `((d − 0,6) / 0,4)^1,2` → Sima 0,14, Hornos 0,33, Pozo 0,71, Núcleo 1. Volumen de `minVolume`
  a `volume` según esa intensidad.
- **Accesibilidad.** La vibración del latido pasa por `ZoneGame.Shake`, que respeta la opción "vibración de cámara"
  (`cameraShake`); con `shake: 0` en `mundo.json` se quita del todo. No hay otra opción de "reducir movimiento" en el juego.
- **Coste.** Un solo mesh de cuadros de píxel por sala (`MotionBits`, como mucho 160 vivos), dos o tres quads de luz
  aditiva y cuatro vectores globales (`_NucleoGust`, `_NucleoBeat`, `_NucleoWaterBreath`, más `FogDrift.Push`). Nada por
  planta ni por material.
- **Shaders.** `NucleoCommon.hlsl` (`NucleoGustAt`, mismo cálculo que `MotionCurves.LeanAt`), `NucleoToon` (`ApplySway`
  y la emisión), `NucleoGrass` (la hierba), `NucleoLight` (línea del agua, cáusticas, halo escalonado).
- **Sonido.** Sintetizado por código en `tools/audio/synth/gen_mundo_sfx.py` (registrado en `build.py`; se regenera con
  `tools/audio/build.sh step wind_gust eruption_far lava_bubble rockfall_far core_heartbeat`). Volumen de ambiente:
  ráfaga −27 LUFS, erupción −24, burbujas y piedras −30 (como las gotas), latido −23 (casi todo grave).
- **QA.** `-nucleoWorldEvent wind|eruption|rockfall|heartbeat` (separados por comas) lanza ese evento a los 2 s de entrar
  en la sala y luego cada 6 s (`-nucleoWorldEventAt <s>`, `-nucleoWorldEventEvery <s>`); el registro dice
  `[Mundo] room ...` y `[Mundo] <evento> ...`. Evidencia (build `--test`, zoom real):
  `production/qa/evidence/mundo-se-mueve/<zona>/` — `cornisa/` (K2: calma y ráfaga), `hornos/` (F3: erupción en el
  crisol), `lagos/` (L1 junto a la poza: `respira-1` arriba, `respira-2` abajo), `sima/` y `grieta/` (piedras que caen),
  `nucleo/` (N2: calma y latido) y `pozo/` (H1, latido más débil).
