# Progresión y mapa (PROPUESTA)

> Estado: **aceptado como base** por el desarrollador (2026-12-02): se construye sobre él y se revisa con la primera zona
> jugable delante. El amigo, de momento, **te sigue y abre cosas** (leer, mecanismos, grietas); no se controla.
> Borrador original del 2026-12-02. Todo lo que hay aquí es **propuesta** salvo lo que ya
> está en `design/concepto.md` § Decisiones. Datos: `design/mapa/grafo.json`. Análisis: `python3 tools/design/grafo.py`
> (el último resultado está en `design/mapa/analisis.txt`).
> **2026-12-03:** el grafo se rehízo a partir de las salas construidas. Pueblo, Grieta y Bosque (P, G, B) son lo
> construido, puerta a puerta; Lagos, Ruinas y Núcleo (L, R, N) y G10 siguen siendo **propuesta** (`"proposal": true`).

## Estado de construcción

- **El Pueblo: jugable.** 3 salas (P1 Celda del laboratorio, P2 Calles de noche, P3 Borde de la grieta). Sin vuelta:
  G1 no tiene puerta de regreso. Salas en `tools/design/salas_pueblo.py` → `Assets/Nucleo/Data/Zones/pueblo.json`.
- **La Grieta: jugable** (2026-12-02). 12 salas con G13, la sala de descanso (G10, el Lago oscuro, necesita AGUA y
  queda para cuando existan los Lagos; la puerta de G2 hacia él ya existe). Salas en `tools/design/salas_grieta.py` →
  `Assets/Nucleo/Data/Zones/grieta.json`. Pruebas en `production/qa/evidence/grieta/`.
- **El Bosque Hundido: jugable.** 13 salas con B13, la sala de descanso. Salas en `tools/design/salas_bosque.py` →
  `Assets/Nucleo/Data/Zones/bosque.json`. Sus salidas a los Lagos (B9 → L9, B11 → L1) llevan a salas sin construir.

## La idea

El mundo se recorre **hacia abajo**: cada zona es un piso más hondo. La progresión tiene dos tipos de llave:

1. **Habilidades del gigante y del amigo** (golpe purificador, embestida, carga profunda, lanzar, leer).
2. **Estados del mundo que vuelven al purificar** algo importante: lianas, setas que rebotan, agua limpia. No son objetos
   que lleva el jugador: el mundo cambia y lo que vuelve abre caminos **en todas las zonas a la vez**. Eso es lo que
   hace que volver atrás tenga sentido: el bosque que ya cruzaste ahora tiene setas que rebotan.

La corrupción **profunda** (venas gruesas) se ve desde la primera zona, pero solo se limpia con la carga profunda: el
jugador sabe desde el principio que ahí hay algo y que volverá.

## Zonas

| Zona | Salas | Qué es | Qué se consigue |
|---|---|---|---|
| Pueblo (prólogo) | 3 | La huida del laboratorio con el amigo. No se vuelve. | — |
| La Grieta | 14 (13 + G10 sin construir) | Cueva de musgo donde encontraron al gigante (la sala de la prueba 03) | Purificar, lianas, leer (el amigo), recuerdo 1. El jefe (G11) da solo su veta |
| Bosque Hundido | 13 | Bosque subterráneo de raíces y setas | Pisotón (B8), corazón del bosque (B6), setas (jefa, B10), recuerdo 2 |
| Lagos Turquesa (propuesta, LD1–LD10 aprobadas) | 10 | Lagos y corrientes | Agua limpia (L4), recuerdo 3 (L6), embestida (la Serpiente, L8) |
| Ruinas (propuesta, 9 salas: D7) | 9 | El pueblo de piedra del gigante: la memoria | Carga profunda (R4 Templo), lanzar y el último recuerdo (el Último Centinela, R9) |
| El Núcleo (propuesta) | 3 | El ser oscuro y el final con elección | — |

**52 salas** (contando G13 y B13 y las Ruinas de 9). A unos 5–7 minutos por sala de media (contando volver atrás) son 4–6 horas, el objetivo de entrada.

## Llaves

| Llave | Dónde | Qué abre | Cómo se ve antes de tenerla |
|---|---|---|---|
| PURIFICAR | G1 (la grieta bloqueada, tutorial) | Costras y cristales pequeños | La entrada de la grieta tapada |
| LIANAS | G6 Raíz madre (purificarla) | Paredes con lianas secas se vuelven trepables | Lianas grises y secas por todas partes |
| LEER | El amigo en G1, al llevarle la inscripción de G9 | Puertas de glifos (G7 → G11, B1 → B12, B3 → B8) | Puertas con inscripciones |
| PISOTON | B8 Santuario del bosque (altar) | Suelo de raíz seca (B3 → B4; galería baja de G4), rebote sobre espinas | Suelo de raíz seca |
| CORAZON | B6 Corazón del bosque (curarlo, tras sus tres alimentadoras) | Raíces dormidas (B4 → B9); el nido de B5 se apaga | Raíces grises con vetas ámbar apagadas |
| SETAS | B10 Guardiana del bosque (jefa) | Setas que rebotan muy alto (B10 → B11 → Lagos, B2 → B7, B1 → B12 por arriba, fragmento de G4) | Setas mustias y grises |
| ESQUIVE | G11 el Guardián de la grieta (roadmap 0ab, 2026-12-07; hacia el 15–20 % del juego, como en HK) | El *dash*: invulnerable, una vez en el aire, atraviesa cuerpos. No abre ninguna puerta del mundo ni rompe nada | — |
| AGUA | L4 Manantial (propuesta) | Bucear, corrientes (G2 → G10, B9 → L9) | Agua turbia magenta, quieta |
| LANZAR | R9 el Último Centinela, jefe de las Ruinas (propuesta; LD7: los Lagos no lo dan) | Nodos lejanos o altos (nodo alto de B6) | Nodos de corrupción fuera de alcance |
| FUERZA | L8 la Serpiente de cristal: "Embestida de piedra", desde entonces el esquive rompe | Paredes reforzadas (nichos de G12 y B3), compuertas de las Ruinas, cristal L5 ↔ L8 | Paredes agrietadas con refuerzo |
| CARGA | R4 Templo (propuesta; ninguna sala construida la da) | Raíces profundas (escondite de G1, nicho de B5) | Raíces gruesas desde la Grieta |
| 4 recuerdos | G9, B8, L6 y R9 (estos dos, propuesta) | El descenso final | — |

Atajos de estado: la losa de G8 (golpe purificador encima) abre G8 → G2, y después las lianas de G2 suben a G8; la
fuente del tapón de B12 abre el suelo de G7 (G7 ↔ B12).
| 7 fragmentos de núcleo | Salas opcionales | Nada (cada 2 abren una grieta para vetas, `design/sistemas/vetas.md`; la vida máxima sube con las piedras de corazón, `design/sistemas/piedras-de-corazon.md`) | Rincones visibles pero inalcanzables |

## Orden (resultado del script)

Construido: PURIFICAR → LIANAS → recuerdo 1 + inscripción (G9) → losa de G8 → LEER (el amigo, G1) → jefe de la
Grieta (solo veta) → (caída al bosque, se vuelve por las lianas) → PISOTON + recuerdo 2 (B8) → CORAZON (B6) → SETAS
(jefa, B10) → salida a los Lagos. Propuesta: AGUA (L4) → recuerdo 3 (L6) → FUERZA (la Serpiente, L8) → CARGA (R4) → LANZAR + recuerdo 4 (el Último
Centinela, R9) → final. Decidido el 2026-12-03 a partir de lagos-turquesa.md y puzzle-del-mundo.md (D7: Ruinas de 9
salas). Comprobado con el script el 2026-12-03: las 52 salas son alcanzables; **ninguna trampa**: desde cualquier sala, en cualquier
momento, se puede terminar el juego (comprobado; la comprobación se ha visto fallar con un grafo roto a propósito).

## Salas de descanso (2026-12-03)

Decisión del desarrollador, como los bancos de Hollow Knight: cada altar de descanso `S` está en una sala propia, pequeña, sin enemigos ni peligros (espinas, jefe). Hoy: G1, G9, **G13** (sobre la entrada de G4) en La Grieta; B8 y **B13** (junto a B4) en el Bosque. El lint de salas lo vigila (`descanso-con-peligro`, `tools/design/check_rooms.sh`). Una partida guardada en G4 o B4 antes del cambio despierta en su sala de descanso (`restRoom`). El refugio del altar (radio sin ataques) se quitó: ya no hace falta.

## Vueltas atrás

- **Lago oscuro** (G10, en la Grieta): se ve desde la primera zona y se abre con el AGUA de los Lagos; además es un atajo
  Grieta ↔ Lagos.
- **Nodo alto** dentro del Corazón del bosque (B6, fragmento): con LANZAR. (B11 ya no es el nodo alto: es la Sima de
  las setas, la salida a los Lagos.)
- **Raíces profundas** (B9) ↔ **Corriente** (L9): atajo bosque ↔ lagos al tener AGUA.
- **Puerta antigua** del bosque (B12) con LEER; su fuente de tapón abre el suelo de G7 (atajo B12 ↔ G7, el
  campamento). Con SETAS, la seta de B1 lleva además al paso alto de B12.
- **Galería baja de G4** con PISOTON (piedra de corazón) y **fragmento de G4** con SETAS.
- **Copas** (B7, fragmento) con SETAS desde B2.
- **Nichos** con FUERZA (G12, B3) y **raíces profundas** con CARGA (escondite de G1, nicho de B5): se ven desde la
  primera visita y se abren con poderes de zonas aún sin construir.

Las de las dos zonas construidas ya son más; las que dependen de AGUA, LANZAR, FUERZA y CARGA esperan a los Lagos y
las Ruinas. Un metroidvania bien valorado suele tener más: es lo primero que propongo ampliar cuando el
reparto de zonas esté aceptado.

## Mapa

```mermaid
flowchart TB
  subgraph P["Pueblo (prólogo: la huida) — construido"]
    P1["P1 Celda del laboratorio"]
    P2["P2 Calles de noche"]
    P3["P3 Borde de la grieta"]
  end
  subgraph G["La Grieta (cueva de musgo, donde encontraron al gigante) — construida salvo G10"]
    G1["G1 Entrada bloqueada ⟶ PURIFICAR"]
    C1["C1 El amigo (en G1; no es sala) ⟶ LEER"]
    G2["G2 Sala del musgo"]
    G3["G3 Pozo vertical"]
    G4["G4 Galería de cristales ⟶ FRAGMENTO"]
    G13["G13 Hueco del descanso"]
    G5["G5 Repisa alta ⟶ FRAGMENTO"]
    G6["G6 Raíz madre ⟶ LIANAS"]
    G7["G7 Cámara del eco"]
    G8["G8 Grieta estrecha ⟶ LOSA"]
    G9["G9 Santuario de la grieta ⟶ MEMORIA_1, INSCRIPCION"]
    G10["G10 Lago oscuro (sin construir) ⟶ FRAGMENTO"]
    G11["G11 Guardián de la grieta (jefe)"]
    G12["G12 Mirador"]
  end
  subgraph B["Bosque Hundido (bosque subterráneo, setas y raíces) — construido"]
    B1["B1 Fondo del descenso"]
    B2["B2 Claro de setas muertas"]
    B3["B3 Bóveda de raíces"]
    B4["B4 Árbol hueco"]
    B13["B13 Refugio del tronco"]
    B5["B5 Nido corrompido"]
    B6["B6 Corazón del bosque ⟶ CORAZON, FRAGMENTO"]
    B7["B7 Copas ⟶ FRAGMENTO"]
    B8["B8 Santuario del bosque ⟶ MEMORIA_2, PISOTON"]
    B9["B9 Raíces profundas"]
    B10["B10 Guardiana del bosque (jefa) ⟶ SETAS"]
    B11["B11 Sima de las setas"]
    B12["B12 Puerta antigua ⟶ FRAGMENTO, TAPON:B12"]
  end
  subgraph L["Lagos Turquesa (PROPUESTA, sin construir)"]
    L1["L1 Orilla"]
    L2["L2 Cascada muerta"]
    L3["L3 Lago turquesa"]
    L4["L4 Manantial ⟶ AGUA"]
    L5["L5 Fondo del lago"]
    L6["L6 Santuario del lago ⟶ MEMORIA_3"]
    L7["L7 Islotes"]
    L8["L8 Serpiente de cristal (jefe) ⟶ FUERZA"]
    L9["L9 Corriente"]
    L10["L10 Cueva de ecos ⟶ FRAGMENTO"]
  end
  subgraph R["Ruinas del pueblo de piedra (PROPUESTA, sin construir)"]
    R1["R1 Puertas del pueblo"]
    R2["R2 Calle de estatuas"]
    R3["R3 Escalinata"]
    R4["R4 Templo ⟶ CARGA"]
    R5["R5 Archivo"]
    R6["R6 Forja"]
    R7["R7 Torre ⟶ FRAGMENTO"]
    R8["R8 Pozo del núcleo"]
    R9["R9 Último Centinela (jefe) ⟶ LANZAR, MEMORIA_4"]
  end
  subgraph N["El Núcleo (final; PROPUESTA, sin construir)"]
    N1["N1 Antecámara"]
    N2["N2 Sombra del núcleo (jefe)"]
    N3["N3 El núcleo"]
  end
  P1 --- P2
  P2 --- P3
  P3 --> G1
  G1 ---|PURIFICAR| G2
  G1 ---|INSCRIPCION| C1
  G2 --- G3
  G8 --> G2
  G2 -->|LIANAS + LOSA| G8
  G3 ---|PURIFICAR| G4
  G3 ---|LIANAS| G5
  G4 --- G13
  G4 ---|PURIFICAR| G6
  G6 ---|LIANAS| G7
  G7 --- G8
  G7 --- G9
  G7 ---|LIANAS + LEER| G11
  G7 ---|TAPON:B12| B12
  G11 --- G12
  G12 ---|LIANAS| B1
  B1 --- B2
  B1 ---|LEER| B12
  B1 -->|SETAS| B12
  B12 --> B1
  B2 --- B3
  B2 -->|SETAS| B7
  B7 --> B2
  B7 -->|SETAS| B8
  B3 ---|PISOTON| B4
  B3 ---|LIANAS + LEER| B8
  B4 --- B13
  B4 ---|PURIFICAR| B5
  B4 ---|CORAZON| B9
  B5 --- B6
  B9 --- B10
  B9 ---|AGUA| L9
  B10 ---|SETAS| B11
  B11 ---|SETAS| L1
  G2 ---|AGUA| G10
  G10 ---|AGUA| L3
  L1 ---|SETAS| L2
  L2 ---|SETAS + LIANAS + PURIFICAR| L3
  L3 ---|SETAS| L4
  L4 -->|AGUA| L3
  L3 ---|AGUA| L5
  L8 -->|FUERZA| L5
  L5 --- L6
  L5 ---|AGUA| L9
  L6 ---|AGUA| L7
  L7 ---|AGUA + SETAS| L8
  L3 ---|LEER + AGUA| L10
  L8 ---|FUERZA| R1
  R1 ---|FUERZA| R2
  R2 ---|FUERZA| R3
  R3 ---|LEER| R4
  R4 ---|CARGA| R5
  R4 ---|CARGA| R6
  R6 ---|CARGA + FUERZA| R8
  R2 ---|LANZAR| R7
  R8 --- R9
  R9 -->|LANZAR + MEMORIA_1 + MEMORIA_2 + MEMORIA_3 + MEMORIA_4| N1
  N1 ---|LANZAR| N2
  N2 --> N3
```

## El mapa cuenta lo purificado

Pilar 1, "cada avance se ve" (`design/referencias/hollow-knight-silksong.md` § 1.3, fila *Adaptación: el mapa*).
Código: `Assets/Nucleo/Scripts/Gameplay/MapRooms.cs` (reglas puras, tests en `Assets/Tests/EditMode/MapRoomsTests.cs`);
dibujo en `World/MapScreen.cs`; colores y efecto en `Assets/Nucleo/Data/mapa-color.json`.

**Qué es corrupción en una sala** (cada cosa tiene su bandera de mundo, la misma que pone la entidad al curarse):
costras `c`, corrupción profunda `D`, costra de piedra lanzada `n`, el nodo de raíz o corazón `N` (también cuenta curado
si se tienen sus llaves, como en partidas viejas), nudos que alimentan el corazón `a`, fuentes de tapón `f`
(`TAPON:<sala>`) y el jefe de una sala `boss` (`<sala>:boss`). **No** son corrupción: agua turbia `w`, raíces dormidas `r`,
muros agrietados o reforzados (son cerrojos, no algo que curar).

**Lo grande de la zona**: La Grieta se cura al vencer al guardián (`G11:boss`); el Bosque Hundido, al curar el corazón
(llave `CORAZON`). El Pueblo no tiene cura (no hay corrupción ahí).

**Estado de cada sala**

| Estado | Cuándo | Cómo se dibuja |
|---|---|---|
| Sin ver | ni visitada ni detrás de una puerta visitada | no se dibuja |
| Vista | detrás de una puerta de una sala visitada | contorno tenue |
| Visitada | visitada, sin nada pendiente, zona sin curar | piedra apagada (`muted`) |
| Corrupta | visitada y con algo pendiente | piedra apagada + marca magenta en la esquina (`corrupt`) |
| Purificada | visitada y toda su corrupción curada, **o** visitada sin corrupción en una zona curada | color de la zona (Grieta verde, Bosque turquesa) |

Lo pendiente manda: en una zona curada, una sala con una costra sin curar sigue corrupta.

**Efecto de coloreado.** Una sala que pasa a purificada desde la última vez que se vio colorea una vez de gris a su color
al abrir el mapa (`fadeDelay` y `fadeSeconds` del JSON). Si se cierra el mapa a medias, la próxima vez empieza de nuevo.
Al cargar partida, lo ya purificado sale coloreado sin efecto. No hay ajuste de "reducir movimiento" en el juego todavía:
cuando exista, el efecto debe saltarse con `fadeSeconds` 0.

**Dónde va cada sala** (`Gameplay/MapLayout.cs`, espejo en `tools/design/mapa_layout.py`). Las posiciones salen de la
geometría real, como en Hollow Knight: se recorre la zona desde su primera sala y cada vecina se coloca justo después
del borde de la puerta que lleva a ella (un tile de hueco), con su puerta a la misma altura (o columna). De las puertas
pendientes (en orden de anchura) gana la primera que deja la sala en sitio libre: así un atajo cuyo bucle no cierra
(G2↔G8, la trampilla) cede ante la ruta que encaja. Sin líneas entre salas: cada puerta es una pestaña de un tile sobre
el hueco. Sin nombres encima de las salas: solo el de la sala actual, en turquesa, a la derecha de la barra de leyenda.
La zona llena el marco (tile en píxeles enteros de pantalla, máximo 4 px de juego). Las salidas a otra zona (G7→B12,
G12→B1) no se dibujan; una sala a la que no llega ninguna puerta usa `mapX`/`mapY`.
Si dos salas se pisan, se ven pisadas: `tools/design/check_rooms.sh` imprime `solape en el mapa: B6 y B10` (ese
solape se quitó el 2026-12-03 al rehacer B4, B8, B12 y G4) y
`puerta desalineada: G2.4 -> G8.2` (un bucle que no cierra) como observación, para decidir en `salas_*.py`; aún no
hacen fallar el lint.

**Capturas.** `-nucleoPurified G1,G3` pone las banderas que curan toda la corrupción de esas salas (`G11` cura además
La Grieta entera); lo forzado colorea con el efecto la primera vez que se abre el mapa.

## El guardián de la grieta (G11)

Código: `Assets/Nucleo/Scripts/World/Guardian.cs`. Números: `Assets/Nucleo/Data/guardian-grieta.json` (esquema y
significado de cada campo en `Assets/Nucleo/Scripts/Gameplay/GuardianConfig.cs`; las claves van en camelCase como el
resto de datos del proyecto, porque `JsonUtility` enlaza por nombre de campo). Tests: `Assets/Tests/EditMode/GuardianConfigTests.cs`.

**Arena** (`tools/design/salas_grieta.py`, bloque G11): 50 × 17, suelo a 3 m. A la izquierda quedan las lianas a G7
(puerta de abajo), un escalón de 2 m, una repisa a 4 m y otra más alta (a 6 m) sobre el escalón. Esa zona es terreno del
héroe, y el guardián no la pisa: se mueve solo entre x 22 y 43,5. A la derecha están la pared agrietada (k, se rompe a
golpes) y la salida a G12.

**Reglas que no cambian** (decisión de combate del 2026-12-02, ver `design/concepto.md`): el combate se gana **a
golpes**. Cada puñetazo quita 1,6 de 100 (unos 63 golpes; con el golpe nuevo, que encadena unos 4 por segundo, el
objetivo es un combate de 60–90 s para un jugador decente). No hay nodos expuestos ni aturdimientos, y no hace falta
purificar durante el combate. Al 0 % se arrodilla, y 1,2 s después la purificación llega sola como cierre: una onda
limpiadora sale de su cuerpo, la corrupción de la sala se va y la piedra queda limpia.

**Movimiento:** camina (1,6 m/s, y ×1,5 en la fase 2) para quedarse a unos 5,5 m del héroe, siempre mirándolo, y salta
de un lado al otro con el Salto.

**Ataques.** Todos se anuncian antes y quitan 1 corazón. El aviso dura como mínimo 0,4 s, también en la fase 2:

| Ataque | Aviso (fase 1) | Qué hace | Respuesta |
|---|---|---|---|
| Golpe | 1,3 s, levanta el puño | Golpea el suelo y lanza una onda (5,5 m/s) en las dos direcciones | Saltarla o correr más que ella |
| Lluvia de cristales | 1,3 s, mano en alto y marcas en el suelo | Caen tres cristales alrededor del héroe; caen también sobre las repisas | Salir de las marcas |
| Barrido (de cerca, ≤ 4,5 m) | 0,7 s, echa el brazo atrás y marca una franja de 4,2 m | Un barrido bajo (1,3 m de alto) | Saltar o retroceder |
| Embestida | 1,1 s, se echa atrás y marca la franja de la carrera | Corre agachado a 9 m/s hasta 4 m más allá de donde estaba el héroe; solo hace daño hasta 1,5 m de altura; luego se queda jadeando 1,4 s (momento de castigarlo) | Subir a una repisa, salir de la franja o saltarla |
| Salto | 0,9 s, se agacha y marca dónde caerá | Si el héroe está lejos, cae encima de él; si está cerca, salta por encima y cae al otro lado. Al caer lanza dos ondas cortas | Salir de la marca y saltar las ondas |
| Derrumbe (solo fase 2) | 1,0 s, levanta los dos puños y marca cinco puntos | Caen rocas del techo una detrás de otra, con huecos entre ellas | Quedarse en un hueco |

**Fase 2** (vida ≤ 50 %): ruge durante 1,6 s sin hacer daño y le salen cristales en la espalda. A partir de ahí los
avisos duran ×0,8 (el Barrido queda en 0,56 s) y las pausas ×0,65 (1,3 s), entra el Derrumbe, y cada ataque tiene un
60 % de probabilidad de encadenar otro (nunca más de dos seguidos): Salto → Golpe, Barrido → Lluvia, Embestida → Salto,
Golpe → Lluvia, y Lluvia → Barrido o Golpe. Tras cada ataque o combo hay una recuperación (1–1,4 s) y una pausa: son
los momentos de castigarlo.

**Al vencerlo:** se arrodilla, la purificación sale de su cuerpo (onda limpiadora), y el cuerpo se queda arrodillado y
limpio como parte del escenario, sin colisión. Se abren las puertas, y
el altar da el **ESQUIVE** (roadmap 0ab, 2026-12-07; romper paredes sigue siendo FUERZA, de L8). Su veta de antes, *Corteza*, está en un altar al fondo del mirador (G12), junto a la pared reforzada. Si se vuelve a cargar la sala con el jefe ya vencido, el cuerpo aparece en el
punto de aparición del jefe, también sin colisión.

## Poderes: reliquia y explicación

Decisión del desarrollador (2026-12-02): un poder no se gana solo; se recoge, y el juego se para a explicarlo.

- **Reliquia.** Al ganarse un poder (las llaves de `Assets/Nucleo/Data/abilities.json`: PURIFICAR, LIANAS, LEER,
  FUERZA, SETAS, CARGA, PISOTON) aparece un cristal de la luz del planeta (ámbar con corazón turquesa, halo suave, unas motas,
  flota y gira despacio). Altar (G1, B8): reposa sobre el altar desde que la sala se carga. Jefe (B10, SETAS; el de
  G11 ya no da poder): baja por el rayo de luz hasta el altar cuando el jefe cae. Raíz o nodo (G6, B6): sale del nodo curado y se queda delante, a la altura del
  pecho. Tarda 1,2 s en asentarse y no se puede coger antes.
- **El poder solo se da al tocar la reliquia.** Fragmentos, vetas y recuerdos siguen como antes (aviso pequeño al tocar
  el altar o curar el nodo). LEER lo enseña el amigo: no hay reliquia, el panel se abre al terminar la conversación.
- **Recogida.** El mundo se congela (escala de tiempo 0, el gólem no responde), destello y anillo de chispas desde la
  reliquia, sonido `altar_pickup`; después, un panel del kit PixelUi: título "NUEVO PODER", el nombre en una losa
  encendida, una o dos líneas de qué hace y dónde importa, el control con la tecla en ámbar (o el botón del mando si lo
  último que se tocó fue el mando) y "Pulsa E para continuar" en Dim bajo el panel. Cierran E, Espacio, J, Intro o el
  botón sur del mando; las pulsaciones de los primeros 0,4 s del panel se ignoran. El botón que cierra no llega al juego.
- **Guardado.** La reliquia no tiene bandera propia: está en el mundo mientras su origen esté hecho (altar visible, nodo
  curado, jefe vencido) y la llave no se tenga. Tras morir o recargar sigue ahí; una partida antigua que ya tiene la
  llave no ve ninguna reliquia.
- Ejecuciones desatendidas (`-nucleoPilot`, `-nucleoShots`): el panel se cierra solo a los 3 s (`-nucleoPanelSeconds`).

## CARGA: los niveles de la carga (roadmap 0l, cambiado por 0s el 2026-12-07)

La carga normal no se alarga (`chargeTime` 0,6 s en `giant-motor.json`; las vetas la acortan) y se ve como siempre:
el gólem levanta los brazos y suena la carga, sin destellos ni temblor. Niveles:

| Nivel | Umbral (`giant-motor.json`) | Qué deshace | Aviso |
|---|---|---|---|
| Listo | `chargeReady` 0,4 de la carga (~0,24 s) | el nodo grande `N` | ninguno (decisión del desarrollador, 0s) |
| Hondo (solo con CARGA) | `chargeDeepTime` 2 s manteniendo | las raíces profundas `D` | a partir de ese momento el gólem tiembla entero (`golem-anim.json` `chargeTremble` 0,05, golpes duros izquierda/derecha), suena el tono grave (`charge_deep`), las grietas pasan al ámbar hondo del núcleo (`d97a3e`) con un latido doble y el núcleo destella |

Con CARGA, soltar antes de los 2 s no basta para `D`: las raíces se tensan como sin el poder. Antes del nivel hondo el
gólem no tiembla, así que los dos niveles quedan separados en el tiempo. Reglas puras en `PurifyCharge.cs`; pruebas en
`PurifyChargeTests`.

## Preguntas abiertas para el desarrollador

1. ¿Las cinco zonas y su orden?
2. ¿El amigo como llave "LEER" (puertas y mecanismos) basta, o quieres que sea jugable a ratos (pilar 3)?
3. ¿Jefes al final de cada zona (Grieta, Bosque, Lagos y el ser oscuro) o menos?
4. ¿Qué dan los fragmentos de núcleo: más vida, carga más rápida, radio mayor? (La vida ya está decidida, 2026-12-02:
   la dan las piedras de corazón, `design/sistemas/piedras-de-corazon.md`.)

## Pasadizos en el mapa (2026-12-03)

El mapa coloca cada sala justo detrás de la puerta que lleva a ella. Un atajo que cierra un bucle (la trampilla
G2.4 <-> G8.2) no puede dibujarse unido: sus dos extremos quedan lejos. Cada extremo de un par de puertas que el
trazado no consigue alinear (`MapLayout.Misaligned`, calculado, sin salas escritas a mano) lleva la misma marca
pequeña: un rombo hueco de 7×7 px de color hueso (`PixelUi.Passage`), nunca magenta. Solo se marca el extremo de una sala
visitada. La leyenda añade "Pasadizo" cuando hay alguna marca; si la leyenda llega hasta el nombre de la sala actual,
ese nombre sube a la línea del título de la zona.
