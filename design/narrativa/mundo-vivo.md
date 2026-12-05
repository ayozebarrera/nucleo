# Mundo vivo: purificar se nota, rastros de historia y el campamento que evoluciona

> 2026-12-04. Autor: dirección narrativa. Desarrolla tres ideas de "más vida" aprobadas por el desarrollador:
> **(A)** purificar se nota en el mundo, por sala y por zona; **(B)** rastros de historia sin diálogo (objetos perdidos,
> inscripciones, ecos); **(C)** el campamento del amigo evoluciona con el completado y con lo que trae el gólem.
> Solo diseño: no se ha tocado código ni datos. Lo que aquí se pide a `amigo.json`, a los datos de sala y a los JSON
> nuevos va como propuesta para quien lo construya.
> Leído para escribirlo: `design/concepto.md`, `design/narrativa/prologo-escena.md`, `final.md`,
> `campamento-y-peticiones.md`, `design/estado-del-mundo.md`, `design/progresion-y-mapa.md`,
> `design/arte/capas-de-vida.md`, `corrupcion.md`, `luz-zonas.md`, `design/mapa/puzzle-del-mundo.md` § 13–14,
> `tools/design/salas_*.py` (nombres, notas y celdas de las salas citadas), `Assets/Nucleo/Data/Dialogue/amigo.json`
> y las claves `MEMORIA_*` de `loc/es.json`.
> Lo marcado **(canon nuevo)** añade un hecho al mundo y va a las preguntas del final; el resto es diseño que se puede
> construir tal cual (decidido por recomendación, según `docs/preferencias-desarrollador.md`).

## 0. Lo que este documento respeta (no se toca)

- **Prólogo:** la infancia del amigo **no se cuenta** en el prólogo. Aquí solo se insinúa, con objetos, un eco y una
  frase suya, y nunca se explica del todo.
- **Finales:** el amigo se queda en G1 en los dos; **el mundo jugable queda como está tras cualquier final**; N3 es gris
  hasta la elección (el altar despierta sobre ese gris). Nada de este documento cambia N3 ni depende del final.
- **La Grieta es oscura** (decisión del desarrollador): la cura de la Grieta no sube su exposición; da luz con cosas
  (luciérnagas, haces finos), no con la luz de zona.
- **Recuerdos:** `MEMORIA_1` la ciudad (G9), `MEMORIA_2` **el amigo de pequeño dormido sobre el brazo del gólem** (B8),
  `MEMORIA_3` los suyos bebiendo del manantial (L6), `MEMORIA_4` el último centinela (R9). Los rastros los rodean, no
  los repiten.
- **Corrupción = raíces** que se contraen al purificar; agua turbia `w`, raíces dormidas `r` y muros no son corrupción.
  Qué cuenta como "sala purificada" lo define ya el mapa (`MapRooms`, "Qué es corrupción en una sala"). Aquí se usa la
  misma regla.
- **Campamento:** E0/E1, tarros T1–T4, dibujos D1–D4, peticiones P1–P4 y la regla de dos entradas "de campamento" por
  visita (`paced`, `maxPacedPerVisit` 2) siguen igual. Lo nuevo se suma sin mover nada de sitio.
- **Combate y enemigos:** no se tocan (ver pregunta 3).

---

## A. Purificar se nota en el mundo

### A.1 Estados

**Por sala** (calculado, no se guarda salvo lo indicado):

| Estado | Cuándo | Qué se ve |
|---|---|---|
| **Corrupta** | la sala tiene corrupción pendiente (regla de `MapRooms`) | lo de hoy: tinte gris del campo de corrupción, todo quieto. Además: flores cerradas, sin luciérnagas, sin hojas que caen, sin fauna, el follaje no se mece |
| **Limpia** | toda su corrupción curada, o sala sin corrupción | lo que vuelve en esa sala (tabla A.3, columna "Sala limpia"). Crece en tres etapas (A.2) |
| **Viva** | limpia **y** su zona curada (A.3, columna "Cura de zona") | lo de "limpia" en su última etapa + lo de la zona: luz, niebla, música, fauna |

Una sala con corrupción pendiente en una zona curada sigue **corrupta** en lo suyo (tinte, quietud, sin fauna), aunque
suene la música de la zona curada y tenga su luz. Es la misma regla del mapa: lo pendiente manda.

**Por zona:** *sin curar* / *hito medio* (solo las zonas que ya tienen uno: el Bosque con `CORAZON`, los Lagos con
`AGUA`) / *curada*.

### A.2 Ritmo

**El momento de limpiar una sala (en vivo, la primera vez).** Cuando se cura lo último que quedaba en la sala:

| t (s) | Qué pasa |
|---|---|
| 0 | La última raíz empieza a contraerse (lo de hoy, ~0,8 s) |
| 0,8 | **Ola de sala:** el tinte gris se retira en un círculo desde la raíz curada, a 6 m/s, hasta cubrir la sala |
| 0,8 + d/6 | Lo que alcanza la ola despierta: las flores (`play.accents`) se abren (0,4 s cada una), el follaje empieza a mecerse (amplitud de 0 a 1 en 2 s), el agua de la sala se aclara (4 s) |
| 1,5 | Entran las luciérnagas (`air.fireflies`) con fundido de 3 s, hasta la densidad de la etapa 0 |
| 2,0 | Sonido `room_bloom` (nuevo, sintetizado: tres notas ascendentes cortas, muy bajo, en la tonalidad del tema de la zona) |

Sin texto, sin aviso, sin pausa del juego. El gólem tiene el control todo el tiempo.

**Crecer al volver.** Una sala limpia no queda igual para siempre: crece con los descansos del gólem (el "día" de este
juego, sin reloj). Se guarda, por sala, el número de descansos en el momento de limpiarla.

| Etapa | Cuándo | Qué hay (multiplicadores sobre la densidad del bioma) |
|---|---|---|
| 0 · Recién limpia | hasta el siguiente descanso | `play.accents` ×1, `air.fireflies` ×0,5, `air.leaves` ×0,5, sin brotes |
| 1 · Brota | 1–2 descansos después | `air.fireflies` ×0,8; **brotes** nuevos donde había raíces (hueco nuevo `play.sprouts`: 2–4 brotes de 2 hojas, 0,3–0,5 m, por bloqueo curado, en su base) |
| 2 · Crecida | 3 descansos o más | `play.accents` ×1,3, `air.fireflies` ×1, `air.leaves` ×1, brotes ×1,5 de alto |

En una sala **viva**, la etapa 2 más lo de la zona (`air.fireflies` ×1,3 y el hueco `air.fauna`).

**Qué se ve al volver.** Se guarda por sala la última etapa vista. Al entrar, si la etapa actual (o el paso a viva) es
mayor que la vista: **transición suave de 2 s** (lo nuevo entra con fundido, las luciérnagas desde 0); después se guarda
la nueva. Si no, todo aparece ya puesto. Es la misma idea que el coloreado del mapa (`fadeSeconds`). Cuando exista el
ajuste de "reducir movimiento", la transición dura 0.

**El momento de curar una zona (en vivo).** Tras la purificación del jefe (o lo que cure la zona, A.3):

| t (s) | Qué pasa |
|---|---|
| 0 | La onda limpiadora del jefe (lo de hoy) |
| 2,0 | **Ola de zona:** un frente irregular sale del cuerpo del jefe a 12 m/s y corre **por el suelo** de la sala, pintándolo con los colores vivos de la zona (manchas, matas y brotes; `ZoneWaveGround`, `healWave` en `fx-materiales.json`). Sin anillo. Sonido `zone_heal` (nuevo: un acorde largo del tema de la zona, 3 s) |
| 2,0–6,0 | La música cruza (4 s) de `theme_<zona>` a su variante viva (A.4) |
| 3,0 | La sala del jefe pasa a viva (fauna con fundido de 3 s) |

Las demás salas de la zona se ven vivas al entrar en ellas (con la transición de 2 s la primera vez).

### A.3 Por zona

Los huecos son los de `capas-de-vida.md`. "Luz" son cambios en `luz-zonas.json` dentro de un bloque nuevo `cured` por
bioma (si no hay bloque `cured`, no cambia). Fauna: hueco nuevo `air.fauna` en el JSON del bioma (A.4).

| Zona | Cura de zona (disparador) | Sala limpia: qué vuelve | Zona curada: luz / niebla | Música viva | Fauna (`air.fauna`) | Eco en G1 (A.5) |
|---|---|---|---|---|---|---|
| **La Grieta** | `G11:boss` (la regla del mapa) | el musgo recupera el verde, flores cálidas que se abren, lianas que se mecen, gotas que brillan al caer | **exposición igual** (0,32: decisión del desarrollador); haces finos `shaftStrength` 0,25 → 0,40; `air.fog` ×0,6 | `theme_grieta_viva` | polillas turquesa pequeñas (3–4 px, aleteo de 2 fotogramas) que huyen del gólem; 4 por sala | — (G1 es de la Grieta: se ve vivo sin más) |
| **Bosque Hundido** | `B10:boss` (la Guardiana). Hito medio: `CORAZON` (lo de hoy: luz, raíces dormidas, nido calmado; el mapa colorea con él y no cambia) | flores ámbar, hojas y esporas doradas que caen, las setas **de fondo** se encienden (las de juego no cambian: son cerrojo de SETAS) | `shaftStrength` 0,55 → 0,70; `air.fog` ×0,5 | `theme_bosque_viva` | mariposas ámbar; en la banda Lejos, **siluetas de ciervos** quietas que levantan la cabeza (1 por cada dos salas; eco de la Guardiana cierva) | hojas doradas que caen por la grieta del techo (6 a la vez, despacio) |
| **Lagos Turquesa** | `L8:boss` (la Serpiente). Hito medio: `AGUA` | el agua de la sala pasa de turbia a clara (cáusticas ×1,5), nenúfares que se abren, juncos que se mecen. **L4 pierde la niebla morada con `AGUA`** (pendiente de `campamento-y-peticiones.md` § 10.1) | cristales del techo (`ceil.crystals`) con brillo ×1,3; `air.fog` ×0,5 | `theme_lagos_viva` | peces de luz bajo el agua (3–5 px, en bancos de 4) y libélulas sobre la superficie | las gotas del techo de G1 caen claras, con un destello turquesa (antes oscuras) |
| **Aguas muertas** | `M3:boss` (El Ahogado) | destellos de alga azul pálido ×3; los troncos ahogados sacan hojas pequeñas en la punta; la superficie se mueve | `exposure` 0,68 → 0,78 (la luz que va con el gólem en M5 se queda) ; `air.fog` ×0,7 | `theme_aguas_viva` | peces ciegos pálidos que se apartan del gólem | rumor lejano de agua que corre bajo G1 (sonido, muy bajo) |
| **Los Hornos** | `F6:boss` (El Capataz) | la escoria del fondo se enfría de rojo sucio a ámbar sano; el humo marrón pasa a vapor claro; las coladas, que estaban quietas, corren | braseros encendidos (`fallGlowK` 0,4 → 0,55); sombra igual (`2a0e06`) | `theme_hornos_viva`: con un **yunque lejano** que suena cada 4 compases (la forja vuelve a trabajar) | salamandras de brasa en las paredes (6 px, ámbar), quietas hasta que el gólem se acerca | la hoguera del amigo arde más ámbar y echa chispas (A.5 y C) |
| **La Sima** | sin jefe: **todas sus salas limpias** (bandera nueva `zona:S:curada`, se pone al cumplirse y no se quita) | las setas que brillan desde abajo pasan de verde enfermo a turquesa y ámbar; las raíces muertas que cuelgan sacan brotes en la punta; las esporas suben más deprisa | `exposure` 0,55 → 0,62 | `theme_sima_viva` | esporas grandes que suben despacio y se encienden al pasar junto al gólem | unas pocas esporas suben flotando por G1 |
| **La Cornisa** | sin jefe: **todas sus salas limpias** (`zona:K:curada`) | los árboles doblados sacan hojas; flores de altura en las repisas; el viento arrastra pétalos | cielo un escalón más cálido; nieve de las crestas sin cambio | `theme_cornisa_viva` | **bandadas de pájaros** lejanos en Lejos (siluetas de 2 px, en V) | una corriente de aire mece el toldo y el farolillo del campamento |
| **Las Ruinas** | `R9:boss` (el Último Centinela) | las runas turquesa de las piedras caídas se encienden; musgo verde sobre la piedra clara; el agua de la cisterna (R5) se aclara | haces fríos un poco templados (tinte de haz hacia ámbar 15 %); runas `glow` ×1,5 | `theme_ruinas_viva`: con un **coro bajo** (el mismo color del coro de `ending_theme`) | vencejos que cruzan entre columnas | — (lo cuenta el tarro 4 y `brizna-ruinas`) |
| **El Pozo** | **no se cura en la partida** (es del Núcleo: solo lo curaría el final, y el final no cambia el mundo jugable) | si una sala queda limpia: las brasas suben ordenadas y los glifos de las paredes de H1 se iluminan en ámbar | — | — | — | — |
| **El Núcleo** | `N2:boss` (la Sombra): **solo N1 y N2**. **N3 no cambia nunca** (sigue gris: lo pide la elección) | N1 y N2: el rojo de la roca baja un escalón, los cristales rojos pasan a ámbar | N1/N2: `exposure` 0,6 → 0,7 | `theme_nucleo` sin cambio (el final tiene su propia música) | ninguna | la tiza del campamento dibuja el núcleo (C.2) |

Notas:

- **Variante viva de cada tema** (`tools/audio/synth/gen_music.py`): el mismo tema, mismo tempo y tonalidad, con una
  capa más (contramelodía de campanas o arpa; en los Hornos el yunque; en las Ruinas el coro). En
  `Assets/Nucleo/Data/audio-mix.json`, mapa nuevo `zoneMusicCured` (bioma → tema). Al entrar en una zona curada suena
  directamente la variante. Los temas de jefe no cambian. **No escuchado:** la música sintetizada no la ha oído nadie.
- **Fauna:** partículas o mallas mínimas hechas por código (como las luciérnagas), sin colisión, que no se confunden
  con enemigos: más pequeñas que el enemigo más pequeño, sin contorno, y **huyen** del gólem. Los ciervos del Bosque
  son silueta plana en Lejos; si arte prefiere un modelo CC0 animado, lo elige arte. Presupuesto: como mucho 12
  bichos por sala, 1 llamada de dibujo por tipo.
- **Mapa:** las zonas que hoy no tienen "lo grande de la zona" (todas menos Grieta y Bosque) usan el disparador de esta
  tabla. Grieta (`G11:boss`) y Bosque (`CORAZON`) siguen como están en el mapa.

### A.4 Qué se guarda y datos

| Dato | Dónde | Qué |
|---|---|---|
| `GameState.rests` | partida | contador de descansos (sube cada vez que el gólem se recoge en un descanso `S`) |
| `sala:<id>:limpia` = n | partida, por sala | valor de `rests` al limpiar la sala. Las salas sin corrupción no lo necesitan: su etapa se cuenta desde que se visitaron por primera vez (`sala:<id>:vista` = `rests` de esa visita) |
| `sala:<id>:etapa` = 0–3 | partida, por sala | última etapa vista (3 = viva). Solo para decidir si hay transición |
| `zona:S:curada`, `zona:K:curada` | partida | las dos zonas sin jefe |
| Resto | — | las curas de zona salen de banderas que ya existen (`<sala>:boss`, `CORAZON`, `AGUA`) |

**Partidas viejas:** al cargar, una sala ya limpia sin `sala:<id>:limpia` recibe `rests − 3` (sale crecida, etapa 2) y
`sala:<id>:etapa` igual a la actual (sin transición).

**Datos nuevos (propuesta de forma; claves en camelCase como el resto de datos del proyecto):**

- `Assets/Nucleo/Data/mundo-vivo.json`: `bloom` (velocidad de la ola de sala 6, retardos, duraciones), `stages`
  (multiplicadores de la tabla A.2 y descansos por etapa: 1 y 3), `revealSeconds` 2, `zoneWave` (velocidad 12, grosor
  2 px, retardo 2 s), y por bioma `cure` (bandera o regla), `g1Echo` (qué cambia en G1, A.5).
- `luz-zonas.json`: bloque `cured` por bioma con solo las claves que cambian.
- `Biomes/<bioma>.json`: huecos `air.fauna` y `play.sprouts` (densidad 0 hasta que el estado los pida).
- QA: `-nucleoRests <n>` (fuerza el contador) junto al `-nucleoPurified` que ya existe, para capturar las etapas.

### A.5 El eco en G1: el campamento nota lo de abajo

El amigo no sale de G1, así que lo que se cura abajo **llega hasta él** en una cosa pequeña y concreta (columna "Eco en
G1"). Es lo que comenta en sus líneas nuevas (C.3): no adivina, describe lo que ve en su sala. Ninguno sube la
exposición de G1 (la Grieta sigue oscura); todos caben dentro del charco de luz del campamento o en el aire de la sala.

---

## B. Rastros de historia sin diálogo

### B.1 Tres clases

| Clase | Qué es | Cómo se ve antes | Cómo se activa | Qué pasa | Cuenta |
|---|---|---|---|---|---|
| **Objeto** (O) | algo perdido de los aldeanos | un objeto pequeño en el suelo con **un destello ámbar de 1 fotograma cada 3,5 s** (no lleva corro de luciérnagas: eso es de las peticiones) | botón de interactuar, aviso "coger" | se recoge (sonido `altar_pickup` como las peticiones), sale **una línea** en el aviso pequeño de siempre (`say`), va al inventario con esa línea como descripción y **aparece en el campamento** cuando el amigo lo comenta (C) | al recogerlo |
| **Inscripción** (I) | una losa del pueblo de piedra con glifos turquesa (los de las runas de las Ruinas) | losa con 4–6 glifos que brillan turquesa tenue | interactuar, aviso "leer" (`hud.verb.leer`, nuevo) | **sin `LEER`:** la caja del kit enseña solo la fila de glifos (sin traducir) y no cuenta. **Con `LEER`:** la fila de glifos y debajo la frase. Se puede releer | al leerla con `LEER` |
| **Eco** (E) | una piedra-glifo con una veta ámbar donde el planeta recuerda lo que pasó allí | **dormida** (gris, sin veta) mientras su sala esté corrupta; **despierta** cuando la sala está limpia: la veta **late a la vez que el núcleo del gólem** cuando está a ≤ 4 m (el lenguaje de "brillan igual") | interactuar, aviso "tocar" (`hud.verb.tocar`, nuevo) | 3,5 s: siluetas del pasado en la sala (B.2), sin texto. Se puede repetir | la primera vez que se ve |

**Por qué los ecos piden la sala limpia:** el planeta solo recuerda cuando está sano. Purificar devuelve color,
movimiento y **memoria**: une A y B, y es la misma idea que los recuerdos del gólem.

**Reglas comunes:** sin flechas, sin marca en el mapa, sin texto de ayuda (sin pistas, como Hollow Knight). Ninguno da
poder, llave de paso, vida ni ámbar. Ninguno se pierde al morir. Están siempre en suelo libre, a ≥ 3 m de peligros, y
no en el camino de un enemigo; las celdas de B.3 se comprueban con el lint de salas (`tools/design/check_rooms.sh`) y
se mueven a la casilla libre más cercana si fallan.

### B.2 Cómo es un eco

- **Siluetas:** los modelos de siempre (el gólem para los gigantes de piedra; `Friend` con perfiles para los humanos;
  `Friend` a escala 0,6 para un niño) con un material plano ámbar (`f5b45c`) **tramado al 50 %** (damero de píxeles:
  pixel art, sin transparencia suave), sin contorno, núcleos encendidos. Quietos, en pose, como las viñetas: solo
  respiran y laten.
- **Tiempo:** entrada 0,3 s (la trama pasa de vacía a 50 %), 2,6 s quietas (respiración, núcleos, motas), salida 0,6 s
  deshaciéndose en motas de la luz del planeta que suben. Durante el eco la sala baja un 20 % de saturación.
- **Sonido:** `eco_glyph` (nuevo, sintetizado): un acorde suave con el motivo del prólogo, 3,5 s.
- **El mundo no se para:** el gólem se puede mover; alejarse no corta el eco.
- **Datos:** `Assets/Nucleo/Data/rastros.json` (nuevo): por rastro, `id`, `zone`, `room`, `kind` (`object` /
  `inscription` / `echo`), `key` (objetos: `RASTRO_<X>`), claves de texto, y en los ecos la lista de actores
  (`model`: `golem` | `human` | `child`; `pose`; `dx` en metros desde la piedra; `facing`). La celda de cada rastro va
  en los datos de sala (lista nueva `rastros` en `salas_<zona>.py`, como `pickups`). Poses: se reutilizan las que ya
  existen (`Rest()`, sentado, sentado-alerta, agachado, de pie, mano abierta, señalar); las nuevas van marcadas
  "nueva" en B.3.

### B.3 Los 18 rastros, por zona

Celdas en el formato de los datos de sala (x, fila; fila 0 arriba; la fila es la casilla de aire donde se apoya).

| # | Zona | Sala | Celda | Clase | Qué es / qué se ve | Texto (es) | Qué cuenta | Pide |
|---|---|---|---|---|---|---|---|---|
| 1 | Grieta | **G13** Hueco del descanso | x 7, fila 8 (entre la bajada y el descanso) | E | **Un niño** acurrucado contra la pared de la gruta, con un farol apagado al lado y una tira turquesa al cuello. **Una mano enorme de piedra** entra desde la derecha (`dx` +2,5, solo el brazo del gólem: pose nueva "mano tendida") y deja en el suelo, junto al niño, una piedra que brilla | — | el gólem conoció al amigo de niño, aquí abajo; la primera piedra que brilla se la dio el gólem a él (lo contrario de la celda) | sala limpia (G13 no tiene corrupción: desde la primera visita). Es el primer eco del juego, en una sala segura |
| 2 | Grieta | **G1** Entrada bloqueada, el escondite del techo | x 47, fila 6 (a la izquierda de la brújula, x 49; G1 se ensanchó 14 m en campamento-grande) | E | **Tres exploradores** con faroles alrededor del gólem acurrucado (`Rest()`), el núcleo casi apagado. El más joven, con la bufanda turquesa, de rodillas, con la mano en la piedra del gólem | — | "Aquí te encontré": el hallazgo de la intro, visto desde el sitio | `CARGA` (el escondite está tras raíces profundas) |
| 3 | Bosque | **B12** Puerta antigua, sala del mural | x 14, fila 31 (al pie del mural) | I | Losa bajo el mural de los gigantes que bajan | **"Bajamos todos juntos. Abajo late lo que nos hizo."** | los gigantes vienen del núcleo y vivían junto a él | `LEER` para leer |
| 4 | Bosque | **B13** Refugio del tronco | x 9, fila 9 (a la derecha del descanso) | O | Un muñeco de madera tallado a cuchillo con forma de gigante, con una piedra que brilla incrustada en el pecho | **"Un gigantito de madera con una piedra en el pecho."** | un niño tuvo al gigante por amigo y lo talló; se dejó el muñeco donde dormían (lo cierra el recuerdo 2, en B8) | — |
| 5 | Lagos | **L3** Lago turquesa | x 66, fila 19 (orilla derecha) | I | Losa en la orilla, medio cubierta de juncos | **"Bebe del manantial. Es el núcleo que sube a verte."** | el agua de los Lagos es la luz del núcleo subiendo | `LEER` |
| 6 | Lagos | **L10** Cueva de ecos | x 19, fila 7 (la repisa de cristal) | E | **Dos gigantes** sentados en la orilla: uno tallando glifos en una losa (pose nueva "tallar"), el otro mirándolo; sus núcleos laten a la vez | — | ellos escribieron los glifos que el amigo copia; eran amigos, como los dos de ahora | sala limpia (y llegar: `LEER` + `AGUA` + `SETAS`) |
| 7 | Aguas muertas | **M1** Charca negra | x 25, fila 5 (sobre el islote) | E | **El agua sube negra desde abajo**: un gigante hundido hasta el pecho, otro de rodillas en la orilla tirando de su brazo | — | la corrupción empezó por el agua; los gigantes se ayudaban | sala limpia |
| 8 | Aguas muertas | **M6** Lago muerto | x 20, en el fondo del agua (se lee buceando) | I | Losa sumergida | **"Aquí el agua se volvió negra. Primero el agua."** | el orden en que llegó la corrupción; prepara al Ahogado | `LEER`, `AGUA` |
| 9 | Hornos | **F5** Moldes de los gólems | x 6, fila 35 (junto a la entrada) | I | Losa a la entrada, frente a los moldes | **"Del fuego del núcleo, la piedra. De la piedra, nosotros."** | qué es el gigante (lo que la sala ya promete en su nota) | `LEER` |
| 10 | Hornos | **F3** Fragua | x 22, fila 23 (sobre el primer yunque) | E | **El Capataz** (silueta del modelo del jefe, sin corrupción) inclinado sobre un gigante recién hecho, tendido en el yunque, **poniéndole en el pecho una piedra que brilla** | — | así se enciende un gigante; mismo gesto que el muñeco (#4) y que el eco del niño (#1) | sala limpia |
| 11 | Sima | **S1** Boca de la sima | x 11, fila 11 (repisa de arriba) | O | Una cuerda raída atada a una estaca con amuletos del pueblo (las piedras pálidas de la barrera de P3) | **"Cuerda del pueblo, raída, atada a una estaca con amuletos."** | el pueblo bajaba gente por aquí con cuerdas (C.3: a los niños, a por piedras) **(canon nuevo)** | — |
| 12 | Sima | **S2** Raíces colgantes | x 9, fila 5 (el rellano bajo la boca) | O | Un farol de explorador aplastado, con el sello del laboratorio (el turquesa de `lab.lab_glass` en el cristal roto) | **"Un farol aplastado, con la marca del laboratorio."** | la primera expedición llegó hasta aquí | — |
| 13 | Cornisa | **K3** Cornisa alta | x 160, sobre el suelo de la cornisa, enganchada en un árbol doblado del borde | O | Una cometa de tela vino y ocre (los colores del pueblo, nada violeta) que se mece al viento | **"Una cometa del pueblo, enganchada al borde. Aún tiene color."** | el pueblo está arriba, cerca; la vida normal que el miedo no borró | — |
| 14 | Cornisa | **K2** Ermita del ascensor | x 22, fila 13 (entre el descanso y la puerta derecha) | E | **Dos centinelas** de guardia en la ventana que da al Pozo: uno de pie; el otro sentado contra la pared, **con el núcleo apagándose** durante el eco | — | los suyos se apagaron así, de guardia, por estar cerca del núcleo cuando enfermó (pilar 4) | sala limpia |
| 15 | Ruinas | **R2** Calle mayor | x 84, fila 12 (pasada la bajada al templo) | E | La calle viva: **un gigante con un gólem pequeño sentado en el hombro** (los del taller, R8), otro que lo saluda con la mano abierta | — | la ciudad cuando vivía; el hombro es el sitio del amigo en el prólogo | sala limpia |
| 16 | Ruinas | **R4** Templo | x 32, fila 27 (entre las lianas y las raíces profundas) | I | Losa en la nave | **"Lo que el núcleo hace, al núcleo vuelve."** | lo que creían los gigantes; prepara el final sin decirlo | `LEER` |
| 17 | Pozo | **H1** Brocal | x 25, fila 13 | E | **Dos gigantes** en el brocal: uno de espaldas, entrando en el pozo (hacia abajo); el otro de cara, saliendo hacia arriba con una piedra que brilla en la mano, y **mirando atrás** | — | ya hubo antes un gigante que bajó y otro que subió **(canon nuevo: pregunta 2)** | sala limpia |
| 18 | Núcleo | **N1** Antecámara | x 30, fila 17 (a la derecha del descanso) | I | Losa al pie del último descanso | **"Uno bajó, y el núcleo volvió a latir."** | el sacrificio ya se hizo una vez **(canon nuevo: pregunta 2)**; la elección de N3 sigue abierta | `LEER` |

**Reparto:** 4 objetos (los cuatro de los aldeanos, todos en zonas a las que llegaron: Sima, Bosque, Cornisa), 6
inscripciones (el pueblo de piedra), 8 ecos. Por zona: Grieta 2, Bosque 2, Lagos 2, Aguas 2, Hornos 2, Sima 2, Cornisa
2, Ruinas 2, Pozo 1, Núcleo 1.

**Lo que cuentan juntos (para quien lo escriba o lo pinte, nunca en pantalla):**

- **El pueblo de arriba:** tiene miedo a la grieta (estacas con amuletos), la estudia (el farol del laboratorio, la
  expedición del eco #2) y **bajaba a gente con cuerdas** (#11, y la frase del amigo en C.3). La vida normal sigue (la
  cometa).
- **El amigo de niño (insinuado, no contado):** #1 un niño solo en la gruta y una mano de piedra que le da una piedra
  que brilla → `MEMORIA_2` dormido sobre el brazo del gólem (B8) → #4 el muñeco del gigante que talló, perdido en el
  refugio → su frase al verlo ("Lo perdí aquí abajo, de pequeño") → #11 la cuerda y su frase. Nadie dice por qué
  estaba abajo. El prólogo sigue sin contarlo; quien junta las piezas entiende "su pueblo le hizo daño".
- **El pueblo de piedra:** nacen del núcleo (#3, #9, #10), viven junto a su agua (#5, #6), la corrupción llega por el
  agua (#7, #8), se apagan de guardia (#14), la ciudad estaba viva (#15), creen que lo que el núcleo hace vuelve a él
  (#16), y una vez uno bajó y el núcleo volvió a latir (#17, #18).
- **Ecos del prólogo y del final, a propósito:** la piedra que brilla dada por una mano (#1, #4, #10 ↔ viñetas 4–5 del
  prólogo y la petición 1); el hombro (#15 ↔ "al hombro" del borde); uno que baja y otro que vuelve (#17 ↔ finales A y
  B).

### B.4 Completado

**Los 18 rastros cuentan para el porcentaje** (decidido por recomendación): son exploración pura, que es lo que el %
premia, y empujan a volver con `LEER`, `AGUA` y `CARGA` y a purificar salas que el camino no pide. Categoría nueva
"Rastros" en `Completion`, mismo peso que lo demás: **130 → 148 cosas** (cada una ~0,68 %). Cuentan al recoger (O), al
leer con `LEER` (I) y al ver el eco la primera vez (E). Bandera por rastro: `rastro:<n>`. En la página de progreso del
mapa: una fila de tres iconos (objeto, losa, eco) con su cuenta, sin texto salvo el seleccionado (UI con iconos). Los
tests que cuentan el total (`production/qa/revision.md`, logros) se actualizan con los totales de los datos, no a mano.

### B.5 Qué comenta el amigo

- **Los 4 objetos, sí** (C.3): son de su pueblo y el gólem se los sube. Es lo único que el amigo puede saber.
- **Inscripciones y ecos, no:** el amigo no los ve (no sale de G1) y el gólem no habla. Son la historia **del gólem y
  del jugador**. Así se reparten las dos voces: el pueblo de arriba lo cuenta el amigo; el pueblo de piedra, el mundo.

---

## C. El campamento evoluciona

### C.1 Etapas por porcentaje

El porcentaje es el de `Completion` (con los rastros). Al cruzarse cada umbral se pone una bandera (`campamento:etapa:N`,
nunca se quita) y lo nuevo **aparece al terminar la conversación** que lo comenta (la regla de siempre: el amigo lo pone
delante del gólem, 0,3 s y un sonido pequeño). Posiciones en metros locales al amigo, como en
`campamento-y-peticiones.md` § 2 (x de sala = 6 + x local; todo detrás del carril, z ≥ 0,7).

| Etapa | Umbral | Bandera / entrada | Qué aparece | Dónde (local) | Con qué |
|---|---|---|---|---|---|
| C1 · Mesa | 25 % | `campamento:etapa:1` / `etapa-mesa` | una **mesa de tablas** sobre dos piedras con herramientas pequeñas (un cuchillo, un carboncillo, una lupa). Es el sitio físico del taller (el menú no cambia) | x 1,6 a 2,6, z 1,8 | tablones y `ProcMesh.Rock`, como la repisa |
| C2 · Casa | 50 % | `campamento:etapa:2` / `etapa-casa` | una **segunda lona** que cierra el toldo por detrás y una **estera** trenzada delante del cajón; dos flores ámbar más nacen junto a la mata (si la mata existe) | lona: entre los palos, z 2,3; estera: x −0,8 a 0,4, z 0,8 | la lona del toldo; estera: caja plana con material de tela vino/ocre |
| C3 · Hogar | 75 % | `campamento:etapa:3` / `etapa-hogar` | un **carrillón de piedras que brillan** (5 piedras pequeñas colgadas de un palo) que suena muy bajo cuando el gólem pasa cerca | colgado del palo derecho, x −1,3, y 1,4, z 1,0 | la piedra que brilla (`PIEDRA_LUZ`) a escala 0,5; sonido nuevo `chime_stones` |
| C4 · Tu sitio | 100 % | `campamento:etapa:4` / `etapa-sitio` | **una piedra grande y plana con un hueco tallado a la medida del gólem**, junto al cajón del amigo: su sitio para sentarse al lado | x 1,8, z 0,75 (delante de la mesa) | `ProcMesh.Rock` grande aplanada con un hueco; luz del campamento |

### C.2 Etapas por hitos

| Hito | Disparador | Qué aparece | Dónde (local) |
|---|---|---|---|
| **Mapa de tiza** | al decir `tras-guardian` (G11 vencido) | en la pared de roca detrás del toldo, el amigo empieza un **mapa de tiza del descenso**: una línea vertical con la boca de la grieta arriba | x −1,0 a −0,1, y 0,6 a 3,0, z 2,6 (≈ 22 × 58 px) |
| Una banda por zona curada | cada cura de zona (A.3) | una banda nueva en el mapa de tiza con el glifo de la zona en su color de tiza (Grieta verde, Bosque ámbar, Lagos turquesa, Aguas azul pálido, Hornos naranja, Sima verde claro, Cornisa blanco, Ruinas hueso). Huecos fijos de arriba abajo en ese orden; el Pozo no tiene banda | 8 huecos de 6 px de alto |
| El núcleo | `N2:boss` (con `fin_cerca`) | un círculo de tiza ámbar al pie del mapa | al pie de la línea |
| **Objeto de zona** (zonas sin tarro) | la entrada `brizna-<zona>` (C.3) | Aguas: **cuenco de piedra con agua y un alga que brilla** azul pálido · Hornos: **la hoguera arde con una brasa de la forja** (llama ámbar más alta y chispas; el charco de luz del campamento gana 5 % de tinte cálido) · Sima: **una seta que brilla en una maceta** · Cornisa: **una pluma grande** clavada en la lona | cuenco: x −2,9, z 1,3 (delante de la repisa) · hoguera: la suya · maceta: x 2,2, z 0,9 · pluma: x −3,9, y 2,0, z 1,0 |
| **Rastros del pueblo** | las entradas `rastro-*` (C.3) | farol aplastado en el suelo junto al farol del amigo · muñeco sentado en el cajón, al lado del amigo · cuerda enrollada con su estaca, apoyada en el palo izquierdo · cometa atada al caballete del toldo, meciéndose | farol: x 1,2, z 0,9 · muñeco: junto al amigo en el cajón (sin taparlo) · cuerda: x −4,6, z 1,1 · cometa: x −2,9, y 2,4, z 2,0 |
| **Peticiones cumplidas** | las cuatro `dlg:trae-*` | nada nuevo que construir (las cuatro ya cambian el campamento); solo la línea `peticiones-todas` | — |

Los tarros (Grieta, Bosque, Lagos, Ruinas), los dibujos y las peticiones siguen como en `campamento-y-peticiones.md`.
Con todo, el campamento tiene: toldo con lona trasera, 4 tarros, 4 dibujos, 3 luces de peticiones, mesa, estera,
carrillón, el sitio del gólem, mapa de tiza con 8 bandas y el núcleo, 4 objetos de zona y 4 rastros.

**No he podido comprobar** que todo esto se lea a 24 px/m ni que quepa sin taparse: es diseño, sin captura. Arte decide
colores y ajusta posiciones con capturas a zoom real (el mapa de tiza es lo más dudoso por tamaño).

### C.3 Líneas nuevas del amigo

Voz: la de `amigo.json` (tuteo, frases llanas, alguna pregunta sin respuesta), una línea por entrada, ≤ 10 palabras.
Todas `once`. Describen lo que él ve en G1 o lo que el gólem le pone delante: nunca adivina lo de abajo.

| Clave | Condición (`needKeys` / `lackKeys`) | `paced` | Texto (es) | Palabras | English (para `en.json`) |
|---|---|---|---|---|---|
| `rastro-farol` | `RASTRO_FAROL` | no | Es de la primera bajada. Yo llevaba uno igual. | 9 | It's from the first descent. I carried one just like it. |
| `rastro-muneco` | `RASTRO_MUNECO` | no | Esto lo tallé yo. Lo perdí aquí abajo, de pequeño. | 10 | I carved this. I lost it down here, when I was small. |
| `rastro-cuerda` | `RASTRO_CUERDA` | no | Con cuerdas así bajaban a los niños. A por piedras. | 10 | They lowered children on ropes like this. For stones. |
| `rastro-cometa` | `RASTRO_COMETA` | no | Las veíamos caer al vacío. Nunca volvía ninguna. | 8 | We watched them fall into the void. None ever came back. |
| `brizna-aguas` | `flag:M3:boss` | sí | Hueles a agua quieta. Pero hay algo que brilla. | 9 | You smell of still water. But something's glowing. |
| `brizna-hornos` | `flag:F6:boss` | sí | Traes brasas encima. Mi fuego ya no se apaga. | 9 | You're carrying embers. My fire won't go out now. |
| `brizna-sima` | `flag:zona:S:curada` | sí | Tienes esporas en los hombros. Brillan como setas. | 8 | There are spores on your shoulders. They glow like mushrooms. |
| `brizna-cornisa` | `flag:zona:K:curada` | sí | ¿Has visto el cielo? Traes una pluma. | 7 | Have you seen the sky? You've brought a feather. |
| `tras-guardiana` | `flag:B10:boss` | sí | Caen hojas doradas por la grieta. Del bosque, ¿no? | 9 | Golden leaves are falling through the crack. From the forest? |
| `etapa-mesa` | `flag:campamento:etapa:1` | sí | He montado una mesa. Por si traes más cosas. | 9 | I've built a table. In case you bring more things. |
| `etapa-casa` | `flag:campamento:etapa:2` | sí | Esto ya parece una casa. ¿A que sí? | 8 | This looks like a home now. Doesn't it? |
| `etapa-hogar` | `flag:campamento:etapa:3` | sí | Ya casi no me acuerdo de arriba. | 7 | I barely remember up there anymore. |
| `etapa-sitio` | `flag:campamento:etapa:4` | sí | Te he hecho sitio. Por si algún día te quedas. | 10 | I've made you a place. In case you ever stay. |
| `peticiones-todas` | `flag:dlg:trae-piedra`, `flag:dlg:trae-semilla`, `flag:dlg:trae-agua`, `flag:dlg:trae-brujula` | sí | Ya no me falta nada. Solo que vuelvas. | 8 | I have everything now. Just come back. |

**Cambio de texto propuesto en una entrada que ya existe:** `tras-bosque` (pide `FUERZA`, que hoy da la Serpiente en
L8) dice "Has vuelto más fuerte. ¿Te acuerdas de esas paredes con vetas ámbar de la grieta?…", de un orden de poderes
viejo (ya lo señaló `campamento-y-peticiones.md` § 8). Propuesta: **mismo id y condición, una sola línea**: "Gotea
agua clara del techo. Antes goteaba negra." (8) / "Clear water drips from the roof. It used to drip black." Es el eco
en G1 de los Lagos (A.5). No se añade una entrada aparte para L8.

**Lo que no lleva línea nueva:** Grieta (`tras-guardian` ya existe y estrena el mapa de tiza), Bosque con `CORAZON` y
Lagos con `AGUA` (ya tienen `brizna-*`), Ruinas (`brizna-ruinas` y `recuerdo-4`), Núcleo (`fin_cerca`). Las
inscripciones y los ecos, a propósito (B.5).

**Tono, comprobado contra los finales:** nada aquí reprocha al gólem ni pide que se quede de verdad. "Te he hecho
sitio. Por si algún día te quedas." y "Solo que vuelvas" preparan las dos frases de los finales ("Aquí tienes sitio.
Siempre lo tuviste."; "Hagas lo que hagas abajo, aquí tienes sitio.") sin decidir por el jugador. "Ya casi no me
acuerdo de arriba" es el fugitivo del prólogo, contento abajo.

**Presupuesto:** 14 líneas nuevas, 121 palabras, + 1 texto cambiado. Las 4 de rastros, como las entregas `trae-*`, no
cuentan para el límite de dos por visita.

### C.4 Dónde van en `amigo.json` (sin editarlo)

El orden del archivo es la prioridad. Formato de hoy, sin campos nuevos:

1. **`rastro-farol`, `rastro-muneco`, `rastro-cuerda`, `rastro-cometa`:** justo después de `trae-brujula` (lo que trae
   en la mano va primero, como las entregas).
2. **`brizna-aguas`, `brizna-hornos`, `brizna-sima`, `brizna-cornisa`:** justo después de `brizna-ruinas`.
3. **`tras-guardiana`, `etapa-mesa`, `etapa-casa`, `etapa-hogar`, `etapa-sitio`, `peticiones-todas`:** a continuación
   de las `brizna-*` nuevas y **antes de `pide-piedra`** (lo que ha pasado antes que lo que pide).
4. **`tras-bosque`:** en su sitio; solo cambia `lines`.

```json
    {
      "id": "rastro-muneco",
      "once": true,
      "needKeys": ["RASTRO_MUNECO"],
      "lines": ["Esto lo tallé yo. Lo perdí aquí abajo, de pequeño."]
    },
```

(Las demás, igual: `rastro-*` sin `paced`; `brizna-*`, `tras-guardiana`, `etapa-*` y `peticiones-todas` con
`"paced": true`.)

### C.5 Para programación (resumen)

1. **Recogible de rastro:** el `PickupEntity` de las peticiones con otro aspecto (destello ámbar cada 3,5 s en vez de
   corro de luciérnagas) y sin llevarlo al hombro: va directo al inventario. Llaves `RASTRO_FAROL`, `RASTRO_MUNECO`,
   `RASTRO_CUERDA`, `RASTRO_COMETA`; textos `inv.item.RASTRO_*` y `say.key.RASTRO_*`.
2. **Losa y piedra-glifo:** entidades nuevas (interactuar, verbos `leer` y `tocar`); el eco reutiliza el montaje de
   actores de las viñetas (`PrologueStory`: modelo, pose, posición) sin franjas ni cámara guiada.
3. **Etapas del campamento:** `Camp` pone `campamento:etapa:N` al cruzar 25/50/75/100 % (comprobado al entrar en G1 y
   al cargar); `CampSet` lee las nuevas `dlg:*` igual que las de hoy. Datos en `campamento.json`.
4. **Mundo vivo:** estados por sala calculados con `MapRooms`; `mundo-vivo.json`, `cured` en `luz-zonas.json`,
   `zoneMusicCured`, huecos `air.fauna` y `play.sprouts`, contador de descansos, eco en G1 por zona curada.
5. **Pruebas EditMode:** etapas de sala por descansos; viva = limpia + zona curada; lo pendiente manda; N3 nunca viva;
   el Pozo nunca curado; ecos dormidos en sala corrupta; inscripción sin `LEER` no cuenta; total del % = 148; ninguna
   línea nueva pasa de 10 palabras; las partidas viejas cargan crecidas y sin transición.
6. **Evidencia:** capturas a zoom real en `production/qa/evidence/mundo-vivo/` de una sala corrupta / limpia etapa 0 /
   etapa 2 / viva por zona, de cada eco a mitad, y del campamento en C1–C4. Lo que se mueve (olas, fauna, ecos,
   carrillón) no se ve en una captura: decirlo al entregar.

**Alcance que añade** (para producción): 2 entidades (losa, piedra-glifo) y una variante del recogible; 8 ecos (2 poses
nuevas: "mano tendida", "tallar"); 9 variantes de tema (síntesis) y 4 sonidos (`room_bloom`, `zone_heal`, `eco_glyph`,
`chime_stones`); 8 tipos de fauna por código; 4 props de rastro, 4 objetos de zona, 4 piezas de etapa y el mapa de
tiza en el campamento. Se puede construir por zonas: primero Grieta y Bosque (A completo en las dos, rastros 1–4, C1,
mapa de tiza), luego el resto.

---

## Preguntas abiertas para el desarrollador

1. **Por qué estaba el amigo de niño en la grieta (canon nuevo).** Los rastros lo insinúan con la cuerda del pueblo y
   su frase "Con cuerdas así bajaban a los niños. A por piedras.": el pueblo bajaba niños con cuerdas a recoger las
   piedras que brillan (que son de La Grieta, canon), y a él lo dejaron abajo. ¿Lo aceptas? Si prefieres no dar
   ninguna razón, la alternativa es "Cuerda del pueblo. Conozco este nudo." (6), que solo dice que la conoce.
2. **El precedente del final y cómo llegó el gólem arriba (canon nuevo).** La losa de N1 ("Uno bajó, y el núcleo
   volvió a latir.") dice que el sacrificio ya se hizo una vez; el eco de H1 (uno baja, el otro sube con una piedra que
   brilla y mira atrás) deja pensar que **el gólem fue el que subió**, lo que respondería a la pregunta abierta de
   `concepto.md` ("¿Cómo llegó el gigante a la superficie?"). No lo afirma nada en pantalla. ¿Lo dejamos así, o
   prefieres que H1 y N1 no toquen esa pregunta? (Alternativa neutra para N1: "El núcleo nos hizo. Lo cuidamos." (6); y
   en H1, un solo gigante mirando al pozo.)
3. **Enemigos en una zona curada.** Hoy los enemigos reaparecen al volver a la sala. Con la zona viva (flores, fauna,
   música nueva) siguen saliendo seres corrompidos, lo que resta a "el mundo se vuelve bonito por donde pasas". No lo
   he tocado porque es de combate y ritmo, no de narrativa. Opciones: (a) dejarlo como está; (b) en salas vivas
   reaparece la mitad; (c) en salas vivas no reaparecen, salvo los propios de la zona que no son "corrompidos". Mi
   recomendación es la (b), pero lo decide diseño de juego contigo.

## Decisiones del desarrollador (2026-12-05)

1. **No se da razón de por qué el amigo estuvo de niño en la grieta.** Se usa la alternativa: «Cuerda del pueblo. Conozco este nudo.». La línea de las cuerdas y los niños se descarta.
2. **H1 y N1 no tocan el precedente del sacrificio ni cómo llegó el gólem arriba.** N1 usa la alternativa neutra «El núcleo nos hizo. Lo cuidamos.». H1 muestra un solo gigante mirando al pozo.
3. **Enemigos en salas vivas: reaparece la mitad** (opción b).

## Hecho: rastros de historia (parte B), 2026-12-05

Rama `rastros-historia`. La parte B construida con las decisiones del desarrollador de arriba, que mandan sobre B.3 y C.3.

- **Datos.** `Assets/Nucleo/Data/Resources/rastros.json` (en `Resources`, como `mundo-vivo.json`, en vez de `Data/`): los
  18 rastros (objetos con su llave `RASTRO_*`, losas con sus glifos y la clave de su frase `rastro.<id>`, ecos con sus
  figuras), las poses del gólem para los ecos, los cuerpos humanos (formato de aldeano) y los tiempos del eco. La celda
  de cada rastro va en los datos de sala: `save(rastros=[dict(id=..., x=..., row=...)])` en
  `tools/design/salas_<zona>.py`; `save()` comprueba aire (o agua quieta: la losa del fondo de M6) sobre roca, y el lint
  añade `rastro-cerca-de-peligro` (nada a menos de 3 m de un enemigo, espinas o jefe). Ninguna rejilla, puerta ni
  progresión ha cambiado (comprobado sala a sala contra `main`); `grafo.py` sin trampas; `check_rooms.sh` en verde.
- **Celdas movidas respecto a B.3** (la tabla era de antes de las tandas de salas): G1 x 53 fila 6 (x 47 es la `D` del
  escondite; queda a la derecha del altar), L3 x 61 fila 14 (x 66 fila 19 es roca: va en la orilla alta derecha), M6
  x 20 fila 9 (el fondo del lago), K3 x 160 fila 8 (sobre el suelo de la cornisa; sin árbol doblado), R4 x 29 (lejos del
  centinela de x 36).
- **Dónde está cada uno:** 1 eco G13 · 2 eco G1 (escondite, tras `CARGA`) · 3 losa B12 · 4 muñeco B13 · 5 losa L3 ·
  6 eco L10 · 7 eco M1 · 8 losa M6 (bajo el agua) · 9 losa F5 · 10 eco F3 · 11 cuerda S1 · 12 farol S2 · 13 cometa K3 ·
  14 eco K2 · 15 eco R2 · 16 losa R4 · 17 eco H1 (un solo gigante mirando al pozo) · 18 losa N1 («El núcleo nos hizo.
  Lo cuidamos.»).
- **Reglas** (`Assets/Nucleo/Scripts/Gameplay/Trails.cs`, puras): el objeto da su llave y cuenta al cogerlo; la losa
  enseña los glifos siempre y la frase solo con `LEER`, y solo entonces cuenta; el eco solo se toca con la sala limpia
  (la regla del mapa: sin corrupción pendiente) y cuenta la primera vez. Bandera `rastro:<id>`; nada se pierde al morir.
- **Completado (B.4):** `Completion.Percent` suma los rastros de los datos de sala (el total sale de las salas, no a
  mano): 130 → 148 cosas. Una partida guardada antes no tiene ninguna bandera `rastro:`: carga con 0 encontrados.
- **En el mundo** (`TrailEntity`): objeto = su aspecto del campamento a escala 1,9, delante del plano de juego, con un destello ámbar de 2 fotogramas
  cada 3,5 s, aviso «coger» y su frase en el aviso pequeño; losa = piedra con 4–6 glifos turquesa, aviso «leer», caja
  del kit arriba con la fila de glifos (y la frase con `LEER`); piedra-glifo = piedra con el signo del núcleo, gris
  mientras la sala está corrupta, ámbar y latiendo con el núcleo del gólem a ≤ 4 m cuando está limpia, aviso «tocar».
- **Ecos** (`TrailEcho`): el modelo del gólem (gigantes) y el cuerpo de aldeano (humanos, niño) en un ámbar plano con
  luz propia (no lo tiñe la luz de la zona), sin contorno, núcleos encendidos, dibujados como damero de píxeles: el
  shader toon tiene ahora `_Coverage` (tramado ordenado 4x4 sobre los píxeles del render; 1 = todo, por defecto, así
  que nada más cambia). 0,3 s de entrada, 2,6 s quietos respirando, 0,6 s de salida en motas. Sonido `glyph_wake` (el
  despertar de glifos de siempre).
- **Campamento:** los cuatro objetos están en `campamento.json` (`item:RASTRO_*` para la sala y para el campamento) y
  salen como `extras` cuando el amigo ha dicho su `rastro-*`: farol junto a su farol, muñeco a su lado, cuerda en el
  palo izquierdo, cometa en el caballete del toldo. `rastro-cuerda` dice ya «Cuerda del pueblo. Conozco este nudo.»
  (`amigo.json` y `en.json`).
- **Inventario:** fila nueva bajo los guardianes: los cuatro objetos (icono propio; elegido, su nombre y su frase) y dos
  contadores con icono, losas leídas y ecos vistos (n/total). Iconos en `ui-sprites.txt` (dos colores nuevos de paleta:
  vino `y`/`Y` para la cometa).
- **QA:** `-nucleoRastro <id>@<s>` toca el rastro `<id>` de la sala a los `s` segundos (coge, lee, o reproduce el eco
  aunque la piedra duerma); `-nucleoRastros all|<ids>` los da por encontrados al empezar. Galería:
  `tools/qa/galeria-rastros.txt`; capturas en `production/qa/evidence/rastros/`.
- **Pruebas EditMode:** `Assets/Tests/EditMode/TrailsTests.cs` (registro, losa sin `LEER`, eco repetido, eco dormido en
  sala corrupta, % con el mismo peso, partida vieja sin rastros y vuelta por el guardado, 18 rastros 4/6/8 y su sala,
  textos en los dos idiomas, decisiones del 2026-12-05 en los datos).

**Desviaciones y pendiente.** B.4 pedía una fila de tres iconos; son seis (los cuatro objetos llevan su frase como
descripción, que pedía B.1). En G13 es el gigante entero arrodillado tendiendo la mano desde la derecha, no solo el
brazo (el brazo suelto no se leía a este zoom); el hueco es pequeño y el eco se lee justo. En F3 el
Capataz es el gólem a escala 1,25, no el modelo del jefe. Sin hacer: el sonido nuevo `eco_glyph` (se usa
`glyph_wake`), bajar un 20 % la saturación de la sala durante el eco (el dato está en `rastros.json`, el código no), las
poses nuevas «mano tendida» y «tallar» como animación (son poses quietas del gólem en datos), el agua negra de M1 y el
farol apagado junto al niño como objeto aparte. Lo que se mueve (destello, latido, motas, respiración) no se ve en una
captura; el audio no se ha escuchado.

## Hecho: parte A completada (mundo-vivo-2), 2026-12-05

Rama `mundo-vivo-2`. Capturas en `production/qa/evidence/mundo-vivo-2/` (manifiesto `tools/qa/galeria-mundo-vivo-2.txt`).

- **Enemigos en salas vivas (decisión 3):** `aliveRespawn: "half"` en `mundo-vivo.json`: vuelven los de índice par en
  el orden de construcción de la sala (la mitad, redondeando hacia arriba; siempre los mismos). `aliveRespawnKeep: "d"`:
  los centinelas (puertas del pueblo R1/R6) vuelven siempre. Los jefes siguen con sus banderas. Corruptas y limpias, todos.
- **Que se note más:** flores que se quedan en las salas limpias y crecen con la etapa (`flowers`: 0 / 1,2 / 2 / 3 / 4,2
  por 10 m; tarjetas de flor con rampa por zona y brillo, delante del plano de juego: detrás, la paleta las volvía
  verde azulado); luciérnagas x1,4 crecida y x1,6 viva; brotes 4 a x1,7; haces y borde por estado de sala
  (`stateLight`, limpia x1,2 / viva x1,45; la exposición no se toca). Subir `colorK` grisaba las flores: descartado.
- **Agua que se aclara (A.2/A.3):** `water` en `mundo-vivo.json` (Lagos entera y R5): turbia en sala corrupta (sombra x1,8,
  tinte barro, cáusticas x0,3), clara en limpia (cáusticas x1,5); en vivo se aclara en 4 s tras la ola.
- **Ola de zona (A.2):** frente irregular que corre por el suelo desde el jefe a 12 m/s y lo pinta con los colores
  vivos de la zona (`ZoneWaveGround`; sustituye al anillo fino, auditoría fila 6); la música ya cruzaba a la viva. QA `-nucleoZoneCureAt <s>`.
- **Ecos en G1 (A.5):** `g1Echo` por zona: B hojas doradas cayendo, L gotas turquesa, M rumor de agua (bucle
  `water_flow` muy bajo), F chispas sobre la hoguera, S esporas subiendo, K los farolillos se mecen. G, R: ninguno; N: el
  mapa de tiza (C.2). **Desviación:** en la Cornisa se mecen los farolillos, no el toldo (es de tablones).
- **Ciervos del Bosque (A.3):** silueta plana de pixel art (dos fotogramas en `deer`, pastando / cabeza alta) en la banda
  Lejos de una de cada dos salas vivas del Bosque; levanta la cabeza si el gólem pasa a menos de 10 m y de vez en cuando.
  Sin colisión. Si arte prefiere un modelo CC0 animado, se cambia.
- **Arreglo:** las zonas sin jefe (`allRooms`) se curaban al empezar si no tenían corrupción (la Sima entera): ahora hace
  falta además haber estado en todas sus salas.
- Pruebas EditMode nuevas en `LivingWorldTests.cs` (mitad de enemigos, agua, flores, luz por estado, zonas sin jefe).

**Pendiente:** sonidos nuevos no hechos (el rumor usa `water_flow`); nada de esto se ha escuchado; el movimiento no se ve
en capturas; las flores de la Grieta salen claras más que cálidas (la paleta y la luz de la zona las apagan).
