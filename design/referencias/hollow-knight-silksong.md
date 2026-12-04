# Hollow Knight y Silksong: qué aprovechar sin copiar (referencia, 2026-12-02)

> Estado: **documento de referencia**, no de diseño aprobado. Nada de aquí cambia una decisión ya tomada en
> `design/concepto.md`; lo que propone va en la lista del § 3 y en las preguntas del § 4.
> Pregunta del desarrollador: "piensa en Hollow Knight y en Silksong: qué cosas tienen y qué podemos intentar
> aprovechar, sin copiarnos".
> Leído para escribirlo: `design/concepto.md`, `design/mapa/puzzle-del-mundo.md`, `design/sistemas/vetas.md`,
> `design/zonas/la-grieta.md`, `design/zonas/lagos-turquesa.md` (por secciones), `design/progresion-y-mapa.md`,
> `design/mapa/plan-v2.md`, `design/audio/mezcla.md` § Música y, del código, solo cabeceras: `World/MapScreen.cs`,
> `Movement/GiantController.cs` (vuelta a suelo seguro al caer).
> Fuentes externas al final. **Lo que no se ha podido comprobar se dice:** sobre Silksong hay sobre todo reseñas y guías
> (wikis, Game8, Nintendo Life); de Team Cherry casi no hay explicaciones de diseño publicadas. Lo que va marcado
> *(conocimiento general)* es de Hollow Knight, conocido y estable desde 2017–2018, pero no lo he vuelto a contrastar
> con una fuente en esta búsqueda.

Cómo leer las tablas: **Ellos** = qué hace cada juego y por qué funciona. **Nucleo hoy** = lo que ya tenemos.
**Adaptación** = la versión que encaja con nuestra identidad: un gólem que *parece* pesado y *responde* al instante,
purificar como corazón del juego (las raíces se contraen), el amigo que vive en G1, a la entrada de la cueva, el mundo que recupera el color.
**No tomar / sería copia** = lo que hay que dejar y por qué.

---

## 1. Qué hace que funcionen, por áreas

### 1.1 Movimiento y sensación

**Hollow Knight.** Control inmediato y preciso: el salto se corta al soltar, giro instantáneo, el golpe no frena el
movimiento, y el golpe hacia abajo (rebotar sobre enemigos y pinchos, el "pogo") convierte el combate en movimiento
*(conocimiento general)*. El kit inicial es muy corto (saltar, golpear, curarse) y se critica que los primeros 1–2 h
son lentos; hay quien defiende que esa lentitud es parte del encanto ([GamesRadar, Kotaku vía búsqueda];
[análisis de Joseph Anderson resumido en sports.ru](https://cyber.sports.ru/games/blogs/3346874.html)).

**Silksong.** Hornet es más rápida y más alta de salto que el Caballero; esprinta, hace volteretas y su golpe hacia
abajo es **en diagonal**, cosa que las reseñas señalan como lo que más cambia la sensación
([GamesRadar](https://www.gamesradar.com/games/action/hollow-knight-silksong-review),
[PC Gamer](https://www.pcgamer.com/games/action/i-spent-all-weekend-playing-hollow-knight-silksong-and-im-totally-enthralled-but-nothing-could-completely-live-up-to-the-hype-after-so-many-years)).
Cada herramienta de movimiento nueva hace el juego "más suave" ([TechRadar](https://www.techradar.com/gaming/hollow-knight-silksong-review)).
Arranca también lento, según Game Informer.

| | |
|---|---|
| **Nucleo hoy** | Ya tomamos la lección principal (decisión de combate del 2026-12-02): salto en el mismo fotograma, aceleración a tope en ~0,14 s, aterrizaje pesado solo visual y cancelable, golpe de 0,05 s de preparación. Vuelta a suelo seguro al caer al vacío (`GiantController`). **No hay golpe hacia abajo.** |
| **Adaptación** | **Pisotón** (golpe hacia abajo en el aire). Encaja con el gólem mejor que un tajo: cae de pie, a plomo, y si pisa un enemigo o una raíz de costra **rebota** (la raíz se encoge bajo el pie y lo devuelve). Es la versión "piedra" del pogo: vertical, no diagonal, con un aplastamiento visual al tocar. Da movimiento vertical en combate, que hoy falta (solo se esquiva por arriba saltando), y abre puzzles de rebote encadenado sobre raíces sin necesitar las Setas. Se apoya en *Peso de piedra* (onda al caer) sin duplicarla. |
| **No tomar** | El **tajo diagonal** de Hornet: es su firma y en un gólem de 2,4 m se ve raro. El **esprint** y las volteretas: el gólem rápido ya se ha conseguido sin quitarle peso; más velocidad base rompe "parece pesado". |

### 1.2 Combate

**Avisos (telegraphs).** En los dos juegos cada ataque enemigo tiene una pose de preparación legible y un sonido; los
jefes tienen pocos ataques bien distintos y cambian de fase acelerándolos *(conocimiento general)*. Silksong es más
agresivo: más enemigos que encadenan y muchos que quitan **dos máscaras por golpe**, lo más criticado del lanzamiento
([TechRadar](https://www.techradar.com/gaming/hollow-knight-silksong-has-barely-been-out-for-a-day-and-players-are-already-complaining-about-its-difficulty-level-i-feel-like-theyre-really-overusing-double-damage),
[Kotaku](https://kotaku.com/hollow-knight-silksong-difficulty-hard-damage-criticism-2000624031),
[PC Gamer](https://www.pcgamer.com/games/action/silksong-players-are-wrestling-with-the-games-stabs-you-and-kicks-you-for-crying-about-it-difficulty)).

**Respuesta al golpe.** Pausa de impacto corta, chispa, retroceso del enemigo y del jugador, sonido seco; al recibir
daño, la pantalla se congela un instante y hay invulnerabilidad *(conocimiento general)*.

**Curación.** Hollow Knight: el **Alma** se llena golpeando enemigos y se gasta quieto (Focus) para curar una máscara;
curar exige tiempo y espacio, así que la curación *es* combate *(conocimiento general)*. Silksong: el **Hilo (Silk)** se
llena igual, pero **Bind** gasta el carrete entero de golpe y cura tres máscaras; si te interrumpen lo pierdes todo
([Combat, hollowknight.wiki](https://hollowknight.wiki/w/Combat_(Silksong)),
[Sportskeeda](https://www.sportskeeda.com/esports/how-heal-hollow-knight-silksong)). Hay un mod que da una máscara al
empezar el Bind precisamente porque la interrupción se siente injusta
([Silk Suture](https://thunderstore.io/c/hollow-knight-silksong/p/Fabulator_K/SilkSuture/)): es una crítica de la
comunidad, no de Team Cherry.

**Jefes.** Arenas cerradas, patrones que se aprenden, fases. En Silksong se criticó mucho el **camino de vuelta**
desde el banco hasta el jefe (*runback*) sumado al doble daño; el primer parche suavizó dos jefes tempranos y abarató
bancos, pero no tocó los caminos de vuelta
([GamesRadar](https://www.gamesradar.com/games/platformer/team-cherry-agrees-hollow-knight-silksong-is-a-bit-too-hard-in-places-with-nerfs-to-a-duo-of-early-game-bosses-coming-in-an-update-next-week),
[Inverse](https://www.inverse.com/gaming/hollow-knight-silksong-difficulty-patch),
[Push Square](https://www.pushsquare.com/news/2025/09/hollow-knight-silksong-difficulty-to-be-toned-down-following-player-feedback)).

| | |
|---|---|
| **Nucleo hoy** | Avisos ≥ 0,6 s (0,5 en fase 2), como mucho dos ataques seguidos, ondas más lentas que la carrera; 1,2 s de invulnerabilidad; hitstop 0,04 s y remate de *Eco del puño* con 0,09 s. Morir junto a un jefe devuelve a un descanso **a una sala** (B10 → B4, L8 → L7). **No hay curación en combate**: solo el descanso cura del todo; *Savia* (curar al purificar) y *Quietud* (regenerar quieto) son vetas. |
| **Adaptación: curación** | El hueco más grande frente a la referencia. Propuesta: **"Recogerse"**: cada golpe que acierta enciende un poco el núcleo del pecho (ámbar); con el núcleo lleno, mantener un botón hace que el gólem **se encoja como en el altar** (la misma pose, más corta) y la luz salga por sus grietas: recupera 1 corazón. Si le golpean mientras, se para y **conserva lo que no ha gastado** (al contrario que Bind, que es lo que más se critica). Reutiliza la imagen del descanso, no toca purificar (que sigue fuera del combate) y convierte la luz del pecho en la barra. Tocaría *Savia* y *Quietud*: habría que reubicarlas (Savia podría llenar el núcleo al purificar). |
| **Adaptación: jefes** | Mantener por escrito dos reglas que salen de los errores de Silksong: **(a) un golpe = un corazón** salvo ataques marcados como especiales (y nunca en jefes tempranos); **(b) descanso a una sala del jefe, sin enemigos por medio**. Ya se cumplen; falta escribirlas como regla del proyecto para que las Ruinas y el Núcleo no las rompan. |
| **No tomar** | El **doble daño general** de Silksong. La **cura de "todo o nada"** de Bind. Las **habilidades de seda** que gastan el mismo recurso que la cura (dilema cura/ataque): con la purificación fuera del combate no hay segundo recurso y añadir uno solo para esto complica el gólem. |

### 1.3 Exploración

**Mapas comprados.** Hollow Knight: en cada zona hay que encontrar a **Cornifer** (se le oye tararear antes de verlo)
y comprarle un mapa a medio hacer; el mapa solo se completa al **sentarse en un banco** con la pluma, y la brújula
(saber dónde estás) es un amuleto que ocupa ranura *(conocimiento general; resumido en
[sports.ru](https://cyber.sports.ru/games/blogs/3346874.html))*. Silksong repite la idea con **Shakra**, que se mueve
por Pharloom y vende mapas, la pluma y marcadores por rosarios
([PCGamesN](https://www.pcgamesn.com/hollow-knight-silksong/map),
[Nintendo Life](https://www.nintendolife.com/guides/hollow-knight-silksong-where-to-find-shakra-compass-quill-and-map-locations)).
Funciona porque los primeros minutos en una zona son de estar perdido de verdad (Exploración, aestética de
*Discovery*); se critica porque a mucha gente ese rato le sobra.

**Bancos.** Pocos, bien colocados, y en Silksong algunos **hay que pagarlos** (el parche bajó el precio) *(Inverse,
Push Square, arriba)*.

**Atajos, paredes falsas, vuelta atrás.** Los dos juegos están llenos de atajos que se abren desde el lado lejano,
paredes que se rompen a golpes (con un sonido hueco) y premios pequeños por volver (fragmentos de máscara y de vasija,
larvas, objetos de venta) *(conocimiento general)*. Silksong es **vertical** (Pharloom se sube, de las Profundidades a
la Ciudadela) y tiene **tres actos**: en el tercero se abren caminos nuevos y algunos viejos se cierran
([Nintendo Life, acto 3](https://www.nintendolife.com/guides/hollow-knight-silksong-how-to-unlock-act-3-silk-and-soul-quest)).
Viaje rápido: estaciones de ciervo (HK) y la Bestia de la campana (Silksong) *(conocimiento general)*.

| | |
|---|---|
| **Nucleo hoy** | Mapa automático (`MapScreen`): salas visitadas con su forma, salas vistas por una puerta, cerrojos con el color de lo que los abre, altares. Descanso solo en altares. Atajos desde el lado lejano (§ 7 del puzzle), tapón de raíz, promesas visibles, paredes agrietadas y reforzadas, *Enjambre* (luciérnagas que señalan secretos) y *Eco hondo* (el mapa marca salas con algo). **No hay viaje rápido.** El mundo **baja**: es el reverso de Silksong. |
| **Adaptación: el mapa** | No comprar el mapa: **el mapa cuenta lo purificado**. Las salas se dibujan en tono apagado al visitarlas y **se colorean (verde, turquesa…) al curar lo grande de la sala o la zona**; el magenta marca lo que sigue corrupto. Así el mapa es el trofeo del pilar 1 ("cada avance se ve") en vez de un trámite. Opcional: el amigo **pasa a limpio** el mapa de una zona cuando vuelves al campamento (su cuaderno), lo que da una razón ligera para subir. |
| **Adaptación: viaje rápido** | **Red de raíces sanas**: al curar el corazón de una zona (Raíz madre, Corazón del bosque, Manantial…), su altar principal queda conectado; desde un altar conectado el gólem "se hunde" en la roca y sale en otro. Es la inversa de la corrupción (raíces malas que tapan ↔ raíces sanas que llevan) y sirve a la subida al amigo. Con 51 salas y atajos quizá no haga falta hasta las Ruinas: decisión abierta. |
| **Adaptación: paredes falsas** | Ya hay paredes agrietadas a la vista. Falta la **pared falsa sin marca** de HK, y con *Enjambre* tiene sentido: pocas, solo en premios opcionales, con un **sonido hueco** distinto al golpear (verificable sin texto, "sin pistas"). |
| **No tomar** | **Cartógrafo que vende mapas** y **pluma/brújula como compra o ranura**: sin moneda no hay con qué, y el mapa ya está hecho y funciona. **Bancos de pago.** **Tres actos que cierran caminos**: en 4–6 h no hay espacio y contradice "ninguna trampa". |

### 1.4 Progresión

**Hollow Knight.** Amuletos con **muescas**: cada amuleto cuesta 1–3, se cambian en bancos y se puede **sobrecargar**
(una más de las que caben a cambio de recibir doble daño). Vida: 4 fragmentos = 1 máscara; Alma: 3 fragmentos de
vasija = 1 vasija; el aguijón se mejora con el herrero pagando geo y minerales pálidos *(conocimiento general)*.

**Silksong.** Los amuletos se sustituyen por **emblemas (crests)** y **herramientas**: cada emblema cambia el
*conjunto de movimientos* de Hornet y trae su propia forma de ranuras, y las herramientas son de tres colores: rojas
(armas activas, con usos limitados), azules (pasivas de combate) y amarillas (exploración)
([WayTooManyGames](https://waytoomany.games/2025/12/15/review-hollow-knight-silksong/),
[Escapist, emblemas](https://www.escapistmagazine.com/best-crests-hollow-knight-silksong/)). Las rojas se recargan en el
banco pagando **fragmentos de concha**, que no se pierden al morir; el emblema del Arquitecto deja recargarlas en
cualquier sitio ([Tools, hollowknight.wiki](https://hollowknight.wiki/w/Tools),
[Tool Pouch & Crafting Kit](https://hollowknight.wiki/w/Tool_Pouch_&_Crafting_Kit)). Seis habilidades de seda que
cuestan 4 de Hilo ([Switchblade Gaming](https://www.switchbladegaming.com/hollow-knight/silksong-hornet-abilities/)).

| | |
|---|---|
| **Nucleo hoy** | *Vetas* = amuletos (18, coste 1–3, de 3 a 7 grietas, solo en altares, **sin sobrecarga**). *Fragmentos de núcleo* = abren grietas (cada 2). Vida extra = la veta *Corteza*. Sin mejora del puño fuera de vetas (*Nudo de raíz*, *Corazón de vidrio*). La luz que sale por las grietas del cuerpo enseña la elección (eso ya es nuestro, no de HK). |
| **Adaptación** | **Vida que crece sin ocupar ranura.** Hoy la única forma de tener más corazones es gastar grietas en *Corteza*: pelear con 5 corazones contra el Centinela y la Sombra puede ser duro. Propuesta: algunos premios de vuelta dan **"piedra de corazón"** (más vida permanente) en vez de vetas, 2–3 en todo el juego, que se ven en el cuerpo del gólem (una placa de roca nueva en el pecho). Alternativa ligera: cada recuerdo (4) suma 1 corazón, porque recordar quién es lo hace más entero. Decisión abierta (§ 4). |
| **Adaptación: lo de Silksong** | De los emblemas, solo la idea de que **una pieza puede cambiar la forma del golpe, no solo un número**. Ya lo hace *Eco del puño* (remate) y lo haría *Peso de piedra* con el pisotón (§ 1.1). Basta con 1–2 vetas más así; no un sistema nuevo. |
| **No tomar** | **Emblemas que cambian el moveset entero**: es la idea de Silksong (sería copia) y multiplica animaciones de un modelo 3D. **Herramientas con munición y recarga pagada**: pide una economía que no tenemos. **Sobrecarga**: ya decidido no tenerla. |

### 1.5 Economía y muerte

**Hollow Knight.** El **geo** compra mapas, amuletos y mejoras. Al morir se pierde todo el geo y aparece tu **sombra**
donde caíste; hay que volver y vencerla para recuperarlo; si mueres antes, se pierde. Además la sombra rompe la vasija
de Alma *(conocimiento general)*. Crea tensión y un "volver a por lo tuyo" con historia (la sombra es un fragmento del
vacío).

**Silksong.** Igual con **rosarios** y un **capullo**: al morir, Hornet deja un capullo con los rosarios y pierde las
mejoras del carrete hasta romperlo ([Combat, hollowknight.wiki](https://hollowknight.wiki/w/Combat_(Silksong)),
[Hornet, hollowknight.wiki](https://hollowknight.wiki/w/Hornet_%28Silksong%29)). Se criticó la **escasez de rosarios**
(muchas exploraciones dan un puñado o nada) ([Kotaku](https://kotaku.com/hollow-knight-silksong-difficulty-hard-damage-criticism-2000624031),
[GamePressure](https://www.gamepressure.com/newsroom/hollow-knight-silksong-players-discuss-its-most-frustrating-new-f/z8857d)).

| | |
|---|---|
| **Nucleo hoy** | **Sin moneda.** Morir no quita nada (ni vetas): vuelves al último descanso. Los enemigos se deshacen en corrupción y reaparecen al volver a la sala. |
| **Adaptación** | **Ninguna moneda.** Sí cabe una consecuencia suave y del mundo, no del bolsillo: al morir, **las raíces vuelven a crecer en la sala donde caíste** (solo la costra pequeña, nunca lo grande ni los cerrojos), y se ve al volver. Purificarlas de nuevo es un minuto, no una pérdida. Es opcional; la recomendación es dejarlo como está hasta que un playtest diga que morir no pesa nada. |
| **No tomar** | **Moneda + carrera a por el cadáver** (sombra / capullo): es lo más reconocible de los dos juegos (sería copia), castiga la exploración que queremos premiar, pide tiendas y vendedores, y choca con "purificar es el corazón" (el gólem no colecciona dinero). Por la teoría de recuperación del fallo: la muerte en combate es el fallo más frecuente, así que su coste tiene que ser bajo. |

### 1.6 NPC y encargos

**Hollow Knight.** Personajes que se mueven por el mundo y te encuentras varias veces (Quirrel, Cloth, Zote, Tiso):
pocas líneas, mucha personalidad; sus historias terminan aunque no las mires. **Diario del cazador**: matar N de cada
enemigo desbloquea su entrada *(conocimiento general)*. El pueblo de Dirtmouth se llena de vendedores al avanzar.

**Silksong.** **Deseos (wishes)**: encargos en tablones de anuncios o dados por los vecinos; los buenos son "pequeñas
estampas de personaje, divertidas o tristes", y por cada encargo memorable hay un recado de relleno
([VGC](https://www.videogameschronicle.com/review/hollow-knight-silksong/)). **Bellhome**: una casa propia que se
consigue con un encargo y se decora comprando muebles y colocando recuerdos (*mementos*)
([Sportskeeda](https://www.sportskeeda.com/esports/how-decorate-bellhome-hollow-knight-silksong),
[Mementos, hollowknight.wiki](https://hollowknight.wiki/w/Mementos)). **Las pulgas**: rescatarlas por el mundo y
llevarlas a Fleatopia, con minijuegos ([The Game Slayer](https://thegameslayer.com/guides/how-to-get-your-own-home-in-silksong/)).

| | |
|---|---|
| **Nucleo hoy** | Un solo NPC: **el amigo**, fijo en su campamento a la entrada de La Grieta; habla, reacciona a lo que traes, lee la inscripción (LEER). Cuadernos con glifos copiados. En el prólogo le llevaba piedras que brillan. |
| **Adaptación: el campamento crece** (lo mejor de Bellhome y de Dirtmouth, con nuestra relación) | Cada cosa importante que el gólem sube **cambia el campamento**: los recuerdos se convierten en dibujos colgados en la tienda; el amigo pone en un tarro **una brizna de cada zona purificada** (musgo, una seta que brilla, agua turquesa, un trozo de cristal); las piedras brillantes del prólogo vuelven como farolillos. Sin compras ni muebles: lo pone él, porque le importa. Sirve a la *relación* (SDT: Relatedness) y es la "pantalla de progreso" hecha mundo. |
| **Adaptación: el cuaderno del amigo** (lo bueno del Diario del cazador) | Cada tipo de criatura **purificada** (no "matada") aparece dibujada en el cuaderno del amigo la próxima vez que subes, **sana**, como era antes de la corrupción, con una frase suya. Refuerza el pilar "purificar es el corazón" y que los enemigos son seres del planeta. Una sola condición (haberla purificado una vez), no "mata 30". |
| **Adaptación: encargos** | **Pocos y del amigo, nunca tablón**: 3–4 peticiones en todo el juego, cada una una pequeña historia ("¿hay flores ahí abajo?", "tráeme agua del lago"), que se cumplen trayendo algo y cambian el campamento. Ningún recado de "trae 10". |
| **No tomar** | **Tablón de deseos**, **pulgas que rescatar** y **casa propia que se compra y decora**: son reconocibles de Silksong (copia) y, en 4–6 h con un solo NPC, se quedarían en relleno, que es justo la crítica a los deseos. **Vendedores**: no hay moneda. |

### 1.7 Narrativa

**Hollow Knight.** Ambiental: el mundo cuenta la caída de un reino; pocos diálogos; **tablillas de saber** en piedra;
el **Aguijón onírico** (Dream Nail) deja leer los pensamientos de enemigos y personajes, una capa de historia que
solo ve quien la busca; varios finales *(conocimiento general;
[revisión narrativa de GDC 2020](https://media.gdcvault.com/gdc2020/GameNarrativeReview/Gabriel%20St.%20Onge_Hollow%20Knight%20Narrative%20Review.pdf))*.
Se critica que al principio no hay un gancho y cuesta interesarse por el saber
([Backloggd, ejemplo](https://backloggd.com/u/Lynxelot/review/112063/)).

**Silksong.** Hornet habla más y tiene un objetivo claro desde el inicio (subir a la Ciudadela); la **Needolin**
convierte la aguja en instrumento y hace reaccionar al mundo, aunque una reseña dice que es "muy ambiguo" con qué
interactúa ([TechRadar](https://www.techradar.com/gaming/hollow-knight-silksong-review)).

| | |
|---|---|
| **Nucleo hoy** | Gancho claro (prólogo contado: el gólem encerrado, el amigo, la huida); glifos que se aprenden a leer; murales; cuatro **recuerdos** que devuelven la memoria y sellan el final; final con elección. "Sin pistas" cuando algo bloquea. |
| **Adaptación: escuchar a lo purificado** (el Aguijón onírico, a nuestra manera) | Cuando se purifica a un enemigo o una raíz grande, durante el instante en que queda sano, **se oye o se ve un destello de lo que era** (un recuerdo de un segundo: la cierva corriendo por el bosque verde). Ya está en el diseño que "el animal queda sano un instante y huye o se calma" (`plan-v2.md`); solo hay que darle esa capa. Sin botón nuevo: lo da el propio acto de purificar. |
| **Adaptación: tablillas** | Las inscripciones con LEER ya lo son. Mantenerlas **cortas** (2–3 líneas) y que **hablen del pueblo del gólem**, no del mundo en general, para que el saber responda a la pregunta del jugador ("¿quién soy?"). |
| **No tomar** | **Un objeto o arma para leer mentes** (sería el Aguijón onírico tal cual). **Un instrumento** que hace reaccionar al mundo (la Needolin): ambiguo incluso en Silksong. |

### 1.8 Atmósfera

**Los dos.** Una paleta y un tema musical por zona (Christopher Larkin), temas propios para cada jefe, el tema de la
zona que **se calla en momentos clave**, sonido ambiente muy cuidado y vida de fondo (bichos que no atacan, capas de
parallax) *(conocimiento general)*. El desarrollador ya cita la composición por capas de Silksong como referencia de
estilo (`concepto.md`).

| | |
|---|---|
| **Nucleo hoy** | Capas (silueta delante, sala, fondo en niebla), un color dominante por zona, partículas (luciérnagas, niebla, gotas), lechos de ambiente. Según `design/audio/mezcla.md`: **el Bosque usa la música de La Grieta** (`bosque.json` no define `music`) y **los dos jefes comparten tema** (`boss_guardian`). |
| **Adaptación: música que vuelve** | La música por zona y por jefe es lo mínimo (y aquí falta). Lo nuestro: **la música de una zona se completa al purificarla**. Al entrar suena "apagada" (pocas voces, filtrada); curar lo grande de la zona (Raíz madre, Corazón, Manantial) **añade instrumentos para siempre** en esa zona. Encaja con la música sintetizada por código (las capas son parámetros) y hace oír el pilar 1. |
| **Adaptación: vida de fondo** | La vida ambiente **solo aparece en lo purificado**: mariposas, peces en el agua clara, pájaros en el bosque curado. En salas corruptas, quietud. Así el contraste corrupto ↔ sano no es solo color. |
| **No tomar** | Copiar los instrumentos y armonías de Larkin (cuerdas y piano melancólicos): el tono pedido es cálido y luminoso, "lo contrario de Pilgrim's Penance". |

### 1.9 Interfaz y aprendizaje

**Los dos.** HUD mínimo (máscaras y un recipiente), sin tutoriales escritos más allá de alguna tablilla; se enseña
con la forma de la sala *(conocimiento general)*. Silksong: Hornet sin el mapa se pierde fácilmente por la
verticalidad ([PCGamesN](https://www.pcgamesn.com/hollow-knight-silksong/map)).

| | |
|---|---|
| **Nucleo hoy** | Kit `PixelUi` en todo; panel "NUEVO PODER" al recoger un poder (con la tecla); "sin pistas" en cerrojos; la luz de las grietas del cuerpo como lectura de las vetas. |
| **Adaptación** | Si se hace la curación del § 1.2, **la barra es el pecho del gólem** (la luz del núcleo en el modelo, más un icono pequeño en el HUD por legibilidad). Enseñar cada poder **en una sala sin peligro** antes de combinarlo (ya es la regla "de uno en uno"). |
| **No tomar** | Nada que quitar: aquí ya vamos alineados. Cuidado con no llenar el HUD si llegan curación y vida extra. |

### 1.10 Dificultad y accesibilidad

**Hollow Knight.** Sin selector de dificultad; el reto está en lo opcional (Panteones, Senda del Dolor). **Silksong.**
Igual, con un modo de una sola vida (Steel Soul, *conocimiento general*) y un debate grande sobre si es demasiado difícil:
doble daño, caminos de vuelta, escasez de rosarios; Team Cherry admitió que "en algunos sitios" se pasaba
([GamesRadar](https://www.gamesradar.com/games/action/dread-it-run-from-it-hollow-knight-silksong-gets-hit-by-the-difficulty-discourse-as-players-cant-decide-if-they-should-git-gud-or-acknowledge-legitimate-issues-team-cherry-has-with-the-metroidvania),
[Vice: nerf no anunciado de los peligros del entorno](https://www.vice.com/en/article/hollow-knight-silksong-has-a-secret-nerf-in-latest-patch/)).

| | |
|---|---|
| **Nucleo hoy** | Nunca daño forzado en el camino principal; 1,2 s de invulnerabilidad; descanso a una sala de los jefes; vuelta a suelo seguro al caer. |
| **Adaptación** | **Reto arriba, no abajo:** el juego base amable (4–6 h, tono contemplativo) y el reto en lo opcional: *Corazón de vidrio* ya es un "modo difícil elegido". Valorar **opciones de ayuda** sin selector de dificultad: invulnerabilidad más larga, velocidad de juego, sin daño de espinas. Es poco esfuerzo porque son números de datos. |
| **No tomar** | **Doble daño**, **caminos largos al jefe**, **escasez de premios** (la triple crítica a Silksong). |

### 1.11 Lo que critica la gente (resumen)

| Crítica | Juego | Riesgo en Nucleo | Cómo lo evitamos |
|---|---|---|---|
| Arranque lento, kit corto | HK, Silksong | Medio: La Grieta enseña 4 cosas en 35–45 min | Purificar en G1 y lianas en G6 ya van rápido; no retrasar más |
| Doble daño general | Silksong | Bajo | Regla escrita: 1 golpe = 1 corazón (§ 1.2) |
| Caminos largos al jefe | Silksong | Bajo | Descanso a una sala, ya en todas las zonas diseñadas |
| Premios pobres al explorar | Silksong | Medio: varios rincones dan "nada" si no hay veta o fragmento | Ningún rincón vacío: si no hay veta ni fragmento, un recuerdo, un mural o algo para el campamento |
| Perder todo al morir | HK, Silksong | Nulo | No hay moneda |
| Mapa que hay que comprar | HK | Nulo | Mapa automático |
| Recados de relleno | Silksong | Bajo si se respeta "pocos y del amigo" | Ningún "trae N" |
| Interacciones ambiguas (Needolin) | Silksong | Medio: "sin pistas" puede convertirse en "no sé qué hacer" | Cada cerrojo se distingue por forma y color, y el mapa los marca con el color de su llave (ya hecho) |

---

## 2. Lo que no hay que tomar (resumen) y por qué

| No tomar | Por qué |
|---|---|
| Moneda y carrera a por el cadáver (sombra / capullo) | Es la firma de HK; castiga explorar; pide tiendas; el gólem no colecciona dinero. |
| Emblemas que cambian el moveset | Firma de Silksong; muchas animaciones 3D; las vetas ya cubren "montar al gigante". |
| Herramientas con munición y recarga | Pide economía; complica un combate que hemos simplificado a propósito. |
| Cartógrafo, pluma y brújula de pago | El mapa automático ya funciona; sin moneda. |
| Tablón de deseos, pulgas, casa que se decora comprando | Firma de Silksong; relleno con un solo NPC. |
| Bind de todo o nada; doble daño; caminos largos al jefe | Lo más criticado de Silksong. |
| Tajo diagonal, esprint | Firma de Hornet; quitan peso al gólem. |
| Aguijón onírico / Needolin como objeto | Sería copia; hacemos su función con purificar. |
| Tres actos que cierran caminos | No cabe en 4–6 h; choca con "ninguna trampa". |
| Sobrecarga de amuletos | Ya decidido no tenerla (`vetas.md`). |

Ya tomado de HK y bien adaptado (no tocar): altares en vez de bancos (el gólem se acurruca y se ilumina), vetas en
grietas del cuerpo en vez de muescas, combate ligero en un cuerpo que parece pesado, atajos desde el lado lejano,
promesas a la vista.

---

## 3. Lista priorizada

Esfuerzo: **S** (datos o una pieza pequeña, < 1 día), **M** (sistema pequeño o arte nuevo, 1–3 días), **L** (sistema con
contenido por zona, > 3 días). Impacto sobre los pilares y la experiencia.

| # | Propuesta | Esfuerzo | Impacto | Dónde | Pilar |
|---|---|---|---|---|---|
| 1 | **Música por zona y por jefe** (el Bosque y la cierva hoy reutilizan la de La Grieta y la del guardián) y, después, **capas que se añaden al purificar** el corazón de la zona | S (temas) → M (capas) | Alto | Audio; `bosque.json` `music`; jefes | 1 |
| 2 | **Curación en combate "Recogerse"**: golpes que aciertan llenan el núcleo; mantener para encogerse y recuperar 1 corazón; interrumpido conserva lo no gastado | M | Alto | Sistema de combate; HUD; revisar *Savia* y *Quietud* | 2 |
| 3 | **Reglas escritas de dificultad**: 1 golpe = 1 corazón por defecto; descanso a una sala del jefe y sin enemigos entre medias; ningún rincón opcional vacío | S | Alto (previene) | `plan-v2.md` reglas de diseño; Ruinas y Núcleo | — |
| 4 | **El campamento crece** con lo que subes (recuerdos dibujados, tarro con briznas de cada zona, farolillos) | M | Alto | Campamento (G1 / pueblo P3); `pueblo.md` | 3, 1 |
| 5 | **Pisotón** (golpe hacia abajo que rebota en enemigos y en costra) | M | Alto | Motor del gigante; vocabulario de salas en todas las zonas; combina con *Peso de piedra* | 2 |
| 6 | **El mapa se colorea al purificar** (apagado al visitar, color al curar, magenta lo que queda) | S | Medio | `MapScreen` | 1 |
| 7 | **El cuaderno del amigo**: cada criatura purificada aparece dibujada sana, con una frase | M | Medio | Campamento; pantalla de progreso | 3, 4 |
| 8 | **Destello al purificar**: un segundo de lo que era el ser (imagen y sonido) | M | Medio | Purificación de enemigos y nodos grandes | 1, 4 |
| 9 | **Vida que crece sin ranura** (2–3 "piedras de corazón" en premios de vuelta, o +1 por recuerdo) | S (datos) | Medio | `puzzle-del-mundo.md` § 9; `vetas.md` (*Corteza*) | 2 |
| 10 | **Vida ambiente solo en lo purificado** (mariposas, peces, pájaros) y **paredes falsas sin marca** con sonido hueco en premios opcionales | S–M | Medio | Decorado por sala; secretos | 1, 4 |
| — | *Más tarde, si hace falta:* **red de raíces sanas** (viaje rápido entre altares de zonas curadas) | L | Depende del tamaño final | Altares; Ruinas | 1 |

Orden sugerido: 3 (es escribir), 1 (rápido y se nota mucho, encaja con la prioridad "pulir lo que hay"), 6, 9; luego
2 y 5, que hay que jugar para juzgar (prototipo en La Grieta antes de propagarlos); 4, 7 y 8 cuando se trabaje el
campamento.

---

## 4. Preguntas abiertas para el desarrollador

### Decididas (2026-12-02, el desarrollador)

- **1. Curación en combate: sí ("Recogerse").** Encaja con el gólem que **recoge energía**: el núcleo del pecho se
  llena **en los altares** (al descansar queda lleno) y **al derrotar enemigos**, que se purifican y mueren soltando su
  luz hacia el gólem. Con el núcleo lleno, mantener un botón: el gólem se encoge (pose del altar, más corta) y
  recupera 1 corazón; si le golpean, se para y conserva lo no gastado. Reubicar *Savia* y *Quietud* (ver vetas.md).
- **2. Pisotón: sí, como poder.** Es el golpe hacia abajo cayendo. **No es un verbo de base**: se consigue como poder
  (como las lianas o las setas). Cae a plomo, aplasta, rebota en enemigos y en raíces de costra. Diseño de salas: el
  pisotón abre caminos y premios a partir de donde se consigue. Después (2026-12-02): se consigue en **B8** y **rebota
  en las espinas sin daño**; los jefes **no** sueltan luz al cambiar de fase (ver `design/sistemas/`).
- **3. Vida máxima: piedras de corazón.** Fragmentos escondidos como premio de exploración; varios forman un corazón.
- **4. Morir: sin consecuencia.** Se vuelve al último altar con todo.
- **5. Amigo: campamento que cambia + 3–4 peticiones** pequeñas (traerle algo de cada zona).
- **6. Viaje rápido: red de raíces sanas.** Al curar el corazón de una zona su altar queda conectado; llega tarde.
- **7. Menú de ayudas: no por ahora.** Se decide más adelante.

1. **Curación en combate.** ¿Quieres que el gólem pueda curarse peleando (propuesta 2), o prefieres que el único sitio
   para curar siga siendo el altar (más tenso, más "piedra que resiste")? Si sí, *Savia* y *Quietud* hay que
   reubicarlas.
2. **Golpe hacia abajo.** ¿Pisotón con rebote (propuesta 5)? Añade un verbo al gólem y cambia el diseño de salas y de
   jefes. Recomiendo probarlo en un prototipo de La Grieta antes de decidir.
3. **Vida máxima.** ¿Más corazones fuera de las vetas (piedras de corazón o +1 por recuerdo), o que la vida extra siga
   siendo solo *Corteza*?
4. **Morir.** ¿Lo dejamos sin consecuencia (recomendado), o pruebas "las raíces vuelven a crecer donde caíste"?
5. **El campamento y el amigo.** ¿Te gusta que el campamento cambie con lo que subes y que el amigo tenga 3–4 pequeñas
   peticiones? ¿O el amigo debe seguir siendo solo conversación y lectura?
6. **Viaje rápido.** ¿Lo quieres en algún momento (red de raíces sanas), o el mundo debe recorrerse siempre a pie con
   atajos?
7. **Opciones de ayuda.** ¿Menú de ayudas (invulnerabilidad más larga, velocidad, sin daño de espinas), sin selector de
   dificultad?

---

## Fuentes

Reseñas y análisis:

- [GameSpot, reseña de Silksong](https://www.gamespot.com/reviews/hollow-knight-silksong-review-an-unforgettable-climb/1900-6418415/)
- [VGC, reseña de Silksong](https://www.videogameschronicle.com/review/hollow-knight-silksong/)
- [PCGamesN, reseña de Silksong](https://www.pcgamesn.com/hollow-knight-silksong/review)
- [WayTooManyGames, reseña de Silksong](https://waytoomany.games/2025/12/15/review-hollow-knight-silksong/)
- [TechRadar, reseña de Silksong](https://www.techradar.com/gaming/hollow-knight-silksong-review)
- [GamesRadar, reseña de Silksong](https://www.gamesradar.com/games/action/hollow-knight-silksong-review)
- [PC Gamer, primer fin de semana con Silksong](https://www.pcgamer.com/games/action/i-spent-all-weekend-playing-hollow-knight-silksong-and-im-totally-enthralled-but-nothing-could-completely-live-up-to-the-hype-after-so-many-years)
- [Game Informer, "Punishing grandeur"](https://www.gameinformer.com/review/hollow-knight-silksong/punishing-grandeur)
- [PlayStation Blog, 8 formas en que evoluciona el género](https://blog.playstation.com/2025/09/09/hollow-knight-silksong-8-ways-it-evolves-the-side-scrolling-formula/)
- [Wikipedia, Hollow Knight: Silksong](https://en.wikipedia.org/wiki/Hollow_Knight:_Silksong)
- [Kotaku, reseña de Hollow Knight](https://kotaku.com/hollow-knight-the-kotaku-review-1827367425)
- [GameDev.net, Hollow Knight Design Critique](https://www.gamedev.net/articles/game-design/game-design-and-theory/hollow-knight-design-critique-r4996/)
- [PC Gamer, cómo diseñar un buen mapa de metroidvania (entrevista a Team Cherry)](https://pcgamer.com/how-to-design-a-great-metroidvania-map)
- [GDC 2020, Hollow Knight Narrative Review (G. St. Onge)](https://media.gdcvault.com/gdc2020/GameNarrativeReview/Gabriel%20St.%20Onge_Hollow%20Knight%20Narrative%20Review.pdf)
- [sports.ru, resumen de la crítica de Joseph Anderson](https://cyber.sports.ru/games/blogs/3346874.html)
- [Backloggd, reseña de usuario (falta de gancho inicial)](https://backloggd.com/u/Lynxelot/review/112063/)

Dificultad y parches de Silksong:

- [TechRadar, doble daño](https://www.techradar.com/gaming/hollow-knight-silksong-has-barely-been-out-for-a-day-and-players-are-already-complaining-about-its-difficulty-level-i-feel-like-theyre-really-overusing-double-damage)
- [Kotaku, críticas de dificultad](https://kotaku.com/hollow-knight-silksong-difficulty-hard-damage-criticism-2000624031)
- [PC Gamer, debate de dificultad](https://www.pcgamer.com/games/action/silksong-players-are-wrestling-with-the-games-stabs-you-and-kicks-you-for-crying-about-it-difficulty)
- [GamesRadar, el debate](https://www.gamesradar.com/games/action/dread-it-run-from-it-hollow-knight-silksong-gets-hit-by-the-difficulty-discourse-as-players-cant-decide-if-they-should-git-gud-or-acknowledge-legitimate-issues-team-cherry-has-with-the-metroidvania)
- [GamesRadar, Team Cherry suaviza dos jefes](https://www.gamesradar.com/games/platformer/team-cherry-agrees-hollow-knight-silksong-is-a-bit-too-hard-in-places-with-nerfs-to-a-duo-of-early-game-bosses-coming-in-an-update-next-week)
- [Inverse, alcance del parche](https://www.inverse.com/gaming/hollow-knight-silksong-difficulty-patch)
- [Push Square, parche de dificultad](https://www.pushsquare.com/news/2025/09/hollow-knight-silksong-difficulty-to-be-toned-down-following-player-feedback)
- [Vice, nerf no anunciado](https://www.vice.com/en/article/hollow-knight-silksong-has-a-secret-nerf-in-latest-patch/)
- [GamePressure, lo más frustrante](https://www.gamepressure.com/newsroom/hollow-knight-silksong-players-discuss-its-most-frustrating-new-f/z8857d)

Sistemas (wikis y guías; menos fiables que las reseñas, pero son las que dan los detalles):

- [Combat (Silksong), hollowknight.wiki](https://hollowknight.wiki/w/Combat_(Silksong))
- [Hornet (Silksong), hollowknight.wiki](https://hollowknight.wiki/w/Hornet_%28Silksong%29)
- [Tools, hollowknight.wiki](https://hollowknight.wiki/w/Tools)
- [Tool Pouch & Crafting Kit, hollowknight.wiki](https://hollowknight.wiki/w/Tool_Pouch_&_Crafting_Kit)
- [Mementos, hollowknight.wiki](https://hollowknight.wiki/w/Mementos)
- [Sportskeeda, curar en Silksong](https://www.sportskeeda.com/esports/how-heal-hollow-knight-silksong)
- [Sportskeeda, decorar la Bellhome](https://www.sportskeeda.com/esports/how-decorate-bellhome-hollow-knight-silksong)
- [The Game Slayer, Bellhome](https://thegameslayer.com/guides/how-to-get-your-own-home-in-silksong/)
- [Switchblade Gaming, habilidades de seda y emblemas](https://www.switchbladegaming.com/hollow-knight/silksong-hornet-abilities/)
- [Escapist, emblemas](https://www.escapistmagazine.com/best-crests-hollow-knight-silksong/)
- [PCGamesN, mapa y Shakra](https://www.pcgamesn.com/hollow-knight-silksong/map)
- [Nintendo Life, Shakra, pluma y mapas](https://www.nintendolife.com/guides/hollow-knight-silksong-where-to-find-shakra-compass-quill-and-map-locations)
- [Nintendo Life, acto 3](https://www.nintendolife.com/guides/hollow-knight-silksong-how-to-unlock-act-3-silk-and-soul-quest)
- [Silk Suture (mod que cambia el Bind)](https://thunderstore.io/c/hollow-knight-silksong/p/Fabulator_K/SilkSuture/)
