# Pisotón — el golpe hacia abajo del gólem (PROPUESTA sobre una decisión)

> Estado: **la idea está decidida por el desarrollador (2026-12-02)**; dónde se consigue, números, letra nueva del DSL,
> premios de vuelta y respuesta visual y sonora son **propuesta**, pendientes de jugar.
> Origen: `design/referencias/hollow-knight-silksong.md` § 1.1 (propuesta) y § 4 "Decididas", punto 2.
> Datos propuestos: `giant-motor.json` (movimiento), `pisoton.json` (nuevo: daño y respuesta), `abilities.json`
> (llave `PISOTON`), `vetas.json` (*Peso de piedra*, veta nueva *Talón de roca*). Nada de esto existe aún en código.

**Qué es del desarrollador y qué es propuesta.** **[D]** = decidido por el desarrollador; **[P]** = propuesto aquí.

Lo decidido **[D]**, tal cual:

- Es el **golpe hacia abajo cayendo**.
- **No es un verbo de base**: se consigue como **poder** (como las lianas o las setas).
- **Cae a plomo, aplasta, rebota en enemigos y en raíces de costra.**
- Diseño de salas: el pisotón **abre caminos y premios a partir de donde se consigue**.

## 1. Overview

El **Pisotón** es un poder que se gana en el **Santuario del bosque (B8)**, junto al segundo recuerdo **[P]**. En el
aire, **abajo + golpe** hace que el gólem se recoja un instante y **caiga a plomo** a 24 m/s, sin moverse en
horizontal. Lo que pisa decide qué pasa: un enemigo, un jefe o una raíz corrupta (costra, raíces profundas, tapones,
espinas, la estera del agua turbia) recibe el golpe y **devuelve al gólem hacia arriba** (rebote de ~1,9 m, 2,3 m
manteniendo el salto); un **suelo de raíz seca** (letra nueva `p`) se rompe y el gólem sigue cayendo; el suelo normal
lo para con un golpe seco, polvo y temblor. Es la versión "piedra" del pogo de Hollow Knight: vertical, no diagonal.
Da al combate el eje vertical que hoy le falta, abre dos pasos obligatorios del bosque y premios de vuelta en La Grieta
(G3) y en el bosque (B1), y con *Peso de piedra* el pisotón que llega al suelo suelta la onda, sin duplicarla.

## 2. Player Fantasy

"Peso dos toneladas y caigo donde quiero." El gólem no planea ni da volteretas: **se deja caer** con toda su masa y el
mundo cede (la raíz se encoge bajo el pie, el enemigo se aplasta, el suelo seco revienta). El rebote no es agilidad de
acróbata: es la roca que **devuelve el golpe**. Tiene que sentirse **pesado al ver y ligero al mandar**, como el resto
del combate (`concepto.md`, decisión de combate): sale en el fotograma en que se pulsa, el rebote se encadena y se puede
golpear al subir.

MDA: **Sensation** (impacto, temblor, polvo), **Challenge** (encadenar rebotes sobre espinas o enemigos que vuelan) y
**Discovery** (los suelos que suenan huecos, los premios de vuelta). SDT: **competencia** (el rebote con salto
mantenido sube más: hay técnica) y **autonomía** (contra un jefe, golpear abajo o rebotar arriba). Pilar: **El peso
del gigante** ("te abres paso con tu tamaño y tu fuerza: saltos, golpes, romper").

## 3. Detailed Rules

### 3.1 Dónde se consigue [P]

**B8 · Santuario del bosque**, al tocar la reliquia del altar, junto a **MEMORIA_2**.

- El recuerdo del bosque (el bosque cuando estaba vivo, `bosque-hundido-m3.md` B8) enseña a su gente **bajando de raíz
  en raíz, pisando fuerte**: el poder se **recupera con la memoria** (`concepto.md`, "poderes recuperados con la
  memoria"). Texto e imagen del recuerdo: narrative-director; esto es solo la intención.
- B8 ya está preparado para una reliquia sobre el altar (`progresion-y-mapa.md`, "Poderes: reliquia y explicación":
  "Altar (G1, B8)"). Panel "NUEVO PODER" con el kit PixelUi; el control se escribe `{down} + {punch}` y el panel pone las teclas del
  teclado o mando que use el jugador: ↓ + X en el clásico, S + J en el alternativo, ↓ + X en mando (roadmap 0e).
- **Ritmo:** B8 llega a unos 15–20 min de entrar en el bosque y a unos 35–40 min de las Setas (B10): un poder a mitad
  de zona y otro al final, como los Lagos y las Ruinas.
- **Consecuencia:** B8 pasa a ser **obligatorio** (hoy MEMORIA_2 está fuera del camino más corto,
  `puzzle-del-mundo.md` § 4). El desvío es corto: B3 → puerta de glifos → B8 → B3. LEER ya es obligatorio (D1), así
  que nunca se llega a B3 sin poder abrir esa puerta.

**Por qué aquí y no en otro sitio.** Todas las opciones tocan una decisión anterior; esta es la que menos rompe y la
que más da:

| Opción | Qué rompe | Qué da | |
|---|---|---|---|
| **B8, Santuario del bosque** | "Bosque: un único poder, las Setas" (plan v2) | mitad de zona; el escarabajo ("caerle encima") ya lo anuncia; vuelta atrás en la Grieta **y** en B1–B3; recuerdo + poder | **recomendada** |
| G11, el Guardián | "La Grieta: Purificar y Lianas"; el desarrollador quitó un poder de G11 por ir demasiado rápido | combate vertical desde muy pronto | no |
| Lagos (L6 o L7) | "Dos poderes en Lagos" (serían tres) | más vuelta atrás | no: tres poderes en diez salas |
| Ruinas | "Dos poderes en Ruinas" | — | llega demasiado tarde para usarse |

Es **la pregunta abierta 1**.

### 3.2 Control

- **Abajo + golpe en el aire [D]:** teclado clásico `↓` + `X`, alternativo `S` (o flecha abajo) + `J`; mando stick o
  cruceta abajo + `X` (botón oeste). Los avisos siempre usan la asignación actual (`{down} + {punch}`).
- Se activa en el fotograma en que se pulsa golpe si en ese momento `vertical ≤ −0,5`, el gólem **no está en el suelo**
  y tiene la llave `PISOTON`. Un golpe guardado por el búfer (`punchBuffer` 0,15 s) también vale si al salir se
  cumplen las condiciones.
- **Sin la llave**, abajo + golpe en el aire es el golpe aéreo normal, como hoy.
- No se activa trepando (abajo en una liana es bajar), embistiendo, cargando, recogiéndose (`recogerse.md`), en el
  aturdimiento de un golpe ni dentro del agua honda.

### 3.3 Las fases

| Fase | Duración | Qué pasa |
|---|---|---|
| **Recogerse en el aire** | `stompWindup` 0,06 s | velocidad a 0 (se queda en el aire un instante); rodillas arriba, puños juntos sobre la cabeza |
| **Caída a plomo** | hasta tocar algo | velocidad `(0, −stompSpeed)` = 24 m/s **constante**; sin control horizontal ni giro; no se puede cancelar |
| **Contacto** | instante | se resuelve con la tabla de 3.4 |

24 m/s es más rápido que la caída normal (`maxFallSpeed` 20): desde lo alto de un salto (2,3 m) el pisotón tarda
0,06 + 0,10 = **0,16 s**, frente a 0,35 s de la caída normal. "A plomo" se ve y se nota.

### 3.4 Qué pasa al tocar (en este orden de prioridad)

Se mira lo que toca el **pie**: una caja bajo el cuerpo de `stompFootWidth` (1,1 m) por `stompFootDepth` (0,4 m).
Si toca varias cosas a la vez, gana la primera fila de la tabla.

| # | Toca | Resultado |
|---|---|---|
| 1 | **Seta viva** (`m`, con SETAS) | la seta lanza como siempre (`bounceHeight` 5,75 m); el pisotón termina |
| 2 | **Enemigo** o **jefe** (su caja de daño, expuesta) | le hace daño (3.5), **aplasta** (3.9), hitstop 0,04 s y **rebote** (3.6). Al escarabajo **desde arriba nunca le para la coraza** (como hoy) |
| 3 | **Raíz corrupta**: costra `c`, raíces profundas `D`, tapón `t`, espinas `X`, estera del agua turbia `w` | **rebote** (3.6). La raíz se encoge bajo el pie y lo devuelve; **no** se limpia ni se rompe (eso sigue siendo de PURIFICAR, CARGA o la fuente del tapón). **Las espinas no hacen daño** si las toca el pie del pisotón **[P]** (pregunta abierta 2) |
| 4 | **Suelo de raíz seca** (`p`, nuevo) | se rompe **todo el tramo conectado** de `p` y el gólem **sigue cayendo** a la misma velocidad |
| 5 | Algo que rompe un puñetazo (`k`, pared agrietada puesta como suelo) | se rompe y sigue cayendo, como en 4 |
| 6 | **Suelo** (roca, raíz dormida `r`, losa `M`, pared reforzada `F`, cualquier sólido) | aterrizaje de pisotón: polvo, temblor, recuperación `stompLandRecover` 0,10 s cancelable con salto o golpe; **no** cuenta como el aterrizaje pesado normal. Con *Peso de piedra*, la onda (3.7) |
| 7 | **Agua honda** (`~`) | el pisotón termina al entrar; mandan las reglas del agua (`lagos-turquesa.md`) |
| 8 | **Nada** (cae al vacío) | sigue cayendo; la vuelta a suelo seguro de siempre (`KillY`) |

La losa `M` de G8 **no** cede al pisotón: sigue pidiendo el golpe purificador desde arriba (está sellada por la
corrupción, no es frágil). Así ningún cerrojo existente cambia de llave.

### 3.5 Daño

- **Enemigos pequeños:** 1 golpe (como un puñetazo; `stompHits` 1). Con *Talón de roca*, 2.
- **Jefes:** `punchDamage × punchDamageMult × stompDamageMult` (1,0): lo mismo que un puñetazo, con *Nudo de raíz* y
  *Corazón de vidrio* aplicados.
- **No cuenta para el remate de *Eco del puño*** ni lo corta: es otra acción (como saltar, que tampoco la corta).
- Derrotar con el pisotón da la luz del núcleo como cualquier derrota (`recogerse.md` 3.1).

### 3.6 Rebote

- Velocidad de salida: `stompBounceSpeed` **9 m/s** (≈ 1,86 m de subida) o, si se **mantiene el salto** al tocar,
  la velocidad de salto (`JumpSpeed`, 10 m/s → 2,3 m). Recompensa la técnica sin exigirla. Los multiplicadores de
  rebote de las vetas (*Talón de roca*) se aplican a las dos.
- Tras el rebote: control aéreo normal, se puede golpear, y se puede **volver a pisotear** (cadenas sin límite).
- **No sube más que un salto.** Nunca supera los 2,3 m (2,76 con *Aliento*). Las Setas lanzan a 5,75 m: **el
  pisotón no abre lo que abren las Setas**. Uno cruza por encima (espinas, huecos con enemigos que vuelan); el otro
  sube.
- Durante `stompGrace` (0,15 s) tras el rebote, lo que se acaba de pisar no hace daño por contacto (no se cobra el
  toque del enemigo sobre el que se rebota).
- El rebote pasivo de hoy sobre el escarabajo (`stompBounce` 9, `BeetleRules.IsStomp`), al caerle encima sin
  pisotón, **se queda [P]**: es lo que enseña en B2 y B3, antes de B8, que caer encima funciona. El poder lo vuelve
  deliberado, a plomo y válido para todo. (Si el desarrollador lo ve como "verbo de base", se quita y B2–B3 enseñan a
  rodear al escarabajo; no cambia nada más.)

### 3.7 Con *Peso de piedra* (sin duplicarla)

*Peso de piedra* (B5) hace que más caídas cuenten como pesadas y suelten una onda de 2,5 m (`vetas.md`). Regla:

- El pisotón **por sí solo nunca suelta onda**: su daño es solo lo que hay **debajo del pie**.
- Con *Peso de piedra*, un pisotón que termina **en el suelo** (fila 6) después de caer **al menos
  `stompShockMinDrop` (1,5 m)** suelta la onda de la veta (`landingShock` 2,5 m, `landingShockDamage` 0,5), aunque no
  haya llegado a la velocidad del umbral. **Los rebotes (filas 2 y 3) nunca sueltan onda.**
- El coste de la veta también se aplica: `stompLandRecover × heavyLandingLock` de la veta (0,10 → 0,15 s).
- Resultado: la veta convierte el pisotón en un **golpe de área a voluntad**; el poder solo da el golpe de punta.
  Cada uno hace una cosa.

### 3.8 Caminos y premios (vocabulario de salas)

**Letra nueva del DSL [P]: `p` = suelo de raíz seca.** Una estera de raíces **muertas** (no corrupción): gris-ocre,
quebradiza, combada en el centro, con huecos por los que se ve oscuro debajo. **Nunca lila ni magenta** (no se purifica)
y distinta de la losa `M` (piedra lisa agrietada) y de la raíz dormida `r` (gruesa, con vetas ámbar). Al pisarla
andando o al caer normal **cruje** y suelta polvo, pero aguanta (pista sin texto, como el sonido hueco de las paredes
falsas). Solo el pisotón la rompe y queda rota para siempre (se guarda como un estado de sala, igual que la losa).

Reglas de colocación (para `salas_lib.py`):

- `p` es **sólido** hasta que lo rompe `PISOTON` **desde arriba** (como `M` con el golpe purificador). Desde abajo o
  de lado no se abre nada: ni el puño, ni la embestida, ni la onda de *Peso de piedra*, ni *Brasa*.
- Va siempre en **suelos** (con aire encima donde quepa el cuerpo, 2×3) y en tramos de al menos 2 de ancho.
- Toda bajada por un `p` tiene **vuelta** (lianas, setas o un paso) o lleva a algo que ya la tiene: no hay trampas.
- Con `PISOTON`, el validador trata **la cara de arriba** de `c`, `D`, `t`, `X` y `w` como un sitio desde el que se
  puede volver a saltar (2 filas hacia arriba, hasta 4 de lado) sin poder estar de pie encima de `X`. Los enemigos
  que vuelan no los modela (se comprueban jugando).
- Lint nuevo: "suelo de raíz seca sin vuelta", "suelo de raíz seca en pared o techo", "foso de espinas que solo se
  cruza con pisotón en el camino de antes de B8".

**Obligatorios en el bosque (a partir de B8):**

| Sala | Qué cambia | Por qué |
|---|---|---|
| **B3** Bóveda de raíces | el agujero de las lianas hacia B4 queda **tapado por `p`** a ras de suelo; las lianas siguen hacia arriba, a la puerta de glifos de B8 | primer uso: se ve al llegar, se sube a B8, se vuelve y se pisa. Las lianas de B4 suben a B3 (vuelta). El escarabajo tras el escalón sigue siendo la lección pasiva de "caer encima" |
| **B6** Corazón del bosque | el alimentador **A3** deja de estar tras una raíz agrietada (golpe) y pasa a un hueco **bajo un `p`** en la repisa 44–46 | segundo uso obligatorio, en el puzzle de la zona; el hueco tiene salida lateral al suelo de la sala |

**Usos de combate en el bosque (no cierran nada):** B5 (rebotar sobre el enjambre), B9 (las repisas de raíz a 2 m
sobre el escarabajo: el pisotón es la forma limpia), B10 (la jefa: rebotar sobre su lomo tras la embestida), B11 (la
polilla que cruza el arco de las setas sirve de escalón), B7 (enjambre entre copas).

**Premios de vuelta [P] (lo pedido: abre en La Grieta y en el bosque):**

| Sala | Qué hay | Premio | Cómo se llega |
|---|---|---|---|
| **G3** Pozo vertical | en el fondo del pozo, un tramo de `p` (se pisa en la primera visita: cruje y aguanta) | **veta nueva *Talón de roca*** (3.10) en una cavidad bajo el pozo; lianas de vuelta | B12 → tapón de G7 → G6 → G4 → G3; o bajando desde G5 |
| **G4** Galería de cristales | junto al descanso, entre la pared agrietada y la piedra de guardado, un tramo de `p` en el suelo (x 23–26; cruje en la primera visita); debajo, una galería baja con un lecho de espinas **largo (7 m)** que solo se cruza rebotando | **piedra de corazón** en un altar al otro lado de las espinas; lianas de vuelta desde la galería hasta el tramo roto | se ve desde la primera visita (el suelo cruje: promesa) |
| **B1** Fondo del descenso | el montículo de raíces donde se cae desde G12 tiene un tramo de `p` | ***Quietud***, que sale de B4 (`recogerse.md` 3.7) | B1 está a dos salas de B3 y en el camino al atajo B12 → G7 |

Con esto, la Grieta tiene un premio de vuelta más (G3) y una ruta mejor (G4), y el bosque uno (B1). No se crean
fragmentos nuevos (los 7 ya están repartidos, `puzzle-del-mundo.md` § 9).

**Más adelante (intención):** Lagos, medusas sobre el agua como escalones (L3, opcional); Ruinas, suelos de raíz
seca sobre criptas. Los diseña quien rehaga esas zonas.

Cambios en `puzzle-del-mundo.md` que esto pide (no hechos aquí): llave `PISOTON` (B8) en § 2; cerrojo `p` en § 3;
esfera nueva entre la 3 y la 4 en § 5; promesas de G3, G4 y B1 en § 6; fila de PISOTÓN en § 10; B8 en el camino
crítico de § 4.

### 3.9 Respuesta (lo que se ve, se oye y se nota)

| Momento | Imagen | Temblor (`stompShake…`) | Sonido (sintetizado) |
|---|---|---|---|
| Recogerse en el aire | rodillas arriba, puños juntos; el núcleo del pecho brilla un instante | — | `stomp_windup`: inspiración grave muy corta |
| Caída | estela de polvo vertical, cuerpo estirado | — | `stomp_drop`: silbido que baja de tono |
| Enemigo | el enemigo se **aplasta** (escala vertical 0,6 durante 0,08 s), chispa de golpe | 0,12 | `punch_hit` + golpe sordo grave |
| Raíz corrupta | la raíz se hunde bajo el pie y vuelve como un muelle, nube de esporas magenta | 0,10 | `stomp_bounce`: "tum" de madera húmeda, tono que sube |
| Espinas | chispas de las púas que se doblan | 0,10 | `stomp_bounce` + roce de púas |
| Suelo de raíz seca | estalla en astillas ocre y polvo; el gólem sigue cayendo | 0,35 | `stomp_break`: crujido seco largo |
| Suelo | anillo de polvo de 2 m, piedrecitas, el gólem se aplasta un poco (`landSquashHeavy`) | 0,25 | `stomp_land`: golpe grave con grava (`land_heavy` más bajo y más corto) |
| Con *Peso de piedra* | la onda de la veta, como hoy | 0,3 | el sonido de la onda de la veta |

Vibración del mando, si se añade: corta en el rebote, más larga en el suelo.

### 3.10 Veta nueva: *Talón de roca* [P]

| Id | Nombre | Estilo | Coste | Efecto | A cambio | Dónde |
|---|---|---|---|---|---|---|
| `talon_de_roca` | Talón de roca | combate | 1 | el pisotón hace ×2 de daño (`stompDamage` mul 2) | rebote ×0,85 (`stompBounceSpeed` mul 0,85: 1,86 → 1,34 m; con salto mantenido, 2,3 → 1,66 m) | **G3**, bajo el pozo (vuelta con PISOTÓN) |

Pega más fuerte y rebota menos: buena para golpear al jefe desde arriba, peor para cruzar espinas. No duplica a *Nudo
de raíz* (todo el puño, 2 grietas) ni a *Corazón de vidrio*. El catálogo pasa de 18 a 19 vetas: hay que subir el tope
de la prueba de `vetas.md` § 8, criterio 10.

## 4. Formulas

Variables (en `giant-motor.json` salvo donde se indica):

| Símbolo | Campo | Valor | Rango | Descripción |
|---|---|---|---|---|
| `t_w` | `stompWindup` | 0,06 s | 0,03 – 0,12 | parada en el aire |
| `v_s` | `stompSpeed` | 24 m/s | 20 – 30 | velocidad de caída a plomo |
| `v_b` | `stompBounceSpeed` | 9 m/s | 7 – 10 | rebote sin salto |
| `v_j` | `JumpSpeed` (derivada) | 10 m/s | — | rebote con salto: `2 × jumpHeight / timeToApex` |
| `g` | `Gravity` (derivada) | 21,7 m/s² | — | gravedad de subida: `2 × jumpHeight / timeToApex²` |
| `t_l` | `stompLandRecover` | 0,10 s | 0,05 – 0,2 | recuperación al tocar suelo (cancelable) |
| `h_min` | `stompShockMinDrop` | 1,5 m | 1 – 3 | caída mínima para la onda de *Peso de piedra* |
| `k_d` | `pisoton.json → stompDamageMult` | 0,6 (era 1,0; 2026-12-07, el pogo de las setas en B10) | 0,5 – 2 | daño a jefes, en puñetazos |

**Altura del rebote:** `h = v² / (2g)`. Sin salto: 81 / 43,4 = **1,86 m**; con salto: 100 / 43,4 = **2,30 m**; con
*Talón de roca*: (9 × 0,85)² / 43,4 = **1,35 m**.

**Tiempo de un pisotón desde altura `d`:** `T = t_w + d / v_s`. Desde 2,3 m: 0,06 + 0,096 = **0,16 s**; desde 10 m:
0,48 s (caída normal desde 10 m: `sqrt(2 × 10 / 36,9)` = 0,74 s).

**Ritmo de rebote sobre un enemigo (pogo):** subida `v_b / g` = 0,41 s + pisotón desde 1,86 m (0,06 + 0,08) = **0,55 s
por golpe** ≈ 1,8 golpes/s, frente a ~4 golpes/s del puño en el suelo.

| Contra el jefe (~63 puñetazos de vida) | Golpes/s | Daño/s (×1,6) | Tiempo solo con eso |
|---|---|---|---|
| Puño en el suelo | ~4 | 6,4 | ~16 s |
| Pisotón en cadena | ~1,8 | 2,9 | ~35 s |
| Pisotón + *Talón de roca* | ~2,0 (rebote más bajo) | 6,4 | ~16 s |

**Equilibrio.** El pisotón en cadena hace **menos de la mitad** de daño que el puño a cambio de estar en el aire (lejos
de las ondas del suelo): es un **cambio**, no una mejora. Con *Talón de roca* iguala al puño y rebota bajo: más
expuesto. Ninguna opción domina; el jefe tiene ataques al aire (ya los esquiva el salto) que castigan quedarse
rebotando.

**Onda de *Peso de piedra* con pisotón:** solo si `d ≥ h_min`. El ciclo más rápido es saltar a lo alto (0,46 s) y
pisotear (0,16 s) + recuperación (0,15 s) ≈ **0,77 s por onda**: 0,5 × 1,6 / 0,77 ≈ 1,0 daño/s de área contra el jefe,
frente a 6,4 del puño. Un extra de área, no un sustituto (como en `vetas.md` § 4.1).

**Cruce de espinas por rebote:** distancia por rebote ≈ `maxSpeed × (v_b / g + t_bajada)`, con la bajada normal desde
1,86 m (0,32 s) antes de pisotear: 6,5 × (0,41 + 0,32) ≈ **4,7 m**. Regla para salas: un foso de espinas que pida
pisotón mide de **6 a 10 m** (más de un salto, que cruza ~5 m, y como mucho dos rebotes); uno de 5 m o menos se salta
sin nada.

## 5. Edge Cases

- **Pisotón a ras de suelo** (pulsado justo antes de tocar): termina en la fila 6 con 0,10 s de recuperación
  cancelable; sin *Peso de piedra* no hace nada más. Con la veta, sin onda (< 1,5 m).
- **Encima de dos cosas a la vez** (enemigo sobre espinas): gana el enemigo (fila 2): rebote y daño, sin daño de
  espinas.
- **El enemigo muere por el pisotón:** rebota igual (el golpe ya ha tocado).
- **Enemigo no expuesto** (la raíz acechante bajo tierra, el brote cerrado): no es caja de daño; cuenta lo que haya
  debajo (suelo).
- **Polilla o enjambre en el aire:** son enemigos: rebote. Es la forma de cruzar huecos con ellos (B11).
- **Jefe:** rebote y daño. Si el jefe está en un ataque de contacto, el pisotón gana igual (el pie toca primero);
  `stompGrace` evita el toque.
- **Espinas tocadas de lado durante la caída** (el cuerpo, no el pie): hacen daño como siempre. Solo el pie rebota.
- **Espinas con *Piel de roca*:** ya no hacen daño; el rebote sigue igual.
- **Tramo de `p` debajo de otro `p`:** se rompe todo el tramo **conectado**; si hay roca en medio, solo el primero.
- **`p` con un enemigo encima:** gana el enemigo (rebote); el suelo aguanta.
- **Caída normal o embestida sobre `p`:** cruje, aguanta.
- **Pisotón al vacío:** sigue a plomo hasta `KillY`; vuelta a suelo seguro de siempre.
- **Pisotón hacia una seta gris (sin SETAS):** es suelo (fila 6).
- **Pisotón sobre la estera del agua turbia `w`:** rebota; no se abre (eso pide AGUA).
- **Pisotón sobre un nodo grande, un alimentador o una fuente de tapón:** son aire para el cuerpo; se pasa a través y
  cuenta lo de debajo. No los purifica.
- **Pisotón con *Alud* o *Raíz tensa*:** no se combinan; la embestida no se puede empezar durante la caída.
- **Remate de *Eco del puño*:** el pisotón ni suma ni corta la cadena.
- **Pisotón sobre el escarabajo de frente:** desde arriba nunca para la coraza (`BeetleRules.Deflects`).
- **Pisotón al terminar una sala** (al tocar una puerta del suelo): la puerta se cruza como en una caída normal.
- **Partida antigua sin `PISOTON` que ya pasó por B8:** la reliquia aparece en el altar de B8 (la regla de la
  reliquia: está mientras su origen esté hecho y la llave no se tenga).
- **Pasos de un solo sentido:** cada `p` tiene vuelta (3.8). B3: lianas de B4. B6: salida lateral del hueco de A3. G3 y
  B1: lianas de la cavidad.

## 6. Dependencies

| Sistema | Dirección | Contrato |
|---|---|---|
| `GiantMotor` (`Gameplay/GiantMotor.cs`) | entrada → motor | Nueva acción `GiantAction.Stomp` (parada + caída a plomo), habilidad `GiantAbilities.Stomp`, método `StompBounce(heldJump)` y `StompLand()`. Valores de `giant-motor.json`. Lógica pura: prueba EditMode. |
| `GiantController` (`Movement/GiantController.cs`) | motor → mundo | Barrido del pie durante la caída; resolución de la tabla 3.4; evento nuevo `Stomped(punto, tipo)` para sonido, polvo y temblor. Pose de recogerse en el aire. |
| `ZoneGame` | juego | Llave `PISOTON` en `GameState`; rotura de `p` guardada como estado de sala (como la losa); daño a jefes; *Peso de piedra* con `stompShockMinDrop`. |
| Enemigos (`Enemy.cs`, `BeetleRules`) | enemigo ↔ juego | Generalizar `IsStomp` a todos los enemigos cuando el gólem está en pisotón; mantener el rebote pasivo del escarabajo sin pisotón (3.6). |
| Vetas (`vetas.json`, `Vetas.cs`) | vetas → pisotón | *Peso de piedra* (3.7); *Talón de roca* nueva (`stompDamage` mul, `stompBounceSpeed` mul). |
| `abilities.json` | — | Entrada `PISOTON`: nombre "Pisotón", control y mando `{down} + {punch}` (la tecla real), acción "en el aire". |
| Salas (`tools/design/salas_lib.py`, `salas_grieta.py`, `salas_bosque.py`, `grafo.py`) | — | Letra `p`, `NEEDS["p"] = "PISOTON"` desde arriba; rebote sobre `c D t X w` con `PISOTON`; lints de 3.8; cambios de B3, B6, G3, G4, B1. |
| `puzzle-del-mundo.md` | — | Llave, cerrojo, esfera, promesas (3.8). |
| `recogerse.md` | ↔ | Derrota por pisotón da `coreGain`; *Quietud* va a B1 tras el `p`. No se puede pisotear recogiéndose ni recogerse en el aire. |
| Arte | — | Suelo de raíz seca (no magenta), aplastamiento de enemigos, polvo, astillas. Validar con art-director. |
| Audio | — | Seis sonidos sintetizados de 3.9. |

## 7. Tuning Knobs

En `Assets/Nucleo/Data/giant-motor.json` (los multiplica `ApplyTo` de las vetas):

| Campo | Valor | Rango | Tipo | Por qué |
|---|---|---|---|---|
| `stompWindup` | 0.06 | 0.03 – 0.12 | sensación | se lee la intención sin retrasar (el puño prepara 0,05) |
| `stompSpeed` | 24 | 20 – 30 | sensación | más que la caída máxima (20): "a plomo" se nota |
| `stompBounceSpeed` | 9 | 7 – 10 | sensación / curva | igual que el rebote del escarabajo de hoy (`stompBounce` 9) |
| `stompLandRecover` | 0.10 | 0.05 – 0.2 | sensación | peso visible, cancelable |
| `stompFootWidth` | 1.1 | 0.8 – 1.3 | sensación | algo menos que el cuerpo (1,3): pisa lo que tiene debajo |
| `stompFootDepth` | 0.4 | 0.2 – 0.6 | sensación | margen como `stompMargin` del escarabajo (0,45) |
| `stompGrace` | 0.15 | 0.05 – 0.3 | sensación | no cobrar el toque del que se pisa |
| `stompShockMinDrop` | 1.5 | 1 – 3 | puerta | la onda de *Peso de piedra* pide caer de verdad |

En `Assets/Nucleo/Data/pisoton.json` (nuevo; camelCase, como el resto de datos del proyecto):

| Campo | Valor | Rango | Tipo |
|---|---|---|---|
| `stompHits` | 1 | 1 – 2 | curva |
| `stompDamageMult` | 1.0 | 0.5 – 2 | curva |
| `stompHitstop` | 0.04 | 0.02 – 0.08 | sensación |
| `enemySquash` / `enemySquashTime` | 0.6 / 0.13 | 0.4 – 0.8 / 0.05 – 0.15 | sensación |
| `enemySquashFlash` (destello mientras está aplastado; un puñetazo da 0.9) | 0.3 | 0.1 – 0.9 | sensación: que el aplastamiento se lea (decisión 2026-12-03) |
| `enemySquashWiden` (parte de la altura perdida que pasa al ancho) | 0.5 | 0 – 1 | sensación |
| `anim.stompCurl` / `anim.stompLegTuck` / `anim.stompStretch` (giant-motor.json: pose propia del gólem en el pisotón, encogido y con los pies por delante) | 0.55 / 4 / 0.08 | 0 – 1 / 0 – 26 / 0 – 0.2 | sensación |
| `shakeEnemy` / `shakeRoot` / `shakeGround` / `shakeBreak` | 0.12 / 0.10 / 0.25 / 0.35 | 0 – 0.5 | sensación |
| `dustRadius` | 2.0 | 1 – 3 | sensación |
| `sounds` | `stomp_windup`, `stomp_drop`, `stomp_bounce`, `stomp_land`, `stomp_break` | — | sensación |

En `vetas.json`: *Talón de roca* (`stompDamage` mul 2, `stompBounceSpeed` mul 0,85; rangos sanos `stompDamage` 1 – 2,5
y el general del motor 0,4 – 2). Para *Peso de piedra* no cambia nada en datos (la regla de 3.7 usa los campos que ya
tiene).

## 8. Acceptance Criteria

**Lógica (pruebas EditMode, `Assets/Tests/EditMode/PisotonTests.cs`, sobre `GiantMotor` y una clase pura de
resolución de contacto; `dt` fijo, sin aleatoriedad):**

1. Sin `PISOTON`, abajo + golpe en el aire da el golpe normal (acción de puño, sin cambio de velocidad vertical).
2. Con `PISOTON`, abajo + golpe en el aire: durante 0,06 s la velocidad es (0, 0) y después (0, −24); la entrada
   horizontal no la cambia.
3. En el suelo, abajo + golpe es el golpe normal. Trepando, abajo + golpe no empieza el pisotón.
4. Contacto con enemigo: velocidad vertical +9 sin salto mantenido, +10 con él; el enemigo pierde 1 golpe; con
   *Talón de roca*, 2 golpes y +7,65.
5. Contacto con `c`, `D`, `t`, `X` o `w`: rebote, la casilla no cambia, y `X` no hace daño.
6. Contacto con `p`: el tramo conectado pasa a aire y la velocidad sigue en −24.
7. Contacto con roca: termina, recuperación de 0,10 s (0,15 con *Peso de piedra*), cancelable con salto.
8. *Peso de piedra*: onda tras caer 2 m en pisotón; sin onda tras caer 1 m; sin onda nunca en un rebote.
9. Prioridad: enemigo sobre espinas → rebota en el enemigo, sin daño.
10. Seta viva (con SETAS): lanza a la altura de la seta, no a la del rebote.
11. `giant-motor.json` y `pisoton.json` se cargan con todos los valores en su rango; `vetas.json` pasa `VetasTests`
    con *Talón de roca* (19 vetas).
12. Validador de salas (`test_salas_lib.py`): B3 con {PURIFICAR, LIANAS, LEER} no llega a B4; con PISOTON, sí. Un `p`
    sin vuelta sale en el lint.

**Juego (capturas retenidas en `production/qa/evidence/`, al zoom real, juego oculto y en silencio; `tools/qa/pase.sh`
antes de entregar):**

13. `pisoton-caida.png`: el gólem a mitad de caída a plomo con su estela.
14. `pisoton-rebote-escarabajo.png`: el escarabajo aplastado y el gólem subiendo.
    Capturado el 2026-12-03 con el piloto `pisoton-enemigo` (B2, sin invulnerabilidad; `production/qa/evidence/pisoton/`):
    `pisoton-enemigo-2.png` y `-3.png` muestran al escarabajo en blanco y achatado bajo el gólem, con la chispa en los pies;
    en `pisoton-rebote-escarabajo.png` ya ha recuperado su forma y el gólem está más arriba; `pisoton-enemigo-4.png` es su
    derrota. Al zoom real el aplastado se lee poco (dura 0,08 s, va en blanco y las hojas de primer plano lo tapan a medias),
    y la altura del rebote no se puede medir aquí: la repisa de encima corta la subida.
15. `pisoton-raiz-seca.png`: el suelo `p` de B3 antes y después (cruje y aguanta; reventado).
16. `pisoton-panel.png`: el panel "NUEVO PODER" de B8 con el kit PixelUi.

**Experiencia (prueba de juego):**

17. Sin decírselo, quien juega intenta pisar el suelo de raíz seca de B3 tras ver el poder en B8 (el crujido basta).
18. El pisotón "se siente pesado y responde": nadie dice que tarda en salir ni que se queda bloqueado al caer.
19. Contra la Guardiana, quien sabe rebotar lo usa a ratos, pero sigue golpeando en el suelo la mayor parte del tiempo
    (no hay una sola forma de ganar).
20. Nadie confunde el suelo de raíz seca con la costra ni con la losa (preguntar después qué esperaba de cada uno).

## Decisiones del desarrollador (2026-12-02)

- **Dónde:** B8, Santuario del bosque (el bosque da dos poderes: setas y pisotón).
- **Espinas:** sí, el pisotón rebota en las espinas sin daño (como el pogo).

## Preguntas abiertas (resueltas arriba; se conservan como registro)

1. **¿Dónde se consigue?** Recomiendo **B8, Santuario del bosque** (junto al segundo recuerdo, a mitad del bosque),
   pero eso hace que el bosque tenga dos poderes (dijiste "Bosque Hundido: un único poder, las Setas") y que B8 sea
   obligatorio. Cualquier otro sitio rompe otra decisión tuya (tres poderes en la Grieta o en los Lagos) o llega
   demasiado tarde (Ruinas).
2. **¿El pisotón rebota en las espinas sin daño** (como el pogo de Hollow Knight)? Da el vocabulario de salas más rico
   (fosos de espinas que se cruzan rebotando, como en G4), pero cambia lo que significan las espinas.
