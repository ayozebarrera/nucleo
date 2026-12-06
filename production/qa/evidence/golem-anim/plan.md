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

## Lote 3: poderes, lianas, pared y descanso (hecho, 2026-12-06)

Cada poder es un clip de `golem-anim.json` (`powers`) que empieza en el fotograma del evento del motor (sin latencia
añadida) desde la pose que se ve (clave `@`, sin saltos), con anticipación o golpe, y recuperación. Los que se
mantienen (carga, embestida, caída del pisotón) esperan en su pose mientras el motor sigue en esa acción.
Código: `Assets/Nucleo/Scripts/Movement/GolemPowers.cs` (`MovePlayer`, `ClimbFeet`, `RestLayer`). Tests:
`Assets/Tests/EditMode/GolemPowersTests.cs`. Plan de grabación: `tools/qa/golem-anim-poderes.txt`.

- **Purificar/CARGA**: recoge la luz en el pecho (rodillas que ceden), la sube sobre la cabeza y tiembla más cuanto más
  carga; el núcleo brilla con la carga; golpe con los dos puños en el suelo con todo el peso y se levanta.
- **Embestida**: hombro por delante, brazos recogidos, cabeza baja; los pies corren con el planificador de pasos
  a la velocidad real (antes, piernas a `sin(t·30)`); frena echándose atrás.
- **Lanzar** (delante y arriba): el brazo ya va latigueando al soltar la piedra (la piedra sale al pulsar), con cadera
  y talón detrás; recoge el brazo.
- **Pisotón**: rodillas arriba, cae con los pies por delante y los brazos arriba, impacto agachado con las manos al
  suelo. Ya no se estira por escala (`stompStretch`, `stompCurl` y `stompLegTuck` fuera de `giant-motor.json`).
- **Setas**: sale disparado con los brazos arriba y las piernas estiradas; luego encoge las rodillas.
- **TREPAR en pared**: deslizando, la mano que agarra la roca tiembla al rascar (más cuanto más rápido baja), el pie de
  atrás apoyado plano en la pared, la rodilla de delante arriba, mirada abajo, y polvo de la zona cada 0,14 s. Salto de
  pared: patada de las dos piernas contra la roca y el cuerpo lanzado hacia delante con los brazos.
- **Lianas**: los pies se agarran a la liana (no se mueven en el mundo mientras sujetan) y suben de uno en uno; colgado
  quieto, un pie se suelta y cuelga; el cuerpo cuelga bajo la mano más alta y se balancea al cambiar de mano; la cabeza
  mira la mano que busca el siguiente agarre.
- **Descanso**: camina los últimos pasos al asiento (antes saltaba de golpe al centro del altar), se sienta, se inclina
  y se enrosca en la piedra compartida (`GolemCurl`); en el bucle respira como piedra (sube y baja, y las grietas y el
  núcleo laten con la respiración); al levantarse usa el mismo desenroscado que la reaparición.

Sin comprobar a fondo: nadar y andar bajo el agua (no se tocó: pasa al lote 4).

## Lote 4: vida contextual

Titular: **el gólem reacciona a lo que le rodea**: mirada a lo cercano, gestos con Orin, el agua (brazadas, paso lento
con flotación, sacudirse al salir) y el cansancio.

- Mira cosas cercanas: la cabeza sigue a Orin, a las criaturas, a los cristales y a los altares (la cabeza ya tiene
  articulación y solo falta el objetivo).
- Reacciona a Orin: saludo con la mano y mirada cuando habla. En el diálogo, gestos según la línea.
- Se sienta en los descansos (pose de transición antes de enroscarse) y se levanta sacudiéndose.
- Reacciones al entorno: se cubre la cabeza con un derrumbe, se tambalea en el borde de un precipicio, se sacude el
  agua al salir.
- Respiración agitada tras un combate y cansancio con poca vida.
