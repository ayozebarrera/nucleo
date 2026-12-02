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
en ese momento, se ve qué hay encajado en cada una. Hay **15 vetas**; 3 en La Grieta.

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
| `latido_breve` | Latido breve | purificación | 2 | Carga en el 60 % del tiempo | — | **G4** Galería de cristales, tras la pared agrietada |
| `enjambre` | Enjambre | exploración | 1 | Las luciérnagas se juntan a menos de 8 m de lo escondido | — | **G8** Grieta estrecha, junto a la losa (GD5) |
| `corteza` | Corteza | defensa | 2 | +1 corazón máximo | — | **G11** Guardián de la grieta (recompensa, junto a FUERZA) |
| `manos_de_musgo` | Manos de musgo | movimiento | 1 | Trepar ×1,5; salto al final de la liana ×1,15 | — | B3 Bóveda de raíces |
| `quietud` | Quietud | defensa | 3 | Quieto, 1 corazón cada 4 s | Cara y lenta: no sirve en mitad de una pelea | B4 Árbol hueco |
| `peso_de_piedra` | Peso de piedra | combate | 2 | Más caídas cuentan como pesadas (umbral ×0,7) y sueltan una onda de 2,5 m que daña | Bloqueo al caer ×1,5 | B5 Nido corrompido |
| `savia` | Savia | purificación | 2 | Purificar a carga completa algo cura 1 corazón | — | B6 Corazón del bosque |
| `raiz_tensa` | Raíz tensa | movimiento | 2 | Recarga de embestida ×0,4; velocidad ×1,1 | — | L8 Serpiente de cristal (D8) |
| `zancada` | Zancada | movimiento | 1 | Velocidad ×1,15; aceleración ×1,3 | Frenada ×0,75 (patina) | B10 Guardiana del bosque (D8) |
| `onda_ancha` | Onda ancha | purificación | 2 | Radio de purificación ×1,35 | La onda se extiende más despacio (×1,4) | L3 Lago turquesa |
| `piel_de_roca` | Piel de roca | defensa | 2 | Las espinas no hacen daño | Velocidad ×0,9 | L7 Islotes |
| `eco_del_puno` | Eco del puño | combate | 2 | Hasta 2 golpes más encadenados; recuperación ×0,7 | Cadena larga = más tiempo comprometido | G12 Mirador, nicho tras la pared reforzada (EMBESTIDA, vuelta; D9) |
| `eco_hondo` | Eco hondo | exploración | 1 | El mapa marca las salas donde aún queda algo | — | R2 Calle de estatuas |
| `brasa` | Brasa | purificación | 2 | Aura de 3 m: cada 2 s se deshace la costra pequeña más cercana | −1 corazón máximo | R3 Templo |
| `corazon_de_vidrio` | Corazón de vidrio | combate | 1 | Puño ×2 de daño | Recibes ×2 de daño | R5 Forja |

En La Grieta (3 grietas, 5 de coste entre las tres) ya hay que elegir: Latido breve + Enjambre, o Corteza + Enjambre,
o Latido breve solo con una grieta libre.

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
- **Eco del puño:** pulsar golpe durante la recuperación de un golpe que **acertó** encadena otro; el último de la
  cadena empuja. *Necesita cambios en `GiantMotor` (hoy no hay combos).*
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
- **Vetas sin habilidad:** Raíz tensa sin FUERZA o Manos de musgo sin LIANAS se pueden poner, pero no hacen nada visible;
  se encuentran después de su habilidad (B3 y B10 están tras LIANAS y FUERZA), así que no debería pasar.
- **Enjambre en una sala sin secretos o ya vaciada:** las luciérnagas vuelan como siempre.

## 6. Dependencies

- `GameState` (`ZoneModel.cs`): `ownedVetas`, `equippedVetas`, `extraSlots`, `fragments`, `maxHealth`, guardado JSON.
- `GiantMotorConfig` / `GiantMotor` (`GiantMotor.cs`): `ApplyTo` produce la configuración; el motor guarda la suya
  como `readonly`, así que **el juego crea un motor nuevo al salir del altar** (conservando posición y velocidad).
  Eco del puño necesita combos en el motor.
- `ZoneGame` (descanso en altares, HUD de corazones, daño de espinas y enemigos, purificación, jefe): lee
  `VetaModifiers` y usa `VetaLoadout.MaxHealth` en vez de `state.maxHealth` para el HUD y para curar.
- Datos de salas (`grieta.json`, `tools/design/salas_grieta.py`): entradas `VETA:<id>` en `gives` de G4, G8 y G11.
- Partículas (luciérnagas) para Enjambre; mapa / pantalla de progreso para Eco hondo y para listar vetas.
- Pantalla del altar (UI nueva; § 3.6).

## 7. Tuning Knobs

En `Assets/Nucleo/Data/vetas.json`:

- `rules.baseSlots` (3), `rules.fragmentsPerSlot` (2), `rules.maxSlots` (7): ritmo de grietas.
- `rules.minCost` / `rules.maxCost` (1–3): costes permitidos.
- `rules.minMaxHealth` (1): suelo de la vida máxima.
- `rules.purifyHealMinCharge` (1,0): carga mínima para que Savia cure.
- `rules.regenStillDelay` (1 s) y `rules.regenHurtDelay` (3 s): cuándo empieza Quietud.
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
10. `vetas.json` se carga, todos los ids son únicos, cada estilo tiene al menos una veta, hay exactamente 3 en La
    Grieta y todos los efectos están dentro de rango; con todas las vetas a la vez, ningún valor del motor llega a 0.
11. Una partida guardada con vetas se carga igual; una partida antigua sin vetas se carga con las listas vacías.
12. (Juego, con captura en `production/qa/evidence/`) En un altar se abre la pantalla de § 3.6, se pone Latido breve y
    al levantarse la carga es visiblemente más rápida; las grietas del gigante colapsado brillan según lo puesto.

Los criterios 1–11 están cubiertos por `VetasTests.cs`; el 12 necesita la integración en `ZoneGame` y la pantalla.

## Decisiones (2026-12-02)

Fragmentos abren grietas: sí. Sobrecarga: no. La grieta extra sigue con el último recuerdo (sin respuesta distinta).

## Preguntas que se hicieron

1. Los fragmentos abren grietas en vez de dar vida o carga directamente (la pregunta 4 de `progresion-y-mapa.md`):
   la vida y la carga pasan a ser vetas. ¿De acuerdo?
2. ¿La grieta extra en el último recuerdo, o prefieres que la den los jefes?
3. ¿Sin sobrecarga (como aquí) o con una sobrecarga al estilo Hollow Knight (pasar de las grietas a cambio de recibir
   el doble de daño)?
