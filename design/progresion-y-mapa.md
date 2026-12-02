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
| 7 fragmentos de núcleo | Salas opcionales | Nada (mejoras: vida, carga…) | Rincones visibles pero inalcanzables |

## Orden (resultado del script)

PURIFICAR → LIANAS + LEER + recuerdo 1 → FUERZA → (caída al bosque) SETAS → CARGA + recuerdo 2 → AGUA → LANZAR +
recuerdo 3 → recuerdo 4 → final. Las 49 salas son alcanzables; **ninguna trampa**: desde cualquier sala, en cualquier
momento, se puede terminar el juego (comprobado; la comprobación se ha visto fallar con un grafo roto a propósito).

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
    G11["G11 Guardián de la grieta (jefe) ⟶ FUERZA"]
    G12["G12 Descenso"]
  end
  subgraph B["Bosque Hundido (bosque subterráneo, setas y raíces)"]
    B1["B1 Fondo del descenso"]
    B2["B2 Claro de setas muertas"]
    B3["B3 Bóveda de raíces"]
    B4["B4 Árbol hueco"]
    B5["B5 Nido corrompido"]
    B6["B6 Corazón del bosque ⟶ SETAS"]
    B7["B7 Copas"]
    B8["B8 Santuario del bosque ⟶ MEMORIA_2, CARGA"]
    B9["B9 Raíces profundas"]
    B10["B10 Guardiana del bosque (jefa)"]
    B11["B11 Nodo alto ⟶ FRAGMENTO"]
    B12["B12 Puerta antigua ⟶ FRAGMENTO"]
  end
  subgraph L["Lagos Turquesa (agua, corrientes)"]
    L1["L1 Orilla"]
    L2["L2 Cascada muerta"]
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
  G11 ---|FUERZA| G12
  G2 ---|AGUA| G10
  G10 ---|AGUA| L3
  G12 --> B1
  B1 --- B2
  B2 ---|FUERZA| B3
  B3 --- B4
  B4 ---|PURIFICAR| B5
  B5 --- B6
  B2 ---|SETAS| B7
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

## Preguntas abiertas para el desarrollador

1. ¿Las cinco zonas y su orden?
2. ¿El amigo como llave "LEER" (puertas y mecanismos) basta, o quieres que sea jugable a ratos (pilar 3)?
3. ¿Jefes al final de cada zona (Grieta, Bosque, Lagos y el ser oscuro) o menos?
4. ¿Qué dan los fragmentos de núcleo: más vida, carga más rápida, radio mayor?
