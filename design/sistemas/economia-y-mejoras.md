# Economía, comprador y mejoras del gigante (propuesta)

> **Estado:** fase 1 (ámbar) y fase 2 (el taller del amigo, núcleos de guardián, esquirlas de memoria) construidas; ver
> § 12. Marcadores gratis del mapa: construidos (`MapMarkers.cs`). Ecos del mapa (§ 6) y el equilibrio por zonas
> (§ 9.5) siguen sin construir. **No quedan preguntas abiertas:** todas están respondidas en § 11 (el desarrollador) o
> en § 13 ("decidido por recomendación 2026-12-04", para que él lo revise).
>
> **Origen:** el desarrollador, 2026-12-03: "hay que implementar la moneda del juego y un comprador, que puede ser tu
> amigo", "mejoras en el personaje como el ataque", "jefes que te den algún fragmento para mejorar el ataque y
> defensa", "comprar piezas para ponerte encima como pasiva y aumentar el número que puedes llevar", "marcadores de
> mapa gratis", "tampoco quiero copiar Hollow Knight".
>
> **Lo que cambia:** sustituye la regla "sin moneda, sin tienda" de `design/narrativa/campamento-y-peticiones.md`
> (§ Lo que no es) y de `design/referencias/hollow-knight-silksong.md`.

## 1. Idea en una frase

El gigante cura el mundo y el mundo le devuelve ámbar. El amigo, que no puede bajar, convierte ese ámbar en lo que el
gigante necesita para ir más hondo.

## 2. La moneda: **ámbar**

- **Qué es.** Gotas de savia endurecida que la corrupción tenía presas. No son oro: son lo que queda vivo cuando se
  purifica. Encaja con la luz ámbar del núcleo y con la marca (`PixelUi`, ámbar sobre piedra).
- **De dónde sale.**
  - Cada enemigo deshecho suelta de 1 a 3.
  - Cada nodo o costra grande purificada suelta 5–10, solo la primera vez.
  - Algunas vetas de ámbar escondidas en las paredes se rompen a puñetazos: son el premio de los rincones.
  - Los jefes no sueltan ámbar. Dan otra cosa (§ 4).
- **Al morir.** El ámbar que llevas se queda **cuajado en el sitio** como una piedrecita que late. Vuelves a por él y
  lo recuperas entero. Si mueres antes de llegar, la piedra anterior se pierde y queda la nueva. No hay sombra que te
  pegue: es menos castigo que en Hollow Knight, como pide el tono del juego.
- **Tope.** No hay cartera que comprar. El tope sube solo con las grietas del cuerpo (§ 5), para no añadir otra cosa
  que gestionar.

## 3. El comprador: **el amigo**, en su campamento de G1

- No es una tienda con mostrador. El amigo **talla y engarza** lo que el gigante le trae: le das ámbar y él trabaja
  con lo que ha ido encontrando río arriba.
- **Lo que ofrece crece con la historia.** Cada petición cumplida de `campamento-y-peticiones.md` y cada zona curada
  añaden 1–2 objetos a su lista. Así volver al campamento siempre tiene algo nuevo, que es el bucle de un buen
  metroidvania.
- **Atajos al campamento.** Los que ya hay (S1 → G3, K8 → La Cornisa → G12) más uno por zona, para que volver a
  comprar no sea un paseo de diez minutos.

| Objeto | Qué hace | Precio orientativo |
|---|---|---|
| **Vetas** (las pasivas: nuestras "charms") | Las que hoy solo están en altares, más otras que solo vende él | 80–300 |
| **Grieta nueva** | +1 hueco para llevar vetas (hoy: `extraSlots`) | 150 · 300 · 500 |
| **Piedra de corazón** | Un trozo; cuatro hacen un corazón (ya existe) | 200 (2 de las 8 se venden; el resto se encuentran) |
| ~~**Tinta de glifo**~~ | Marcadores de mapa con forma (§ 6). **No es objeto:** los marcadores son gratis (§ 13.8) | — |
| ~~**Farolillo**~~ | Revela en el mapa las salas vecinas por las que aún no has pasado. **No se hace por ahora** (§ 13.9) | — |

## 4. Los jefes: **fragmentos de núcleo**

- No todos los jefes dan un poder. Los que no lo dan (y también los opcionales) dan un **fragmento de núcleo**.
- **3 fragmentos = 1 mejora.** En un altar de descanso eliges:
  - **Puño:** +1 de daño al puñetazo.
  - **Piedra:** recibes medio golpe menos de los enemigos de corrupción profunda.
- **Por qué funciona.** Las zonas hondas (Hornos, Ruinas, Núcleo) pegan más fuerte y aguantan más. Quien pelea a los
  jefes opcionales llega con ventaja. Quien no, llega justo, pero puede llegar.
- **Reparto propuesto, 12 fragmentos (4 mejoras):**
  - El Ahogado y el Capataz dan además un fragmento cada uno.
  - 4 jefes opcionales, 1 por zona honda: Sima, Aguas muertas, Hornos y Ruinas.
  - 6 escondidos detrás de TREPAR y LANZAR.

> Ojo: "FRAGMENTO" ya existe en el juego (se cuenta en G4, G5, G10, F5…). Propuesta: renombrar esos a **"esquirla
> de memoria"**, coleccionables que cuentan la historia, y dejar "fragmento de núcleo" para las mejoras. Decisión
> del desarrollador.

## 5. Las vetas y sus grietas

- Ya existen: 19 vetas, huecos y `extraSlots` en `GameState`.
- **Huecos:** se empieza con 3. Se ganan hasta 3 más comprándolos al amigo y 1 más en un altar escondido de La Cornisa.
- **Vetas nuevas** para el mundo C. Hay 4 en `vetas.json` sin altar todavía: `eco_hondo`, `brasa`, `corazon_de_vidrio`,
  `raiz_tensa`. `brasa` ya está en R3. Las otras tres, al amigo.

## 6. El mapa

- **Marcadores gratis.** Con el mapa abierto pones uno de 6 glifos (los del mural de G9) donde quieras: un sitio al
  que volver, una pared sospechosa. No se compran.
- **Ecos** (lo nuestro, no de Hollow Knight). Cada inscripción leída con LEER deja su glifo en el mapa; pulsándolo, se
  relee. El mapa se convierte en el diario del gigante.
- **El mapa ya cuenta lo purificado** (`progresion-y-mapa.md`). Las salas curadas brillan en el color de su zona.

## 7. Coleccionables, por zona

| Qué | Cuántos | Para qué |
|---|---|---|
| Piedras de corazón | 8 trozos (2 vendidos) | +2 corazones |
| Fragmentos de núcleo | 12 | 4 mejoras de puño/piedra |
| Esquirlas de memoria (los "FRAGMENTO" de hoy) | ~12 | Historia; con todas, un final un poco más largo |
| Vetas | 19 + las nuevas | Pasivas |
| Peticiones del amigo | 3 (ya diseñadas) + 1 por zona nueva | Cambian el campamento |

## 8. Lo que no hacemos

- No hay tienda en cada zona: solo el amigo. Eso hace volver.
- No hay bancos de pago ni mapas de pago.
- No se pierde lo comprado al morir.
- No hay moneda premium ni ruleta.

## 9. Orden de construcción propuesto

1. **Ámbar:** contador en el HUD (PixelUi), soltarlo al morir y recuperarlo, y su sonido.
2. **El amigo como comprador:** una página más en su diálogo, con la lista y los precios en `Assets/Nucleo/Data/tienda.json`.
3. **Fragmentos de núcleo y la elección en el altar.** Los jefes del mundo C ya tienen sala.
4. **Marcadores y ecos en el mapa.**
5. **Equilibrio:** daño y vida de los enemigos por zona, pensado para quien llega con 0, 2 o 4 mejoras.

## 10. Preguntas para el desarrollador (respondidas)

1. ¿Al morir se recupera el ámbar entero, o solo una parte? → **Respondida en § 11.1** (entero; si mueres otra vez
   antes de recogerlo, se pierde).
2. ¿"FRAGMENTO" de hoy pasa a ser "esquirla de memoria"? → **Sí, § 11.2.**
3. ¿Mejoras de puño y piedra a elegir, o fijas por jefe? → **§ 11.3:** núcleo de guardián por jefe, cambiado al
   amigo por un nivel de Nudillos de magma o Coraza de basalto. El reparto de 12 fragmentos de § 4 queda superado.

## 11. Decisiones del desarrollador (2026-12-03, noche)

1. **Morir:** como en Hollow Knight y Blasphemous, el ámbar se queda donde caíste y hay que volver a por él. Propuesta en
   § 2: una lasca del gigante con el ámbar dentro; se recupera de un puñetazo; si mueres otra vez antes, se pierde.
2. **"FRAGMENTO" (coleccionable de historia) pasa a llamarse "esquirla de memoria".**
3. **Fuerza y defensa las controlamos nosotros:** cada jefe da un **núcleo de guardián**; el amigo lo cambia por un
   nivel de uno de dos objetos concretos (tope = número de jefes):
   - **Nudillos de magma** (fuerza): +1 de daño al puñetazo por nivel; cada golpe que acierta llena más el núcleo del
     pecho (Recogerse), así que pegar más es también curarse antes. Con la embestida y el pisotón, el mismo daño.
   - **Coraza de basalto** (defensa): los golpes fuertes quitan medio corazón menos por nivel (nunca menos de medio);
     y mientras te recoges, el primer golpe no te interrumpe: el gólem es una piedra que aguanta.

## 12. Estado de construcción (fase 2: el taller, 2026-12-03)

Construido en la rama `tienda`. Código: `Assets/Nucleo/Scripts/Gameplay/Shop.cs` (reglas puras: `Shop`,
`GuardianCores`, `GolemUpgrades`), `Assets/Nucleo/Scripts/World/ShopScreen.cs` (pantalla, kit `PixelUi`), enganches en
`ZoneGame.cs`, `Guardian.cs`, `ForestGuardian.cs` y `GiantController.cs`. Datos: `Assets/Nucleo/Data/tienda.json`.
Pruebas: `Assets/Tests/EditMode/ShopTests.cs`. Evidencia: `production/qa/evidence/tienda/`.

**Lo que hay**

- **El taller del amigo ("EL TALLER").** Se abre al terminar una conversación con él en la que no tenía nada nuevo que
  contar (una pista o su frase de siempre): es "una página más en su diálogo" (§ 9.2). Si tiene novedades, primero las
  cuenta; la siguiente vez que hablas, abre el taller. Solo comercia tras su saludo (`unlock: flag:dlg:hola`).
  Panel a la derecha como el del altar, el campamento se ve oscurecido a la izquierda; W/S o la cruceta eligen, J/Intro
  compra, Esc/Espacio/E cierran. Arriba, el ámbar y los núcleos de guardián que llevas; cada fila con su precio (gota de
  ámbar o cristal de núcleo) o "agotado"; abajo, una placa con el texto y la respuesta a la compra.
- **Lo que vende** (`tienda.json`, todo ajustable): tres vetas que ningún altar daba (`raiz_tensa` 120,
  `eco_hondo` 150 desde LIANAS, `corazon_de_vidrio` 260 tras el primer guardián; su `where` pasa a ser `tienda`),
  **Grieta nueva** 150 · 300 · 500 (`extraSlots` +1, agotada también si las grietas llegan al tope de `vetas.json`) y
  **Piedra de corazón** 200 · 350 (pasa por `HeartStones.Collect`: si completa un corazón, sube la vida y cura).
- **Núcleos de guardián.** Cada jefe vencido (`<sala>:boss`) da uno, una sola vez (`GameState.coreBosses`). Se
  reconcilia al cargar: una partida antigua con jefes ya vencidos recibe sus núcleos.
- **Nudillos de magma** (1 núcleo por nivel, tope 4): +`damagePerLevel` (1) de daño por nivel, sumado antes de los
  multiplicadores de vetas y del remate: a un enemigo pequeño, 1 golpe más; a un guardián, `punchDamage` + 1. El
  pisotón suma lo mismo a sus golpes. Cada golpe que acierta (puñetazo o pisotón) llena `coreGainPerHit` (0,04) por nivel
  del núcleo del pecho.
- **Coraza de basalto** (1 núcleo por nivel, tope 4): un golpe de `strongHit` (2) o más quita `reductionPerLevel` (1)
  menos por nivel, nunca menos de `minDamage` (1). Se aplica después de las vetas (Corazón de vidrio). Mientras te
  recoges, el primer golpe te hace daño pero no te empuja ni te interrumpe.
- **Esquirla de memoria.** El coleccionable "FRAGMENTO" se llama así en todo lo que ve el jugador (aviso al cogerlo,
  ficha de partida del título, página de progreso del mapa).

**Decisiones tomadas (para revisar)**

1. **Claves internas sin renombrar.** `FRAGMENTO` y `GameState.fragments` mantienen el nombre: renombrarlos obligaba a
   migrar partidas, salas y scripts de diseño sin ganar nada visible. Solo cambia el texto.
2. **"Medio corazón".** La vida del gólem va en corazones enteros (no hay medios), así que "medio corazón" se lee como
   la unidad mínima de daño: un golpe fuerte (2 o más) pierde 1 por nivel y nunca baja de 1. Hoy los golpes de 2 solo
   salen con Corazón de vidrio; las zonas hondas (§ 9.5) deberían pegar 2. Si se quieren medios corazones de verdad, es
   un cambio de HUD y de vida aparte.
3. **"+1 de daño" literal.** Un nivel suma 1 a la base del golpe antes de multiplicar: dobla el puñetazo contra
   enemigos pequeños (todos tienen 1-3 golpes) y sube un 60 % el daño a los guardianes actuales (`punchDamage` 1,6). Es
   fuerte a propósito (§ 4: quien pelea llega con ventaja), pero conviene mirarlo en el equilibrio (§ 9.5).
4. **Embestida.** Hoy la embestida no hace daño a enemigos ni a jefes (solo rompe muros), así que los Nudillos no
   tienen dónde sumarse ahí; cuando haga daño, que use `ZoneGame.KnucklePunch`.
5. **Topes.** 4 niveles por objeto con 7 jefes: no se pueden completar los dos; elegir es parte del diseño.
6. **Las esquirlas siguen abriendo grietas** (`fragmentsPerSlot` 2 de `vetas.json`), como antes; § 5 proponía que las
   grietas solo se compraran. Cambiarlo quitaría grietas a partidas existentes: se deja para cuando se decida.
7. **En las pruebas sin nadie al mando** (pilotos, el pase) el taller se cierra solo a los 1,5 s, como el panel de
   poderes. Banderas de captura: `-nucleoShop <s>`, `-nucleoShopSel <n>`, `-nucleoShopBuy <s>,...`,
   `-nucleoShopBought id,...`, `-nucleoCores <n>`, `-nucleoKnuckles <n>`, `-nucleoCarapace <n>`.

**Pendiente:** ~~Tinta de glifo y Farolillo~~ (resuelto en § 13.8 y § 13.9); ~~que la lista crezca con cada petición
cumplida~~ (construido, § 13.11); efectos de compra (el amigo tallando) y su voz al vender. Lo que se hace con cada uno:
§ 13.

## 13. Decisiones por recomendación (2026-12-04)

El desarrollador pidió no dejar preguntas abiertas: en cada una se toma la opción recomendada, coherente con sus
decisiones (combate ligero estilo Hollow Knight, morir sin consecuencia, sin ayudas por ahora). Cada línea está marcada
para que la revise; cambiar cualquiera es barato (todo está en datos o sin construir).

1. **Claves internas sin renombrar** (§ 12.1): `FRAGMENTO` y `GameState.fragments` se quedan; solo cambia el texto.
   Por qué: renombrar obliga a migrar partidas sin ganar nada visible. *Decidido por recomendación 2026-12-04.*
2. **Vida en corazones enteros, sin medios** (§ 12.2): la Coraza quita 1 por nivel a los golpes de 2 o más, nunca
   menos de 1. Por qué: medios corazones cambian HUD y vida sin mejorar el combate. *Decidido por recomendación
   2026-12-04.*
3. **Qué pega 2** (§ 12.2 y § 9.5): los enemigos pequeños quitan siempre 1 en todo el mundo (lectura limpia, estilo
   Hollow Knight); **los ataques grandes de los jefes de las zonas hondas** (Capataz, Centinela, Ahogado, Sombra)
   quitan 2. Las zonas hondas se endurecen con más golpes por enemigo y mejores combinaciones, no con más daño de
   contacto. Por qué: así la Coraza tiene uso real y encaja con la decisión de jefes que castigan quedarse pegado.
   *Decidido por recomendación 2026-12-04.* **Construido** (rama `economia-13`): ver «Construido» al final de esta sección.
4. **"+1 de daño" literal de los Nudillos** (§ 12.3): se queda **en los enemigos pequeños**; **en los jefes pasa a
   multiplicar** (×1,15 por nivel, `knuckles.bossMultPerLevel`) desde la curva de vida de los jefes (roadmap 0j,
   2026-12-07; ver `design/combate/jefes-mecanicas.md`, "Vida de los jefes"). Antes: se miraba en el equilibrio por zonas. Por qué: quien pelea
   a los jefes debe notar la ventaja (§ 4). *Decidido por recomendación 2026-12-04.*
5. **Embestida sin daño** (§ 12.4): sigue rompiendo muros y no hace daño; si algún día lo hace, usa
   `ZoneGame.KnucklePunch`. Por qué: el combate ligero se apoya en puñetazo y pisotón; no hace falta un tercer golpe.
   *Decidido por recomendación 2026-12-04.*
6. **Topes 4 + 4 con 7 jefes** (§ 12.5): se quedan; no se pueden completar los dos objetos y elegir es parte del
   diseño. *Decidido por recomendación 2026-12-04.*
7. **Las esquirlas siguen abriendo grietas** (§ 12.6, `fragmentsPerSlot` 2), además de las que se compran. Por qué: no
   quita nada a partidas existentes y premia explorar. *Decidido por recomendación 2026-12-04.*
8. **Tinta de glifo** (§ 3): no es un objeto; los marcadores son gratis desde el principio (ya construido). Se quita de
   la lista del taller. *Decidido por recomendación 2026-12-04.* **Comprobado:** el taller nunca la vendió (`tienda.json`);
   una prueba lo vigila.
9. **Farolillo** (§ 3): **no se hace por ahora.** Por qué: revelar salas no visitadas es una ayuda, y la decisión vigente
   es "ayudas: no por ahora". *Decidido por recomendación 2026-12-04.*
10. **Ecos del mapa** (§ 6): sí, gratis, cuando se vuelva al mapa (no antes del orden de trabajo vigente: S7 y
    recorrido, jefes que castigan pegarse, economía). *Decidido por recomendación 2026-12-04.*
11. **La lista del taller crece con las peticiones del amigo** (§ 3): sí, con condiciones `need` sobre banderas de
    petición cumplida; 1–2 objetos por petición. *Decidido por recomendación 2026-12-04.* **Construido** (rama
    `economia-13`): ver «Construido».
12. **Ámbar al morir** (§ 2 y § 11.1): una sola lasca en el mundo; morir antes de recogerla la pierde y deja la nueva.
    Sin más castigo (sin sombra, sin perder compras). *Ya decidido por el desarrollador; construido (`AmberView.cs`).
    Sin comprobar jugando.*
13. **Huecos de veta** (§ 5): 3 al empezar + 3 comprados + 1 en un altar escondido de La Cornisa. Ese altar **no
    existe** hoy (`salas_cornisa.py` solo da TREPAR): se añade con el equilibrio. *Decidido por recomendación
    2026-12-04.*

### Construido (rama `economia-13`, 2026-12-04)

- **§ 13.3, qué pega 2.** Cada ataque grande lleva su número en el JSON de su jefe; el resto de sus peligros sigue con
  `damage` 1. El Capataz (`capataz.json`): martillazo `slamHearts` 2 y embestida `chargeHearts` 2 (ondas y escoria, 1).
  El Centinela (`centinela-jefe.json`): escudazo `bashHearts` 2 y salto `leapHearts` 2 (rayo y pilares, 1). El Ahogado
  (`ahogado.json`): emerger bajo el gigante `riseHearts` 2 (barrido de tentáculos y escupitajos, 1). La Sombra
  (`sombra.json`): puñetazo `punchHearts`, pisotón `stompHearts` y embestida `chargeHearts` 2 (ondas, orbes y pinchos,
  1). Guardianes de La Grieta y del bosque, Serpiente y enemigos pequeños siguen en 1. Regla pura:
  `Assets/Nucleo/Scripts/Gameplay/BossDamage.cs` (0 en un ataque = el `damage` del jefe); se aplica en `ForemanBoss`,
  `WardenBoss`, `DrownedBoss` y `ShadowBoss`. La Coraza convierte esos 2 en 1 desde el nivel 1. Pruebas:
  `Assets/Tests/EditMode/BossDamageTests.cs`. *Elección por recomendación, para revisar:* qué ataque cuenta como
  "grande" (los cuerpo a cuerpo del jefe; lo que se esquiva saltando o viene de lejos queda en 1). **Sin comprobar
  jugando** contra los jefes: solo pruebas y datos.
- **§ 13.8 y § 13.9.** Ni Tinta de glifo ni Farolillo están en la lista; una prueba (`ShopTests`) lo vigila.
- **§ 13.11, la lista crece con las peticiones.** Una veta nueva por petición, solo en el taller (`where: tienda`),
  con efectos que ya existen (sin código): **Luz de la piedra** (140, tras `trae-piedra`; purificación, coste 1: radio
  ×1,15 y carga ×0,85) y **Brote** (160, tras `trae-semilla`; defensa, coste 1: recogerse ×0,8 y +0,25 de núcleo al
  purificar a carga completa). Condición `need: flag:dlg:trae-*` en `tienda.json`; textos en `loc/es.json` y `en.json`;
  iconos en `ui-sprites.txt`; filas en `vetas.md` § 3.5. Pruebas: aparecen solo tras la entrega (pedir no basta) y cada
  petición de `campamento.json` añade 1–2 objetos. *Elección por recomendación, para revisar:* qué vetas, efectos y
  precios. Evidencia a zoom real: `production/qa/evidence/economia-13/` (taller sin peticiones, con la piedra, con las
  dos).
- **Sin construir, como manda § 13:** ecos del mapa (§ 13.10, al volver al mapa), el altar escondido de La Cornisa
  (§ 13.13, con el equilibrio) y el endurecimiento de las zonas hondas por golpes por enemigo (§ 13.3, con el
  equilibrio).
