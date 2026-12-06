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

## Lote 2: combate (hecho, 2026-12-06)

Capa `GolemCombat` (datos en `golem-anim.json` → `combat`, 9 tests en `GolemCombatTests`). Todo va encima de la
locomoción y nunca toca el control:
- **Combo de 3 golpes distintos**: gancho con el brazo cercano, revés con el lejano (el torso se tuerce al revés) y un
  golpe a dos manos hacia abajo, el pesado. Cada golpe tiene tres poses clave (preparación, impacto y
  acompañamiento) sobre los tiempos del motor. La preparación cabe en los 0,05 s del windup y el impacto cae justo en
  el fotograma del golpe, así que no añade latencia. El acompañamiento y la vuelta al reposo siguen después, cuando
  el jugador ya controla (se solapan con andar, saltar o el golpe siguiente). Una pulsación hasta 0,4 s después del
  impacto encadena el golpe siguiente; el tercero vuelve a empezar el combo. Mientras golpea, los brazos dejan el
  balanceo de la carrera y los pies siguen plantados.
- **Golpe aéreo** propio, con las rodillas recogidas. No hay golpe hacia arriba ni hacia abajo en el motor: el ataque
  hacia abajo es el pisotón, que es del lote 3.
- **Hitstop**: congela también la pose, con una pequeña vibración (solo traslación). Si el golpe pesado conecta,
  dura 0,07 s en vez de 0,04 y levanta polvo.
- **Daño** según la dirección: un golpe de frente lo echa hacia atrás (barbilla arriba, brazos abiertos) y uno por la
  espalda lo inclina hacia delante. Entra en 0,04 s y se va en 0,3. No cambia el aturdimiento del motor.
- **Muerte**: el golpe, las rodillas que ceden, una mano al suelo y se enrosca como piedra, con un golpe de polvo y el
  núcleo apagándose. El fundido a negro espera 0,3 s más que antes (`combat.deathHold`) para que se vea.
- **Una sola bola de piedra** (`GolemCurl`, bloque `curl` del JSON): la misma pose enroscada para el descanso, la escena, el pisotón, la muerte y la reaparición, y un único movimiento de desenroscarse (`GolemCurl.Uncurler`, clip `uncurl`). El lote 3 pule el descanso con estas mismas piezas (entrar, respirar enroscado, salir y encajar en el sitio de descanso); el flujo del descanso no se ha tocado aún.
- **Reaparición**: empieza enroscado como piedra, apoya una mano, se levanta con una respiración y se sacude. El
  núcleo vuelve a brillar. Si el jugador ya se mueve, va tres veces más rápido: nunca hace esperar.
- QA: `-nucleoSaveAt sala,x,y` decide dónde se despierta tras morir, para que la reaparición salga en cámara. Los
  planos están en `tools/qa/golem-anim-combate.txt`, y `--cropx` encuadra las comparaciones.

Pendiente o sin comprobar: el combo con mando real, y si el golpe pesado conviene que también haga más daño (ahora
solo es visual más el hitstop; el remate de la veta Eco del puño sigue aparte). El parpadeo de invulnerabilidad tapa
la mitad de los fotogramas del gesto de daño.

## Lote 3: cada poder (lo siguiente)

Titular: **cada poder con anticipación, golpe y recuperación propios, como el combo**. Se pasan a clips de `golem-anim.json` las poses fijas y los `lerp` que quedan en `GiantController`, y el pisotón deja de estirarse por escala (`squash`).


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
