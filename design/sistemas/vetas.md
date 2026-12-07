# Vetas — mejoras equipables (PROPUESTA)

> Estado: **propuesta** (2026-12-02), pendiente de revisión del desarrollador. Nace de `design/concepto.md` §
> Decisiones tras jugar La Grieta ("Mejoras equipables… como los amuletos de Hollow Knight o los rosarios de
> Blasphemous"; "es el único sitio donde se cambian": los altares de descanso).
> Datos: `Assets/Nucleo/Data/vetas.json`. Lógica: `Assets/Nucleo/Scripts/Gameplay/Vetas.cs`.
> Pruebas: `Assets/Tests/EditMode/VetasTests.cs`.

## 1. Overview

Las **vetas** son hilos de la energía del planeta que el gigante encuentra por el mundo y se **encaja en las grietas
de su propio cuerpo**. Cada grieta es una ranura: el gigante empieza con **3 grietas** y abre más con los **fragmentos
de núcleo** (una cada 2 fragmentos) y con el último recuerdo, hasta **7**. Cada veta ocupa de 1 a 3 grietas y tiene un
efecto claro (moverse, purificar, pelear, aguantar, explorar); las más interesantes cobran algo a cambio. Solo se
cambian **descansando en un altar**: el gigante se colapsa en piedra, la luz del núcleo se escapa por sus grietas y,
en ese momento, se ve qué hay encajado en cada una. Hay **18 vetas**; 3 en la primera pasada de La Grieta y 3 más
de vuelta (D9 de `design/mapa/puzzle-del-mundo.md`: G1, B3 y B5, con Embestida o Carga).

## 2. Player Fantasy

"Este gigante es mío y lo he montado yo." Las grietas, que al principio son heridas, se convierten en el sitio donde
el gigante se hace a la medida del jugador: más ligero y rápido, una roca que aguanta, un puño de cristal que lo
rompe todo y se rompe con todo, o un vagabundo paciente al que las luciérnagas le enseñan secretos. Cada altar es un
momento tranquilo de decidir; la luz que sale por las grietas **muestra** la elección, no la cuenta.

## 3. Detailed Rules

### 3.1 Conseguir vetas

- Una veta aparece en el mundo como un **hilo de luz ámbar y verde enroscado en la roca**; se toca y pasa a la lista de
  **vetas encontradas** (`GameState.ownedVetas`). No se equipa sola.
- En los datos de sala, la sala la entrega con `"gives": ["VETA:<id>"]` (por ejemplo `VETA:latido_breve`).
  `VetaLoadout.Give(key)` la reconoce; cualquier otra llave sigue yendo a `GameState.Give`.
- Coger la misma veta dos veces no hace nada (no hay duplicados).

### 3.2 Grietas (ranuras)

- Grietas abiertas = 3 de base + 1 por cada 2 fragmentos de núcleo + grietas extra, con un tope de 7 (fórmula en § 4).
- **Grietas extra** (`GameState.extraSlots`): 1, al recuperar el **último recuerdo** (R4 Archivo: el gigante recuerda
  su cuerpo entero). Así se llega a 7 con **6 de los 7 fragmentos**: el séptimo sobra a propósito, para que el
  fragmento más escondido sea opcional de verdad.
- Las grietas no se cierran nunca (no hay forma de perder fragmentos).

### 3.3 Equipar y quitar

- Solo **descansando en un altar** (el gigante colapsado). Fuera del altar no se puede ni poner ni quitar nada: la
  lógica recibe `resting` y lo rechaza con `NotResting`.
- Se puede equipar una veta si: existe en el catálogo, se ha encontrado, no está ya puesta y su coste cabe en las
  grietas libres. Si no, se rechaza con el motivo (`Unknown`, `NotOwned`, `AlreadyEquipped`, `NotEnoughSlots`).
- Quitar una veta libera su coste al instante. No hay "sobrecarga" (a diferencia de Hollow Knight): nunca se puede
  pasar del total de grietas.
- Al levantarse del altar se aplican los cambios: el juego rehace la configuración del motor con `ApplyTo` y lee los
  `VetaModifiers`. El descanso ya cura del todo, así que la vida queda al nuevo máximo.
- Morir no quita vetas.

### 3.4 Efectos

Dos tipos, y una veta puede tener varios efectos:

- **De motor** (`mul`): multiplican un valor de `GiantMotorConfig` (`giant-motor.json`). `ApplyTo` devuelve una
  **copia**; la configuración base no se toca nunca. `purifyRadius` escala los dos radios (mínimo y máximo) y
  `punchTime` las tres fases del puñetazo.
- **De juego** (`VetaModifiers`): vida máxima, daño del puño, daño recibido, regeneración, curar al purificar,
  inmunidad a espinas, pistas de luciérnagas, mapa de secretos, aura contra la corrupción, onda al caer, combo de
  puñetazos.
- Varias vetas sobre el mismo valor se **multiplican** (`mul`) o se **suman** (`add`).

### 3.5 Catálogo

| Id | Nombre | Estilo | Coste | Efecto | A cambio | Dónde |
|---|---|---|---|---|---|---|
| `latido_breve` | Latido breve | purificación | 1 | Carga en el 60 % del tiempo; se levanta del golpe en el 60 % | — | **G5** Repisa alta (LIANAS; D8) |
| `enjambre` | Enjambre | exploración | 1 | Las luciérnagas se juntan a menos de 8 m de lo escondido | — | **G8** Grieta estrecha, junto a la losa (GD5) |
| `corteza` | Corteza | defensa | 2 | +1 corazón máximo | — | **G12** Mirador, altar al fondo (era la recompensa de G11; movida el 2026-12-07, roadmap 0ab: G11 da el ESQUIVE) |
| `manos_de_musgo` | Manos de musgo | movimiento | 1 | Trepar ×1,5; salto al final de la liana ×1,15 | — | B3 Bóveda de raíces |
| `quietud` | Quietud | defensa | 2 | Recogerse dura ×0,6 (1,0 → 0,6 s; `recogerseTime` mul 0,6) | Reubicada por Recogerse (`recogerse.md` § 3.7): ahora sirve en combate | B1 (bajo el suelo de raíz seca; vuelta con el pisotón) |
| `peso_de_piedra` | Peso de piedra | combate | 2 | Más caídas cuentan como pesadas (umbral ×0,7) y sueltan una onda de 2,5 m que daña | Bloqueo al caer ×1,5 | B5 Nido corrompido |
| `savia` | Savia | purificación | 1 | Purificar a carga completa algo llena medio núcleo (`purifyCoreGain` +0,5); no cura directamente | Reubicada por Recogerse (`recogerse.md` § 3.7) | B6 Corazón del bosque |
| `raiz_tensa` | Raíz tensa | movimiento | 2 | Recarga de embestida ×0,4; velocidad ×1,1 | — | L8 Serpiente de cristal (D8) |
| `zancada` | Zancada | movimiento | 1 | Velocidad ×1,15; aceleración ×1,3 | Frenada ×0,75 (patina) | B10 Guardiana del bosque (D8) |
| `onda_ancha` | Onda ancha | purificación | 2 | Radio de purificación ×1,35 | La onda se extiende más despacio (×1,4) | L3 Lago turquesa |
| `piel_de_roca` | Piel de roca | defensa | 2 | Las espinas no hacen daño | Velocidad ×0,9 | L7 Islotes |
| `eco_del_puno` | Eco del puño | combate | 1 | El 3.er golpe seguido que acierta es un remate: ×2 de daño y empuja (§ 3.5, "Eco del puño, especificación") | Hay que acertar tres seguidos | G12 Mirador, nicho tras la pared reforzada (EMBESTIDA, vuelta; D9) |
| `eco_hondo` | Eco hondo | exploración | 1 | El mapa marca las salas donde aún queda algo | — | R2 Calle de estatuas |
| `brasa` | Brasa | purificación | 2 | Aura de 3 m: cada 2 s se deshace la costra pequeña más cercana | −1 corazón máximo | R3 Templo |
| `corazon_de_vidrio` | Corazón de vidrio | combate | 1 | Puño ×2 de daño | Recibes ×2 de daño | R5 Forja |
| `aliento` | Aliento de la grieta | movimiento | 2 | Salto ×1,2 (2,3 → 2,76 m); control aéreo ×1,1; margen de borde ×1,5 | Más gravedad: el salto es más alto y más seco | **G1** escondite del techo, tras las raíces profundas (CARGA, vuelta; D9) |
| `alud` | Alud | movimiento | 1 | Embestida un 25 % más larga (~6,2 → ~7,7 m; era ×1,5, bajado el 2026-12-07 con el esquive nuevo) | 0,45 s sin poder parar ni girar | **B3** nicho tras la raíz reforzada (EMBESTIDA, vuelta; D9) |
| `nudo_de_raiz` | Nudo de raíz | combate | 2 | Puño ×1,5 de daño | — (caro: 2 grietas por un solo número) | **B5** nicho tras las raíces profundas del techo (CARGA, vuelta; D9) |
| `luz_de_piedra` | Luz de la piedra | purificación | 1 | Radio de purificación ×1,15; carga ×0,85 | — (suave: un poco de *Onda ancha* y de *Latido breve* sin su pega) | **Taller del amigo**, 140 de ámbar, tras cumplir su petición de la piedra (`economia-y-mejoras.md` § 13.11) |
| `brote` | Brote | defensa | 1 | Recogerse ×0,8; purificar a carga completa llena +0,25 de núcleo | — (la mitad de *Quietud* y de *Savia* a la vez, por 1 grieta) | **Taller del amigo**, 160 de ámbar, tras cumplir su petición de la semilla (§ 13.11) |
| `agua_del_manantial` | Agua del manantial | purificación | 1 | Radio de purificación ×1,1; purificar a carga completa llena +0,25 de núcleo | — (más suave que *Luz de la piedra* y *Brote* juntas) | **Taller del amigo**, 180 de ámbar, tras cumplir su petición del agua (§ 13.11; decidido por recomendación 2026-12-04) |
| `rumbo` | Rumbo | movimiento | 1 | Velocidad máxima ×1,08; margen del borde (coyote) ×1,3 | — (un poco de *Aliento* sin el salto) | **Taller del amigo**, 200 de ámbar, tras cumplir su petición de la brújula (§ 13.11; decidido por recomendación 2026-12-04) |

En La Grieta (3 grietas, 4 de coste entre las tres) ya hay que elegir: Corteza + Latido breve, Corteza + Enjambre, o
Latido breve + Enjambre con una grieta libre.

#### Vetas de vuelta (D9) y revisión del catálogo (2026-12-02)

**Por qué estas tres.** Llegan tarde (esferas 7–8: con 5–6 grietas y casi todo el catálogo en la mano), así que no
pueden ser "una más": cada una toca algo que ninguna otra toca y sirve justo para lo que queda (cruzar el mundo
entero de vuelta y los dos últimos jefes). Las tres se expresan con los efectos que ya existen (`Vetas.cs`): no
necesitan código.

- **Aliento de la grieta** (G1, CARGA). La vuelta a casa más tardía (el escondite donde el explorador encontró al
  gigante) da la veta del aire de la propia grieta. Es la única que toca el salto: `jumpHeight` ×1,2, `airControl`
  ×1,1 (0,9 → 0,99), `coyoteTime` ×1,5 (0,10 → 0,15 s). Como `timeToApex` no cambia, la gravedad sube (21,7 → 26,1
  m/s²): el salto llega más alto en el mismo tiempo y se siente **más ligero y más seco**, que es lo que pide el combate
  (esquivar ondas del jefe por arriba). **Por qué ×1,2 y no más:** 2,76 m sigue por debajo de un bloque de 3 m, así que
  desde el suelo no alcanza ninguna repisa nueva (el salto base ya salva bloques de 2 m); da margen, no caminos. Coste 2
  porque mejora a la vez el recorrido y el combate. Combina: con *Zancada* (correr y saltar más lejos), con *Peso de
  piedra* (cada salto completo acaba en onda, § 4), con *Manos de musgo* (bucle de lianas y saltos).
- **Alud** (B3, EMBESTIDA). Premio de la primera raíz reforzada que se rompe de vuelta en el bosque. La embestida es
  horizontal y sin gravedad: `ramTime` ×1,5 (0,30 → 0,45 s) la lleva de 3,9 a 5,85 m, unos dos bloques más de hueco
  cruzado en el aire. Es el eje contrario a *Raíz tensa* (que embiste **más a menudo**, `ramCooldown` ×0,4): Alud embiste
  **más lejos**; juntas, 6,4 m. A cambio, 0,45 s comprometido a 13 m/s sin poder frenar (contra un enemigo o unas
  espinas se paga). Coste 1, como las otras vetas de un solo eje de movimiento (*Zancada*, *Manos de musgo*).
- **Nudo de raíz** (B5, CARGA). La raíz profunda arrancada del techo del nido se anuda en el puño: `punchDamage` ×1,5,
  sin contrapartida, a 2 grietas. Es la versión **segura** de *Corazón de vidrio* (×2 por 1 grieta, pero recibes ×2): no
  es mejor ni peor, es otro riesgo. ×1,5 y no ×1,4 porque marca un umbral: el enemigo de 3 golpes cae en 2 (§ 4); el
  jefe pasa de ~63 golpes a ~42. Combina: con *Eco del puño* (remates de ×3), con *Corazón de vidrio* (×3: el enemigo de
  3 golpes cae en 1, el jefe en ~21, por 3 grietas y el doble de daño recibido).

**Comprobación de duplicados.** Ninguna nueva es estrictamente mejor que otra: Aliento es la única de salto; Alud y
Raíz tensa mejoran ejes distintos de la embestida; Nudo de raíz y Corazón de vidrio cambian daño por grietas o por
riesgo; Nudo (×1,5 fijo, 2 grietas) frente a Eco del puño (×1,33 de media solo si encadenas, más empuje, 1 grieta).

**Revisión del catálogo tras el cambio de combate y de poderes.** El golpe ya encadena solo (recuperación cancelable,
~4 golpes/s) y la purificación ya no se usa en mitad del combate (`concepto.md`, decisión de combate). Cambios hechos
en `vetas.json`:

| Veta | Problema | Arreglo |
|---|---|---|
| *Eco del puño* | **Muerta:** encadenar golpes ya lo hace el motor; `punchRecover` ×0,7 apenas se nota porque la recuperación se cancela. | Coste 2 → 1; se quita `punchRecover`; `punchCombo` pasa a significar **remate** (abajo). Hecho (`PunchCombo`). |
| *Latido breve* | **Casi muerta:** purificar es fuera del combate y la carga base ya es de 0,6 s; ahorrar 0,24 s no valía 2 de 3 grietas frente a *Corteza*. | Coste 2 → 1 y `slamRecover` ×0,6 (0,25 → 0,15 s): purificar es más ágil en general. |
| *Quietud* | **Casi muerta:** estar 1 s quieto y 3 s sin daño casi no pasa en un combate rápido; quedaba como curación de paseo, y a 3 grietas no compensaba frente a los altares. | Coste 3 → 2. |
| *Peso de piedra* | A cambio casi simbólico: el bloqueo al caer es 0,06 s y se cancela (×1,5 = 0,09 s). Con el umbral ×0,7 (17 → 11,9 m/s) **cada salto completo** suelta onda. | Se deja: ~0,5 golpes extra por salto no domina (§ 4). Vigilar al jugar. |
| *Corazón de vidrio* | Barata (1) y fuerte, pero con riesgo real (5 corazones = 3 golpes). | Se deja. |
| *Brasa*, *Eco hondo*, *Corazón de vidrio* | Sus salas (`R3`, `R2`, `R5`) son de antes de las Ruinas de 9 salas (D7); `puzzle-del-mundo.md` § 9 pone *Brasa* en R4 o R5. | Sin cambiar: se fijan al diseñar las Ruinas. |

Ninguna domina: no hay veta que convenga en todas las configuraciones (combate, recorrido, purificación, búsqueda). La
más cerca es *Corteza* (vida sin contrapartida), aceptable a 2 grietas. *Exploración* queda con solo 2 vetas; es
aceptable (son baratas y de primera mitad), y la veta de la Torre (por decidir) es buena candidata.

**Eco del puño, especificación (hecho: `Gameplay/PunchCombo.cs`, conectado en `ZoneGame`).** Un contador de cadena
sube con cada golpe que **acierta** a un enemigo o jefe (le quita vida). Vuelve a 0: si un golpe no acierta a ningún
enemigo (al aire, a una pared, a una semilla, o desviado por la coraza del escarabajo); si pasan más de `comboWindow`
s (0,4) entre dos golpes que aciertan, medido de fotograma de impacto a fotograma de impacto; al recibir daño; al
hacer otra acción (embestir, cargar, purificar, trepar; saltar no la corta); y al cambiar de sala. El reloj se para
durante el hitstop. Cuando el contador llega a `1 + punchComboExtra` (3 con el valor 2), ese golpe es un **remate** y
el contador vuelve a 0:

- **Jefes:** daño = `punchDamage` × `punchDamageMult` (Nudo, Vidrio) × `comboFinisherDamage` (2,0).
- **Enemigos pequeños** (cuentan golpes enteros): quitan `round(comboFinisherDamage)` = 2 golpes, y el empuje sube en
  `comboKnockback` (4 m/s) sobre su `knockbackSpeed`; los enraizados (`knockbackSpeed` 0) no se mueven.
- **Sensación:** hitstop `comboHitstop` (0,09 s, frente a 0,04 del golpe normal), temblor `comboShake` (0,2), la
  chispa grande (`hit-spark` a escala `comboSparkScale` = 2) y el sonido `comboSound` (`land_heavy`) sobre el
  `punch_hit` normal.

Todo en `vetas.json → rules`. Daño medio de una cadena: (1 + 1 + 2) / 3 = ×1,33. La ventana de 0,4 s sustituye a la
propuesta inicial (`punchBuffer` + `punchRecover` = 0,27 s contados desde el final del golpe): medida de impacto a
impacto equivale a `punchWindup` + `punchActive` + `punchRecover` + `punchBuffer` ≈ 0,38 s, redondeado a 0,4.

**Nota de equilibrio (para revisar al jugar).** Contra enemigos pequeños de 1–2 golpes el remate casi nunca llega
(mueren antes del tercero) y contra el brote (3 golpes) el tercero ya lo mataba: en la práctica el ×2 solo cuenta en
los jefes y cuando se encadenan varios enemigos seguidos. Es coherente con "hay que acertar tres seguidos", pero hace
de Eco del puño una veta casi solo de jefes.

Detalle de las vetas que necesitan reglas de juego:

- **Enjambre:** las luciérnagas de ambiente (sistema de partículas) se desvían hacia el secreto más cercano (fragmento,
  veta o pared falsa no recogidos) si está a menos de `secretHints` m; nunca atraviesan una pared para marcarlo.
- **Quietud:** cuenta solo de pie, en el suelo, sin mover ni cargar, tras `regenStillDelay` s quieto y
  `regenHurtDelay` s sin recibir daño. Acumula `regenPerSecond` × dt y suma un corazón al llegar a 1.
- **Peso de piedra:** onda al hacer un aterrizaje pesado: daña (`landingShockDamage` × un puñetazo) a enemigos y jefe
  dentro de `landingShock` m y rompe lo que rompe un puñetazo. **No** rompe paredes reforzadas (FUERZA) ni la losa de
  G8 (que pide un golpe purificador).
- **Savia:** la purificación debe tener carga ≥ `purifyHealMinCharge` y limpiar al menos una cosa.
- **Brasa:** solo costra y cristales pequeños; nunca corrupción profunda (CARGA) ni los nodos de un jefe.
- **Eco del puño:** el tercer golpe seguido que acierta es un remate (×2 de daño, empuja); especificación arriba
  ("Eco del puño, especificación").
- **Alud:** la embestida ya es horizontal y sin gravedad; solo dura más. Rompe lo mismo que la embestida normal.
- **Corazón de vidrio:** daño recibido = techo(daño × 2); un golpe de 1 corazón quita 2.

### 3.6 Pantalla del altar (boceto)

Al descansar en el altar y pulsar **E** (Y en mando) otra vez (o el botón de menú) se abre la pantalla. El gigante colapsado
ocupa la izquierda; sus grietas brillan: llenas (ámbar, con el color de la veta) o vacías (oscuras, apagadas). Las
grietas que aún no están abiertas no se dibujan: solo se ve roca.

```
+------------------------------------------------------------------------------+
|  ALTAR DE LA GALERÍA                                  Grietas  ◆◆◇  (2 de 3)  |
+--------------------------------------+---------------------------------------+
|                                      |  VETAS ENCONTRADAS                    |
|              ___                     |                                       |
|           .-'   '-.                  |  > Latido breve          ◆◆   [puesta] |
|          /  ◆   ◆  \   <- hombros    |    Enjambre              ◆     [puesta] |
|         |    \ /    |                |    Corteza               ◆◆            |
|         |  ◇  |     |   <- pecho     |    ·····                               |
|          \   / \   /                 |                                       |
|       ____'-.___.-'____              |---------------------------------------|
|      /   (  roca )     \             |  LATIDO BREVE                ◆◆        |
|  ~~~~ luz ámbar por las grietas ~~~~ |  El núcleo late más deprisa:          |
|                                      |  la carga se llena antes.             |
|                                      |  Carga ×0,6                            |
+--------------------------------------+---------------------------------------+
|  [Arriba/Abajo] elegir   [Golpe] poner / quitar   [Salto] levantarse          |
+------------------------------------------------------------------------------+
```

- ◆ grieta ocupada (el coste de la veta), ◇ grieta libre. Cada veta puesta ilumina tantas grietas como su coste, en
  el orden en que se puso.
- Si no cabe, la veta de la lista se ve apagada y, al intentarlo, las grietas libres parpadean una vez (sin texto:
  "sin pistas", `concepto.md`).
- La línea de efecto ("Carga ×0,6") sale de los datos; la descripción es la frase de `desc`.
- `[Salto]` cierra la pantalla, aplica los cambios y el gigante se levanta.
- Mando: cruceta / stick para elegir, A golpe, B salto. Teclado: flechas, golpe y salto según los controles actuales.

## 4. Formulas

Variables: `F` = fragmentos (`GameState.fragments`), `E` = grietas extra (`GameState.extraSlots`), reglas en
`vetas.json → rules`.

- Grietas: `G = min(maxSlots, baseSlots + floor(F / fragmentsPerSlot) + E)` = `min(7, 3 + floor(F/2) + E)`.
  F = 0 → 3; F = 2 → 4; F = 6, E = 1 → 7.
- Ocupadas: `U = Σ coste(v)` para cada veta puesta. Libres: `L = G − U`. Equipar `v` exige `coste(v) ≤ L`.
- Valor de motor: `x' = x_base × Π k_i` (cada efecto `mul` de las vetas puestas sobre ese valor).
- Valor de juego aditivo: `a = Σ a_i` (vida, radios, regeneración, combo); multiplicativo: `m = Π m_i`
  (daño del puño, daño recibido).
- Vida máxima efectiva: `Vmax = max(minMaxHealth, maxHealth + Σ maxHealth_i)` = `max(1, 5 + bono)`.
- Daño recibido: `d' = 0` si `d ≤ 0`; si no, `max(1, ceil(d × damageTakenMult))`.
- Quietud: `acumulado += regenPerSecond × dt` mientras se cumplen las condiciones de § 3.5; cada vez que pasa de 1,
  +1 corazón (hasta `Vmax`). Con 0,25 → un corazón cada 4 s.
- Daño de la onda de Peso de piedra: `landingShockDamage × daño_de_puñetazo` (0,5).

### 4.1 Fórmulas de las vetas de vuelta (D9)

> **2026-12-07 (roadmap 0ab):** el *dash* se llama ahora **esquive** (llave ESQUIVE, G11) y solo rompe con FUERZA (L8). *Alud* y *Raíz tensa* modifican el esquive, tengan o no FUERZA.
>
> **2026-12-07 (roadmap 0o): la embestida es ahora un *dash*** de 26 m/s × 0,26 s con 0,06 s de frenada final
> (`ramTail`, hasta `ramEndSpeed` 8 m/s): ~6,2 m sin vetas. Con la fórmula nueva
> `D = v·(T − tail) + ½(v + ramEndSpeed)·tail` (v = ramSpeed·k_speed, T = ramTime·k_time) Alud da ~9,6 m y Alud + Raíz
> tensa ~10,5 m. **Pendiente de revisar** si Alud (×1,5) sigue teniendo sentido con el *dash* nuevo o baja a ×1,25;
> la tabla de abajo es la del valor anterior.

**Distancia de embestida** `D = ramSpeed × k_speed × ramTime × k_time` (la embestida va a velocidad fija, sin gravedad).

| Símbolo | Tipo | Rango | Descripción |
|---|---|---|---|
| ramSpeed | float | 13 m/s | velocidad base (`giant-motor.json`) |
| k_speed | float | 1 – 1,1 | producto de `ramSpeed` de las vetas (Raíz tensa 1,1) |
| ramTime | float | 0,3 s | duración base |
| k_time | float | 1 – 1,5 | producto de `ramTime` (Alud 1,5) |
| D | float | 3,9 – 6,44 m | distancia recorrida |

Acotada por el catálogo: mínimo 3,9 m (sin vetas), máximo 6,44 m (Alud + Raíz tensa). Ejemplo: solo Alud,
13 × 0,3 × 1,5 = 5,85 m.

**Salto** `H = jumpHeight × k_h`; `g = 2H / timeToApex²`; `v0 = 2H / timeToApex` (como `GiantMotorConfig.Gravity` y
`JumpSpeed`).

| Símbolo | Tipo | Rango | Descripción |
|---|---|---|---|
| jumpHeight | float | 2,3 m | altura base |
| k_h | float | 1 – 1,2 | Aliento 1,2 |
| timeToApex | float | 0,46 s | tiempo hasta lo alto (no cambia) |
| H, g, v0 | float | 2,3 – 2,76 m; 21,7 – 26,1 m/s²; 10,0 – 12,0 m/s | altura, gravedad y velocidad de salida |

Ejemplo con Aliento: H = 2,76 m, g = 2 × 2,76 / 0,2116 = 26,1 m/s², v0 = 12,0 m/s. H queda por debajo de 3 m (un
bloque de 3 no se salva desde el suelo); si se sube `k_h` por encima de ~1,3 eso deja de cumplirse.

**Caída mínima para un aterrizaje pesado** `h_min = v_th² / (2 × g × fallGravityMult)`, con
`v_th = heavyLandingSpeed × k_land`; si `v_th > maxFallSpeed` (20) no hay aterrizaje pesado nunca.

| Símbolo | Tipo | Rango | Descripción |
|---|---|---|---|
| heavyLandingSpeed | float | 17 m/s | umbral base |
| k_land | float | 0,7 – 1 | Peso de piedra 0,7 |
| g | float | 21,7 – 26,1 m/s² | gravedad de subida (fórmula anterior) |
| fallGravityMult | float | 1,7 | multiplicador al caer |
| h_min | float | 1,6 – 3,9 m | altura desde la que una caída es pesada |

| Vetas | v_th | g × 1,7 | h_min | ¿Salto completo = pesado? |
|---|---|---|---|---|
| ninguna | 17 | 36,9 | 3,92 m | no (2,3 m) |
| Peso de piedra | 11,9 | 36,9 | 1,92 m | sí (2,3 m) |
| Aliento | 17 | 44,4 | 3,25 m | no (2,76 m) |
| Peso + Aliento | 11,9 | 44,4 | 1,59 m | sí (2,76 m) |

Con Peso de piedra cada salto completo suelta onda: unos 0,5 golpes de daño cada ~0,9 s, frente a ~4 golpes/s del
puño; un extra mientras se esquiva, no un sustituto.

**Golpes para derribar un enemigo pequeño** `n = ceil(hits / punchDamageMult)` (propuesta de cómo `ZoneGame` aplique
el multiplicador a los enemigos de `enemigos.json`, que tienen `hits` enteros).

| Símbolo | Tipo | Rango | Descripción |
|---|---|---|---|
| hits | int | 1 – 3 | golpes base del enemigo |
| punchDamageMult | float | 1 – 3 | producto de Nudo (1,5) y Corazón de vidrio (2) |
| n | int | 1 – 3 | golpes necesarios (mínimo 1) |

| hits | ×1 | ×1,5 (Nudo) | ×2 (Vidrio) | ×3 (los dos) |
|---|---|---|---|---|
| 1 | 1 | 1 | 1 | 1 |
| 2 | 2 | 2 | 1 | 1 |
| 3 | 3 | 2 | 2 | 1 |

Jefes: golpes ≈ vida / (1,6 × punchDamageMult): ~63 sin vetas, ~42 con Nudo, ~32 con Vidrio, ~21 con los dos.

Rango sano de cada efecto (lo comprueba `VetaCatalog.Validate` y las pruebas):

| Efecto | Op | Rango |
|---|---|---|
| cualquier valor del motor | mul | 0,4 – 2 |
| maxHealth | add | −2 – 2 |
| punchDamage | mul | 0,5 – 2,5 |
| damageTaken | mul | 0,5 – 2 |
| regenPerSecond | add | 0,02 – 0,5 |
| purifyHeal | add | 1 – 2 |
| secretHints | add | 2 – 16 m |
| corruptionAura | add | 1 – 6 m |
| landingShock | add | 1 – 5 m |
| punchCombo | add | 1 – 3 |
| thornsImmune, mapSecrets | add | 1 (marca) |

## 5. Edge Cases

- **Grietas llenas:** equipar se rechaza (`NotEnoughSlots`) y nada cambia.
- **Veta no encontrada / id desconocido:** se rechaza (`NotOwned` / `Unknown`).
- **Poner dos veces la misma:** se rechaza (`AlreadyEquipped`); no se puede tener dos copias.
- **Fuera del altar:** poner o quitar se rechaza (`NotResting`).
- **Partida guardada rota o catálogo cambiado** (una veta borrada, un coste que sube): al cargar, `Sanitize()` quita
  ids desconocidos, no encontrados o repetidos y, si el coste ya no cabe, quita las últimas puestas hasta que quepa.
- **Partida antigua sin vetas:** las listas llegan vacías (o nulas, y `VetaLoadout` las crea); grietas = 3 + fragmentos/2.
- **Vida al quitar Corteza o poner Brasa:** el máximo baja; la vida actual se recorta al nuevo máximo. Como el
  descanso cura del todo, en la práctica se sale del altar con la vida llena.
- **Brasa con poca vida máxima:** el máximo nunca baja de 1 (`minMaxHealth`).
- **Corazón de vidrio + Corteza:** se combinan sin más (6 corazones, cada golpe quita 2).
- **Daño 0** (un toque que no hiere) sigue siendo 0 con Corazón de vidrio.
- **Savia con la vida llena:** no hace nada (no sube del máximo).
- **Quietud durante un jefe:** funciona si se cumplen las condiciones; quedarse quieto delante del jefe ya es el riesgo.
- **Ninguna veta abre camino:** ninguna sustituye a una llave. Piel de roca deja cruzar espinas, pero las espinas solo
  protegen recompensas opcionales o repasos, nunca una llave (revisar al diseñar salas nuevas); Peso de piedra y
  Brasa no rompen lo que pide FUERZA, CARGA o un golpe purificador.
- **Vetas sin habilidad:** Raíz tensa sin ESQUIVE o Manos de musgo sin LIANAS se pueden poner, pero no hacen nada visible;
  se encuentran después de su habilidad (B3 y B10 están tras LIANAS y FUERZA), así que no debería pasar.
- **Enjambre en una sala sin secretos o ya vaciada:** las luciérnagas vuelan como siempre.
- **Vetas de alcance (Aliento, Alud) y caminos:** llegan en las esferas 7–8 (`puzzle-del-mundo.md` § 5); después solo
  quedan cerrojos de CARGA (raíces que tapan) y de LANZAR (nodos que no se purifican sin la llave), que no dependen de
  saltar más ni de cruzar huecos más anchos. Regla para quien diseñe las Ruinas: **ningún paso posterior a R1 se
  cierra solo con un hueco de 4,3–6,5 m o una repisa de 2,8 m**; si hace falta cerrar algo, con raíces o nodos.
  Comprobar con `tools/design/grafo.py` al construir las Ruinas.
- **Alud contra una pared o un enemigo:** la embestida termina igual que hoy al chocar; contra un enemigo, el
  contacto hace daño como siempre (por eso el tramo largo es el riesgo).
- **Eco del puño, golpe que alcanza a varios:** cuenta como un solo golpe acertado; si es remate, todos los alcanzados
  reciben el ×2. Un golpe que solo da a una pared o a una semilla corta la cadena.

## 6. Dependencies

- `GameState` (`ZoneModel.cs`): `ownedVetas`, `equippedVetas`, `extraSlots`, `fragments`, `maxHealth`, guardado JSON.
- `GiantMotorConfig` / `GiantMotor` (`GiantMotor.cs`): `ApplyTo` produce la configuración; el motor guarda la suya
  como `readonly`, así que **el juego crea un motor nuevo al salir del altar** (conservando posición y velocidad).
  Eco del puño necesita el contador de remate (§ 3.5, "Vetas de vuelta").
- `ZoneGame` (descanso en altares, HUD de corazones, daño de espinas y enemigos, purificación, jefe): lee
  `VetaModifiers` y usa `VetaLoadout.MaxHealth` en vez de `state.maxHealth` para el HUD y para curar.
- Datos de salas (`grieta.json`, `tools/design/salas_grieta.py`): entradas `VETA:<id>` en `gives` de G5, G8, G11,
  G12 (`eco_del_puno`) y G1 (`aliento`, en `gifts`, ya cambiado del marcador `escondite`). Bosque (`salas_bosque.py`,
  rediseño M3): falta añadir `VETA:alud` al nicho de B3 y `VETA:nudo_de_raiz` al nicho del techo de B5.
- Partículas (luciérnagas) para Enjambre; mapa / pantalla de progreso para Eco hondo y para listar vetas.
- Pantalla del altar (UI nueva; § 3.6).

## 7. Tuning Knobs

En `Assets/Nucleo/Data/vetas.json`:

- `rules.baseSlots` (3), `rules.fragmentsPerSlot` (2), `rules.maxSlots` (7): ritmo de grietas.
- `rules.minCost` / `rules.maxCost` (1–3): costes permitidos.
- `rules.minMaxHealth` (1): suelo de la vida máxima.
- `rules.purifyCoreMinCharge` (1,0): carga mínima para que Savia llene el núcleo.
- `rules.auraInterval` (2 s): pulso de Brasa.
- `rules.landingShockDamage` (0,5): daño de la onda de Peso de piedra, en puñetazos.
- Por veta: `cost`, `where` y cada efecto (`stat`, `op`, `value`), dentro de los rangos de § 4.

Esquema de `vetas.json`: `{ rules: VetaRules, vetas: [ { id, name, desc, style, cost, where, effects: [ { stat, op,
value } ] } ] }`. Las claves van en camelCase porque `JsonUtility` enlaza por nombre de campo, igual que
`giant-motor.json`.

## 8. Acceptance Criteria

1. Una partida nueva tiene 3 grietas; con 2 fragmentos, 4; con 6 fragmentos y el último recuerdo, 7; nunca más de 7.
2. Con las grietas llenas, equipar otra veta se rechaza y la lista de puestas no cambia.
3. No se puede equipar una veta no encontrada, desconocida o ya puesta.
4. Fuera del altar no se puede poner ni quitar ninguna veta.
5. Quitar una veta libera exactamente su coste.
6. `ApplyTo` devuelve una copia con los valores multiplicados y deja la configuración base idéntica.
7. Dos vetas sobre el mismo valor se multiplican.
8. Corteza da 6 corazones de máximo; Brasa, 4; el máximo nunca baja de 1.
9. Con Corazón de vidrio un golpe de 1 corazón quita 2 y el puño hace el doble de daño.
10. `vetas.json` se carga (hoy 18 vetas, el tope de la prueba; la veta de la Torre obligará a subirlo), todos los ids son únicos, cada estilo tiene al menos una veta, hay exactamente 3 en La
    Grieta y todos los efectos están dentro de rango; con todas las vetas a la vez, ningún valor del motor llega a 0.
11. Una partida guardada con vetas se carga igual; una partida antigua sin vetas se carga con las listas vacías.
12. (Juego, con captura en `production/qa/evidence/`) En un altar se abre la pantalla de § 3.6, se pone Latido breve y
    al levantarse la carga es visiblemente más rápida; las grietas del gigante colapsado brillan según lo puesto.

Los criterios 1–11 están cubiertos por `VetasTests.cs`; el 12 necesita la integración en `ZoneGame` y la pantalla.

## Decisiones (2026-12-02)

Fragmentos abren grietas: sí. Sobrecarga: no. La grieta extra sigue con el último recuerdo (sin respuesta distinta).
D9 (vetas de vuelta): Aliento de la grieta (G1), Alud (B3), Nudo de raíz (B5); revisión: Eco del puño, Latido breve y
Quietud bajan de coste (tabla de § 3.5).

## Preguntas que se hicieron

1. Los fragmentos abren grietas en vez de dar vida o carga directamente (la pregunta 4 de `progresion-y-mapa.md`):
   la vida y la carga pasan a ser vetas. ¿De acuerdo?
2. ¿La grieta extra en el último recuerdo, o prefieres que la den los jefes?
3. ¿Sin sobrecarga (como aquí) o con una sobrecarga al estilo Hollow Knight (pasar de las grietas a cambio de recibir
   el doble de daño)?


## Reubicación por Recogerse (2026-12-02)

*Savia* y *Quietud* ya no curan por su cuenta: alimentan Recogerse (`design/sistemas/recogerse.md` § 3.7).
Efectos nuevos y rangos: `purifyCoreGain` add 0,25–1 (*Savia*, coste 2 → 1) y `recogerseTime` mul 0,4–1 (*Quietud*,
de B4 a B1). Salen los efectos `purifyHeal` y `regenPerSecond` y las reglas `purifyHealMinCharge` (ahora
`purifyCoreMinCharge`), `regenStillDelay` y `regenHurtDelay`. Las reglas de § 3.5 y las fórmulas de Quietud y Savia
de más arriba quedan como registro de la versión anterior.
