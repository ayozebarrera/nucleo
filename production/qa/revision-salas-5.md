# Revisión de salas 5: diagnóstico de arte tras las tandas 1-4

> 2026-12-04. Solo es un diagnóstico: no se ha tocado código ni datos, y no se ha lanzado el juego.
> Se lee junto a `production/qa/salas-flojas.md`, `design/arte/nivel-de-estilo.md` y `design/arte/luz-zonas.md`.

## Material revisado

- Galería nueva de main, a zoom real (1920x1080), con una lectura de cada PNG:
  - `Builds/galeria-rev/todas/`: Pueblo, Grieta y Bosque (30 salas). No se han revisado los momentos de interfaz `m01`-`m09`.
  - `Builds/galeria-rev/salas/`: Sima, Aguas muertas, Hornos, Lagos (L1-L8, L10-L13), Cornisa, Ruinas, Pozo, Núcleo y G10 (58 salas).
- Para comprobar las regresiones se han comparado algunas capturas con las de antes:
  - `production/qa/evidence/salas-flojas-3/antes/m05-S5.png`;
  - `production/qa/evidence/salas-flojas-4/antes/m17-F3.png`;
  - `production/qa/evidence/salas-flojas-4/antes/t01-G10.png`.
- Las rutas de la tabla son relativas a `Builds/galeria-rev/`.

## 1. Salas que siguen flojas (las peores primero, máximo 20)

| # | Sala | PNG | Qué falla | Arreglo propuesto | Gravedad |
|---|------|-----|-----------|-------------------|----------|
| 1 | Aguas muertas M5 y M0 (pozos) | `salas/m13-M5.png`, `salas/m08-M0.png` | El centro del pozo es un plano azul liso. En M5 hay trazos de lluvia verticales y rectos y una silueta en «U» plana, y en M0 solo hay dos rocas sueltas: no se ve un lugar. | Usar `back.shaft` (el de H2) en Aguas: troncos ahogados y raíces que salen de las paredes a varias alturas, niebla por capas y un reflejo abajo. Cambiar la lluvia por goteo irregular. | Alta |
| 2 | Aguas muertas M1, M2, M4 y M6 | `salas/m09-M1.png`, `m10-M2.png`, `m12-M4.png`, `m14-M6.png` | El agua sigue siendo una banda rectangular de pared a pared, con una línea de superficie recta y, en M2, un borde izquierdo vertical. M1 tiene a la derecha una roca moteada flotando, y en M4 las estalactitas son barras rectangulares. | Hacer que la orilla y el borde lateral del agua mueran en roca o barro inclinado, nunca en vertical. Apoyar la roca de M1 en la pared. Usar estalactitas cónicas de piedra `stalactite`. | Alta |
| 3 | Sima S2, S4, S5 y S6 | `salas/m02-S2.png`, `m04-S4.png`, `m05-S5.png`, `m06-S6.png` | Las setas gigantes que brillan (tanda 3) son un cono y un cilindro de color plano, sin textura ni contorno orgánico: se ven como primitivas. En S5 hay además un prisma-obelisco claro. | Cambiarlas por setas CC0 (sombrero irregular, láminas, pie curvado) con la misma emisión. Quitar el obelisco o convertirlo en cristal en racimo. | Alta (regresión) |
| 4 | Hornos F4 | `salas/m18-F4.png` | Dos losas negras con forma de prisma flotan en la banda media, con aristas rectas y un canto claro. Son las piezas más «primitivas» de todo el juego. | Sustituirlas por un horno o una escoria CC0 apoyada en el suelo, o quitarlas. | Alta |
| 5 | Cornisa K3 | `salas/m30-K3.png` | Dos rocas gigantes facetadas (prisma de 6-8 caras) delante del cielo, del tamaño del gólem por cuatro. | Usar rocas CC0 redondeadas y más pequeñas, a media distancia, tomando K4 como modelo. | Alta |
| 6 | Lagos L7 | `salas/m26-L7.png` | Los dos bloques de roca metidos en el agua siguen siendo cajas de cantos rectos. | Usar pilares de roca con la base más ancha y la cima rota, y que el agua los rodee con espuma. | Alta |
| 7 | Ruinas R5 | `salas/m41-R5.png` | Dos tercios del cuadro son vacío verde oscuro. Sobre la cornisa hay dos losas translúcidas, como de cristal, con cantos rectos. | Poner columnas caídas y un arco al fondo para componer el lugar, y piedras opacas en lugar de las losas de cristal. | Alta |
| 8 | Hornos F3 | `salas/m17-F3.png` | Sigue casi igual que antes de la tanda 4: humo marrón, coladas como líneas rectas finas y tres «braseros» con forma de caja casi iguales sobre la cornisa. El halo de las coladas no se aprecia. | Hace falta la pieza de forja que ya se pedía (crisol u horno que brille). Variar los braseros o quedarse con uno. | Media-alta |
| 9 | Grieta G10 | `salas/t01-G10.png` | La pared de roca del canal (tanda 4) se lee como un rectángulo verde plano, de bordes verticales rectos, detrás del gólem. El agua del suelo es un velo claro y uniforme. | Hacer que la pared del canal tenga el borde irregular y relieve, como `SideBulge`, y que el agua tenga orilla y reflejo roto. | Media |
| 10 | Núcleo N2 | `salas/m48-N2.png` | Dos tercios del cuadro siguen vacíos y oscuros. Solo hay un cristal y una mancha de luz en el suelo. | Componer el corazón: venas rojas que brillen en la pared del fondo, cristales colgando y una masa de roca con forma al fondo. | Media |
| 11 | Cornisa K6, K8 y K2 | `salas/m33-K6.png`, `m35-K8.png`, `m29-K2.png` | Las columnas de la torre se leen como bandas verticales rectas sobre un fondo azul vacío, y hay un bloque rectangular arriba a la izquierda. En K2 y K8 siguen los óvalos brillantes flotando: si son jugables, no se entiende qué son. | Poner columnas con capitel o rotura y algo de hiedra, y cielo con nubes detrás. Si los óvalos son jugables, darles un marco; si no, quitarlos. | Media |
| 12 | Sima S1, S3 y S7 (pozos) | `salas/m01-S1.png`, `m03-S3.png`, `m07-S7.png` | Los bordes del pozo son líneas verdes verticales y rectas de arriba abajo, y en el centro hay un plano oscuro vacío. | Dar al borde del pozo un contorno irregular y poner setas y raíces que salgan de las paredes a varias alturas (como `back.shaft`). | Media |
| 13 | Aguas muertas M3 | `salas/m11-M3.png` | A la izquierda hay un bloque oscuro rectangular (entre x100 y x360, y entre y445 e y750), y el fondo es casi negro y plano. | Convertir el bloque en un arco o una cueva de borde irregular, y añadir árboles ahogados al fondo. | Media |
| 14 | Grieta G2 | `todas/s02-G2.png` | La charca es un cuenco negro con la superficie recta, y las manchas del fondo siguen solapándose. | Poner reflejo y brillo en el agua, y fundir las manchas en un solo plano de roca. | Media |
| 15 | Ruinas R8, R4, R6 y R9 | `salas/m43-R8.png`, `m40-R4.png`, `m42-R6.png`, `m44-R9.png` | En R8, un arco claro gigante cae de la plataforma al suelo y parece un fallo. En las cuatro salas, las piedras caídas tienen manchas en cuadros (camuflaje) que parecen una textura mal escalada. | Quitar o recortar el arco de R8. Dar a las piedras un tono uniforme y dejar solo la runa. | Media |
| 16 | Grieta G5, G8, G9 y G12 | `todas/s06-G5.png`, `s08-G8.png`, `s09-G9.png`, `s11-G12.png` | Entre el 35 % y el 45 % del cuadro es marco casi negro alrededor de una ventana pequeña. G8 tiene el techo plano y G9 una estela con forma de huevo. | Abrir la ventana con roca en capas en lugar del marco negro, y usar una estela tallada CC0. | Media-baja |
| 17 | Pueblo P3 | `todas/s00c-P3.png` | Los tres postes astillados siguen siendo casi iguales: son clones. | Variar la altura y el giro, y dejar uno caído. | Media-baja |
| 18 | Hornos F5, F6 y F9 | `salas/m20-F5.png`, `m19-F6.png`, `m21-F9.png` | Hay rocas facetadas de pocas caras y piedras cúbicas sobre el suelo, y las columnas son planos marrones lisos. F6 ya no está a la altura de cuando era referencia. | Usar rocas CC0 redondeadas y columnas con volumen, y poner una pieza de forja en cada sala. | Media-baja |
| 19 | Lagos L5 y L6 | `salas/t06-L5.png`, `salas/m25-L6.png` | L5 es una cámara bajo el agua plana, con una columna de roca y nada más. L6 tiene un hueco claro rectangular en el techo (entre x1100 y x1250, y entre y300 e y490). | En L5, poner algas, cristales y un fondo en capas. En L6, dar al hueco un borde de roca irregular. | Baja |
| 20 | Grieta G3 | `todas/s03-G3.png` | Hay dos líneas verticales rectas de arriba abajo (cuerdas o lianas) y una mesa sobre palos. | Curvar o cortar las líneas y usar una plataforma de raíz. | Baja |

## 2. Regresiones visibles que parecen venir de las tandas

| Sala | Tanda | Qué se ve | Seguridad |
|------|-------|-----------|-----------|
| Sima S2, S4, S5 y S6 | 3 (`mid.bushes` de la Sima son setas gigantes que brillan) | Antes no estaban; ahora son cono y cilindro de color plano, es decir, primitivas a la vista. La luz ha mejorado, pero se rompe la regla de «nada de primitivas». | Comprobado con `evidence/salas-flojas-3/antes/m05-S5.png`. |
| Grieta G10 | 4 (`waterLook.channelShade`) | La columna de luz clara se ha convertido en un rectángulo verde de bordes verticales rectos detrás del gólem. Es menos llamativo, pero sigue siendo una forma cuadrada. | Comprobado con `evidence/salas-flojas-4/antes/t01-G10.png`. |
| Ruinas R4, R6, R8 y R9 | Probablemente la 2 (`play.runes` en piedras caídas) | Las piedras tienen manchas en cuadros, como de camuflaje, que parecen una textura a otra escala. | Sin comprobar: no hay captura de antes de esas salas. |
| Hornos F6 (y F5) | Posiblemente la 4 (`ColumnGap` y `farColumns`, que cambian la composición de las salas con columnas) | F6 era una sala de referencia y ahora se lee como rocas facetadas sobre un fondo marrón plano. | Sin comprobar: no hay captura de antes de F6. |

Una nota que no es regresión: **F3** se ve igual que antes de la tanda 4. El halo de las coladas (`fallGlow`) no se aprecia
a zoom real, así que el arreglo no ha llegado a la pantalla. P1 (la reja), H2 (las paredes del pozo) y la piedra clara
de Ruinas sí han mejorado de verdad.

## 3. Las 5 salas mejor compuestas (referencia)

1. **Pueblo P2** (`todas/s00b-P2.png`). Tiene planos claros (casas, torre, bosque, cielo), luz cálida en las ventanas y se entiende como un lugar de un vistazo.
2. **Bosque B5** (`todas/s17-B5.png`). Tiene un marco de techo con raíces, un claro de luz dorada en el centro y un tronco retorcido que hace de ancla. La silueta del primer plano es buena.
3. **Lagos L2** (`salas/t04-L2.png`). Un arco al fondo como punto focal, haces de luz que llevan la mirada a él, cristales en el suelo y la plataforma a la derecha equilibrando el cuadro.
4. **Cornisa K4** (`salas/m31-K4.png`). Una boca de cueva que encuadra el valle, un monolito, dos luces cálidas y un círculo de piedras: es un sitio con historia.
5. **Ruinas R6** (`salas/m42-R6.png`). Columnas claras con basa, runas turquesa a varias alturas y luz cenital: es la mejor muestra de la identidad nueva de Ruinas (sin contar las piedras con manchas en cuadros).

También sirven B8, B9, G7, L8, L10 y H2, que ha mejorado mucho.

## 4. Identidad por zona (una línea cada una)

- **Pueblo**: se distingue; tiene noche azul-verde, casas con luz cálida y luna. Es la entrada más clara del juego.
- **Grieta**: cueva verde azulada con raíces; se distingue del Bosque por ser más oscura, pero se repite (marco negro y ventana en casi todas las salas).
- **Bosque**: tiene luz dorada, troncos-seta y plataformas con hiedra; es la zona más fuerte y más reconocible.
- **Sima**: se distingue por la luz verde desde abajo, pero comparte con la Grieta las raíces y lianas. Sus setas nuevas desentonan.
- **Aguas muertas**: tiene azul marino monocromo y árboles muertos; se distingue, pero es la zona más floja (agua rectangular y pozos vacíos).
- **Hornos**: el color ámbar la separa, pero le falta el objeto que diga «forja»; hoy se lee como la Grieta en sepia.
- **Lagos**: cian y cristales, agua clara y medusas; se distingue bien, aunque hay salas planas (L5, L7).
- **Cornisa**: cielo de atardecer violeta y ámbar; se distingue, pero la calidad es desigual entre salas (K4 frente a K3 y K6).
- **Ruinas**: columnas claras y runas turquesa; desde la tanda 2 ya tiene identidad propia.
- **Pozo**: paredes de roca roja con cristales; se distingue de Hornos, pero se parece demasiado al Núcleo.
- **Núcleo**: rojo oscuro con cristales ámbar; casi igual que el Pozo. Le falta su ancla (el corazón, venas que laten) y luz propia.

## Patrones transversales (arreglar una vez mejora muchas salas)

1. **Pozos vacíos.** Afecta a M0, M5, S1, S3, S7 y G10. El slot `back.shaft` ya funciona en H2: hay que llevarlo a Aguas, Sima y Grieta con su propio vocabulario en cada zona.
2. **Rocas facetadas de pocas caras y losas en prisma.** Afecta a F4, K3, F5, F6, F9, R5 y M1. Hay que limitar la talla de las rocas de la banda media y usar rocas CC0 redondeadas.
3. **Bordes rectos de agua y canal.** Afecta a M1, M2, M4, M6, L7, G2 y G10. La orilla no debe terminar en vertical.
4. **Primitivas que brillan.** Afecta a las setas de la Sima y a los óvalos de K2 y K8. Lo que emite luz también tiene que ser un modelo con silueta orgánica.
