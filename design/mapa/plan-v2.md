# Plan v2: mapa, poderes y enemigos (propuesta, 2026-12-02)

Estado: **propuesta para decidir**. Nada de esto está construido aún.

## Por qué

Al cambiar dónde se consiguen los poderes, las salas se quedaron igual. Las setas del bosque sin poder usarlas, el nido
pensado para la embestida y "purificar una seta → purificación profunda" ya no tienen sentido. Además el juego es un
paseo hasta el jefe: no hay enemigos. Antes de tocar salas se piensa el conjunto.

## Reglas de diseño

1. **Un poder grande por zona.** Se usa mucho en su zona antes de dar el siguiente. Cada poder tiene una razón dentro del
   mundo para estar donde está.
2. **Toda sala enseña, pone a prueba o premia algo.** Nada de corrupción "por estar". Lo que no se puede abrir aún se
   ve claramente distinto (promesa de volver).
3. **Enemigos en todas las zonas.** Entre 3 y 4 tipos por zona, que se aprenden de uno en uno y luego se combinan. El
   jefe examina lo aprendido.
4. **Purificar es el corazón.** Los enemigos son seres del planeta corrompidos. Al derrotarlos no mueren: la
   corrupción se suelta (raíces que se contraen) y el animal o la planta queda sano un instante y huye o se calma.
5. **Nunca daño forzado.** Con los poderes que tienes en ese punto, todo peligro del camino principal se puede evitar
   con habilidad.

## Poderes por zona (propuesta)

| Zona | Poder | Dónde y por qué |
|---|---|---|
| La Grieta | Purificar | G1, el altar donde despierta el gólem (tutorial) |
| La Grieta | Lianas | G6, curar la Raíz madre devuelve las lianas |
| La Grieta | Leer | El amigo (G9), sin reliquia |
| Bosque Hundido | **Setas** | A mitad de zona: curar el Corazón del bosque despierta las setas, que lanzan al gólem. Encaja: el bosque es de setas |
| Bosque Hundido | **Embestida** | Recompensa de la jefa cierva (B10). Abre el camino a los Lagos y secretos de vuelta en La Grieta |
| Lagos | Agua | Manantial |
| Lagos / Ruinas | **Purificación profunda (Carga)** | Más adelante: el núcleo aprende a cargar más hondo. Las raíces oscuras de la Grieta y el bosque se ven desde el principio como promesa |
| Lagos | Lanzar | Santuario del lago |

## La Grieta (12 salas): ritmo

1. **G1–G2:** purificar costras, primer enemigo (larva de costra) en G2, que no hace casi daño. Se aprende a golpear.
2. **G3–G4:** polillas de esporas (voladoras) y el pozo. Espinas que se saltan.
3. **G6:** Raíz madre → Lianas.
4. **G7–G9:** el eco (hub), el amigo enseña a leer, combinaciones larva + polilla, un brote espinoso (torreta) en G8.
5. **G11:** guardián (examen: esquivar, castigar, ritmo). Da su veta y abre el descenso.

Paredes reforzadas (embestida) y raíces oscuras (carga) se ven en la Grieta como **secretos de vuelta**.

## Bosque Hundido (12 salas): rediseño

1. **B1–B3:** el bosque con Purificar + Lianas. Nuevos enemigos uno a uno: escarabajo acorazado (solo se le daña por
   detrás o desde arriba) y raíz acechante (sale del suelo con aviso de grietas). Setas grises por todas partes: se ve
   que algo falta.
2. **B4–B5:** árbol hueco y nido (enjambre de luciérnagas corruptas). El nido se rehace para jugarse sin embestida.
3. **B6:** Corazón del bosque → **Setas**. La segunda mitad del bosque usa las setas (rebotes, alturas, combinadas
   con enemigos voladores).
4. **B7–B9:** copas (setas + polillas), santuario (recuerdo del gólem) y raíces profundas.
5. **B10:** jefa cierva → **Embestida**. Atajo de vuelta y salida hacia los Lagos.

## Enemigos (propuesta)

| Enemigo | Zona | Comportamiento | Cómo se vence |
|---|---|---|---|
| Larva de costra | Grieta | Repta por suelo y paredes, se da la vuelta en los bordes | 2 golpes |
| Polilla de esporas | Grieta | Vuela en ondas, se lanza en picado si te acercas (aviso: se encoge) | 1 golpe en el aire, castiga tras el picado |
| Brote espinoso | Grieta | Planta fija que escupe una semilla en arco cada pocos segundos | 3 golpes, o pasar entre disparos |
| Escarabajo acorazado | Bosque | Coraza frontal; carga corta si te ve | Golpe por detrás o caer encima |
| Raíz acechante | Bosque | Bajo el suelo, emerge donde estás tras un aviso de grietas | Golpe cuando asoma |
| Enjambre corrupto | Bosque | 4–6 luciérnagas que te rodean y se lanzan de una en una | Un golpe cada una |

Todos con aviso de ataque (≥ 0,4 s), daño 1 corazón, retroceso al golpearlos y purificación al derrotarlos (raíces que
se contraen, motas de luz, a veces un poco de vida). Los números van en datos (`Assets/Nucleo/Data/enemigos.json`).

## Cómo se prueba (como en Pilgrim)

- **Galería por pase:** un manifiesto con todas las salas y momentos clave (antes/después de purificar, enemigos,
  jefes). Se captura con la build principal (antes) y con la rama (después), al zoom real, oculto y sin sonido, y se
  comparan lado a lado antes de entregar.
- **Recorrido automático:** un piloto que juega la ruta principal de principio a fin por todas las salas (con
  invulnerabilidad para no morir, pero registrando cada golpe recibido). Falla si se atasca, si cae en un sitio sin
  salida o si una sala de la ruta obliga a recibir daño.
- **Lint de salas:** el validador avisa de lianas que acaban en el aire, bloques flotantes, daño forzado, plataformas
  que sobran y corrupción sin propósito (en curso).
- **Comprobaciones de interfaz:** abrir y cerrar cada pantalla (vetas, diálogo, panel de poder, pausa) combinadas con
  Esc y movimiento, para que nunca se quede el gólem bloqueado.
