# Bosque Hundido (B1–B12) — diseño de zona

> **2026-12-02:** el orden de llaves y la tabla de salas de este documento quedan superados por el rediseño M3
> (`design/zonas/bosque-hundido-m3.md`) y el grafo del juego (`design/mapa/puzzle-del-mundo.md`). Siguen valiendo la
> identidad, el arte, las reglas de `m`, `L` y `n` y la jefa.

> Estado: **propuesta** (2026-12-02), lista para construir. Salas pintadas en `tools/design/salas_bosque.py` →
> `Assets/Nucleo/Data/Zones/bosque.json`; validación en `design/mapa/bosque-validacion.txt`
> (`python3 -I tools/design/salas_bosque.py > design/mapa/bosque-validacion.txt`; `--dump` imprime las cuadrículas).
> Grafo: `design/mapa/grafo.json`. El DSL y el validador están ahora en `tools/design/salas_lib.py`, compartidos con La
> Grieta (su `grieta.json` sale idéntico byte a byte).

## Identidad

Debajo de la cueva de musgo hay un **bosque entero que se hundió**: raíces gigantes que bajan del techo como columnas,
setas del tamaño de árboles, una bóveda de **musgo colgante** que hace de cielo, y una **neblina turquesa** que llena
los huecos. El acento cálido son **flores** (ámbar y melocotón) en las raíces y alrededor de los altares, el mismo calor
del núcleo del gigante. La corrupción magenta se agarra a las setas (las deja grises y mustias) y a las raíces gruesas
(venas profundas).

- **Bajar es descubrir:** lo primero que ve el gigante al caer es una **puerta antigua con glifos de su pueblo** (B1).
- **Lo que vuelve es cómo te mueves:** purificar el Corazón del bosque (B6) revive **todas** las setas a la vez, y el
  claro de setas muertas (B2), que llevabas cruzando toda la zona, se convierte en el camino hacia arriba.
- **Lo que no puedes abrir, se ve:** setas grises por todas partes desde B1; venas profundas en el suelo del árbol hueco
  (B4) y en el techo del nido (B5) antes de tener la carga; un nodo alto inalcanzable en B6 (LANZAR, de los Lagos); una
  poza de agua turbia en B9 (AGUA).

Color dominante: verde musgo profundo y turquesa en la niebla. Acento: flores cálidas. Corrupción: magenta (igual que
en La Grieta). Partículas: esporas que suben despacio (en vez de gotas), luciérnagas cerca de las flores, niebla baja.

## Orden de llaves de la zona

Al caer se tiene PURIFICAR, LIANAS y FUERZA (LEER solo si se habló con el amigo; el bosque no lo exige).

1. B1 → B2 → (embestida) B3 → B4 (descanso) → (costra) B5 → B6: **SETAS**.
2. Vuelta a B2 (B6 → B5 → B4 → B3 → B2); dos rebotes → B7 (copas) → B8: **CARGA** + **MEMORIA_2** (descanso).
3. Vuelta a B4; carga sobre las venas del suelo → B9 → B10, la jefa → salida a los Lagos (L1).
4. Opcionales: B12 (con LEER desde B1: fragmento y atajo a G7, al campamento del amigo); B11 (con LANZAR: fragmento);
   B9 → L9 (con AGUA: atajo con los Lagos).

## Salas

| Sala | Tamaño | Mapa | Qué enseña o pone a prueba | Llaves para cruzarla |
|---|---|---|---|---|
| **B1** Fondo del descenso | 44×26 | (5,7) | Llegada en caída larga desde G12 (sin vuelta por ahí). La primera seta muerta, a la vista. A la izquierda la **puerta antigua** (L). | — (LEER para la izquierda) |
| **B12** Puerta antigua | 34×34 | (4,7) | Pozo con una pared de lianas de 28 m hasta G7 (atajo al campamento del amigo). Repisas fuera de las lianas hasta un **fragmento**. Una pared reforzada arriba impide **bajar** desde G7 antes de vencer al guardián. | LEER (desde B1), LIANAS, FUERZA |
| **B2** Claro de setas muertas | 52×26 | (6,8) | Cruce. Setas grises por todo el suelo; unas lianas cuelgan del hueco de las copas, a 10 m: inalcanzables. A la derecha, raíces reforzadas (**embestida**). Con SETAS: seta del suelo → repisa (5 m) → seta de la repisa → lianas → B7. | FUERZA (→B3), SETAS (→B7) |
| **B3** Bóveda de raíces | 44×22 | (7,8) | Saltos limpios: un foso de espinas de 4 y un lecho de 8 que se cruza en dos saltos cortos por un puente bajo de raíz. Agujero con lianas al árbol hueco. | — |
| **B4** Árbol hueco | 34×43 | (7,9) | Dentro del tronco: se baja de plataforma en plataforma y se sube por lianas. **Descanso 1/2.** Costra (→B5) y **venas profundas en el suelo** (→B9) que se ven desde la primera visita. | PURIFICAR (→B5), CARGA (→B9) |
| **B5** Nido corrompido | 48×18 | (8,9) | Repaso de todo lo aprendido bajo presión: foso de espinas, pilar de costra, montículo de 2 en 2, túnel bajo con espinas y pared agrietada (golpe). Venas profundas en el techo: una promesa. | PURIFICAR |
| **B6** Corazón del bosque | 48×24 | (9,9) | **Se entra cayendo** desde una repisa a 10 m. Abajo, el corazón (N). Purificarlo da **SETAS**: la seta de al lado revive y es la única forma de volver a subir (dos rebotes). Arriba a la derecha, otra cadena de setas lleva hasta un **nodo alto** que tapa un hueco: se ve, no se puede tocar (LANZAR). | SETAS (para salir), LANZAR (→B11) |
| **B11** Nodo alto | 30×14 | (9,8) | Vuelta atrás con LANZAR: tras el nodo, un **fragmento** en una repisa a la que solo llega una seta. | LANZAR, SETAS |
| **B7** Copas | 54×22 | (6,7) | Saltos de copa en copa sobre el suelo del bosque; el hueco grande solo se cruza **rebotando** en la seta de la segunda copa. Caer no mata: se vuelve a trepar por las lianas del principio. | SETAS |
| **B8** Santuario del bosque | 40×27 | (7,7) | **Calma.** Altar: segundo recuerdo y **carga profunda**. **Descanso 2/2.** | — |
| **B9** Raíces profundas | 50×26 | (7,10) | Se entra cayendo por el agujero de venas de B4 (se vuelve por lianas). Un **muro de venas profundas** para usar la carga otra vez justo antes de la jefa. Poza de agua turbia que baja a la Corriente (L9). | CARGA (→B10), AGUA (→L9) |
| **B10** Guardiana del bosque | 60×24 | (8,10) | **Jefa.** Arena ancha y llana (sin tocones desde 0ad, 2026-12-07) y dos repisas a 4 m con una raíz de 2 m al lado. La sala se cierra hasta vencerla. | SETAS (repisas) |

Solo hay **2 descansos** (B4 y B8). B4 está a una sala de la jefa (B4 → B9 → B10).

### Geometría para el mapa (2026-12-03)

El mapa coloca cada sala por sus puertas reales (`design/progresion-y-mapa.md`, "El mapa cuenta lo purificado"). Para
que no haya solapes y los bucles cierren, tres salas cambian de tamaño o de puertas; el interior jugable es el de antes
(`tools/design/salas_bosque.py`):

- **B12 (30×34 → 34×34):** la puerta 3 (el paso alto de B1) baja de las filas 3–5 a las 24–26, cinco por encima de
  la puerta 1, igual que en B1. Entra al pie de una **chimenea de lianas** nueva en la pared derecha (cols 30–31) que
  sube al pasillo alto. Cierra el bucle B1 ↔ B12.
- **B8 (40×16 → 40×27):** el santuario no cambia. Debajo, 11 filas de roca con el camino desde B3: pozo de lianas en
  las cols 4–7 (la puerta 2 pasa de las cols 30–33 a las 4–7, justo sobre el pozo de B3), un **túnel de raíces** de
  4 m de alto hacia el este y el agujero de siempre (cols 30–33) que sube al santuario. Cierra el bucle
  B2 → B3 → B8 → B7.
- **B4 (34×34 → 34×43):** el pozo de las raíces dormidas hacia B9 mide 9 filas más. B9 y B10 quedan por debajo de B6
  (antes B6 y B10 se pisaban en el mapa).

### Coordenadas de mapa

`mapY` crece hacia abajo (como en La Grieta: G1 en y=6, G12 arriba en y=1). El bosque ocupa y=7–10, por debajo de toda
la Grieta; B1 está bajo G12 en x=5 y B12 en x=4, la columna de G7/G6. Ver "Cambios de código", punto 7 (el mapa
actual se saldría de la pantalla con estas filas).

## Mecánicas nuevas (reglas exactas)

### Seta que rebota — `m`

- **Celda:** `m` es aire con suelo debajo. Varias `m` seguidas en la misma fila son **una** seta (normalmente 2 de
  ancho, como el cuerpo del gigante). Entidad nueva: `MushroomEntity`.
- **Sin SETAS:** gris, mustia, caída hacia un lado, con venitas magenta. **No hace nada**: el gigante la atraviesa
  (no es sólida, no frena). Sin texto ni pista.
- **Al conseguir SETAS** (purificar el N de B6): todas las setas de **todas las zonas** se encienden a la vez (como las
  lianas con LIANAS: estado del mundo, se mira `state.Has("SETAS")` al construir la sala y al dar la llave). Sombrero
  turquesa con motas cálidas, ligero vaivén.
- **Lanzamiento:** cuando el gigante **está en el suelo con algún pie sobre la seta** (aterrizando o entrando andando)
  y no está ya subiendo, se le pone la velocidad vertical de un salto de **2,5× la altura normal**: con
  `jumpHeight = 2.3` y `timeToApex = 0.46` (gravedad ≈ 21,7 m/s²), salto normal v₀ ≈ 10 m/s; rebote
  **v ≈ 15,8 m/s → ~5,75 m** de altura. El validador cuenta con **5 filas** (deja margen).
  - Es automático: pisarla lanza siempre (no hace falta pulsar salto). Si se pulsa salto en ese momento, igual (no se
    suman). Soltar salto **no** corta el rebote (sin `jumpCut`): el arco es fiable.
  - Control en el aire normal (`airControl`). Durante el rebote no se puede agarrar una liana hasta pasar el ápice
    **salvo** pulsando arriba (como siempre: las lianas se agarran con arriba/abajo).
  - Enfriamiento de la misma seta: 0,25 s (evita doble disparo al aterrizar).
  - Efecto: la seta se aplasta y rebota (escala Y 0,6 → 1,15 → 1), nube de esporas, sonido grave y blando.
- **Valores en datos:** proponer en `giant-motor.json` `"bounceHeight": 5.75` y `"bounceCooldown": 0.25`.
- **Golpe/carga sobre la seta:** nada especial (la onda purificadora no la afecta).

### Puerta antigua — `L`

- **Celda:** bloque sólido de `L` (en B1: 2×3, x 3–4, filas 18–20). Entidad nueva: `AncientDoorEntity`
  (parecida a `BreakEntity`, pero se abre, no se rompe).
- **Sin LEER:** piedra lisa con glifos apagados. Pulsar interactuar (**E**, Y en mando) a su lado no hace nada. Sin pista.
- **Con LEER:** los glifos brillan **suavemente** (ámbar) cuando el gigante está a ≤ 1,5 m. **Pulsar E** (Y en mando; en el
  suelo, libre, como hablar o descansar) → los glifos se encienden uno a uno (≈0,6 s) y la puerta **baja hundiéndose
  en el suelo** (≈0,8 s, temblor de cámara pequeño). Queda abierta para siempre (bandera `B1:L:3,18` con el mismo
  formato de id que el resto de entidades).
- Se abre desde cualquiera de los dos lados (en B1 solo se llega por la derecha; desde B12 se llega por la izquierda,
  pero para estar en B12 ya se ha abierto).
- Prioridad de "pulsar E": hablar > descansar > puerta antigua (no coinciden en la misma sala, pero por si acaso).

### Nodo alto — `n`

- **Celda:** sólido; tapón de corrupción con un nodo en un sitio al que el gigante **no puede quedarse al lado**
  (en B6: el hueco del techo, fila 1, x 36–39, sobre una cadena de setas). Entidad nueva: `HighNodeEntity`
  (como `CrustEntity` profunda).
- **Ignora** el golpe, la onda de purificar y la carga (tiembla, como la corrupción profunda sin CARGA). Solo lo
  purifica **LANZAR** (la piedra cargada de los Lagos). Al purificarse desaparece y el paso queda libre.
- Hasta que exista LANZAR basta con que sea sólido y tiemble.

### Validador

`salas_lib.py` añade: `m` con SETAS permite subir 5 filas (en vez de 2) desde el suelo; `L` pasa con LEER; `n` pasa
con LANZAR. Además `analyse(..., probes="N")` arranca también desde el nodo (para ver "después de purificar, ¿se
sale?") y `avoid="X"` comprueba que una sala se cruza **sin tocar espinas** (el validador normal pasa por encima de
ellas porque son aire).

## Resultado de la validación (resumen)

Todo como se quería (detalle en `design/mapa/bosque-validacion.txt`):

- **B1:** sin LEER, de la caída solo se llega a la derecha (2); con LEER, también a la puerta antigua (1). No se puede
  volver a subir a G12.
- **B12:** desde G7 sin FUERZA solo se toca la puerta de G7 (la pared aguanta); con FUERZA, todo y el fragmento.
- **B2:** sin SETAS, 1 ↔ 2 (con FUERZA); la puerta 3 (B7) solo con SETAS, o bajando desde B7.
- **B3, B5:** se cruzan en los dos sentidos, también **sin tocar espinas**.
- **B4:** sin CARGA, 1 ↔ 2 y el descanso; la 3 (B9) solo con CARGA; desde B9 se vuelve a subir por las lianas.
- **B6:** sin SETAS se llega al corazón pero no se puede volver a la puerta 1; **desde el corazón, con SETAS, sí**. La
  puerta 2 (B11) solo con LANZAR.
- **B7:** sin SETAS no se pasa de la segunda copa; con SETAS, 1 ↔ 2.
- **B8:** altar y descanso. **B9:** con CARGA, 1 ↔ 2; la poza (3) solo con AGUA. **B10:** 1 ↔ 2 y la jefa. **B11:**
  con LANZAR, fragmento.
- Puertas: cada salida tiene su vuelta con los mismos dígitos y en lados opuestos (izq↔der, arriba↔abajo).
- Grafo (`python3 -I tools/design/grafo.py`): 50 salas, todas alcanzables, **ninguna trampa**.

### Cambio en el grafo

`B12 — G7` pasa de `[LIANAS]` a `[LIANAS, FUERZA]`. Con solo LIANAS, el grafo permitía **bajar al bosque desde G7
antes del jefe de La Grieta** (G7 → B12 → B1 con LEER), saltándose G11 y el descenso. La pared reforzada de B12 lo
impide; en el orden normal no cuesta nada (al llegar al bosque ya se tiene FUERZA). El análisis lo confirma: en la
esfera 2 (antes de FUERZA) se alcanzan 16 salas en vez de 17 (B12 ya no). Regenerados `design/mapa/analisis.txt` y
`design/mapa/grafo.mmd`. **Pendiente** (no tocado): el diagrama copiado en `design/progresion-y-mapa.md`
(`B12 ---|LIANAS| G7` → `|LIANAS + FUERZA|`).

## La jefa: Guardiana del bosque (B10)

Una **cierva enorme hecha de raíces**, con una cornamenta que es un árbol entero lleno de musgo colgante y flores
apagadas; la corrupción le sale por el pecho en un nudo magenta. Fue la protectora del bosque; ahora lo ahoga. Al
contrario que el guardián de la Grieta (enraizado, lento, en el sitio), **ella se mueve por toda la arena**.

> **Cambio del 2026-12-02** (decisión de combate, `design/concepto.md`): fuera nodos, aturdimientos y purificar en
> medio del combate. Se gana a golpes; la purificación es el cierre. Números en `Assets/Nucleo/Data/guardian-bosque.json`
> (esquema en `Assets/Nucleo/Scripts/Gameplay/ForestGuardianConfig.cs`), código en `ForestGuardian.cs`.

- **Barra de vida** como G11: cada puñetazo quita 1,6 de 100 (unos 63 golpes, 60–90 s para un jugador decente). Al
  **66 %** entra la fase 2 (esporas) y al **33 %** la fase 3 (salto a la repisa), sin pausa en el combate: solo un
  temblor y un bramido. Al **0 %** se tumba y, 1,2 s después, la purificación llega sola: onda limpiadora, la corteza
  queda limpia y la cornamenta florece; se abre la sala.
- **Ataques** (desde 0ad, 2026-12-07: avisos cortos de 0,6–0,75 s, pausa de 0,6–0,95 s entre ataques; desde la fase 2
  la embestida encadena unas raíces; números en `design/combate/jefes-mecanicas.md` § B10, «Ritmo»):
  1. **Embestida** de lado a lado con la cornamenta baja (anticipo: rasca el suelo dos veces). Se esquiva con el
     **esquive** a través de su cuerpo o, desde la fase 2, rebotando en una seta.
  2. **Raíces del suelo:** una línea de raíces brota bajo el gigante y avanza a 6 m/s, más despacio que la carrera del
     héroe (anticipo: el musgo se enciende magenta por donde van a salir). Se salta por encima.
  3. **Esporas:** sacude la cornamenta y suelta nubes de esporas magenta que bajan despacio y quedan un rato en el aire
     (zonas que dañan). Desde la fase 2.
  4. **Salto a la repisa** (fase 3): salta a una de las repisas y desde allí lanza raíces en abanico; hay que subir
     rebotando para pegarle o esperar a que baje.
- **Aturdimientos:** ya no hay (eliminados el 2026-12-02). Las setas siguen sirviendo en combate para subir a pegarle
  cuando está en la repisa.
- **Recompensa:** el grafo no le da llave (el camino a L1 es la recompensa). Propuesta para el desarrollador: que deje
  un **fragmento** o una **veta** (mejora equipable) al purificarla, como piden las decisiones de jefes.
- Clase: `ForestGuardian` (MonoBehaviour, `IPunchable`, `IZoneBoss`: `Health`, `Defeated`, `Engaged`) para reusar la
  barra de vida y el cierre de la sala. Qué jefe sale lo decide la
  sala (por ejemplo, `boss` por id o un campo nuevo `bossKind` en `RoomDef`).

## Cambios que tiene que hacer la sesión principal

1. **G12 → B1:** en `tools/design/salas_grieta.py`, sala G12, cambiar la salida `"9": "FIN.1"` por `"9": "B1.9"` (y la
   nota), y regenerar `grieta.json`. B1 tiene su puerta 9 arriba, con salida a `G12.9` (de ahí no se puede volver a
   subir).
2. **G7, puerta 5 (vuelta desde B12):** en la sala G7 de `salas_grieta.py`, añadir antes de `r.save`:
   `r.carve(25, 15, 28, 17).door_side("B", 25, 28, "5").fill(26, 12, 26, 17, "v").fill(27, 12, 27, 17, "v")` y en las
   salidas `"5": "B12.2"`. Probado con el validador: con LIANAS, desde la 5 se llega a 1–4 y desde 1–4 a la 5. Es un
   agujero en el suelo como el de la puerta 1: quien camina por encima sin pulsar arriba cae a B12, donde la pared
   reforzada le para y las lianas le devuelven a G7.
3. **Varias zonas a la vez:** hoy `ZoneGame` carga un solo `zoneFile` y `CheckExits` ignora una salida cuyo destino no
   está en esa zona (`zone.Find(exit.to) == null`). Hace falta resolver salas de otra zona (cargar `grieta.json` y
   `bosque.json` juntos, o elegir el fichero por la letra del id) para G12→B1, B12↔G7. Las salidas a `L1` y `L9` no
   existen aún: lo razonable es que hagan lo que hoy hace `FIN` (mensaje "Continuará en los Lagos…") hasta que haya
   Lagos.
4. **Entidades nuevas** en `RoomView.BuildEntities` (añadir `m`, `L`, `n` a la lista de caracteres):
   - `'m' → MushroomEntity` (reglas arriba; aire; se enciende con SETAS igual que `BuildVines` con LIANAS — al dar la
     llave en `GiveRoomKeys` hay que refrescar las setas de la sala, como se hace con las lianas).
   - `'L' → AncientDoorEntity` (sólida hasta abrirse con LEER + arriba; bandera persistente).
   - `'n' → HighNodeEntity` (sólida; solo LANZAR; tiembla con el resto).
   - `RoomView.IsSolidish`: añadir `'L'` y `'n'`.
   - `ZoneGame` línea ~296 (`anyLeft`, corrupción restante) y `ConsiderCorruption`: incluir `'n'`.
5. **Movimiento:** rebote en `GiantMotor` (un método tipo `Bounce(height)` que pone la velocidad vertical sin
   `jumpCut`), con `bounceHeight`/`bounceCooldown` en `giant-motor.json`. "Pulsar E" (interactuar) junto a la puerta antigua
   (como `TryTalk`/`TryRest`).
6. **Textos** (`KeyNames`): `SETAS` ("Las setas han vuelto: písalas para saltar muy alto"), `CARGA` ("Carga profunda:
   carga del todo para limpiar las venas gruesas"), `MEMORIA_2` (el recuerdo del bosque).
7. **Mapa:** `DrawMap` coloca `mapY * 120 px` desde `H/2 − 4·120`; con el bosque en y=7–10 se sale de la pantalla.
   Restar el mínimo de `mapX/mapY` de la zona que se muestra (o centrar en la sala actual).
8. **Jefa:** `ForestGuardian` (arriba). `B10` tiene `boss: true` y el punto `B` en (30, 21).
9. **Build:** `NucleoBuild.cs` solo asigna `grieta.json`; añadir `bosque.json`.
10. **Arte/ambiente del bosque** (nada de esto está en el JSON): niebla turquesa, musgo colgante, raíces de fondo,
    flores cálidas cerca de altares y del corazón, esporas en vez de gotas. `light: true` en B4, B6 y B8.

## Preguntas para el desarrollador

1. ¿La jefa deja algo (fragmento o veta) además de abrir el camino a los Lagos?
2. ¿Las setas deberían aparecer también en La Grieta (vuelta atrás con SETAS, p. ej. un fragmento más)? Sería la forma
   más barata de aumentar las vueltas atrás, que el documento de progresión pide ampliar.
