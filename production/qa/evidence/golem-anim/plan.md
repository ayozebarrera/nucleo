# Plan de animación del gólem jugable, por lotes

Objetivo: que Musgo tenga el nivel de movimiento y carácter de los jefes. Se mantienen el modelo y el aspecto
aprobados. Reglas: nada de escala ni giros como pose; el peso sale de poses reales; y la animación nunca añade latencia
de entrada (la anticipación va dentro de los tiempos que ya existen y el acompañamiento se solapa con el control).

Arquitectura (lote 1): `StoneGiant` (cuerpo, IK de brazos y piernas, cabeza, torso, musgo) ←
`GolemAnimator` (capas: reposo, locomoción con `FootPlanner`, salto, aterrizaje, giro, secundario) ←
`Resources/golem-anim.json` (poses clave con *easing*, clips de gestos y números) ← `GiantController`, que pone las
acciones encima. Las acciones de los lotes 2 y 3 se mueven al mismo sistema: clips en el JSON, capas aditivas y nada
de poses absolutas en código.

Vídeos y QA: `tools/qa/golem-anim.sh` (planos en `tools/qa/golem-anim-planos.txt` y `golem-anim-extra.txt`).

## Lote 1: locomoción y lo básico (hecho, 2026-12-06)

Reposo vivo, andar y correr sin patinar, arranque, frenada, giro, salto, aterrizaje, polvo, musgo con retraso y núcleo
con el esfuerzo. Ver `auditoria.md`.

Pendiente de este lote, para el desarrollador:
- **Sin escuchar ni jugar con mando**: el paso lento solo se ve con el stick a medias (`StrollTo` en el piloto). Con
  teclado siempre corre.
- **Dirección artística**: carrera baja y cargada hacia delante (agachado −0,08, inclinación −13°). Si se prefiere más
  erguida, bajar `loco.crouchRun` y `loco.leanRun` en el JSON.
- **El musgo colgante** es nuevo en la silueta (tres mechones de 1 px de ancho). Si no gusta, se quita con una línea
  (`AddMoss` en `ZoneGame`).

## Lote 2: combate (lo siguiente)

1. **Combo de 3 golpes distintos**: gancho del brazo cercano, revés del lejano (por fin trabaja el otro brazo) y un
   tercero a dos manos hacia abajo. Cada uno con anticipación dentro de `punchWindup` (0,05 s: hombro atrás, cadera que
   gira), extensión con la torsión del torso y el pie delantero que planta (*FootPlanner*), y acompañamiento que se
   solapa con `punchRecover`. El buffer del combo ya existe en el motor (`punchBuffer`).
2. **Golpe aéreo y golpe hacia arriba**, si el motor los distingue; si no, una variante en el aire.
3. **Daño**: sacudida en la dirección del golpe (torso y cabeza hacia atrás, un pie que retrocede para frenar el
   retroceso), sin escala, encima del parpadeo. Una variante para golpes fuertes.
4. **Muerte**: rodillas que ceden, apoyo en una mano y caída de lado hasta quedar enroscado como piedra (lo que ya hace
   el descanso). Luego la reaparición se "desenrosca".
5. **Hitstop**: congelar también la capa de animación (ahora solo para el motor), para que el impacto se lea.
6. Tests: tiempos de impacto iguales al fotograma de golpe del motor y ningún clip más largo que su ventana.

## Lote 3: cada poder

Por orden de uso: **purificar y carga** (concentración con respiración honda, núcleo que crece, golpe con todo el
cuerpo y rodillas), **embestida** (agachado de salida, zancada larga a la velocidad real con pies que no patinan,
frenada), **pisotón** (sin estirado por escala: piernas juntas, puños arriba), **lanzar** (cadera, hombro y muñeca en
cadena), **TREPAR en pared** (piloto que se quede deslizando, garra que rasca, salto de pared con impulso), **lianas**
(ya está bien; falta la entrada y la salida de la liana), **setas** (rebote con piernas que absorben y luego se lanzan),
**nadar y andar bajo el agua** (brazadas y paso lento con flotación, cabeza arriba) y **recogerse y descansar** (ya
enroscado; añadir respiración y brillo de las grietas).

## Lote 4: vida contextual

- Mira cosas cercanas: la cabeza sigue a Orin, a las criaturas, a los cristales y a los altares (la cabeza ya tiene
  articulación y solo falta el objetivo).
- Reacciona a Orin: saludo con la mano y mirada cuando habla. En el diálogo, gestos según la línea.
- Se sienta en los descansos (pose de transición antes de enroscarse) y se levanta sacudiéndose.
- Reacciones al entorno: se cubre la cabeza con un derrumbe, se tambalea en el borde de un precipicio, se sacude el
  agua al salir.
- Respiración agitada tras un combate y cansancio con poca vida.
