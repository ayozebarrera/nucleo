# El puzzle del mundo: llaves, cerrojos y promesas (propuesta, 2026-12-02)

> Estado: **propuesta para aprobar antes de rehacer salas.** No toca código ni scripts de salas.
>
> **2026-12-03:** D7 decidida (Ruinas de 9 salas) y orden de poderes fijado: AGUA L4 → EMBESTIDA L8 → CARGA R4 → LANZAR R9.
> Falta aquí el PISOTÓN (B8, construido): hace falta para B3 → B4, así que las esferas de B4–B6 son "+PISOTÓN", no "+LEER".
> El grafo al día es `design/mapa/grafo.json` (sincronizado con las salas construidas).
> Parte de: `design/concepto.md` (decisiones del 2026-12-02, sobre todo "plan v2" y "visión"), `design/mapa/vision.html`,
> `design/mapa/plan-v2.md`, `design/progresion-y-mapa.md`, `design/zonas/bosque-hundido.md`, `design/arte/nivel-de-estilo.md`,
> `tools/design/salas_grieta.py`, `tools/design/salas_bosque.py` y los informes `design/mapa/*-validacion.txt`.
> Detalle por zona: `design/zonas/la-grieta.md` (G1–G12), `design/zonas/bosque-hundido-m3.md` (B1–B12, rediseño M3) y
> `design/zonas/lagos-turquesa.md` (L1–L10 y G10, hito M4; propuesta con LD1–LD11).
> Ruinas y Núcleo están aquí a nivel de **intención** (qué cerrojos y llaves tienen), no de sala construida.

## Decisiones pendientes (con la opción recomendada)

Todas se pueden aprobar en bloque; cada una dice qué cambia si se elige la otra.

| # | Pregunta | Recomendado | Alternativa |
|---|---|---|---|
| D1 | ¿LEER es obligatorio antes del jefe de La Grieta? | **Sí.** La subida de G7 a G11 la cierra una **puerta de glifos** con los mismos signos que la inscripción de G9. Obliga al bucle G9 → amigo → G7, el primer "puzzle" de verdad del juego, y garantiza que en el bosque siempre se tiene LEER. | Opcional (como hoy): LEER solo abre secretos; el bosque no puede usar puertas de glifos en el camino principal. |
| D2 | ¿Qué hace curar el Corazón del bosque (B6) si no da poder? | **Estado del bosque CORAZÓN:** vuelve la luz y la savia; las **raíces dormidas** (grises, sin magenta, con vetas ámbar apagadas) se levantan en B4 (abren el suelo hacia B9 y la jefa) y en B9 (forman las repisas del pasillo de la jefa); el nido de B5 se apaga y florece (su enjambre deja de reaparecer, así la vuelta B6 → B4 es tranquila). Además da la veta *Savia*. Ver `bosque-hundido-m3.md`. | Solo abre un agujero bajo el corazón hacia B9 (más simple, sin cambio visible en el resto del bosque). |
| D3 | ¿Cómo se llega al corazón? | **Puzzle de tres raíces alimentadoras** en B6: tres nodos pequeños (uno en el suelo, uno arriba por lianas, uno tras una pared agrietada) que, al purificarse, retraen las raíces que envuelven el corazón; con las tres, el corazón queda expuesto. En cualquier orden. | Corazón directo (se purifica al llegar, como la Raíz madre de G6): repite G6 sin novedad. |
| D4 | ¿Las Setas se usan "mucho" en su zona si llegan con la jefa, al final? | **Sí, con una sala de salida nueva:** B11 pasa a ser la **Sima de las setas** (examen de rebotes obligatorio entre B10 y los Lagos) y el bucle opcional B2 → B7 → B8 se abre con Setas; luego la primera mitad de los Lagos se juega con Setas antes del Agua. El nodo alto de LANZAR que estaba en B11 pasa a un nicho dentro de B6. | Salida directa B10 → L1 (como en la visión): las Setas solo se usarían en el bosque de forma opcional. |
| D5 | ¿Atajos que se abren desde el otro lado? | **Sí, nuevo cerrojo "tapón de raíz":** un tapón de raíces corruptas cuya fuente está en la sala de al lado; desde donde ves el tapón no puedes abrirlo, desde el otro lado purificas la fuente y el tapón se retrae. Primer uso: el agujero del suelo de G7 a B12 (sustituye a la pared reforzada de B12, que ya no sirve porque la Embestida es de los Lagos). | Seguir con paredes reforzadas: el atajo G7 ↔ B12 no se abriría hasta los Lagos. |
| D6 | ¿Dónde está el cuarto recuerdo? | **Lo da el Último Centinela (R7)**, como dice la visión ("al purificarlo devuelve el último recuerdo"); R4 Archivo da contexto (murales) y una veta. | En R4 Archivo (como la tabla de la visión); el jefe solo da LANZAR. |
| D7 | Ruinas: dos poderes en 7 salas es poco para usar la Embestida antes de la Carga. | **Ruinas de 9 salas** (R1–R9): 3 salas de Embestida, Carga en R4, 3 salas de Carga, jefe. Total del juego: 51 salas. | Mantener 7 y aceptar que la Embestida se estrena sobre todo en vueltas atrás (Grieta, bosque). |
| D8 | Vetas que ya no encajan con el nuevo orden. | **Jefa del bosque → *Zancada*** (moverse más rápido; *Raíz tensa* necesita la Embestida, que ya no existe en el bosque). *Raíz tensa* pasa a la Serpiente de cristal (da la Embestida). *Enjambre* en G8 junto a la losa y *Latido breve* en G5 (como el script; `vetas.md` dice otra cosa). | Dejar `vetas.md` como está y mover las salas. |
| D9 | Premios de las vueltas tardías (Carga y Embestida en la Grieta y el bosque). | **3 vetas nuevas** de catálogo (encargar a systems-designer) para G1 (Carga), B3 (Embestida) y B5 (Carga); *Eco del puño* pasa a G12 (Embestida). | Quitar esos secretos y dejar solo fragmentos (menos vuelta atrás). |
| D10 | Fragmentos de núcleo: ¿dónde están los 7? | **G5, G4, B12, B7, G10, L10, B6** (tabla § 9). B8 ya no da fragmento (solo el recuerdo) y R6 da veta. | Los de `progresion-y-mapa.md` (había 8 candidatos y dos en salas sin llave clara). |

## 1. Cómo se lee el puzzle

El juego es un solo puzzle de llaves y cerrojos con tres tipos de llave:

1. **Poderes del gigante** (se recogen como reliquia): PURIFICAR, LIANAS, SETAS, AGUA, EMBESTIDA, CARGA, LANZAR. Siete en
   total, uno grande por zona (dos en Lagos y Ruinas).
2. **Saberes y objetos de historia**: la INSCRIPCIÓN de G9 (se lleva al amigo) → LEER; los cuatro RECUERDOS (sellan el
   descenso al núcleo).
3. **Estados del mundo** que cambian al purificar algo grande o romper algo: la losa de G8 rota, el tapón de G7
   retraído, el Corazón del bosque curado (CORAZÓN), los jefes vencidos. No se llevan encima: cambian salas concretas para
   siempre y se ven.

Reglas del puzzle (de `plan-v2.md` y del nivel de estilo):

- **Todo cerrojo se ve antes de poder abrirse** y se distingue a primera vista de lo que sí se abre ya (otro material y
  color: nunca el lila de la costra en algo que no se purifica aún).
- **Todo cerrojo tiene su llave antes en el camino**, o es una **promesa explícita de vuelta** (se ve, no se puede, y la
  llave llega en una zona posterior). No hay cerrojos sin llave ni llaves sin cerrojo.
- **Ninguna trampa**: con las llaves que se tengan en cualquier momento siempre se puede seguir o volver (§ 11).
- **Sin pistas cuando algo bloquea** (decisión del desarrollador): el jugador deduce por la forma del sitio. Lo que guía
  son la luz, la forma y la coincidencia de signos (los glifos de la puerta son los de la inscripción).
- **Cada poder se usa mucho en su zona antes del siguiente** (§ 10).

## 2. Llaves

| Llave | Tipo | Dónde se consigue | Zona | Abre |
|---|---|---|---|---|
| PURIFICAR | poder | G1, altar del despertar | Grieta | costra, nodos (Raíz madre, Corazón), fuente de un tapón, losa con golpe purificador |
| LIANAS | poder | G6, al curar la Raíz madre | Grieta | toda liana seca de todas las zonas se vuelve trepable |
| INSCRIPCIÓN | objeto | G9, junto al primer recuerdo | Grieta | nada por sí misma; se lleva al amigo |
| LEER | saber | El amigo, en su campamento (G1), al llevarle la inscripción | Grieta | puertas de glifos |
| MEMORIA_1 | recuerdo | G9 Santuario de la grieta | Grieta | sello final (1/4) |
| CORAZÓN | estado de zona | B6, al curar el Corazón del bosque | Bosque | raíces dormidas del bosque (B4, B5) |
| MEMORIA_2 | recuerdo | B8 Santuario del bosque (tras puerta de glifos) | Bosque | sello final (2/4) |
| PISOTON | poder | B8 Santuario del bosque (altar, junto a MEMORIA_2) | Bosque | suelo de raíz seca (B3 → B4, galería baja de G4); rebota sobre espinas sin daño (`design/sistemas/pisoton.md`) |
| SETAS | poder | B10, la Guardiana del bosque (cierva) | Bosque | toda seta gris de todas las zonas rebota |
| AGUA | poder | L4 Manantial (mitad de los Lagos) | Lagos | agua honda (entrar, bucear, corrientes, setas sumergidas); la estera del agua turbia se purifica con ella, desde arriba o desde abajo |
| MEMORIA_3 | recuerdo | L6 Santuario del lago | Lagos | sello final (3/4) |
| EMBESTIDA | poder | L8, la Serpiente de cristal | Lagos | paredes y raíces reforzadas, compuertas de las Ruinas |
| CARGA | poder | R4 Templo (mitad de las Ruinas; R3 si D7 = 7 salas) | Ruinas | raíces profundas (rojo oscuro) |
| LANZAR | poder | El Último Centinela (jefe de las Ruinas) | Ruinas | nodos altos fuera de alcance |
| MEMORIA_4 | recuerdo | El Último Centinela (D6) | Ruinas | sello final (4/4) |
| TREPAR | poder | K6 Torre del viento (La Cornisa) | Cornisa | salto entre paredes: la torre R7 y la trampilla del Centinela (R9) en las Ruinas |

> **Construido (2026-12-04), manda sobre esta tabla** (`tools/design/salas_*.py`): EMBESTIDA se llama **FUERZA** en el
> juego y la da la Serpiente (L8); **CARGA** la da El Capataz (F6, Los Hornos); **LANZAR** la da El Ahogado (M3, Aguas
> muertas); MEMORIA_4 sigue en el Último Centinela (R9). Ver § 14.

Jefes: Guardián de la grieta (G11), Guardiana del bosque (B10), Serpiente de cristal (L8), Último Centinela (R9, o R7 con
D7 = 7 salas), Sombra del núcleo (N2). Cada uno cierra su sala hasta vencerlo y abre la salida de su zona.

## 3. Cerrojos (catálogo)

| Cerrojo | Cómo se ve antes | Llave | Grieta | Bosque | Lagos | Ruinas / Núcleo |
|---|---|---|---|---|---|---|
| **Costra** (`c`) | raíces magenta finas que laten | PURIFICAR | G1, G3, G4 | B4 (→B5), B5 | L2 (la presa de la cascada) | sí (repaso) |
| **Nodo del manantial** (`N`) | maraña magenta en la boca de la fuente | PURIFICAR | — | — | L4 (da AGUA) | — |
| **Nodo grande** (`N`) | maraña magenta con un corazón | PURIFICAR | G6 Raíz madre | B6 Corazón (+3 alimentadoras) | — | — |
| **Pared agrietada** (`k`) | grietas en la roca, piedras sueltas | golpe | G4, G11 (salida) | B2, B5, B6 | — | — |
| **Losa** (`M`) | losa de suelo agrietada; desde abajo, techo liso | golpe purificador **desde arriba** | G8 → G2 | — | — | — |
| **Tapón de raíz** (nuevo, D5) | nudo de raíces que tiemblan y no ceden; la fuente no se ve | PURIFICAR **en la fuente, al otro lado** | G7 (fuente en B12) | — | — (L9 ↔ B9 se resolvió con la estera turbia, `lagos-turquesa.md` L9) | — |
| **Liana seca** (`v`) | lianas grises y quebradizas | LIANAS | G3, G6, G7, G2, G11, G12 | todas | L2, L10 | — |
| **Puerta de glifos** (`L`) | piedra lisa con glifos apagados | LEER | G7 → G11 | B1 → B12, B3 → B8 | L3 → L10 | R2 → R3 |
| **Raíz dormida** (nuevo, D2) | raíz gruesa gris-parda, caída, sin magenta, vetas ámbar apagadas | CORAZÓN | — | B4 (suelo), B9 (repisas) | — | — |
| **Seta gris** (`m`) | seta mustia, caída, venitas magenta | SETAS | G4 | B1, B2, B6, B7, B10, B11 | L1–L4 (11 rebotes obligatorios antes del Agua); sumergidas (+AGUA): L7, L8, L10 | — |
| **Agua turbia** (`w`) | agua quieta, opaca, tapada por una estera de raíces magenta (se pisa) | AGUA (purificar la estera, desde arriba o desde abajo) | G2 → G10 | B9 ↔ L9 | L4 (la cuenca: primer uso) | — |
| **Agua honda** (`~`, nuevo, M4) | agua clara turquesa: se ve el fondo y lo que hay en él | AGUA (sin ella, el agua devuelve a la orilla sin daño) | G10 | — | L1 (cala), L3, L5–L10 | — |
| **Pared / raíz reforzada** (`F`) | sillares labrados de suelo a techo (en los Lagos, cristal grueso) | EMBESTIDA | G12 | B3 | L8 → R1; L8 → L5 (cristal, atajo) | R1, R2, R3, R6 |
| **Raíces profundas** (`D`) | raíces gruesas rojo oscuro, viejas, que resisten | CARGA | G1 (techo) | B5 (techo) | — | R4–R8 |
| **Nodo alto** (`n`) | nodo fuera de alcance, en un techo o un hueco | LANZAR | — | B6 (techo) | — | R7 Torre (se ve desde R2), R8 pozo del núcleo, N1 |
| **Jefe** | sala que se cierra | vencerlo | G11 | B10 | L8 | R9 / N2 |
| **Sello de los recuerdos** | puerta con cuatro huecos; se encienden los que tienes | MEMORIA 1–4 | — | — | — | Ruinas → N1 |

Notas:

- **Liana seca:** antes de LIANAS se ve en G3 (sube a G5), así que es una promesa dentro de la propia Grieta.
- **Raíz dormida vs. seta gris:** las dos están "apagadas", pero una es una raíz leñosa caída y la otra una seta con
  sombrero; ninguna es magenta. La raíz dormida tiene las mismas vetas ámbar que el Corazón: cuando éste se enciende,
  ellas se encienden. Esa coincidencia es la pista (sin texto).
- **Tapón de raíz vs. raíces profundas:** el tapón es magenta como la costra pero **no tiembla ni se mueve al
  golpearlo**: se ve que tira de algo que está al otro lado (las raíces entran en la roca hacia la sala vecina). Las
  raíces profundas son rojo oscuro. Validar con art-director.

## 4. Camino crítico

Orden mínimo para terminar el juego (≈ 4–6 h). Entre corchetes, la llave que se gana.

1. **Prólogo** P1 → P2 → P3 (sin vuelta) → **G1** campamento del amigo, altar [PURIFICAR], costra de la salida.
2. G2 (larva) → G3 (polilla, costra) → G4 (repaso, descanso) → **G6** Raíz madre [LIANAS] → lianas arriba → **G7**
   (cruce): arriba, una puerta de glifos cerrada; izquierda G8; derecha G9.
3. **G9** Santuario [MEMORIA_1, INSCRIPCIÓN] (descanso). Los glifos del mural son los de la puerta de G7.
4. **G8** (brote espinoso) → la losa del suelo cede con un golpe purificador → **G2** → **G1**: el amigo descifra la
   inscripción [LEER]. Vuelta corta: G2 → lianas → G8 → G7.
5. **G7** puerta de glifos → **G11** Guardián [ESQUIVE] → pared agrietada → **G12** Descenso [veta Corteza al fondo] → caída a **B1**.
6. B1 → B2 (escarabajo) → B3 → B4 Árbol hueco (raíz acechante, descanso; el suelo, raíces dormidas) → costra → B5 Nido
   (enjambre) → **B6** Corazón: tres alimentadoras y el corazón [CORAZÓN, veta Savia].
7. Vuelta B6 → B5 (el nido, ya en calma) → **B4**: el suelo se ha abierto → **B9** Raíces profundas (examen de los
   tres enemigos) → **B10** Guardiana del bosque [SETAS, veta Zancada].
8. **B11** Sima de las setas (examen de rebotes) → **L1** Orilla → L2 → L3 (lago) → setas → **L4** Manantial [AGUA].
9. L3 → agua → L5 Fondo → **L6** Santuario del lago [MEMORIA_3] → L7 Islotes → **L8** Serpiente de cristal
   [EMBESTIDA, veta Raíz tensa] → compuerta reforzada → **R1**.
10. R1–R3 (Embestida) → **R4** Templo [CARGA] → R5–R8 (Carga) → **R9** Último Centinela [LANZAR, MEMORIA_4].
11. Para terminar hacen falta **MEMORIA_2** (B8, puerta de glifos de B3) y los otros tres: el **sello** del pozo del
    núcleo se abre con los cuatro y un nodo alto (LANZAR) → **N1** Antecámara (puzzle de lanzar) → **N2** Sombra del
    núcleo → **N3** final con elección.

MEMORIA_2 está fuera del camino más corto pero dentro de una sala que se ve al pasar (la puerta de glifos de B3). Si el
jugador llega al sello sin ella, el hueco apagado le dice cuál falta (el sello muestra los cuatro símbolos de zona).

## 5. Esferas: qué se alcanza con cada juego de llaves

| Esfera | Llaves | Se alcanza | Lo que se ve y aún no se abre |
|---|---|---|---|
| 0 | — | P1–P3, G1 | costra de la salida de G1, raíces profundas del techo de G1 |
| 1 | PURIFICAR | G2, G3, G4, G6 | lianas secas de G3 (G5), agua turbia de G2, seta gris de G4, techo liso de G2 (losa) |
| 2 | + LIANAS | G5, G7, G8, G9; G2 ↔ G8 tras la losa | puerta de glifos de G7, tapón del suelo de G7 |
| 3 | + INSCRIPCIÓN → LEER | G11, G12, B1–B6, B8, B12; G7 ↔ B12 (tapón abierto desde B12) | raíces dormidas del suelo de B4, setas grises de todo el bosque, B7 en las copas |
| 4 | + CORAZÓN | B9, B10 | poza turbia de B9, raíz reforzada de B3, raíces profundas de B5 |
| 5 | + SETAS | B11, B7, G4 (fragmento), L1–L4 | agua de todos los lagos, nodo alto de B6 |
| 6 | + AGUA | L5–L10, G10, B9 ↔ L9 | compuerta reforzada de L8, pared reforzada de G12 |
| 7 | + EMBESTIDA | R1–R3, G12 (nicho), B3 (nicho), atajo L8 ↔ L5 | raíces profundas de las Ruinas, de G1 y de B5 |
| 8 | + CARGA | R4–R8, G1 (escondite), B5 (nicho) | nodo alto de B6, de la Torre y del pozo del núcleo |
| 9 | + LANZAR + 4 recuerdos | R9 → N1–N3, B6 (nicho), Torre | — |

## 6. Promesas por zona (se ve, no se puede, y cuándo se abre)

| Zona | Promesa | Dónde se ve | Llave | Cuándo se abre | Qué hay detrás |
|---|---|---|---|---|---|
| Grieta | Raíces profundas del techo | G1, sobre el campamento | CARGA | Ruinas | el escondite del techo: veta nueva (D9) y un mural del sitio donde encontraron al gigante |
| Grieta | Lianas secas hacia arriba | G3 | LIANAS | misma zona (G6) | G5: fragmento 1 + *Latido breve* |
| Grieta | Agua turbia del suelo | G2 | AGUA | Lagos | G10 Lago oscuro: fragmento 5 y atajo a L3 |
| Grieta | Seta gris sobre un bloque | G4 | SETAS | final del bosque | repisa alta: fragmento 2 |
| Grieta | Techo liso con grietas | G2 (desde abajo) | losa de G8 | misma zona | atajo G2 ↔ G8 (hacia el amigo) |
| Grieta | Puerta de glifos | G7, arriba | LEER | misma zona (D1) | el camino al Guardián |
| Grieta | Tapón de raíz en el suelo | G7 | fuente en B12 | bosque (primera visita) | atajo G7 ↔ B12 ↔ B1 |
| Grieta | Pared reforzada | G12 | EMBESTIDA | final de los Lagos | nicho: *Eco del puño*, y la vista del bosque desde arriba |
| Bosque | Setas grises | B1, B2, B6, B7, B10 | SETAS | jefa del bosque | atajos, B7 copas, fragmento 4, salida a los Lagos |
| Bosque | Raíces dormidas | B4 suelo | CORAZÓN | misma zona (B6) | bajada a B9 y la jefa |
| Bosque | Puerta de glifos | B1, B3 | LEER | ya se tiene (D1) | B12 (fragmento 3, atajo), B8 (recuerdo 2) |
| Bosque | Raíz reforzada | B3 | EMBESTIDA | Lagos | nicho: veta nueva (D9) |
| Bosque | Raíces profundas del techo | B5 | CARGA | Ruinas | nicho: veta nueva (D9) |
| Bosque | Poza turbia | B9 | AGUA | Lagos | Corriente L9: atajo bosque ↔ lagos |
| Bosque | Nodo alto | B6 techo | SETAS + LANZAR | final | nicho del nodo: fragmento 7 |
| Lagos | Compuerta reforzada | L8 (fondo de la arena) | EMBESTIDA | al vencer a la Serpiente | las Ruinas |
| Lagos | Puerta de glifos bajo el agua | L3 | LEER + AGUA | tras el Manantial | L10 Cueva de ecos: fragmento 6 |
| Lagos | Agua honda con puertas sumergidas a la vista | L1, L3 | AGUA | L4 Manantial | L5–L10, boca de G10 |
| Lagos | Pared de cristal con la silueta de la serpiente | L5 | EMBESTIDA | al vencer a la Serpiente | atajo L5 ↔ L8 |
| Ruinas | Raíces profundas en calles y templo | R1–R3 | CARGA | mitad de zona | R5–R8 |
| Ruinas | Nodo de la Torre | R2 | LANZAR | tras el Centinela | Torre: veta |
| Ruinas | Sello de cuatro huecos | pozo del núcleo | 4 recuerdos + LANZAR | final | N1 |

## 7. Atajos que se abren desde el lado lejano

Un atajo bueno se ve primero cerrado desde el lado cercano y se abre al llegar por el camino largo.

| Atajo | Se ve cerrado en | Se abre desde | Cómo | Para qué sirve |
|---|---|---|---|---|
| Losa G8 → G2 | G2 (techo liso, a la derecha arriba) | G8 | golpe purificador sobre la losa; luego, lianas de G2 suben | campamento del amigo a 3 salas de G7 (bucle de LEER) |
| Tapón G7 ↔ B12 | G7 (suelo) | B12, la fuente al final del pasillo alto | PURIFICAR la fuente | del bosque al campamento (contar recuerdos al amigo) sin pasar por la arena del jefe |
| Raíces dormidas B4 ↔ B9 | B4 (suelo) | B6 (estado CORAZÓN) | curar el corazón | descanso de B4 a una sala de la jefa |
| Nido en calma (B5) | B5 (el nido late) | B6 (estado CORAZÓN) | curar el corazón | vuelta de B6 a B4 sin volver a pelear con el enjambre |
| Corriente L9 ↔ B9 | B9 (poza) | L9 o B9 | AGUA: la estera de B9 se purifica desde abajo (ascensor de corriente) o desde arriba | lagos ↔ bosque |
| Lago oscuro G10 ↔ L3 | G2 (agua) | L3 o G2 | AGUA (estera de G2, desde abajo o desde arriba) | lagos ↔ Grieta y campamento |
| Túnel del Manantial L4 → L3 | L3 (boca sumergida) | L4 | AGUA (corriente suave hacia L3) | vuelta corta del poder al lago |
| Cristal L8 ↔ L5 | L5 (pared de cristal) | L8 | EMBESTIDA bajo el agua | Ruinas a tres salas del lago grande |

Decidido en `design/zonas/lagos-turquesa.md` (L9, LD3): sin tapón; la estera turbia hace de cerrojo por los dos lados.

## 8. Bucles opcionales

- **Grieta, LIANAS:** G3 → G5 (fragmento 1 + *Latido breve*). Se ve desde la primera visita a G3.
- **Grieta, la losa:** G8 → G2 (*Enjambre* junto a la losa). Parte del bucle del amigo.
- **Bosque, LEER:** B1 → B12 (mural, fragmento 3, fuente del tapón de G7).
- **Bosque, SETAS (tras la jefa):** B2 → B7 Copas (fragmento 4) → B8 → B3 → B2. Un anillo de cuatro salas.
- **Vueltas con AGUA:** G2 → G10 (fragmento 5); B9 ↔ L9.
- **Vueltas con EMBESTIDA:** G12 (nicho, *Eco del puño*), B3 (nicho, veta nueva).
- **Vueltas con CARGA:** G1 (escondite del techo), B5 (nicho).
- **Vueltas con LANZAR:** B6 (nicho del nodo alto, fragmento 7), Torre de las Ruinas.

## 9. Fragmentos y vetas

### Fragmentos de núcleo (7; abren grietas cada 2, `vetas.md`)

| # | Sala | Llaves | Intención |
|---|---|---|---|
| 1 | G5 Repisa alta | LIANAS | el primer "vuelve cuando puedas", dentro de la misma zona |
| 2 | G4 Galería de cristales | SETAS | primera vuelta atrás entre zonas: la seta gris del principio |
| 3 | B12 Puerta antigua | LEER + LIANAS | premio por leer la primera puerta del pueblo del gigante |
| 4 | B7 Copas | SETAS | premio del anillo de las copas, recién conseguidas las Setas |
| 5 | G10 Lago oscuro | AGUA | vuelta a casa con el Agua |
| 6 | L10 Cueva de ecos | LEER + AGUA | secreto de los Lagos |
| 7 | B6 nicho del nodo alto | SETAS + LANZAR | el más escondido: sobra a propósito (con 6 y el último recuerdo ya hay 7 grietas) |

Al salir del bosque con todo lo opcional: fragmentos 1, 2, 3, 4 → **5 grietas**.

### Vetas (15 del catálogo + 3 nuevas, D8 y D9)

| Zona | Veta | Sala | Llave |
|---|---|---|---|
| Grieta | *Latido breve* | G5 | LIANAS |
| Grieta | *Enjambre* | G8, junto a la losa | — |
| Grieta | *Corteza* | G12, altar al fondo del mirador (era G11; roadmap 0ab) | — |
| Bosque | *Manos de musgo* | B3, arriba de la trepada a la puerta de glifos | LIANAS |
| Bosque | *Quietud* | B4, junto al descanso | — |
| Bosque | *Peso de piedra* | B5, en lo alto del nido tras limpiar el enjambre | — |
| Bosque | *Savia* | B6, al curar el corazón | — |
| Bosque | *Zancada* | B10, jefa (D8) | — |
| Lagos | *Onda ancha* | L3 | — |
| Lagos | *Piel de roca* | L7 | AGUA |
| Lagos | *Raíz tensa* | L8, Serpiente (D8) | — |
| Ruinas | *Eco hondo* | R2 | — |
| Ruinas | *Brasa* | R4 o R5 | CARGA |
| Ruinas | *Corazón de vidrio* | Forja | — |
| Ruinas | veta de la Torre (por decidir) | Torre | LANZAR |
| Vuelta | *Eco del puño* | G12, nicho | EMBESTIDA |
| Vuelta | *Aliento de la grieta* (`aliento`, D9) | G1, escondite del techo | CARGA |
| Vuelta | *Alud* (`alud`, D9) | B3, nicho | EMBESTIDA |
| Vuelta | *Nudo de raíz* (`nudo_de_raiz`, D9) | B5, nicho | CARGA |

Si se aprueba D8, hay que actualizar la columna "Dónde" de `design/sistemas/vetas.md` y `where` en `vetas.json`.

## 10. Cada poder, usado mucho en su zona antes del siguiente

| Poder | Usos obligatorios en su zona | Usos opcionales en su zona | Riesgo |
|---|---|---|---|
| PURIFICAR | G1, G3, G4, G6, G8 (losa), G11 (cierre) | — | ninguno |
| LIANAS | G6, G7 (dos subidas), G2 → G8, G11, G12 | G3 → G5 | ninguno |
| LEER | G7 (puerta del guardián) | — | Es un saber, no un poder grande: se usa sobre todo en el bosque (B1, B3) y luego Lagos y Ruinas. Aceptable. |
| CORAZÓN (estado) | B4, B9, B5 (vuelta en calma) | — | ninguno |
| SETAS | B10 (salida), B11 (tres rebotes) | B1, B2 → B7 → B8, B6, G4 | Corto en obligatorio dentro del bosque; se compensa con L1–L4, que se juegan con Setas antes del Agua. |
| AGUA | L5–L8 | L9, L10, G10, B9 | ninguno |
| EMBESTIDA | R1–R3 (con D7) | G12, B3 | Si D7 se rechaza (7 salas), solo R1–R2. |
| CARGA | R4–R8 (con D7) | G1, B5 | — |
| LANZAR | pozo del núcleo, N1 | B6, Torre | Llega tarde: se usa sobre todo en N1 y en vueltas. Aceptable para el último poder. |

## 11. Comprobaciones

### 11.1 Sin trampas

Pasos de un solo sentido y por qué no atrapan:

| Paso | Por qué no atrapa |
|---|---|
| P3 → G1 | El prólogo no tiene vuelta a propósito; G1 tiene todo lo necesario (altar, amigo, descanso). |
| G8 → G2 (losa) | Las lianas de G2 suben a G8 (LIANAS ya se tiene para llegar a G8). Validado hoy. |
| G12 → B1 (caída) | Las lianas del pozo de B1 suben a G12 (LIANAS). |
| B6, entrada por caída desde 10 m | Las lianas de la izquierda suben a la repisa (LIANAS). Se puede salir sin curar el corazón. |
| B4 → B9 (tras CORAZÓN) | Las lianas del agujero suben a B4. |
| B10 cerrada durante el combate | Se abre al vencer; al morir se vuelve al descanso de B4 (una sala). |
| B11 → L1 | L1 tiene setas (o lianas) que suben de vuelta a B11; desde B11 se vuelve a B10 por la misma cadena. |
| Cualquier caída en B7 y B11 | Al suelo, sin espinas; lianas de vuelta al principio. |
| Arenas de los jefes de Lagos y Ruinas | Se abren al vencer; descanso a ≤ 1 sala (L8: descanso en la repisa de L7). |
| L1 → L5, caer al agua sin AGUA | El agua devuelve al último suelo firme, sin daño (LD1 de los Lagos). |
| Corrientes fuertes (L4, L6 → L7, L9) | Siempre con una columna tranquila al lado (LD4): se vuelve por ella. |
| L7 → repisa del jefe (seta sumergida) | La seta es reutilizable; de la repisa se cae al agua. |

Cerrojos que se pueden encontrar **sin** su llave en el camino principal, y la salida que queda:

- **G7 sin LEER:** quedan G8 (losa → G2 → G1, el amigo) y G6 → G4 → G3 → G2 → G1 (camino largo). Siempre se puede
  llegar al amigo.
- **G7 sin INSCRIPCIÓN, hablando con el amigo:** el amigo no enseña nada; G9 está a una sala de G7.
- **B4 sin CORAZÓN:** costra → B5 → B6 sigue abierto; es la única salida nueva, y se ve.
- **B10 sin SETAS:** imposible (la reliquia aparece en la arena al vencer).
- **Sello del núcleo sin los cuatro recuerdos:** todo el mundo sigue abierto para buscarlos; todos están tras llaves
  que ya se tienen al llegar.

Estado: **comprobado a mano.** Al rehacer las salas hay que añadir a `design/mapa/grafo.json` los estados CORAZÓN,
LOSA_G8 y TAPON_G7 y volver a pasar `tools/design/grafo.py` (el validador ya sabe mirar "trampas").

### 11.2 Todo cerrojo con su llave antes o como promesa

Recorriendo § 3: cada cerrojo del camino crítico tiene su llave en una esfera anterior (§ 5); todos los demás figuran
en § 6 como promesa con la zona en que se abren. Cerrojos que hoy están en las salas y **dejan de cumplirlo** (hay que
quitarlos o cambiarlos en el rediseño):

- B12: pared reforzada `F` (pedía la Embestida para el atajo a G7) → tapón de raíz (D5).
- B2: liana del suelo al techo (21–22) que deja subir a B7 sin Setas → se quita.
- B4: costra `c` del suelo hacia B9 ("hasta el rediseño M3") → raíces dormidas (CORAZÓN).
- B9: costra `c` antes de la jefa (sin propósito) → se quita.
- B6: setas de la izquierda y nodo alto que hacían de "B11" → nicho dentro de B6.
- B10: la fase 3 de la jefa (salto a la repisa a 5 m, "subir rebotando") pide Setas antes de tenerlas → repisas a 4 m,
  alcanzables desde los tocones de 2 m sin setas.

### 11.3 Cada poder usado mucho en su zona

Ver § 10. Los dos puntos débiles (Setas y Embestida) tienen remedio propuesto (D4, D7).

## 12. Grafo

Líneas: `---` en los dos sentidos; `-->` un solo sentido; `-.-` atajo que se abre desde el lado lejano. Las etiquetas
son la llave que pide el paso. Las cápsulas son premios opcionales de vuelta.

```mermaid
flowchart TB
  subgraph P["Prólogo: El Pueblo"]
    P1["P1 Celda del laboratorio"]
    P2["P2 Calles de noche"]
    P3["P3 Borde de la grieta"]
  end
  subgraph G["La Grieta"]
    G1["G1 Entrada · campamento del amigo · PURIFICAR · LEER"]
    G2["G2 Sala del musgo"]
    G3["G3 Pozo vertical"]
    G4["G4 Galería de cristales · descanso"]
    G5["G5 Repisa alta · fragmento 1"]
    G6["G6 Raíz madre · LIANAS"]
    G7["G7 Cámara del eco · cruce"]
    G8["G8 Grieta estrecha"]
    G9["G9 Santuario · MEMORIA 1 · INSCRIPCIÓN"]
    G10["G10 Lago oscuro · fragmento 5"]
    G11["G11 Guardián de la grieta"]
    G12["G12 Descenso"]
  end
  subgraph B["Bosque Hundido"]
    B1["B1 Fondo del descenso"]
    B2["B2 Claro de setas muertas"]
    B3["B3 Bóveda de raíces"]
    B4["B4 Árbol hueco · descanso"]
    B5["B5 Nido corrompido"]
    B6["B6 Corazón del bosque · CORAZÓN"]
    B7["B7 Copas · fragmento 4"]
    B8["B8 Santuario del bosque · MEMORIA 2 · descanso"]
    B9["B9 Raíces profundas"]
    B10["B10 Guardiana del bosque · SETAS"]
    B11["B11 Sima de las setas"]
    B12["B12 Puerta antigua · fragmento 3"]
  end
  subgraph L["Lagos Turquesa"]
    L1["L1 Orilla"]
    L2["L2 Cascada muerta"]
    L3["L3 Lago turquesa"]
    L4["L4 Manantial · AGUA"]
    L5["L5 Fondo del lago"]
    L6["L6 Santuario del lago · MEMORIA 3"]
    L7["L7 Islotes"]
    L8["L8 Serpiente de cristal · EMBESTIDA"]
    L9["L9 Corriente"]
    L10["L10 Cueva de ecos · fragmento 6"]
  end
  subgraph R["Ruinas"]
    R1["R1 Puertas del pueblo"]
    R2["R2 Calle de estatuas"]
    R3["R3 Escalinata"]
    R4["R4 Templo · CARGA"]
    R5["R5 Archivo"]
    R6["R6 Forja"]
    R7["R7 Torre"]
    R8["R8 Pozo del núcleo · sello"]
    R9["R9 Último Centinela · LANZAR · MEMORIA 4"]
  end
  subgraph N["El Núcleo"]
    N1["N1 Antecámara"]
    N2["N2 Sombra del núcleo"]
    N3["N3 El núcleo · final"]
  end

  P1 --> P2
  P2 --> P3
  P3 --> G1
  G1 ---|PURIFICAR| G2
  G2 --- G3
  G3 ---|PURIFICAR| G4
  G3 ---|LIANAS| G5
  G4 ---|PURIFICAR + golpe| G6
  G6 ---|LIANAS| G7
  G7 --- G9
  G7 --- G8
  G8 -.-|losa: se rompe desde G8| G2
  G7 ---|LEER| G11
  G11 ---|jefe + golpe| G12
  G12 ---|caída · LIANAS| B1
  G2 ---|AGUA| G10
  G10 ---|AGUA| L3
  G7 -.-|tapón: fuente en B12| B12

  B1 ---|LEER| B12
  B1 --- B2
  B2 ---|golpe| B3
  B3 ---|LIANAS| B4
  B3 ---|LIANAS + LEER| B8
  B4 ---|PURIFICAR| B5
  B5 ---|golpe| B6
  B4 ---|CORAZÓN| B9
  B9 --- B10
  B10 ---|jefa · SETAS| B11
  B11 ---|SETAS| L1
  B2 ---|SETAS| B7
  B7 ---|SETAS| B8
  B9 ---|AGUA| L9

  L1 ---|SETAS| L2
  L2 ---|SETAS + LIANAS + PURIFICAR presa| L3
  L3 ---|SETAS| L4
  L4 ---|AGUA · túnel| L3
  L3 ---|AGUA| L5
  L5 -.-|EMBESTIDA · cristal, se rompe desde L8| L8
  L5 --- L6
  L5 ---|AGUA| L9
  L6 ---|AGUA| L7
  L7 ---|AGUA + SETAS| L8
  L3 ---|LEER + AGUA| L10
  L8 ---|jefe · EMBESTIDA| R1

  R1 ---|EMBESTIDA| R2
  R2 ---|EMBESTIDA| R3
  R3 ---|LEER| R4
  R4 ---|CARGA| R5
  R4 ---|CARGA| R6
  R6 ---|CARGA + EMBESTIDA| R8
  R2 ---|LANZAR| R7
  R8 --- R9
  R9 ---|LANZAR + 4 RECUERDOS| N1
  N1 ---|LANZAR| N2
  N2 --> N3

  G1 ---|CARGA| G1s(["escondite del techo · veta"])
  G4 ---|SETAS| G4s(["repisa · fragmento 2"])
  G12 ---|EMBESTIDA| G12s(["nicho · Eco del puño"])
  B3 ---|EMBESTIDA| B3s(["nicho · veta"])
  B5 ---|CARGA| B5s(["nicho · veta"])
  B6 ---|SETAS + LANZAR| B6s(["nodo alto · fragmento 7"])
```

Nombres de las Ruinas con D7 (9 salas): R3 Escalinata y R7 Torre son las nuevas; el Archivo (R5) da contexto y una veta.
Con 7 salas se juntan Escalinata con Calle y Torre con Forja.

## 13. Qué cambia para quien rehaga las salas

- `design/mapa/grafo.json`: nuevas aristas de este documento (sobre todo G7 → G11 con LEER, G7 ↔ B12 con tapón,
  B4 → B9 con CORAZÓN, B10 → B11 → L1 con SETAS, B2 → B7 con SETAS sin alternativa por lianas) y los estados CORAZÓN,
  LOSA_G8, TAPON_G7. `design/progresion-y-mapa.md` queda superado en "Llaves", "Orden" y "Mapa" por este documento.
- Cerrojos nuevos que necesitan entidad y letra en el DSL: **tapón de raíz + fuente**, **raíz dormida** (estado
  CORAZÓN), **nodo alimentador** vinculado al corazón de B6. La puerta de glifos `L` ya está especificada en
  `design/zonas/bosque-hundido.md`.
- La Grieta: `design/zonas/la-grieta.md`. El bosque: `design/zonas/bosque-hundido-m3.md`.

## 13. Mundo C, construido en bloques (2026-12-03)

El plano C (`design/mapa/mundo-c.html`) pasa a ser el oficial: `grafo.json` es ya el de `grafo-mundo-c.json`. Todas las
zonas están levantadas en bloques (`tools/design/salas_<zona>.py`, salas básicas pero con sus puertas, bloqueos y
llaves). `tools/design/mundo_recorrido.py` recorre el mundo entero desde G1 sobre las cuadrículas reales con el modelo
del validador: alcanza las 83 salas y el final, en este orden de poderes: LIANAS, PISOTON, CORAZON, SETAS, AGUA,
LANZAR (El Ahogado, M3), CARGA (El Capataz, F6), FUERZA (la Serpiente, L8), TREPAR (Torre del viento, K6), MEMORIA_4
(Último Centinela, R9), el sello del Pozo ('Q', K5: LEER y los cuatro recuerdos), El Pozo y El Núcleo. Los jefes nuevos
usan de momento el gólem guardián. Diferencias con `grafo.json` (que sigue siendo el plano de intención): las Ruinas
siguen el esquema de puertas de `salas_ruinas.py` (FUERZA en las puertas del pueblo y del taller, LEER en el templo,
CARGA hacia la plaza, TREPAR en la torre y la trampilla del Centinela), y N1 -> N2 no pide LANZAR.

## 14. Estado al día (2026-12-04)

- **Jefes propios en todas las salas de jefe** (ya no usan el gólem guardián salvo G11): Serpiente de cristal (L8),
  El Capataz (F6), Último Centinela (R9), El Ahogado (M3), Sombra del núcleo (N2); en el bosque, la Guardiana
  (`ForestGuardian`, B10). Detalle en `docs/enemigos.md`. Índice por zona: `design/estado-del-mundo.md`.
- **Poderes del juego** (`Completion.Abilities`, 11): PURIFICAR, LIANAS, LEER, ESQUIVE (G11, roadmap 0ab), FUERZA, SETAS, CARGA, PISOTON, TREPAR,
  LANZAR, AGUA. CORAZON es estado de zona e INSCRIPCION un objeto: no cuentan como poder.
- **% de completado** (`production/qa/revision.md`): cada cosa pesa lo mismo; hoy **130 cosas** = 83 salas (sin el
  Pueblo) + 7 jefes + 10 poderes + 11 esquirlas de memoria + 19 vetas (16 en altares y 3 en el taller del amigo).
  Cada una vale ~0,8 %. PISOTON y TREPAR faltaban en la lista; un test exige ahora que estén todos los del catálogo.
  Todo es alcanzable según el validador; una partida al 100 % no se ha jugado (sin comprobar).
- **Esquirlas de memoria:** 11 en las salas (`Inventory.ShardTotal`), no 7 como en § 9.
