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
