# Auditoría de animación del gólem jugable (Musgo), antes del lote 1

Fecha: 2026-12-06 (rama `golem-anim`). Motivo: comentario externo: "los jefes están muy pulidos, pero el gólem
protagonista no: tiene muy pocas animaciones y parece estático, como un modelo hecho solo para ver el mundo".

Vídeos "antes", grabados con la build de `main` (9da82928) a zoom real, en color, en P2 (pueblo):
`antes-idle.mp4`, `antes-locomocion.mp4`, `antes-salto.mp4` y `antes-combate.mp4` (golpe ×3, concentrar y purificar,
embestida, lanzar y pisotón). Se repiten con `tools/qa/golem-anim.sh --tag antes --app <build de main>`.

## Cómo estaba hecho

El gólem no tiene esqueleto. Son piezas rígidas del modelo CC-BY (`StoneGiant`): torso, dos brazos con IK de dos
huesos y **cada pierna de una sola pieza**, sin rodilla ni tobillo. La pose sale de `GiantController.Animate`, con
sinusoides y `lerp` sobre un `GiantPose`. A zoom real el gólem mide unos 50 píxeles de juego: 1 unidad del modelo son
unos 18 px, y casi todo lo que medía menos de 0,05 unidades no se veía.

## Estados, de lo que más daña a lo que menos

| # | Estado | Cómo se animaba | Problema |
|---|---|---|---|
| 1 | **Correr / andar** | Cada pierna era un poste que giraba ±24° desde la cadera (tijera). La fase avanzaba a `2,2 + 8,5·v` rad/s. Los brazos seguían una sinusoide con retraso. El cuerpo bajaba con `abs(cos)` | No había rodillas ni tobillos. La cadencia no dependía de la zancada, así que **los pies patinaban**. Parecía un muñeco que se arrastra, sin contacto, paso ni impulso |
| 2 | **Reposo** | Respiración de 0,012 unidades (menos de 1 px) y balanceo de pierna de 1,5° | **Estático**: la queja exacta del comentario. Sin gestos, sin cambios de peso ni respiración visible. El núcleo brillaba siempre igual |
| 3 | **Aterrizaje** | **Aplastamiento por escala** (`squash`, de 0,07 a 0,20 de la altura) y caída del torso | Se aplastaba como una goma, cosa que la regla del proyecto prohíbe. El torso se hundía dentro de unas piernas rectas. Solo salía polvo por encima de 7 m/s |
| 4 | **Salto** | El agachado era escala (`squash` 0,16) y el estiramiento también (−0,12). En el aire, tres poses fijas (subida, cumbre, caída) mezcladas por la velocidad vertical | Sin rodillas: el "agachado" era encoger la malla. En el aire, las piernas eran dos palos girados |
| 5 | **Giro** | Espejo en x en un solo fotograma | Cambio brusco (*pop*): el cuerpo saltaba de perfil a perfil |
| 6 | **Arranque y frenada** | Solo una inclinación de ±7° según la aceleración | No se veía el impulso al arrancar ni el pie que planta al frenar |
| 7 | **Golpe (combo)** | Una sola pose: puño atrás el 65 % del *windup* y lanzado el 35 %. Los tres golpes eran idénticos | Sin variación entre golpes ni acompañamiento de cadera y hombro. Parecía un brazo de grúa (lote 2) |
| 8 | **Daño** | Solo parpadeo de invulnerabilidad y retroceso del motor | Ninguna reacción del cuerpo (lote 2) |
| 9 | **Muerte y reaparición** | Sin pose propia | Lote 2 |
| 10 | **Poderes** | Concentrar: brazos arriba con temblor. Purificar: `lerp` de brazo alzado a puño en el suelo. Embestida: pose fija con las piernas a 30 rad/s. Lanzar: el brazo sale 0,22 s. Pisotón: enroscado y estirado por escala. Lianas: mano sobre mano (bien, `golem-escalada.md`). Pared (TREPAR): pose fija. Nadar o andar bajo el agua: pose de suelo o aire. Setas: salto normal. Descansar: enroscado | Cada poder es una pose fija o un `lerp`, sin anticipación ni acompañamiento. El pisotón usaba escala (lote 3) |
| 11 | **Movimiento secundario** | Ninguno | Nada colgaba ni oscilaba. El núcleo no reaccionaba al esfuerzo |

## Qué cambia el lote 1 (este)

- **Cuerpo**: piernas partidas en muslo, espinilla y pie (rodilla y tobillo medidos en la malla), con IK de dos huesos
  por pierna. La cabeza gira y asiente sobre la nuca. El torso tiene torsión y los hombros se mueven. Se eliminó el
  `squash` por escala: ahora es peso en las piernas (caderas abajo y rodillas dobladas, o piernas extendidas con el
  talón arriba). La pose de reposo es idéntica a la aprobada, y un test lo comprueba.
- **Pies plantados**: un pie apoyado no se mueve en el mundo. La cadencia sale de la velocidad
  (`v·apoyo/(2·zancada)`), y la zancada y la fase de vuelo crecen al correr. Un test comprueba que el deslizamiento
  es menor de 0,1 mm.
- **Reposo**: respiración con los hombros que suben (inspirar rápido, espirar lento, cada respiración distinta), el
  núcleo late con ella, cambios de peso con talón, y 5 gestos al azar (mirarse la mano, sacudirse el musgo, rodar el
  hombro, mirar alrededor, estirar la espalda). Se cortan en menos de 0,15 s en cuanto hay entrada.
- **Arranque, frenada y giro**: impulso con el pie de atrás, plantado de frenada con los brazos adelante y polvo, y
  giro con el pecho hacia la cámara (0,16 s). Las cajas de golpe cambian en el fotograma de la pulsación.
- **Salto y aterrizaje**: agachado con rodillas dentro de los 0,05 + 0,07 s que ya existían, extensión con las puntas
  de los pies, rodillas recogidas en la cumbre y piernas que buscan el suelo al caer. Al aterrizar, las rodillas
  absorben el golpe, más hondo cuanto más alta la caída, y sale polvo del material de la zona (`dust-poof`, ya
  coloreado por `FxMaterials`).
- **Secundario**: manos y cabeza con retraso en muelle, tres mechones de musgo que cuelgan y se balancean, y el núcleo
  que brilla más con el esfuerzo.
