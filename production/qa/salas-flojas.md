# Salas flojas: revisión de arte (diagnóstico)

> 2026-12-04, rama `salas-flojas`. Solo diagnóstico: no se ha tocado código ni datos ni se ha lanzado el juego.
> Se aplica junto a `design/arte/nivel-de-estilo.md`, `design/arte/auditoria-salas.md` (B.1, causas C1-C12) y
> `design/arte/luz-zonas.md`.

## Material mirado (zoom real, 1920x1080)

- **El Pueblo, La Grieta, Bosque Hundido:** `nucleo/Builds/pase-noche/despues/` (el pase más reciente que hay en disco,
  2026-12-04 05:36, commit 43500c9). `pase-logros2` y `pase-titulo` ya no están en `Builds/`.
- **Resto de zonas:** no entran en la galería del pase. Una o dos capturas por zona, la más reciente que hay:
  `production/qa/evidence/mundo-c/` (M3, F3, K1, H2, N3, `app/app-S2`), `arte-salas-dia/despues/` (R3, L1, F1) y
  `nucleo/m47-N1`.
- **Miradas:** P1, P2, P3, G1, G2, G3, G4, G5, G6, G7, G8, G9, G11, G12, B1, B3, B6, B7, B10, B12, S2, M3, F1, F3, K1, R3,
  H2, N1, N3, L1.
- **Sin mirar en esta pasada** (hay captura, no dio tiempo): B2, B4, B5, B8, B9, B11 (ver `auditoria-salas.md` B.2);
  S1, S3-S7; M0-M2, M4-M6; F2, F4-F9; K2-K8; R1, R2, R4-R9; H1; N2; L2-L13.
- **Sin captura:** G10 (no está en el manifiesto de la galería ni en ninguna carpeta de evidencia).

**Aviso sobre `mundo-c`:** en esas capturas Hornos (F3), El Pozo (H2) y El Núcleo (N3) salen con la paleta verde y
turquesa de la Grieta y los Lagos, y con su vegetación, mientras que las capturas anteriores de esas mismas zonas
(`arte-salas-dia/a6-F1`, `nucleo/m47-N1`) sí salen marrón y rojo. O es una variante de prueba ("dirección C") o es una
regresión en la que la luz o el bioma de la zona no se aplican. **Comprobar antes de nada**: si es regresión, son los tres
fallos más graves de la lista.

## Prioridad alta

| # | Sala | Qué falla | Propuesta | Gravedad |
|---|---|---|---|---|
| 1 | F3 Hornos (`mundo-c`) | Dos tercios de pantalla son un vacío turquesa liso sin nada; ni forja ni brasas ni humo, y el color es de los Lagos, no el marrón cálido de Hornos | Comprobar que se aplican el bioma y la luz `hornos`; llenar la sima con pilares perdidos en el humo y escoria que brilla abajo (la línea de F1) | alta |
| 2 | H2 El Pozo (`mundo-c`) | Pozo vertical verde agua con la mitad de la pantalla en negro a los lados; no tiene nada del rojo que sube desde el fondo, ni roca rojiza ni vetas | Bioma `pozo` con `keyY` negativo; paredes del pozo con vetas de ámbar y brasas que suben por el hueco | alta |
| 3 | N3 El Núcleo (`mundo-c`) | Es una sala de la Grieta (árboles, raíces, lianas verdes): el final del descenso no se distingue del principio | Paleta y luz del Núcleo (rojo desde abajo, sin vegetación); si es una variante, descartarla | alta |
| 4 | M3 Aguas muertas (`mundo-c`) | Se lee como ruinas moradas de cajas: columnas y bloques rectangulares lisos, un rectángulo flotando en el cielo y ni rastro de agua negra ni de árboles ahogados | Cambiar las columnas cuadradas por troncos muertos ahogados y niebla; quitar el bloque flotante; agua negra azulada en el primer plano | alta |
| 5 | K1 La Cornisa (`mundo-c`) | Una losa de roca recta cruza todo el cielo como un techo en una zona al aire libre; casas del pueblo (la zona no debe llevarlas) y la de la derecha cortada y flotando sobre la loma | Quitar la losa (cielo abierto de acantilado), cambiar las casas por crestas con nieve y árboles doblados; apoyar todo en su suelo | alta |
| 6 | G2 Sala del musgo | El agua es un rectángulo negro de bordes rectos (regla 2, nada cuadrado) y el fondo son 6-8 manchas grandes solapadas sin un sitio adonde mirar (C7) | Orillas irregulares que se metan en la roca y un brillo de superficie; menos copas en Lejos y la abertura limpia a la derecha | alta |
| 7 | G6 Nodo corrupto | El pilar del nodo es una pila de discos de roca casi iguales con un rayo magenta pintado: pila de clones (regla 1) y primitiva a la vista (C11) | Nodo modelado (Blender nº 2 de `auditoria-salas.md` B.6): tronco-nudo de raíces con cristales | alta |
| 8 | G5 | El 60 % de la pantalla es roca casi negra (techo y suelo); la sala es una rendija pequeña en el centro, oscura sin motivo | Subir el valor de la roca de marco un escalón o abrir una grieta de luz en el techo; algo que cuente el lugar en la franja de arriba | alta |
| 9 | B10 Jefa | El árbol de la derecha es un rectángulo redondeado con una franja diagonal (se lee como un cartel, no como copa); la de la izquierda es otra mancha lisa, justo donde se pelea | Copa con silueta irregular y dos valores (C6); quitar la franja de luz que la corta en diagonal | alta |
| 10 | P1 Celda | Pared de ladrillo en cuadrícula regular que ocupa arriba y abajo, y una "escalera" de líneas blancas dentadas en el centro que se lee como un fallo de render | Sillares de anchos distintos y bordes gastados (`auditoria-arte-programado.md` fila 6); la columna central como cadena o grieta con volumen, no como contorno blanco | alta |

## Prioridad media

| # | Sala | Qué falla | Propuesta | Gravedad |
|---|---|---|---|---|
| 11 | R3 Ruinas | Cueva verde oscura genérica: no se ven columnas ni muros de piedra clara; los soportes de la plataforma y los bloques de la derecha son cajas rectas | Columnas `proc:column` rotas en el fondo y runas turquesa en piedras caídas (lo que pide `luz-zonas.md`); bloques con bordes mellados | media |
| 12 | G3 | Dos rayas verticales finas desde arriba (lianas o agua) que se leen como un error de dibujo; la mesa de madera sobre dos palos; media pantalla derecha es negro | Agrupar las lianas con hojas y curva (C9) o quitarlas; la pasarela con apoyo de roca o raíz | media |
| 13 | B12 | Plataformas-seta sobre pilares en zigzag (C11): se nota la primitiva retorcida, dos iguales | Pilar de roca modelado, 2-3 variantes; que ninguna pareja repita | media |
| 14 | B7 | Los mismos pilares en zigzag bajo las dos plataformas (C11) | Igual que B12 | media |
| 15 | G11 Jefe | Pilares en zigzag bajo las plataformas (C11), en la sala de un jefe | Igual que B12 | media |
| 16 | B6 | Arriba a la izquierda un tercio de techo negro vacío y abajo a la derecha un hueco de niebla sin suelo visible: la sala no cuenta dónde se aterriza | Un suelo o una copa lejana abajo que dé escala; aclarar el techo un escalón | media |
| 17 | S2 Sima (`mundo-c`) | Mitad inferior es niebla oscura con manchas fantasma, sin suelo ni setas que brillen desde abajo, que es la luz de la zona | Setas luminosas abajo (la fuente de luz de la Sima) y esporas que suben; que el fondo tenga suelo | media |
| 18 | G8 Grieta estrecha | Techo como losa negra plana que cubre media pantalla y franja inferior negra (C10); un racimo oscuro colgando suelto | Romper la línea recta del techo con raíces gruesas; bajar `near.stones` otra vez | media |
| 19 | G9 | La estela de glifos es un huevo liso tumbado con signos pegados; tercio de arriba y de abajo en negro | Estela modelada (Blender nº 3); mover su casilla para que la piedra de guardado no tape el signo central | media |
| 20 | B3 | Fondo de manchas planas que se pisan (C7) y santuario de la izquierda hecho de losas sueltas | Menos siluetas de fondo; santuario como una pieza de piedra con un solo contorno | media |
| 21 | G4 Galería de cristales | Bloque de roca con plantas flotando a media altura a la izquierda y tercio inferior negro | Apoyar el bloque en una columna o quitarlo; aclarar el primer plano | media |

## Prioridad baja

| # | Sala | Qué falla | Propuesta | Gravedad |
|---|---|---|---|---|
| 22 | P3 Salida | El carro y la rueda flotan sobre la cima de la loma junto a la torre; tercio inferior de roca muy oscura | Separar el carro de la torre y apoyarlo en la ladera | baja |
| 23 | G1 Entrada | Las rocas de Medio son elipses oscuras lisas que se repiten (tres iguales detrás del altar) | Variar tamaño y forma, quitar una para que el altar respire | baja |
| 24 | L1 Lagos | Estalactitas del techo con bordes en escalón recto (regla 2) entre los cristales | Puntas irregulares que se metan en la roca | baja |
| 25 | N1 El Núcleo | Muy oscura y vacía: dos tercios son masa marrón casi negra sin un foco | Una veta o un resplandor del núcleo como punto al que mirar | baja |

Bien compuestas (referencia): **B1**, **G7**, **P2**, **F1**.
