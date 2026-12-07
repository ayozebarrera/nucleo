# Mecánicas propias de los jefes: G11, B10 y L8

Decisión del desarrollador (2026-12-05): cada jefe tiene su propia mecánica, al estilo de Hollow Knight (patrones como
los de las Mantis Lords, plataformas que aparecen para ayudar a esquivar). Esta nota cubre los dos primeros jefes, los
más antiguos y planos: el **Guardián de la grieta** (G11) y la **Guardiana del bosque** (B10). Son los primeros del
juego: la mecánica tiene que **ayudar** al jugador que la entiende, nunca castigar al que no la ve.

Todos los números viven en el JSON del jefe (`Assets/Nucleo/Data/guardian-grieta.json`, `guardian-bosque.json`). Lógica
pura: `Assets/Nucleo/Scripts/Gameplay/GuardianArena.cs` y `ForestArena.cs` (pruebas en `Assets/Tests/EditMode/`); la
vista en `Guardian.cs` y `ForestGuardian.cs`. Daño de todo lo nuevo: 1 corazón (estos jefes siguen fuera de la lista
de "pega 2" de `economia-y-mejoras.md` § 13.3).

## Vida de los jefes (roadmap 0j, 2026-12-07)

Todos tienen 100 de vida; la duración se ajusta con `punchDamage` (lo que quita un puñetazo sin mejoras), con una curva
que crece con el juego. Antes los de mitad y final pedían menos golpes que los primeros (M3 38, F6 36, R9 33).

| Jefe | JSON | `punchDamage` antes → ahora | Puñetazos sin mejoras | Con las mejoras posibles a esas alturas* |
|---|---|---|---|---|
| G11 Guardián de la grieta | `guardian-grieta.json` | 1,6 → 1,82 | 63 → 55 | 55 (sin núcleos ni Nudo) |
| B10 Guardiana del bosque | `guardian-bosque.json` | 1,6 → 1,67 | 63 → 60 | 35 |
| M3 El Ahogado | `ahogado.json` | 2,6 → 1,67 | 39 → 60 | 31 |
| F6 El Capataz | `capataz.json` | 2,8 → 1,54 | 36 → 65 | 30 |
| L8 Serpiente de cristal | `serpiente.json` | 2,4 → 1,43 → **1,66** (0w) | 42 → 70 → **61** | 25 |
| R9 Último Centinela | `centinela-jefe.json` | 3,0 → 1,33 | 34 → 76 | 32 |
| N2 Sombra del núcleo | `sombra.json` | 2,2 → 1,18 | 46 → 85 | 36 |

\* Todos los núcleos de guardián gastados en Nudillos de magma (uno por jefe vencido, tope 4) y la veta Nudo de raíz
(×1,5, B5). Corazón de vidrio (×2) lo parte por la mitad, a cambio de recibir el doble.

- **Nudillos en los jefes, ahora multiplican** (`tienda.json` `knuckles.bossMultPerLevel` 0,15): cada nivel da ×1,15 al
  puñetazo y al pisotón sobre un jefe (4 niveles, ×1,6). El "+1 literal" (§ 13.4 de `economia-y-mejoras.md`) sobre un
  `punchDamage` de 1,2–1,8 dejaba la pelea en un tercio con 4 niveles (L8 en 18 golpes); en los enemigos pequeños sigue
  siendo +1 golpe. La Serpiente ahora también toma los Nudillos (antes no los sumaba).
- Las ventanas de castigo (×2 del crisol, del resbalón, del aturdimiento, núcleo de G11) siguen igual: son el premio.
- La copia de N2 se escala con el puñetazo: `mimicClashDamage` 2 → 1,2 y `mimicReflectDamage` 4 → 2,2 (siguen siendo
  "un puñetazo" y "casi dos").
- Pruebas: `Assets/Tests/EditMode/BossHealthCurveTests.cs`. **Sin probar a mano:** cómo se siente cada pelea más larga.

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
   repartidos por el suelo llano). Se quedan hasta el final del combate; al vencerla se marchitan (`setaWilt` 0,8 s).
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
| `setaSpots` | 19,5 · 29,5 · 39,5 | separadas 10 m por el suelo llano, siempre hay una a ≤ 5 m |
| `setaWidth` / `setaHeight` | 3 / 1,7 m | más grande que la seta `m` (2,5 m de sombrero): se reconoce de lejos |
| `setaWarn` / `setaStagger` / `setaGrow` | 1,2 / 0,35 / 0,35 s | aviso igual que sus ataques |
| `setaClear` | 0,4 m | margen del sitio libre |
| `staggerTime` / `staggerCooldown` | 1,0 / 5 s | premio claro sin bloqueo continuo |
| `staggerAboveMargin` / `landBand` / `landHopSpeed` | 1,2 m / 0,9 m / 9 m/s | "desde arriba" generoso: el puñetazo del gólem es horizontal |

### Ritmo, animación y suelo (roadmap 0ad, 2026-12-07)

Prueba del desarrollador: «se ve muy ortopédico… noto a ese jefe un poco lento, y el suelo no es llano». Regla del
proyecto: velocidad, avisos claros pero cortos, movimientos encadenados, ritmo variable; las ventanas de castigo pueden
ser generosas.

| Campo | Antes | Ahora | Por qué |
|---|---|---|---|
| `trotSpeed` | 3,2 | 5 m/s | se recoloca rápido; sigue por debajo de la carrera del gólem (6,5) |
| `firstAttackDelay` / `attackGap` | 2,5 / 1,8 s | 1,0 / 0,6 s + `attackGapJitter` 0–0,35 s | sin esperas; ritmo variable |
| `chainFromPhase` | — | 1 | desde la fase 2 la embestida sigue sin pausa con unas raíces hacia el gólem |
| `chargeWindup` / `chargeSpeed` / `chargeRecover` | 1,4 s / 11 / 1,3 s | 0,75 s / 14 m/s / 0,9 s | aviso corto (dos raspados y la cornamenta baja); derrape y sacudida = castigo |
| `chargeEndMargin` / `arenaMargin` | 16,5 / 14 | 18,5 / 19 | nunca pisa las raíces de 2 m bajo las repisas |
| `rootWindup` / `rootSpeed` / `rootRecover` | 1,2 s / 5,5 / 1,0 s | 0,7 s / 6 m/s / 0,55 s | se encabrita y pisa al salir la ola; sigue más lenta que el gólem |
| `sporeWindup` / `sporeFallSpeed` / `sporeRecover` | 1,2 s / 1,4 / 0,8 s | 0,7 s / 2,2 m/s / 0,35 s | las nubes bajan antes; la marca del suelo sigue avisando |
| `leapWindup` / `leapTime` | 1,2 / 0,9 s | 0,6 / 0,7 s | se agacha y salta, sin colgar en el aire |
| `fanWindup` / `fanGap` | 1,2 / 0,8 s | 0,75 / 0,35 s | las marcas avisan 0,75 s antes de brotar |

**Animación** (`DoeAnim`, `Resources/guardiana-anim.json`, pruebas en `DoeAnimTests`): poses clave por estado con
anticipación, acción y continuación sobre los relojes del cerebro (los tiempos de juego no cambian por la animación).
Las patas van por IK de dos huesos hacia pezuñas objetivo: al trote y al galope cada pezuña apoyada se queda clavada en
el suelo mientras el cuerpo pasa por encima (rodillas delanteras hacia delante, corvejones hacia atrás, pezuña plana en
el suelo y punta abajo al levantarla). Cuerpo, cuello, cabeza y cornamenta van con muelles rápidos (se asientan en
~0,1 s, con un poco de rebote: la cabeza va detrás del cuello y la cornamenta detrás de la cabeza). Capas: respiración y
mirada al gólem, retroceso al recibir un puñetazo, hundimiento al aterrizar. Pastando hasta que llega el gólem; la
intro levanta la cabeza, se recoge y se encabrita. Muerte: retrocede, se le doblan las rodillas delanteras y se tumba con
las patas recogidas, a tamaño completo (sin escalar); el estallido lila compartido sale de su cuerpo como antes.

**Suelo.** Fuera los dos tocones del centro (x 23–25 y 34–36): obligaban a la cierva a saltar a ellos al trotar (el
movimiento «ortopédico») y la embestida los atravesaba. La respuesta a la embestida es ahora el esquive a través de su
cuerpo (invulnerable, atraviesa cuerpos) o, desde la fase 2, rebotar en una seta. Se quedan las dos raíces de 2 m junto
a las repisas (x 15–16 y 42–43): son la forma de subir a la repisa a castigarla cuando salta allí en la fase 3.

### Casos límite

- El gólem está encima del punto al brotar: la seta espera; brota cuando se va.
- La cierva está encima: igual; al trotar se aparta.
- Golpe desde arriba mientras embiste: tropieza y para en seco (la embestida se cancela).
- Golpe desde arriba en la repisa o en pleno salto: daño normal, sin tropiezo.
- Derrota con setas en el aire: se marchitan; la sala vencida no tiene setas de combate (la seta de la repisa derecha
  sigue como estaba).
- Muerte del gólem: la sala se recarga y las setas se van con la jefa.
- `-nucleoBossAttack charge|root|spore|leap` fuerza un ataque (capturas); `-nucleoBossHealth 60` empieza en la fase 2.

## L8, Serpiente de cristal: el islote que se rompe y el golpe en el cruce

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
5. **Golpe en el cruce: la derriba.** Desde 0ac (2026-12-07) el salto en arco ya no existe: mientras **cruza la
   pantalla** (`CrossActive`, ver «El cruce» más abajo) un puñetazo en la cabeza la derriba (una vez por cruce). El puñetazo que la
   derriba hace daño normal; destello, chispas, sacudida.
6. **Caída con peso.** La cabeza da un respingo de `knockPop` 0,7 m y cae en parábola con `knockGravity` 30 m/s², el
   hocico hacia abajo, hasta el **borde** con agua más cercano a `knockReach` 5 m (la cabeza queda **sobre la roca**,
   `stunIn` 0,6 m dentro del borde, `stunAbove` 0,55 m sobre él, y el cuello cuelga por el borde hasta el agua); si no
   hay ninguno, cae **de panza al agua** (`stunFloat` 0,35 m sobre la superficie, el cuerpo flotando detrás). Al llegar:
   golpe de piedra (sacudida, `land_heavy`, polvo de aterrizaje) o gran salpicadura, y el cráneo se aplasta un instante.
7. **Aturdida.** `stunTime` 1,2 s en el suelo: la cabeza abajo, la mandíbula floja, los ojos apagados que parpadean, un
   temblor que se va apagando. No hace daño por contacto. Los puñetazos en la cabeza hacen **×`stunMult` 1,5** (también
   durante la caída). Los últimos `stunRecover` 0,3 s se recompone (levanta la cabeza y la sacude: la anticipación) y
   vuelve al agua; si estaba sobre un borde, sale primero por fuera del borde (nunca atraviesa la roca).

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `isletBreak` / `isletWarn` / `isletFall` / `isletPieces` | true / 1,0 s / 2,2 s / 3 | aviso de ~1 s pedido; trozos que se leen |
| `isletHeroMargin` / `isletHeroAbove` | 1 m / 4,5 m | "sobre el islote" incluye el salto (2,3 m) y el rebote de seta |
| `knockPop` / `knockGravity` | 0,7 m / 30 m/s² | respingo y caída pesada (~0,5 s desde un islote) |
| `knockReach` | 5 m | de un islote o una orilla casi siempre cae en un borde, a mano del gólem |
| `stunTime` / `stunMult` / `stunRecover` | 1,2 s / ×1,5 / 0,3 s | premio del cruce, no la única forma de ganar (roadmap 0ag: era ×2) |
| `stunAbove` / `stunIn` / `stunFloat` | 0,55 / 0,6 / 0,35 m | la barbilla en la roca, alcanzable con un puñetazo normal |

### Casos límite

- El gólem está en el islote elegido cuando acaba el aviso (saltó a él durante el aviso): cae con los trozos al agua,
  sin daño, y nada (AGUA). Nunca se elige el islote en el que está al empezar.
- Vencida mientras el islote se agrieta: la rotura se anula (se queda entero, las grietas se apagan). Si ya caía,
  termina de caer.
- Muerte del gólem o recarga: la sala se reconstruye entera, con los dos islotes. La sala vencida también los tiene.
- Golpe en el aire lejos de todo borde: cae al agua, flotando; un gólem que nada a su lado puede pegarle.
- ~~Golpe con la cabeza aún al ras del agua: sin derribo.~~ Desde 2026-12-07 (decisión del desarrollador) cualquier golpe en la cabeza durante el salto la derriba; `knockMinAbove` solo marca cuándo destella.
- QA: `-nucleoBossHealth <h>` (ahora también en L8) empieza con esa vida (45: fase 2, el islote se agrieta enseguida);
  `-nucleoBossAttack dive|sweep|spit`; el piloto `guion` tiene el paso nuevo `JumpPunch:<s>` (saltar y pegar en el
  aire a los s segundos; signo = dirección).
- Pruebas: `production/qa/evidence/l8-mecanica/` (`isla.mp4`, `cabeza.mp4` y capturas).

### Pasada de jefes (roadmap 0m, 2026-12-07)

- **Avisos a 1,5 s** (zambullida, barrido, escupitajo y el lance nuevo; en fase 2 ×0,85 = 1,275 s). Decisión del
  desarrollador: se leían tarde.
- **Sin rincón seguro.** Solo elige un ataque que alcance al gólem donde está (`SerpentBrain.Reaches`: el arco de la
  zambullida lo cruza, desde el otro lado si hace falta; el escupitajo necesita cielo encima; el barrido, que esté a su
  alcance); si ninguno llega, espera 0,25 s y vuelve a mirar. Con el gólem **bajo el agua** usa el **lance** (aviso
  1,5 s alineándose a su pecho, 0,5 s de embestida de 6 m que lo atraviesa, y queda quieta bajo el agua: la ventana).
  Prueba: gólem quieto en 11 puntos de L8 (orillas, esquinas, puntas del islote, orilla techada, fondo) atacado en < 6 s.
- **"Pégame ahora":** cuando la cabeza en el salto sube lo bastante para tumbarla, destella en tres pasos turquesa
  (`4fd0c4`, `a6eedf`, `e8fff8`) y suena `serpiente_head_cue`, una vez por salto.
- **Las placas son un fallo**, no un golpe: sin hitstop, el gólem retrocede, chispa fría, `armor_clang` y las placas
  destellan `c9d8ff`. Un golpe en la cabeza suelta astillas de cristal y suena seco (`crystal_head_hit`). El mismo
  rebote (`ZoneGame.BlowDeflected`) en todos los jefes con armadura o guardia.

### Rediseño: plataformeo desde arriba y un aviso por ataque (roadmap 0w y 0t, 2026-12-07)

Decisión del desarrollador: el agua es de la serpiente, el gólem pelea desde arriba reaccionando a lo que ella hace, y
cada ataque se reconoce de lejos. Todo se esquiva con salto y movimiento solos (justo sin más); **actualización del
desarrollador (2026-12-07):** el esquive (dash con invulnerabilidad, también en el aire) se separará de romper muros y
llegará en G11, así que en L8 el gólem lo tendrá: cada ataque se puede esquivar también con él (atravesar la cabeza del
barrido, salir de la lluvia de pinchos, cruzar el hueco del salto en arco). Romper muros (FUERZA) sigue siendo la
recompensa de L8. La separación la hace otra tarea; `jefe.sh` L8 aún no lleva el esquive.

1. **Sala.** Sin setas en el agua. Escalera de islotes a distancia de salto (salto 2,3 m de alto, ~5 m de largo):
   orilla (1 m) → primer escalón 3 m (x 13–16 / 40–43) → segundo 5 m (x 19–22 / 34–37) → **corona 7 m** (x 26–30);
   huecos de 2–3 m, escalones de 2 m, agua abierta en cada hueco (por ahí sale ella). Al caer al agua: nadar a una orilla,
   salir de un salto (1 m) y subir. `tools/design/salas_lagos.py` lo comprueba (cada islote sin setas, ninguna seta en
   el agua).
2. **Avisos distintos (1,5 s; fase 2 ×0,85), cada uno con su sonido** (`tell_serpiente_*`, `gen_criaturas.py`):
   - **Escupitajo:** sube alta, se echa atrás `spitRear` 1,3 m y se le hincha la garganta (un cristal bajo la mandíbula)
     con luz turquesa en tres pasos (`4fd0c4`, `a6eedf`, `e8fff8`); suena un zumbido vidrioso que sube. Al escupir la
     cabeza vuelve adelante. Se esquiva corriendo y saltando a otro islote.
   - **Barrido:** la cabeza se pega baja al borde lejano del islote del gólem (`sweepHug` 0,5 m sobre él,
     `sweepHugOut` 1 m fuera), mirando a través de él, y la cola sale del agua al otro lado del islote y se enrosca
     (`tailCoilHeight` 2,6 m, últimos `tailCoilSegments` 8 segmentos; la cola enroscada no hace daño); traqueteo de
     placas. Se esquiva saltando la cabeza o pasando a otro islote.
   - ~~**Salto en arco:**~~ (sustituido por el cruce, 0ac) se hunde del todo (`diveSink` 3 m) y una estela de espuma corre hasta el punto por donde
     saldrá, que hierve cada vez más; burbujeo grave. Se esquiva quedándose quieto o apartándose; en el aire es el
     derribo (golpe en la cabeza → cae aturdida ×1,5).
   - **Embestida bajo el agua** (solo si el gólem está en el agua): una V de espuma sobre su cabeza apunta al gólem y
     avanza (`lungeCreep` 1,2 m); rumor de agua que se acerca. Se esquiva saliendo del agua o subiendo.
3. ~~Sustituido por el cruce (0ac).~~ **El salto en arco nunca da a un gólem quieto** (informe del desarrollador: "siempre me da"): sobre todo el islote u
   orilla del gólem, y a menos de `diveGroundMargin` 2,2 m de él, el centro del arco va al menos `diveGroundClear` 3,3 m por
   encima (gólem 2,3 m + media cabeza); si no, el salto sube, se empina o sale/entra más lejos (`ClearGround`). Nunca sale
   ni entra junto al gólem. Solo hace daño a quien salta contra ella. **Cualquier golpe en la cabeza durante el salto la
   derriba** (decisión del desarrollador: sin esperar al destello, que queda como pista al salir del agua) → aturdida ×1,5.
   Prueba `Dive_NeverHurtsAGroundedGolem` (15 puntos de pie en todos los islotes y orillas, tres puntos de partida).
4. **Escupitajo, una ráfaga fija:** los pinchos caen alrededor de donde estaba el gólem al escupir (`spitSpread` 2,4 m):
   se esquiva con un paso de ~1,2 m entre dos pinchos o saliendo del islote (`Spit_IsAFixedVolley_StepBetweenTheShards`).
5. **Ritmo:** `attackGap` 1,5 → 0,6 s (fase 2 ×0,7), `retreatTime` 0,45 s, `firstAttackDelay` 1,2 s; descanso
   `restTime` 2 s a `restOut` 1,1 m del borde (3–4 puñetazos).
6. **Ventana de castigo donde está el gólem:** tras el salto en arco y el escupitajo descansa junto a un borde del islote del gólem si hay uno a `restHeroLedgeReach` 9 m (antes, junto al borde más cercano al final del ataque, que con tantos islotes solía ser otro). **Pegar desde el agua vale la mitad** (`waterPunchMult` 0,5): se puede, pero lo bueno es pegar desde los islotes
   (descanso en el borde, derribo en el aire).
7. **Vida:** `punchDamage` 1,43 → 1,66: 61 puñetazos sin mejoras (antes 70). Es la única excepción a la curva creciente
   (F6 pide 65).
8. **El islote que se rompe, apagado** (`isletBreak` false): con la escalera, un escalón roto cortaría la vuelta desde el
   agua. El código y sus pruebas siguen (se enciende desde el JSON).
9. Pruebas: `SerpentLogicTests` (`NewL8_StaircaseOfIslets_AtJumpDistance`, `FromTheWater_BlowsOnHerHeadAreWeaker`,
   `Telegraphs_EachHasItsOwnShape`; el gólem quieto en 19 puntos de la sala nueva es atacado en < 6 s); capturas en
   `production/qa/evidence/l8-rediseno/`. **Sin comprobar a mano:** cómo suenan los cuatro avisos y la sensación.

### Salidas del agua (roadmap 0af, 2026-12-07)

Un salto desde el agua (flotando, el centro del cuerpo en la superficie) sube ~1,15 m por encima de la superficie: las
orillas de 1 m quedaban justo al límite y el gólem no salía. Ahora hay salidas visibles: un **escalón a ras del agua**
al pie de cada orilla (agua → escalón → orilla 1 m → primer islote 3 m) y, junto a cada primer islote por el lado de
dentro, otro escalón a ras del agua y una **roca de 1 m** (agua → escalón → roca → primer islote). Desde cualquier
punto del agua abierta hay una salida a ≤ 8 m (< 2 s nadando). Se quitó también el lanzamiento invisible: bajo el agua
solo una seta viva lanza al gólem; cualquier otro impulso hacia arriba se queda en la velocidad de subida. Prueba:
`AguaTests.L8_FromAnywhereInTheLake_AnExitIsAFewSecondsAway_AndLeadsBackToTheCrown`.

### El cruce (roadmap 0ac, 2026-12-07): sustituye al salto en arco

Diseño del desarrollador. El salto en arco (`DiveLeap`, `ClearGround`, sus avisos y pruebas) se quita; en su lugar:

1. **Sale de la pantalla** por un lado (alternando; el primero, por el lado donde tiene la cabeza): bajo el agua hasta
   `crossScreenHalf` 13,5 + `crossOffscreen` 3 m del centro de la pantalla (centrada en el gólem y dentro de la sala).
2. **Aviso (`crossTelegraph` 1,5 s; fase 2 ×0,85):** un destello corre por toda la pantalla, de lado a lado (desde el
   lado por el que saldrá), a la altura a la que cruzará: trazos de luz finos y rotos en una línea, cada uno de su
   largo y un pelo fuera de la línea, con un frente brillante que corre en la primera mitad. Solo pasos de la paleta
   (`4fd0c4` mientras corre, `a6eedf` sostenido, `e8fff8` parpadeando al final), sin halos redondos ni fundidos. Sonido
   propio `tell_serpiente_cross` (un trazo vidrioso que corre con tics de cristal cada vez más juntos y una nota de
   litófono que tiembla hasta que llega; `gen_criaturas.py`).
3. **Cruza en línea recta** a `crossSpeed` 28 m/s, la cabeza delante y el cuerpo detrás por la misma línea, a
   `crossAbove` 0,5 m sobre el techo de la plataforma del gólem (fijada al empezar el aviso), de fuera de la pantalla a
   fuera de la pantalla (cola incluida). Pasa por delante de las rocas (`crossZ` −1,6) para que la línea nunca parezca
   atravesar los otros escalones. Al salir vuelve bajo el agua junto a la plataforma del gólem y **descansa en su
   borde** (la ventana de siempre, `restTime` 2 s).
4. **El jugador decide:** saltar por encima (con buen tiempo: ventana de salto de ≥ 0,1 s quieto, más corriendo hacia
   ella), dejarse caer de la plataforma, atravesarla con el esquive (invulnerable), o **esperarla y pegarle en la cabeza**
   al pasar → derribo → aturdida ×1,5 (cae al borde más cercano o al agua, como siempre). La cabeza destella y suena
   `serpiente_head_cue` cuando está a `crossCueReach` 7 m del gólem. Para pegarle de frente a esa velocidad la cabeza
   recibe el golpe `crossHeadReach` 1,2 m por delante de su caja.
5. **Daño:** el cuerpo hace el daño de siempre (`damage` 1 corazón). Durante el cruce sus cajas de contacto miden
   `crossHitScale` ×0,8 de alto. Un gólem quieto en esa plataforma recibe el golpe; nunca un gólem en otra plataforma
   (más alta: pasa por debajo; más baja o que se dejó caer: `crossSafeBelow` 1 m bajo el techo, nunca le toca).
6. **QA:** `-nucleoBossAttack cross`. Pruebas (`SerpentLogicTests`): `Brain_Cross_*`, `Cross_AimsAtTheGolemsPlatform_*`,
   `Cross_AlternatesTheSideSheComesFrom`, `Cross_HitsAGroundedGolemOnThatPlatform`, `Cross_ATimedJumpClearsIt` (salto
   real de `giant-motor.json`), `Cross_NeverTouchesAGolemOnAnotherPlatform_OrOneThatDroppedOff`,
   `Cross_APunchOnHerHeadAsSheComes_KnocksHerDown_StunnedTwice`, `AfterTheCrossing_SheRestsAtTheGolemsOwnLedge`, el gólem
   quieto en 19 puntos atacado en < 6 s. Capturas: `production/qa/evidence/l8-cruce/`. **Sin comprobar a mano:** el
   sonido del aviso y la sensación (si la ventana de salto es justa o demasiado estrecha a 28 m/s).

### Cuerpo (auditoría 2026-12-05, fila 12)

Antes, tendida sobre una plataforma era una barra recta de vértebras iguales (un peine), salía del agua como una columna
recta y su cabeza atravesaba los islotes. Ahora (`SerpentBody`, `SerpentArena.Rocks/Steer`, `SerpentBrain.PlanLeap/PlanRise/RestPath`;
pruebas en `SerpentLogicTests`):

1. **El cuerpo sigue a la cabeza.** Cada segmento va por el rastro de la cabeza (`SerpentChain`) y encima corre una onda
   en S que nace a 0,6 m del cuello y viaja de la cabeza a la cola (longitud de onda 6 m): mientras la cabeza avanza, la
   fase avanza con la distancia recorrida (la S se queda quieta en el mundo y el cuerpo se desliza por ella); quieta,
   sigue ondulando despacio (nunca una pose congelada).
2. **Anticipación y continuación.** El tamaño de la onda es un muelle que tiende al de cada estado: se enrosca durante
   el aviso (más onda), se estira en el golpe (menos) y se pasa de largo al cambiar (rebote). La cabeza también: tras el
   barrido sigue un poco en su dirección, tras escupir retrocede, y antes de volver al agua se recoge hacia arriba.
3. **Sale del agua en curva.** El barrido y el escupitajo suben por una curva (`PlanRise`): bajo el agua hasta un punto
   apartado del gólem y en agua libre, arriba casi en vertical y la cabeza se dobla hacia él (un signo de interrogación).
   La entrada de la pelea, igual. Vuelve al agua en un arco corto, alejándose del borde (nunca una caída en columna).
4. **Tendida.** En reposo el cuerpo cede a su peso (`RestPath`): tras el barrido, a lo largo del islote, por encima del
   borde del que vino y colgando hacia el agua; tras el salto o el escupitajo, en gancho desde la cabeza hacia fuera.
   Sobre la roca se apoya en su cara de arriba con jorobas solo hacia arriba y bucles en profundidad.
5. **Nunca atraviesa la roca.** La cabeza rodea la esquina de la roca que tenga delante (`Steer`) y cada segmento se
   saca de la roca por el camino más corto (`PushOut`). El salto nace y cae en agua libre (fuera del islote del gólem) y
   elige el arco más corto que pasa por encima de todo: primero aparta sus extremos, luego empina un poco los lados
   (hasta `sharp` 4) y solo al final sube más. Con el gólem en un islote ya no sale a través de él: lo salta en arco.
6. **Segmentos.** Se estrechan del cuello a la cola (`SegmentScale`, sin cambios) y cada vértebra tiene sus propias
   proporciones, inclinación y cresta (alturas distintas, algunas dobles, algunas cortas). Nada se encoge ni gira.
7. **Golpes.** Las cajas de contacto y de rebote siguen al cuerpo tal como se dibuja (`SerpentBody.HitBox` sobre la
   posición de cada segmento). Tiempos, daño, derribo, aturdimiento, islote que se rompe y fase 2 no cambian; el islote
   que cae deja de contar como roca al empezar a caer.

Pruebas: `production/qa/evidence/l8-cuerpo/` (`subida`, `tendida`, `ciclo`; cada una sola y en
`*-antes-izq-despues-der.mp4`, antes a la izquierda y después a la derecha; `derribo.mp4`: el piloto `guion` con
`Wait:5.0,JumpPunch:0.2` en el islote sigue derribándola en pleno salto). Con el gólem en un islote el salto es más largo
(hasta ~16 m en los mismos 1,25 s), así que la ventana del golpe en el aire es algo más corta (~0,4 s en el piloto).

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
   `slipDamageMult` ×2 y `slipHits` 0: sin tope de golpes, se levanta al acabar `slipTime` (roadmap 0aa: pegar rápido nunca se castiga).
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
| `slipTime` / `slipDamageMult` / `slipHits` | 1,6 s / ×2 / 0 (sin tope) | el premio grande: generoso a propósito |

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

## F6, El Capataz: la embestida y el crisol lleno

Mecánica aprobada (roadmap 2b): si su embestida pasa por un crisol lleno, se quema y queda aturdido. Regla de "Ritmo del
juego": avisos cortos, carrera que acelera y derrapa, ventana de castigo generosa.

**Fantasía.** Un bruto de la fragua que embiste como un toro. El jugador que mira los crisoles lo **ceba**: se pone junto a
un crisol lleno (o al otro lado, en la repisa junto a la pared) para que la embestida y su inercia lo metan dentro. La
escoria le salta por las piernas, se quema, humea y se queda pataleando: es el momento de pegarle.

Adaptación a la sala: los crisoles de F6 son las dos cubetas hundidas en el suelo (x 5–11 y 49–55, una celda de hondo; ver
P10 de `salas-repetitivas.md`), no ollas de pie: por eso no "vuelca" un crisol, sino que mete los pies en la cubeta llena
y la escoria salpica hacia arriba y se derrama (la cubeta queda vacía).

Lógica pura: `Assets/Nucleo/Scripts/Gameplay/ForemanLogic.cs` (`ForemanCrucibles` y `ForemanBrain`; pruebas en
`Assets/Tests/EditMode/ForemanLogicTests.cs`); vista en `Assets/Nucleo/Scripts/World/ForemanBoss.cs`; números en
`Assets/Nucleo/Data/capataz.json`. Clips nuevos del modelo (Lower, PawLow, Charge, Skid, Burn) sobre el esqueleto original del "Giant" con
`tools/art/blender/giant_clips.py` (ver `Assets/Art/CREDITS.md`).

### Reglas

1. **Los crisoles se llenan solos.** El primero empieza a llenarse `crucibleStart` 1 s después de empezar el combate, el
   segundo `crucibleOffset` 3,5 s más tarde; tardan `crucibleFill` 6 s (fase 2: `crucibleFillPhase2` 4 s). Se ve subir la
   escoria (cuerpo oscuro y superficie fundida con borde de costra y veta caliente, del mismo estilo que el crisol del
   fondo de la fragua), chispas que saltan de la superficie, la luz de la superficie que crece con el nivel (su propia
   silueta, sin halos redondos) y el aire que tiembla encima cuando pasa de la mitad. Lleno: borde brillante que late y
   un chasquido.
2. **Lleno se queda lleno** hasta que él cae dentro. Lleno quema al gólem que se meta (1 corazón y lo saca hacia el
   centro); mientras se llena, la cubeta se pisa sin daño.
3. **Embestida baja (2 corazones), que se salta.** Aviso `chargeTelegraph` 0,6 s: se agacha como un toro (clip Lower:
   piernas abiertas adelante y atrás, torso plano, cabeza adelantada, brazos pegados a los costados como un ariete) y
   escarba así (PawLow). Corre igual de bajo (clip Charge): su silueta mide unos 1,55 m en vez de 4,4 m, y su caja de daño
   es esa cuña: `chargeHurtHeight` 1,55 m de alto, `chargeHurtWidth` 3 m de largo, centrada `chargeHurtAhead` 0,6 m por
   delante de sus pies. El salto del gólem llega a 2,3 m: un salto a tiempo le pasa por encima con holgura. Arranca a
   `chargeStartSpeed` 30 % de `chargeSpeed` 13 m/s y alcanza la punta en `chargeAccel` 0,3 s (la zancada se acelera con la
   velocidad). Corre hasta `chargeOvershoot` 5 m más allá del gólem y frena los últimos `chargeSkid` 2,6 m derrapando sin
   levantarse (clip Skid: el pie de delante clavado, chispas y polvo); solo cuando para se yergue.
   **Caer sobre su lomo** (decisión 2026-12-05): si el gólem baja de un salto sobre la cuña mientras corre (cayendo, con
   los pies en la franja `chargeBackBand` 0,55 m bajo el borde de arriba), rebota con un saltito `chargeBackHop` 9 m/s y no
   recibe daño; la embestida queda gastada. Así un salto algo temprano o tardío no se castiga: la ventana real es más
   ancha que la de pasar limpio.
4. **Dónde para.** Si su recorrido llega al borde de un crisol que **no** está lleno, frena en el borde y se tambalea
   asomado (castigo normal, `chargeRecover` 1,2 s). Si el crisol **está lleno**, no frena: mete los pies en él. El final se
   recalcula en cada fotograma hasta que empieza a frenar, así que un crisol que se llena mientras corre también lo atrapa.
5. **Se quema.** La escoria le salta encima (pocas gotas fundidas, dos chispas, sacudida, su rugido; efectos pequeños
   a propósito para que se lea él dentro del crisol), el crisol se vacía
   y él queda dentro, más bajo, `burnStun` 1,5 s: retrocede con los brazos arriba, se encorva dándose manotazos en las
   piernas, pisotea, echa humo (clip Burn estirado a la duración del aturdimiento). Los puñetazos hacen `burnDamageMult`
   ×2 y no hay respuesta de "pegado a él" mientras dura. Después sale trepando `burnClimb` 0,5 s (daño normal) y vuelve a
   su suelo.
6. **Rellenado.** El crisol gastado espera `crucibleRefill` 3 s (fase 2: 1,5 s) y se vuelve a llenar.
7. **Fase 2 (≤ 50 %).** Rellenos más rápidos (arriba) y, si una embestida termina en su suelo, `chargeChainChance` 60 %
   de que encadene otra de vuelta hacia el gólem con un escarbado corto (`chargeChainTelegraph` 0,4 s). Solo una
   encadenada seguida; avisos ×0,85, nunca por debajo de 0,4 s.
8. **Ritmo general** (regla del proyecto): `firstAttackDelay` 0,9 s, `attackGap` 0,7 s, `walkSpeed` 2,4 m/s, aviso del
   mazazo 0,75 s y del empujón 0,6 s (antes 1,4 / 1,0 / 1,8 / 0,9 / 0,8).

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `chargeTelegraph` / `chargeChainTelegraph` | 0,6 / 0,4 s | corto y legible; la encadenada es un escarbado |
| `chargeSpeed` / `chargeAccel` / `chargeStartSpeed` | 13 m/s / 0,3 s / 30 % | se ve arrancar; nada de velocidad lineal |
| `chargeHurtHeight` / `chargeHurtWidth` / `chargeHurtAhead` | 1,55 / 3 / 0,6 m | la silueta agachada; el salto (2,3 m) pasa encima: ~0,46 s por encima de 1,55 m contra ~0,32 s que tarda en pasar (prueba `Charge_IsLowEnough_ThatAJumpClearsHisWholeLength`) |
| `chargeBackBand` / `chargeBackHop` | 0,55 m / 9 m/s | caer sobre su lomo rebota sin daño |
| `chargeSkid` | 2,6 m | el derrape se lee y deja ver la inercia que lo mete en el crisol |
| `chargeMinRun` | 2 m | no embiste por menos (salvo hacia un crisol lleno) |
| `crucibleFill` / `crucibleFillPhase2` | 6 / 4 s | uno lleno cada pocos ataques: da tiempo a cebar |
| `crucibleRefill` / `crucibleRefillPhase2` | 3 / 1,5 s | |
| `crucibleStart` / `crucibleOffset` | 1 / 3,5 s | nunca se llenan a la vez |
| `burnStun` / `burnDamageMult` / `burnClimb` | 1,5 s / ×2 / 0,5 s | el premio grande: 3–4 puñetazos dobles |
| `burnInset` | 0,25 m | sus pies caen dentro de la cubeta, pasado el borde |

### Casos límite

- **El gólem junto al crisol** (en su suelo, al lado del borde): la inercia de la embestida lo lleva más allá del gólem y
  dentro del crisol lleno; el gólem tiene que saltarla (altura de golpe 1,55 m) o recibir los 2 corazones. Si cae sobre
  su lomo, rebota y sigue a salvo.
- **El gólem en la repisa del otro lado** (entre el crisol y la pared): con el crisol lleno lo ceba sin riesgo; sin
  llenar, el Capataz frena en el borde y no le alcanza (esa repisa ya era un sitio seguro antes de este cambio).
- **El gólem dentro de un crisol que se llena**: le quema (1 corazón) y lo saca; el llenado se ve venir 4–6 s.
- **Muerte, recarga y revancha**: los crisoles viven en el cerebro de cada combate; una sala nueva empieza fría
  (`ForemanCrucibles.Reset`). Derrotado, la escoria se enfría y baja.
- **Derrota mientras se quema**: cae dentro de la cubeta, donde está.
- `-nucleoBossAttack charge` fuerza la embestida; con `-nucleoAt 3,3` el gólem espera en la repisa izquierda y la
  tercera embestida cae en el crisol lleno; `-nucleoBossHealth 45` empieza en la fase 2; `-nucleoCruciblesFull 1` empieza
  con los crisoles llenos (capturas del cebo).

### Pruebas

`production/qa/evidence/f6-mecanica/` (sin invulnerabilidad, con HUD): `embestida.mp4` (1: el gólem se queda quieto, la
embestida le da: destello, retroceso, de 5 a 3 corazones; 2: la salta limpia; 3: cae sobre su lomo y rebota sin daño),
`crisol.mp4` (cebo: el gólem junto al crisol lleno salta la embestida, el Capataz cae dentro, se quema y tres puñetazos
×2 bajan su barra; luego sale trepando), `fase2.mp4` (fase 2: escarbado más corto y embestida encadenada de vuelta, las dos
saltadas), `crisol-fotogramas.png` y `embestida-fotogramas.png` (a tamaño real).

### Arena en el suelo: sin pasarela, lianas ni crisol colgado (roadmap 0ae, 2026-12-07)

Sustituye a la opción B de 0r. El crisol colgado obligaba a que el Capataz estuviera en ese lado (y desde la pasarela
el gólem no llegaba al otro), así que se quitan **el crisol colgado** (cadena, argolla, chorro, charco y su bloque de
ajustes), **la pasarela alta y sus dos lianas**. Toda la pelea es en el suelo, centrada entre los **dos crisoles
hundidos**: la embestida se salta, el esquive atraviesa al jefe y los crisoles llenos son el cebo. El crisol del fondo
(decoración del taller) vuelve a verse.

- **Dentro de un crisol hundido** (pies del gólem por debajo de su suelo durante 0,35 s; o más de `highAbove` 2,5 m
  por encima, que ya solo pasa a mitad de un salto largo y no llega a contar) su único ataque es la **lluvia de
  escoria** (`rainCount` 3 terrones, `rainSpacing` 2,4 m, aviso `slagWarn` 1 s) centrada en el gólem: nunca repite un
  ataque de suelo que no llega. Ya no hay regla de "lluvia para la pasarela".
- Prueba `ForemanLogicTests.IdleHeroAtEveryStandableSpot_IsAttackedWithinAFewSeconds`: gólem quieto en cada punto del
  suelo y en los dos crisoles → atacado en ≤ 6 s.

### Pendiente de comprobar (F6)

- Sensación a mano (solo pruebas, pilotos y grabaciones). Sonidos: se reutilizan clips existentes (`lava_bubble_*`,
  `capataz_raise`, `land_heavy`), sin escuchar.
- Saltarla a mano: el piloto la salta con un guion cronometrado; la holgura medida es de unos 7 fotogramas para pasar
  limpio (más el rebote en el lomo). Falta probarlo con mando.
- La cuña agachada pide piernas muy abiertas (el modelo tiene piernas de una pieza, sin rodilla): mirarlo con el
  desarrollador.

## N2, La Sombra del núcleo: la copia

Mecánica aprobada (roadmap 2b): en la fase 3 hay un momento en que **copia la última habilidad que usó el jugador**.
Regla de "Ritmo del juego": aviso corto, movimiento rápido, ventana de castigo generosa.

**Fantasía.** La Sombra es el propio gólem hecho corrupción. Al final del combate deja de imitarlo de lejos: lo
**lee**. Se yergue, la luz ámbar del gólem le corre por las venas, la violeta se la traga, y le devuelve su propio
movimiento, más grande y corrupto. El jugador aprende a **elegir** qué usa, porque sabe que se lo va a devolver; y el
que lanza piedras descubre que la copia de su lanzamiento se puede devolver de un puñetazo.

Lógica pura: `Assets/Nucleo/Scripts/Gameplay/ShadowMimic.cs` (`HeroAbility`, `HeroAbilityTrack`, `MimicRules`) y
`ShadowLogic.cs` (`ShadowBrain`: estados `MimicRead`, `MimicTelegraph`, `MimicActive`, `MimicExposed`, `MimicStagger`);
pruebas en `Assets/Tests/EditMode/ShadowMimicTests.cs`. Vista en `Assets/Nucleo/Scripts/World/ShadowBoss.cs`
(`MimicPose`, `ShadowMimicStone`, `ShadowPurifyBurst`). El registro de habilidades vive en `ZoneGame` (`NoteAbility`,
en `ZoneGame.Jefes.cs`) y se le pasa a la Sombra al nacer. Números en `Assets/Nucleo/Data/sombra.json` (`mimic*`).
Su cuerpo es el gólem del jugador animado con poses clave (roadmap 0ai, `Resources/sombra-anim.json`, el mismo formato que `golem-anim.json`: torso, hombros, cabeza, pies; `ShadowAnim`), con anticipación, golpe y continuación en cada ataque sobre los relojes del cerebro (los tiempos no cambian), pasos reales (el `FootPlanner` del gólem), respiración, mirada al gólem, un respingo al recibir un golpe y un temblor (solo traslación) en el último tiempo de cada aviso. **Muerte:** el golpe lo echa atrás, se yergue a su altura completa en un último rugido (brazos arriba, cabeza atrás) mientras las venas pasan a luz cálida, y a los 1,3 s reales (`stage.burstAt`) el cuerpo estalla en la explosión lila compartida (`BossBurst`); su luz va a la puerta del núcleo. Nunca encoge ni gira. Antes: cada copia usa la pose del gólem para esa
habilidad (el ovillo del pisotón, la embestida, el golpe de purificar), con anticipación y continuación propias.

### Reglas

1. **Qué recuerda.** Cada vez que el gólem usa una habilidad, se anota: Pisotón (al empezar), Embestida (al arrancar),
   Lanzar (cuando la piedra sale), Purificar / Purificación profunda (cuando el golpe toca el suelo), y también las que
   no son de combate (Trepar al saltar de una pared, Lianas al agarrarse; Glifos y Setas existen en la regla pero no se
   usan en N2). Se recuerda durante toda la partida: tras morir, la revancha copia lo último que hizo.
2. **Qué copia.** La última habilidad **de combate**: Pisotón → pisotón copiado, Embestida → embestida copiada, Lanzar →
   lanzamiento copiado, Purificar → purificación copiada. Si lo último fue Glifos, Lianas, Trepar o Setas, copia la de
   combate usada antes. Si el gólem aún no ha usado ninguna, copia el pisotón (`mimicDefault`).
3. **Cuándo.** Solo en la fase 3 (`mimicPhase`). El primer ataque de la fase sigue siendo el suelo corrupto; el
   **segundo** es una copia (`mimicFirst` 2) y después una de cada tres (`mimicEvery` 3: ataques 2, 5, 8...).
4. **El aviso: la lectura.** Todas las copias empiezan igual (`mimicRead` 0,3 s): se yergue, la cabeza arriba, los
   brazos se abren, tiembla, y la luz **ámbar del gólem** le recorre las venas y los ojos; suena `tell_sombra_copia` (el
   tintineo del gólem al revés, tragado por la voz violeta) y, encima, el sonido del gólem de esa misma habilidad. Luego
   el preparatorio del movimiento copiado (la violeta se come el ámbar): aviso total 0,55–0,77 s en la fase 3.
5. **Pisotón copiado** (2 corazones el cuerpo, 1 la ola). Se hace un ovillo (`mimicStompTelegraph` 0,35 s) con una mancha
   violeta en el suelo que **sigue al gólem** hasta el despegue; sube recto `mimicStompApex` 6 m en 0,42 s, se queda hecho
   una bola 0,14 s y cae a plomo, los pies por delante y los brazos arriba, en 0,16 s sobre la mancha (fija desde el
   despegue). Al caer, **una ola alta** a cada lado (`mimicWaveHeight` 1,1 m, más que la de su pisotón normal, 0,7;
   `mimicWaveSpeed` 10 m/s, toda la sala): **se salta**. Luego se queda con las piernas hundidas y las manos en el suelo
   `mimicStompExposed` 1,6 s.
6. **Embestida copiada** (2 corazones). Rehecha el 2026-12-06 (el desarrollador: nada de encoger al jefe ni hacerlo
   girar; **nunca** se escala ni se hace girar a un jefe). Es la Embestida del gólem a tamaño completo y corrupta, con su
   cuerpo y sus articulaciones, sin escalas ni giros: una **arremetida corta y apuntada**, de hombro.
   - **Anticipación** (`mimicChargeTelegraph` 0,5 s; con la lectura, 0,68 s en la fase 3): se echa atrás, pecho arriba y
     brazos recogidos, y luego **se clava**: baja el peso, hombro y cabeza abajo y adelante, el pie de atrás escarba el
     suelo, tiembla. A la vez se abre una **grieta de cristales violetas** por el suelo, rápida (en el primer 22 % del
     aviso), desde sus pies hasta donde parará su frente: cristales a los dos labios (0,3–0,45 m), una veta de luz
     propia a ras de suelo entre ellos (sin halo) y una cresta de tres cristales (hasta 1,1 m) al final: el camino exacto
     y su final. La puntería sigue al gólem durante
     la lectura y **se fija** al empezar la anticipación.
   - **Arremetida**: el frente para `mimicChargePast` 1,1 m más allá de donde estaba el gólem (sus pies recorren entre
     `mimicChargeMinReach` 2 y `mimicChargeReach` 6,5 m), a `mimicChargeSpeed` 16 m/s casi de golpe (`mimicChargeAccel`
     0,1 s); los últimos `mimicChargeSkid` 1,5 m frena hasta el 35 % con el pie de delante clavado y el cuerpo aún echado
     adelante. Caja de daño = su cuerpo inclinado: `mimicChargeHurtWidth` 3 m, `mimicChargeHurtAhead` 0,6 m por delante de
     sus pies, `mimicChargeHurtHeight` 4,4 m. **No se salta.**
   - **Continuación**: tropieza y cae de bruces sobre manos y rodillas, resbala y se levanta (`mimicChargeExposed` 1,8 s,
     cerca del gólem: se castiga sin perseguirle). Si la pared está dentro del recorrido, se estrella de hombro y queda
     aturdido (`mimicChargeCrashExposed` 2,2 s).
   - **Esquivar**: salir de la línea (retroceder más allá de su final: ~1,8 m desde donde se estaba).
   - **El choque (el contraataque del espejo)**: si el gólem le sale al encuentro de frente con **su propia Embestida**
     mientras arremete (`GiantAction.Ram`, mirando hacia él, a `mimicClashReach` 0,8 m o menos de su frente), chocan:
     destello, polvo y esquirlas, parón de 0,12 s, el gólem sale despedido sin daño (`mimicClashKnockX` 9,
     `mimicClashKnockY` 5 m/s) y la Sombra pierde `mimicClashDamage` 2, retrocede `mimicClashPush` 1,6 m por su línea y
     queda tambaleándose `mimicClashStagger` 2 s (ventana de 3 puñetazos). Es la respuesta cuando el gólem está
     arrinconado contra la pared: la copia solo existe si el gólem ha usado la Embestida, así que siempre la tiene.
     Cruza el foso pero nunca para dentro.
7. **Lanzamiento copiado** (1 corazón). Se lleva la mano a la espalda, **se arranca uno de sus cristales** y lo echa atrás
   (`mimicThrowTelegraph` 0,5 s); lo suelta bajo, de lado, y vuela recto al pecho del gólem a `mimicStoneSpeed` 11 m/s.
   **Un puñetazo lo devuelve**: se llena de la luz ámbar del gólem y vuelve recto a su pecho a `mimicReflectSpeed`
   20 m/s; le quita `mimicReflectDamage` 4 (casi dos puñetazos) y lo **tambalea** `mimicStaggerTime` 2 s (echado atrás,
   luego doblado sobre el pecho, temblando). Si no se devuelve, se esquiva saltando o apartándose y la ventana es más
   corta (`mimicThrowExposed` 1,1 s). Si el gólem está a menos de `mimicThrowRoom` 6,5 m, durante el aviso da un salto
   atrás de hasta `mimicThrowBackstep` 3,5 m (nunca al foso: se para en su borde) y, si no tiene sitio, suelta el
   cristal antes: siempre tiene al menos ~2,5 m de recorrido para que el puñetazo llegue.
8. **Purificación copiada** (2 corazones). Los dos puños arriba, la luz de las grietas reuniéndose, se pone de puntillas
   (`mimicPurifyTelegraph` 0,6 s) y los clava en el suelo: cristales violetas brotan uno tras otro desde sus puños hacia
   fuera, a los dos lados, hasta `mimicPurifyReach` 5 m de su cuerpo (`mimicPurifySpeed` 22 m/s, `mimicPurifyHeight`
   1,4 m, `mimicPurifyActive` 0,3 s cada uno). **Se sale** corriendo en el aviso (o se salta). Luego se queda con los
   puños clavados `mimicPurifyExposed` 1,6 s.
9. **Castigo.** Tras cada copia la ventana no tiene tope de golpes (`mimicWindowHits` 0, roadmap 0aa: la Sombra no bloquea nunca) y su respuesta de
   "pegado a él" (CrowdGuard) no salta en ella. Dura su tiempo de exposición.
10. **Sin halos ni anillos.** Todo lo copiado es violeta de la corrupción (cristales, mancha, olas, polvo); el único
    ámbar es la luz robada en la lectura y el cristal devuelto. Las chispas del cristal devuelto son trozos, no anillos.

### Suelo firme y columnas de lava (roadmap 0ai, 2026-12-07)

- **Sin rotura de losas:** `floorBreakPhase` 0 y la sala N2 ya no tiene foso (`salas_nucleo.py`); todo el combate es en
  suelo firme. Las menciones al foso de abajo (pisotón, embestida, salto atrás) quedan como regla dormida en el código
  (solo se activa con un foso en la sala y `floorBreakPhase` > 0; las pruebas la ejercitan con 3 a mano).
- **Columnas de lava** (`ShadowAttack.Lava`, desde la fase 2, `lavaPhase` 2; entra en el sorteo normal): levanta los
  dos brazos hacia la bóveda (`lavaTelegraph` 0,45 s) y aguanta la pose mientras sobre cada columna cae **una línea
  fina, como el residuo de un rayo** (`lavaWarn` 1,3 s; roadmap 0ak): 1-2 píxeles de ancho, del suelo hasta lo alto de
  lo que ve la cámara (la bóveda suele quedar fuera), rota en trozos con quiebros de un píxel y uno o dos hilos más
  tenues al lado, y un pelo de brasa en el suelo con el ancho de la columna. Golpea unos fotogramas en oro pálido, se
  queda en brasa y chisporrotea cada vez más rápido y más caliente hasta la caída. El mismo lenguaje que el cruce de la
  serpiente, en pasos de paleta duros (brasa `c84a14` → naranja `ff7a24` → oro pálido `ffd08a` que parpadea a
  fotogramas enteros al final), sin halos. Las líneas aguantan hasta que la lava entra en pantalla. La columna es
  lava, no un bloque: tiras de ancho desigual que caen cada una con su retraso y una gota delante, bandas de los tres
  pasos que bajan (el flujo), borde exterior mordido, salpicaduras y un charco al pie, y al acabar se adelgaza en hilos
  y deja una línea de brasa en el suelo que se apaga. Todo ajustado a la rejilla de píxeles. Suena `tell_sombra_lava` (sintetizado en `gen_jefes_sfx.py`: retumbo de
  magma que sube, chisporroteo, tres toques magenta que bajan y un crujido al final). Luego cada columna cae de la
  bóveda al suelo en `lavaFall` 0,2 s, quema `lavaActive` 0,45 s (`lavaHearts` 1, a cualquier altura) y se adelgaza.
- **Huecos:** columnas de `lavaColumnWidth` 3 m con huecos sorteados en cada uso entre `lavaGapMin` 2,8 m y
  `lavaGapMax` 4,8 m (el gólem mide 1,3 m). Junto a una pared, o la columna toca la pared o el hueco mide al menos
  2,8 m (nunca una rendija). Nunca todo cubierto; con 1,3 s de aviso un hueco está siempre a menos de ~3,5 m.
- Pruebas: `ShadowLogicTests.LavaColumns_AlwaysLeaveGapsTheGolemFitsIn_NeverCoverEverything_AndChange` (200 usos:
  huecos ≥ 2,8 m o nulos, al menos dos huecos seguros, nunca todo cubierto, el patrón cambia) y
  `LavaColumns_WarnLongEnough_AndHeHoldsTheCastUntilTheyBurnOut`.

### Ritmo (fases 1–3, regla de velocidad)

`firstAttackDelay` 1,0 s (antes 1,5), `attackGap` 0,75 s (1,1), `walkSpeed` 2,8 m/s (2,2); avisos: puñetazo 0,6 s (0,8),
pisotón 0,65 s (0,9) con 0,65 s en el aire (0,75), embestida 0,7 s (1,0) a 13 m/s (12), lanzar 0,65 s (0,9), suelo
corrupto 0,55 + 1,0 s (0,7 + 1,2). Las ventanas de castigo no cambian.

### Números de referencia

| Campo | Valor | Por qué |
|---|---|---|
| `mimicPhase` / `mimicFirst` / `mimicEvery` | 3 / 2 / 3 | se enseña en cuanto empieza la fase; luego, sin saturar |
| `mimicRead` | 0,3 s | un pulso que se ve, distinto de todos sus avisos |
| `mimicStompApex` / rise / hang / drop | 6 m / 0,42 / 0,14 / 0,16 s | 0,72 s desde que la mancha se fija: da para salir |
| `mimicWaveHeight` / `mimicWaveSpeed` | 1,1 m / 10 m/s | salto del gólem 2,3 m; más alta que la normal: se lee como "la tuya" |
| `mimicChargeSpeed` / `mimicChargePast` | 16 m/s / 1,1 m | rápida; el frente para a un paso detrás del gólem: se sale de la línea retrocediendo ~1,8 m y queda a un paso y un puñetazo (prueba `CopiedCharge_TheLineIsLeftInTime_AndHeStopsAPunchAway`, también a quemarropa) |
| `mimicChargeHurtHeight` | 4,4 m | su cuerpo inclinado a tamaño real, no se salta (la esquiva es salir de la línea o el choque) |
| `mimicClashStagger` / `mimicClashDamage` | 2 s / 2 | chocar de frente vale más que esquivar (prueba `CopiedCharge_MetHeadOnByTheGolemsOwn_StaggersHim`) |
| `mimicStoneSpeed` / `mimicReflectSpeed` | 11 / 20 m/s | se ve venir; vuelve rápido |
| `mimicReflectDamage` / `mimicStaggerTime` | 4 / 2 s | el premio grande: devolverla vale más que esquivarla |
| `mimicPurifyReach` / `mimicPurifyTelegraph` | 5 m / 0,6 s | desde sus pies se sale corriendo (6,5 m/s) en el aviso |
| `mimic*Exposed` | 1,1–2,2 s | ventanas generosas, 3 puñetazos |

### Casos límite

- **Nada que copiar:** pisotón (`mimicDefault`). Si lo último fue Trepar o Lianas, la de combate anterior.
- **Cristal devuelto** durante su rugido de fase o con él en el aire: no le hace nada (se deshace al llegar). Si le
  quita la última vida, muere ahí.
- **Foso abierto** (fase 3): el pisotón copiado nunca cae en el foso; la embestida lo cruza; el salto atrás del
  lanzamiento se para en el borde.
- **Gólem arrinconado** contra la pared en la embestida copiada: no hay sitio detrás del final de la línea; la salida es
  el choque (su propia Embestida). Si le alcanza, la Sombra sigue y se estrella de hombro (aturdimiento largo).
- **Gólem debajo de él** (pegado a sus pies): la arremetida mínima (2 m) le alcanza al salir; se sale igual de la línea en
  la anticipación, o se choca.
- **Derrota a mitad de una copia:** todo lo suyo (cristal, olas, púas) desaparece con él; la muerte es la de siempre (último rugido y estallido lila).
- QA: `-nucleoBossAttack mimic` fuerza copias; `-nucleoPilot combate -nucleoGuion "Wait:0.3,Stomp:0.35"` hace que el
  gólem use una habilidad y luego pelea el piloto (`GuionThenInput`); el piloto devuelve el cristal con un puñetazo
  (`BossHazards.Parry`). `-nucleoBossHealth 32` empieza en la fase 3 (con rugido).

### Pruebas

`production/qa/evidence/n2-mecanica/` (todas sin `-nucleoInvulnerable`): `copia-pisoton.mp4` (lee, se hace bola, cae;
el gólem salta la ola y castiga), `copia-embestida.mp4` (sin invulnerabilidad: primero le alcanza con el gólem quieto; luego el piloto sale de la línea
y castiga el tropiezo; luego le choca de frente con su Embestida, tambaleo y castigo; `embestida-copia-fotogramas.png`,
una fila por caso; `-nucleoPilotChoque 4` hace que el piloto choque desde la 4.ª copia),
`copia-lanzar.mp4` (el piloto devuelve el cristal tres veces: tambaleo y castigo), `copia-purificar.mp4` (la primera
la esquiva saliendo; la segunda le alcanza: 2 corazones), `fase3.mp4` (fase 3 sin forzar: rugido, suelo corrupto, y
la copia del pisotón como segundo ataque), `copia-fotogramas.png` (arriba el pisotón, abajo el lanzamiento).

### Pendiente de comprobar (N2)

- Sensación a mano (solo pruebas, pilotos y grabaciones). Sonido nuevo `tell_sombra_copia` sintetizado y medido, sin
  escuchar; los ecos usan los sonidos del gólem.
- Cristal devuelto a quemarropa aligerado (destello 0,08 s, una sola rotura pequeña, chispas espaciadas en el
  aturdimiento) y rugido de cambio de fase sin anillo: esquirlas de cristal violeta saltan de su lomo y caen
  (`devolucion-limpia-fotogramas.png`, `rugido-fase-fotogramas.png`). La nube de polvo del rugido es grande: mirar en juego.
- Embestida copiada aprobada (2026-12-06). La grieta se ve bien al zoom real, pero aunque el material va empujado al
  azul y oscuro, la luz cálida del Núcleo la deja magenta (el mismo tono que las vetas y cristales de la Sombra), no
  violeta azulado. El destello del choque deja un anillo de polvo
  alrededor del gólem que parece venir de su propia Embestida, no de la Sombra: mirarlo.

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
