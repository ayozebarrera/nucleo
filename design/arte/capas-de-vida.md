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
shader (`NucleoToon`, `_Detail`): losas oscuras con grietas, bisel claro arriba y musgo cerca del aire; los huecos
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
- Los colores salen de la paleta global (`NucleoPalette`); un bioma nuevo añade su grupo de colores ahí.
- Comprobar cada bioma con capturas a tamaño real en `production/qa/evidence/` frente a la imagen de referencia.
