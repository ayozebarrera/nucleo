# Recogerse — curarse en combate con la luz del núcleo (PROPUESTA sobre una decisión)

> Estado: **la idea está decidida por el desarrollador (2026-12-02)**; los números, las reglas finas, la interfaz, el
> sonido y la reubicación de *Savia* y *Quietud* son **propuesta** de diseño, pendientes de jugar.
> Origen: `design/referencias/hollow-knight-silksong.md` § 1.2 (propuesta) y § 4 "Decididas", punto 1.
> Datos propuestos: `Assets/Nucleo/Data/recogerse.json` (nuevo), `enemigos.json` (`coreGain` por enemigo),
> `vetas.json` (*Savia*, *Quietud*), jefes (`guardian-*.json`). Nada de esto existe aún en código.

**Qué es del desarrollador y qué es propuesta.** En todo el documento, **[D]** marca lo decidido por el desarrollador y
**[P]** lo propuesto aquí. Lo que no lleva marca es consecuencia directa de una [D] o detalle de implementación.

Lo decidido **[D]**, tal cual:

- Se puede curar en combate ("Recogerse").
- El núcleo del pecho se llena **en los altares** (al descansar queda lleno) y **al derrotar enemigos**, que se
  purifican y mueren soltando su luz hacia el gólem.
- Con el núcleo **lleno**, **mantener un botón**: el gólem se encoge (la pose del altar, más corta) y recupera
  **1 corazón**.
- Si le golpean, **se para y conserva lo no gastado**.
- *Savia* y *Quietud* se reubican.

## 1. Overview

**Recogerse** es la curación en mitad del combate. El núcleo ámbar del pecho del gólem es un depósito de luz
(`E`, de 0 a 1). Se llena del todo al descansar en un altar y poco a poco al derrotar enemigos: al morir, cada
enemigo se purifica y su luz vuela al pecho del gólem. Con el núcleo lleno y menos vida que el máximo, el jugador
**mantiene un botón** (propuesta: el de interactuar, **E / Y**) y el gólem **se encoge en el sitio** como en el
altar, con la luz saliendo por sus grietas; tras **1,0 s** recupera **1 corazón** y el núcleo queda vacío. Mientras
se recoge no se mueve ni ataca: es una apuesta de tiempo y espacio. Si un golpe le alcanza, se levanta y **conserva
la luz que aún no había gastado** (al revés que el *Bind* de Silksong, que lo pierde todo). La propia luz del pecho
hace de barra, y una pequeña gema en el HUD de PixelUi lo confirma. *Savia* pasa a llenar el núcleo al purificar y
*Quietud* pasa a acortar el recogerse.

## 2. Player Fantasy

"Soy una piedra que se cierra sobre su luz." El gólem no bebe pociones: **recoge** la energía del planeta que libera
al vencer y, cuando la tiene, se encoge un instante como en el altar y se recompone. La curación tiene que sentirse
**ganada** (cada enemigo vencido se ve volar hacia el pecho) y **arriesgada pero justa** (encogerse delante de un jefe
es una decisión; si sale mal, no se pierde todo).

Estéticas MDA a las que sirve: **Challenge** (elegir el momento entre dos avisos del jefe), **Fantasy** (la misma
imagen del descanso, en pequeño: el gigante que se recompone con la luz del mundo) y **Sensation** (la luz que llega,
el latido del núcleo lleno, el cierre de la piedra). SDT: **competencia** (leer la ventana segura) y **autonomía**
(curarse ya o guardar la luz para luego). Pilares: **El peso del gigante** (se encoge como una roca, no esquiva
curándose) y **Un mundo precioso que merece salvarse** (lo que derrotas se purifica y te devuelve luz: vencer también
es sanar el mundo).

## 3. Detailed Rules

### 3.1 El núcleo (`E`)

- `E` es un número de 0 a `coreMax` (1,0). **[P]** Un núcleo lleno vale exactamente **un** recogerse; no hay
  depósitos extra (ni vasijas al estilo de Hollow Knight). Así el núcleo lleno es un estado claro: "puedo curarme una
  vez".
- **Altar [D]:** al descansar en un altar, `E = coreMax` (a la vez que la vida se llena, como hoy). También al
  reaparecer tras morir, porque se reaparece en un altar.
- **Enemigos [D]:** al derrotar un enemigo, `E += coreGain` de su tipo (tabla 3.2), con tope `coreMax`. Solo cuenta la
  derrota (no cada golpe). Cuenta cualquier forma de derrotarlo: puño, remate de *Eco del puño*, onda de *Peso de
  piedra*, pisotón (`pisoton.md`).
- **Jefes [P]:** al pasar de fase (Guardián al 50 %, Guardiana al 66 % y al 33 %), el jefe suelta un estallido de luz:
  `E += bossPhaseGain` (0,5). Al vencerlo no hace falta (la sala se limpia y el altar está a un paso). **Pregunta
  abierta 1**: es la única fuente que no es "derrotar un enemigo" ni un altar.
- ***Savia* [P]:** con la veta puesta, una purificación a **carga completa** que limpia al menos una cosa da
  `E += purifyCoreGain` (0,5). Ver 3.7.
- **Nada más llena el núcleo.** No se llena con el tiempo, ni golpeando, ni recibiendo daño.
- La ganancia es **inmediata en la lógica**; la luz que vuela hacia el pecho (3.5) es solo presentación y llega en
  `orbFlightTime` (0,4 s). Así, cambiar de sala con luz "en vuelo" no pierde nada y las pruebas son deterministas.
- `E` **no se guarda** en la partida: se guarda en los altares, donde `E` ya es `coreMax`. Al cargar, `E = coreMax`.

### 3.2 Cuánto llena cada enemigo [P]

Regla de diseño: **una sala de combate normal ≈ un recogerse**. Los enemigos que piden más (torreta, coraza,
emboscada) dan un tercio; los ligeros, un cuarto; el enjambre, poco por bicho porque viene en grupo.

| Enemigo (`enemigos.json`) | Golpes | `coreGain` | Para llenar el núcleo | Por qué |
|---|---|---|---|---|
| `larva` (larva de costra) | 2 | 0,25 | 4 | el más común y el más fácil |
| `polilla` (polilla de esporas) | 1 | 0,25 | 4 | 1 golpe, pero hay que leer el picado |
| `brote` (brote espinoso) | 3 | 0,34 | 3 | torreta: acercarse cuesta |
| `escarabajo` (escarabajo acorazado) | 2 | 0,34 | 3 | coraza: hay que rodearlo o caerle encima |
| `raiz` (raíz acechante) | 2 | 0,34 | 3 | emboscada: hay que leer el aviso |
| `enjambre` (cada luciérnaga) | 1 | 0,10 | 10 (un nido de 5 = 0,5) | vienen cinco a la vez |
| Lagos: cangrejo / medusa / anguila (sin datos aún) | — | 0,34 / 0,25 / 0,34 | 3 / 4 / 3 | mismo criterio; se fija al crearlos |

Comprobación por sala (primera pasada, `la-grieta.md` y `bosque-hundido-m3.md`): G2 0,25 · G3 0,25 · G4 0,5 · G7 0,84
· G8 0,34 · B5 0,5 · B9 1,52 (el examen deja el núcleo lleno a las puertas de la jefa, que además tiene el descanso de
B4 a dos salas). Una zona entera da unos 2 recogerses entre altares, que es lo que se quiere: ayuda, no sustituye al
altar.

### 3.3 Recogerse: empezar

Se empieza a recogerse cuando, **en el mismo fotograma**, se cumple todo:

1. El jugador **mantiene** el botón de recogerse **[P: E en teclado, Y (botón norte) en mando]**; ver 3.6.
2. `E ≥ coreMax − 0,001` (núcleo lleno) **[D]**.
3. Vida actual `< Vmax` (`VetaLoadout.MaxHealth`). Con la vida llena no se empieza: no se gasta la luz por error.
4. El gólem está **en el suelo** (incluido el fondo del agua con AGUA) y libre: no salta, no trepa, no embiste, no
   carga, no está en el aturdimiento de un golpe (`hurtStun`) ni en un diálogo. La recuperación del puñetazo y la del
   aterrizaje se cancelan para empezar (igual que hoy las cancela un salto).
5. No hay nada con lo que interactuar al alcance (altar, puerta, amigo, reliquia): si lo hay, el botón es para eso.

Si se mantiene el botón y falta alguna condición, no pasa nada en el gólem; si lo que falta es la 2 o la 3, la gema del
HUD da un parpadeo en `Dim` (sin texto, "sin pistas"). Mantener el botón **antes** de cumplirse las condiciones
cuenta: en cuanto se cumplan (por ejemplo, al aterrizar), empieza.

### 3.4 Recogerse: las tres fases

| Fase | Duración (base) | Qué pasa | Qué se gasta |
|---|---|---|---|
| **Encogerse** | `curlTime` 0,15 s | el gólem se agacha hacia la pose del altar hasta `curlPose` (0,7 de la pose completa) | nada |
| **Recogerse** | `drainTime` 0,85 s | la luz del pecho baja y sale por las grietas del cuerpo, cada vez más fuerte | `E` baja en línea recta de `coreMax` a 0 |
| **Cerrar** | instante al final | +`healAmount` (1) corazón, hasta `Vmax`; destello ámbar desde las grietas | `E = 0` |
| **Levantarse** | `standTime` 0,15 s | vuelve a la pose normal | — |

- Total hasta curar: **1,0 s** (0,6 s con *Quietud*). Levantarse se cancela con salto, puño o embestida, como la
  recuperación del puño.
- Durante las fases de encogerse y recogerse el gólem **no se mueve** (velocidad horizontal a 0; si estaba resbalando
  con *Zancada*, frena con `decel` normal) y no puede atacar. La gravedad sigue actuando.

### 3.5 Recogerse: pararse [D] y qué se conserva

Se para en cuanto ocurre cualquiera de estas cosas:

- **Un golpe [D].** Cualquier ataque o contacto enemigo que alcance el cuerpo, **aunque no haga daño** porque el
  gólem está aún invulnerable de un golpe anterior **[P]**. También las espinas, la onda de un jefe o una semilla.
- **Soltar el botón** antes de terminar.
- **Perder el suelo** (una plataforma que se rompe, un empujón).
- Un diálogo, la pausa no (la pausa congela el reloj y se sigue al volver).

Al pararse:

- **Se conserva lo no gastado [D]:** `E` se queda donde estaba (`E = coreMax × (1 − t / drainTime)`, con `t` el
  tiempo pasado en la fase de recogerse). Lo gastado se pierde. Si se para **durante "encogerse"**, no se ha gastado
  nada: `E` sigue llena. **[P]** Así, un toque accidental del botón o un golpe nada más agacharse no cuestan luz.
- No se cura nada (el corazón llega solo al cerrar).
- Si fue un golpe: daño y retroceso normales (1,2 s de invulnerabilidad, `hurtStun`).
- Para volver a recogerse hay que **llenar otra vez** el núcleo (condición 2).

**Por qué "un golpe aunque no haga daño" [P].** La invulnerabilidad tras un golpe dura 1,2 s y recogerse 1,0 s: sin
esta regla, recibir un golpe y recogerse justo después sería una curación garantizada siempre, y el riesgo
desaparecería (es una técnica conocida de Hollow Knight). Con la regla, curarse pegado a un enemigo sigue siendo un
riesgo aunque se esté parpadeando.

**Luz ganada durante el recogerse.** Si mientras se recoge el núcleo recibe luz (un enemigo que muere por otra causa,
el cambio de fase de un jefe), se **guarda aparte** y se suma al terminar o al pararse, con tope `coreMax`.

### 3.6 Control [P]

- **Mantener E (teclado) / Y, botón norte (mando).** Es el botón de interactuar, que ya sirve para **descansar en el
  altar**: "mantener para recogerse" es el mismo gesto que descansar, en pequeño. Cerca de algo con lo que interactuar,
  el botón es para eso (condición 5); en una arena de jefe no hay nada con lo que interactuar hasta vencerlo.
- **No** se usa el botón de cargar (K / B / gatillo derecho): purificar ya es "mantén y suelta" y con el núcleo lleno
  chocarían.
- **No** se usa "mantener abajo": abajo + golpe en el aire es el pisotón (`pisoton.md`) y abajo despierta del altar.
- Alternativa si al jugar E resulta incómodo en combate: un botón propio (teclado I, mando LB). Se cambia en
  `GiantInputSources` sin tocar las reglas.
- Accesibilidad (para el futuro menú de ayudas, pregunta 7 de la referencia): opción "pulsar en vez de mantener" (un
  toque empieza; otro toque, o un golpe, lo para).

### 3.7 Reubicación de *Savia* y *Quietud* [D: se reubican; P: cómo]

Las dos vetas curaban fuera del altar; con Recogerse, tal como estaban, compiten con el sistema nuevo o quedan muertas.
Se mantienen la fantasía y el nombre, y pasan a **alimentar** Recogerse en lugar de curar por su cuenta.

| Veta | Antes | Ahora **[P]** | Coste | Dónde |
|---|---|---|---|---|
| *Savia* (`savia`) | Purificar a carga completa algo cura 1 corazón (coste 2) | **"Lo que limpias te devuelve luz":** una purificación a carga completa que limpia al menos una cosa llena **medio núcleo** (`purifyCoreGain` +0,5). No cura directamente. | **2 → 1** | **B6**, sin cambio (el Corazón del bosque da la savia) |
| *Quietud* (`quietud`) | Quieto, 1 corazón cada 4 s (coste 2) | **"Te cierras antes":** recogerse dura **×0,6** (1,0 → 0,6 s: `curlTime` 0,15 → 0,09; `drainTime` 0,85 → 0,51). Es el "Quick Focus" del gólem. | **2**, sin cambio | **B1**, bajo el suelo de raíz seca del montículo de llegada (vuelta con el pisotón; `pisoton.md` § 3.8). Sale de B4. |

Por qué así:

- ***Savia*** sigue siendo de **purificación** (su estilo) y sigue sirviendo **fuera del combate** (la purificación ya
  no se usa en combate): convierte el recorrido en luz para la próxima pelea. Baja a coste 1 porque ya no cura sola.
  **No hay bucle infinito:** lo purificado no vuelve a crecer y una purificación da como mucho 0,5.
- ***Quietud*** sigue siendo de **defensa** y conserva su imagen ("quieto como una piedra, el cuerpo se cierra"), pero
  ahora actúa **en el combate**, que es donde antes no servía (`vetas.md`, "Casi muerta"). Una ventana de 0,6 s cabe
  entre dos avisos de jefe (≥ 0,6 s); la de 1,0 s pide buscar el hueco tras un combo o el rugido del cambio de fase.
- Se mueve *Quietud* a **B1** para dar al pisotón un premio de vuelta en el bosque sin inventar un objeto nuevo; B4 ya
  tiene enemigo nuevo, descanso y la promesa de las raíces dormidas, y no pierde nada importante.

Cambios en `vetas.json`: *Savia* `cost` 1, efecto `{ "stat": "purifyCoreGain", "op": "add", "value": 0.5 }` (sale
`purifyHeal`); *Quietud* `where` "B1", efecto `{ "stat": "recogerseTime", "op": "mul", "value": 0.6 }` (sale
`regenPerSecond`). En `rules` sobran `purifyHealMinCharge` (pasa a ser la carga mínima de *Savia*, se puede renombrar a
`purifyCoreMinCharge`), `regenStillDelay` y `regenHurtDelay` (se quitan: no hay datos huérfanos). Los rangos de
`vetas.md` § 4 ganan: `purifyCoreGain` add 0,25–1; `recogerseTime` mul 0,4–1.

### 3.8 Lo que se ve: la luz del pecho como barra [P]

- **El pecho es la barra.** La intensidad del núcleo del pecho sigue a `E`:
  `brillo = lerp(coreGlowMin, 1, E / coreMax)` (con `coreGlowMin` = 0,15: nunca se apaga del todo, el gólem está vivo).
  Con el núcleo **lleno**, late despacio (periodo `coreFullPulse` 1,2 s) y suelta una mota de luz de vez en cuando: se
  lee "listo" sin mirar el HUD.
- **La luz que llega.** Al derrotar un enemigo, su cuerpo pasa del magenta a su color sano un instante (se purifica,
  **[D]**) y suelta de 1 a 3 motas ámbar (según `coreGain`) que vuelan en curva al pecho en `orbFlightTime` (0,4 s).
  Al llegar, el pecho da un pulso pequeño. El enjambre suelta una mota por luciérnaga.
- **Recogerse.** Pose del altar a medias (`curlPose` 0,7) con los mismos materiales de brillo de las grietas
  (`GlowMaterials`): las grietas se encienden a medida que el pecho se apaga (la luz "pasa" del pecho al cuerpo). Al
  cerrar, un destello ámbar desde las grietas y el pecho queda en el mínimo.
- **Parado por un golpe.** Las grietas se apagan de golpe y salta una chispa ámbar del pecho; el pecho se queda en el
  brillo de lo conservado.

### 3.9 La marca en el HUD (PixelUi) [P]

Reglas de `design/arte/ui-estilo.md`: un solo kit (`PixelUi`), rejilla 640×360, paleta del kit.

- **Dónde:** a la izquierda de los corazones, en la misma placa del HUD (`Frame.Plaque`), alineada con ellos.
- **Qué:** una **gema del núcleo** de 9×11 píxeles de juego, la misma silueta de cristal que el cursor del kit:
  contorno `Ink`, interior de piedra vacío, que **se llena de abajo arriba** en `Amber` según `E / coreMax` (redondeado
  a píxeles enteros: 9 niveles visibles).
- **Lleno:** el interior pasa a `AmberLight` y el contorno late con el mismo periodo que el pecho (1,2 s).
- **Recogerse:** la gema se vacía de arriba abajo en tiempo real.
- **No se puede:** si se mantiene el botón con la vida llena o el núcleo a medias, la gema parpadea una vez en `Dim`.
  Sin texto. No se usa `Danger` (no es peligro).
- Si el kit no tiene la gema, se **añade al kit** (`PixelUi`) y se reutiliza (regla 1); nada de `GUI.DrawTexture` con
  colores sueltos.

### 3.10 Sonido [P]

Todo sintetizado por código (preferencia del desarrollador); niveles en `audio-mix.json`.

| Evento | Nombre propuesto | Cómo suena |
|---|---|---|
| Llega una mota al pecho | `core_gain` | campanita suave, tono que sube con `E` (de una quinta a la octava) para que se "oiga" el llenado |
| El núcleo se llena | `core_full` | un latido grave (dos golpes, como un corazón de piedra) y un acorde ámbar breve |
| Encogerse + recogerse | `recogerse_loop` | roce de piedra al agacharse y un zumbido cálido que crece hasta el final |
| Cerrar (+1 corazón) | `recogerse_heal` | el acorde del tema del núcleo, cálido, corto; mismo color que el descanso del altar |
| Parado por un golpe | `recogerse_break` | crujido seco y el zumbido que cae de tono (se corta, no se desvanece) |
| No se puede | `ui_deny` o el `deep_reject` actual, muy bajo | apenas audible: confirma sin regañar |

## 4. Formulas

Variables y valores iniciales (todo en `recogerse.json` salvo donde se indica):

| Símbolo | Campo | Valor | Rango sano | Descripción |
|---|---|---|---|---|
| `E` | — (estado) | 0 – 1 | — | luz del núcleo |
| `coreMax` | `coreMax` | 1,0 | fijo | núcleo lleno = un recogerse |
| `g_i` | `enemigos.json → <tipo>.coreGain` | 0,10 – 0,34 | 0,05 – 0,5 | luz por derrota del enemigo `i` |
| `g_boss` | `bossPhaseGain` | 0,5 | 0 – 1 | luz por cambio de fase de jefe |
| `g_savia` | efecto `purifyCoreGain` de *Savia* | 0,5 | 0,25 – 1 | luz por purificación completa con *Savia* |
| `T_c` | `curlTime` | 0,15 s | 0,08 – 0,25 | encogerse (no gasta) |
| `T_d` | `drainTime` | 0,85 s | 0,4 – 1,2 | recogerse (gasta) |
| `T_s` | `standTime` | 0,15 s | 0,05 – 0,3 | levantarse (cancelable) |
| `k_q` | efecto `recogerseTime` (*Quietud*) | 0,6 | 0,4 – 1 | multiplica `T_c` y `T_d` |
| `H` | `healAmount` | 1 | 1 – 2 | corazones al cerrar |

**Ganancia:** `E' = min(coreMax, E + g)` para cada fuente `g` (enemigo, fase de jefe, *Savia*).

**Empezar:** `puede = mantener ∧ E ≥ coreMax − 0,001 ∧ vida < Vmax ∧ en_suelo ∧ libre ∧ ¬interactuable`.

**Duración hasta curar:** `T = (T_c + T_d) × k_q`. Base 1,0 s; con *Quietud* 0,6 s.

**Luz durante la fase de recogerse** (`t` desde el inicio de esa fase, `0 ≤ t ≤ T_d × k_q`):
`E(t) = coreMax × (1 − t / (T_d × k_q))`.

**Al pararse en `t`:** `E = E(t)` (antes de `T_c × k_q`, `E = coreMax`). **Al cerrar:** `vida = min(Vmax, vida + H)`,
`E = 0`, y luego `E = min(coreMax, E + luz_guardada_durante)`.

**Luz que falta tras un corte:** `ΔE = coreMax × t / (T_d × k_q)`. Ejemplo: cortado a 0,5 s de la fase de recogerse
(sin *Quietud*): `E = 1 × (1 − 0,5/0,85) = 0,41`; faltan 0,59 ≈ dos enemigos medianos (2 × 0,34).

**Derrotas para llenar desde vacío:** `n = ceil(coreMax / g_i)`: larva 4, brote 3, luciérnagas 10.

**Curaciones por combate de jefe** (sin morir, entrando con el núcleo lleno desde el altar de al lado):
`curas = floor(1 + (fases − 1) × g_boss)` en el mejor caso.

| Jefe | Fases | Luz total | Curas como mucho | Vida efectiva (5 corazones; 6 con *Corteza*) |
|---|---|---|---|---|
| Guardián de la grieta (G11) | 2 (50 %) | 1,5 | 1 (y medio núcleo de reserva para un corte) | 6 (7) |
| Guardiana del bosque (B10) | 3 (66 %, 33 %) | 2,0 | 2 | 7 (8) |

Con `g_boss` = 0 (si el desarrollador no quiere luz de los jefes): 1 cura por intento en los dos.

**Comprobación de equilibrio (dominancia y estados imposibles de matar):**

- *Ventanas:* los avisos de jefe son ≥ 0,6 s (≥ 0,5 s en fase 2) y como mucho dos ataques seguidos. 1,0 s no cabe
  entre dos ataques de un combo, sí tras el combo o en el rugido de 1,6 s del cambio de fase del Guardián
  (`phase2RoarTime`): curarse **pide leer el patrón**. Con *Quietud* (0,6 s) cabe justo entre dos avisos lentos: es
  lo que se paga con 2 grietas.
- *Sin vida infinita:* la luz solo entra por derrotas (finitas en una sala; reaparecen al **volver** a entrar), fases
  de jefe (finitas) y *Savia* (lo purificado no vuelve). Salir y entrar de una sala para "cultivar" luz es lento
  (cruzar una puerta, volver a pelear) y el núcleo tiene tope 1: no hay acumulación. Aceptable.
- *Recibir y curar en la invulnerabilidad:* cerrado por la regla de 3.5 (un golpe para aunque no haga daño).
- *Corazón de vidrio:* cada golpe quita 2 y Recogerse cura 1. Es parte de su riesgo; no se compensa.

## 5. Edge Cases

- **Vida llena:** no empieza; la gema parpadea en `Dim`. No se gasta luz.
- **Núcleo a medias:** no empieza (decisión [D]: "con el núcleo lleno"); parpadeo en `Dim`.
- **En el aire, trepando, embistiendo, cargando, en el aturdimiento de un golpe:** no empieza; si se sigue manteniendo,
  empieza al quedar libre en el suelo.
- **Golpe durante "encogerse":** se para sin gastar nada.
- **Golpe estando invulnerable:** se para igual (3.5); no hace daño.
- **Soltar a mitad:** se para y conserva lo no gastado, como con un golpe.
- **La plataforma desaparece o un empujón lo saca del suelo:** se para (perder el suelo).
- **Cambio de sala:** no puede ocurrir recogiéndose (para cruzar una puerta hay que moverse). Si un retroceso empuja
  al gólem a una puerta, el golpe ya lo ha parado antes.
- **Morir:** se reaparece en un altar con `E = coreMax`.
- **Pausa, menú de vetas, mapa:** el reloj se congela; al volver sigue donde estaba. El botón de cerrar un menú no
  llega al juego (regla del panel de poderes), así que no empieza un recogerse sin querer.
- **Cerca de un altar, una puerta, el amigo o una reliquia:** el botón es para eso; no hay recogerse.
- **Altar a mitad de recogerse:** no puede pasar (para descansar hay que pulsar el botón junto al altar, y junto al
  altar el botón es del altar).
- **Recogerse bajo el agua (con AGUA, en el fondo):** se permite; es suelo. Sin AGUA nunca se está en el agua más de
  ~1 s (LD1 de los Lagos).
- **Recogerse sobre una seta viva:** pisar la seta lanza (`bounceHeight`), así que nunca se está "en el suelo" encima
  de una seta el tiempo suficiente. Si el motor diera la seta por suelo, el lanzamiento tiene prioridad y lo para.
- **Luz que llega durante el recogerse:** se guarda y se suma al final (3.5).
- **Luz que llega con el núcleo lleno:** se pierde (tope). La mota vuela igual, el pecho no pulsa.
- **Jefe al 0 % mientras se recoge:** el cierre del combate (purificación del jefe a los 1,2 s) no interrumpe; se
  termina el recogerse con normalidad.
- **Partida antigua:** no hay nada que migrar (`E` no se guarda).
- **Prólogo y escenas guiadas:** `InputLocked` o `ScriptInput` activos: no hay recogerse.
- **Vida máxima que baja (quitar *Corteza*, poner *Brasa*):** solo en el altar, donde la vida y el núcleo ya se llenan.
- **Daño 0** (un toque que no hiere) también para el recogerse si es un ataque enemigo; las paredes y el suelo no.

## 6. Dependencies

| Sistema | Dirección | Contrato |
|---|---|---|
| `GiantMotor` (`Gameplay/GiantMotor.cs`) | Recogerse → motor | Nueva acción `GiantAction.Recogerse` (o un estado propio) que bloquea el movimiento horizontal y los ataques; las recuperaciones de puño y aterrizaje se cancelan al empezar. Lee `recogerseTime` multiplicado por las vetas. |
| `GiantController` (`Movement/GiantController.cs`) | motor → presentación | Pose con `SceneCurl` a `curlPose`; brillo de grietas con `GlowMaterials`/`SceneGlow`; nuevo evento "recogerse empezó / terminó / se cortó" para el sonido. `TakeHit` debe avisar del golpe **aunque** el gólem sea invulnerable (para 3.5). |
| `GiantInputSources` | entrada → motor | `interact` mantenido (E / botón norte); el juego decide si va a un interactuable o a recogerse. |
| Lógica del núcleo (nueva, sin `MonoBehaviour`) | — | Clase pura (p. ej. `CoreEnergy`) con `Gain(g)`, `FillToMax()`, `CanStart(...)`, `Tick(dt, held, grounded, free, hit)` → devuelve si curó. Es lo que prueban las pruebas EditMode. |
| `ZoneGame` | juego → núcleo | Al derrotar un enemigo: `Gain(coreGain)`. Al descansar o reaparecer: `FillToMax()`. Al cambiar de fase un jefe: `Gain(bossPhaseGain)`. Al purificar con *Savia*: `Gain(purifyCoreGain)`. Cura con `VetaLoadout.MaxHealth` como tope. |
| Enemigos (`World/Enemies/*.cs`, `enemigos.json`) | enemigo → juego | Campo `coreGain` por tipo. La muerte pasa de "se deshace en corrupción" (`concepto.md`, plan v2) a "se purifica y suelta luz" (decisión [D]): cambio de presentación en `DefeatTick`. |
| Jefes (`guardian-grieta.json`, `guardian-bosque.json`) | jefe → juego | Evento de cambio de fase (ya existen `phase2Health` y `phaseThresholds`). |
| Vetas (`vetas.md`, `vetas.json`, `Vetas.cs`) | vetas → núcleo | Nuevos efectos `purifyCoreGain` (add) y `recogerseTime` (mul); salen `purifyHeal` y `regenPerSecond` de las vetas (el código puede quedarse si no estorba). |
| HUD (`PixelUi`) | núcleo → HUD | Lee `E / coreMax` y el estado (lleno, recogiéndose, negado). Gema nueva en el kit. |
| Audio (`audio-mix.json`, síntesis) | eventos → audio | Seis sonidos de 3.10. |
| `pisoton.md` | — | El pisotón que derrota a un enemigo da su `coreGain` como cualquier otra derrota. B1 guarda *Quietud* tras un suelo de raíz seca. |
| `RoutePilot` / pase de QA | — | El piloto automático no necesita curarse; si se quiere probar, entrada guionizada "mantener E". |

## 7. Tuning Knobs

`Assets/Nucleo/Data/recogerse.json` (nuevo; claves en camelCase como el resto de datos del proyecto, porque
`JsonUtility` enlaza por nombre de campo; ver `vetas.md` § 7):

| Campo | Valor | Rango | Tipo | Por qué este valor |
|---|---|---|---|---|
| `coreMax` | 1.0 | fijo | curva | una cura por núcleo lleno: estado fácil de leer |
| `curlTime` | 0.15 | 0.08 – 0.25 | sensación | lo bastante para que se vea agacharse; gratis si te golpean |
| `drainTime` | 0.85 | 0.4 – 1.2 | sensación / curva | 1,0 s en total: no cabe entre dos ataques de un combo, sí tras él |
| `standTime` | 0.15 | 0.05 – 0.3 | sensación | cancelable: el gólem "parece pesado, se siente ligero" |
| `curlPose` | 0.7 | 0.4 – 1.0 | sensación | más corto que el altar (1,0): se reconoce, pero no es descansar |
| `healAmount` | 1 | 1 – 2 | curva | [D] 1 corazón |
| `bossPhaseGain` | 0 | 0 – 1 | puerta | 0 = solo la luz con la que se entra; ver pregunta abierta 1 |
| `orbFlightTime` | 0.4 | 0.2 – 0.6 | sensación | se ve volar sin retrasar la lógica |
| `coreGlowMin` | 0.15 | 0.05 – 0.3 | sensación | el pecho nunca se apaga del todo |
| `coreFullPulse` | 1.2 | 0.8 – 2.0 | sensación | latido lento y calmado |
| `interruptWhileInvulnerable` | true | bool | puerta | cierra "golpe + cura gratis" (3.5) |
| `sounds` | `core_gain`, `core_full`, `recogerse_loop`, `recogerse_heal`, `recogerse_break` | — | sensación | 3.10 |

Esquema: `{ coreMax, curlTime, drainTime, standTime, curlPose, healAmount, bossPhaseGain, orbFlightTime, coreGlowMin,
coreFullPulse, interruptWhileInvulnerable, sounds: { gain, full, loop, heal, break } }`.

En otros archivos:

- `enemigos.json → <tipo>.coreGain` (tabla 3.2; valor por defecto 0,25 si falta).
- `vetas.json`: *Savia* (`purifyCoreGain` 0,5, `cost` 1), *Quietud* (`recogerseTime` 0,6, `where` B1); `rules.purifyCoreMinCharge` 1,0.
- `audio-mix.json`: volúmenes de los seis sonidos.

## 8. Acceptance Criteria

**Lógica (pruebas EditMode, `Assets/Tests/EditMode/RecogerseTests.cs`, sobre la clase pura del núcleo; sin
aleatoriedad ni reloj real, `dt` fijo):**

1. Partida nueva y tras `FillToMax()`: `E == coreMax`.
2. `Gain` respeta el tope: con `E` = 0,9 y `Gain(0,34)`, `E == 1`.
3. Derrotar 4 larvas desde vacío llena el núcleo; 3 no.
4. Con `E` < 1 (p. ej. 0,99), mantener el botón no empieza ni cambia `E`.
5. Con la vida llena, mantener el botón no empieza ni cambia `E`.
6. En el aire, trepando, embistiendo o cargando, no empieza; al pasar a suelo libre con el botón aún mantenido, empieza.
7. Mantener 1,0 s (pasos de 1/60 s) con el núcleo lleno y vida 3/5: vida 4/5 y `E == 0`.
8. Con *Quietud* (`recogerseTime` 0,6) la cura llega a los 0,6 s y no antes.
9. Golpe a los 0,1 s (durante encogerse): no cura y `E == 1`.
10. Golpe a 0,5 s de la fase de recogerse (0,65 s en total): no cura y `E ≈ 0,412` (tolerancia 1e-3).
11. Soltar el botón en el mismo punto da el mismo resultado que el golpe del criterio 10.
12. Un golpe que llega con el gólem invulnerable también para el recogerse (con `interruptWhileInvulnerable` = true).
13. Luz ganada durante el recogerse (0,34 a mitad) se suma al terminar: tras curar, `E == 0,34`.
14. *Savia*: purificación a carga completa que limpia algo, `E` += 0,5; a carga parcial o sin limpiar nada, no cambia.
15. `recogerse.json` se carga, todos los valores están en su rango (tabla § 7) y cada enemigo de `enemigos.json` tiene
    `coreGain` en 0,05 – 0,5.
16. `vetas.json` sigue pasando `VetasTests` con los efectos nuevos (rangos de § 3.7) y ninguna veta usa ya
    `purifyHeal` ni `regenPerSecond`.

**Juego (capturas retenidas en `production/qa/evidence/`, al zoom real del juego; juego lanzado oculto y en silencio):**

17. `recogerse-hud-lleno.png`: la gema del HUD llena en `AmberLight` junto a los corazones, con el kit PixelUi, y el
    pecho del gólem brillando; comparada con la pausa (`PauseMenu.cs`).
18. `recogerse-pose.png`: el gólem a medio recogerse en G7, con las grietas encendidas.
19. `recogerse-luz.png`: motas en vuelo desde una larva derrotada hacia el pecho.
20. `recogerse-corte.png` (o secuencia): un golpe durante el recogerse; la gema queda a medias.

**Experiencia (prueba de juego, no automatizable):**

21. Contra el Guardián, un jugador que conoce el patrón encuentra al menos una ventana segura para curarse por fase
    sin *Quietud*; uno que se cura a ciegas pierde la cura más veces de las que la gana.
22. Ningún jugador de prueba siente que un corte le "robó" la cura (lo conservado se nota en la gema y en el pecho).
23. Se entiende sin texto que el pecho lleno = "puedo curarme": se pregunta a quien prueba, después, qué significaba el
    latido.

## Decisiones del desarrollador (2026-12-02)

- **Luz de los jefes:** no. Los jefes no sueltan luz al cambiar de fase: `bossPhaseGain` = 0. Contra un jefe solo cuenta la luz con la que se entra (y la de enemigos menores si los hay).

## Preguntas abiertas (resueltas arriba; se conservan como registro)

1. **¿Los jefes sueltan luz al cambiar de fase?** Propuesta: medio núcleo por cambio de fase (Guardián 1 cura + media de
   reserva; Guardiana 2 curas). Sin ella, cada intento contra un jefe tiene exactamente una cura, la que se trae del
   altar. Tu decisión decía "en los altares y al derrotar enemigos"; esto lo amplía.

(La del botón, E / Y mantenido, la he tomado yo con alternativa en 3.6; se cambia sin tocar reglas.)
