# Mecánicas propias de los jefes: G11 y B10

Decisión del desarrollador (2026-12-05): cada jefe tiene su propia mecánica, al estilo de Hollow Knight (patrones como
los de las Mantis Lords, plataformas que aparecen para ayudar a esquivar). Esta nota cubre los dos primeros jefes, los
más antiguos y planos: el **Guardián de la grieta** (G11) y la **Guardiana del bosque** (B10). Son los primeros del
juego: la mecánica tiene que **ayudar** al jugador que la entiende, nunca castigar al que no la ve.

Todos los números viven en el JSON del jefe (`Assets/Nucleo/Data/guardian-grieta.json`, `guardian-bosque.json`). Lógica
pura: `Assets/Nucleo/Scripts/Gameplay/GuardianArena.cs` y `ForestArena.cs` (pruebas en `Assets/Tests/EditMode/`); la
vista en `Guardian.cs` y `ForestGuardian.cs`. Daño de todo lo nuevo: 1 corazón (estos jefes siguen fuera de la lista
de "pega 2" de `economia-y-mejoras.md` § 13.3).

## G11, Guardián de la grieta: escombros que se quedan y núcleo al descubierto

**Fantasía.** El gigante golpea el techo y la grieta se le cae encima a los dos; el gólem listo usa los escombros para
subirse por encima de la onda y castigar al gigante, que se queda doblado con el núcleo corrupto a la vista.

### Reglas

1. **El derrumbe deja bloques** (`cave*`). Cada roca del derrumbe, al tocar el suelo de la arena, se queda como un
   **bloque de escombro** sólido: `caveBlockWidth` 1,6 m de ancho y `caveBlockHeight` 1,5 m de alto (el salto del gólem
   es 2,3 m: se sube de un salto; la onda del martillazo mide `shockSize` 0,8 m: pasa por debajo de los pies).
2. **Duran poco y avisan.** Un bloque vive `caveBlockLife` 6 s desde que cae. En el último `caveCrumbleWarn` 1,5 s se
   agrieta: grietas que se encienden, tiembla, suelta polvo y piedrecitas. Luego se deshace en `caveCrumbleTime` 0,3 s
   (polvo, sonido de piedra rota) y deja de ser sólido al empezar a deshacerse.
3. **Nunca atrapan.** Si un bloque cae donde está el gólem, el gólem recibe el golpe de la roca (como antes) y el bloque
   **no es sólido** hasta que el gólem sale de él (estado *Esperando*). Si cae otro bloque en el mismo sitio, el viejo
   se deshace: nunca hay torres de dos bloques.
4. **Nunca tapan puertas.** No se forma bloque a menos de `caveDoorClear` 2 m de una puerta de la sala (las zonas de
   las barreras de arena, incluido el pozo de las lianas y la pared agrietada de la derecha), ni fuera del suelo de la
   arena (una roca que cae en el pozo o sobre el pilar se rompe al caer, como antes).
5. **El guardián los rompe.** Un bloque que caería dentro del cuerpo del guardián se rompe al caer. Si el guardián anda,
   embiste o aterriza sobre un bloque, el bloque se deshace al momento (no le estorban; el combate no se atasca).
6. **Al vencerle** se deshacen todos los bloques que queden.
7. **El derrumbe va siempre seguido de un martillazo** (`caveThenSlam`): es el patrón del jefe (rocas → subirse → la onda
   pasa por debajo). Cuenta como su combo: no encadena un tercer ataque.
8. **Se enseña pronto.** El derrumbe entra desde la fase 1 (antes solo en la fase 2). El **segundo ataque del combate**
   (`caveTeachAt` 2) es siempre un derrumbe, sin desplazamiento al azar, seguido del martillazo: el jugador descubre el
   truco en el primer minuto. Después, en la fase 1 el derrumbe sale de la bolsa de ataques como uno más.
9. **Núcleo al descubierto.** Tras el martillazo se queda doblado con los puños en el suelo (`slamRecover` sube de 1,4 a
   1,6 s; los primeros 1,0 s del todo doblado). Durante `coreWindow` 1,6 s su núcleo del pecho se abre: un cristal
   corrupto que late en magenta claro con un brillo y chispas. Un puñetazo cuyo puño llega a menos de `coreRadius` 1,4 m
   del núcleo hace **×`coreMult` 2** de daño, con un destello y chispas propias. Fuera de esa ventana el núcleo está
   apagado (piedra oscura) y no hay bonus.

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `caveBlockWidth` / `caveBlockHeight` | 1,6 / 1,5 m | cabe el gólem (1,3 m); salto 2,3 m > 1,5; onda 0,8 m < 1,5 |
| `caveBlockLife` / `caveCrumbleWarn` / `caveCrumbleTime` | 6 / 1,5 / 0,3 s | da para el martillazo que sigue (recuperación 1,2 + aviso 1,3) y un poco más |
| `caveDoorClear` | 2 m | la barrera y el hueco de la puerta siempre libres |
| `caveTeachAt` | 2 | el primer ataque es libre; el segundo enseña |
| `caveThenSlam` | true | patrón fijo y legible |
| `coreWindow` / `coreMult` / `coreRadius` | 1,6 s / ×2 / 1,4 m | ventana generosa: primer jefe |
| `slamRecover` | 1,6 s (antes 1,4) | la ventana del núcleo es la recuperación entera |

### Casos límite

- La roca cae sobre el gólem: daño de la roca, bloque *Esperando* (atravesable) hasta que sale. Nunca queda dentro de
  un sólido.
- El gólem está de pie sobre un bloque cuando se deshace: cae al suelo (1,5 m, sin daño).
- Derrota durante el derrumbe: las rocas pendientes no caen (como antes) y los bloques se deshacen.
- Recarga de la sala (muerte): los bloques son del jefe y se van con él.
- El piloto de recorrido (`tools/qa/recorrido.sh`) sigue al guardián: si un bloque le corta el paso salta por encima.
- `-nucleoBossAttack slam|rain|sweep|charge|leap|cave` fuerza un ataque (capturas); con `cave` el derrumbe sale sin
  desplazamiento al azar.

## B10, Guardiana del bosque: setas para saltar sobre ella

**Fantasía.** Herida, la cierva hace brotar el bosque; pero el bosque también es del gólem: las setas que crecen en la
arena son las mismas que le dará SETAS al vencerla (un adelanto de la recompensa). Saltando en ellas se esquivan sus
raíces y se le cae encima.

### Reglas

1. **Brotan en la fase 2 y siguen en la 3.** Al bajar del primer umbral (`phaseThresholds` 66 %, `setaFromPhase` 1)
   brotan setas en **puntos fijos** del suelo de la arena (`setaSpots`, x de sala: 19,5, 29,5 y 39,5, en los huecos
   entre tocones). Se quedan hasta el final del combate; al vencerla se marchitan (`setaWilt` 0,8 s).
2. **Aviso del brote.** `setaWarn` 1,2 s antes: el suelo se abomba (un bulto de tierra que crece) y salen esporas
   turquesa del bulto. Una tras otra, `setaStagger` 0,35 s entre puntos. Crece en `setaGrow` 0,35 s con un rebote.
3. **Nunca debajo del gólem ni dentro de ella.** Si al terminar el aviso el gólem o la cierva ocupan el sitio (ancho de
   la seta + `setaClear` 0,4 m a cada lado), la seta espera abombada hasta que el sitio esté libre.
4. **Funcionan aunque aún no tenga SETAS.** Son las setas vivas de la Guardiana: lanzan al gólem como una seta normal
   (`bounceHeight` de `giant-motor.json`, 5,75 m) cuando sus pies tocan el sombrero (de `setaHeight` 1,7 m, ancho
   `setaWidth` 3 m, más grandes que la seta `m`; brillo turquesa propio que no tiñe la luz de la zona), con el mismo enfriamiento. No son sólidas (como las setas `m`): ella pasa por detrás.
5. **Sirven para esquivar.** El rebote libra la raíz que corre por el suelo (`root*`), las erupciones del abanico
   (`fan*`, fase 3) y la embestida.
6. **Golpe desde arriba: tropiezo.** Tras rebotar en una seta y mientras sigue en el aire, **caerle encima** (los pies
   bajando sobre su lomo, dentro de `landBand` 0,9 m bajo su parte de arriba: cuenta como un puñetazo y el gólem sale
   despedido hacia arriba a `landHopSpeed` 9 m/s, como del escarabajo; una vez por vuelo) o el primer puñetazo que le da
   con los pies del gólem a la altura de su lomo o más arriba (como mucho `staggerAboveMargin` 1,2 m por debajo del centro de su cuerpo) la hace **tropezar** `staggerTime` 1,0 s: se le doblan las
   patas delanteras, el ataque que estaba preparando se cancela (sus marcas y raíces pendientes desaparecen; lo que ya
   ha salido sigue) y vuelve con `attackGap`. Solo en el suelo (no en la repisa ni en el salto) y como mucho una vez
   cada `staggerCooldown` 5 s. Un rebote solo da un tropiezo.

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `setaFromPhase` | 1 | la fase 1 enseña sus ataques; la mecánica llega a mitad |
| `setaSpots` | 19,5 · 29,5 · 39,5 | huecos entre tocones; separadas 10 m, siempre hay una a ≤ 5 m |
| `setaWidth` / `setaHeight` | 3 / 1,7 m | más grande que la seta `m` (2,5 m de sombrero): se reconoce de lejos |
| `setaWarn` / `setaStagger` / `setaGrow` | 1,2 / 0,35 / 0,35 s | aviso igual que sus ataques |
| `setaClear` | 0,4 m | margen del sitio libre |
| `staggerTime` / `staggerCooldown` | 1,0 / 5 s | premio claro sin bloqueo continuo |
| `staggerAboveMargin` / `landBand` / `landHopSpeed` | 1,2 m / 0,9 m / 9 m/s | "desde arriba" generoso: el puñetazo del gólem es horizontal |

### Casos límite

- El gólem está encima del punto al brotar: la seta espera; brota cuando se va.
- La cierva está encima: igual; al trotar se aparta.
- Golpe desde arriba mientras embiste: tropieza y para en seco (la embestida se cancela).
- Golpe desde arriba en la repisa o en pleno salto: daño normal, sin tropiezo.
- Derrota con setas en el aire: se marchitan; la sala vencida no tiene setas de combate (la seta de la repisa derecha
  sigue como estaba).
- Muerte del gólem: la sala se recarga y las setas se van con la jefa.
- `-nucleoBossAttack charge|root|spore|leap` fuerza un ataque (capturas); `-nucleoBossHealth 60` empieza en la fase 2.

## Pendiente de comprobar

- Sensación a mano (solo pilotos y capturas). Audio de los efectos nuevos (clips existentes, sin escuchar).

## M3, El Ahogado: sube el agua y se pelea nadando

**Fantasía.** Herido, el Ahogado desborda su pozo: la sala tiembla, el agua revienta por las grietas de las paredes y
hierve por la rejilla, y el nivel sube hasta cubrir la arena. Ahora es su terreno: nada por debajo, solo se le ve el
lomo de cristales cortando la superficie, y sale a golpear. El gólem, que ya nada (AGUA es de los Lagos, antes de
Aguas muertas), le espera en la superficie y le castiga cuando asoma.

Lógica pura: `Assets/Nucleo/Scripts/Gameplay/DrownedFlood.cs` (la marea) y `DrownedLogic.cs` (el cerebro, que la lleva);
pruebas en `Assets/Tests/EditMode/DrownedFloodTests.cs`. Vista: `DrownedBoss.cs` (la jefa, los chorros, el estruendo) y
`World/RoomView.Flood.cs` (el agua subida, con las mismas capas que el agua de la sala). Números en `ahogado.json`,
objeto `flood`.

### Reglas

1. **Ritmo elegido: mareas, no agua fija.** La fase 2 alterna agua alta y suelo seco: aviso → subida → agua alta
   `hold` 11 s → bajada → seco `dry` 9 s → otra vez. Por qué así y no agua fija con repisas altas:
   - la arena de M3 es una nave plana de 42 m sin repisas, y añadirlas cambia la sala y su recorrido;
   - nadar es lento (0,7 de la carrera) y obliga a mantener el salto: media vida de jefe (unos 20 puñetazos) toda
     nadando cansa y se hace monótona;
   - el ciclo hace de la marea el reloj del combate, como un patrón de Hollow Knight: cada subida se anuncia igual, el
     jugador aprende a leerla, y entre una y otra vuelve el combate en seco que ya conoce, más rápido (fase 2).
2. **Empieza con el desbordamiento.** Al bajar de `phase2Health` 50 %, el rugido de fase (el pozo se desborda, golpes
   rebotan `phaseShiftTime` 1,4 s) es también el **primer aviso** de la marea.
3. **El aviso** (`warn` 1,4 s; el nivel aún no se mueve): la sala retumba a golpes (`rumbleShake` 0,12, `rumbleRate`
   2,5 por segundo, sonido `eruption_far`); dos grietas en cada pared revientan (polvo) y sueltan chorros de agua que
   crecen; la rejilla hierve (burbujas y salpicaduras sobre el pozo). En los avisos siguientes ella se yergue y llama al
   agua, con el brillo ahogado creciendo.
4. **La subida** (`rise` 2,6 s): el nivel sube con una curva suave (smootherstep: arranca y para sin golpe, nunca a
   velocidad fija de ascensor) hasta `depth` 3,2 m sobre el suelo. Los chorros caen a plena fuerza y salpican donde
   tocan el agua; anillos recorren la superficie mientras sube. El agua es la de la sala (capa de tinte, cuerpo, banda de
   superficie ondulante y anillos), con los bordes en el contorno de la roca: no un rectángulo. Barre los charcos.
5. **Con el agua alta** (3,2 m: el gólem, 2,3 m, no hace pie con la cabeza fuera; ella, 3,6 m, sí podría): nada bajo la
   superficie hacia el gólem (`swimSpeed` 3,2 m/s, a `swimKeep` 1,5 m), tumbada a lo largo del agua (`swimLean` 62°), la parte de arriba del cuerpo `swimDepth` 0,15 m
   bajo el agua, solo el lomo de cristales asomando y una estela de anillos y burbujas. **Así no se le puede pegar**: los
   golpes pasan por encima. Sus ataques en el agua:
   - **Embestida desde abajo** (su subida por la rejilla, adaptada): se hunde por la rejilla, la superficie hierve y
     echa anillos sobre el sitio, bajo el gólem, en **cualquier punto de la arena** (no solo sobre el pozo)
     (`breachTelegraph` 1,1 s, ×0,85 en fase 2), y revienta hacia arriba atravesando el agua hasta `breachShow` 62 % de su
     altura fuera; duele desde el suelo hasta `breachAbove` 1 m sobre la superficie (2 corazones, como la subida). Se
     esquiva nadando a un lado o saltando fuera del agua.
   - **Escupitajo** desde la superficie: se alza fuera del agua para escupir; los goterones caen en la superficie y no
     dejan charco.
   - El **barrido** de tentáculos no sale con el agua alta (bajo 3 m de agua no se leería).
6. **Expuesta al salir.** Tras la embestida se queda flotando medio fuera del agua (`floatShow` 42 %), boqueando y
   meciéndose, `breachRecover` 1,9 s (más que en seco, 1,3 s: nadando se llega más despacio): es la ventana de castigo.
   Mientras se alza para escupir y después, también se le puede pegar. Siguen las reglas del ritmo (`windowHits` 2).
7. **La bajada** (`drain` 2,4 s, la misma curva): solo empieza entre ataques (nunca a mitad de una embestida). El agua se
   va por la rejilla, que hierve; ella se pone de pie con el nivel. Luego `dry` 9 s de suelo seco con sus ataques de
   siempre, y la siguiente subida también espera a que esté entre ataques.
8. **Mientras el agua sube o baja no empieza ningún ataque** (se acerca y espera). Con el agua alta, su primer ataque
   llega como mucho a `firstAttack` 0,8 s.

### Números de referencia

| Campo (`flood.*`) | Valor | Por qué |
|---|---|---|
| `depth` | 3,2 m | más que el gólem (2,3 m): nada; menos que ella (3,6 m) |
| `warn` / `rise` | 1,4 / 2,6 s | el aviso dura lo que el rugido de fase; subida de 2–3 s pedida |
| `hold` / `drain` / `dry` | 11 / 2,4 / 9 s | 2–3 ataques en el agua, 2 en seco; la marea es el reloj |
| `firstAttack` | 0,8 s | no hace esperar al subir el agua |
| `swimSpeed` / `swimKeep` / `swimDepth` / `swimLean` | 3,2 m/s / 1,5 m / 0,15 m / 62° | más rápida que andando (1,6); se le ve el lomo |
| `breachTelegraph` / `breachRecover` | 1,1 / 1,9 s | aviso como sus ataques; ventana más larga que en seco |
| `breachAbove` / `breachShow` / `floatShow` | 1 m / 62 % / 42 % | sale de verdad del agua; flota con el pecho fuera |
| `pours` / `pourHeight` / `pourWidth` | 2 por pared / 8,5 m / 0,55 m | chorros que se ven desde la cámara del combate |
| `pourGlow` | 0,35 | brillo propio de los chorros (sombreado toon, inmune a la corrupción): la luz aditiva del agua de la sala la apaga la corrupción de la arena y no se veían |
| `slapBelow` | 0,25 m | en agua alta, el manotazo al gólem pegado (`crowd`) sale justo bajo la superficie, donde nada el gólem |
| `rumbleShake` / `rumbleRate` | 0,12 / 2,5 por s | retumbo leve, no el temblor de un golpe |

### Casos límite

- **Muerte o recarga del gólem**: la sala se recarga con el jefe nuevo y el agua baja (el agua subida es del jefe: al
  destruirse lo borra de la sala). La revancha empieza en seco, en la fase 1.
- **Vencida con el agua alta**: el agua baja desde donde esté, sin salto, y no vuelve a subir; ella se hunde en la
  rejilla como siempre. La sala vencida no tiene agua subida.
- **Nunca atrapa bajo un techo**: el agua llega a 3,2 m sobre el suelo y la nave mide unos 22 m; las puertas (3 m) están
  tras las barreras del combate. Nada en la arena tiene techo bajo.
- **Sin AGUA** (solo en pruebas: en el juego AGUA llega antes): no sube el agua (el gólem se hundiría y volvería a un
  suelo bajo el agua); la fase 2 queda como antes.
- **Ella responde al gólem pegado** (`crowd`) mientras sube el agua: el nivel sigue subiendo (no se para a medias).
- Un goterón en el aire cuando sube el agua cae en ella sin charco; los charcos que había se van con la subida.
- `-nucleoBossHealth 49` empieza en la fase 2 (sube el agua al momento); `-nucleoBossAttack rise|spit` fuerza el
  ataque (con el agua alta, `sweep` se cambia por la embestida). El guion del piloto tiene `SwimTo:x` y `Float:s` (nadar en la
  superficie hasta x, o quedarse flotando s segundos).
