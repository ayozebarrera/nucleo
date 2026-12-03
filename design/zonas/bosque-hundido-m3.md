# Bosque Hundido M3 (B1–B12): rediseño con el orden de poderes nuevo (propuesta, 2026-12-02)

> Estado: **propuesta** para el hito M3. Sustituye al orden de llaves y a la tabla de salas de
> `design/zonas/bosque-hundido.md` (que sigue valiendo para identidad, arte, reglas de la seta `m`, la puerta antigua
> `L`, el nodo alto `n` y la jefa). No toca `tools/design/salas_bosque.py`: dice qué cambiar.
> Grafo del juego y catálogo de cerrojos: `design/mapa/puzzle-del-mundo.md`. La Grieta: `design/zonas/la-grieta.md`.

## Decisiones pendientes (con la opción recomendada)

| # | Pregunta | Recomendado | Alternativa |
|---|---|---|---|
| BD1 | ¿Qué hace curar el Corazón (B6)? | **Estado CORAZÓN** (D2 del puzzle): vuelve la luz y la savia a todo el bosque (flores, musgo encendido, raíces con vetas ámbar); las raíces dormidas del suelo de B4 se levantan y abren la bajada a B9 y la jefa; el nido de B5 se calma; veta *Savia*. | Solo un agujero bajo el corazón hacia B9. |
| BD2 | ¿Cómo se cura el corazón? | **Tres raíces alimentadoras** en B6, en cualquier orden (D3). | Corazón directo, como la Raíz madre. |
| BD3 | ¿Por dónde se sale a los Lagos? | **B11 pasa a ser la Sima de las setas:** examen de rebotes obligatorio entre la jefa y L1 (D4). El nodo alto de LANZAR se queda como nicho dentro de B6. | Salida directa B10 → L1; B11 sigue siendo la sala del nodo alto. |
| BD4 | ¿El enjambre de B5 reaparece tras curar el corazón? | **No:** el nido se apaga y florece (es un cambio visible del mundo y hace la vuelta B6 → B4 tranquila). Excepción explícita a "los enemigos reaparecen". | Reaparece como todos (la vuelta cruza el nido otra vez). |
| BD5 | ¿Todas las setas grises rebotarán? | **Dos tamaños:** las del plano de juego (2 m de ancho, sombrero grande) rebotan **todas** y cada una tiene un uso con SETAS; las de fondo (pequeñas, en racimos, en la capa de atrás) son decorado y nunca rebotan. Así "setas grises por todas partes" no promete nada falso. | Todas las setas en juego; quitar las que no tengan uso. |
| BD6 | La fase 3 de la jefa (salto a la repisa) pide Setas que aún no hay. | **Repisas a 4 m** con una raíz de 2 m al lado: se sube saltando, sin setas. | Quitar la fase 3 de la repisa. |
| BD7 | La seta gris de B1 (la primera que se ve). | **Con SETAS lleva a un paso alto hacia B12** (ruta corta al atajo de G7). Si no cabe en la geometría, quitarla y dejar como primera seta la de B2. | Dejarla como decorado (rompería BD5). |
| BD8 | Veta de la jefa. | ***Zancada*** (D8): una cierva veloz; *Raíz tensa* pide la Embestida, que ya no está en el bosque. | *Raíz tensa* (no haría nada visible hasta los Lagos). |

## Qué tiene el jugador

Al caer desde G12: **PURIFICAR, LIANAS y LEER** (LEER es obligatorio en La Grieta, D1). En el bosque se gana el estado
**CORAZÓN** (B6) y, al final, **SETAS** (jefa, B10); antes, en el altar de B8, el poder **PISOTÓN**
(`design/sistemas/pisoton.md`). Nada más. Todo lo demás que se vea es promesa.

Vocabulario de puzzles del bosque sin poder nuevo:

- **Purificar** costra y nodos, ahora con **raíces alimentadoras** (cortar el suministro antes de curar lo grande).
- **Golpe** a raíces agrietadas.
- **Lianas** para subir, que en el bosque cuelgan de las raíces gigantes.
- **Leer** puertas de glifos del pueblo del gigante (B1 → B12, B3 → B8).
- **Enemigos** nuevos, de uno en uno: escarabajo acorazado (B2), raíz acechante (B4), enjambre corrupto (B5).
- **Raíces dormidas**: no son corrupción ni un poder; despiertan con el corazón.

**Tiempo estimado:** 50–60 min en la primera pasada; +15 min el anillo de las copas tras la jefa.

## Mapa esquemático

```
                 (G12)
                   |  caída / lianas
      [B12]==L==[B1]
        :            \
      tapón           \
      a G7        [B7]~~~~~~~~[B8]          ~  SETAS
                   ~ |          | L         L  puerta de glifos
                  [B2]--k-----[B3]          k  raíz agrietada (golpe)
                                |           c  costra
                              [B4]--c--[B5]--k--[B6]
                                |#                      #  raíces dormidas (CORAZÓN)
                              [B9]------[B10]--~--[B11]
                                :                    |
                              (L9)                 (L1)
```

Coordenadas de mapa: las de hoy salvo **B11**, que pasa de (9,8) a (9,10), a la derecha de B10.

## Orden de juego

1. **Llegada y primeras puertas.** B1 (caída, puerta de glifos a B12, setas grises) → B2 (claro; el **escarabajo**).
   Opcional: B12 (mural, fragmento 3, fuente del tapón de G7 → atajo al campamento).
2. **Hacia el corazón.** B2 → B3 (escarabajos; puerta de glifos arriba → **B8**: segundo recuerdo, descanso y el
   **Pisotón**, que rompe el suelo de raíz seca que tapa el agujero de B3) → B4
   (árbol hueco: **raíz acechante**, sala de descanso B13 al lado; el suelo cerrado por raíces dormidas) → B5 (nido: **enjambre**) → B6.
3. **El corazón.** Tres alimentadoras y el corazón → CORAZÓN: el bosque se enciende.
4. **A la jefa.** B6 → B5 (nido en calma) → B4: el suelo se ha abierto → B9 (examen de los tres enemigos) → B10.
5. **Setas.** La jefa cae; todas las setas despiertan. Una seta en la repisa derecha de la arena lleva a la salida alta
   → B11 (Sima de las setas) → L1.
6. **Vuelta opcional con Setas** (desde B10 se vuelve por B9 → B4 → B3 → B2): B2 → B7 Copas (fragmento 4) → B8 → B3.
   Y G4 en La Grieta (fragmento 2).

## Salas

### B1 · Fondo del descenso — 44×26 · llegada · enseñar (promesas)

- **Propósito:** llegar al bosque y ver lo que falta. Primer plano del bosque: raíces columna, niebla turquesa, una
  seta gris enorme a la izquierda, la puerta de glifos al fondo a la izquierda.
- **Geometría:** la de hoy (caída sobre el montículo de raíces blandas; lianas del pozo hasta G12; raíz de 2 m a la
  derecha).
- **Enemigos:** ninguno (primer vistazo sin presión).
- **Promesas:** seta gris (SETAS); puerta de glifos (LEER, ya se tiene: es la primera puerta de glifos que se abre en
  el bosque).
- **Con SETAS:** la seta lanza a un paso alto en la masa de raíces de la izquierda que da a B12 (BD7): entra al pie
  de una chimenea de lianas que sube al pasillo alto.
- **Con PISOTÓN:** parte del montículo (16–19) es raíz seca sobre un hueco con la veta *Quietud*; lianas de vuelta.
- **Con Embestida / Agua / Carga / Lanzar:** nada.

### B12 · Puerta antigua — 34×34 · premiar · atajo desde el lado lejano

- **Propósito:** la primera puerta del pueblo del gigante: un mural de su gente bajando (historia sin texto), el
  fragmento 3 por repisas fuera de las lianas, y la **fuente del tapón** que cierra el suelo de G7.
- **Geometría:** la de hoy, **sin la pared reforzada** (14–15, filas 2–5). Al final del pasillo alto, bajo la
  puerta 2, un nudo de raíz (la fuente) en el suelo del pasillo: purificarlo retrae el tapón de G7 y deja libre la
  subida por las lianas de la puerta 2. La puerta 3 (el paso alto de B1) queda en la pared derecha, filas 24–26, al pie
  de una **chimenea de lianas** (30–31) que sube al pasillo alto.
- **Enemigos:** una polilla en el salón bajo (enemigo conocido, lejos de la pared de lianas).
- **Promesas:** ninguna nueva.
- **Al volver:** nada; es un atajo ya abierto.

```
 fila 2  ####....(fuente)..|G7|....   pasillo alto; la puerta 2 sube a G7 (tapón)
         #v#
         #v#      salón: mural del pueblo bajando
 fila 19 #v#            =====K        repisas → fragmento 3
 fila 21 #v#       =====
 fila 23 #v#  =====
 fila 31 #v#.......................1  → B1 (puerta de glifos al otro lado)
```

### B2 · Claro de setas muertas — 52×26 · cruce · enseñar (escarabajo)

- **Propósito:** el cruce del bosque y la presentación del **escarabajo acorazado**.
- **Geometría:** la de hoy con dos cambios: **se quita la liana del suelo al techo (21–22)** (hoy deja subir a B7 sin
  setas) y **las lianas que cuelgan del hueco de las copas (26–27) terminan 4–5 m por encima de la repisa 1**, de modo
  que solo un rebote desde la seta de la repisa llega a ellas. Comprobar con el lint ("lianas que acaban en el aire").
- **Enemigo:** 1 escarabajo que patrulla el suelo entre el tocón de 2 m (17–20) y las raíces agrietadas de la derecha
  (x 24–42). El tocón es el sitio seguro: el escarabajo no sube, y desde arriba se le cae encima. Si te ve, carga corto;
  al fallar la carga queda de espaldas.
- **Promesas:** setas grises en el plano de juego: la del suelo (30–31) → repisa 1 (5 m); la de la repisa (24–25) → lianas
  colgantes → B7. Las de 8–9 y 14–15 pasan a la capa de fondo (BD5).
- **Con SETAS:** subida a B7 (anillo de las copas).
- **Con Agua / Embestida / Carga / Lanzar:** nada (B2 es solo el cruce; no cargarlo de promesas).

### B3 · Bóveda de raíces — 44×22 · probar (escarabajo) · puerta de glifos

- **Propósito:** poner a prueba el escarabajo con terreno, y la segunda puerta de glifos (al santuario).
- **Geometría:** la de hoy (foso de espinas de 4 que se salta; lecho de 8 con puente de raíz; escalón de 2 m; agujero
  con lianas al árbol hueco). Las lianas del agujero (39–40) siguen hasta la bóveda y terminan en una **repisa alta a la
  derecha** con suelo; en su pared, la **puerta de glifos** a un pasillo que sube a B8. En la repisa, la veta *Manos de
  musgo*. El agujero al árbol hueco está tapado por un suelo de **raíz seca** (38–41, fila 19): se rompe con el PISOTÓN
  de B8.
- **Enemigos:** 2 escarabajos, de uno en uno: el primero en el suelo entre la entrada y el primer foso (x 5–13, sin
  pegar a la puerta); el segundo detrás del escalón de 2 m (x 35–42): desde el escalón se le cae encima. Las espinas
  nunca coinciden con un escarabajo (no hay daño forzado: el foso se salta con calma).
- **Promesa:** **raíz reforzada** en la pared izquierda de la bóveda (EMBESTIDA) → nicho con una veta (D9).
- **Con EMBESTIDA:** el nicho. **Con SETAS / Agua / Carga / Lanzar:** nada.

### B8 · Santuario del bosque — 40×27 · narrativa · descanso

- **Propósito:** calma. **MEMORIA_2** y descanso (altar). Mural del pueblo del gigante y el bosque cuando estaba vivo.
- **Puertas:** abajo, la subida desde la puerta de glifos de B3 (nueva): un pozo de lianas (4–7), un túnel de raíces
  bajo el santuario y el agujero del suelo (30–33); izquierda, B7 (copas, solo con SETAS desde
  el otro lado).
- **Enemigos:** ninguno.
- **Premio:** MEMORIA_2 y el poder **PISOTÓN** (ya no da fragmento; pasa a B7).

### B4 · Árbol hueco — 34×43 · enseñar (raíz acechante) · promesa de zona

- **Propósito:** presentar la **raíz acechante**; dar paso a la sala de descanso **B13**; y enseñar la primera **raíz dormida**: el suelo del tronco
  (14–17, filas 31–32) es una maraña de raíces grises, sin magenta, con vetas ámbar apagadas. Hoy es costra
  purificable; pasa a ser raíz dormida (no se puede purificar: el golpe y la onda no le hacen nada, ni tiembla como la
  corrupción profunda; simplemente duerme).
- **Geometría:** la de hoy (bajar de plataforma en plataforma, lianas de la pared interior; costra a B5), con 9 filas
  más de roca bajo el suelo del tronco: el pozo a B9 (14–17, hasta la fila 42) las atraviesa.
- **Enemigo:** 1 raíz acechante en el suelo del tronco, entre x 18 y 25: aviso de grietas en el musgo ≥ 0,4 s y luego
  emerge; nunca a menos de 6 m de la puerta del descanso (pared izquierda) ni bajo las lianas.
- **Promesa:** raíces dormidas del suelo (CORAZÓN, misma zona).
- **Con CORAZÓN:** las raíces del suelo se levantan en un arco y se encienden; las lianas (15–16) bajan por el pozo a B9.
- **Descanso:** **Salas de descanso** (decisión del desarrollador, 2026-12-03, como los bancos de Hollow Knight): cada altar de descanso `S` está en una sala propia, pequeña, sin enemigos ni peligros (espinas, jefe). Los de G4 y B4 pasaron a **G13** y **B13**. El lint de salas lo vigila (`descanso-con-peligro`); una partida guardada antes en G4 o B4 despierta en su sala de descanso (`restRoom` de la sala). B13, *Refugio del tronco* (16×11): puerta 4 de B4 en la pared izquierda, filas 28–30, a ras del suelo del tronco.
- **Premio:** una **piedra de corazón** en el altar del suelo del tronco (x 11; la veta *Quietud* está en B1). Junto a la puerta del
  descanso (x 4), la **semilla** que pide el amigo (`design/narrativa/campamento-y-peticiones.md`).
- **Con Setas / Embestida / Agua / Carga / Lanzar:** nada.

### B5 · Nido corrompido — 48×18 · enseñar (enjambre) · probar

- **Propósito:** presentar el **enjambre corrupto** y enseñar una regla: primero limpiar, luego purificar con calma.
- **Geometría:** la de hoy. La columna de costra (20–21) se purifica **antes** de que despierte el enjambre: el
  enjambre (5 luciérnagas) duerme sobre el montículo (28–31) y despierta cuando el gigante pasa de x 22. Se pelea entre
  la columna y el montículo (13 m de ancho, 10 de alto). El túnel bajo acaba en una pared agrietada (golpe) → B6. El foso
  de espinas (10–13) se salta antes de todo.
- **Promesa:** raíces profundas del techo (8–16, filas 6–7; CARGA, Ruinas) → nicho con una veta (D9).
- **Premio:** veta *Peso de piedra* en lo alto del montículo, cuando el enjambre se ha ido.
- **Con CORAZÓN:** el nido se apaga, florece y el enjambre ya no vuelve (BD4).
- **Con CARGA:** el nicho del techo. **Con Setas / Embestida / Agua / Lanzar:** nada.

### B6 · Corazón del bosque — 48×24 · puzzle · cambio de zona

- **Propósito:** el puzzle del bosque. El corazón (micelio, 5 m) está **envuelto por tres raíces** que llegan de tres
  **nodos alimentadores**. Cada alimentador purificado retrae su raíz (se contrae hacia su grieta, regla de
  `concepto.md`) y se ve cómo afloja el abrazo del corazón. Con los tres, el corazón queda expuesto: purificarlo (carga
  completa) da **CORAZÓN** y la veta *Savia*. Sin pistas: las raíces que salen del corazón llevan, a la vista, hasta
  cada alimentador.
- **Geometría** (cambios sobre la de hoy):
  - Se entra cayendo desde la repisa de 10 m (como hoy); las lianas de la izquierda (11–12) suben de vuelta.
  - **A1** en el suelo, x 20–21 (donde hoy hay setas): el primero, a la vista nada más caer.
  - **A2** en la repisa 14–19 (5 m), a la que se pasa desde las lianas de la izquierda. Se quitan las setas de esa
    repisa.
  - **A3** detrás de una raíz agrietada (golpe) en un hueco bajo de la pared derecha (x 44–46, filas 16–19, bajo la
    repisa 44–46).
  - El **nodo alto** (36–39, fila 1) se queda: con SETAS se sube por la cadena de setas de la derecha (42–43 → 44–46 →
    38–43) hasta las lianas que cuelgan bajo el nodo; con LANZAR se purifica. Detrás, **un nicho dentro de la sala**
    (tallado en el techo) con el fragmento 7. B6 pierde la puerta 2 (B11 ya no está aquí).
- **Enemigo:** 1 raíz acechante en el suelo entre el corazón y A3 (x 34–41). Nada más: es una sala para pensar.
- **Promesas:** setas grises de la derecha (SETAS) y nodo alto (LANZAR).
- **Con CORAZÓN:** luz cálida en toda la sala, flores en las raíces, el micelio late ámbar.
- **Con SETAS + LANZAR:** fragmento 7. **Con Embestida / Agua / Carga:** nada.

```
 fila 1   ..........................nnnn......   nodo alto (LANZAR) → nicho, fragmento 7
                                    vv
 fila 7  1>>>>>>>>>.                             entrada: repisa a 10 m
 fila 10 ##########v                ======m      repisa 38–43 con seta
                   v
 fila 15           v  ==A2==               ===m  repisa 44–46 con seta
                   v              (corazón)  k A3   A3 tras raíz agrietada
 fila 19           v     A1      NNNNN  ~~~~ m      ~ raíz acechante
         ################################################
```

### B9 · Raíces profundas — 50×26 · probar (examen de enemigos) · promesa

- **Propósito:** el examen antes de la jefa: los tres enemigos del bosque, primero por separado y al final juntos.
  La sala ya está encendida por el corazón (raíces con vetas ámbar).
- **Geometría** (cambios): se entra bajando por las lianas desde B4. **Se quita la costra 30–31** (hoy no tiene
  propósito). El pasillo hacia B10, hoy de 5 m de alto bajo la masa de la derecha, pasa a **8 m** de alto, con dos
  repisas de raíz despierta (las raíces dormidas levantadas) a 2 m, para poder saltar sobre un escarabajo.
- **Enemigos, en orden:** (1) raíz acechante en el suelo de la izquierda, junto a la poza; (2) escarabajo en el pasillo,
  con las repisas de raíz para caerle encima; (3) al final del pasillo, antes de la puerta de la jefa, escarabajo +
  enjambre juntos, en el tramo más ancho.
- **Promesa:** poza de agua turbia (3–8; AGUA) → L9 Corriente.
- **Con AGUA:** atajo bosque ↔ lagos. **Con Setas / Embestida / Carga / Lanzar:** nada.

### B10 · Guardiana del bosque — 60×24 · jefe · poder

- **Propósito:** la jefa examina lo aprendido (esquivar la embestida por altura, saltar líneas de raíces, salir de las
  esporas). Da **SETAS** y *Zancada*.
- **Geometría** (cambios, BD6): las repisas laterales bajan a **4 m** (hoy 5 m) y junto a cada una hay una raíz de 2 m
  (en lugar de las setas 13–14 y 45–46): se sube saltando, sin setas, también en la fase 3. **La puerta 2 sube a la
  pared derecha a unos 9 m** sobre el suelo, y en la repisa derecha hay una seta gris: es la única forma de llegar a la
  salida. Se ve durante todo el combate.
- **Al vencerla:** la purificación sale de su cuerpo, la reliquia de SETAS baja al altar del suelo, y al cogerla todas
  las setas despiertan (en la arena se ve la seta de la repisa encenderse). Primer uso: subir a la repisa, rebotar,
  salir. Se aprende en un sitio sin peligro.
- **Puerta 1** (a B9) se abre también al vencer: la vuelta al descanso (B13, junto a B4) son tres salas.

### B11 · Sima de las setas — ≈ 54×30 · probar (setas) · salida

- **Propósito:** usar las Setas de verdad antes de dejar la zona: tres rebotes de dificultad creciente sobre una sima,
  y la bajada a los Lagos.
- **Geometría:** se entra arriba a la izquierda (desde la puerta alta de B10). Islotes de raíz sobre una sima ancha:
  1. seta → repisa 5 m más arriba (rebote recto);
  2. seta → hueco de 6 m (rebote con control en el aire);
  3. dos setas seguidas, la segunda en un islote más bajo, con una **polilla** que cruza el arco (golpearla en el aire o
     esperar a que pase).
  Al otro lado, un túnel baja a **L1** (abajo a la derecha). El fondo de la sima no tiene espinas: quien cae vuelve al
  principio por unas lianas (sin daño, solo tiempo).
- **Enemigos:** polillas (conocidas de La Grieta) y, al final, un enjambre en la boca del túnel.
- **Vuelta desde L1:** setas en L1 suben al túnel; la cadena se cruza al revés.

```
  B10>  ==m                                          
                 ==m          ====                  m  seta
        ~~~~~~~~~~~~~~ polilla ~~~~~~~  ==m   ===   
                                              ====....\
  v                                                   \  túnel → L1
  v   (fondo de la sima, sin espinas; lianas de vuelta)
```

### B7 · Copas — 54×22 · premiar (anillo de las Setas)

- **Propósito:** el anillo opcional de las Setas: de copa en copa sobre el suelo del bosque, con el fragmento 4.
- **Geometría** (cambios): **se quita la liana 26–27** (hoy deja subir de la copa 2 a la 3 sin setas): de la copa 2 a
  la 3 solo con el rebote de su seta. En la copa 4, otra seta lanza a una copa alta con el fragmento 4 (y una piedra
  de corazón). Caer al suelo
  no daña: las lianas del principio (3–4) devuelven arriba.
- **Enemigos:** un enjambre entre las copas 3 y 4 (combinar rebote y golpe al aire).
- **Puertas:** abajo, B2 (por el hueco de las copas); derecha, B8.

## Qué cambia en cada sala al volver con cada poder

| Sala | SETAS | AGUA | EMBESTIDA | CARGA | LANZAR |
|---|---|---|---|---|---|
| B1 | paso alto a B12 (BD7) | — | — | — | — |
| B2 | subida a B7 | — | — | — | — |
| B3 | — | — | nicho (veta) | — | — |
| B4 | — | — | — | — | — |
| B5 | — | — | — | nicho del techo (veta) | — |
| B6 | cadena hasta el nodo | — | — | — | nodo alto → fragmento 7 |
| B7 | toda la sala | — | — | — | — |
| B9 | — | Corriente (L9) | — | — | — |
| B10 | salida a B11 | — | — | — | — |
| B11 | toda la sala | — | — | — | — |
| B12 | (llegada alta desde B1) | — | — | — | — |

## Enemigos del bosque: de uno en uno

| Orden | Sala | Qué se aprende |
|---|---|---|
| 1 | B2 | escarabajo: por detrás o desde arriba; el tocón es sitio seguro |
| 2 | B3 | escarabajo con terreno (escalón para caerle encima), dos por separado |
| 3 | B4 | raíz acechante: leer las grietas del suelo y apartarse; golpe cuando asoma |
| 4 | B5 | enjambre: uno a uno, un golpe cada uno; limpiar antes de purificar |
| 5 | B6 | raíz acechante mientras se piensa el puzzle |
| 6 | B9 | los tres, por separado y luego escarabajo + enjambre |
| 7 | B10 | la jefa |
| 8 | B7, B11 | enjambre y polillas en el aire, con Setas |

## Gráfica de intensidad

```
alta   |                                                    ##
       |                                        ##          ##
media  |        ##    ##          ##      ##    ##          ##    ##
       |    ##  ##    ##    ##    ##      ##    ##          ##    ##
baja   |##  ##  ##    ##    ##    ##  ##  ##    ##    ##    ##    ##   ##
       +---------------------------------------------------------------------
        B1  B2  B3    B8    B4    B5  B6  B6    B9   (B4)  B10   B11   B7
                     calma            puzzle  examen  vuelta  jefa  setas anillo
```

## Momentos de historia y sonido

| Momento | Sala | Música / sonido |
|---|---|---|
| Llegada | B1 | el tema del bosque, lento; esporas que suben |
| Primera puerta del pueblo | B1 → B12 | glifos que suenan como en G7; el mural |
| Segundo recuerdo | B8 | silencio y latido del núcleo |
| Cada alimentador | B6 | una nota más grave cada vez; la raíz se contrae |
| El corazón sana | B6 | el tema del bosque completo, con calidez; la luz se extiende |
| Vuelta encendida | B5, B4 | el mismo tema, ahora con flores y pájaros/insectos de luz |
| La jefa | B10 | tema de jefe; al caer, la cornamenta florece |
| Las setas despiertan | B10 | un "pop" blando en cadena por toda la sala |

## Comprobaciones

- **Sin daño forzado:** las espinas de B3 y B5 se saltan sin enemigos encima; ningún enemigo en el punto de llegada de
  una puerta ni bajo unas lianas; la raíz acechante avisa ≥ 0,4 s y siempre hay sitio para apartarse.
- **Nada que pida un poder que no se tiene:** en el camino B1 → B10 solo hacen falta PURIFICAR, LIANAS, LEER, golpe,
  PISOTÓN (se gana en B8, antes de B4) y CORAZÓN. Las Setas solo se piden después de la jefa (B10 salida, B11, B7). La fase 3 de la jefa ya no pide Setas
  (BD6).
- **Ninguna corrupción sin propósito:** costra solo en B4 (→ B5) y B5 (columna); raíces profundas solo donde ocultan
  un nicho (B5); se quitan la costra de B9 y la del suelo de B4 (que pasa a raíz dormida).
- **Sin trampas:** B6 se sale por lianas sin curar el corazón; B4 → B9 tiene lianas de vuelta; B10 se abre al vencer;
  B11 y B7 devuelven arriba por lianas al caer.
- **Validador** (`salas_lib.py`): añadir el estado CORAZÓN (la raíz dormida es sólida sin él y aire con él), el tapón
  de raíz (sólido hasta purificar su fuente, que puede estar en otra sala) y los nodos alimentadores (el corazón no es
  purificable hasta que los tres lo están). Plan de validación: B1 → B10 con {PURIFICAR, LIANAS, LEER} y luego
  +CORAZÓN; B10 → B11 y B7 con +SETAS; comprobar que con {PURIFICAR, LIANAS, LEER} **no** se llega a B7 ni a la puerta
  alta de B10.

## Lo que pide cada cambio (para quien rehaga las salas)

1. **B12:** quitar `F` (14–15, filas 2–5); fuente del tapón en el pasillo alto; el tapón en G7 (puerta 5).
2. **B2:** quitar la liana 21–22; acortar las lianas 26–27; setas 8–9 y 14–15 al fondo.
3. **B3:** repisa alta con puerta de glifos a B8 (puerta nueva de B3 y de B8); raíz reforzada a un nicho.
4. **B4:** suelo 14–17 (filas 31–32) de `c` a raíz dormida.
5. **B5:** enjambre que despierta pasada x 22; veta en el montículo; nicho tras el techo de raíces profundas.
6. **B6:** tres alimentadores; raíz agrietada ante A3; quitar setas de la repisa izquierda y del suelo (20–21); la
   puerta 2 pasa a nicho.
7. **B9:** quitar la costra 30–31; pasillo de 8 m con dos repisas de raíz.
8. **B10:** repisas a 4 m con raíz de 2 m; puerta 2 alta en la pared derecha; seta en la repisa derecha.
9. **B11:** sala nueva (Sima de las setas), mapa (9,10), puertas a B10 y L1.
10. **B7:** quitar la liana 26–27; copa alta con el fragmento 4. **B8:** `gives` = MEMORIA_2 y PISOTON; puerta nueva desde B3.
11. Enemigos según la tabla, en `Assets/Nucleo/Data/enemigos.json`.
12. Cerrojos nuevos (tapón, raíz dormida, alimentador): `design/mapa/puzzle-del-mundo.md` § 3 y § 13.

## Estado de la implementación (2026-12-02, rama bosque-m3)

Hecho: salas B1–B12 en `tools/design/salas_bosque.py` (lint sin PROBLEMAS, comprobaciones de llaves de zona), estado
CORAZON, raíces dormidas `r`, alimentadores `a`, tapón `t` + fuente `f` (G7 ↔ B12), regalos por altar (`gifts`),
bosque encendido con CORAZON (`litByKey` del bioma), B11 Sima de las setas, B10 con repisas a 4 m y salida alta.

Desviaciones (por el modelo de movimiento del validador o la geometría):
- B6: sin lianas bajo el nodo alto; la seta de la repisa lanza directamente al hueco (con LANZAR) y el nicho está al
  lado, sobre roca (el nodo era su suelo).
- B11: los huecos son de 4 m (el validador no modela deriva en caída); el tramo 3 lleva una aguja de raíz entre las dos
  setas para que el salto normal no baste. La salida a L1 es una puerta a la derecha (el túnel bajará en L1).
- B5: el nicho de raíces profundas (CARGA) se sube con una seta del suelo (necesita también SETAS).
- B8: la puerta a B7 queda en un alféizar alto: de B8 no se baja a B7 (así sin SETAS no se llega a B7).
- Nichos D9 de B3 (EMBESTIDA) y B5 (CARGA): altares sin veta (`gifts` vacío) hasta decidir las vetas nuevas.
- 2026-12-03, mapa sin solapes: B4 pasa a 34×43 (pozo a B9 más hondo; B9 y B10 quedan bajo B6), B8 a 40×27 (pozo y
  túnel bajo el santuario; cierra el bucle con B3) y B12 a 34×34 (puerta 3 más baja con chimenea de lianas; cierra el
  bucle con B1).

TODO enemigos (los pone el marco de enemigos; letras ya en las salas, aire para el validador):
- `q` escarabajo acorazado: B2 (34,22); B3 (8,18) y (36,18); B9 (36,23) y (44,23).
- `g` raíz acechante: B4 (22,30); B6 (35,19); B9 (11,23).
- `j` enjambre corrupto: B5 (29,9) — despierta pasada x 22, y con CORAZON no reaparece (BD4: comprobar
  `WorldLocks.Heart`); B7 (36,3); B9 (45,18); B11 (49,10).
- `o` polilla (ya existe): B12 (16,27); B11 (25,9) y (40,8).
TODO arte: el nido de B5 apagado y florecido con CORAZON; flores en las raíces de B6 con CORAZON; animación de las raíces
dormidas al levantarse (hoy aparecen ya levantadas al entrar).
