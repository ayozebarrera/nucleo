# Progresión y mapa (PROPUESTA)

> Estado: **aceptado como base** por el desarrollador (2026-12-02): se construye sobre él y se revisa con la primera zona
> jugable delante. El amigo, de momento, **te sigue y abre cosas** (leer, mecanismos, grietas); no se controla.
> Borrador original del 2026-12-02. Todo lo que hay aquí es **propuesta** salvo lo que ya
> está en `design/concepto.md` § Decisiones. Datos: `design/mapa/grafo.json`. Análisis: `python3 tools/design/grafo.py`
> (el último resultado está en `design/mapa/analisis.txt`).

## Estado de construcción

- **La Grieta: jugable** (2026-12-02). 11 salas (G10, el Lago oscuro, necesita AGUA y queda para cuando existan los
  Lagos). Salas en `tools/design/salas_grieta.py` → `Assets/Nucleo/Data/Zones/grieta.json`. Pruebas en
  `production/qa/evidence/grieta/`.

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
| Pueblo (prólogo) | 5 | La huida del laboratorio con el amigo. No se vuelve. | — |
| La Grieta | 12 | Cueva de musgo donde encontraron al gigante (la sala de la prueba 03) | Purificar, lianas, leer, fuerza (jefe) |
| Bosque Hundido | 12 | Bosque subterráneo de raíces y setas | Setas, carga profunda |
| Lagos Turquesa | 10 | Lagos y corrientes | Agua limpia, lanzar |
| Ruinas | 7 | El pueblo de piedra del gigante: la memoria | El último recuerdo |
| El Núcleo | 3 | El ser oscuro y el final con elección | — |

**49 salas.** A unos 5–7 minutos por sala de media (contando volver atrás) son 4–6 horas, el objetivo de entrada.

## Llaves

| Llave | Dónde | Qué abre | Cómo se ve antes de tenerla |
|---|---|---|---|
| PURIFICAR | G1 (la grieta bloqueada, tutorial) | Costras y cristales pequeños | La entrada de la grieta tapada |
| LIANAS | G6 Raíz madre (purificarla) | Paredes con lianas secas se vuelven trepables | Lianas grises y secas por todas partes |
| LEER | G9 Santuario (el amigo aprende) | Puertas antiguas y mecanismos | Puertas con inscripciones |
| FUERZA | G11 jefe de la Grieta | Paredes reforzadas, bloques grandes | Paredes agrietadas con refuerzo |
| SETAS | B6 Corazón del bosque | Setas que rebotan muy alto | Setas mustias y grises |
| CARGA | B8 Santuario del bosque | Corrupción profunda | Venas gruesas magenta desde la Grieta |
| AGUA | L4 Manantial | Bucear, corrientes | Agua turbia magenta, quieta |
| LANZAR | L6 Santuario del lago | Nodos lejanos o altos | Nodos de corrupción fuera de alcance |
| 4 recuerdos | G9, B8, L6, R4 | El descenso final | — |
| 7 fragmentos de núcleo | Salas opcionales | Nada (cada 2 abren una grieta para vetas, `design/sistemas/vetas.md`; la vida máxima sube con las piedras de corazón, `design/sistemas/piedras-de-corazon.md`) | Rincones visibles pero inalcanzables |

## Orden (resultado del script)

PURIFICAR → LIANAS + LEER + recuerdo 1 → FUERZA → (caída al bosque) SETAS → CARGA + recuerdo 2 → AGUA → LANZAR +
recuerdo 3 → recuerdo 4 → final. Las 49 salas son alcanzables; **ninguna trampa**: desde cualquier sala, en cualquier
momento, se puede terminar el juego (comprobado; la comprobación se ha visto fallar con un grafo roto a propósito).

## Salas de descanso (2026-12-03)

Decisión del desarrollador, como los bancos de Hollow Knight: cada altar de descanso `S` está en una sala propia, pequeña, sin enemigos ni peligros (espinas, jefe). Hoy: G1, G9, **G13** (sobre la entrada de G4) en La Grieta; B8 y **B13** (junto a B4) en el Bosque. El lint de salas lo vigila (`descanso-con-peligro`, `tools/design/check_rooms.sh`). Una partida guardada en G4 o B4 antes del cambio despierta en su sala de descanso (`restRoom`). El refugio del altar (radio sin ataques) se quitó: ya no hace falta.

## Vueltas atrás

- **Lago oscuro** (G10, en la Grieta): se ve desde la primera zona y se abre con el AGUA de los Lagos; además es un atajo
  Grieta ↔ Lagos.
- **Nodo alto** del Corazón del bosque (B11): con LANZAR.
- **Raíces profundas** (B9) ↔ **Corriente** (L9): atajo bosque ↔ lagos al tener AGUA.
- **Puerta antigua** del bosque (B12) con LEER, que además sube de vuelta a la Grieta con LIANAS.

Son pocas todavía (4). Un metroidvania bien valorado suele tener más: es lo primero que propongo ampliar cuando el
reparto de zonas esté aceptado.

## Mapa

```mermaid
flowchart TB
  subgraph P["Pueblo (prólogo: la huida)"]
    P1["P1 Laboratorio"]
    P2["P2 Pasillos"]
    P3["P3 Plaza"]
    P4["P4 Puerta norte"]
    P5["P5 Camino a la grieta"]
  end
  subgraph G["La Grieta (cueva de musgo, donde encontraron al gigante)"]
    G1["G1 Entrada bloqueada ⟶ PURIFICAR"]
    G2["G2 Sala del musgo"]
    G3["G3 Pozo vertical"]
    G4["G4 Galería de cristales"]
    G5["G5 Repisa alta ⟶ FRAGMENTO"]
    G6["G6 Raíz madre ⟶ LIANAS"]
    G7["G7 Cámara del eco"]
    G8["G8 Grieta estrecha"]
    G9["G9 Santuario de la grieta ⟶ MEMORIA_1, LEER"]
    G10["G10 Lago oscuro ⟶ FRAGMENTO"]
    G11["G11 Guardián de la grieta (jefe) ⟶ veta corteza"]
    G12["G12 Descenso"]
  end
  subgraph B["Bosque Hundido (bosque subterráneo, setas y raíces)"]
    B1["B1 Fondo del descenso"]
    B2["B2 Claro de setas muertas"]
    B3["B3 Bóveda de raíces"]
    B4["B4 Árbol hueco"]
    B5["B5 Nido corrompido"]
    B6["B6 Corazón del bosque ⟶ CARGA"]
    B7["B7 Copas"]
    B8["B8 Santuario del bosque ⟶ MEMORIA_2, fragmento"]
    B9["B9 Raíces profundas"]
    B10["B10 Guardiana del bosque (jefa) ⟶ FUERZA"]
    B11["B11 Nodo alto ⟶ FRAGMENTO"]
    B12["B12 Puerta antigua ⟶ FRAGMENTO"]
  end
  subgraph L["Lagos Turquesa (agua, corrientes)"]
    L1["L1 Orilla"]
    L2["L2 Cascada muerta ⟶ SETAS"]
    L3["L3 Lago turquesa"]
    L4["L4 Manantial ⟶ AGUA"]
    L5["L5 Fondo del lago"]
    L6["L6 Santuario del lago ⟶ MEMORIA_3, LANZAR"]
    L7["L7 Islotes"]
    L8["L8 Guardián del lago (jefe) ⟶ FRAGMENTO"]
    L9["L9 Corriente"]
    L10["L10 Cueva de ecos ⟶ FRAGMENTO"]
  end
  subgraph R["Ruinas del pueblo de piedra (la memoria del gigante)"]
    R1["R1 Puertas del pueblo antiguo"]
    R2["R2 Calle de estatuas"]
    R3["R3 Templo"]
    R4["R4 Archivo ⟶ MEMORIA_4"]
    R5["R5 Forja"]
    R6["R6 Torre ⟶ FRAGMENTO"]
    R7["R7 Pozo del núcleo"]
  end
  subgraph N["El Núcleo (final)"]
    N1["N1 Antecámara"]
    N2["N2 El ser oscuro (jefe)"]
    N3["N3 El núcleo"]
  end
  P1 --- P2
  P2 --- P3
  P3 --- P4
  P4 --- P5
  P5 --> G1
  G1 ---|PURIFICAR| G2
  G2 --- G3
  G3 ---|PURIFICAR| G4
  G3 ---|LIANAS| G5
  G4 --- G6
  G6 ---|LIANAS| G7
  G7 --- G8
  G8 --- G2
  G7 --- G9
  G7 ---|LIANAS| G11
  G11 --- G12
  G2 ---|AGUA| G10
  G10 ---|AGUA| L3
  G12 --> B1
  B1 --- B2
  B2 --- B3
  B3 --- B4
  B4 ---|PURIFICAR| B5
  B5 --- B6
  B2 ---|LIANAS| B7
  B7 --- B8
  B4 ---|CARGA| B9
  B9 --- B10
  B6 ---|LANZAR| B11
  B1 ---|LEER| B12
  B12 ---|LIANAS| G7
  B10 --- L1
  L1 ---|CARGA| L2
  L2 --- L3
  L3 ---|SETAS| L4
  L3 ---|AGUA| L5
  L5 --- L6
  L1 ---|LANZAR| L7
  L7 --- L8
  L5 ---|AGUA| L9
  L9 ---|AGUA| B9
  L3 ---|LEER| L10
  L8 ---|FUERZA| R1
  R1 --- R2
  R2 ---|LEER| R3
  R3 --- R4
  R2 ---|FUERZA| R5
  R5 ---|LANZAR| R6
  R3 ---|CARGA + LANZAR| R7
  R7 -->|MEMORIA_1 + MEMORIA_2 + MEMORIA_3 + MEMORIA_4| N1
  N1 --- N2
  N2 --- N3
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
héroe, y el guardián no la pisa: se mueve solo entre x 22 y 43,5. A la derecha están la pared reforzada (F) y la salida a G12.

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
el altar da FUERZA y la veta *corteza*. Si se vuelve a cargar la sala con el jefe ya vencido, el cuerpo aparece en el
punto de aparición del jefe, también sin colisión.

## Poderes: reliquia y explicación

Decisión del desarrollador (2026-12-02): un poder no se gana solo; se recoge, y el juego se para a explicarlo.

- **Reliquia.** Al ganarse un poder (las llaves de `Assets/Nucleo/Data/abilities.json`: PURIFICAR, LIANAS, LEER,
  FUERZA, SETAS, CARGA, PISOTON) aparece un cristal de la luz del planeta (ámbar con corazón turquesa, halo suave, unas motas,
  flota y gira despacio). Altar (G1, B8): reposa sobre el altar desde que la sala se carga. Jefe (G11): baja por el rayo de
  luz hasta el altar cuando el guardián cae. Raíz o nodo (G6, B6): sale del nodo curado y se queda delante, a la altura del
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
