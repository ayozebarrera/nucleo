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
- Los colores salen de la paleta global (`NucleoPalette`); un bioma nuevo añade su grupo de colores ahí.
- Comprobar cada bioma con capturas a tamaño real en `production/qa/evidence/` frente a la imagen de referencia.
