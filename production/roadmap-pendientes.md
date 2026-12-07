# Roadmap: lista de pendientes

> Lista viva del juego. Se actualiza en cada hito, para no perder nada si se corta la sesión.
> Última actualización: 2026-12-05.
> Estados: **[en marcha]**, **[siguiente]**, **[cola]**, **[decide el desarrollador]**, **[jugar/escuchar]**.

## 0. Cola actual (2026-12-05, tarde)

**Orden acordado (2026-12-07):** (1) dash/esquive 0o; (2) bloqueantes: 0k altares, 0n quitar crowd, 0d pisotón a jefes, 0o N2 flotando, 0j vida, 0m avisos de la serpiente a 1,5 s; (3) legibilidad: 0m cabeza y rebote, 0n pulso de pilares, 0l carga. Luego el desarrollador hace otra pasada de jefes. **Limpieza para itch (0a, 0b, 0c, 0e, 0g, 0h): NO hacer hasta que el desarrollador confirme que los jefes están bien.**

0a. **Prueba de jefes del desarrollador (2026-12-07), PENDIENTE, no hacer hasta que lo pida:** LANZAR sin el poder no debe hacer nada. Ahora `GiantController.cs:330` reproduce el gesto de lanzar (la mano se mueve) aunque no se tenga LANZAR; solo la piedra comprueba el poder. Arreglo: un `Func<bool> HasLanzar` como `HasAgua`, y sin poder no hay ni gesto ni evento.
0b. **Versión definitiva para itch (2026-12-07), PENDIENTE:** quitar del juego todo lo que sea de prototipo o desarrollo. Hay que quitar la entrada "Prototipo de movimiento" del menú de pausa (`ui.pause.prototype`, `PauseMenu.Choice.Prototype` en `ZoneGame.cs:3324`, `scene == "movimiento"` en `ZoneGame.cs:451`) y sacar la escena MovementPrototype de la build. Hay que revisar también otros textos o pantallas de desarrollo que vea el jugador: etiquetas de prueba, menús de depuración y escenas de prueba en la build.
0c. **Opciones de control (2026-12-07), PENDIENTE:** "Clásico (Hollow Knight)" pasa a "Clásico" (`ui.options.layout.classic` en es/en). Hay que revisar que no se nombre ningún otro juego en los textos del jugador.
0d. **HECHO (2026-12-07, rama jefes-pasada):** el pisotón en un jefe enfrascado es un puñetazo (`IStompableBoss`, `BossBlowDamage` con los nudillos), con hitstop y rebote; en armadura rebota sin daño. **El pisotón no daña a los jefes (2026-12-07), PENDIENTE:** `pisoton.md` §3.5 dice que a los jefes les hace el daño de un puñetazo (`punchDamage × punchDamageMult × stompDamageMult`), con rebote. Pero `ZoneGame.OnStompFoot` solo prueba con `Enemy.TryStomp`, y los jefes (`ForemanBoss`, `WardenBoss`, `DrownedBoss`, `ShadowBoss`…) son `IPunchable`, no `Enemy`. Hay que comprobar la caja de daño expuesta, aplicar el daño, el hitstop y el rebote, y probarlo en todos los jefes.
0e. **Panel NUEVO PODER del pisotón (2026-12-07), A REVISAR:** `pisoton.md` dice "S + J", pero eso es del teclado alternativo; en el clásico es ↓ + X. Hay que comprobar que el panel muestra la tecla del teclado que use el jugador.
0f. **Jefes probados (2026-12-07):** G11, B10 y M3 (el Ahogado) están bien. El Ahogado costó 2 intentos y se ganó con 1 vida: dificultad buena, no tocar.
0g. **Animación de LANZAR (2026-12-07), PENDIENTE, mejorar y si no sale se queda:** la piedra no sale de la mano (el origen fijo es `originUp 1.9` y `originForward 0.4` en `lanzar.json`; debería salir del hueso de la mano en el fotograma de suelta) y el gesto es soso. Ideas: un amago atrás muy corto, un latigazo del brazo, un destello o polvo en la mano al soltar, la piedra con un giro y una estela más viva, y un impacto con más chispa. La velocidad de respuesta está bien: NO añadir retardo.
   **Decidido (2026-12-07):** LANZAR no hace daño a enemigos ni a jefes, para que no se abuse de él. Es solo una llave para explorar (nodos lejanos o altos). Al pegar a un enemigo, solo chispa, como ahora.
0h. **F6: el gólem flota sobre el hueco del suelo (2026-12-07), PENDIENTE:** la colisión no sigue la forma dibujada. Al entrar poco a poco en el hueco, tarda en caer y se queda en el aire (`production/qa/evidence/playtest-2026-12-07/f6-golem-en-el-aire.png`). Hay que mirar si el suelo dibujado (las curvas) baja más que las celdas de colisión, o si la caja del gólem se apoya en el borde por los lados (`OverGround` y la anchura de `BodySize`). Arreglar en F6 y buscar el mismo desajuste en otras salas (¿un lint de "suelo dibujado frente a colisión"?).
0i. **F6: el golpe que no se ve (2026-12-07), PENDIENTE:** después de una embestida, al acercarse a pegarle, algo le quita vida al jugador y no lo ve. Es la respuesta "anti-pegado" (`CrowdGuard`, bloque `crowd` de `capataz.json`): con `hits: 2` (por defecto 5) responde tras solo 2 puñetazos seguidos. Hay un aviso de 0,5 s que solo se ve como una leve inclinación hacia atrás y un brillo, y después un estallido a sus pies de 1 corazón (2,4 m a cada lado, 1,4 m de alto: se salta). Además se come la ventana de castigo de la embestida. Propuesta: subir `hits` a 3–4 (como los demás jefes), no responder durante el castigo de una embestida o un mazazo (que la ventana sea generosa, regla de Ritmo), y un aviso que se lea: pose clara (recoge los brazos, pisa fuerte), grietas y chispas en el suelo a sus pies con la paleta (sin halo redondo), y el sonido de aviso más marcado. Revisar el `crowd` del resto de jefes por lo mismo.
   **Confirmado por el desarrollador (2026-12-07):** el aviso del estallido es demasiado sutil y debe saltar a los 3–4 golpes. Hacer la propuesta tal cual.
0k. **HECHO (2026-12-07, rama jefes-pasada):** altar `K` en M3, F6, L8 y R9, lint `jefe-sin-altar`, y el piloto (`jefes.sh`) se sube al altar y dice `recompensa=OK|falta:|sin-altar:`. **GRAVE: los jefes nuevos no dan su poder (2026-12-07), PENDIENTE, PRIORIDAD 1:** al vencer al Capataz no apareció el panel de NUEVO PODER y las raíces profundas de F5 no se pueden quitar. Causa: el poder baja por un rayo de luz sobre el altar (`K`, `AltarEntity`) que `OnBossDefeated` activa, y solo G11 y B10 tienen altar en su rejilla. M3 (LANZAR), F6 (CARGA), L8 (FUERZA) y R9 (MEMORIA_4) no lo tienen, así que el `gives` de la sala nunca se entrega y la partida se atasca. Arreglo: poner un altar en cada sala de jefe que dé algo (y que N2 no lo necesite) y un lint "sala de jefe con gives y sin altar". Probarlo venciendo a cada jefe en la build (el piloto de `jefes.md` vence pero no comprueba la recompensa: añadir esa comprobación).
0l. **HECHO (2026-12-07, rama jefes-pasada):** niveles "listo" (0,4) y "hondo" (1, con CARGA) con destello de grietas, núcleo, tono y parón del temblor; las `D` piden el hondo; el temblor y el brillo del núcleo no se veían (suavizado de pose y la barra del pecho los borraban), arreglado (progresion-y-mapa.md § CARGA). **Purificar frente a purificar profundo: aviso de "ya puedes soltar" (2026-12-07), PENDIENTE:** ahora la carga solo se nota en que el gólem tiembla y el núcleo brilla cada vez más (`GiantController.cs:486` y `:585`); no hay ningún momento claro de "cargado". Además las raíces profundas (`D`) se limpian con CUALQUIER carga si se tiene CARGA (`CanCleanse`), y el nodo grande (`N`) pide 0,4. Propuesta: (1) un umbral visible y audible, un destello corto del núcleo con un golpe de luz que recorre las vetas del cuerpo, un tono seco y un pequeño parón del temblor, cuando la carga llega a lo que limpia el nodo grande; (2) con CARGA, un segundo nivel "profundo" a carga completa con su propio aviso (un color o latido distinto en las vetas y un tono más grave), y que las raíces profundas pidan ese nivel. Así purificar y purificar profundo se diferencian y el jugador sabe cuándo soltar. Rápido: sin alargar `chargeTime`.
   **Visto por el desarrollador (2026-12-07):** mientras carga, el gólem NO tiembla ni el núcleo brilla más; solo levanta los brazos y suena algo. El temblor (`chargeTremble`) y el brillo (`chargeCore`) están en el código pero no se ven: hay que averiguar si están rotos o si son demasiado sutiles. Propuesta aprobada.
0m. **HECHO (2026-12-07, rama jefes-pasada):** avisos a 1,5 s, ataques elegidos según dónde está el gólem (nuevo lance bajo el agua, sin rincón seguro), destello turquesa en 3 pasos y sonido cuando la cabeza se puede tumbar, rebote en placas como fallo (sin hitstop, retroceso, chispa fría, clang) y golpe en la cabeza más fuerte; el rebote igual en todos los jefes. **L8, la Serpiente: muy difícil y muy rápida (2026-12-07), A REVISAR:** el desarrollador no consigue vencerla. Falta saber qué ataque le cuesta (preguntar). Revisar avisos (que sean cortos pero que se lean), el encadenado y las ventanas de castigo (generosas, regla de Ritmo). Ojo: en `jefe.sh` el gólem llega sin las mejoras que tendría a esas alturas.
   **Rincón seguro (2026-12-07):** en la esquina de abajo a la izquierda de L8 la serpiente nunca ataca; va a por las plataformas vacías. Tiene que ser más lista: elegir el ataque según dónde está el gólem (`SerpentBrain`), con al menos un ataque que llegue a cada sitio transitable de la sala (orillas, rincones, agua), y en ningún caso atacar donde no hay nadie. Añadir una prueba: el gólem quieto en cada rincón recibe un ataque en pocos segundos.
   **La cabeza avisa del golpe en el aire (aprobado 2026-12-07):** en el punto alto del salto (`DiveLeap`, cuando ya se puede derribar), la cabeza brilla o destella con los tres pasos turquesa del cristal (sin halo redondo) y suena algo corto, para enseñar "pégame ahora". Ahora la táctica (derribarla en el aire y castigarla aturdida, ×2) no se descubre sola.
   **Cuerpo blindado que no se entiende (2026-12-07):** solo la cabeza recibe daño; el cuerpo es "armadura de cristal" y desvía el golpe con una chispa y el sonido `deep_reject` (`CrystalSerpent.ResolvePunch`). Pegando "a lo loco" la vida no siempre baja y el jugador no sabe por qué. Hay que hacer muy distinto el golpe que entra (destello de la cabeza, número o trozos de cristal, golpe seco) del que rebota (un rebote claro del puño hacia atrás, chispa blanca o fría, un "clanc" metálico, las placas que brillan un instante), y que la cabeza se lea como el punto débil (más clara, con grietas o el núcleo visible).
   **Confirmado por el desarrollador:** al pegar en el cuerpo, el juego dice "estás pegando". El rebote devuelve `true` como un golpe bueno (mismo parón, chispa y sacudida), así que se siente igual. El rebote tiene que sentirse como un fallo: sin el parón de impacto, el gólem echado atrás, y un sonido y una chispa claramente distintos. Mirar lo mismo en los demás jefes con partes blindadas (los rebotes de `CrowdGuard.Deflect` y la Serpiente).
   **Avisos de la serpiente a 1,5 s (decidido por el desarrollador 2026-12-07):** `diveTelegraph` 1,0 → 1,5, `sweepTelegraph` 1,0 → 1,5 y `spitTelegraph` 0,9 → 1,5 en `serpiente.json` (comprobar que la fase 2 con su multiplicador sigue por encima del mínimo y que no queda lenta). Es una excepción a la regla de Ritmo, pedida a mano: probar y que el desarrollador lo confirme.
0n. **HECHO (2026-12-07, rama jefes-pasada):** `crowd` apagado en todos los jefes; el pulso de pilares avisa con grietas de runas en el suelo en 3 pasos y un sonido nuevo más claro. **R9: daño que no se ve (2026-12-07), PENDIENTE:** caminando y esquivando, algo "como un pisotón" le quita vida al desarrollador. Hay dos candidatos: (a) el estallido anti-pegado (`crowd` de `centinela-jefe.json`: `hits` 2 y `closeTime` 1,5 s, así que salta solo por estar cerca 1,5 s aunque no le pegue; aviso de 0,5 s casi invisible), el mismo fallo que F6 (0i); (b) el pulso de runas de los pilares en la fase 2 (cada `pillarCycle` 6 s, aviso de 0,7 s, 2,6 m de ancho y 2,2 m de alto alrededor de cada pilar). Arreglo: igual que en 0i para el `crowd` (3–4 golpes, `closeTime` más alto, aviso con pose, grietas y chispas, y sonido claro) y un aviso del pulso que se lea en el suelo junto al pilar. Revisar el `crowd` de TODOS los jefes.
   **Confirmado y criterio del desarrollador (2026-12-07):** es el estallido anti-pegado. "Penaliza al jugador por lo único que puede hacer, pegarle. La penalización debería ser no esquivar sus ataques; estos pisotones sin que se noten y tan rápidos son demasiado injustos." Propuesta: en TODOS los jefes el `crowd` deja de hacer daño. Pasa a ser un empujón que te aparta (sin corazones), salta tras 4 golpes seguidos (nunca por solo estar cerca: fuera `closeTime`, o muy alto), con un aviso claro de al menos 0,6 s (pose, grietas y chispas en el suelo, y sonido), y nunca dentro de una ventana de castigo. El daño queda solo para sus ataques de verdad.
   **DECIDIDO (2026-12-07): quitar el estallido anti-pegado de momento en TODOS los jefes** (`crowd.enabled: false` en cada JSON de jefe; sin pose ni golpes que rebotan por él). Sustituye a la propuesta del empujón y al 0i. Comprobar después que los jefes no se quedan "comiendo puñetazos" sin responder; si pasa, se mira entonces.
0o. **(1) HECHO (2026-12-07, rama jefes-pasada):** las losas de N2 llegan hasta su plano (z 2,6), ya no flota. **N2, la Sombra (2026-12-07), PENDIENTE:** (1) empieza casi flotando, sin apoyarse en el suelo: pegarla al suelo. (2) Es muy dura ("me ha reventado vivo"): falta saber qué ataque; revisar con 0j (vida) y con el crowd quitado. (3) **HECHO (2026-12-07): la embestida es un dash como el de HK** (rama dash-esquive): 26 m/s × 0,26 s (~6,2 m) con frenada corta, enfriamiento 0,2 s, invulnerable todo el dash + 0,08 s, atraviesa enemigos y jefes sin acabar dentro, en el aire una vez por salto, copias en ámbar, estelas, polvo y empujón de cámara (production/qa/evidence/dash/). Revisar a mano el tacto y la veta Alud (vetas.md § 4.1). Antes: : ahora es 13 m/s durante 0,3 s (unos 3,9 m) con 0,45 s de espera, sin invulnerabilidad y sin daño. Solo rompe lo que es `IRammable` (paredes reforzadas, compuertas, cristal) y contra N2 sirve para el choque de frente en su copia. El desarrollador quiere mejorarla: pendiente de decidir cómo (ver la conversación).
   **DECIDIDO (2026-12-07): la embestida pasa a ser un esquive con invulnerabilidad, como el dash de Hollow Knight, para empezar.** Invulnerable durante la carrera, atraviesa ataques y cuerpos de enemigos y jefes (que el jefe no la frene), y sigue rompiendo lo `IRammable`. El desarrollador la siente "súper lenta" y casi no atraviesa al jefe, aunque el código dice 13 m/s × 0,3 s = 3,9 m: el gólem mide ~2,2 m y un jefe 2,2–3 m de ancho, así que 3,9 m no basta para pasar al otro lado, y además el cuerpo del jefe la bloquea. Medirla en la build (distancia y tiempo reales, si la animación `moves.Hold` la hace parecer lenta) y subir alcance y velocidad para que pase con holgura a un jefe (p. ej. ~6 m en ~0,25 s), con estela o fantasmas del gólem que vendan la velocidad (no un halo). En el aire también, una vez por salto, como HK. Comprobar la copia de N2 (`TryClash`) con el nuevo esquive.
0p. **Segunda pasada de jefes (2026-12-07):** G11 bien. B10: con las setas, el pogo (pisotón y rebote) permite abusar y reventarla. Al desarrollador no le parece mal si se descubre. Propuesta: dejarlo como premio de habilidad, pero que el pisotón a jefes valga ×0,6 de un puñetazo (`stompDamageMult`; `pisoton.md` dice que en cadena debe hacer menos de la mitad del daño por segundo del puño). **HECHO:** `pisoton.json` `stompDamageMult` 1,0 → 0,6 (solo jefes; los enemigos van por `stompHits`).
0q. **HECHO (2026-12-07, rama jefes-pasada2):** el escupitajo ya no pide distancia para elegirse (se alterna con el pisotón, nunca dos iguales seguidos); si el gólem está a menos de `spitMinDistance` 4 m, el último salto de la cadena la aleja (o la pasa por encima si tiene pared detrás) y escupe. Mismo daño, aviso y 2/3 globos. Con el gólem pegado a ella escupe ~1 de cada 2 ataques (prueba). 0q. **M3, segunda pasada (2026-12-07):** el poder aparece en el altar (Lanzar), OK. Los escupitajos apenas suponen amenaza: hacerlos "un poco más estresantes". Propuesta: `spitCount` 2 → 3 (en fase 2, 4), `spitSpacing` 3,2 → 2,6 para que cubran más suelo, y que alguno caiga donde estará el gólem (adelantándose a su carrera), no solo donde está. Aviso igual (0,5 s). PENDIENTE.
   **Aclaración del desarrollador:** lo que pide es que lo USE más (solo lo hizo 1 o 2 veces en todo el combate). El escupitajo solo se elige con el gólem a `spitMinDistance` 4 m o más; de cerca nunca sale. Hacer: que salga más a menudo (más peso en la elección, bajar `spitMinDistance` o que dé un salto atrás para escupir), sin cambiar su daño. Lo de 3 o 4 globos, como opción secundaria.
0r. **HECHO (2026-12-07, rama jefes-pasada2, falta que lo pruebe el desarrollador):** con el gólem en la pasarela, las lianas o un crisol, el Capataz solo usa la lluvia de escoria apuntada a él (aviso 1 s); crisol colgado a la derecha de la pasarela: puñetazo a la argolla, vuelca en 0,45 s, si está debajo se quema como en los crisoles (`burnStun`, ×2), si no charco 5 s y recarga 14 s (jefes-mecanicas.md F6). Prueba "gólem quieto en cada sitio = ataque en ≤ 6 s". El piloto se quedaba en el crisol izquierdo porque nunca saltaba al andar hacia el jefe; ahora salta el escalón y gana con `recompensa=OK` (CARGA). 0r. **F6, segunda pasada (2026-12-07): sitio seguro arriba.** Si el gólem sube por las lianas a la pasarela alta, el Capataz nunca le alcanza: "se queda tonto lanzando el mismo ataque una y otra vez". Como en L8 (0m), tiene que tener al menos un ataque que llegue a cada sitio por el que se pueda mover el gólem. Ideas: cuando el gólem está arriba, sacude las cadenas o golpea los pilares para que la pasarela tiemble y le tire abajo, o la lluvia de escoria (`slag`) cae sobre la pasarela, o lanza un trozo de escoria en arco. Además, que no repita el mismo ataque en bucle cuando no sirve. Añadir la prueba de "gólem quieto en cada sitio = le atacan en pocos segundos" a todos los jefes.
   **Solución elegida (2026-12-07):** según el diseño (salas-repetitivas.md), la pasarela libra la embestida y las ondas, NO la escoria. Con el gólem arriba, el Capataz elige la lluvia de escoria apuntada a la pasarela (con su aviso de 1 s) y nunca repite un ataque de suelo que no le llega. Nada de mecánicas nuevas.
   **CAMBIO DE DECISIÓN (2026-12-07), opción B:** el desarrollador dice que la embestida se esquiva saltando, así que subir tiene que tener otro sentido. **El crisol colgado:** desde la pasarela, un puñetazo a la cadena del gran crisol del fondo de la fragua (hoy decorado, colgado sobre el centro) lo vuelca. Si el Capataz está debajo, la escoria le cae encima: quemado y aturdido como en los crisoles del suelo (`burnStun`, golpes ×2). Si no está debajo, se derrama en el suelo (charco que quema un rato) y el crisol tarda en volver a subir y llenarse (recarga larga). Aviso claro de la zona de caída (sombra y goteo). La escoria sigue cayendo sobre la pasarela para que no sea un sitio seguro. Probar y que el desarrollador decida si se queda.
0s. **HECHO (2026-12-07, rama jefes-pasada2):** carga normal como antes (brazos y su sonido; sin destello "listo", sin tono, sin temblor ni núcleo creciente); con CARGA el nivel hondo llega a los `chargeDeepTime` 2 s de mantener (`giant-motor.json`): desde ahí tiembla, suena `charge_deep` y las vetas pasan a ámbar hondo. `D` pide el hondo, `N` sigue en 0,4. Textos es/en y progresion-y-mapa.md al día; el piloto mantiene 2,3 s en `D`. 0s. **Carga y carga profunda siguen sin notarse (2026-12-07, segunda pasada):** con la CARGA recién cogida en F6, el desarrollador no nota la diferencia. Ahora el aviso "listo" llega a 0,4 de carga (unos 0,24 s, casi al instante de pulsar) y el "profundo" a carga completa (0,6 s): dos avisos seguidos en poco más de medio segundo, en grietas finas del cuerpo, se pisan. Propuesta: (1) más tiempo hasta el nivel profundo (p. ej. 1,0–1,2 s) para que haya un "segundo escalón" claro; (2) que el profundo cambie la silueta: las vetas de todo el cuerpo y el núcleo pasan a ámbar intenso, el gólem se agacha más, polvo y piedrecitas que suben del suelo, y un sonido grave que se mantiene; (3) al soltar, una onda distinta (más ancha y oscura/ámbar, con temblor de cámara) para que se vea qué tipo de purificación ha sido. El "listo" puede quedar sutil o quitarse si estorba.
   **DECIDIDO por el desarrollador (2026-12-07):** la carga normal vuelve a verse como antes: brazos arriba y su sonido, sin el destello blanco de "listo" ni temblor. La carga profunda (solo con CARGA) se activa a los **2 s** de mantener (en `giant-motor.json`, ajustable; dudó entre 1,5 y 2). Al activarse, el gólem empieza a vibrar (el temblor actual) y suena el tono grave; antes de eso no vibra. Así los dos niveles quedan bien separados en el tiempo. Las raíces profundas siguen pidiendo el nivel profundo.
0t. **HECHO (2026-12-07, rama l8-rediseno):** un aviso y un sonido por ataque (garganta turquesa, cola enroscada, estela que hierve, V de espuma); jefes-mecanicas.md § L8 "Rediseño". 0t. **L8, segunda pasada (2026-12-07): no se sabe qué ataque viene.** Sigue muy difícil. El desarrollador no distingue si viene el escupitajo de pinchos, el barrido o el salto en arco: los avisos (1,5 s) no se diferencian entre sí. Cada ataque necesita su propio aviso, inconfundible de lejos: **escupitajo**, la cabeza sale alta, se echa atrás y se le hincha la garganta con luz turquesa; **barrido**, la cola sale del agua al lado contrario y se enrosca, y la cabeza se pega al borde mirando a la orilla; **salto en arco**, se hunde del todo y una estela o burbujas en la superficie marcan por dónde saldrá; **embestida bajo el agua**, una ola en V que avanza. Cada uno con su sonido distinto. Revisar también si la dificultad general baja con eso; si no, bajar ritmo o daño.
0u. **HECHO (2026-12-07, rama jefes-pasada2):** el pisotón se corta en cuanto el centro del gólem entra en agua honda (`GiantMotor.Step`, vale para todas las salas con agua: L*, M*, G2/G10) y vuelve la natación; prueba `PisotonTests.IntoDeepWater_*`. 0u. **GRAVE (2026-12-07): pisotón dentro del agua.** Si el gólem hace el pisotón (pogo) en el agua, no puede moverse hasta llegar al fondo, y tarda mucho. Arreglo: al entrar en el agua, el pisotón se corta en el acto (`StompOutcome.EndInWater` / `StompEnd`) y vuelve el control y la natación; o el pisotón no se puede iniciar sobre el agua. Prueba de regresión. Mirar en L8 y en todas las salas con agua.
0v. **L8, diseño de la arena (2026-12-07):** el desarrollador cree que la pelea se complica también por la sala: (a) no se puede saltar entre las dos plataformas (islotes demasiado separados); (b) al caer al agua, volver por la seta frena por completo el ritmo; (c) es difícil darle a la cabeza. Solo le bajó la mitad, y abusando de pegarle en el agua a lo loco. Propuesta: acercar los islotes para que se salte de uno a otro ; salir del agua rápido (repisa baja o escalón en cada orilla e islote, o que la seta lance al instante); que la cabeza, al descansar, quede a la altura del puño desde el borde; y revisar si pegar desde el agua debería valer (si es lo natural, que funcione bien y no "a lo loco"). Revisar junto a 0t (avisos distintos) y la vida (70 golpes base en L8: quizá bajar a ~60 si sigue dura).
0w. **HECHO (2026-12-07, rama l8-rediseno):** sin setas, escalera de islotes 3/5/7 m, orillas de salida, pegar desde el agua ×0,5, 61 puñetazos, islote que se rompe apagado. 0w. **L8 REDISEÑO, decidido por el desarrollador (2026-12-07), sustituye a 0v:**
   - **Sin setas en el agua.** El agua es el terreno de la serpiente, no del jugador.
   - **El combate es plataformeo desde arriba:** más plataformas (islotes y repisas a distancia de salto, varias alturas, que el gólem siempre pueda moverse por encima del agua) y una pelea de reaccionar a lo que hace la serpiente desde arriba: esquivar y pegar.
   - **Rediseñar lo que hace la serpiente para eso:** ataques que el jugador lea desde las plataformas (avisos distintos por ataque, 0t), que se esquiven SOLO con salto y movimiento (en L8 el gólem aún NO tiene el esquive: la embestida/FUERZA es la recompensa de este jefe), y ventanas claras en las que la cabeza queda a tiro desde una plataforma (descanso en el borde, derribo en el aire).
   - **Bajarle un poco la vida** (70 → ~60 golpes base).
   - **Si el gólem cae al agua:** nada hacia un lado y puede subir de vuelta al centro (escalón o repisa baja de salida en los bordes), y vuelve a esquivar. Caer cuesta un poco de tiempo, pero nunca frena el ritmo del todo.
   - Revisar la regla de "nunca rompe el islote donde está el gólem" con la nueva disposición; mantener el islote que se rompe si encaja.
0x. **HECHO (2026-12-07, rama jefes-pasada2):** `windowHits` 4 en centinela-jefe.json, escudo de frente igual. **R9, segunda pasada (2026-12-07):** "me encanta el dash". El Centinela bloquea demasiados golpes. Hay tres reglas que bloquean: (1) el escudo de frente bloquea salvo cuando está recuperándose tras un ataque, o si le pegas por detrás o desde arriba (`WardenRules.Takes`); (2) `rhythm.windowHits` 2: tras 2 golpes en una ventana de castigo se cubre y todo lo demás rebota hasta su siguiente ataque (`guardWhenSpent`); (3) durante el cambio de fase todo rebota. Propuesta: `windowHits` 2 → 4; que con el esquive atravesarle para pegarle por la espalda sea LA táctica (dejar el escudo de frente tal cual); **DECIDIDO:** `windowHits` 2 → 4; el escudo de frente se queda igual; sin aviso nuevo de "se ha cubierto" (con el sonido se entiende). La fase 2 (pilares) "está muy bien": no tocar.
0y. **R8 "Taller" REHACER (2026-12-07, el desarrollador: "súper vacía, rehazla"):** hoy es un pozo de 28×40 casi vacío (dos repisas), entrada abajo a la izquierda y trampilla al jefe arriba a la derecha, que se sube con TREPAR. Rehacerla como subida con forma, del mismo estilo que el resto de Ruinas: taller de los gólems pequeños (moldes, bancos y gólems a medio hacer como fondo y repisas), tramos de pared contra pared para encadenar saltos, repisas a varias alturas, algún respiro y quizá un atajo de vuelta; **con enemigos** (hoy no tiene ninguno y no hay motivo): los de las Ruinas, colocados para molestar en la subida sin trampas injustas. Que siga siendo alcanzable (grafo.py y lint de salas). **Salto de pared algo lento:** hoy `wallJumpSpeedX` 7, `wallJumpHeight` 2,3, `wallSlideSpeed` 2,6 y `wallJumpLock` 0,14 en giant-motor.json; hacerlo más ágil (más impulso, menos bloqueo, que encadenar paredes sea rápido), comprobándolo en todas las salas con TREPAR.
0z. **Salas pobres (2026-12-07):** el desarrollador vio R8 y R5. **R8:** rehacer con plataformas y enemigos (ver 0y). **R5 Cisterna:** añadir enemigos. Además, revisar yo con capturas las salas casi vacías por medida (menos del 6 % de estructura interior: R3, R7, M5, F9, S1, S7, K1, L13, L10) y las que no tienen enemigos (M0, M5, K4, K6, K9, F5, F9, F10, L4, P2, S1, S7), y mejorar las que de verdad estén pobres, con el mismo estilo de cada zona. Va con la tanda de limpieza, después de confirmar los jefes.
0aa. **HECHO (2026-12-07, rama jefes-pasada2, decisión del desarrollador):** solo el Centinela bloquea (escudo): `windowHits` 4. El Ahogado y la Sombra no bloquean nunca: `windowHits` 0, `guardWhenSpent` y `shiftBraced` apagados (el cambio de fase de 1,4 s ya no rebota), `slipHits` y `mimicWindowHits` 0 (sin tope). En N2 no queda otra regla que bloquee (el crowd ya estaba apagado). **N2 y regla general (2026-12-07): no castigar al jugador rápido.** En N2 pasa lo mismo que en R9: "le pego un poco y me bloquea los ataques; mi castigo por ser rápido es no poder hacer daño". Es `rhythm.windowHits` 2 con `guardWhenSpent` en ahogado, centinela-jefe y sombra. **Hacer:** `windowHits` 4 en los tres (como R9, 0x). Revisar en N2 si además bloquea por otras reglas (fases, escudo) y que ninguna se dispare por pegar rápido. Regla del proyecto: el castigo es no esquivar, nunca pegar.
0ad. **Tercera pasada de jefes (2026-12-07):** G11 da el esquive en el altar: OK. B10 bien de combate, pero: (1) **animaciones ortopédicas y cutres** de la Guardiana del bosque (`ForestGuardian`): mejorar el movimiento (andar, ataques y transiciones con peso, anticipación y seguimiento; poses reales, sin encoger ni girar el jefe); (2) **se siente algo lenta**: subir el ritmo (andar, huecos entre ataques, avisos cortos pero legibles; regla de Ritmo); (3) **el suelo de la sala no es llano**: hay pequeñas subidas sin propósito claro. Aplanar el suelo de B10 salvo que una subida tenga una función en el combate (y entonces que se note).
0ae. **Tercera pasada (2026-12-07):** la **carga profunda ahora sí está bien y se nota** (2 s + vibración + tono grave): OK. **F6: quitar el crisol colgado.** No sirve: obliga a que el jefe esté en ese lado, y si está a la izquierda y el gólem sube a la pasarela, nunca llega a la derecha. Propuesta: quitar también la pasarela y las lianas de F6 (sin el crisol no tienen función: la embestida se salta y el esquive ya atraviesa al jefe) y dejar la arena centrada en los crisoles del suelo; quitar la lluvia de escoria "solo para la pasarela". **DECIDIDO:** quitar crisol colgado, pasarela y lianas de F6.
0af. **L8 GRAVE (2026-12-07, tercera pasada): si el gólem cae al agua ya no puede subir.** La decisión 0w pedía nadar a un lado y subir de vuelta al centro. Arreglar: salidas del agua que funcionen de verdad (escalón bajo o repisa a ras del agua en ambas orillas y junto a los islotes, alcanzable nadando + salto desde el agua) y comprobarlo con una prueba del motor (gólem en el agua en cada punto → puede volver a una plataforma en pocos segundos) y en la build.
   **Fallo relacionado:** en el agua, saltar donde antes estaban las setas lanza al gólem hasta la superficie. Las setas sumergidas se quitaron del dibujo, pero queda su lanzamiento invisible (dato de la sala o de `RoomView.Islets` o del motor de agua). Quitarlo del todo. Aun así, ese efecto es justo lo que hace falta para salir del agua: la salida buena debe ser visible y estar en los bordes, no invisible.
0ag. **L8 superado (2026-12-07, tercera pasada):** la táctica que le bastó fue solo esquivar y esperar al cruce para derribarla y castigarla aturdida. Hacer que ese castigo quite un poco menos: `stunMult` 2 → ~1,5 o `stunTime` algo más corto (en L8 el derribo viene solo del cruce), para que el cruce sea un premio y no la única forma de ganar. El resto del combate OK.
0ah. **R9 fase 2 (2026-12-07, tercera pasada):** al moverse entre los pilares, a veces el gólem se agarra a la pared del pilar sin querer (deslizamiento o salto de pared de TREPAR), y eso lo frena. Arreglo: que el agarre a la pared solo empiece si el jugador empuja contra ella estando en el aire y cayendo, nunca al rozar subiendo ni al saltar desde el tambor o el fuste; y/o que las caras de los pilares no cuenten como pared escalable (a decidir). Va junto al salto de pared más ágil (0y).
0ai. **N2 superado (2026-12-07, tercera pasada):** (1) **animaciones de la Sombra muy cutres**: rehacerlas con peso, anticipación y poses reales. (2) **Al morir SE ENCOGE**: prohibido (regla del proyecto: nunca encoger ni girar jefes; muerte con la explosión lila original, como los demás). (3) **El suelo se rompe a mitad del combate**: es a propósito (salas-repetitivas.md P10: las tres losas `M` del núcleo se rompen al empezar la fase 3 y la pelea sigue en dos orillas sobre el foso), pero el desarrollador no entiende la idea. Explicarla en el juego (aviso, grietas que crecen en las fases anteriores, la Sombra salta a una orilla) o quitarla si no aporta: **DECIDIDO:** quitar la rotura de las losas (`floorBreakPhase` 0), y todo el combate en suelo firme. **Ataque de área nuevo: columnas de lava/fuego** que caen de arriba abajo en varias franjas del suelo, con un aviso como el del cruce de la serpiente (franjas verticales de luz en el suelo y el techo, en pasos de paleta, sin halos, con su sonido) y huecos seguros entre ellas: el jugador tiene que colocarse en un hueco. Los huecos cambian entre usos; nunca todo cubierto; avisos legibles (~1–1,5 s). (4) **N3 (sala del corazón, siguiente)**: sale "pulsa arriba para descansar" y no pasa nada. El altar final se activa MANTENIENDO interactuar (`ZoneGame.Final.cs`); el texto que se muestra es el de descanso y no corresponde. **DECIDIDO, corregir ya:** el texto del altar final ("mantén E para…", con la tecla del teclado o mando en uso) y comprobar que el final arranca (en `jefe.sh` el estado puede no tener todo lo que pide el final: revisarlo).
0ac. **HECHO (2026-12-07, rama l8-cruce; falta oír el aviso y probar la sensación a mano):** el salto en arco se quitó; la serpiente sale de la pantalla (alternando lados), un destello de trazos turquesa corre de lado a lado a la altura de la plataforma del gólem (1,5 s, ×0,85 en fase 2, sonido propio `tell_serpiente_cross`) y cruza en línea recta a 28 m/s a 0,5 m sobre esa plataforma; saltar (ventana justa), dejarse caer o esquivar la evitan, un puñetazo en la cabeza la derriba (aturdida ×2); luego descansa en el borde de la plataforma del gólem (jefes-mecanicas.md § L8, «El cruce»). **Pedido original:** quizá quitar el salto en arco (`DiveLeap`) y poner un ataque nuevo, el **cruce**. La serpiente sale de la pantalla por la derecha o la izquierda (al azar o alternando), aparece un destello de lado a lado de la pantalla a la altura de la plataforma donde está el gólem (el aviso), y ella la cruza entera en línea recta a esa altura. El jugador decide: esquivarla (saltar o esquivar) o esperar para darle en la cabeza cuando pasa (derribo, aturdida ×2). El arco (`DiveLeap`) se quita.
0ab. **HECHO (2026-12-07, rama esquive-g11):** G11 da ESQUIVE (dash sin romper), L8 sigue dando FUERZA (desde entonces rompe; sin ella el esquive choca con golpe sordo y chispa), *Corteza* pasa a un altar al fondo de G12, partidas con FUERZA o con G11 vencido cargan con ESQUIVE; falta que el desarrollador revise B10, M3 y F6 con el esquive. **ESQUIVE ANTES, DECIDIDO (2026-12-07):** se separa el esquive de romper paredes. (1) **G11 da el esquive** (nueva llave, p. ej. ESQUIVE: invulnerable, aire, atraviesa cuerpos, sin romper nada), hacia el 15–20 % del juego como en HK. La veta *Corteza* de G11 se mueve a un nicho o altar de la Grieta. (2) **L8 da FUERZA = "embestida de piedra"**: desde entonces el esquive rompe lo `IRammable` (paredes reforzadas de G12 y B3, compuertas de las Ruinas, cristal). Las puertas del mundo no cambian (grafo.json: las aristas con FUERZA siguen igual). (3) **M3 sigue dando LANZAR.** (4) Actualizar `abilities.json` (dos entradas, textos es/en), `GiantAbilities` y `ZoneModel` (Ram vs romper), el panel de NUEVO PODER, el inventario, el mapa de progreso, `jefe.sh` (esquive desde B10), el recorrido y el piloto, `grafo.py` (todo alcanzable, sin trampas), y las partidas guardadas: quien ya tenga FUERZA tiene las dos. Revisar que B10, M3 y F6 son justos con el esquive (no más fáciles de la cuenta). El desarrollador quiere tener el esquive en L8.
0j. **HECHO (2026-12-07, rama jefes-pasada):** curva G11 55, B10 60, M3 60, F6 65, L8 70, R9 75, N2 85 golpes base (`punchDamage`), los nudillos multiplican (×0,15 por nivel) en jefes; con las mejoras de cada punto 30–36 golpes (jefes-mecanicas.md § Vida). **F6 superado (2026-12-07).** **Vida de los jefes, PENDIENTE (el desarrollador los nota cortos):** todos tienen 100 de vida, así que los golpes de puño sin mejoras salen como 100/`punchDamage`: G11 y B10 63 (1,6), M3 38 (2,6), F6 36 (2,8), L8 42 (2,4), R9 33 (3,0), N2 45 (2,2). Los de mitad y final piden MENOS golpes que los primeros, y encima con las mejoras del puño (nudillos, Nudo de raíz) aún menos. Propuesta: una curva creciente en golpes base, G11 ~55, B10 ~60, M3 ~60, F6 ~65, L8 ~70, R9 ~75, N2 ~85 (bajando `punchDamage`, no tocando la barra), comprobada con las mejoras que se esperan en ese punto del juego, y respetando que las ventanas de castigo (crisol, aturdidos ×2) sigan siendo el premio.
1. **Rayos de luz que se mueven** **[HECHO 2026-12-05, fusionado; aprobado por el desarrollador]**: sutiles pero visibles. Paralaje con la cámara, balanceo, respiración y polvo que cruza el haz.
1b. **Arte por zonas** **[HECHO 2026-12-05, fusionado; falta que el desarrollador confirme el zumbido de los cristales y L8]**: la regla es que a más profundidad, más oscuridad, con dos bolsas de luz como respiro (Bosque y Lagos).
   - **Grieta:** exposición de 0,32 a unos 0,55, con algo más de fuerza en los rayos.
   - **Bosque:** no se toca.
   - **Lagos:** bóveda de muchos cristales acumulados en el techo, cada uno con su luz, y de ellos salen los rayos.
   - **Aguas muertas:** rework completo (salas del gigante hundidas, niebla por capas, algas que brillan, brillo lejano de la superficie).
2. **Jefes con inicio y fin** **[HECHO 2026-12-05, fusionado; sin oír los sonidos, revancha sin probar a mano]**:
   - **Entrada:** la cámara se centra en el jefe y entran las franjas de cine. Ruge con sacudida y aparece su nombre grande con un subtítulo. Son 2–3 s sin control y la música arranca con el rugido. La revancha tiene una entrada corta.
   - **Muerte:** congelado breve, cámara lenta, destello, sacudida y silencio de la música. El jefe revienta en fragmentos y luz, y luego vienen su derrota y la purificación.
   - **Barreras:** el combate cierra la sala con algo de la zona (raíces, rejas o rocas). Solo está cerrada con el jefe vivo y el combate en marcha. Al vencerlo se abre para siempre. Si el gólem muere o se recarga la partida, se reinicia abierta y se vuelve a cerrar al empezar el combate.
2b. **Mecánica propia de cada jefe** **[G11, B10 y L8 HECHOS y fusionados 2026-12-05; M3 en marcha (rama m3-mecanica): el desarrollador descartó la subida del agua; ahora rana rápida con saltos, panzazo, escupitajo y resbalón en sus propios charcos, con el modelo completo y clips nuevos de Blender; quedan F6, R9 y N2]**: primero la revisa game-designer, para los números y para no romper lo que ya funciona.
   - **G11:** los bloques del derrumbe sirven de plataformas temporales; el núcleo queda expuesto tras el martillazo y un golpe ahí hace daño doble. **Hecho** y fusionado (design/combate/jefes-mecanicas.md; pruebas en production/qa/evidence/jefes-mecanicas/); falta probarlo a mano.
   - **B10:** en fase 2 brotan setas en la arena para esquivar el abanico y caerle encima. **Hecho** y fusionado (caerle encima tras rebotar la hace tropezar); falta probarlo a mano.
   - **L8:** en fase 2 se rompe un islote; pegarle en la cabeza en el aire la derriba. **Hecho** en la rama `l8-mecanica` (design/combate/jefes-mecanicas.md; pruebas en production/qa/evidence/l8-mecanica/); falta probarlo a mano.
   - **M3:** en fase 2 sube el agua y parte del combate es nadando.
   - **F6:** si su embestida pasa por un crisol lleno, se quema y queda aturdido. **Hecho** en la rama `f6-mecanica` (crisoles que se llenan y se quedan llenos, embestida con escarbado, arranque y derrape, quemadura 1,5 s con daño ×2, embestida encadenada en fase 2; clips Paw/Skid/Burn de Blender; pruebas en production/qa/evidence/f6-mecanica/); falta probarlo a mano.
   - **R9:** los pilares de la fase 2 sirven de plataformas para atacarle desde arriba. **Hecho** en la rama `r9-mecanica` (columna con tambor caído; caerle en la cabeza lo aturde 1,5 s con ×2; parte el pilar donde se acampa y vuelve a subir; pruebas en production/qa/evidence/r9-mecanica/); falta probarlo a mano.
   - **N2:** en la fase 3, un momento en que copia la última habilidad que usó el jugador. **Hecho** en la rama `n2-mecanica` (2026-12-05): copia pisotón, embestida, lanzar (se devuelve de un puñetazo) y purificar; ritmo más rápido en todo el combate (design/combate/jefes-mecanicas.md; pruebas en production/qa/evidence/n2-mecanica/); falta probarlo a mano.
2c. **Arte del final** **[HECHO 2026-12-05, fusionado]**:
   - **N3:** el corazón del gigante, enorme en el fondo, latiendo en rojo y ámbar, con venas de luz por las paredes y luz que sube desde abajo. El latido del núcleo, en su punto más fuerte.
   - **N1:** que se lea; ahora está casi negra.
   - **Pozo (H):** más pardo y ceniza, con brasas pequeñas, para que el rojo del Núcleo sea un salto.
   - **N2:** se queda como está.
2d. **Rehacer el corazón de N3** **[HECHO 2026-12-05, fusionado: elegida C, núcleo en el pilar]**: al desarrollador le parece aleatorio y mal conectado (círculos de halo solapados, venas al azar, piezas sueltas).
   1. Primero, 2–3 bocetos de silueta para que el desarrollador elija (geoda partida encajada en la roca, costillas ordenadas).
   2. Luz que sale de las grietas y del contorno, escalonada, sin halos circulares.
   3. Pocas venas gruesas con jerarquía, por las grietas de la roca, que laten en onda desde el centro.
   4. Menos piezas, con el mismo lenguaje que la Sombra y los cristales del Núcleo.
2e. **Auditoría de lo que se ve «programado»** **[HECHA 2026-12-05; ARREGLADAS todas las filas el 2026-12-06 (6–16 incluidas: muertes lila, efectos por zona, plataformas, colgantes, fondos, cielo, anillos, L8 en S, avisos de enemigos, pulsos propios)]**. Arreglos por tandas:
   - Salto de G11 como ascensor: **HECHO** y fusionado.
   - Halos redondos, Fragua en diana y rayos cruzados: **[en marcha, rama luces-emisor]**. Los rayos se conservan: solo una dirección por sala y sin tapar la tierra.
   - Halos de Aguas muertas (algas con luz en el tallo y brillo en la línea del agua, vainas y medusas con luz de su silueta, cada una con su ritmo): **[hecho en la rama halos-agua, sin fusionar]**.
   - Ambiente bajo el agua (burbujas, lodo, cáusticas, superficie desde abajo, medusas dentro del agua y prueba de distorsión del gólem): **[en marcha, rama bajo-agua]**.
   - Cielo nocturno (10): luna de píxel limpia sin aro, fuera de la torre; nubes en grupos de cúmulo que derivan, iluminadas del lado de la luna; estrellas que titilan cada una a su ritmo: **[hecho en la rama cielo, sin fusionar; vídeos en production/qa/evidence/cielo/]**.
   - Después: venas de corrupción (4), muertes de jefe y efectos por zona (6 y 7), mesas clonadas y fondos (8, 14), serpiente rígida y cabeza que atraviesa islotes (12).
   - Regla del proyecto: la velocidad (docs/preferencias-desarrollador.md).
3. **Hoja de biomas** **[cola]**: una imagen vertical con todas las zonas y biomas (no todas las salas). Una captura por zona, apiladas de arriba abajo en orden de profundidad, para revisar la luz y retocar zonas. Se manda al móvil.
4. **Rehacer el tráiler** **[HECHO 2026-12-07: v7 ES/EN y verticales en production/press (fuera de git); jefes R9, M3, L8, F6 con crisol y muerte lila; bajo el agua; corazón de N3; sin N2. Falta escuchar la mezcla. Pendiente menor: 0,9 s del gólem mirando la explosión en F6]**

## 1. Más vida en el mundo (aprobado por el desarrollador el 2026-12-04, los 6 puntos)

1. **El mundo reacciona al gólem**: **HECHO** y fusionado. Lo flojo:
   - los vencejos usan el modelo del murciélago;
   - los escarabajos y los restos se ven poco en lo oscuro;
   - los murciélagos colgados se confunden con raíces.

   Estas tres cosas se arreglaron en el pulido del punto 3 (rama `fauna-2`). Lo que hace:
   - la vegetación se dobla a su paso y vuelve;
   - caen polvo y hojas al aterrizar fuerte y con el pisotón;
   - bichos pequeños huyen y vuelven;
   - pájaros y murciélagos se espantan;
   - polillas acuden a la luz del núcleo.

   Los datos van en `vida.json`, pensado para ampliarlo con las especies de cada zona.
2. **Purificar se nota en el mundo** **HECHO** (rama `mundo-vivo-2`, sin fusionar): la mitad de enemigos en salas vivas, flores que se quedan y crecen, más luciérnagas y brotes, luz por estado, el agua que se aclara (Lagos y R5), el anillo de la ola de zona, los ecos en G1 y los ciervos del Bosque. Queda: sonidos propios (rumor) y escucharlo todo; el toldo de la Cornisa no se mece (sí los farolillos):
   - una sala purificada recupera vida poco a poco (flores, luciérnagas, agua clara);
   - al vencer al jefe cambia toda la zona (luz, niebla, música, fauna).

   Diseño hecho en `design/narrativa/mundo-vivo.md` (parte A): cada sala pasa por tres estados (corrupta, limpia y viva), y cada zona curada tiene su propia luz, niebla, música y fauna.
3. **Fauna propia de cada zona, sin combate**: **HECHO** y fusionado; pulido en la rama `fauna-2` (sin fusionar):
   peces con lomo oscuro, vientre ámbar y borde oscuro (ya no pálidos bajo el agua); peces de luz en ámbar saturado;
   ranita reducida de 4.920 a 471 triángulos con Blender sin ventana (`tools/art/blender/decimate_glb.py`, misma silueta);
   vencejos con modelo propio (alas en hoz, cola en horquilla, vuelo ladeado; `fauna_proc.py`) que cruzan la sala (antes no
   salían: dar vueltas pide cielo abierto y ninguna sala de las Ruinas lo tiene); borde de luz (`edge` en `vida.json`) en
   escarabajos, murciélagos, salamandras y lagartijas; murciélagos colgados y salamandras de pared más grandes, las de pared
   delante de las lianas; restos más claros en Sima, Hornos y Núcleo. Evidencia: `production/qa/evidence/fauna-2/`
   (`antes/`, `despues/`, manifiesto `tools/qa/galeria-fauna-2.txt`). Queda: no hay pájaro CC0 animado (el vencejo y el
   pájaro siguen siendo propios, por código); mirar jugando los murciélagos colgados de la Sima y la fauna del Núcleo.
   - Lagos: peces y medusas pequeñas.
   - Sima: murciélagos colgando.
   - Hornos: salamandras.
   - Aguas muertas: garzas de piedra.

   Los modelos serán CC0 adaptados, con el contorno y la paleta del gólem.
4. **Rastros de historia sin diálogo** **HECHO** y fusionado (rama `rastros-historia`): 18 rastros, que suben el completado de 130 a 148; los objetos llegan al campamento. Queda sin hacer: el sonido propio del eco, desaturar la sala durante el eco y animar las poses. Hay que mirar jugando el eco de G13. Lo que se pedía:
   - objetos perdidos de los aldeanos;
   - inscripciones;
   - ecos o siluetas del pasado al tocar un glifo.

   Diseño hecho en `mundo-vivo.md` (parte B): 18 rastros (4 objetos, 6 inscripciones y 8 ecos). Cuentan para el porcentaje de completado.
5. **El mundo se mueve solo** **HECHO** y fusionado (rama `mundo-se-mueve`):
   - ráfagas de viento en Cornisa;
   - erupciones pequeñas en Hornos;
   - el agua que respira en Lagos;
   - piedras que caen a lo lejos;
   - el latido del Núcleo, más fuerte cuanto más se baja.
6. **El campamento evoluciona** **HECHO** y fusionado (la ampliación de G1 está en marcha) (rama `mundo-vivo-ac`; los objetos que vienen de los rastros esperan al punto 4):
   - cambia con el porcentaje de completado y con lo que trae el gólem (dibujos, plantas, objetos de cada zona);
   - el amigo comenta lo último que ha pasado.

   Diseño hecho en `mundo-vivo.md` (parte C): etapas al 25, 50, 75 y 100 % y por hitos, y 14 líneas nuevas del amigo.

## 2. Arte de salas

- Tandas 5 y 6: **HECHAS** y fusionadas. Lo que hicieron:
  - Lagos sin picos de luz;
  - pilares de G10 con forma orgánica;
  - forja de F3 con hornos y chimeneas;
  - pozos de Aguas muertas y de la Sima con paredes reales;
  - setas de la Sima con forma orgánica;
  - K3, Ruinas, N2, M1 y M2 arreglados.
- **Salas flojas, tanda 7** **HECHA** y fusionada (rama `salas-flojas-7`):
  - columna de F3 con demasiado ruido;
  - pared del canal de G10;
  - losas en prisma de F4;
  - F6 facetada;
  - cajas de roca de L7;
  - barras rectangulares de M4 (no se sabe qué las dibuja);
  - haz de luz en el centro de R5;
  - bóveda oscura de N2;
  - distinguir el Pozo del Núcleo;
  - arco de R8.

- **Ampliar el campamento (G1)**: **HECHO** y fusionado. G1 pasa a 58 de ancho, con un rincón alto para el mapa de tiza. Se ajustaron las tomas de los finales y las rutas del piloto: pedido por el desarrollador el 2026-12-05.
- **Salas repetitivas**: revisión hecha en `design/mapa/salas-repetitivas.md`. Las zonas del Mundo C salen de cuatro plantillas: pozo de liana, pozo vacío, pasillo plano y caja.
  - Tanda A: **HECHA** y fusionada:
    - F2, «El tiro de la fragua»;
    - F8, «Embudo de escoria»;
    - K6, «La torre sin escalera»;
    - K8, «El ascensor de contrapeso».
  - Tanda B: **HECHA** y fusionada:
    - K3, «La cornisa que se desmorona»;
    - S5, «El puente que no aguanta»;
    - F4, «La cinta y los moldes»;
    - M2, «El sifón».
  - Tanda D **HECHA** y fusionada: P10 hecho (F6 con crisoles a ritmo, pasarela y empujón que se
    para plantado; N2 con tres losas que la Sombra rompe en la fase 3 y foso con el resplandor del núcleo) y dos salas
    opcionales sin premio: K9 «El asiento del gigante» (arriba de K3) y F10 «El molde vacío» (tras las raíces de F5).
    N4 «La ventana del lago» **HECHA en la rama `n4-ventana`** (sin fusionar): sala L14 junto a L5, con la serpiente
    pasando tras el cristal antes de L8 y peces después (§ 5.4). **Pendiente:** que el desarrollador juegue
    el empujón y los crisoles (tuning) y escuche el latido de F10. Ver § 5.3 de salas-repetitivas.md.
  - Tanda C: **HECHA** y fusionada:
    - S3, «La grieta que canta»;
    - H2, «Caída por el corte de las Ruinas»;
    - R6, «La plaza de los balcones»;
    - L11 y L12, que ya no son copias.
  - Lo que no se ha comprobado jugando:
    - la seta de la fuente de R6;
    - caer sobre los centinelas;
    - K3 de K4 a K2;
    - el pogo de S5.
  - Para más adelante: las mecánicas nuevas (viento, losas que se hunden), que antes pasan por game-designer, y N2 «Nido de espinas» y N5 «Campanario», que tienen premio.
  - K9 se movió a una repisa aparte: antes, al cruzar K3, la seta te lanzaba a K9 sin querer.
  - Decisiones R1–R4 tomadas con la opción recomendada:
    - solo con lo que ya existe;
    - las puertas se pueden mover dentro de su lado;
    - H2 sigue siendo solo de bajada;
    - el pogo de S5 será opcional, después de comprobarlo con el validador.

## 3. Builds y entrega

- **App del desarrollador rehecha** el 2026-12-05 con main 4070657 (`Builds/macOS`), abierta oculta y comprobada con capturas.
- Las copias temporales `Builds/macOS-recorrido` y `Builds/macOS-revision` ya no existen.

- Disco: se borraron el DerivedData de Xcode y las copias viejas de Builds; quedan 25 GB libres. El swap ocupa 8 GB y se libera al reiniciar el Mac. Trabajar con un solo agente a la vez.

- **Material de prensa** (rama `trailer`, 2026-12-05): 33 capturas sin HUD en `production/press/capturas` (manifiesto
  `tools/qa/galeria-prensa.txt`) y el tráiler `production/press/trailer.mp4` (73 s; `tools/press/trailer.sh`, planos en
  `tools/press/trailer-planos.txt`). Versiones inglesa y vertical en la misma carpeta, fuera de git por tamaño.

## 4. Que juegue o escuche el desarrollador

- **[jugar/escuchar]** Dificultad de los jefes y el tope de 2 golpes útiles por hueco.
- **[jugar/escuchar]** Daño de los jefes durante sus ataques. Si las peleas deben durar más, es lo siguiente que hay que tocar.
- **[jugar/escuchar]** Controles con mando real y remapeo del teclado.
- **[jugar/escuchar]** Final: mantener pulsado para sacrificarse en el altar de N3, y el final B saliendo por la puerta.
- **[jugar/escuchar]** Menú del título (Salir no está probado) y la pantalla de Logros; los avisos de logro durante la partida.
- **[jugar/escuchar]** Música y sonidos sintetizados: ninguno está escuchado. Incluye el sonido `ach_unlock`.
- **[jugar/escuchar]** Salpicadura del agua, ya rebajada: probada con test, no vista en el juego.
- **[jugar/escuchar]** Escalada nueva del gólem (aprobada en capturas) y las lianas que ya no acaban en el aire.
- **[jugar/escuchar]** El campamento: el amigo de pie o sentado.
- **[jugar/escuchar]** Tráiler: la mezcla de música (tema de la Grieta → jefe Sombra → tema del final) no está escuchada; ritmo y planos, a su gusto.

- **[jugar/escuchar]** Lo nuevo de la noche del 2026-12-05:
  - Salas nuevas de las tandas A–C: F2, F8, K6, K8, K3, S5, F4, M2, S3, H2, R6, L11 y L12.
  - Jefes:
    - F6: crisoles y empujón; hay que ajustarlos y se leen poco.
    - N2: el suelo se rompe en la fase 3.
  - K9: sentarse con abajo.
  - F10: tumbarse en el molde y escuchar el latido.
  - Los 18 rastros: el eco de G13 se lee justo.
  - Salas limpia y viva, y la mitad de enemigos en las vivas.
  - El agua que se aclara, la ola de zona, los ecos en el campamento y los ciervos del Bosque.
  - Vencejos de las Ruinas: no se vieron en las capturas.

## 4b. Animaciones del gólem (feedback externo 2026-12-07, MUY importante)

"Los jefes están súper currados, pero el gólem no: pocas animaciones, muy estático, parece un asset para ver el mundo." Plan: mantener el modelo y su aspecto, darle una capa de animación de verdad (poses por datos + movimiento secundario), sin escalar ni girar. Tanda 1 en marcha (rama golem-anim): auditoría, reposo vivo, ciclos de andar/correr sin patinar, arrancar/frenar/girar, salto y aterrizaje, musgo con inercia. Tandas 1–4 FUSIONADAS (2026-12-07; le gustan todas; pase.sh OK tras la 3): locomoción, combate, poderes+lianas+pared+descanso (y abajo+salto suelta la liana), vida en contexto. Posible tanda 5: musgo flotando y burbujas bajo el agua, nado en superficie, grabar la sacudida al salir del agua. Plan detallado en production/qa/evidence/golem-anim/plan.md. Siguientes: cada poder — con revisión expresa (pedida 2026-12-07) de la escalada por lianas y los saltos de pared (agarre, impulso, cambio de mano, cómo se lee el empuje), por si se pueden mejorar en animación y en sensación — y el DESCANSO (se hace bola para guardar partida; no se revisa desde casi el principio: entrada en la bola, reposo, salida, encaje con el sitio de descanso), vida en contexto (mirar cosas, Orin, descanso). Cuidado: el mismo cuerpo lo usan G11, N2 y el retrato.

- **[HECHO 2026-12-06, rama `trailer-logo`]** Logo del juego: el desarrollador eligió el 2D "Ámbar vivo" (Cinzel, luz ámbar) y para el cierre del tráiler la escena C (la sala del corazón, N3, latiendo bajo el logo). Ya es el logo en el título, los créditos, el tráiler (todas las versiones) y el kit de itch; variantes borradas (`design/arte/titulo.md`). Falta: mirarlo jugando y escuchar el cierre del tráiler.

- **[EN COLA 2026-12-06, decidido]** Mapa e inventario PAUSAN el juego (como la pausa). Y optimizar su dibujo: hoy cuestan más que el juego (IMGUI una llamada por letra, 1900–2400 draw calls, 21–37 KB de basura por fotograma; ver production/qa/rendimiento/informe.md). Objetivo: más baratos que una sala normal, mismo aspecto.

## 5. Decisiones abiertas

- **[DECIDIDO 2026-12-07]** Lanzamiento: empezar en **itch.io**, **Windows y Mac**, a **5 $**. Steam más adelante (100 $). NO hacer la build de Windows hasta que el desarrollador avise (al final, con el juego terminado, junto con esas pruebas). Entonces: build de Windows (el módulo WindowsStandaloneSupport ya está instalado; Mono desde Mac), probarla en un Windows real, y actualizar production/press/itch/itch-*.md (hoy dicen solo macOS, sin precio). Game Jolt e IndieDB como escaparates extra, opcionales.
  - **2026-12-06 (rama `windows-rendimiento`, autorizado por el desarrollador):** build de Windows **hecha** (`tools/build/build-windows.sh` → `Builds/Windows/HeartOfTellur/` y `HeartOfTellur-windows.zip`; x64, Mono, D3D11/D3D12) y `production/press/itch/itch-*.md` actualizados (Windows y macOS, 5 USD). **Sin probar en un Windows real**: falta abrirla allí (arranque, ventana, mando, guardado en `%USERPROFILE%\AppData\LocalLow\Capua Studios\Heart of Tellur`).

- **[DECIDIDO 2026-12-06]** El juego se llama **Heart of Tellur**, también por dentro: productName, la app (`Heart of Tellur.app`) y los scripts que la lanzan. Las partidas guardadas no hace falta migrarlas (el desarrollador solo jugó las primeras salas). El código sigue en el namespace `Nucleo` y el repo no cambia. Se hace al terminar la tanda actual; antes, comprobar que el nombre está libre (Steam, itch.io, marcas).
- **[DECIDIDO 2026-12-06]** El amigo se llama **Orin**. Hasta que se presenta, sus diálogos van sin etiqueta. Se presenta en G1 en una de sus primeras vueltas ("Ah, por cierto… nunca te lo dije. Me llamo Orin."), una sola vez; desde entonces su nombre aparece en diálogos, final y logros (ES/EN). Va en la próxima tanda de agentes. Al presentarse le pone nombre al gólem: **Musgo** (por el musgo de su cabeza; en inglés **Moss**, para que el juego de palabras funcione): "Me llamo Orin. ¿Y tú? … Ya, no hablas. Con ese musgo en la cabeza… te llamaré Musgo." Orin lo usa de vez en cuando en sus frases; no sale en la interfaz.
- **[decide el desarrollador]** Logros: cerrada la lista de 29 (una sola rejilla, sin categorías). Falta decidir si hay más.

- Mundo vivo, preguntas decididas el 2026-12-05 (en `mundo-vivo.md`):
  1. A: no se da razón de por qué el amigo estuvo de niño en la grieta.
  2. B: no se insinúa que el sacrificio ya ocurrió.
  3. C: en salas vivas reaparece la mitad de los enemigos (**HECHO**).

## 6. Hecho el 2026-12-04 (referencia)

- Título: logo 2D "Ámbar vivo" (antes, de piedra con venas doradas) y menú solo de texto.
- Logros (29) y su aviso durante la partida.
- Tipografía propia, la Tallada.
- Lianas que ya no se cortan en el aire.
- Escalada mano sobre mano.
- Salas flojas, tandas 1–4.
- Salpicadura del agua rebajada.
- Pogo decidido: no existe antes del PISOTON.
- Recorrido de todo el mundo: 96/96 salas sin atascos.
