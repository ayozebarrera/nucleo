# Salas repetitivas y propuestas de salas más originales (revisión, 2026-12-05)

> Encargo: "revisar si hay salas repetitivas o intentar generar algunas más originales".
> Solo diagnóstico y propuesta: no toca código, datos ni generadores.
> Fuentes leídas: rejillas de `Assets/Nucleo/Data/Zones/*.json` (las 83 salas jugables), `tools/design/salas_sima.py` y
> las líneas `save()` de `salas_{aguas,hornos,cornisa,ruinas,pozo,nucleo}.py` (puertas y notas),
> `design/mapa/puzzle-del-mundo.md` (§ 2–7, § 13–14), `design/estado-del-mundo.md`, `production/qa/salas-flojas.md`
> (la revisión de arte ya hecha; esta es la de **forma y juego**). Capturas vistas a zoom real: B4
> (`Builds/galeria-rev/salas/s16-B4.png`), F2, F4, K3, K8, H2, R8, M6 (`Builds/galeria-salas/mundo/`).
> **No comprobado:** ninguna propuesta se ha pasado por el validador (`mundo_recorrido.py`) ni se ha jugado.
> **Tanda A hecha (2026-12-05, rama `salas-originales-a`):** F2, F8, K6 y K8, ver § 5.
> **Tanda B hecha (2026-12-05, rama `salas-originales-b`):** K3, S5, F4 y M2, ver § 5.1.
> **Tanda C hecha (2026-12-05, rama `salas-originales-c`):** S3, H2, R6, L11 y L12, ver § 5.2. Las demás siguen como propuesta.

## Decisiones pendientes (con la opción recomendada)

| # | Pregunta | Recomendado | Alternativa |
|---|---|---|---|
| R1 | ¿Se rehacen las salas solo con letras que ya existen en el DSL o se añaden mecánicas nuevas (viento, plataformas que se hunden, cinta)? | **Primera tanda solo con lo que ya existe** (`p` suelo de raíz seca + PISOTON, `M` losa, `k`, `X` espinas, `m`, `~`, `{ ^ < >`, `D`, `n`, `F`, `L`, enemigos). Las mecánicas nuevas (viento de Cornisa, losas que se hunden por peso, cinta de los Hornos) van a una segunda tanda tras pasar por game-designer. | Meter ya viento y losas que se hunden: más originalidad, pero entidades nuevas, tests y riesgo de atascos del piloto. |
| R2 | ¿Se pueden mover las puertas dentro de su lado de la sala? | **Sí, dentro del mismo lado**, comprobando la posición en el mapa (`mapa_layout.py`). Se conservan siempre id de puerta, destino y lado. | Puertas fijas al píxel: limita mucho las propuestas de pozos (K6, F9, H2). |
| R3 | ¿El Pozo H2 sigue siendo "solo se baja"? | **Sí** (es el descenso final), pero con contenido: ventanas a las Ruinas y losas que se rompen con el peso. | Hacerlo de ida y vuelta (no aporta: tras N3 se acaba el juego). |
| R4 | Pogo con PISOTON sobre espinas en La Sima (S5): ¿se puede entrar en la Sima sin PISOTON? | **Comprobarlo con el validador antes de construir.** Si se puede, el tramo de pogo es una ruta **opcional** (premio), nunca la única. | Exigir PISOTON para entrar en la Sima (cambia el puzzle: no recomendado sin revisar § 5 de `puzzle-del-mundo.md`). |

## Resumen

Las salas de **La Grieta, el Bosque y los Lagos** (hechas a mano, por zona) son variadas: cada una tiene una forma y un
reto propio (G7 cruce, G10 lago oscuro, B6 tres alimentadoras, B12 doble pozo, L3 lago con islotes, L4 cuenca con
corriente). El problema está en las zonas **levantadas en bloques del Mundo C** (Aguas, Hornos, Sima, Cornisa, Ruinas,
Pozo, Núcleo): salen de cuatro plantillas, y con ellas se repite la forma, el encuadre y el reto.

Las cuatro plantillas:

1. **Pozo con liana central y repisas alternas cada 8 filas** (`#......vv......#`).
2. **Pozo vacío con repisas alternas cada 7 filas** (sin liana: solo se cae).
3. **Pasillo plano larguísimo y bajo** (8–12 filas, 100–180 columnas) con "dientes" en el techo cada ~30 columnas.
4. **Caja vacía** (nave alta con 0–3 losas sueltas) para salas de paso y para casi todas las arenas de jefe.

## 1. Salas repetitivas (grupos)

Gravedad: **alta** = se juega y se ve igual que otra y no tiene reto propio; **media** = misma forma pero con algo
propio; **baja** = parecido aceptable.

| Grupo | Salas | Qué se repite | Gravedad |
|---|---|---|---|
| **A. Pozo de liana clónico** | F2 Chimenea de humo (16×60), K8 Ascensor bajo (16×50), F8 Pozo de escoria (14×30), K6 Torre del viento (18×70), S1 Boca de la sima (14×40), S7 Fondo de la sima | Rejilla casi idéntica: liana de 2 de ancho de arriba abajo y repisas de 5–6 celdas alternando lado cada 7–8 filas. Se juega igual: agarrarse y subir/bajar sin ninguna decisión. En pantalla, F2 y K8 son el mismo plano (liana en el centro, columnas a los lados) con otro color. K6 da TREPAR y no enseña a trepar paredes. | **Alta** |
| **B. Pozo vacío de caída** | H2 El Pozo (16×150), F9 Respiradero (16×70), R7 Torre (14×60), M0 Canal negro (14×50, inundado), S3 Grieta del eco (14×56, setas en zigzag cada 4 filas) | Repisas alternas a intervalo fijo; R7 y H2 son además lisos. S3 repite 11 veces el mismo par "repisa + seta". M0 repite el mismo escalón de roca tres veces. | **Alta** (H2, F9, S3), media (R7: su reto, saltar paredes, es propio; M0: es corto y bajo el agua) |
| **C. Pasillo plano** | K3 Cornisa alta (180×8), K1 Salida al vacío (120×10), K5 Cornisa del pozo (140×12), F4 Cinta de piedra (120×8), S5 Puente de raíz (122×10), M2 Galería larga (140×10), M6 Lago muerto (148×12), L13 Galería ahogada (96×10), M4 Remanso de raíces (98×16) | Andar (o nadar) a la derecha durante 2–4 pantallas con un enemigo en medio. K1, K3 y K5 comparten hasta el patrón del suelo (bloques de 15 cada ~30 columnas). M2, M4, M6 y L13 son la misma banda de aire sobre la misma banda de agua con dientes en el techo. El encuadre es siempre una franja horizontal fina (captura de F4 y K3: dos tercios del cuadro son roca o cielo vacío). | **Alta** (K3, F4, S5, M2), media (K1, K5, M6, M4, L13) |
| **D. Arena-caja** | F6 El Capataz (60×28), N2 Sombra del núcleo (60×30), M3 El Ahogado (44×40), B10 Guardiana (60×24), R9 Último Centinela (60×34) | Rectángulo vacío con la `B` en el centro del suelo y una cresta de techo. F6 y N2 son casi la misma rejilla. Las peleas no usan el espacio (ni alturas, ni agua, ni suelo que cambie). | **Media-alta** (F6, N2), media (M3 tiene la poza; R9 la liana) |
| **E. Nave de paso vacía** | F3 Fragua (90×32, tres losas), R8 Taller (30×40, dos losas), F1 Boca del horno, F7 Escoria, H1 Brocal, N1 Antecámara, N3 El núcleo, S4 Nido de raíz, S6 Bóveda baja | Caja grande con liana a un lado y 1–2 repisas: se cruza en línea recta. F1 y F7 son la misma sala (liana a la izquierda, suelo plano con dos bultos, salida a la derecha). | **Media** |
| **F. Puertas del pueblo / Plaza** | R1 Puertas del pueblo, R6 Plaza | La misma sala: nave abierta, columna `FF` de suelo a techo junto a la salida derecha, centinelas en el suelo. | **Media-alta** (es el mismo cerrojo, FUERZA, con el mismo encuadre dos veces en la misma zona) |
| **G. Descansos clónicos** | L11 Remanso = L12 Antesala (rejilla idéntica, 18×11); G13 ≈ B13 (16×11); K2 Ermita | L11 y L12 son copias exactas. | **Media** (L11/L12), baja (G13/B13: hueco pequeño de descanso, aceptable) |
| **H. Bosque de lianas paralelas** | S2 Raíces colgantes (6 lianas idénticas cada 6 columnas), B4 Árbol hueco (dos lianas de 28 filas), G7 (dos lianas) | Cruzar de liana en liana a intervalo fijo. En B4 y G7 hay más cosas alrededor; en S2 es todo el reto. | Media (S2), baja (B4, G7) |
| **I. Santuarios** | G9, B8, L6 | Sala plana con `S` y `K` en el suelo. Son lugares de calma y de recuerdo: está bien que se parezcan en el ritmo. | Baja |

## 2. Propuestas para las 11 peores (por impacto/coste)

Coste: **bajo** = solo rejilla en `salas_<zona>.py` con letras que ya existen; **medio** = rejilla + escena/decor o
un enemigo recolocado; **alto** = entidad o mecánica nueva (pasa antes por game-designer, decisión R1).
Todas conservan id de puertas, destinos, lado de cada puerta, lo que dan (`gives`), jefes y llaves exigidas. Los
croquis son esquemáticos, no a escala. Leyenda como en `salas_lib.py`; `p` = suelo de raíz seca que rompe el PISOTON.

### P1. F2 Chimenea de humo → "El tiro de la fragua" (alta · coste bajo) — HECHO (§ 5)

- **Idea:** la chimenea no es un pozo recto, es un **tiro en zigzag** que sube por tres hornos apagados; el humo
  caliente que sale de cada uno marca el camino.
- **Conexiones:** 1 → F1.2 (abajo izquierda), 2 → F3.1 (arriba derecha). Sin cambio de llaves (se llega con LANZAR,
  se tienen LIANAS, SETAS, PISOTON).
- **Forma:** tres tramos desplazados; cada tramo de liana **acaba en una repisa** y el siguiente empieza al otro lado,
  así que hay que saltar desde la liana (salto más débil, `_vine_jump`) a una seta `m` en la boca de un horno que lanza
  al tramo siguiente. Un horno tiene suelo `p`: con PISOTON se rompe y cae a un hueco con una escoria `x` dormida y
  una esquirla (premio pequeño, opcional).

```
#######2222
#....vv...#      tramo 3: liana a la izquierda
#....vv####
#..m.......#    <- boca de horno: seta lanza arriba
####...vv..#     tramo 2: liana a la derecha
#......vv..#
#..pppp.vv.#    <- horno con suelo p (pisotón: nicho con esquirla)
#......vv..#
#.vv....m..#     tramo 1
1.vv.......#
###########
```

- **Lo propio:** encadenar liana → salto → seta. Ninguna otra chimenea mezcla las dos.
- **Momento:** a mitad de subida, el cuadro enseña los tres hornos uno encima de otro con su resplandor ámbar en
  escalera, y arriba el primer reflejo de la Fragua.

### P2. K6 Torre del viento → "La torre sin escalera" (alta · coste bajo-medio) — HECHO (§ 5)

- **Idea:** la sala que da TREPAR **enseña a trepar paredes**: se baja por una liana que se acaba, se coge el poder
  abajo y la vuelta es la primera subida entre paredes.
- **Conexiones:** 1 → K5.2 (arriba izquierda), 2 → K7.1 (abajo derecha, tras la costra `cc`). `gives` TREPAR.
- **Forma:** la liana baja solo la mitad de la torre y termina en un rellano (no en el aire: lint). Desde ahí se cae
  a la planta baja, donde está el altar `K`. La salida a K7 sigue abajo (no hace falta TREPAR para seguir), pero
  **volver a K5** pide subir saltando entre las dos paredes de un hueco de escalera de 4 de ancho: el primer examen,
  corto y sin daño (abajo hay suelo, no espinas). Arriba del hueco, un nicho con una esquirla solo para quien ya sabe
  trepar.

```
#....1...........#
#....vv..........#   liana: solo la mitad de arriba
#....vv....#######
#....vv....#....##
#....vv....#....##  <- hueco de escalera (4 de ancho): se sube con TREPAR
#########..#....##
#..........#....##
#..........#....##
#...K...........cc2
##################
```

- **Lo propio:** es la única sala donde el jugador baja sin poder subir y el poder le devuelve el camino.
- **Momento:** el altar abajo en un haz de luz de una saetera; al cogerlo, la cámara deja ver las dos paredes del hueco
  hasta arriba, con la luz del atardecer al fondo.
- **Verificar:** que sin TREPAR el jugador nunca quede encerrado (el altar está en la misma planta que la salida).

### P3. K8 Ascensor bajo → "El ascensor de contrapeso" (alta · coste bajo) — HECHO con raíz seca `p` (§ 5)

- **Idea:** el ascensor de la ermita está roto y el gólem **es el contrapeso**: baja rompiendo con su peso los
  descansillos de madera podrida.
- **Conexiones:** 1 → K7.2 (arriba), 2 → R9.2 (abajo, tejado del Último Centinela).
- **Forma:** cuatro losas `M` (ceden a un golpe purificador desde arriba: ya existen) apiladas en el hueco, cada una
  sobre una cámara distinta: una con un draco `W` que entra por una saetera, una con la jaula del ascensor caída
  (repisa en diagonal), una con una esquirla a un lado (hay que salir del hueco, saltando, antes de romper la
  siguiente). La liana se reduce a un trozo para volver de la última cámara a la penúltima.
- **Lo propio:** bajar **a golpes**, cámara a cámara; ninguna otra sala usa la losa en serie.
- **Momento:** al romper la última losa se ve, por primera vez, el tejado de las Ruinas y la cabeza del Centinela
  debajo.
- **Nota:** la losa es de un solo sentido; la vuelta R9 → K7 sigue existiendo por el tramo de liana y por las cámaras
  ya abiertas (comprobar con el validador).

### P4. H2 El Pozo → "Caída por el corte de las Ruinas" (alta · coste medio) — HECHO (§ 5.2)

- **Idea:** la caída al Núcleo atraviesa las Ruinas por dentro (la nota ya lo dice): que se **vea**.
- **Conexiones:** 1 → H1.2 (arriba), 2 → N1.1 (abajo). Solo se baja (R3).
- **Forma:** en lugar de 11 repisas iguales, cinco "pisos": (1) brocal con un murciélago `s`; (2) una losa `M` a mitad
  de un piso que se rompe con el peso; (3) un tramo con ventanas laterales (decor `vista`) que enseñan salas ya
  visitadas de las Ruinas (la calle de R2, el templo de R4); (4) un estrechamiento con raíces profundas `D`
  ya limpias que hay que esquivar en caída; (5) los últimos 30 m sin repisas, en caída libre hacia la luz roja.
- **Lo propio:** es la única caída larga con historia: el jugador ve el mundo que ha recorrido mientras cae.
- **Momento:** las ventanas del piso 3 con la calle de las Ruinas al otro lado; la luz va de ámbar a rojo al bajar.

### P5. K3 Cornisa alta → "La cornisa que se desmorona" (alta · coste bajo; versión con viento: alto) — HECHO (§ 5.1)

- **Idea:** la cornisa más larga deja de ser un llano: es un **acantilado roto en dos alturas** y el gólem decide
  por dónde ir; su peso rompe los tramos de raíz seca.
- **Conexiones:** 1 → K2.2, 2 → K4.1 (los dos a la misma altura que hoy).
- **Forma:** ruta alta (rocas, el draco `W` encima, una seta `m` para cruzar un hueco) y ruta baja (pegada a la pared,
  con salientes `p`: el PISOTON los rompe y abre un atajo hacia abajo). Dos huecos de vacío reales (caer devuelve al
  último suelo firme, como el agua sin AGUA), no espinas. La cometa del pueblo (mundo-vivo, nº 13) en el árbol del
  segundo hueco.

```
1......W.............................................2
1...####...m....####............######...........#####
######..####....####..pp....pp..######......pp...#####
######..........................................######
#####################.......###########.......########   <- vacío: devuelve al último suelo
```

- **Lo propio:** elegir altura en un sitio abierto, y el suelo que cede con el peso.
- **Momento:** en el centro, los dos huecos dejan ver el valle entero (Bosque y Lagos muy abajo) con el atardecer.
- **Versión alta (R1):** ráfagas de viento de izquierda a derecha que empujan al gólem en el aire y no en el suelo
  (el gólem pesa: solo le mueve el viento cuando salta). Daría identidad a toda La Cornisa; necesita game-designer.

### P6. F4 Cinta de piedra → "La cinta y los moldes" (alta · coste bajo; cinta móvil: alto) — HECHO (§ 5.1)

- **Idea:** el pasillo es la cinta que llevaba bloques a la Fragua: hay que **ir por debajo de la cinta** en tramos.
- **Conexiones:** 1 → F3.2, 2 → F6.1 (jefe). Antes de CARGA (la da F6): unas raíces profundas `D` en la cinta son la
  promesa que se abre a la vuelta.
- **Forma:** dos carriles. Arriba la cinta (suelo con dos escorias `x`), abajo un foso de servicio más bajo y oscuro.
  Tres tramos de cinta tienen suelo `p` (PISOTON baja al foso) y del foso se vuelve a subir por setas. Un tramo de
  la cinta está tapado por `D`: con CARGA, a la vuelta, se abre un nicho con una veta o esquirla.
- **Lo propio:** cambiar de carril rompiendo el suelo; la tensión de las escorias que saltan desde arriba al foso.
- **Momento:** justo antes de la puerta del Capataz, la cinta pasa bajo un molde gigante colgado con la silueta del
  gólem.
- **Versión alta:** cinta que mueve al gólem hacia la izquierda; el peso le deja frenar plantado.

### P7. S5 Puente de raíz → "El puente que no aguanta" (alta · coste bajo) — HECHO (§ 5.1)

- **Idea:** la raíz-puente cede bajo el gólem: hay tramos podridos que se rompen y abajo están las espinas.
- **Conexiones:** 1 → S3.2 (izquierda), 2 → S6.1 (derecha).
- **Forma:** el puente actual (fila 6) con tres tramos `p` y un tramo roto de verdad. Caer a las espinas hace daño;
  con PISOTON se puede **rebotar sobre las espinas** (`pisoton.md`) por debajo del puente hasta un nicho bajo la raíz
  con una esquirla. Arriba, el camino seguro: dos lianas cortas que cuelgan de raíces del techo sobre el tramo roto.
- **Sin pogo antes del PISOTON:** la ruta de pogo es solo opcional y la de arriba no lo necesita (decisión R4).
- **Lo propio:** el único sitio donde las espinas son un camino, no un castigo.
- **Momento:** la raíz cruza un vacío ancho iluminado desde abajo por las setas verdes de la Sima; al romperse un
  tramo, caen trozos a la luz.

### P8. M2 Galería larga → "El sifón" (alta · coste bajo) — HECHO (§ 5.1)

- **Idea:** la galería inundada se convierte en un **sifón en U repetido de forma distinta**: bolsas de aire a alturas
  distintas, una corriente que empuja hacia atrás y un tramo donde hay que bajar al fondo.
- **Conexiones:** 1 → M1.2, 2 → M3.1 (El Ahogado). Pide AGUA como hoy.
- **Forma:** 140 columnas en cuatro tramos: (1) bolsa de aire alta, (2) bajada a un fondo de 14 filas con una
  corriente `<` y su columna de calma al lado (LD4), (3) un tramo de techo bajo con anguilas `y` en sus agujeros,
  (4) una subida hacia la reja del Ahogado, donde se ve su sombra bajo la rejilla.
- **Lo propio:** el ritmo respiración/inmersión; la corriente en contra obliga a buscar la columna tranquila.
- **Momento:** el tramo 4: el agua se aclara y, al fondo, la silueta del Ahogado inmóvil, antes de la arena.

### P9. R6 Plaza (y R1) → "La plaza de los balcones" (media-alta · coste medio) — HECHO (§ 5.2)

- **Idea:** separar R6 de R1: la Plaza es un sitio **con alturas** (fuente, soportales, balcones) y los dos centinelas
  se vencen usando esa altura para caerles por detrás (su frente devuelve los golpes).
- **Conexiones:** 1 → R4.3 (con CARGA, como hoy), 2 → R8.1 (persiana `FF`, FUERZA). R1 se queda como "puertas".
- **Forma:** suelo con la fuente en el centro (un hueco con agua turbia `w` o limpia), dos balcones a 4 filas de altura
  unidos por un arco, una seta en la fuente para subir. Un centinela patrulla bajo cada balcón. La persiana `FF` del
  taller se queda, pero en un pórtico elevado, no de suelo a techo.
- **Lo propio:** combate con altura; el peso del gólem al caer desde el balcón como forma de atacar por la espalda.
- **Momento:** la fuente seca en el centro con la estatua de un gólem pequeño; luz turquesa de runas en los balcones.

### P10. F6 El Capataz y N2 Sombra del núcleo → arenas con forma (media-alta · coste medio)

- **Idea:** cada arena tiene **una pieza** que la pelea usa.
  - **F6:** dos crisoles a los lados que se llenan y se vacían (zonas de suelo que queman a ritmo fijo), y una pasarela
    alta en el centro. El Capataz empuja al gólem hacia los crisoles; el peso del gólem (no se le puede empujar
    plantado) es la respuesta.
  - **N2:** el suelo es el propio núcleo: tres losas `M` en el centro que la Sombra rompe en la fase 2 y dejan un foso
    (la fase 3 se pelea en dos orillas). Así la sala cambia con las fases ya existentes.
- **Conexiones:** sin cambios (F6: 1 → F4.2, 2 → F5.1, da CARGA; N2: 1 → N1.2, 2 → N3.1).
- **Coste:** la geometría es barata; que el jefe use la pieza pide tocar su comportamiento (gameplay-programmer,
  `docs/enemigos.md`).
- **Momento:** N2, fase 3: el suelo roto deja ver el resplandor rojo del núcleo debajo de los dos.

### P11. S3 Grieta del eco → "La grieta que canta" (alta · coste bajo) — HECHO (§ 5.2)

- **Idea:** el pozo de setas deja de ser 11 escalones iguales: tres tramos con tres reglas distintas.
- **Conexiones:** 1 → S2.2 (arriba izquierda), 2 → S5.1 y 3 → S4.1 (abajo). Subir pide SETAS; bajar no.
- **Forma:** (1) abajo, setas en zigzag como hoy pero solo 3; (2) en medio, una seta en el fondo de una repisa en
  voladizo, que lanza a una pared de liana corta, y de la liana a otra seta (cadena seta → liana → seta); (3) arriba,
  un estrechamiento con dos murciélagos `s` bajo el techo que despiertan al pasar: subir rápido. Un nicho lateral a
  media altura con un eco (decor `mural`) del pueblo.
- **Lo propio:** subir con ritmo cambiante en vez de repetir el mismo salto.
- **Momento:** el tramo 2 se ve entero: la seta, la liana y la siguiente seta iluminadas en verde en diagonal.

### Otras de la lista (si sobra tiempo)

- **F8 Pozo de escoria** — HECHO como "Embudo de escoria" (§ 5). (1 → F7.2, 2 → L3.7): tres tramos cortos de liana desplazados (como P1, pero bajando) y un
  hueco que asoma al techo de L3, con el nodo alto `n` visto desde arriba. Coste bajo.
- **F9 Respiradero** (1 → F5.2, 2 → K4.3, solo se baja): pozo con cadenas y moldes rotos colgando; caída con dos losas
  `M` y una cámara de moldes a media altura. Coste bajo.
- **L11 / L12:** HECHO (§ 5.2). Dejar de ser copias: L11 Remanso con una poza baja y luz de agua en el techo; L12 Antesala alta y
  estrecha, con la serpiente de cristal tallada en la pared (anuncia el jefe). Coste bajo.
- **F1 / F7:** F7 con montones de escoria a distintas alturas (suelo irregular) y una escoria viva que salta entre
  ellos. Coste bajo.
- **K1 / K5:** tras P5, aplicar a K1 una sola idea (un puente de piedra roto con seta) y a K5 el sello `Q` bien
  enmarcado al final de una subida (que el brocal sea el punto más alto, no otro llano).

## 3. Salas nuevas opcionales (variedad)

| # | Sala | Dónde encaja | Llave | Qué es | Por qué da variedad |
|---|---|---|---|---|---|
| N1 | **El asiento del gigante** (vista) | Arriba de K3, por una repisa alta con seta | SETAS | Una roca con forma de asiento al borde del acantilado; el gólem se sienta (pulsar abajo) y la cámara se abre y enseña el mundo entero: Grieta, Bosque, Lagos, el humo de los Hornos, el Pozo. Sin enemigos ni premio. | Una pausa de contemplación en la zona más abierta; refuerza el mundo continuo. |
| N2 | **Nido de espinas** (secreto) | Bajo S5, por el nicho de P7 | PISOTON | Cámara de espinas donde se cruza solo rebotando con el pisotón, cada rebote más alto; al final, una veta. | El primer "reto de habilidad" del pisotón, opcional y después de tenerlo. |
| N3 | **El molde vacío** (historia) | Detrás de las raíces `D` de F5 (ya está la nota: "el molde de donde salió está tapado") | CARGA | Una sala pequeña con el molde exacto del gólem en el suelo; al tumbarse en él, se oye el latido del prólogo. Una esquirla de memoria. | Un momento narrativo sin texto, con el latido como eco del prólogo. |
| N4 | **La ventana del lago** (vista) — HECHA como L14 (§ 5.4) | Bolsa de aire bajo L5 Fondo del lago | AGUA | Una cámara de aire con una ventana de cristal grueso: se ve, por fuera, a la serpiente pasar (antes de vencerla) y después el agua limpia con peces. | Una sala que cambia con el estado del mundo; descanso bajo el agua. |
| N5 | **Campanario de las Ruinas** (secreto) | Arriba de R7 Torre, por el techo | TREPAR + LANZAR | La campana del pueblo, corrupta: con una piedra lanzada desde abajo suena y abre el nodo `n`; desde arriba se ve el pozo H2 de lado. | Usa LANZAR fuera del camino y da un objetivo a la torre lisa. |

## 4. Prioridad (impacto/coste)

| Orden | Sala(s) | Impacto | Coste | Motivo |
|---|---|---|---|---|
| 1 | F2, K8, F8 (P1, P3, F8) | alto | bajo | Tres clones de la misma plantilla en el camino crítico; solo letras existentes. |
| 2 | K6 (P2) | alto | bajo-medio | La sala del poder debe enseñar el poder. |
| 3 | K3, S5, F4 (P5, P7, P6) | alto | bajo | Los pasillos planos más largos; versiones sin mecánicas nuevas. |
| 4 | S3, M2 (P11, P8) | alto | bajo | Repetición literal (S3) y nado plano (M2) antes de un jefe. |
| 5 | H2 (P4) | alto | medio | Es el descenso final: el momento más visto del juego. |
| 6 | R6, L11/L12 (P9) | medio | bajo-medio | Clones dentro de la misma zona. |
| 7 | F6, N2 (P10) | alto | medio-alto | Necesita tocar a los jefes. |
| 8 | Salas nuevas N1–N5 | medio | medio | Después de quitar la repetición. |
| 9 | Viento de Cornisa, cinta, losas que se hunden | alto | alto | Mecánicas nuevas: game-designer primero (R1). |

## Propuesta de tanda

1. **Tanda A (pozos, coste bajo) — HECHA (§ 5):** F2 → "El tiro de la fragua", K8 → "El ascensor de contrapeso", F8 en tramos,
   K6 → "La torre sin escalera". Validar con `mundo_recorrido.py` y el lint; pase en juego de Hornos y Cornisa.
2. **Tanda B (pasillos, coste bajo) — HECHA (§ 5.1):** K3 → "La cornisa que se desmorona", S5 → "El puente que no aguanta" (tras
   resolver R4), F4 → "La cinta y los moldes", M2 → "El sifón".
3. **Tanda C — HECHA (§ 5.2):** S3 → "La grieta que canta", H2 → "Caída por el corte de las Ruinas", R6 → "La plaza de
   los balcones" y los descansos L11/L12.
4. **Tanda D:** arenas de F6 y N2 con su programador; salas nuevas N1–N5; mecánicas nuevas si se aprueban.

## 5. Tanda A hecha (2026-12-05)

Rama `salas-originales-a`. Solo letras del DSL que ya existen (R1); mismas medidas, mismas puertas (id, destino, lado y
celdas: no se movió ninguna, R2), mismo `mapxy`, mismo `gives`. Generadores: `tools/design/salas_hornos.py` (F2, F8) y
`tools/design/salas_cornisa.py` (K6, K8), dibujadas con `sketch()` (`salas_forma.py`). Lint de salas en verde,
`grafo.py` sin trampas. Capturas antes | después en `production/qa/evidence/salas-originales-a/`.

| Sala | Ahora | Qué cambia en el juego |
|---|---|---|
| **F2 El tiro de la fragua** | Tiro en zigzag por tres hornos apagados: cadena a la derecha → salto desde la cadena a la boca del horno → seta del hogar que lanza al tramo siguiente, al otro lado; dos veces, y un último salto desde la cadena de arriba a la corona del horno alto, junto a la puerta. Escoria en el techo del primer horno. | Subir pide encadenar liana → salto → seta (sin SETAS no se sube; las dos setas tienen uso, lint `seta-sin-uso`). Bajar: las bocas de los hornos son los rellanos. |
| **F8 Embudo de escoria** | Tres montones de escoria en zigzag; tres cadenas cortas, cada una colgada bajo el montón de arriba y pasando por el hueco del de abajo. Escoria viva en el montón del medio. | Bajando, cada montón deja caer al siguiente; subiendo desde L3, cadena → salto lateral al montón → cadena. Distinta de F2: sin setas, se camina y se cae. |
| **K6 La torre sin escalera** | La hiedra baja solo hasta un rellano a media torre (fila 45); debajo, mampostería con el hueco de la escalera (4 de ancho entre la mampostería y la pared, y abierto a la planta baja en su último tramo) hasta el dintel del ascensor; la reliquia en la planta baja, junto a la puerta del ascensor (costra). Dos peldaños rotos de la escalera en la pared derecha. | Se baja cayendo por el hueco. **Sin TREPAR no se vuelve a K5**; la reliquia y la salida a K7 están en la misma planta (nadie queda encerrado). La vuelta es la primera subida entre paredes, ~19 filas, con suelo debajo. |
| **K8 El ascensor de contrapeso** | Tres descansillos de raíz seca `p` sobre cuatro cámaras (un draco en la 2.ª, la jaula caída como montón inclinado en la 3.ª, el agujero sobre el tejado de R9 en la 4.ª). Al lado, el canal del contrapeso con su cadena, de la cámara de abajo a un alféizar junto a la puerta. | Bajar a pisotones, cámara a cámara (cada descansillo queda roto). El canal es la subida desde R9 (atajo de vuelta, sin tener que haber bajado antes) y una bajada lenta para quien no pisotea. |

**Comprobado en el juego** (`tools/qa/recorrido-mundo.sh hornos cornisa ruinas`, piloto en juego, oculto y sin
sonido): F2 se sube de F1 a F3 (25 s), K6 se baja de K5 a K7, F8 se entra desde F7; K8 se baja de K7 a R9 a pisotones,
descansillo a descansillo (6 s; tramo de las Ruinas 14/14 sin atascos). Tres ajustes salidos del piloto: en F2 los bordes de los
hornos quedan a 2 celdas de la cadena (el salto de 6 desde la liana fallaba en el juego aunque el validador lo daba
por bueno) y en K8 el primer descansillo tiene una losa de piedra bajo el hueco de bajada (el piloto leía la caída
sobre raíz seca como "ábrela desde arriba"), y en el propio piloto (`NavPilot.Blocked`, `Assets/Nucleo/Scripts/Movement/NavPilot.cs`):
la raíz seca solo cuenta como "hay que abrirla" si está justo bajo los pies y el camino baja por ella; antes
también contaba la que había bajo el punto de llegada de un salto, y el piloto pisoteaba la roca 19 veces. **No comprobado en el juego:** la subida de K6 con TREPAR, la subida de
K8 por el canal desde R9 y la subida de F8 desde L3 (el validador las da por buenas; el piloto no las recorre).

**Desviaciones respecto a la propuesta (anotadas, decididas por recomendación):**

- **K8 usa raíz seca `p` (PISOTON), no la losa `M`.** Todas las `M` del juego comparten una sola bandera
  (`MechanismEntity.SharedId = "mech:G2-G8"`, `RoomEntities.cs`): en K8 ya estarían abiertas al llegar (la de G8 se
  abre antes) y no se podrían romper en serie. La raíz seca es la misma idea ("descansillos podridos que ceden con el
  peso"), tiene bandera propia por tramo y queda rota. Usar `M` en serie pediría tocar `MechanismEntity` (fuera de R1).
- **Sin esquirlas nuevas.** P1, P2 y P3 proponían nichos con una esquirla; una esquirla es un altar `K` con
  `FRAGMENTO`, y añadir una cambia el total de coleccionables (inventario, logros, economía). Queda para decidir con
  game-designer; las salas no tienen nichos vacíos.
- **F2 sin el horno de suelo `p`.** Sin premio debajo, el hueco del pisotón no tenía propósito; F2 se queda con la
  cadena liana → salto → seta, que es lo propio de la sala.
- **Mapa del grafo:** la arista K5–K6 pasa a dos de un sentido (`design/mapa/grafo.json`): K5 → K6 sin llave, K6 → K5
  con TREPAR (la da K6). `salas_cornisa.py` comprueba que sin TREPAR la torre no se sube, que desde el ascensor se
  llega a la reliquia y que desde R9 se sube por el canal del contrapeso.
- Nombres nuevos de sala en el mapa: "El tiro de la fragua", "Embudo de escoria", "La torre sin escalera", "El ascensor
  de contrapeso".

## 5.1 Tanda B hecha (2026-12-05)

Rama `salas-originales-b`. Solo letras del DSL que ya existen (R1): sin viento ni cinta móvil. Mismos id, destino y lado
de cada puerta (R2), mismo `mapxy`, mismo ancho, mismo `gives`; las cuatro salas son **más altas** (18–20 filas en vez de
8–10: siguen ocupando una celda de alto en el mapa del mundo, `CELL_H` = 22) y sus puertas bajan unas filas dentro de su
lado para dejar sitio a la segunda altura. Generadores: `salas_cornisa.py` (K3), `salas_sima.py` (S5),
`salas_hornos.py` (F4), `salas_aguas.py` (M2). Lint de salas en verde, `grafo.py` sin trampas, `mundo_recorrido.py`
llega a las 83 salas y al final. Capturas antes | después en `production/qa/evidence/salas-originales-b/`
(manifiesto `tools/qa/galeria-salas-originales-b.txt`).

| Sala | Ahora | Qué cambia en el juego |
|---|---|---|
| **K3 La cornisa que se desmorona** | Dos alturas. Arriba, el borde roto al aire: losas de cornisa sobre huecos cortos, un risco (cortado hacia K2, en pedrera hacia K4) que se sube con una seta y sobre el que caza el draco, un mojón del pueblo de piedra y **la ventana**: 14 m donde se cayó la cornisa y se ve el valle. Debajo, pegado a la pared, un camino bajo al abrigo (3 m de alto) con un contrafuerte que lo corta; un escarabajo en el fondo de la ventana. | Elegir altura: arriba se va rápido pero al descubierto (draco, seta del risco); abajo, al abrigo. Se baja pisoteando uno de los tres tramos de raíz seca del borde (3 de ancho: rotos, se saltan) o cayendo por la ventana; se vuelve arriba por la seta del primer hueco y por una seta a cada lado de la ventana. De K4 a K2 hace falta el Pisotón o la pedrera del risco (se tiene siempre al llegar). Se distingue de K1/K5: ya no hay suelo ondulado plano ni bloques cada 30 columnas. |
| **S5 El puente que no aguanta** | La raíz-puente con tres tramos podridos (raíz seca `p`, 3 de ancho) y un tramo roto de verdad de 8 m, que se cruza saltando entre dos raíces que cuelgan de la bóveda hasta el foso (cada una a una celda de su borde del puente). Debajo, el foso de espinas con cuatro nudos de raíz sin espinas: uno bajo cada tramo podrido y otro al pie de las dos raíces. Un murciélago de raíz en la bóveda, una larva en el puente. | Lo seguro es arriba (puente + dos raíces, sin pisotón). Pisotear un tramo podrido baja al foso: con el Pisotón se rebota sobre las espinas (pogo, `pisoton.md` 3.4) de nudo en nudo hasta las raíces, que suben al puente. **R4 comprobado:** sin el Pisotón no se llega a La Sima (el recorrido del mundo sin PISOTON no alcanza ni B4 ni B13), y aun así el pogo es solo un camino opcional; sin él, el foso se cruza pisando espinas (daño, nunca encierro). |
| **F4 La cinta y los moldes** | Dos carriles: la cinta arriba y el foso de servicio debajo, oscuro, de la prensa al final. Una prensa de moldes ha bajado sobre la cinta y la cierra. Tres cadenas de servicio cuelgan de la bóveda por trampillas de la cinta hasta el foso. Raíz seca al pie de la prensa, a cada lado. Más allá, la cinta rota sobre el foso y, junto a la puerta del Capataz, el gran molde colgado bajo. Escorias en la cinta y dos en el foso. | La prensa obliga a cambiar de carril: bajar por la cadena 1 (o, con el Pisotón, por la raíz seca al pie de la prensa: el atajo), pasar por debajo y subir por la cadena 2; a la vuelta, al revés. El hueco de la cinta rota se salta o se baja al foso y se sube por la cadena 3. Sin las raíces profundas `D` de la propuesta (no había nada que abrir detrás sin añadir coleccionables). |
| **M2 El sifón** | Galería en U repetida: (1) bolsa de aire alta junto a la charca de M1; (2) el techo baja bajo el agua y la galería cae a una cámara honda con una corriente `<` en el fondo que empuja hacia la charca (agua quieta encima, LD4) y una bolsa pequeña en el techo con una medusa; (3) túnel bajo con dos anguilas en sus agujeros (techo y suelo) y un estrechamiento; (4) subida en escalones a la última bolsa y al reborde junto a la reja del Ahogado. | Ritmo de bolsa / inmersión en vez de nado plano: la corriente del fondo empuja hacia atrás y hay que nadar por arriba; el túnel obliga a pasar entre las dos anguilas. Se sigue entrando con AGUA (como antes). |

**Desviaciones respecto a la propuesta (anotadas, decididas por recomendación):**

- **Sin coleccionables nuevos** (como en la tanda A): ni la esquirla del nicho de S5 ni la veta tras las `D` de F4. La
  ruta de pogo de S5 lleva de vuelta al puente, no a un nicho.
- **Sin huecos "de vacío"** en K3: no existe una caída que devuelva al último suelo (solo el agua sin AGUA); los huecos
  caen al camino bajo, que es la segunda altura.
- **Sin la cometa de K3** (mundo-vivo nº 13): los rastros de la parte B aún no tienen objeto en el juego
  (`CampGrowth.cs`), solo su línea de diálogo.
- **F4 sin setas**: el foso se sube por cadenas de servicio (una seta en el fondo de un hueco de la cinta relanzaría
  al que cae por él, y F2 ya es la sala de las setas de los Hornos).
- **Lint aceptado en K3** (`seta-sin-uso`, seta del primer hueco): es la salida del camino bajo; sin ella se llega a
  las mismas celdas pero no se vuelve, y el lint solo mira las celdas.
- Nombres nuevos en el mapa (`grafo.json`) y en `loc/en.json`: "La cornisa que se desmorona" / The Crumbling Ledge,
  "El puente que no aguanta" / The Bridge That Gives Way, "La cinta y los moldes" / The Belt and the Moulds, "El
  sifón" / The Siphon. (Los nombres en inglés de la tanda A siguen sin cambiar en `loc/en.json`.)

**Comprobado en el juego** (`tools/qa/recorrido-mundo.sh aguas hornos sima cornisa`, piloto en juego, oculto y sin
sonido, invulnerable): M2 se cruza en los dos sentidos (M1 → M3 en 29 s, M3 → M1 en 30 s), F4 en los dos (26 s cada
uno; hacia el Capataz pisoteando la raíz seca al pie de la prensa y subiendo por la cadena 2, de vuelta por
las cadenas), S5 en los dos (24 s) y K3 de K2 a K4 (42 s; el piloto solo la recorre en ese sentido).
Ajuste salido del piloto: en S5 el piloto caía al foso al saltar del puente a la raíz (de S6 hacia S3) y se quedaba
rebotando en las espinas; el tramo roto se acortó (8 m en vez de 11), cada raíz quedó a una celda de su borde y las dos
bajan hasta un nudo sin espinas en el foso. Con eso el piloto, si falla el salto, cae al nudo, sube por la primera raíz
y sigue (S5 OK en los dos sentidos). La parada del piloto en B1 (Bosque, tramo de vuelta de La Sima) es de una sala que
esta tanda no toca. **No comprobado en el juego:** K3 de K4 a K2 (con el pisotón o la pedrera del risco), la ruta baja
de K3, la ruta de pogo de S5 y la raíz seca del lado derecho de la prensa de F4 (el validador los da por buenos; el piloto no los recorre);
el salto de la cinta rota de F4 se ha visto solo en el modelo.

## 5.2 Tanda C hecha (2026-12-05)

Rama `salas-originales-c`. Solo letras del DSL que ya existen (R1); mismos id, destino y lado de cada puerta (R2), mismo
`mapxy`, mismo ancho, mismo `gives`; H2 sigue siendo de bajada (R3). Puertas movidas dentro de su lado (misma celda del
mapa del mundo): S3.1 baja de las filas 3-5 a 9-11, R6.2 sube de 15-17 a 11-13 (el pórtico), L12.1 baja al pie y L12.2
queda arriba. L11 (18×13) y L12 (18×26) son más altas, R6 pasa de 20 a 22 filas: siguen en una celda de alto. Generadores:
`salas_sima.py` (S3), `salas_pozo.py` (H2), `salas_ruinas.py` (R6), `salas_lagos.py` (L11, L12), con `sketch()` donde la
forma va dibujada. Lint en verde, `grafo.py` sin trampas, `mundo_recorrido.py` llega a todas las salas y al final.
Capturas antes | después en `production/qa/evidence/salas-originales-c/` (manifiesto
`tools/qa/galeria-salas-originales-c.txt`).

| Sala | Ahora | Qué cambia en el juego |
|---|---|---|
| **S3 La grieta que canta** | Tres tramos. Abajo, tres setas en zigzag (suelo, repisa derecha, repisa izquierda). En medio, un voladizo con una seta al fondo, contra la pared, que lanza a una pared corta de raíces; de las raíces se salta abajo a otra seta, junto a un hueco con una piedra de glifos (decor `mural`). Arriba, la garganta: 5 m de ancho entre dos masas de roca, tres setas seguidas en muescas alternas y, a la salida, dos murciélagos de raíz bajo la bóveda. | Subir ya no es repetir el mismo salto: zigzag, luego seta → raíces → seta (las raíces acaban fuera del salto desde el voladizo: solo su seta llega), luego tres rebotes sin parar con los murciélagos despertando. Bajar sigue sin pedir SETAS (se cae de repisa en repisa). |
| **H2 Caída por el corte de las Ruinas** | Cinco pisos. (1) El brocal: dos rellanos rotos que llevan la caída a un lado y a otro, un murciélago bajo el primero. (2) La tarima de los constructores: raíz seca de pared a pared, con piedra donde se cae (el piloto pisa la piedra y pisotea la raíz). (3) El pueblo por dentro: una galería con una piedra de glifos en medio y ventanas a los dos lados (decor `ventanas`), y debajo dos balcones con más ventanas y el paso entre ellos. (4) La garganta: cuatro dientes de roca de paredes alternas (un murciélago bajo el segundo). (5) Los últimos 30 m sin nada hasta el agujero del Núcleo. | El descenso tiene ritmo: caer, andar, pisotear, mirar, sortear y caer del todo. Se baja siempre (todo lleva abajo); con TREPAR, como antes, se podría volver a subir por las paredes. |
| **R6 La plaza de los balcones** | La fuente en medio (agua limpia y honda, una seta sumergida que lanza entre los dos balcones), una escalera de bloques caídos al balcón izquierdo, dos balcones 4 m sobre el suelo abiertos sobre la fuente, un centinela bajo cada uno y la persiana del taller (FUERZA) en un pórtico alto al final del balcón derecho. Piedra de glifos en el balcón izquierdo. | Pelea con altura: el centinela devuelve los golpes de frente, y desde el balcón se le cae por detrás. La salida al taller pide subir (escalera o seta de la fuente). Ya no es la sala de R1 otra vez. |
| **L11 Remanso** | Cueva baja sobre una poza quieta, un escalón por debajo de la orilla, con una piedra en medio; el altar en la orilla, junto al túnel de B11. | Dos saltos cortos sobre el agua (caer solo devuelve a la orilla, LD1: la regla del agua de la zona, sin daño). Sin enemigos ni espinas (sala de descanso). |
| **L12 Antesala** | Alta y estrecha: el altar al pie, una raíz que cuelga de la bóveda hasta el suelo, una repisa con una piedra de glifos a media altura y la puerta de la Serpiente arriba, en su umbral. | Se sube por la raíz a la arena; de vuelta, la caída lleva al altar. Sin enemigos ni espinas (sala de descanso). |

**Comprobado en el juego** (`tools/qa/recorrido-mundo.sh sima pozo ruinas lagos`, piloto en juego, oculto y sin
sonido, invulnerable; 55 salas OK y una parada en B1, la misma de la tanda B, sala que esta tanda no toca): S3 de abajo a
abajo (S5 ↔ S4, 2-3 s), R6 de R8 a R4 (14 s), L11 (3 s), L12 de L7 a la Serpiente (7,5 s). Con dos tramos a medida
(`recorrido_mundo_plan.py` no los recorre): **S3 subiendo** de S5 a S2 (25 s, un golpe, de los murciélagos de la
garganta) y **H2 de arriba abajo** de H1 a N1 (21 s, pisoteando la tarima). Ajuste salido de las capturas: la galería de
H2 estaba dibujada al revés (hueco en medio y repisas en las paredes: se caía de la tarima a los balcones sin pisarla) y
la raíz de L12 colgaba de un nudo de roca suelto en el aire; las dos corregidas y vueltas a ver.
**No comprobado en el juego:** la seta de la fuente de R6 (el piloto va por los balcones y la escalera), caer sobre un
centinela desde el balcón, la vuelta de L12 de la arena al altar y la caída de la poza de L11 (el validador las da por
buenas).

**Desviaciones respecto a la propuesta (anotadas, decididas por recomendación):**

- **H2 sin losa `M`**: todas las `M` comparten bandera y ya están abiertas al llegar (como K8, § 5); la tarima es de raíz
  seca `p`. Sin raíces profundas `D` en la garganta (con CARGA serían un muro que se rompe, no algo que se esquiva):
  dientes de roca. Las "ventanas a las Ruinas" son el decor `ventanas` (rendijas de luz en la pared del fondo) y una
  piedra de glifos; ver la calle de R2 o el templo de R4 por ellas pediría arte nuevo. La luz no pasa de ámbar a rojo
  al bajar (una sala tiene una sola luz; sería código nuevo).
- **R6 sin estatua** en la fuente (no hay decor de estatua) y con agua limpia (`~`): la seta sumergida necesita agua
  para lanzar a la altura de los balcones. Lint aceptado (`seta-sin-uso`): la escalera llega a las mismas celdas; la
  seta es el atajo desde el suelo.
- **L12 sin la serpiente tallada**: el decor `mural` es la piedra de glifos del pueblo (la serpiente en la fuente está
  en el mural de L6). Tallarla pediría arte nuevo.
- **S3 sin coleccionables nuevos** (como en las tandas A y B): el hueco bajo la garganta tiene la piedra de glifos.
- Nombres nuevos en el mapa (`grafo.json`; R6 figuraba ahí aún como "Forja") y en `loc/en.json`: "La grieta que canta" /
  The Singing Crack, "Caída por el corte de las Ruinas" / The Fall Through the Ruins, "La plaza de los balcones" / The
  Square of Balconies; y los de la tanda A que faltaban: The Forge Flue (F2), Slag Funnel (F8), The Tower Without Stairs
  (K6), The Counterweight Lift (K8). L11 y L12 conservan nombre.

## 5.3 Tanda D hecha (2026-12-05)

Rama `salas-originales-d`. P10 (las dos arenas con forma) y dos de las salas nuevas opcionales de § 3. Solo letras del
DSL que ya existen (R1): lo que no existe como letra (crisoles a ritmo, losas que se rompen por fase, el asiento) va en
código y datos, leído de la geometría de la sala. Conexiones y `gives` de F6 y N2 sin cambios. Puertas nuevas: K3.3
(techo, sobre el risco) → K9, y F5.3 (derecha, tras las raíces profundas) → F10; las de hoy no se mueven. Lint en verde,
`grafo.py` sin trampas. Capturas en `production/qa/evidence/salas-originales-d/` (manifiesto
`tools/qa/galeria-salas-originales-d.txt`).

| Sala | Ahora | Qué cambia en el juego |
|---|---|---|
| **F6 El Capataz** | Dos crisoles hundidos en el suelo a los lados (1 m) y una pasarela alta en medio colgada de dos cadenas (5 m sobre el suelo). | Los crisoles se llenan de escoria y queman a ritmo fijo y alterno (7 s de ciclo, 1,2 s de aviso, 2,6 s quemando). Ataque nuevo, el **empujón**: el Capataz echa al gólem hacia los crisoles; **plantado** (en el suelo, sin andar) no se mueve y el Capataz rebota y queda aturdido 1,9 s. Él no pisa los crisoles. La pasarela libra la embestida y las ondas, no la escoria. Datos en `capataz.json`; `docs/enemigos.md`. |
| **N2 Sombra del núcleo** | Un foso de 6 × 2 m en el centro bajo tres losas de roca del corazón (las pone `ShadowBoss`). | Al pasar a la fase 3 la Sombra rompe las losas con el rugido y salta a una orilla; abajo, el resplandor rojo del núcleo. La fase 3 es en dos orillas: andando se para en el borde, la embestida cruza, el pisotón nunca cae dentro; el foso quema (1 corazón) y se sale trepando. Vencida, el foso queda abierto y cálido. Datos en `sombra.json`. |
| **K9 El asiento del gigante** (nueva, § 3 N1) | Arriba de K3: una seta en lo alto del risco lanza por una boca del techo a la cima de La Cornisa, con un banco de roca y su respaldo al borde y el mundo abajo (decor `vista`). | Pulsando abajo junto al banco el gólem se sienta y la cámara sube hacia la vista (`RoomDef.seat`, `ZoneGame.Asiento.cs`). Sin enemigos ni premio. |
| **F10 El molde vacío** (nueva, § 3 N3) | Tras las raíces profundas de F5 (CARGA): una casa de fundición con la forma del gólem hundida en el suelo. | Pulsando abajo en el molde el gólem se tumba y suena el latido (`core_heartbeat`, cada 1,6 s). Sin texto ni premio. |

**Desviaciones (anotadas, decididas por recomendación):**

- **Sin losa `M` en N2**: todas comparten bandera (`mech:G2-G8`); la rotura es de `ShadowBoss` por fase. El validador
  ve el foso abierto (el peor caso: se salta o se sale de él).
- **Crisoles y losas leídos de la sala**: los huecos de la fila del suelo de la arena (`Gameplay/ArenaFloor.cs`), sin
  una segunda lista de coordenadas.
- **"Plantado" = en el suelo y sin andar** (stick por debajo de 0,2). Se puede golpear plantado.
- **Ids**: las salas nuevas de § 3 se llaman K9 y F10 (N1–N3 ya son del Núcleo).
- **K9: la cámara sube y se desplaza dentro de la sala**, no se aleja: no hay un encuadre de "mundo entero" que
  reutilizar; lo que se ve es el fondo de cielo de La Cornisa y el decor `vista` (el suelo de atrás que se hunde). Las
  zonas concretas (Grieta, Bosque, Lagos, humo de los Hornos) pedirían arte nuevo de fondo.
- **F10: el latido es `core_heartbeat`** (el del Núcleo, el que suena en las zonas hondas); el prólogo no tiene un
  clip de latido propio (su núcleo late en luz). **No comprobado de oído.**
- **N4 "La ventana del lago" no se hizo en esta tanda** (demasiado cara): se hizo después, en la rama `n4-ventana`
  (§ 5.4).

## 5.4 N4 hecha: L14 La ventana del lago (2026-12-06, rama `n4-ventana`)

Sala opcional nueva de § 3 (N4), con id **L14** (como K9/F10: N1–N3 son del Núcleo). Puerta nueva **L5.4** (derecha,
abajo, un túnel inundado por la antigua pared de cristal), mapa (18, 11) al lado de L5. Grafo y lint en verde.

| Qué | Cómo |
|---|---|
| **La sala** | Una cámara seca de 28 × 17: del túnel de L5 se sube buceando por una poza del suelo (AGUA). Altar de descanso al fondo: es sala de descanso, sin enemigos ni espinas (lint `descanso-con-peligro`). Escena `ventana` (Biomes/lagos.json: sin bandas de fondo, y los ámbar de los peces en la paleta del fondo). |
| **La ventana** | Decor `ventana` (x 14, fila 7, 14 × 6 celdas; `RoomView.Window.cs`): la pared del fondo es sillería en hiladas (`Masonry`, tres rampas de roca de los Lagos) y el marco son sillares grandes: alféizar y dintel de tres piezas, jambas en adarajas, dos parteluces de piedra con basa y capitel, una barra de hierro por vidriera a distinta altura. Cristal grueso tintado (capa multiplicativa), un brillo apagado en dos vidrieras y una grieta en estrella en la tercera. Fuera, el lecho del lago, una roca grande con algas al pie, un cúmulo de cristal y luz que baja de la superficie a la inclinación de la zona. La luz del agua entra: cáusticas en el suelo, las paredes y el gólem delante de la ventana. |
| **Antes de vencer a L8** | El agua oscura y el cristal más tintado. La Serpiente de cristal pasa por fuera cada 8–13 s (la primera a los 2,5 s): el mismo modelo a su tamaño de jefe (`CrystalSerpent.BuildPasser`), sin cerebro ni colisión; el cuerpo sigue a la cabeza por su rastro con su S de siempre (`SerpentBody`), el lomo arriba vaya hacia donde vaya; pasadas alternas izquierda/derecha. El gólem la mira al pasar (interés de enemigo). |
| **Después** (`L8:boss`) | Agua más clara, más luz y cristal menos tintado; nueve peces de vida.json (`pez`, `pez-luz`) nadan a varias profundidades y giran fuera de la vista. El gólem los mira (interés de bicho). |
| **Datos y tests** | `Resources/ventana-lago.json`; reglas en `Gameplay/LakeWindow.cs`; `LakeWindowTests` (cambio de estado por la bandera, pasadas, peces, conexión L5 ↔ L14, sala de descanso sin peligros). |

Vídeos (color, zoom real, Musgo delante de la ventana): `production/qa/evidence/n4-ventana/antes-serpiente.mp4` y
`despues-peces.mp4`.

**Desviaciones:** el "descanso bajo el agua" es el altar de la cámara seca (como L6); la ventana está en la pared del
fondo (se mira hacia dentro de la pantalla), no en la pared lateral donde estaba la antigua pared de cristal de L5.
