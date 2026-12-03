# La Grieta (G1–G12): propósito sala a sala (propuesta, 2026-12-02)

> Estado: **propuesta** para el hito M2 ("La Grieta terminada"). No toca `tools/design/salas_grieta.py`; dice qué
> cambiar. Grafo del juego entero y catálogo de cerrojos: `design/mapa/puzzle-del-mundo.md`. Enemigos:
> `design/mapa/plan-v2.md`. Salas de hoy: `tools/design/salas_grieta.py` → `Assets/Nucleo/Data/Zones/grieta.json`,
> validación en `design/mapa/grieta-validacion.txt` (sin problemas de lint hoy).

## Decisiones pendientes (con la opción recomendada)

| # | Pregunta | Recomendado | Alternativa |
|---|---|---|---|
| GD1 | ¿Puerta de glifos entre G7 y G11 (LEER obligatorio)? | **Sí** (D1 del puzzle). Las lianas de G7 a la puerta 4 terminan en una repisa con suelo; en la pared, la puerta de glifos (2×3) que da al pasillo del guardián. | Sin puerta: LEER queda opcional y el bosque no la puede pedir. |
| GD2 | ¿Cómo sabe el jugador que hay que llevar la inscripción al amigo, sin pistas? | **Narración visual:** en el campamento de G1 el amigo tiene cuadernos y piedras con glifos copiados (se ven desde el principio); el mural de G9 y la puerta de G7 tienen los mismos glifos. Al hablarle con la inscripción, la descifra. Sin texto de ayuda. | Una frase del amigo en la primera conversación ("si encuentras algo escrito, tráemelo"). Más claro, pero es una pista. |
| GD3 | Tapón de raíz en el suelo de G7 (atajo a B12 que se abre desde el bosque). | **Sí** (D5). Sustituye al agujero abierto de hoy (puerta 5), que hoy solo para la pared reforzada de B12. | Agujero abierto + pared reforzada en B12 (atajo solo con la Embestida, en los Lagos). |
| GD4 | ¿Qué hace G12, que hoy solo es un pasillo hacia la caída? | **Mirador y respiro tras el jefe:** sin enemigos; la caída deja ver el bosque abajo (setas grises y la luz apagada del Corazón: la primera promesa del bosque); pared reforzada a un nicho (*Eco del puño*, EMBESTIDA). | Dejarlo como conector (es la única sala sin propósito propio). |
| GD5 | Vetas de G8 y G9 (el script y `vetas.md` no coinciden). | ***Enjambre* en G8**, junto a la losa (premio por descubrirla); G9 da solo MEMORIA_1 + INSCRIPCIÓN. *Latido breve* en G5 (como el script). | Como el script (G9 da *Enjambre*); habría que cambiar `vetas.md`. |
| GD6 | ¿Qué hay tras las raíces profundas del techo de G1 (CARGA)? | **El escondite del techo:** la cavidad donde el explorador encontró al gigante, con un mural y una veta nueva (D9). Es la vuelta a casa más tardía. | Solo decoración: rompe la regla "ninguna corrupción sin propósito". |

## Identidad y ritmo

Cueva de musgo donde encontraron al gigante. Se aprende a purificar, a trepar, a luchar y a leer. Tres enemigos, de
uno en uno: **larva de costra** (G2), **polilla de esporas** (G3) y **brote espinoso** (G8); se combinan en G4 y G7; el
guardián (G11) examina esquivar, castigar y ritmo.

**Tiempo estimado:** 35–45 min en la primera pasada (≈ 3–4 min por sala, más el bucle del amigo).

Lazo central (el primer puzzle del juego): **G7** tiene tres salidas. La de arriba está cerrada por una puerta de
glifos. A la derecha, **G9** da el primer recuerdo y la inscripción (los mismos glifos). A la izquierda, **G8** tiene una
losa que, rota, deja caer a **G2**, a una sala del amigo. El amigo lee; las lianas de G2 suben de vuelta a G8 y a G7;
la puerta se abre.

## Sala a sala

Columnas: propósito (enseñar / probar / premiar / cruce / jefe / respiro), lo que enseña o prueba, enemigo, promesa que
muestra, premio, y el estado de hoy con el cambio propuesto.

| Sala | Propósito | Enseña o prueba | Enemigo | Promesa | Premio | Hoy → cambio |
|---|---|---|---|---|---|---|
| **G1** Entrada bloqueada | enseñar · campamento | Purificar (altar → costra de la salida), primer salto (bloque de 2 m), descanso | ninguno (lugar seguro) | raíces profundas del techo (CARGA, Ruinas) | PURIFICAR; más tarde LEER (el amigo) | Bien. Cambios: cuadernos y piedras con glifos en el campamento (GD2); cavidad tras el techo (GD6). |
| **G2** Sala del musgo | enseñar · cruce | Golpear: una larva en el suelo, junto al bulto; 2 golpes | **larva de costra** (presentación, 1) | agua turbia del suelo (AGUA → G10); techo liso arriba a la derecha (la losa, se abre desde G8) | — (cruce) | Bien. Añadir la larva entre el bulto y la pared derecha (ni en la entrada ni sobre las lianas). |
| **G3** Pozo vertical | enseñar · promesa | Enemigo que vuela: una polilla en el hueco del pozo, a la altura del pasillo de la costra; golpe en el aire y castigar tras el picado | **polilla de esporas** (presentación, 1) | lianas secas hacia arriba (LIANAS → G5) | — | Bien. La polilla vuela donde el suelo es ancho (x 15–21), nunca sobre las escaleras. |
| **G4** Galería de cristales | probar | Repaso: columna de costra, pared agrietada (golpe), foso de espinas de 1 m (salto) y la primera combinación larva + polilla | larva + polilla (combinadas, 1 de cada) | seta gris sobre el bloque (SETAS → fragmento 2) | puerta en el techo de la entrada a la sala de descanso G13 | Bien. La larva en el tramo entre la columna y la pared agrietada; la polilla pasada la pared agrietada, sobre el foso **sin** obligar a saltar el foso mientras pica (la polilla espera fuera del foso). |
| **G5** Repisa alta | premiar | Volver con un poder de la misma zona | ninguno | — | fragmento 1 + *Latido breve* | Bien. |
| **G6** Raíz madre | enseñar (poder) | Purificar algo grande; las lianas reviven; trepar | ninguno (momento del poder) | — | LIANAS | Bien. |
| **G7** Cámara del eco | cruce · probar | Combinación en espacio grande: 2 larvas en las repisas bajas + 1 polilla en el centro; la puerta de glifos arriba | 2 larvas + polilla | **puerta de glifos** (LEER, misma zona); **tapón de raíz** en el suelo (se abre desde B12) | — | **Cambiar:** puerta de glifos al final de las lianas de la puerta 4 (GD1); tapón sobre el agujero de la puerta 5 (GD3). Los enemigos lejos de la base de las lianas (no se golpea colgado). |
| **G8** Grieta estrecha | enseñar · atajo | Torreta: pasar entre disparos o romperla (3 golpes) en un pasillo bajo; la losa cede con un golpe purificador encima | **brote espinoso** (presentación, 1) | — | atajo a G2; *Enjambre* junto a la losa (GD5) | **Cambiar:** hoy es solo pasillo y atajo. Brote fijo en el suelo del extremo izquierdo (x ≈ 7–9), antes de la losa; el tramo de techo más bajo (x 12–24, 5 m libres en vez de 7) corta sus arcos y hace de refugio para estudiar el ritmo. Para llegar a la losa hay que pasar entre disparos o romperlo. *Enjambre* en una repisa junto a la losa. |
| **G9** Santuario de la grieta | narrativa · respiro | Calma; el mural con los glifos de la puerta de G7 | ninguno | — | MEMORIA_1, INSCRIPCIÓN; descanso | **Cambiar:** quitar `VETA:enjambre` de `gives` (pasa a G8). |
| **G10** Lago oscuro *(sin construir)* | premiar · atajo | Volver con el Agua: bucear bajo G2 | polillas sobre el agua (opcional) | — | fragmento 5; atajo a L3 | Se construye con los Lagos (M4). |
| **G11** Guardián de la grieta | jefe | Esquivar, castigar, ritmo | el guardián | — | *Corteza*; la pared agrietada abre el descenso | Bien (arena ya validada). Solo cambia la entrada: se llega por la puerta de glifos de G7. |
| **G12** Descenso | respiro · promesa | Bajar con calma tras el jefe; mirar el bosque abajo | ninguno | el bosque gris abajo (Setas, Corazón); **pared reforzada** (EMBESTIDA) | nicho: *Eco del puño* (vuelta) | **Cambiar (GD4):** hoy sin propósito. Pared reforzada en la pared izquierda del pozo a un nicho; fondo con la vista del bosque. |

### Enemigos: de uno en uno

| Orden | Sala | Qué se aprende | Cantidad |
|---|---|---|---|
| 1 | G2 | larva: golpe, 2 golpes, se da la vuelta en los bordes | 1 |
| 2 | G3 | polilla: golpe en el aire; castigar tras el picado (aviso: se encoge) | 1 |
| 3 | G4 | larva + polilla juntas, con espinas cerca (pero sin coincidir) | 1 + 1 |
| 4 | G7 | combinación en espacio abierto | 2 + 1 |
| 5 | G8 | brote: torreta fija, pasar entre disparos o romperla | 1 |
| 6 | G11 | el jefe | — |

Regla para colocarlos: ninguno donde se aterriza al entrar por una puerta, ninguno junto a lianas que haya que
trepar, ninguno sobre un foso de espinas. Así no hay daño forzado (lo comprueba el recorrido automático de M1).

## Gráfica de intensidad (primera pasada)

```
alta   |                                                        ##
       |                              ##                        ##
media  |          ##    ####          ##    ##                  ##
       |    ##    ##    ####    ##    ##    ##          ##      ##
baja   |##  ##    ##    ####    ##    ##    ##    ##    ##  ##  ##  ##
       +------------------------------------------------------------------
        G1  G2    G3    G4      G6    G7    G8    G9   (G2  G1  G11 G12)
                                                        bucle del amigo
```

Respiros: G1 (campamento), G6 (el poder), G9 (recuerdo), el bucle del amigo y G12 (mirador). Picos: G7 y G11.

## Momentos de historia y sonido

| Momento | Sala | Música / sonido |
|---|---|---|
| Despertar del poder | G1, altar | silencio → tema del núcleo (ámbar), suave |
| La primera larva | G2 | el ambiente baja un poco; sin música de combate para un enemigo |
| Las lianas vuelven | G6 | crecida del tema verde; crujido de lianas en toda la sala |
| El primer recuerdo | G9 | la música se apaga; solo el latido del núcleo |
| El amigo lee | G1 | el tema del amigo (cálido), una sola vez |
| Puerta de glifos | G7 | glifos que suenan uno a uno, como campanas de piedra |
| Guardián | G11 | tema de jefe; al vencer, silencio y onda limpiadora |
| Mirador | G12 | el ambiente del bosque sube desde abajo (esporas, agua lejana) |

## Lo que pide cada cambio (para quien rehaga las salas)

1. **G7:** repisa con suelo al final de las lianas de la puerta 4 y puerta de glifos `L` (2×3) en la pared hacia el
   pasillo de G11; la puerta 4 queda detrás de ella. Validador: G7 con {PURIFICAR, LIANAS} llega a 1, 2, 3 (no a 4); con
   LEER, a 4.
2. **G7:** tapón de raíz sobre la puerta 5 (cerrojo nuevo, `puzzle-del-mundo.md` § 3). Sólido hasta purificar su
   fuente en B12.
3. **G8:** brote espinoso al fondo del pasillo; veta `VETA:enjambre` en `gives`.
4. **G9:** `gives` = MEMORIA_1, INSCRIPCIÓN.
5. **G12:** pared reforzada `F` a un nicho con `VETA:eco_del_puno`; fondo con el bosque.
6. **G1:** cavidad sobre las raíces profundas del techo con la veta nueva de D9 (cuando exista).
7. Enemigos según la tabla; datos en `Assets/Nucleo/Data/enemigos.json`.

## Geometría para el mapa y galería baja de G4 (2026-12-03)

- **Mapa** (`design/progresion-y-mapa.md`, "El mapa cuenta lo purificado"): La Grieta no tiene solapes (G3 mide ya
  30×30). El atajo **G2 ↔ G8** (la trampilla) sigue sin cerrar en el mapa: G8 queda a la izquierda de G7, 61 casillas a
  la derecha y 10 filas por encima de donde lo pide la puerta 4 de G2, y entre los dos están G3 y G5. Cerrarlo pide
  rehacer G2, G8 y G7 a la vez; queda como está.
- **Salas de descanso (2026-12-03, decisión del desarrollador).** **Salas de descanso** (decisión del desarrollador, 2026-12-03, como los bancos de Hollow Knight): cada altar de descanso `S` está en una sala propia, pequeña, sin enemigos ni peligros (espinas, jefe). Los de G4 y B4 pasaron a **G13** y **B13**. El lint de salas lo vigila (`descanso-con-peligro`); una partida guardada antes en G4 o B4 despierta en su sala de descanso (`restRoom` de la sala). G13, *Hueco del descanso* (16×11): sobre la entrada de G4; se sube por un escalón y tres repisas (cada 2 m, sin llaves) hasta un hueco del techo de G4 (puerta 3), y se llega al suelo junto al hueco. El altar de G4 (x 27) ya no está.
- **G4 (50×15 → 50×22), PROPUESTA** (`design/sistemas/pisoton.md` 3.8): la sala de arriba no cambia (mismas puertas,
  mismo suelo, foso de 1 m, seta y fragmento). Tras la pared agrietada, un tramo de **raíz seca `p`** (cols 23–26:
  cruje en la primera visita) da, con PISOTÓN, a una **galería baja** (filas 15–19): lianas de vuelta bajo el tramo,
  un **lecho de espinas de 7 m** (cols 29–35) que solo se cruza rebotando, y una cámara al fondo (cols 36–44) bajo el
  bloque de la seta. Difiere de la spec en que la galería va abajo (arriba no cabía sin tapar el secreto de la seta).
  **Por decidir:** qué hay en la cámara del fondo; hoy nada.
