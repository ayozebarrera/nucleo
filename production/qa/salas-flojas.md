# Salas flojas: revisión de arte (diagnóstico)

> 2026-12-04, rama `salas-flojas`. Solo es un diagnóstico: no se ha tocado código ni datos, y no se ha lanzado el juego.
> Se lee junto a `design/arte/nivel-de-estilo.md`, `design/arte/auditoria-salas.md` (causas C1-C12) y
> `design/arte/luz-zonas.md`.
> **Rehecha** solo con la galería nueva de main de hoy. Las entradas basadas en `mundo-c` se han quitado, porque esas
> capturas eran anteriores al arte de Sima, Aguas muertas, Hornos, Lagos, Cornisa, Ruinas, Pozo y Núcleo.

## Material revisado

- Todas las capturas, a zoom real (1920x1080), con una lectura de cada PNG:
  - `Builds/galeria-salas/todas/`: Pueblo, Grieta y Bosque. Los momentos de interfaz `m01`-`m09` no se han revisado, porque no son salas.
  - `Builds/galeria-salas/mundo/`: Sima, Aguas muertas, Hornos, Lagos, Cornisa, Ruinas, Pozo y Núcleo.
- Las rutas de la tabla son relativas a `/Users/abarrera/Developer/projects/personal/nucleo/Builds/galeria-salas/`.
- Salas que no están en la galería y que, por tanto, no se han visto:
  - G10;
  - las salas de Lagos L1, L2, L4, L5 y L9-L13.
- Salas que están bien y sirven de referencia:
  - P2;
  - G7 y G12;
  - B1, B4, B5, B8 y B9;
  - F6;
  - L8;
  - K4, que es la mejor referencia de Cornisa;
  - N1;
  - H1, con reservas.

## Lista priorizada (peores primero, máximo 25)

### Gravedad alta

| # | Sala | PNG | Qué falla | Arreglo |
|---|------|-----|-----------|---------|
| 1 | Aguas muertas M1, M2, M4, M6 | `mundo/m09-M1.png`, `m10-M2.png`, `m12-M4.png`, `m14-M6.png` | El agua es un rectángulo con una sola línea recta de lado a lado. Hay líneas verticales blancas dentadas que parecen fallos, y las cuatro salas tienen casi la misma composición. | Dar al agua una orilla irregular y reflejos rotos, quitar las líneas blancas y dar a cada sala un ancla propia (árbol ahogado, raíz, barca). |
| 2 | Cornisa K1, K3, K5 | `mundo/m28-K1.png`, `m30-K3.png`, `m32-K5.png` | Una losa de tierra recta cruza el cielo abierto. Las copas translúcidas flotan, y se repiten las mismas rocas y el mismo árbol muerto (también en K7). | Quitar la losa del cielo, apoyar las copas en su tronco y variar el conjunto de cada sala tomando K4 como modelo. |
| 3 | Hornos F3 | `mundo/m17-F3.png` | Dos tercios de la pantalla son vacío marrón, y cuelga la liana verde de la Grieta. | Componer una forja (yunque, chimenea, brasas al fondo) y cambiar la liana por cadena o raíz quemada. |
| 4 | Aguas muertas M0, M5 | `mundo/m08-M0.png`, `m13-M5.png` | Son pozos con el 50 % de la pantalla negro a los lados. | Llenar los lados con roca y árboles ahogados en capas oscuras, nunca negro plano. |
| 5 | Lagos L7 | `mundo/m26-L7.png` | Dos bloques de roca rectangulares están metidos en agua rectangular. | Convertirlos en rocas CC0 redondeadas y dar a la orilla un contorno irregular. |
| 6 | Grieta G6 | `todas/s05-G6.png` | El pilar del nodo son discos iguales apilados con un rayo pintado, y las lianas son rectas (C11, C9). | Usar un pilar CC0 único, con grietas que brillan, y lianas curvas. |
| 7 | Grieta G2 | `todas/s02-G2.png` | El agua es un rectángulo negro de bordes rectos, y las manchas del fondo se solapan (C7). | Hacer el agua con orilla y reflejo, y fundir las manchas en un solo plano de roca. |
| 8 | Hornos F1, F2, F7, F8, F9 | `mundo/m15-F1.png`, `m16-F2.png`, `m22-F7.png`, `m23-F8.png`, `m21-F9.png` | Hay hiedra verde de la Grieta y charcas turquesa (F1, F2, F9) en una zona marrón con brasas. F7 tiene además un cuadrado oscuro dentro de la charca (x525 y800). | Poner cadenas o raíces quemadas y hacer las charcas de metal fundido (ámbar), y quitar el cuadrado de F7. |
| 9 | Bosque B10 (jefe) | `todas/s23-B10.png` | La copa es un rectángulo redondeado con una franja diagonal, en la sala del jefe. | Sustituirla por una copa CC0 con contorno orgánico. |
| 10 | Ruinas R1-R9 | `mundo/m36-R1.png` ... `m44-R9.png` | Es una cueva verde azulada oscura con columnas rectangulares apagadas, pilares en zigzag (R8) y manchas de suelo color arena. No hay piedra clara ni runas turquesa. | Aplicar la identidad de la zona: columnas claras CC0, runas turquesa que emiten luz y nada de manchas de arena. |

### Gravedad media

| # | Sala | PNG | Qué falla | Arreglo |
|---|------|-----|-----------|---------|
| 11 | Pueblo P1 | `todas/s00a-P1.png` | La rejilla de ladrillos es regular, y una columna blanca dentada en el centro parece un fallo de render. | Quitar la columna blanca y romper la rejilla con ladrillos de tamaños distintos y musgo. |
| 12 | Cornisa K6, K8, K2 | `mundo/m33-K6.png`, `m35-K8.png`, `m29-K2.png` | Las columnas son cuadradas con muescas, el fondo es plano y vacío, y hay óvalos brillantes flotando (K2, K8). | Poner rocas o pinos CC0 en su lugar, un cielo de atardecer en capas y quitar los óvalos. |
| 13 | Hornos F5 | `mundo/m20-F5.png` | Hay pilares de cajas cuadradas apiladas. | Cambiarlos por un horno o chimenea CC0 de una sola pieza. |
| 14 | Pozo H2 | `mundo/m46-H2.png` | Es un pozo con el 50 % de la pantalla negro a los lados, y hay un polígono oscuro flotando en medio. | Poner roca roja en capas a los lados y quitar el polígono, o apoyarlo en la pared. |
| 15 | Grieta G5 | `todas/s06-G5.png` | El 60 % del cuadro es casi negro. | Añadir fondo compuesto (roca, raíces y luz cenital). |
| 16 | Sima S1 | `mundo/m01-S1.png` | El tercio izquierdo es negro puro, los planos son cuadriláteros planos y apenas hay brillo desde abajo. | Poner setas que brillen desde abajo y verde oscuro en capas donde ahora hay negro. |
| 17 | Pilares en zigzag G11, B7, B12, B11 | `todas/s10-G11.png`, `s19-B7.png`, `s13-B12.png`, `s21-B11.png` | Son pilares en zigzag hechos con primitivas (C11). B11 tiene además un árbol que parece una piruleta. | Usar troncos o rocas CC0 y una copa irregular. |
| 18 | Bosque B6 | `todas/s18-B6.png` | El tercio del techo es negro y vacío, y hay un hueco negro abajo a la derecha. | Poner copas cerradas en el techo y raíces o maleza abajo. |
| 19 | Núcleo N2 | `mundo/m48-N2.png` | Los dos tercios superiores están vacíos y apagados, con una losa plana como único elemento. | Componer el lugar: venas rojas que brillen desde abajo y estalactitas. |
| 20 | Pueblo P3 | `todas/s00c-P3.png` | Hay tres postes astillados casi iguales (clones) y un carro que flota en la cima. | Variar los postes (altura, giro, uno caído) y apoyar el carro en el suelo. |

### Gravedad baja

| # | Sala | PNG | Qué falla | Arreglo |
|---|------|-----|-----------|---------|
| 21 | Grieta G3, G4, G8, G9 | `todas/s03-G3.png`, `s04-G4.png`, `s08-G8.png`, `s09-G9.png` | Las franjas negras ocupan un tercio del cuadro. Además: G3 tiene dos líneas verticales rectas y una mesa sobre palos, G4 un bloque flotante, G8 un techo plano y G9 una estela con forma de huevo. | Rellenar las franjas con capas de roca y sustituir cada pieza primitiva por una CC0. |
| 22 | Bosque B2, B3 | `todas/s14-B2.png`, `s15-B3.png` | B2 tiene una franja diagonal en las copas y una copa con agujero. B3 tiene manchas planas solapadas y un altar de losas sueltas. | Usar copas CC0 enteras y un altar de una sola pieza. |
| 23 | Lagos L6, L3 | `mundo/m25-L6.png`, `m24-L3.png` | L6 tiene estalactitas rectangulares, una columna de agua recta y una piedra-huevo. L3 tiene un fondo recargado y una mancha roja sobre la enredadera. | Hacer las estalactitas cónicas y la cascada irregular, y limpiar el fondo de L3. |
| 24 | Sima S3, S5, S7 | `mundo/m03-S3.png`, `m05-S5.png`, `m07-S7.png` | Hay vacíos amplios: el cuarto derecho de S3 en negro, los dos tercios superiores de S5 vacíos y S7 vacía. | Poner setas que brillen y raíces colgando para llenar el cuadro. |
| 25 | Núcleo N3 | `mundo/m49-N3.png` | Un árbol cuelga boca abajo del techo y parece un error, y las raíces onduladas tienen forma de tubo. | Darle la vuelta al árbol o convertirlo en raíz colgante, y dar grosor variable a las raíces. |

## Patrones transversales (arreglar una vez, mejora muchas salas)

1. **Agua rectangular con línea recta.** Afecta a M1, M2, M4, M6, G2 y L7. Un solo componente de orilla irregular lo arregla todo.
2. **Negro plano a los lados o arriba.** Afecta a M0, M5, H2, G5, G3, G4, G8, G9, S1, S3 y B6. Necesita una regla de relleno por capas en lugar del negro.
3. **Elementos de otra zona.** La hiedra verde y las charcas turquesa aparecen en Hornos. Hay que revisar los conjuntos de decorado de cada bioma.
4. **Primitivas** (zigzag, cajas, discos). Afecta a G6, G11, B7, B11, B12, R8, F5, K2, K6 y K8.
5. **Composición repetida.** Afecta a M2, M4 y M6, y a K1, K3, K5 y K7.

## Estado tras la tanda 1 (2026-12-04)

Arreglado en el generador, no sala a sala. Galería con el manifiesto `tools/qa/galeria-salas-flojas.txt`. Las capturas de
antes y después, a zoom real, están en `production/qa/evidence/salas-flojas/{antes,despues}/`.

| Patrón / sala | Estado | Qué se hizo |
|---|---|---|
| P1. Agua rectangular (M1, M2, M4, M6, L7, G2) | **Resuelto en parte** | Las orillas siguen el contorno de la roca con ruido (`RoomView.Water` ShoreWarp). La línea de superficie se rompe en tramos (`waterLook.lineBreak` por bioma). El borde inferior de la banda clara ondula. En G2 la charca turbia es un cuenco y no una caja. La superficie sigue siendo horizontal, como debe ser el agua quieta. |
| P2. Negro plano (M0, M5, H2, G5…) | **Resuelto en parte** | La roca profunda ya no es plana (`_DeepRock` en NucleoToon) y la masa de roca cubre todo el encuadre de cualquier sala. Las paredes laterales tienen relieve (SideBulge). En los pozos estrechos (M5, H2) los lados siguen siendo oscuros a propósito, porque son roca y no fondo. |
| P3. Vocabulario de otra zona (F1, F2, F7-F9) | **Resuelto** | Cada bioma da color a su niebla (`fogBank`) y a sus lianas de fondo (`vine`): en Hornos ya no hay charcas turquesa ni hiedra verde. Los restos verdes de Hornos y de Aguas se han recoloreado. |
| P4. Primitivas (G6, G11, B10, F5, pilares en zigzag) | **Resuelto en parte** | Los pilares son orgánicos y lisos, sin zigzag (RoomSupports). En G6 los grumos del nodo son irregulares y la veta, rota. B10 tiene una copa con bultos. La columna en ruina tiene la base redonda. Las columnas de torre de K6 y K8 (`pillar-stone`) no se han tocado. |
| P5. Composición repetida (M1/M2/M4/M6, K1/K3/K5) | **Resuelto** | Cada sala tiene su `scene` en el generador: arboleda, galeria, raices y lago en Aguas; risco, llano y collado en Cornisa. Cada una lleva su propio conjunto de árboles, rocas y fondo. |
| #2 Losa de K1 | **Resuelto** | La fila tapa de las salas con cielo conserva el colisionador pero ya no se dibuja. |
| #3 F3 vacía | **Resuelto en parte** | Escena `fragua`: columnata, agujas, coladas de metal y braseros. El cuadro sigue siendo oscuro. |
| #7 G2 | **Resuelto en parte** | El cuenco ya no es una caja. Las manchas del fondo no se han tocado. |
| Líneas blancas en Aguas | **Resuelto en parte** | El brillo del borde de Aguas es más tenue (`luz-zonas.json`) y el musgo colgante va sin contorno. Bajo el techo de M4 y M6 todavía quedan contornos dentados, ya poco visibles. |
| Ruinas R1-R9, K2/K6/K8, P1, P3, N2, N3, B6, S1-S7 | Pendiente | No se han tocado en esta tanda. |

## Estado tras la tanda 2 (2026-12-04)

Rama `salas-flojas-2`. Arreglado en el generador y en los datos, no sala a sala. Galería con el mismo manifiesto
(`tools/qa/galeria-salas-flojas.txt`): antes = main con la tanda 1, después = esta rama; las parejas clave, a zoom real,
están en `production/qa/evidence/salas-flojas-2/{antes,despues}/`.

| Sala / patrón | Estado | Qué se hizo |
|---|---|---|
| Aguas muertas M0-M6, casi negras | **Resuelto** | Luz de zona más alta (`exposure` 0,36 → 0,68) y en escalones finos (`keySteps 8`, `keyFalloff 0.3`): se acabó el arco del escalón de luz que cruzaba el agua. Brillo medio de M1-M6 de ~13 a ~27 (escala 0-255) y del 55-62 % de píxeles casi negros a 26-42 %. Sigue siendo la zona más oscura después de la Grieta y el Núcleo (`ZoneLightTests` en verde). |
| Agua como franja recta de pared a pared | **Resuelto** | Troncos ahogados (`water.snags`, DeadTree CC0) de pie en el agua justo detrás del plano de juego: rompen la línea y su parte hundida se ve oscurecida bajo la superficie. Bajo cada uno, un reflejo roto de trazos pálidos que se acortan con la profundidad. Bancos bajos de barro con juncos más atrás (`water.banks`). La capa que oscurece el agua sigue la línea ondulada (antes tenía el borde recto bajo el valle de la ola) y Aguas no tiene la banda clara bajo la superficie (`waterLook.shallow 0`): eran las dos líneas rectas de lado a lado. |
| Líneas blancas dentadas bajo el techo (M2, M4, M6) | **Resuelto** | Eran tres cosas: las estalactitas en piedra `carved` (su cara iluminada en gris claro), el borde lateral de un píxel en los salientes del techo y el borde hacia la abertura de las siluetas del fondo. Las estalactitas usan la piedra oscura `stalactite`; el borde lateral es una banda (`rimSide`, `rimSideWidth`, ver `design/arte/luz-zonas.md`) y el de la abertura también; los bordes de las siluetas de Aguas bajan a 0,2. |
| Pozos estrechos M0, M5, H2 | **Resuelto en parte** | La pared de un pozo enseña sus bloques más hacia dentro (`WallSideK` 0,35 en `RoomView.BuildRock`) y la roca honda es algo más clara (`DeepRock` 0,38). El borde interior de cada pared coge la luz en una banda. En H2 los lados siguen siendo oscuros (es la roca roja del Pozo con poca luz), pero ya tienen forma. |
| Ruinas R1-R9 | **Resuelto** | Piedra clara tallada (materiales `column`, `ruinMid` y `carved` más claros), runas turquesa que brillan en piedras caídas junto al camino (`play.runes`) y en algunas columnas (`mid.runes`), y destellos turquesa en el suelo en lugar de las manchas de arena (`play.accents` y `play.glow` con el material `glow`). Las columnas (`ProcMesh.RuinColumn`) tienen normales suaves: se leen redondas y no como cajas. R8 ya no tenía zigzag; la línea dentada de su pared era el borde de un píxel, ahora banda. Menos musgo colgando del techo (los rectángulos oscuros). |
| F3, forja oscura | **Resuelto en parte** | Luz propia de la sala (`luz-salas.json`, F3: exposición 1,4 en toda la nave) y coladas de metal anchas (`mid.falls@fragua` `minH` como factor de anchura) en lugar de hilos. Brillo medio de 20 a 26. El fondo sigue siendo humo marrón; la liana trepable no se ha tocado. |
| F5, columna escalonada | **Resuelto en parte** | El estrechamiento del fuste es continuo (antes cambiaba en cada tambor y escalonaba la silueta) y los materiales de columna de Hornos tienen más escalones de valor, así que la columna se ve redonda. Queda una junta entre tambores visible. |
| K6, K8: columnas cuadradas con muescas | **Resuelto** | Las columnas de la torre son `proc:column` (redondas, de una pieza, rotas arriba o colgando de la bóveda) en lugar de `pillar-stone`. |
| P1, N2, N3, S1-S7 | Pendiente | No se han tocado. La columna de líneas blancas de P1 es la entidad `R` del laboratorio (jugable): no se ha cambiado su aspecto. |

Cambios globales a vigilar en el pase: el borde hacia la abertura es una banda en todas las zonas (umbral 0,35 en
`NucleoOpeningRim`) y las paredes anchas sombrean sus bloques más hacia dentro. En la galería las demás zonas cambian menos
de 1 punto de brillo medio.

## Estado tras la tanda 3 (2026-12-04)

Rama `salas-flojas-3`. Arreglado en el generador y en los datos. Galería con el mismo manifiesto, que ahora también captura
G10 y las salas de Lagos que faltaban (`t01`-`t10`; **L9 no existe**: los Lagos son L1-L8 y L10-L13). Antes = main con la
tanda 2 (`Builds/galeria-s3/antes`), después = esta rama (`Builds/galeria-s3/despues`); las parejas clave, a zoom real, están
en `production/qa/evidence/salas-flojas-3/{antes,despues}/`. No se han tocado las lianas trepables, el gólem ni su agua.

### Salas nuevas en la galería

| # | Sala | PNG | Qué falla | Estado |
|---|------|-----|-----------|--------|
| 26 | Lagos L1, L2, L4, L11, L12 | `t03-L1.png`, `t04-L2.png`, `t05-L4.png`, `t02-L11.png`, `t09-L12.png` | Rectángulos oscuros colgando de cada techo y bajo las plataformas (el modelo `hanging_moss`). | **Resuelto**: `ceil.grass` de Lagos son hebras de alga (`Grass_Wispy_Tall`, `Grass_Common_Tall`, densidad 0,7). |
| 27 | Lagos L1, L2, L10, L12, L13 | mismos | Líneas blancas en zigzag a ras del fondo: el borde de luz de las agujas (`midSpire`) y las hierbas grandes (`reedsMid`), del mismo tono que el fondo, así que solo se veía el contorno. | **Resuelto en parte**: bordes a 0,25 (`midSpire`), 0,3 (`farSpire`) y 0,12 (`reedsMid`). |
| 28 | Grieta G10 | `t01-G10.png` | Columna clara recta de arriba abajo (la luz del pozo que baja de G2) y un amasijo de raíz colgando a la izquierda. | Pendiente (gravedad media; no se ha tocado). |
| 29 | Lagos L5, L10, L13 | `t06-L5.png`, `t08-L10.png`, `t10-L13.png` | Se leen bien; L5 es una cámara bajo el agua muy plana. | Sin cambios. |

### Tanda 3: salas pendientes

| Sala / patrón | Estado | Qué se hizo |
|---|---|---|
| N2, N3: el Núcleo se parecía a la Grieta | **Resuelto** | El bioma `nucleo` heredaba la roca y la hierba por defecto (las de la Grieta) y vestía setas, flores y árboles muertos colgando. Ahora tiene rampas rojas propias, brasas en el suelo, dientes de roca oscura delante y cúmulos de cristal rojo-ámbar que brillan de pie en la banda media (`proc:heart`, nuevo en `RoomDressing.PutSlot`) y colgando del techo (`ceil.crystals`). N3 conserva lo que pide `design/narrativa/final.md`: el altar al fondo, la puerta de N2 detrás y las raíces de la sala; ya no hay árbol boca abajo (`ceil.roots` a 0). |
| P1: ladrillo en cuadrícula regular | **Resuelto** | `PrologueSets.Masonry`: hiladas de altura claramente distinta (0,6-1,35 de la hilada), bloques de 1 a 2,9 de ancho y un 16 % de sillares grandes que ocupan dos hiladas. Afecta también al muro del jardín de P2 (mismo estilo). |
| P1: columna de líneas blancas | **Resuelto en parte** | Es la reja de la celda (`CellBarsEntity`, jugable, sin cambios de función): los barrotes son el doble de gruesos (`BarRadius 0.085`), así que se lee el hierro oscuro con el borde de luna en su canto y no solo líneas. |
| S1-S7: Sima sin luz desde abajo | **Resuelto en parte** | `mid.bushes` de la Sima son setas gigantes que brillan en verde (`midGlow`, emisión 0,55) detrás del plano de juego: S5 y S7 ganan la luz de la zona. En los pozos (S1, S3) el suelo de la banda queda bajo el encuadre y no cambian. |
| Lagos: rectángulos colgando | **Resuelto** | Ver #26. |
| F5: junta entre tambores | **Resuelto en parte** | `ProcMesh.RuinColumn` sin anillo de junta, sin desplazamiento entre tambores y sin mellas junto a las juntas. En la captura de F5 sigue viéndose un escalón en la columna de la derecha: parece una columna lejana que coincide en x con otra más cercana, no la junta. |
| F3: forja marrón oscura | **Resuelto en parte** | La luz propia de F3 es más cálida y naranja (`colorK 0.45`, `luz-salas.json`; la exposición se queda en 1,4, el tope de `RoomArtDayTests`). El cambio en la captura es pequeño: el fondo sigue siendo humo marrón. Hace falta una pieza de forja que brille (horno, crisol), no más luz. |
| H2: casi negro y polígono flotante | **No resuelto** | Escena `pozo` con la banda de fondo vacía (`back.wall@pozo`, `mid.trees@pozo`, `mid.boulders@pozo`) y `rockBack` más clara, pero el polígono oscuro sigue en el mismo sitio: no es de esas capas (probablemente la masa de roca del encuadre vista por el pozo). Los lados siguen muy oscuros. |
| G10 | Pendiente | Ver #28. |
| Líneas en zigzag de Lagos | **Resuelto en parte** | Bajar el borde de `reedsMid`, `midSpire` y `farSpire` no las quita del todo en L1 y L12: queda por identificar qué silueta las dibuja. |

Lint de salas: `tools/design/check_rooms.sh` sin PROBLEMAS (H2 solo cambia su `scene`).

## Estado tras la tanda 4 (2026-12-04)

Rama `salas-flojas-4`. Antes = main con la tanda 3 (`Builds/galeria-s4/antes`), después = esta rama
(`Builds/galeria-s4/despues`, y `Builds/galeria-s4/d4` para G10, F3 y F5 tras la última corrección). Las parejas clave, a
zoom real, están en `production/qa/evidence/salas-flojas-4/{antes,despues}/`. No se han tocado las lianas trepables, el
gólem ni su agua (WaterWake). Para el diagnóstico se añadió un flag de QA, `-nucleoHideParts A,B`, que oculta capas de la
sala por nombre (`RoomView.HideParts`); no se usa al jugar.

| Sala | Estado | Causa y arreglo |
|---|---|---|
| H2: lados casi negros y polígono oscuro | **Resuelto** | Ocultando capas (`FarWall`) se vio que el polígono y las bandas verticales eran la pared lejana (`FarWall`): en un pozo de 150 filas era lo único que había detrás, y su sombreado por escalones se leía como polígonos flotando. Nuevo slot opcional `back.shaft` (`RoomDressing.BuildShaftWalls`, `back.shaft@pozo` en `nucleo.json`): masas de roca roja que salen de las dos paredes a varias profundidades de arriba abajo, una segunda pared más brumosa detrás y cúmulos de cristal del corazón que brillan en algunas. El pozo tiene paredes con volumen y luz. |
| P1: columna de líneas blancas | **Resuelto** | Era la reja de la celda (`CellBarsEntity`, jugable). Siete barrotes martillados casi de canto se solapaban y solo se veía el borde de luna. Ahora es una reja girada hacia la cámara: cinco barrotes rectos y lisos (`PrologueArt.Rod`), dos pletinas con remaches y una cerradura (`PrologueArt.Plate`). Misma función y mismo colisionador. |
| G10: columna clara y amasijo colgando | **Resuelto en parte** | La columna clara eran los haces de luz de la zona cayendo por el canal de agua entre dos pilares rectos. El canal de agua (`waterLook.channelShade` de la Grieta, solo afecta a G10) tiene ahora pared de roca detrás y una capa que oscurece el agua y la luz. El amasijo eran lianas con hojas y hierba colgante a contraluz: la escena `anegada` de G10 las quita y deja estalactitas y más fleco de musgo. Los pilares del canal siguen siendo rectos (son la geometría jugable). |
| F3: forja marrón | **Resuelto en parte** | Sin tocar la exposición (1,4): las coladas de la fragua dan luz propia, un halo escalonado a lo largo de cada colada y un charco de luz donde caen, y los braseros llevan su halo (`fallGlow`/`fallGlowK` en `hornos.json`, solo en salas con coladas de escena). Se lee como fuego vivo; el fondo sigue siendo humo marrón. |
| F5: escalón en la columna | **Resuelto** | Eran dos piezas superpuestas: una columna de la banda media justo delante de una aguja colgante de la banda lejana. Una columna media se aparta ahora de las columnas y agujas lejanas (`farColumns`, `ColumnGap`). |
| L1, L12: líneas blancas en zigzag | **Resuelto en parte** | Era el borde de luz superior del composite (`rimMaxDepth`), que también pintaba la cresta del suelo del fondo y los bultos bajos justo detrás del plano de juego. En Lagos el borde llega ahora a 32,2 m (antes 33,5): las plataformas lo conservan. Queda algún pico suelto en L1 y L12. |

Lint de salas: `tools/design/check_rooms.sh` (ver el informe de la rama). Cambia también un poco la composición de
otras salas con columnas (Ruinas, Hornos): una columna media ya no se coloca delante de una lejana.

## Estado tras la tanda 6 (2026-12-04)

Rama `salas-flojas-6`, sobre la revisión `production/qa/revision-salas-5.md`. Antes = main con la tanda 4
(`Builds/galeria-rev/salas`), después = esta rama (`Builds/galeria-s6/d3`). Las parejas a zoom real están en
`production/qa/evidence/salas-flojas-6/{antes,despues}/`. Hornos, G10 y Lagos no se han tocado (otra rama), ni las lianas
trepables, el gólem ni WaterWake. Todo lo nuevo del generador va detrás de un dato por bioma (por defecto, el aspecto de
antes): `proc:mushroom`, los modelos de `back.shaft`, `softStalactites` y `waterLook.throughDoors`, `streakBubbles` e
`isletFoot`.

| Sala | Estado | Qué se hizo |
|---|---|---|
| Sima S2, S4, S5, S6: setas-primitiva | **Resuelto** | Las setas gigantes son un modelo por código (`ProcMesh.Mushroom`, `proc:mushroom`): sombrero en cúpula con borde ondulado que cae, láminas debajo, pie curvado y más grueso en la base, motas que brillan. Sombrero en tres pasos de la paleta (`mushCap`), pie que brilla pálido (`mushStem`), motas (`mushSpot`). El obelisco de S5 era una de las setas viejas y ya no está. El hueco oscuro entre sombrero y pie era la cresta oscura de la banda media pasando por delante del pie: las setas del suelo del fondo se colocan ahora al frente de la banda (`MushroomMaxZ`), y el pie entra en el sombrero con un cuello ensanchado y un collar bajo las láminas (`mushGills`, valor medio). No hay seta CC0 en el repo con más detalle que los conos de Kenney. |
| Aguas M0, M5: pozo azul vacío | **Resuelto** | Escena `pozo` (`salas_aguas.py`) con `back.shaft@pozo`: masas de roca húmeda (`wetRock`) a varias alturas y profundidades, y árboles muertos ahogados que salen de las paredes hacia el centro. Sin las siluetas lejanas ni los haces de luz (la «U» y los polígonos claros). La corriente de M5 son hileras de burbujas de tamaño y separación desiguales (`streakBubbles`), no trazos de lluvia. |
| Aguas M2: borde izquierdo vertical | **Resuelto** | Era la puerta lateral: el agua acababa en la columna de la puerta. Con `throughDoors` la puerta junto al agua se dibuja como agua. |
| Aguas M1: roca moteada flotando | **Resuelto** | El islote lleva un pie de roca hasta el fondo justo detrás del plano de juego (`isletFoot`, sin colisión). |
| Aguas M2, M4: estalactitas | **Resuelto en parte** | Las estalactitas de Aguas son conos redondos (`softStalactites`, `ProcMesh.Spire`) y el musgo colgante rectangular (`hanging_moss`) son hebras. Las barras de M4 siguen: no son estalactitas, ni musgo, ni árboles, ni soportes ni la roca frontal (comprobado ocultando capas con `-nucleoHideParts`); queda por identificar. |
| Pozos de la Sima S1, S3, S7 | **Resuelto** | Escena `pozo` con `back.shaft@pozo`: masas de roca con setas gigantes que brillan en algunas. |
| Pozos de la Grieta | Sin cambios | No hay pozos en la Grieta aparte de G10 (de la otra rama). |
| Cornisa K3: rocas facetadas gigantes | **Resuelto** | `mid.boulders@llano` son `proc:boulder` redondeadas y más pequeñas (1,2-2,1 m). |
| Ruinas R5: vacío y losas translúcidas | **Resuelto en parte** | Escena `pozo` (la cisterna): masas de piedra trabajada en las paredes con columnas y arcos encima, y columnas que suben del suelo inundado. Las losas de cantos rectos (`stone_largeA/B` en `play.back` y `play.runes`) son rocas redondeadas opacas. El centro sigue dominado por el haz de luz. |
| Ruinas R4, R6, R8, R9: manchas en cuadros | **Resuelto** | Era el musgo del material `carved` (un hash por cubos de 0,2 m en el shader): `moss 0` en Ruinas. Las piedras tienen un tono uniforme con su runa. El arco de R8 no se ha tocado. |
| Núcleo N2: dos tercios vacíos | **Resuelto en parte** | Escena `corazon`: masas de roca roja con un lado iluminado (`heartRock`), agujas que cuelgan de la bóveda, cúmulos de cristal grandes con otros pequeños a sus pies, más brasas y una luz propia roja (`luz-salas.json`, exposición 1,3). La bóveda sigue oscura. |
| Pozo y Núcleo parecidos | Pendiente | No se ha tocado. |
## Estado tras la tanda 5 (2026-12-04)

Rama `salas-flojas-5`. Antes = esta rama sin cambios (main con la tanda 4, `Builds/galeria-s5/antes`), después =
`Builds/galeria-s5/despues`. Parejas a zoom real en `production/qa/evidence/salas-flojas-5/{antes,despues}/` (F3, G10, L1,
L12). No se han tocado las lianas trepables, el gólem ni WaterWake; ni celdas ni colisiones.

| Sala | Estado | Causa y arreglo |
|---|---|---|
| L1, L12: picos sueltos del borde de luz | **Resuelto** | Ocultando capas (`-nucleoHideParts`) se vio que eran las matas grandes de `mid.bushes` de Lagos (`grass_large`, `grass_leafsLarge`): modelos anchos y planos que, girados, llegaban a 1,6 m del plano de juego aunque su centro estuviera en la banda media, dentro del borde de luz. Ahora una mata de `mid.bushes` hecha con modelo se aparta hacia atrás hasta que su frente queda a 4,3 m (`MidBushFront`, más allá del `rimMaxDepth` de todas las zonas). El borde de las plataformas no cambia. Afecta un poco a la colocación de las matas/piedras de la banda media en otras zonas (solo a las que se adelantaban). |
| G10: pilares rectos | **Resuelto en parte** | Nuevo slot opcional `play.pillars` (`play.pillars@anegada`, `RoomView.Pillars.cs`): cada columna de roca de 1-2 celdas con aire a los dos lados se viste con bultos de roca con musgo (encima de la cara y en los costados, sobresalen como mucho 0,3 m), cojines de musgo y raíces. Los bordes ya no son rectos; el pilar sigue leyéndose oscuro (la Grieta es la zona más oscura). Además: la escena `anegada` de G10 se había perdido: la tanda 4 la puso en `Zones/grieta.json`, que el lint regenera desde `tools/design/salas_grieta.py`, así que volvían la hierba colgante y las lianas. Ahora está en el generador (`scene="anegada"`). Se probó dar relieve a la pared del canal con bloques de roca, pero bajo el brillo del agua se leían como adoquines: descartado. |
| F3: fondo de humo liso | **Resuelto en parte** | Nuevo slot opcional `mid.forge` (`mid.forge@fragua`, `RoomView.Forge.cs`, material `forgeStone`): hornos de botella con chimenea hasta debajo de la bóveda (con anillo de hierro y boca encendida), yunques gigantes y crisoles con metal fundido en la banda media; detrás, resplandor naranja escalonado que sube desde detrás de la loma; humo en capas (bocanadas oscuras desde las chimeneas y bandas de humo que oscurecen a tres profundidades). Columnas de `mid.trees@fragua` de 1,6 a 0,7. Braseros de tamaños distintos (0,7-2 m) y halo más fuerte (`BrazierGlowK 1.3`). Exposición sin tocar (1,4). En la captura de entrada (arriba de la nave) se ven chimeneas oscuras y capas de humo; los hornos, yunques y crisoles quedan en la parte baja de la nave, fuera de ese encuadre. Las chimeneas lejanas aún se pierden algo en la bruma. |

Pendiente de la revisión completa (no tocado en esta tanda): F4 (losas negras en la banda media), F6 y L7.

## Estado tras la tanda 7 (2026-12-04)

Rama `salas-flojas-7`. Antes = main con las tandas 5 y 6 (`Builds/g7/antes`), después = esta rama (`Builds/g7/final`).
Parejas a zoom real en `production/qa/evidence/salas-flojas-7/{antes,despues}/`. El manifiesto
`tools/qa/galeria-salas-flojas.txt` captura ahora también la parte baja de F3 (`m17b-F3-baja`, `-nucleoFeet 48,29`). No se
han tocado VineSpan (lo jugable de las lianas), el gólem, WaterWake ni la fauna (WorldLife/RoomLife/vida.json); ni celdas
ni colisiones. `-nucleoHideParts` acepta ahora prefijos (`Nombre*`), oculta también hijos de las raíces de la escena y
escribe en el log todos los nombres que ve (`[HideParts]`), para encontrar qué dibuja algo.

| Sala | Estado | Causa y arreglo |
|---|---|---|
| F3: pilar de puntos naranjas | **Resuelto en parte** | No era una chimenea: es la liana trepable de la sala (celdas `v`), con decenas de hojitas que cada una llevaba su borde de luz naranja. Los Hornos tienen ahora pocas hojas y grandes en raíces quemadas algo más gruesas (`vineLeafStep 4`, `vineLeafSize 2.6`, `vineWidth 1.3` en `Biomes/hornos.json`; lo jugable no cambia). Se lee como masas oscuras con su borde, mucho menos moteado; arriba aún quedan algunos bordes sueltos. La parte baja de la nave (hornos, chimeneas, crisoles) ya tiene su captura: `m17b-F3-baja`. |
| G10: rectángulo claro del canal | **Resuelto en parte** | Los lados del canal de agua tienen ahora masas de roca con musgo delante del agua, a alturas y salientes desiguales (`BuildChannelEdges` en `RoomView.Pillars.cs`, solo con `play.pillars` y `channelShade`): los bordes ya no son rectos. El relleno del canal sigue siendo más claro que la sala (es el agua iluminada). |
| F4: losas negras en prisma | **Resuelto** | Eran `stone_largeA` y `rock_largeD` de `mid.bushes` (losas talladas planas). En los Hornos `mid.bushes` y `near.stones` son `proc:boulder` redondeadas; `play.back` usa rocas redondeadas. |
| F6: rocas facetadas sobre marrón plano | **Resuelto** | Mismas losas (arriba), y F6 (el Capataz) tiene escena `taller` (`salas_hornos.py`): `mid.forge@taller` pone algún horno, yunque y crisol con su resplandor detrás, sin las coladas de F3. |
| L7: islotes como cajas | **Resuelto** | `waterLook.isletRound 2.4` (Lagos): las esquinas del contorno de un islote rodeado de agua se redondean (abajo con radio 2,4 m, arriba con un tercio), solo hacia dentro, en el dibujo; la orilla del agua sigue al contorno nuevo (`ShoreWarp` usa `Corner`). |
| M4: barras rectangulares | **Resuelto** | Ocultando capas por grupos: no eran columnas, cascadas, puertas, fondo, roca ni entidades; eran el modelo `hanging_moss` de `ceil.grass` (una lámina con el borde en escalones). En Aguas (y Hornos y Ruinas, que también lo usaban) el musgo colgante son hebras largas (`Grass_Wispy_Tall`, `Grass_Common_Tall`), como en los Lagos. |
| R5: haz de luz en el centro | **Resuelto** | El brillo pálido central era la abertura lejana (`far.opening`); en la cisterna (`far.opening@pozo` y `far.rays@pozo` a 0) ya no está. El centro se compone con pisos de arcos del pueblo de piedra sobre repisas al fondo del pozo (`back.shaft` con `proc:arch`, `RoomDressing.BuildShaftWalls`). Queda un haz suave de la luz de zona. |
| R8: el arco | **Resuelto** | El arco claro era el lado iluminado del pilar de roca que sostiene la plataforma (`Supports`), muy abierto en el pie. En las Ruinas (`supportColumns`) la plataforma se apoya en una columna tallada (`ProcMesh.RuinColumn`, material `carved`). |
| N2: bóveda oscura | **Resuelto en parte** | La banda lejana del corazón cuelga cristal del corazón que brilla (`far.trees@corazon`, material `coreCrystal`) y hay el doble de cristales colgando del techo (`ceil.crystals@corazon`). La bóveda tiene ya luz y formas; el cristal grande de la izquierda pesa bastante en el cuadro. |
| Pozo y Núcleo parecidos | **Resuelto en parte** | El Pozo comparte bioma con el Núcleo (cambiarlo movería la música). Ahora las salas del Pozo tienen luz propia terrosa y fría (`luz-salas.json`, H1 y H2, `b8a888`, `colorK 0.75`) y las masas del pozo son de roca parda con vetas de ámbar (`shaftRock`, `amberVein`); el Núcleo conserva el rojo vivo. El latido del Núcleo no se ha hecho. |

Lint de salas: `tools/design/check_rooms.sh` (ver informe de la rama).
