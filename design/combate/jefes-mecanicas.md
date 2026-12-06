# Mecánicas propias de los jefes: G11, B10 y L8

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

## L8, Serpiente de cristal: el islote que se rompe y el golpe en el aire

**Fantasía.** Herida, la serpiente arrastra el lago consigo: uno de los islotes se agrieta y se hunde. Pero cuando salta
fuera del agua queda expuesta: el gólem que la espera en un islote y le acierta en la cabeza en pleno salto la tumba
sobre la roca, y ahí la castiga.

Todo vive en `serpiente.json` (`SerpentConfig`); reglas puras en `SerpentLogic.cs` (`SerpentIsletBreak`,
`SerpentBrain.TryKnockDown`, `SerpentChain.Drape`; pruebas en `SerpentLogicTests`); vista en `CrystalSerpent.cs`,
`IsletBreakView.cs` y `RoomView.Islets.cs` (la sala suelta el islote como piezas sin que nada se mueva).

### Reglas

1. **Se rompe un islote, una vez.** Con la fase 2 ya empezada (`phase2Health` 50) y la serpiente nadando bajo el agua
   (nunca mientras su cabeza descansa en un borde), se agrieta **un** islote (`isletBreak`). Nunca el islote en el que
   está el gólem ni sobre el que salta (`isletHeroMargin` 1 m a los lados, hasta `isletHeroAbove` 4,5 m por encima);
   de los demás, el más cercano al gólem (se rompe donde mira). Si todos están ocupados, espera.
2. **Aviso.** `isletWarn` 1,0 s: grietas de luz del cristal del lago (turquesa, en tres pasos, como todo brillo del
   juego) bajan en zigzag por la cara del islote donde se partirá, tiembla cada vez más y se hunde un poco, y caen
   piedrecitas de su panza al agua. Sigue siendo sólido durante el aviso. Desde el primer instante deja de contar para
   la serpiente: ni barrido, ni descanso, ni caída aturdida sobre él.
3. **Se rompe.** Deja de ser sólido y se parte en `isletPieces` 3 trozos (con sus hierbas, setas y raíces): el del medio
   cae primero y los de fuera se vuelcan hacia dentro, todos con gravedad, una salpicadura al tocar el agua, frenados y
   hundiéndose fuera de la vista; el pilar se rinde y se hunde. Nada queda flotando ni nubes de polvo colgadas.
   `isletFall` 2,2 s después ya no queda nada.
4. **Arena transitable.** En L8 el gólem tiene AGUA (nada) y SETAS: si estaba encima cuando cae (porque saltó durante el
   aviso), cae 5 m al agua sin daño y nada. Las dos orillas, el otro islote (con su seta sumergida) y las dos puertas
   siguen igual; la seta sumergida del islote roto lanza hacia arriba como siempre y se vuelve a caer al agua.
5. **Golpe en el aire: la derriba.** Mientras salta (el arco del salto, `DiveLeap`) con el centro de la cabeza a
   `knockMinAbove` 0,6 m o más sobre el agua, un puñetazo en la cabeza la derriba (una vez por salto). El puñetazo que la
   derriba hace daño normal; destello, chispas, sacudida.
6. **Caída con peso.** La cabeza da un respingo de `knockPop` 0,7 m y cae en parábola con `knockGravity` 30 m/s², el
   hocico hacia abajo, hasta el **borde** con agua más cercano a `knockReach` 5 m (la cabeza queda **sobre la roca**,
   `stunIn` 0,6 m dentro del borde, `stunAbove` 0,55 m sobre él, y el cuello cuelga por el borde hasta el agua); si no
   hay ninguno, cae **de panza al agua** (`stunFloat` 0,35 m sobre la superficie, el cuerpo flotando detrás). Al llegar:
   golpe de piedra (sacudida, `land_heavy`, polvo de aterrizaje) o gran salpicadura, y el cráneo se aplasta un instante.
7. **Aturdida.** `stunTime` 1,2 s en el suelo: la cabeza abajo, la mandíbula floja, los ojos apagados que parpadean, un
   temblor que se va apagando. No hace daño por contacto. Los puñetazos en la cabeza hacen **×`stunMult` 2** (también
   durante la caída). Los últimos `stunRecover` 0,3 s se recompone (levanta la cabeza y la sacude: la anticipación) y
   vuelve al agua; si estaba sobre un borde, sale primero por fuera del borde (nunca atraviesa la roca).

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `isletBreak` / `isletWarn` / `isletFall` / `isletPieces` | true / 1,0 s / 2,2 s / 3 | aviso de ~1 s pedido; trozos que se leen |
| `isletHeroMargin` / `isletHeroAbove` | 1 m / 4,5 m | "sobre el islote" incluye el salto (2,3 m) y el rebote de seta |
| `knockMinAbove` | 0,6 m | "en el aire": la cabeza fuera del agua, no al asomar |
| `knockPop` / `knockGravity` | 0,7 m / 30 m/s² | respingo y caída pesada (~0,5 s desde un islote) |
| `knockReach` | 5 m | de un islote o una orilla casi siempre cae en un borde, a mano del gólem |
| `stunTime` / `stunMult` / `stunRecover` | 1,2 s / ×2 / 0,3 s | como el tropiezo de B10; da para 2–3 puñetazos dobles |
| `stunAbove` / `stunIn` / `stunFloat` | 0,55 / 0,6 / 0,35 m | la barbilla en la roca, alcanzable con un puñetazo normal |

### Casos límite

- El gólem está en el islote elegido cuando acaba el aviso (saltó a él durante el aviso): cae con los trozos al agua,
  sin daño, y nada (AGUA). Nunca se elige el islote en el que está al empezar.
- Vencida mientras el islote se agrieta: la rotura se anula (se queda entero, las grietas se apagan). Si ya caía,
  termina de caer.
- Muerte del gólem o recarga: la sala se reconstruye entera, con los dos islotes. La sala vencida también los tiene.
- Golpe en el aire lejos de todo borde: cae al agua, flotando; un gólem que nada a su lado puede pegarle.
- Golpe con la cabeza aún al ras del agua (por debajo de `knockMinAbove`): daño normal, sin derribo.
- QA: `-nucleoBossHealth <h>` (ahora también en L8) empieza con esa vida (45: fase 2, el islote se agrieta enseguida);
  `-nucleoBossAttack dive|sweep|spit`; el piloto `guion` tiene el paso nuevo `JumpPunch:<s>` (saltar y pegar en el
  aire a los s segundos; signo = dirección).
- Pruebas: `production/qa/evidence/l8-mecanica/` (`isla.mp4`, `cabeza.mp4` y capturas).

## Pendiente de comprobar

- Sensación a mano (solo pilotos y capturas). Audio de los efectos nuevos (clips existentes, sin escuchar).
- L8: el golpe en el aire solo se probó con el piloto (el gólem en el islote, la cabeza pasando a su lado); el salto
  con puñetazo desde la orilla no llegó a acertar en las pruebas: la ventana desde la orilla es estrecha.

## M3, El Ahogado: la rana

Decisión del desarrollador (2026-12-05): le encanta su aspecto, pero tiene que **comportarse como una rana**: rápida,
saltando mucho, nada robótica ni de "IA básica". Se descartan la subida por la rejilla, el barrido de tentáculos y la
inundación de la fase 2. Regla de todo el proyecto (`docs/preferencias-desarrollador.md`, "Ritmo del juego"): avisos
cortos, movimientos encadenados, ritmo variable; la ventana de castigo sí puede ser generosa.

**Fantasía.** Una rana enorme, ahogada y corrompida, que no para quieta: brinca alrededor del gólem, cruza la sala de un
salto y le cae encima de pie para aplastarlo con las patas. Lo que escupe se le vuelve en contra: si cae sobre su propio
charco, resbala y queda panza arriba. El jugador que lo ve la **ceba**: se pone junto a un charco para que el pisotón
acabe en él.

Lógica pura: `Assets/Nucleo/Scripts/Gameplay/DrownedLogic.cs` (pruebas en `Assets/Tests/EditMode/DrownedLogicTests.cs`);
vista en `Assets/Nucleo/Scripts/World/DrownedBoss.cs`; números en `Assets/Nucleo/Data/ahogado.json`. Clips nuevos del
modelo (agachada, impulso, encogida en el aire, bajada con las patas por delante, resbalón, buche hinchado, escupitajo) hechos sobre el esqueleto
original con `tools/art/blender/frog_clips.py` (ver `Assets/Art/CREDITS.md`).

### Reglas

1. **Ciclo: un movimiento y un ataque.** Tras una pausa corta (`poiseMin`–`poiseMax` 0,12–0,4 s) se mueve y luego
   ataca. A veces (`skipMoveChance` 25 %) ataca sin moverse antes. Nunca repite el escupitajo dos veces seguidas.
2. **Saltitos en cadena.** De `hopCountMin` 2 a `hopCountMax` 3 saltos (fase 2: hasta `hopCountMaxPhase2` 4). Cada
   salto sortea por semilla su distancia (2–4,2 m), su altura (0,8–1,9 m), su agachada (0,08–0,18 s) y su caída
   (0,06–0,16 s): nunca un metrónomo. Lejos del gólem (> `preferMax` 8 m) se acerca; cerca (< `preferMin` 4 m) se
   aparta o, a veces (`hopOverChance` 35 %), **salta por encima** de él (`hopOverHeight` 3,1 m); en medio, se mueve de
   lado. Nunca cae a menos de `keepFromHero` 2,6 m de él (salvo que él se meta debajo: entonces le quita 1 corazón).
   Los saltitos **esquivan sus charcos** (cae en el borde): solo los saltos grandes la hacen resbalar.
3. **Salto grande.** Si el gólem está a ≥ `leapMinDistance` 10 m, cruza la sala de un salto (`leapHeight` 4,6 m) y cae
   delante de él o, a veces (`leapPastChance` 40 %), pasada.
4. **Cada salto se lee, y siempre derecha:** el cuerpo **nunca se inclina ni gira** en el aire (decisión del
   desarrollador, 2026-12-05: el modelo inclinado y quieto quedaba fatal). La pose avanza con el arco (gravedad 38
   m/s²), sin congelarse: agachada que se hace más honda, impulso con las patas estirándose (clip `Launch`), subida con
   las rodillas recogidas (`Tuck`), y al bajar las patas traseras se estiran hacia el suelo buscando al gólem y los
   brazos se abren para equilibrarse (`Descend`). Cae **de pie**: las rodillas se doblan con el golpe, tiembla la tripa,
   salpica y se levanta; sombra bajo ella en el aire.
5. **Pisotón (`stompHearts` 2 corazones).** Aviso `stompTelegraph` 0,5 s (se agacha del todo, tiembla, croa) y salta
   muy alto (`stompHeight` 6,5 m, ~1,2 s en el aire) para caer de pie sobre el gólem, las patas por delante. Una **mancha oscura** en el suelo marca dónde caerá: sigue al gólem
   durante `stompTrack` 55 % del vuelo y luego se fija (le sale un borde claro y late). Al caer: golpe en
   `stompWidth` 3,2 × `stompSlamHeight` 2,2 m y **dos olas** de agua que corren por el suelo (`waveSpeed` 11 m/s,
   `waveHeight` 0,6 m, `waveRange` 11 m; 1 corazón; se saltan). Después se queda de pie con las rodillas muy dobladas,
   sin aire, y se endereza: `stompRecover` 1,05 s de castigo.
6. **Escupitajo (1 corazón por bola).** Desde ≥ `spitMinDistance` 4 m: se le hincha el buche con luz verde pálida
   (`spitTelegraph` 0,5 s) y escupe `spitCount` 2 bolas (fase 2: abanico de `spitCountPhase2` 3) separadas 3,2 m y
   centradas en el gólem. Cada bola deja un **charco** (`puddleWidth` 2,4 m, `puddleTime` 7 s; fase 2 9 s) que frena
   la carrera del gólem en el suelo (`puddleSlow` 0,6). Los charcos se ven planos, del color del agua ahogada, en tres
   tonos (borde oscuro, centro, brillo) y **sin halo**.
7. **Su mecánica: resbala en su charco.** Si cae de un salto grande o de un pisotón con los pies a menos de media
   anchura + `slipReach` 0,5 m de un charco vivo, **resbala**: cae de pie sobre el charco, las patas se le van por delante, cae de espaldas (la única vez que
   no está derecha, y se lee como un resbalón, no como un giro) y patalea
   panza arriba `slipTime` 1,6 s. Ese charco se gasta. El pisotón que resbala no levanta olas (el charco se come el
   golpe), aunque el golpe sigue doliendo si el gólem está debajo. Tumbada, los puñetazos hacen
   `slipDamageMult` ×2 y caben `slipHits` 4 (más que los 2 de la ventana normal); con el cuarto se levanta.
8. **Fase 2 (≤ 50 % de vida).** Croa hinchando el buche `phaseShiftTime` 1,4 s (los puñetazos rebotan); después avisos
   ×0,85 (nunca por debajo de 0,4 s) y agachadas, caídas y pausas ×0,7; cadenas más largas; tres bolas.

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `poiseMin` / `poiseMax` | 0,12 / 0,4 s | regla de velocidad: casi sin quietud |
| `hopCount*` | 2–3 (fase 2: hasta 4) | cadenas cortas que nunca se repiten igual |
| `hopDist*` / `hopHeight*` | 2–4,2 m / 0,8–1,9 m | un salto dura 0,5–0,9 s con agachada y caída |
| `keepFromHero` | 2,6 m | 1,2 m de su medio cuerpo + 0,65 del gólem + margen |
| `leapMinDistance` / `leapHeight` | 10 m / 4,6 m | cruza media sala en ~1 s |
| `stompTelegraph` / `stompHeight` / `stompTrack` | 0,5 s / 6,5 m / 55 % | ~0,5 s con la mancha fija para salir |
| `stompRecover` | 1,05 s | castigo como el resto de jefes |
| `waveHeight` | 0,6 m | el salto del gólem (2,3 m) la libra de sobra |
| `spitTelegraph` / `spitFlight` | 0,5 / 0,7 s | la bola en el aire es su propio aviso |
| `puddleTime` / `puddleTimePhase2` | 7 / 9 s | da tiempo a cebar uno o dos pisotones |
| `slipTime` / `slipDamageMult` / `slipHits` | 1,6 s / ×2 / 4 | el premio grande: generoso a propósito |

### Casos límite

- El gólem se queda quieto sobre un charco: el pisotón cae ahí y ella resbala, pero el golpe le alcanza si
  no sale de la mancha fija. Cebar es ponerse junto al charco y apartarse cuando la mancha se fija.
- Dos charcos solapados: resbala en el más cercano; solo ese se gasta.
- Un saltito que caería en un charco cae en su borde; si el borde está fuera de la sala, cae dentro, sin resbalar.
- La fase 2 llega con un golpe mientras resbala: se levanta y croa (la fase manda).
- Derrota en el aire: cae al suelo y se desploma; los charcos se secan.
- **Barrido de tentáculos descartado:** no encaja con una rana y la amenaza a ras de suelo ya la ponen las olas del
  pisotón. **Subida por la rejilla descartada:** el combate es en todo el suelo.
- `-nucleoBossAttack stomp|spit` fuerza un ataque; `-nucleoBossAttack spit,stomp` los alterna (capturas del resbalón);
  `-nucleoBossHealth 49` empieza en la fase 2.

### Pendiente de comprobar (M3)

- Sensación a mano (solo pruebas, pilotos y capturas). Sonidos nuevos (`ahogado_hop`, `ahogado_land`,
  `tell_ahogado_stomp`, `ahogado_stomp`, `ahogado_slip`) sintetizados y medidos, sin escuchar.

## R9, El Último Centinela: los pilares y la cabeza

Mecánica aprobada (roadmap 2b): los pilares de la fase 2 sirven de plataformas para atacarle desde arriba. Regla de
"Ritmo del juego": avisos cortos, ataques encadenados; la ventana de castigo puede ser generosa.

**Fantasía.** El guardián del templo despierta los pilares de runas; el gólem listo los usa contra él: sube por el tambor
y el fuste roto hasta el capitel, salta y le cae encima (o con el Pisotón): el casco resuena, se tambalea aturdido y cada golpe vale doble.
Si el gólem se queda arriba o se esconde detrás, el Centinela va a por el pilar y lo parte con el escudo.

Adaptación: el gólem salta 2,3 m y el Centinela mide 4,4 m, así que un pilar alcanzable desde el suelo nunca dejaría
pasar por encima de su cabeza. Cada pilar es una **columna en ruinas alta** (su capitel por encima de su cabeza) con el
**fuste roto** de otra columna apoyado en ella y un **tambor** suelto más allá (hacia el centro): suelo → tambor →
fuste → capitel, tres saltos normales; desde el capitel se le cae encima, y desde el fuste el salto llega a 5,3 m. El
gólem tiene Pisotón desde B10.

Lógica pura: `Assets/Nucleo/Scripts/Gameplay/WardenPillars.cs` (`WardenPillarSet`) y `WardenLogic.cs` (`WardenBrain`,
`WardenRules.GrindRise`, `WardenRules.LandsOnHead`); pruebas en `Assets/Tests/EditMode/WardenPillarTests.cs`. Vista en
`Assets/Nucleo/Scripts/World/WardenBoss.cs`; números en `Assets/Nucleo/Data/centinela-jefe.json`. Sonidos nuevos
sintetizados (`ultimo_pillar_crack`, `ultimo_pillar_crumble`, `ultimo_stun`, `tools/audio/synth/gen_jefes_sfx.py`).

### Reglas

1. **Dos pilares** (`pillarSpots` x 31 y 52, antes cuatro que solo daban pulsos): columna `pillarWidth` 1,8 ×
   `pillarHeight` 4,7 m, fuste roto `ledgeWidth` 1,4 × `ledgeHeight` 3 m contra ella y tambor `stepWidth` 1,6 ×
   `stepHeight` 1,3 m más allá, mirando al centro. Entre los dos tambores quedan 13 m de suelo para él. Aspecto: las
   columnas de las Ruinas del fondo (basa redonda gastada, éntasis, bandas del toon) con estrías, y capitel con equino y
   ábaco cuadrado (la superficie donde se pisa) con una esquina rota; el fuste y el tambor tienen el borde mordido y una
   ranura de runa bajo el borde, para que la escalera se lea de un vistazo. Las líneas de runa de la piedra van tenues
   en reposo y se encienden con el pulso y al partirse. Cada pieza sube su propia altura: su borde coincide con su sólido.
2. **Suben moliendo piedra.** Al empezar la fase 2, uno tras otro (`pillarRiseStagger` 0,3 s): aviso `pillarRiseWarn`
   0,45 s (el suelo se agrieta con luz de runa en tres pasos, polvo y piedrecitas que saltan; aún no es sólido) y suben
   en `pillarRise` 0,9 s desde debajo del suelo (nunca se escalan): entrada y salida suaves y `pillarRiseJolts` 4 tirones
   en los que la piedra se frena a `pillarRiseCatch` 25 % de su velocidad y vuelve a arrancar; tiembla de lado, suelta
   polvo por la base y piedras desde el borde de arriba; al llegar, golpe seco y polvo. Sólido a su altura de cada momento.
3. **Nunca encima de nadie.** Si el gólem o él pisan el sitio (más `pillarClear` 0,3 m), el pilar espera.
4. **Plataformas y muros.** El gólem se sube a tambor, fuste y capitel. Para él son muros: no los atraviesa andando ni con la
   embestida, su rayo se rompe en la cara del pilar (un escondite) y su salto nunca cae encima de uno (cae al lado).
5. **Pulso.** Siguen pulsando por turnos (`pillarWarn` 0,7 s, `pillarCycle` 6 s), pero el pulso llega a `pillarPulseHeight`
   2,2 m: el fuste y el capitel son seguros, el tambor no. Un pilar caído no pulsa.
6. **Desde arriba: aturdido.** Si los pies del gólem bajan sobre su cabeza (venían por encima de su parte de arriba menos
   `headFrom` 0,1 m y cruzan esa línea cayendo, sobre su cuerpo), cayendo sin más o con el Pisotón, el gólem rebota
   (`headHopSpeed` 9 m/s; con Pisotón, su propio rebote) y él queda **aturdido** `stunTime` 1,5 s: echa atrás el cuerpo
   (el principio del clip Death del modelo: se le doblan las rodillas), se balancea con el ojo parpadeando y chispas de
   runa sobre el casco, y en los últimos `stunRecover` 0,35 s se endereza; al volver a andar sacude la cabeza (clip No).
   La caída cuenta como golpe y todos los golpes del aturdimiento hacen **×`stunMult` 2** y entran por delante (el
   escudo cae); caerle otra vez encima mientras dura es otro golpe doble (rebote tipo Hollow Knight). Con
   `stunHits` 4 golpes se recompone antes. Al terminar queda compuesto hasta su siguiente aviso (el aturdimiento era la
   ventana). No en pleno salto, ni mientras despierta los pilares.
7. **Enfriamiento.** Durante `stunCooldown` 3 s después, caerle encima no aturde: el casco suena y lo aparta de lado
   (`shrugPush` 5 m/s, sin daño). Nadie se queda a vivir en su cabeza.
8. **No se puede acampar.** Si el gólem está en un capitel o detrás de un pilar (el pilar entre los dos) `campTime`
   0,4 s, su siguiente ataque es **partir el pilar**: va hacia él a zancadas (`crackApproachSpeed` 3,6 m/s), se para a
   `crackReach` 0,35 m del tambor o la columna, aviso `crackTelegraph` 0,7 s (0,6 en fase 2: el guantelete atrás, runas
   encendidas, chispas), golpe con el escudo `crackTime` 0,18 s (1 corazón a quien esté delante, el tambor incluido) y
   castigo `crackRecover` 0,9 s. Si el gólem vuelve al suelo durante la marcha, desiste; si salta hacia él, sigue.
   Caerle en la cabeza durante el aviso lo aturde y salva el pilar.
9. **Se parte y vuelve.** Golpeado: grietas de luz suben por la columna en tres pasos `pillarCrackWarn` 0,35 s (sigue
   sólido, tiembla, suelta gravilla), luego se rompe en `pillarCrumble` 0,5 s en trozos que caen con gravedad (deja de
   ser sólido: el gólem cae). `pillarReform` 5 s después vuelve a subir con el mismo aviso, si el sitio está libre.
10. **Ritmo general** (regla del proyecto): `walkSpeed` 2,4 m/s, `firstAttackDelay` 0,9 s, `attackGap` 0,75 s, avisos del
    rayo 0,65 s (0,55 en fase 2), del empujón 0,6 s y del salto 0,75 s, despertar 1,4 s (antes 1,5 / 1,5 / 1,1 / 1,0 /
    0,8 / 1,0 / 1,6).
12. **Aviso del rayo (carga).** Corto y legible al zoom del juego, sin anillos ni discos: el ojo se enciende con su propia
    luz (un destello en forma de ranura con destellos largos a los lados, NucleoLight modo 13 en escalones planos);
    motas de runa entran disparadas hacia la boca del rayo, donde se forma una estrella de luz irregular que crece; una
    línea fina magenta recorre el camino del rayo hasta la pared (o el pilar) en el primer quinto del aviso y parpadea;
    en el último 28 % deja de parpadear y engorda hacia la altura del rayo; entonces dispara (la estrella da un destello y
    se apaga). El zumbido de carga (`tell_ultimo_beam_low/high`) sube hasta el disparo (pico a 0,55 s) con un siseo de
    aspiración debajo.
11. **Cámara.** Durante el combate la cámara no sube más de lo que deja su suelo (y a él) en cuadro al rebotar encima.

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `pillarHeight` / `ledgeHeight` / `stepHeight` | 4,7 / 3 / 1,3 m | 1,3, 1,7 y 1,7 m por salto (< 2,3); el capitel por encima de su cabeza (4,4) |
| `pillarWidth` / `ledgeWidth` / `stepWidth` | 1,8 / 1,4 / 1,6 m | caben el gólem (1,3 m) |
| `beamTelegraph` | 0,65 s (0,55 en fase 2) | aviso del rayo corto pero claro |
| `pillarRiseWarn` / `pillarRise` / `pillarRiseJolts` | 0,45 / 0,9 s / 4 | aviso corto; subida que se lee como piedra |
| `pillarPulseHeight` | 2,2 m | el capitel libra el pulso, el tambor no |
| `stunTime` / `stunMult` / `stunHits` / `stunCooldown` | 1,5 s / ×2 / 4 / 3 s | premio grande (generoso a propósito) |
| `headFrom` / `headHopSpeed` / `shrugPush` | 0,1 m / 9 m/s / 5 m/s | "desde arriba" de verdad; rebote como el escarabajo |
| `campTime` / `crackTelegraph` / `crackRecover` | 0,4 / 0,7 / 0,9 s | no se acampa; el aviso deja saltarle encima |
| `pillarCrackWarn` / `pillarCrumble` / `pillarReform` | 0,35 / 0,5 / 5 s | da tiempo a bajar; vuelve pronto |

### Casos límite

- El gólem en el sitio de un pilar que va a subir: espera; él tampoco (si se queda encima del sitio, el pilar no vuelve
  hasta que se aparte).
- El gólem en el capitel cuando se parte: cae al suelo (4,7 m, sin daño), o sobre su cabeza si está debajo (aturde).
- Derrota: los pilares en pie se derrumban y no vuelven. Sala vencida: sin pilares.
- Caerle encima en pleno salto o mientras despierta: rebota, sin aturdir (en el despertar, golpes que rebotan).
- `-nucleoBossHealth 45` empieza en la fase 2; `-nucleoBossAttack beamlow|beamhigh|bash|leap` fuerza su ataque normal
  (el de partir el pilar sale siempre que haya acampada). Paso nuevo del piloto `guion`: `PounceBoss:<s>` (desde un
  capitel espera hasta s segundos a que se acerque, salta hacia él y hace el Pisotón encima; negativo: solo cae).

### Pruebas

`production/qa/evidence/r9-mecanica/`: `pilares.mp4` (suben los dos, el gólem sube tambor → fuste → capitel del de la
izquierda; él salta al otro lado y el gólem se deja caer del capitel sobre su cabeza: aturdido), `desde-arriba.mp4` (sube
al de la derecha, él va a partirlo, el gólem salta del capitel y le cae encima con Pisotón: aturdido, rebotes ×2; el
pilar, ya golpeado, se desmorona), `fase2.mp4` (el piloto de combate cruza el 50 %: despertar, pilares, ritmo nuevo),
`rayo.mp4` (carga y disparo del rayo bajo y del alto), `r9-fotogramas.png`.

### Pendiente de comprobar (R9)

- Sensación a mano (solo pruebas, pilotos y grabaciones). Sonidos nuevos sintetizados y medidos, sin escuchar.
- El modelo no tiene esqueleto disponible (vértices horneados, el GLB original no está en disco): no se hicieron clips
  nuevos en Blender; el aturdimiento usa los clips que trae (Death parcial, No). La pose de "partir el pilar" es la
  del empujón (clip Punch).
- La columna de la derecha queda junto a la liana; en las grabaciones se lee, falta verlo a mano.
