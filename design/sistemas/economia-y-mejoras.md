# Economía, comprador y mejoras del gigante (propuesta)

> **Estado:** fase 1 (ámbar) y fase 2 (el taller del amigo, núcleos de guardián, esquirlas de memoria) construidas; ver
> § 12. Marcadores y ecos del mapa (§ 6) y el equilibrio por zonas (§ 9.5) siguen pendientes.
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
| **Tinta de glifo** | Marcadores de mapa con forma (§ 6) | Gratis: la primera vez que hablas con él |
| **Farolillo** | Revela en el mapa las salas vecinas por las que aún no has pasado | 120 |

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

## 10. Preguntas para el desarrollador

1. ¿Al morir se recupera el ámbar entero (propuesta), o solo una parte?
2. ¿"FRAGMENTO" de hoy pasa a ser "esquirla de memoria"?
3. ¿Mejoras de puño y piedra a elegir (propuesta), o fijas por jefe?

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

**Pendiente:** Tinta de glifo y Farolillo (§ 3, van con el mapa, § 6); que la lista crezca con cada petición cumplida
(ya admite condiciones `need`); efectos de compra (el amigo tallando) y su voz al vender.
