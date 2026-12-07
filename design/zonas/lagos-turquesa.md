# Lagos Turquesa (L1–L10): especificación del hito M4 (propuesta, 2026-12-02)

> Estado (2026-12-04): **construida** en `tools/design/salas_lagos.py` (12 salas). Lo construido manda; las diferencias
> con esta propuesta están en "Construido (2026-12-04)", justo debajo de las decisiones. Mismo DSL y validador
> (`tools/design/salas_lib.py`). Grafo del juego, catálogo de cerrojos y esferas: `design/mapa/puzzle-del-mundo.md`
> (D1–D10 aprobadas; este documento añade las aristas de los Lagos allí). Decisiones de combate y de ritmo de poderes:
> `design/concepto.md`. Reglas de arte: `design/arte/nivel-de-estilo.md`. Vetas: `design/sistemas/vetas.md`.
> La Grieta: `design/zonas/la-grieta.md` (G10 Lago oscuro se especifica aquí, porque se construye con los Lagos).

## Decisiones (aprobadas por el desarrollador el 2026-12-02)

LD1–LD10: el desarrollador las revisó una a una y eligió la opción recomendada en todas. LD11 (letras del DSL) es técnica y queda como está. La tabla conserva la alternativa como registro.

| # | Pregunta | Recomendado | Alternativa |
|---|---|---|---|
| LD1 | ¿Qué pasa si el gigante cae al agua **antes** del Manantial? | **El agua fría le apaga el núcleo:** se hunde como una piedra, las grietas del cuerpo se oscurecen y en ~1 s el agua lo devuelve al último suelo firme que pisó, **sin daño**. Se aprende en L1 en una cala sin peligro. El agua honda es así un cerrojo que se ve (se ve el fondo, las puertas sumergidas) y no hace falta otra marca. | Se hunde y anda por el fondo, pero no puede subir: más "de piedra", pero cada poza sería una posible trampa (paredes de más de 2 m) y el agua dejaría de cerrar nada. |
| LD2 | ¿Cómo se mueve en el agua con AGUA? | **Anda por el fondo y el agua lo aligera** (§ "El poder del Agua"): sin respiración (es de piedra), se hunde despacio, **mantener el salto = subir**, soltarlo = bajar; en la superficie, un salto normal lo saca (2 m). Puño y Embestida igual que en tierra. Es lo más simple que sigue sintiéndose ligero (`concepto.md`, combate: "parecer pesado, sentirse ligero"). | Nado libre en ocho direcciones (tipo Ori): más código y animación, y el gólem deja de parecer de piedra. |
| LD3 | ¿Cómo se abre el agua turbia (G2, B9, la cuenca de L4)? | **Es una estera de raíces sobre el agua** (como ya la pinta el juego, `CorruptRoots.Water`): con AGUA, purificarla (desde arriba **o desde abajo**) la retrae y queda agua limpia. Primer uso, sin peligro, en L4 nada más coger el poder. Ya coincide con `ZoneGame.CanCleanse('w')`. | Se abre sola al tener AGUA: no se enseña nada y la vuelta a G2 y B9 pierde su gesto. |
| LD4 | ¿Corrientes de un solo sentido? | **Dos fuerzas:** *suave* (2 m/s, se nada en contra despacio) y *fuerte* (6 m/s, no se puede nadar en contra). **Toda corriente fuerte va junto a una columna tranquila** por la que se vuelve. Así no hay pasos de un solo sentido en el agua. | Corrientes fuertes de un solo sentido con la vuelta por otra sala: más sorpresa, más riesgo de trampa. |
| LD5 | ¿Algo que pida Setas **y** Agua a la vez? | **La seta sumergida:** una seta en el fondo (≤ 4 m bajo la superficie) lanza al gigante como si estuviera en la superficie: sale disparado hasta 5 m por encima del agua. Cierra L7 → L8 (la repisa de la puerta del jefe) y se usa en L10. Es la combinación que solo existe en los Lagos. | Solo corrientes hacia arriba: las Setas dejarían de usarse tras el Manantial. |
| LD6 | ¿Atajo de vuelta tras la Serpiente? | **Pared de cristal reforzada (`F`) entre L5 y el fondo inundado de L8.** Desde L5 se ve, a través del cristal, la silueta de la serpiente moviéndose al otro lado (anticipo del jefe); con la Embestida se rompe desde L8. Deja las Ruinas a 3 salas del lago grande (L8 → L5 → L3) y, por G10, a 6 del campamento. | Sin atajo: de las Ruinas a casa por L7 → L6 → L5 → L3 (una sala más y la subida de L6). |
| LD7 | ¿Promesas de Carga o Lanzar dentro de los Lagos? | **Ninguna.** Los Lagos ya dan dos poderes y abren dos vueltas (G10, B9); las vueltas tardías (Carga, Lanzar) están en la Grieta, el bosque y las Ruinas (`puzzle-del-mundo.md` § 6). No se pone corrupción sin propósito. | Una raíz profunda (CARGA) en L3 y un nodo alto (LANZAR) en la bóveda: haría falta premio nuevo (no quedan fragmentos ni vetas libres). |
| LD8 | Descansos. | **Tres:** L1 (llegada, tras el examen de B11), L6 (santuario) y L7 (en la repisa de la puerta del jefe: descanso a una sala de la arena). Ninguno en L4 (el poder es su momento, como G6). | Añadir L4: cuatro descansos en diez salas (más que en el bosque). |
| LD9 | ¿Qué abre la Cascada muerta (L2)? | **Presa de costra en lo alto:** la corrupción embalsó el río y mató la cascada. Purificarla abre el paso al cauce (→ L3) y **la cascada vuelve a caer** por la garganta (cambio visible, sonido de agua). Repaso de PURIFICAR con propósito. | Sin presa: la garganta es solo una subida con setas. |
| LD10 | Fases de la Serpiente. | **Dos** (cambio al 50 %), como la jefa del bosque en espíritu: sin nodos ni aturdimientos, avisos ≥ 0,6 s (≥ 0,5 s en fase 2), como mucho dos ataques seguidos. | Tres fases (66/33 %): más largo; el combate ya dura 60–90 s. |
| LD11 | Letras nuevas del DSL. | `~` agua honda (limpia); `^` `<` `>` corriente fuerte (dentro del agua); `{` corriente suave (dirección en la nota de la sala); `y` anguila de las pozas, `u` medusa de luz, `z` cangrejo de cristal. Una seta `m` con agua encima es una **seta sumergida** (el validador lo deduce). | Otras letras; da igual mientras no choquen con las de `salas_lib.py`. |

## Construido (2026-12-04)

Fuente: `tools/design/salas_lagos.py`, `Assets/Nucleo/Data/serpiente.json`, `production/qa/revision.md`,
`production/qa/recorrido-mundo.md`. Donde esto choca con el resto del documento, manda esto.

**Salas (12):** L11 Remanso (descanso), L1, L2, L3, L4, L5, L6, L7, L12 Antesala (descanso), L8, L10 y L13 Galería
ahogada. **L9 no existe**: la puerta 3 de L5 da a L13 (L5 ↔ M6 de Aguas muertas, 96×10, una anguila y un cangrejo).
L3 y L4 están volteadas respecto a los bocetos. L4 mide 40×48; L6 40×27; L8 56×30; L10 40×20.

**Descansos:** en salas propias (decisión 2026-12-03): L11 (entre B11 y L1, en vez de L1), L6 (santuario) y L12 (entre
la repisa de L7 y L8, en vez de en la repisa). LD8 queda así.

**Poderes y mundo C:** L8 da **FUERZA** (la "EMBESTIDA" de este documento) y su compuerta lleva a R1. La pared de
cristal L5 ↔ L8 (LD6) **ya no existe** (la Serpiente vive pasada L12): L5 no tiene atajo a L8. L6 tiene **raíces
profundas** (CARGA, que da El Capataz en Los Hornos) al fondo, hacia L7, y L3 un nodo alto hacia F8 (Hornos). LD7 ("ni
Carga ni Lanzar en los Lagos") ya no se cumple del todo.

**Enemigos, dónde están hoy:**

| Sala | Anguilas (`y`) | Otros |
|---|---|---|
| L5 | una a ras del fondo al pie de la roca de la cámara alta (col. 23, fila 24); otra en el techo del pasillo (col. 44, fila 1) | cangrejo en el fondo (col. 46) |
| L7 | una en la cueva bajo el islote grande, guardando *Piel de roca* (col. 28, fila 21); otra baja junto a la pared derecha (col. 45, fila 25), a 7 columnas de la seta sumergida (col. 52), fuera de su columna de lanzamiento | 3 medusas, 2 cangrejos |
| L13 | una en el suelo (col. 56) | cangrejo (col. 82) |

Son las posiciones del script hoy; dónde estaban antes de moverlas no se ha comprobado leyendo. Cumplen la regla de la
zona (ninguna anguila en la vertical de una seta sumergida). Sin comprobar jugando: pegar a los enemigos nuevos.

**Seta sumergida (LD5):** el lanzamiento **conserva su velocidad hasta salir del agua** (antes el agua lo frenaba y el
tope quedaba unos 5 m sobre el fondo, sin salir). Comprobado en juego en L7 y L8 (pies en y=15). **Decisión del
desarrollador (2026-12-04, mañana): se queda así.** Es la única subida a la repisa del jefe en L7.

**L8, arena (rediseño 2026-12-07, roadmap 0w):** 56×30; orillas bajas (1 m sobre el agua) hasta x 10 y desde x 46;
**sin setas en el agua** (el agua es de la serpiente). Una escalera de islotes a distancia de salto, simétrica: primer
escalón a 3 m (x 13–16 y 40–43), segundo a 5 m (x 19–22 y 34–37) y la corona a 7 m en el centro (x 26–30); huecos de
2–3 m con agua abierta entre ellos. Quien cae al agua nada a una orilla, sale de un salto y vuelve a subir. El lint
exige que cada islote se alcance sin setas y que no quede ninguna en el agua. (Antes: dos islotes a 5 m, x 20–26 y
32–38, con una seta sumergida al pie de cada uno.) **`wakeDistance` 20**
(`serpiente.json`), solo en horizontal: despierta al acercarse al borde de la orilla (antes 13 m, y no despertaba).

**La Serpiente implementada** no es la del boceto de "Movimientos": salto, barrido y escupitajo, descanso aturdido de
1,5 s tras cada ataque (solo entonces se le pega, en la cabeza), `punchDamage` 2,4 (~42 puñetazos) y dos fases (50 %).
Ver `docs/enemigos.md`. Piloto (`production/qa/jefes.md`): 136–146 s, más que los 60–90 s de este documento; se gana
entera desde la orilla, sin subir a los islotes. Sin comprobar jugando a mano.

**Recorrido en juego** (`production/qa/recorrido-mundo.md`): las 12 salas se cruzaron con el piloto. Arreglado de
paso: la puerta de glifos del suelo de L3 (hacia L10) no se leía estando encima.

**Aspecto (arte-lagos, 2026-12-04):** la zona dejó de parecer el bosque o las Ruinas. Caverna lacustre en azul de agua
honda y turquesa, con la luz subiendo del agua y de las setas; estalagmitas, estalactitas mojadas y arcos de roca en la
niebla (`proc:spire`, `proc:hang`, `proc:arch`); juncos, algas y nenúfares (`water.lilies`) en vez de helechos y
flores; agua más legible. Detalle y valores en `design/arte/luz-zonas.md`; capturas en
`production/qa/evidence/arte-lagos/`.

**De día bajo tierra (lagos-dia, 2026-12-04, idea del desarrollador):** la bóveda de cristal turquesa de "Identidad y
ritmo" ya se ve: cúmulos de cristal con luz propia en el techo de cada sala y en la bóveda del fondo, haces que bajan de
ellos y una luz tan clara como la del Bosque; se viene de zonas oscuras y de pronto hay mucha luz. Sustituye a la luz
desde abajo de arte-lagos. Detalle en `design/arte/luz-zonas.md` § "Lagos: de día bajo tierra"; capturas en
`production/qa/evidence/lagos-dia/`.

## Identidad y ritmo

Lagos y corrientes bajo una bóveda de cristal turquesa. Es la zona del **agua que no se puede tocar y luego sí**: la
primera mitad (L1–L4) se juega **bordeando el agua con las Setas** (se ve el fondo, las puertas sumergidas, la puerta
de glifos bajo el lago, y no se puede bajar); el Manantial (L4) da el **AGUA** y la segunda mitad (L5–L8) se juega
**dentro**. El jefe, la Serpiente de cristal, es la guardiana del manantial, cristalizada por dentro (`concepto.md`);
se la ve huir en L4, pasar tras el cristal en L5 y se la pelea en L8, que da la **EMBESTIDA** y abre las Ruinas.

Tres enemigos nuevos, de uno en uno: **cangrejo de cristal** (L1, orillas), **medusa de luz** (L3, sobre el agua),
**anguila de las pozas** (L5, bajo el agua). Se combinan en L7.

**Tiempo estimado:** 50–60 min en la primera pasada; +15–20 min lo opcional (L9, L10, y G10 en La Grieta).

## Qué tiene el jugador

Al bajar por el túnel de B11: **PURIFICAR, LIANAS, LEER y SETAS** (y el estado CORAZÓN, que solo cambia el bosque).
Vetas posibles: las 3 de la Grieta y las del bosque (*Manos de musgo*, *Quietud*, *Peso de piedra*, *Savia*,
*Zancada*). Fragmentos: de 1 a 4 (5 grietas como mucho). En los Lagos se gana **AGUA** (L4) y, al final, **EMBESTIDA**
(L8). Nada más. Todo lo demás que se vea es promesa.

Vocabulario de la zona:

- **Setas** sobre el agua: rebotes entre islotes y repisas, con caída al agua (sin daño, vuelta a la orilla, LD1).
- **Purificar** costra (la presa de L2) y la **estera de raíces** del agua turbia (con AGUA, LD3).
- **Lianas** en paredes de cristal y en la cueva de L10.
- **Leer**: la puerta de glifos **bajo el agua** de L3 (se ve desde el principio; se alcanza con AGUA).
- **Agua**: bucear, subir manteniendo el salto, corrientes, setas sumergidas.
- **Embestida**: solo al final (compuerta de L8 y atajo a L5); su zona de uso es Ruinas (D7).

### Qué enseña, prueba y premia cada sala

| Sala | Propósito | Enseña / prueba | Enemigo | Promesa | Premio |
|---|---|---|---|---|---|
| L1 Orilla | llegada · enseñar · descanso | la regla del agua (cala sin peligro); primer rebote sobre agua | **cangrejo** (presentación) | el agua honda | descanso |
| L2 Cascada muerta | probar (setas en vertical) | cadena de setas + lianas; purificar la presa | cangrejo con terreno | — | la cascada vuelve |
| L3 Lago turquesa | cruce · probar (setas sobre agua) | rebotes entre islotes; medusas en los arcos | **medusa** (presentación) | puerta de glifos sumergida (L10), boca de G10, bajada a L5 | *Onda ancha* (opcional) |
| L4 Manantial | enseñar (poder) | purificar el nodo; purificar la estera; bucear; primera corriente | ninguno | — | **AGUA** |
| L5 Fondo del lago | enseñar (anguila) · cruce | moverse bajo el agua; anguila | **anguila** (presentación) + cangrejo en el fondo | pared de cristal con la serpiente detrás (EMBESTIDA) | — |
| L6 Santuario del lago | narrativa · descanso | calma; corriente fuerte con columna tranquila | ninguno | — | **MEMORIA_3**, descanso |
| L7 Islotes | probar (examen) | los tres enemigos; setas + agua; seta sumergida | los tres | — | *Piel de roca* (AGUA); descanso |
| L8 Serpiente de cristal | jefe · poder | esquivar en tierra y en agua, castigar | la Serpiente | compuerta reforzada (la abre su premio) | **EMBESTIDA**, *Raíz tensa* |
| L9 Corriente | atajo | ascensor de corriente fuerte | 1 anguila | — | atajo Lagos ↔ bosque (B9) |
| L10 Cueva de ecos | premiar (secreto) | oscuridad; seguir la luz de las medusas | medusas | — | **fragmento 6** |
| G10 Lago oscuro | premiar · atajo | bucear a oscuras; vuelta a casa | polillas sobre el agua | — | **fragmento 5**, atajo Lagos ↔ Grieta |

## El poder del Agua

### Fantasía

El gigante es de piedra: en el agua fría de los lagos su núcleo se apaga. El Manantial le mete en las grietas el agua
viva de la fuente: desde entonces, bajo el agua, sus grietas brillan turquesa además de ámbar, anda por el fondo y el
agua lo aligera. **Nunca nada como un pez**: camina, se impulsa y flota un poco. Parece pesado; se siente ligero.

### Reglas (propuesta; los números van a datos, `Assets/Nucleo/Data/giant-motor.json` o un `agua.json`, nunca en código)

| Situación | Regla | Valor propuesto |
|---|---|---|
| Sin AGUA, tocar agua honda (`~`) | se hunde, el núcleo se apaga y vuelve al último suelo firme pisado; **sin daño** | hundirse 0,6 s; vuelta total ~1 s |
| Agua turbia (`w`) | estera de raíces sólida (se pisa); con AGUA, purificarla desde arriba o desde abajo la retrae y queda `~` | radio de purificación normal |
| Con AGUA, en el agua | anda por el fondo; velocidad horizontal reducida | 6,5 → 4,5 m/s (×0,7) |
| Hundirse | gravedad reducida y tope de caída | gravedad ×0,3; tope 3 m/s |
| Subir | **mantener salto** = subir; soltar = vuelve a hundirse despacio | 3,5 m/s, alcanza la velocidad en 0,1 s |
| Superficie | mantener salto deja la cabeza fuera (flota); **pulsar salto** en la superficie = salto normal | 2,3 m: repisas ≤ 2 m sobre el agua |
| Respiración | ninguna (es de piedra). El agua nunca hace daño. | — |
| Puño | igual que en tierra (rápido, encadena) | sin cambios |
| Embestida | igual que en tierra, también bajo el agua (rompe `F` sumergidas) | 3,9 m |
| Corriente suave (`{`) | empuja; se nada en contra despacio | 2 m/s |
| Corriente fuerte (`^` `<` `>`) | arrastra; no se nada en contra; se sale de lado. Siempre con una columna tranquila al lado (LD4) | 6 m/s |
| Seta sumergida | lanza como si estuviera en la superficie: hasta 5 m sobre el agua | profundidad de la seta ≤ 4 m |
| Daño de enemigos y retroceso bajo el agua | igual (1,2 s de invulnerabilidad) | sin cambios |

Lo que se ve: bajo el agua, el gigante deja una estela de burbujas al moverse, las grietas laten turquesa, el sonido
se amortigua (filtro grave) y la luz de la bóveda baja en rayos. Al salir, gotas y el sonido vuelve de golpe.

**Pendiente de jugar:** la sensación de subir manteniendo el salto solo se puede juzgar jugando; si se siente lenta,
subir 3,5 m/s antes que tocar la gravedad.

### Modelo del validador (para `salas_lib.py`)

- Sin AGUA: `~` no es suelo ni camino (una caída que acaba en `~` no cuenta como alcance; el juego devuelve al último
  suelo). Con AGUA: `~` se recorre como una liana en todas direcciones; desde la fila de superficie, salto de 2 filas.
- `w`: sólido; con AGUA y alcanzable por arriba o por abajo, pasa a `~` (mismo modelo que `c` con PURIFICAR).
- `^` `<` `>`: con AGUA solo se avanza en la dirección de la corriente (y de lado para salir). `{`: como `~`.
- Seta `m` con `~` encima: desde ella, alcance hasta 5 filas por encima de la superficie.
- Lint nuevo: "corriente fuerte sin columna tranquila al lado"; "agua honda en el camino sin AGUA" (con las llaves de
  antes del Manantial, ningún paso del camino crítico cruza `~`).

## Mapa esquemático

```
                  (B9)                         (B11)
                    :  poza turbia                |  túnel
                  [L9]  corriente               [L1] orilla · descanso
                    :                             |  ~ cala (aprender)  m
  (G2)            [L5]~~~F~~~(L8)                [L2] cascada muerta · c presa · m m m
    :  turbia     ~ |                             |
  [G10]~~~~~~~~~~[L3] lago turquesa  m m m m ~~~~~'
                 m/ | \L
              [L4]  |  [L10] cueva de ecos
           manantial ~
                    |
                  [L6] santuario · descanso
                    ^  corriente + columna tranquila
                  [L7] islotes · descanso ---m~--- [L8] Serpiente ===F=== (R1)

  ~  AGUA        m  SETAS        c  costra        L  puerta de glifos
  F  EMBESTIDA   ^  corriente fuerte (con columna tranquila)
```

Coordenadas de mapa: a fijar al construir. Los Lagos quedan bajo el bosque (filas de mapa 11–16), entre B9/B11 por
arriba y las Ruinas por abajo a la derecha; G10 baja desde G2 por la izquierda hasta el borde izquierdo de L3. L8 se
coloca bajo el extremo derecho de L5 para que la pared de cristal de LD6 sea común a las dos.

## Orden de juego

1. **Llegada.** B11 → L1: descanso; la cala enseña que el agua devuelve a la orilla; la seta cruza; el **cangrejo**.
2. **La garganta.** L2: subida con setas y lianas junto a la cascada seca; la presa de costra arriba; la cascada vuelve
   a caer. Por el cauce, a L3 desde lo alto: se ve todo el lago, sus puertas sumergidas y la puerta de glifos del fondo.
3. **El lago por encima.** L3: de islote en islote con setas, las **medusas** en los arcos; por la pared izquierda, con
   setas, a L4. Opcional: *Onda ancha* en una repisa alta.
4. **El Manantial.** L4: una seta al peñasco; purificar el nodo del manantial → **AGUA**. La serpiente huye por el
   túnel del fondo. Purificar la estera de la cuenca, bucear, la primera corriente (suave) lleva a L3 por abajo.
5. **Dentro.** L3 → (bajo el agua) L5: la **anguila**; la silueta de la serpiente tras el cristal. L5 → L6 Santuario:
   **MEMORIA_3**, descanso. La corriente fuerte sube a L7.
6. **Examen.** L7: los tres enemigos, setas y agua; *Piel de roca* en la cueva bajo el islote grande; la seta sumergida
   lanza a la repisa de la puerta del jefe (descanso).
7. **La Serpiente.** L8 → **EMBESTIDA**, *Raíz tensa*. Primer uso: la compuerta reforzada → **R1**. Y la pared de
   cristal del fondo → L5 (atajo).
8. **Vueltas con AGUA (opcionales, desde L5 en adelante):** L3 → puerta de glifos → L10 (fragmento 6); L3 → G10 → G2
   (fragmento 5, el campamento); L5 → L9 → B9 (atajo al bosque).

## Salas

Bocetos: 1 casilla = 1 m, fila 0 arriba; recordatorio de alcances del validador: salto 2 filas y hasta 4–5 de hueco;
seta 5 filas; caída libre; cuerpo 2×3. Las filas exactas se fijan al construir y validar.

### L1 · Orilla — 46×24 · llegada · enseñar (agua, cangrejo) · descanso

- **Propósito:** llegar a los Lagos, descansar y aprender la regla del agua sin peligro. Primer plano de la zona: la
  bóveda de cristal turquesa, el agua clara en la que se ve el fondo, el reflejo de la luz en el techo.
- **Geometría:** se entra arriba a la izquierda (puerta 1, desde la salida de B11). El túnel baja en **escalones de
  2 m** hasta la orilla (se vuelve a subir saltando: no hace falta nada para volver a B11). En la orilla, el **descanso**
  (x ≈ 14). Luego una **cala de agua honda de 8 m** de ancho (no se salta) con la superficie 1 m bajo la orilla. Al
  borde, una **seta** lanza a un arco de roca 5 m más arriba que pasa sobre la cala; desde el arco se baja a la otra
  orilla. Quien salte al agua se hunde, se le apaga el núcleo y vuelve a la orilla (LD1): es el sitio para probarlo.
- **Enemigo:** 1 **cangrejo de cristal** en la orilla lejana (x 36–42), lejos de donde se cae desde el arco (x 33–34) y
  de la puerta 2.
- **Promesa:** el agua misma (honda, clara, con el fondo a la vista).
- **Con AGUA:** se puede bucear en la cala (no hay nada: es la cala de aprender). **Con Embestida / Carga / Lanzar:**
  nada.

```
 fila 4   1....                                         túnel desde B11
 fila 8   ###....                                       escalones de 2 m
 fila 12  #######....          =========                arco de roca (5 m sobre la orilla)
 fila 16  ##########..S......m.         .....z......2   S descanso; m seta; z cangrejo → L2
 fila 17  ###################  ~~~~~~~~ ##############
 fila 21                       ~~~~~~~~                 cala honda (sin AGUA: vuelve a la orilla)
```

### L2 · Cascada muerta — 30×40 · probar (setas en vertical) · repaso de purificar

- **Propósito:** usar las Setas de verdad en vertical, con lianas, junto a una cascada seca; y un cambio visible del
  mundo al purificar la presa (LD9).
- **Geometría:** se entra abajo a la izquierda (desde L1). El fondo es la **poza seca** de la cascada (cristales y raíces
  muertas, sin espinas ni agua). Subida en zigzag por las paredes de la garganta:
  1. seta del suelo → repisa a 5 m (rebote recto);
  2. lianas de 6 m a una repisa ancha con un escalón de 2 m (el **cangrejo**);
  3. seta en el borde de la repisa → repisa al otro lado 5 m más arriba, con una aguja de cristal en medio que un salto
     normal golpea (como el tramo 3 de B11);
  4. seta → el cauce de arriba.
  Arriba, el cauce está cortado por una **presa de costra** (`c`, suelo a techo). Purificarla la retrae hacia su
  grieta; el agua del lago vuelve a correr y cae por el centro de la garganta (cascada viva, sin colisión). El cauce
  sigue a la izquierda hasta la puerta 2, alta en L3.
- **Caídas:** a una repisa inferior o a la poza seca; la seta del suelo vuelve a empezar. Nunca agua bajo un rebote.
- **Enemigo:** 1 cangrejo en la repisa ancha (paso 2), lejos del final de las lianas (que se llegue arriba de pie).
- **Con AGUA / Embestida / Carga / Lanzar:** nada.

```
 fila 3   2.......ccc.....        cauce → L3; c presa de costra
 fila 6   ########...m====        seta (paso 4)
 fila 11        ====   ^          repisa alta; ^ aguja de cristal
 fila 15     m=====  ^            seta en el borde (paso 3)
 fila 20   =====..z..==v          repisa ancha con escalón; z cangrejo; v lianas (paso 2)
 fila 26               v
 fila 32   ====        v====      repisa a 5 m
 fila 37   1....m.................poza seca (sin espinas)
```

### L3 · Lago turquesa — 72×36 · cruce · probar (setas sobre agua) · enseñar (medusa) · promesas

- **Propósito:** el centro de la zona. En la primera visita se cruza **por encima** del agua con setas; desde lo alto
  se ve todo lo que queda abajo (es la sala que promete la segunda mitad). Con AGUA se vuelve y se baja.
- **Geometría:** se entra arriba a la derecha (puerta 1, el cauce de L2; la cascada viva cae al lago a su lado). Una
  bajada por repisas lleva a la orilla derecha. El lago ocupa casi todo el suelo (agua de la fila 20 a la 33). Cuatro
  islotes hacia la izquierda; **cada paso entre islotes pide una seta** (un islote 5 m más alto, o un hueco ≤ 4 m con
  una aguja de cristal en medio). En la orilla izquierda, una cadena de dos setas sube por la pared a la **puerta 2,
  arriba a la izquierda → L4**.
- **Bajo el agua (se ve desde arriba):** a la izquierda, la boca oscura de un canal (→ **G10**); en el centro del fondo,
  una **puerta de glifos** (`L`, → **L10**); abajo a la derecha, la bajada a **L5**; en la pared izquierda, la boca del
  túnel del Manantial (→ L4, por donde se vuelve con AGUA).
- **Enemigos:** 2 **medusas de luz** sobre los huecos entre los islotes 2–3 y 3–4: suben y bajan despacio (periodo ~3 s);
  el arco del rebote cruza su franja solo en la mitad del ciclo: se espera en el islote. Nunca sobre el punto de
  aterrizaje de un islote.
- **Premio opcional:** en el islote 2, una segunda seta en un saliente lanza a una repisa alta de cristal con la veta
  ***Onda ancha*** (sin llave). Caer de ahí es caer al agua (vuelta al islote 2, sin daño).
- **Con AGUA:** todo el fondo: L5, L10 (con LEER, ya se tiene), G10, el túnel a L4. **Con Embestida / Carga / Lanzar:**
  nada.

```
 fila 4   2..                                              ..........1   2 → L4 (setas)   1 ← L2 (cascada)
 fila 9   ==m                        ====K                    ====       K Onda ancha (repisa alta)
 fila 14  ==m          ===m       ===m  ^       ====m            ===     islotes con setas; ^ agujas
 fila 19  ====  ===m  ~~u~~~~~~~~~u~~~~~~~~~~~~~~~~~~~~~~~~~~ ======   u medusas sobre los huecos
 fila 26  <G10~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
 fila 33  ####~~~~~~~~~~~~~~~~~~~~~LLL~~~~~~~~~~~~~~~~~~~~~vvvv####   LLL glifos → L10   vvvv → L5
```

### L4 · Manantial — 40×30 · enseñar (poder: AGUA)

- **Propósito:** el momento del poder y, justo después, enseñar sus tres usos sin enemigos: purificar el agua turbia,
  bucear y la corriente.
- **Geometría:** se entra por la derecha (puerta 1, desde la cadena de setas de L3). La cuenca del manantial ocupa el
  centro (x 6–30, filas 21–28), **tapada por una estera de raíces** (`w`, se pisa). Sobre un peñasco a 5 m, el
  **manantial corrupto**: un nodo grande `N` en la boca de la fuente. Una seta junto a la cuenca sube al peñasco.
- **Al purificar el nodo:** la fuente vuelve a manar, el agua le entra al gigante por las grietas (pausa corta del
  poder, como las demás reliquias) → **AGUA**. Por la estera, transparente ahora en los huecos, se ve **una sombra larga
  de cristal que huye** por el túnel del fondo: la Serpiente.
- **Primer uso (sin peligro):** purificar la estera (LD3) → agua limpia, a ras del suelo (se sale de un salto, como se
  entró: la estera estaba sobre el agua). Bucear. En el centro, **la corriente fuerte del manantial** sube del fondo
  hasta la superficie bajo el peñasco (columna tranquila al lado, LD4): la primera corriente, en un sitio sin peligro.
  En el fondo, **el túnel** con una **corriente suave** hacia L3 (la fuente alimenta el lago): la vuelta nueva por
  abajo. La seta del principio sigue sirviendo: nada de lo anterior se rompe.
- **Enemigos:** ninguno.
- **Con Embestida / Carga / Lanzar:** nada.

```
 fila 6              ....                       bóveda; raíces del manantial hacia el techo
 fila 11          ===NNN===                     peñasco a 5 m; N manantial corrupto
 fila 16                       m           1    m seta al peñasco; 1 ← L3
 fila 20  ######wwwwwwwwwwwwwwwwwwwwwwwww#####  w estera de raíces (se pisa)
 fila 24        ~~~~~~~~~^~~~~~~~~~~~~~
 fila 28  {{{{{{~~~~~~~~~^~~~~~~~~~~~~~         ^ corriente fuerte de la fuente; { túnel con corriente suave → L3
```

### L5 · Fondo del lago — 60×26 · enseñar (anguila) · cruce · promesa

- **Propósito:** la primera sala entera bajo el agua y la presentación de la **anguila de las pozas**. Y ver a la jefa.
- **Geometría:** se entra arriba a la izquierda, bajando desde el fondo de L3. Un fondo de cristales con tres tramos:
  1. **cámara alta** (8 m de agua): la primera anguila vive en un agujero de la pared derecha, a ras del fondo; se
     lanza 4 m en horizontal por una franja de 1 m. Se pasa nadando por encima, o se la provoca y se pasa mientras se
     recoge;
  2. **pasillo con cangrejo** en el fondo (el cangrejo también anda bajo el agua) y la segunda anguila en el techo, en un
     tramo de 8 m;
  3. **la pared de cristal** de la derecha (`F`, LD6): gruesa y translúcida; detrás, en lo oscuro, una silueta enorme
     pasa cada pocos segundos. No se puede romper aún.
- **Puertas:** 1 arriba (L3), 2 abajo (→ L6), 3 a la izquierda (→ L9, la boca de una corriente que baja del bosque), la
  pared de cristal (→ L8, con EMBESTIDA).
- **Enemigos:** 2 anguilas (una sola en la cámara alta; luego con el cangrejo) y 1 cangrejo. Ninguna anguila a menos
  de 6 m de una puerta.
- **Promesa:** pared de cristal reforzada con la serpiente detrás (EMBESTIDA, al vencerla).
- **Con EMBESTIDA:** atajo L5 ↔ L8. **Con Carga / Lanzar:** nada.

```
 fila 1   ..1.                                              1 ← fondo de L3
 fila 4   ~~~~~~~~~~~~~~~~~~~~~#####~~~~~~~~~~~~~~~~~FFF     F pared de cristal (silueta de la serpiente)
 fila 10  3<~~~~~~~~~~~~~~~~~y #####~~~~~~~y~~~~~~~~~~FFF    y anguilas (pared derecha / techo); 3 → L9
 fila 18  ~~~~~~~~~~~~~~~~~~~##   ~~~~~~~~~~~~~~z~~~~~~FFF   z cangrejo en el fondo
 fila 24  ####2222######################################     2 → L6
```

### L6 · Santuario del lago — 40×22 · narrativa · descanso

- **Propósito:** calma. **MEMORIA_3** y descanso. Un templo del pueblo del gigante bajo el lago, con una **bolsa de
  aire** dentro de la cúpula: se entra buceando desde abajo y se sale a un suelo seco.
- **Geometría:** desde L5 se baja por un pozo y se sube a la poza del suelo del templo (el aire empieza en la superficie
  de la poza). Dentro: suelo seco, el altar del recuerdo y el descanso, un mural. Al fondo, otra poza: baja a un pozo
  con **corriente fuerte hacia arriba** y una columna tranquila al lado (LD4), que sube a L7. Es la corriente fuerte
  del camino crítico: se aprende aquí, sin enemigos.
- **Enemigos:** ninguno.
- **Premio:** MEMORIA_3 (altar), descanso.
- **Mural (propuesta para narrative-director):** el pueblo del gigante bebiendo del manantial y una serpiente de agua
  clara enroscada en la fuente, como guardiana; en el último panel, la serpiente con cristales magenta por dentro.
  Así se cuenta sin texto quién es la jefa.

### L7 · Islotes — 64×28 · probar (examen de la zona) · descanso antes del jefe

- **Propósito:** el examen: los tres enemigos y las dos llaves de la zona (setas sobre el agua y dentro de ella).
- **Geometría:** se sale del pozo de L6 en el centro izquierdo del lago (superficie en la fila 18). Islotes bajos con
  setas a la derecha; el islote grande en el centro (un cangrejo encima) tiene debajo una **cueva sumergida**. La pared
  derecha tiene, 5 m por encima del agua, la **repisa de la puerta del jefe**: un salto desde la superficie (2 m) no
  llega y no hay seta en seco que llegue; la única forma es la **seta sumergida** al pie de la pared (LD5). En la
  repisa: el **descanso** y la puerta 2 (→ L8).
- **Enemigos, en orden:** (1) 2 medusas sobre los rebotes entre islotes; (2) cangrejo en el islote grande (se le espera
  y se le castiga en un suelo de 6 m); (3) en el agua junto a la pared derecha, una anguila en un agujero a 4 m de la
  seta sumergida (nunca sobre ella ni en la vertical de la repisa: se la provoca o se la rodea). Al final, cangrejo +
  medusa juntos en el último islote antes de la pared.
- **Premio:** ***Piel de roca*** (AGUA) en la cueva bajo el islote grande, al fondo de un pasillo con una anguila. La
  cueva no tiene espinas (la veta no protege ninguna llave, regla de `vetas.md`).
- **Con EMBESTIDA / Carga / Lanzar:** nada.

```
 fila 8                                                    S..2   repisa: descanso y puerta del jefe
 fila 13                     ==z==                      ######   islote grande con cangrejo
 fila 17   ==m   u   ==m  ===========   u   ==m         ######   u medusas; m setas
 fila 18  ~~~~~~~~~~~~~~~~~~#  cueva  #~~~~~~~~~~~~~~~~~ ######
 fila 22  ^~~~~~~~~~~~~~~~~~#y....K  #~~~~~~~~~~~~~~y~~m######   K Piel de roca; y anguilas; m seta sumergida
 fila 26  ^###########################################   ######   ^ pozo desde L6 (corriente + columna tranquila)
```

### L8 · Serpiente de cristal — 64×26 · jefe · poder

- **Propósito:** la jefa examina lo aprendido en la zona (leer avisos, saltar o bucear, castigar) y da la **EMBESTIDA**
  y ***Raíz tensa*** (D8).
- **Arena:** una caverna de cristal medio inundada. **Dos orillas** de 12 m (izquierda x 1–12, derecha x 52–62) a 1 m
  sobre el agua; en medio, **agua honda** de 38 m de ancho y 6 m de fondo; **dos peñascos** en el agua (x 24–27 y
  37–40) a 2 m sobre la superficie. Al pie de cada peñasco, una **seta sumergida** (salir rápido del agua). La puerta 1
  baja de la repisa de L7 a la orilla izquierda. En la pared derecha, sobre la orilla, la **compuerta reforzada** (`F`,
  sillares labrados del pueblo del gigante) → R1: se ve durante todo el combate.
- **Construida (2026-12-04):** 56×30; las orillas llegan a x 10 y desde x 46; los peñascos son dos islotes de 7 m
  (x 20–26 y 32–38) a **5 m** sobre el agua, no a 2 m, y a cada uno se sube con la **seta sumergida** de su pie exterior
  (columnas 18 y 40), como a la repisa de L7. La serpiente despierta al acercarse al borde de la orilla (20 m en
  horizontal, a cualquier profundidad). La pelea implementada (salto, barrido, escupitajo) está en `docs/enemigos.md`.
- **La sala se cierra** al entrar; se abre al vencer. Morir devuelve al descanso de L7 (una sala).

#### Movimientos (boceto)

Reglas de `concepto.md` (decisión de combate): sin nodos ni aturdimientos ni purificar a mitad; se gana a golpes
(1,6 por golpe, ~63 golpes); avisos ≥ 0,6 s (≥ 0,5 s en fase 2); ondas más lentas que la carrera (5,5 m/s); como mucho
dos ataques seguidos y luego una ventana de castigo; 1,2 s de invulnerabilidad al recibir daño. **Cada ataque tiene
una respuesta en seco y otra en el agua**, salvo el mordisco, que solo castiga quedarse bajo el agua.

| Ataque | Fase | Aviso | Qué hace | Cómo se esquiva | Castigo |
|---|---|---|---|---|---|
| **Barrido** | 1 y 2 | burbujas y su cresta asoma en un extremo del lago, 0,7 s (0,5 s) | sale del agua y barre de lado a lado a ras de superficie (franja de 1,5 m sobre el agua) | saltar (en orilla o peñasco) o bajar 2 m bajo la superficie | apoya la cabeza en la orilla de llegada 1,4 s |
| **Lluvia de esquirlas** | 1 y 2 | se alza en el centro y tiembla; brillos en el techo y puntos en el suelo/agua donde caerán, 0,8 s (0,6 s) | 4–6 esquirlas caen en los puntos, separados ≥ 3 m; en el agua caen ×0,4 más despacio | apartarse de los puntos (siempre hay huecos) o bucear | la cabeza queda expuesta en el centro mientras dura (se le pega desde los peñascos) |
| **Ola** | 1 y 2 | levanta la cola fuera del agua, 0,7 s | golpea la superficie: una ola de 1 m de alto recorre el lago hacia los dos lados a 4,5 m/s y salpica 1 m en las orillas | saltarla, o estar más de 1 m bajo el agua | ninguno (es para mover al jugador) |
| **Mordisco del fondo** | 1 y 2 | solo si el gigante lleva > 2 s bajo el agua (> 1,5 s en fase 2): dos ojos se encienden bajo él y sube una columna de burbujas, 0,6 s (0,5 s) | muerde hacia arriba en una columna de 3 m de ancho | apartarse 2 m de lado o salir con la seta sumergida | queda fuera del agua, vertical, 1 s |

- **Fase 2 (50 %, LD10):** sus cristales se rajan y laten magenta; avisos más cortos; puede encadenar barrido +
  barrido (de los dos extremos) o barrido + lluvia (nunca tres). Nada nuevo que aprender: lo mismo, más rápido.
- **Al llegar a 0:** cae sobre la orilla derecha; 1,2 s después la purificación sale sola de su cuerpo: los cristales
  se deshacen y queda una serpiente de agua clara que se hunde en el lago (la guardiana vuelve a ser lo que era). La
  reliquia de la **EMBESTIDA** sale de su corazón de cristal y baja al altar de la orilla derecha, con *Raíz tensa*.
- **Primer uso, sin peligro:** la compuerta reforzada está al lado del altar. Embestir → R1. Bajo el agua, en el fondo
  izquierdo, la pared de cristal de LD6 (la misma que se ve desde L5): embestir → atajo a L5.

```
 fila 3   ............................................................   bóveda de cristal
 fila 14                                                         FFFF   compuerta reforzada → R1
 fila 16  1.                                                     ....
 fila 18  ==========..     ====         ====       ..K==========   orillas; peñascos; K altar (al vencer)
 fila 19  ##########~~~~~~~~####~~~~~~~~~####~~~~~~~~##########
 fila 24  F#########~~~~~~~m####~~~~~~~~~####m~~~~~~~##########   m setas sumergidas; F cristal → L5 (LD6)
```

### L9 · Corriente — 24×40 · atajo (bosque ↔ lagos)

- **Propósito:** cerrar la promesa de la poza turbia de B9: un **ascensor de agua** entre el lago y el bosque.
- **Geometría:** desde L5 (puerta abajo a la derecha) un túnel horizontal sin corriente lleva a una **chimenea**: la
  mitad derecha es corriente fuerte hacia arriba (`^`), la izquierda, columna tranquila (se baja hundiéndose). Arriba, la
  **estera de raíces** de la poza de B9 vista desde abajo: con AGUA se purifica desde abajo (la corriente aprieta al
  gigante contra ella; LD3). Desde B9 se purifica desde arriba y se baja por la columna tranquila. Las dos
  direcciones funcionan: resuelve la nota de `puzzle-del-mundo.md` § 7 (sin tapón).
- **Enemigo:** 1 anguila en el suelo del túnel horizontal (franja de 1 m; se pasa por encima). Ninguna en la chimenea.
- **Premio:** el atajo (de B10 a los Lagos sin pasar por B11 de nuevo; del lago al descanso de B4 en tres salas).

### L10 · Cueva de ecos — 40×28 · premiar (secreto: LEER + AGUA)

- **Propósito:** el secreto de los Lagos, tras la puerta de glifos sumergida de L3. **Fragmento 6.**
- **Geometría:** la puerta de glifos (se abre como todas, pulsando arriba junto a ella, ahora bajo el agua) da a un pozo
  que baja a una cueva: mitad inferior inundada, mitad superior aire. Está **a oscuras**: la única luz son el núcleo del
  gigante y **dos medusas de luz** que derivan despacio por la cueva e iluminan las repisas al pasar (y que hacen daño
  si se las toca: hay que decidir cuándo reventarlas, porque reventarlas apaga la luz). Subida al fragmento: una **seta
  sumergida** lanza a una repisa de cristal → lianas → repisa alta con el **fragmento 6**. Cada paso del gigante hace
  sonar los cristales (eco).
- **Caídas:** al agua (con AGUA, sin más). Sin espinas.
- **Con Embestida / Carga / Lanzar:** nada.

### G10 · Lago oscuro (La Grieta) — 34×40 · premiar · atajo Lagos ↔ Grieta

- **Propósito:** la vuelta a casa con el AGUA y el **fragmento 5**. Cierra la promesa de la poza turbia de G2.
- **Geometría:** en G2, purificar la estera de la poza (LD3) → bucear. Un pozo oscuro baja a una caverna con un lago
  negro: arriba hay aire (polillas sobre el agua), abajo, el canal que sigue hacia la derecha y abajo hasta la boca de
  la izquierda de L3. El fragmento 5 está en un islote en la parte de aire, a 2 m sobre la superficie (salto normal
  desde el agua). Sin corrientes: el canal es largo y tranquilo; lo único que alumbra es el núcleo del gigante.
- **Enemigos:** 2 polillas sobre el agua (de La Grieta), nunca sobre el islote del fragmento.
- **Desde L3:** se sube por el canal y la estera de G2 se purifica desde abajo. Atajo en los dos sentidos.

## Qué cambia en cada sala al volver con cada poder

| Sala | AGUA | EMBESTIDA | CARGA | LANZAR |
|---|---|---|---|---|
| L1 | se bucea en la cala (nada más) | — | — | — |
| L2 | — | — | — | — |
| L3 | todo el fondo: L5, L10 (LEER), G10, túnel a L4 | — | — | — |
| L4 | cuenca y túnel a L3 | — | — | — |
| L5 | (toda la sala) | pared de cristal → L8 | — | — |
| L7 | seta sumergida → jefe; cueva de *Piel de roca* | — | — | — |
| L8 | (toda la arena) | compuerta → R1; cristal → L5 | — | — |
| L9 | (toda la sala) | — | — | — |
| L10 | (toda la sala) | — | — | — |
| G2 / G10 | estera → lago oscuro, fragmento 5, atajo a L3 | — | — | — |
| B9 | estera → L9 (atajo) | — | — | — |

Carga y Lanzar no tienen nada en los Lagos (LD7).

## Enemigos de los Lagos: de uno en uno

Comportamiento en términos de sala (rutas, avisos, franjas); el código lo hace ai-programmer
(`Assets/Nucleo/Data/enemigos.json`, `docs/enemigos.md`).

| Enemigo | Dónde vive | Qué hace | Aviso | Cómo se le gana | Golpes |
|---|---|---|---|---|---|
| **Cangrejo de cristal** (`z`) | orillas, repisas y el fondo bajo el agua | anda de lado entre dos bordes; si el gigante está a < 3 m, levanta las pinzas y pellizca al frente | pinzas arriba, 0,5 s | **lo contrario del escarabajo:** el caparazón de cristal es de arriba, caerle encima no hace nada; se espera el pellizco y se le pega de frente mientras recoge (0,6 s) | 3 |
| **Medusa de luz** (`u`) | sobre el agua y en cuevas oscuras | deriva arriba y abajo despacio (periodo ~3 s); daña al tocarla; cada ~4 s suelta un pulso de luz de 2 m | brilla más, 0,6 s | esperar el hueco de su ciclo para rebotar, o reventarla de un golpe (en L10 eso apaga su luz) | 1 |
| **Anguila de las pozas** (`y`) | agujeros en paredes, suelo o techo bajo el agua | si el gigante entra a 4 m de su agujero, se lanza recta 4 m por una franja de 1 m y se recoge | dos ojos se encienden en el agujero, 0,6 s | pasar por encima o por debajo de la franja; o provocarla y pegarle extendida (0,8 s) o pasar mientras se recoge | 2 |

| Orden | Sala | Qué se aprende |
|---|---|---|
| 1 | L1 | cangrejo: esperar su pellizco y castigar (no desde arriba) |
| 2 | L2 | cangrejo en una repisa con escalón |
| 3 | L3 | medusa: esperar su ciclo en el arco del rebote |
| 4 | L5 | anguila: leer los ojos del agujero; luego anguila + cangrejo en el fondo |
| 5 | L7 | los tres, por separado y al final cangrejo + medusa |
| 6 | L8 | la Serpiente |
| 7 | L9, L10, G10 | repasos opcionales (anguila, medusas a oscuras, polillas) |

Regla para colocarlos (como en la Grieta y el bosque): ninguno donde se aterriza al entrar por una puerta, al caer de
un rebote o al salir de una corriente; ninguno junto a lianas que haya que trepar; ninguna anguila en la vertical de
una seta sumergida ni a menos de 6 m de una puerta; las franjas de las anguilas, solo en tramos de ≥ 8 m de agua (el
gigante mide 3 m: siempre cabe por encima o por debajo).

## Fragmentos, vetas y recuerdos

| Premio | Sala | Llaves | Nota |
|---|---|---|---|
| **AGUA** | L4 Manantial | SETAS (para llegar) | el poder de mitad de zona |
| **MEMORIA_3** | L6 Santuario del lago | AGUA | camino crítico |
| **EMBESTIDA** | L8 Serpiente | AGUA (+ SETAS para la repisa de L7) | el poder del jefe |
| *Onda ancha* | L3, repisa alta | SETAS | sin llave nueva: premio de la primera visita |
| *Piel de roca* | L7, cueva bajo el islote | AGUA | — |
| *Raíz tensa* | L8, con la Embestida | — | D8; se nota en cuanto se tiene la Embestida |
| **Fragmento 5** | G10 Lago oscuro | AGUA | D10; vuelta a casa |
| **Fragmento 6** | L10 Cueva de ecos | LEER + AGUA (+ SETAS, LIANAS) | D10; secreto |

Al salir de los Lagos con todo lo opcional: fragmentos 1–6 → **6 grietas** (`vetas.md` § 4: 3 + 6/2).

## Gráfica de intensidad

```
alta   |                                                         ##
       |                                         ##              ##
media  |      ##    ##                  ##       ##              ##
       |  ##  ##    ##          ##      ##       ##              ##       ##
baja   |####  ##    ##    ##    ##  ##  ##   ##  ##    ##   ##   ##   ##  ##  ##
       +-----------------------------------------------------------------------------
        L1   L2    L3    L4   (L3)  L5   L6  L7         L8              L10 L9  G10
      orilla garganta lago poder bajar fondo calma examen  Serpiente       (opcional)
```

Respiros: L1 (descanso), L4 (el poder), L6 (recuerdo), la repisa de L7. Picos: L3 (setas + medusas), L7 y L8.

## Momentos de historia y sonido

| Momento | Sala | Música / sonido |
|---|---|---|
| Llegada | L1 | tema de los lagos: agua que gotea, cristal que vibra; lento |
| El agua devuelve a la orilla | L1 | sonido amortiguado y un golpe grave de núcleo apagándose; nada de "error" |
| La cascada vuelve | L2 | crecida del agua que cae, de silencio a rugido suave |
| El lago desde arriba | L3 | el tema entero, abierto |
| El Manantial | L4 | silencio → el agua mana; el tema del núcleo con timbre turquesa |
| La sombra que huye | L4, L5 | una nota larga y grave, la misma cada vez que se la ve |
| Bajo el agua | todas | filtro grave sobre el tema; burbujas al moverse |
| Tercer recuerdo | L6 | la música se apaga; solo el latido del núcleo y el agua contra la cúpula |
| La Serpiente | L8 | tema de jefe; en fase 2 el cristal "chirría" bajo la música |
| La guardiana sanada | L8 | silencio, la onda limpiadora y el agua clara; la compuerta suena a piedra antigua |

## Salida a Las Ruinas

Tras la compuerta de L8, el agua se acaba: una escalinata seca de sillares labrados sube hacia la oscuridad, con los
primeros relieves del pueblo del gigante. Es **R1**, que se juega con la Embestida (D7: tres salas de Embestida antes
de la Carga). La vuelta desde las Ruinas: L8 → (cristal) L5 → L3 → G10 → G2 → G1 (campamento), o L5 → L9 → B9.

## Comprobaciones

- **Sin trampas:**
  - B11 → L1: los escalones del túnel (≤ 2 m) suben de vuelta sin nada.
  - Antes del Manantial, caer al agua no atrapa: el agua devuelve al último suelo (LD1). Ninguna repisa del camino se
    alcanza solo cayendo y sin vuelta.
  - L2: caídas a repisas o a la poza seca; la seta del suelo vuelve a empezar.
  - L4: la cuenca está a ras del suelo (se sale de un salto) y además tiene el túnel a L3; antes del AGUA la estera es
    suelo; la seta al peñasco y la puerta 1 siguen igual tras coger el poder.
  - Toda corriente fuerte tiene columna tranquila al lado (LD4): L4, L6 → L7, L9.
  - L7: la seta sumergida es reutilizable; la repisa del jefe tiene descanso; de la repisa se vuelve al agua cayendo.
  - L8: cerrada durante el combate; morir → descanso de L7 (una sala); al vencer se abren puerta 1, compuerta y cristal.
  - La EMBESTIDA aparece en la propia arena, junto a la compuerta que pide: imposible quedarse sin ella.
- **Sin daño forzado:** el agua no hace daño; sin espinas en los Lagos; medusas con hueco en su ciclo en cada arco;
  anguilas solo en tramos de ≥ 8 m; ningún enemigo en un aterrizaje (puertas, rebotes, salidas de corriente); la
  Serpiente siempre deja una respuesta en seco y otra en el agua.
- **Todo cerrojo tiene su llave antes o es promesa explícita:** el camino L1 → L4 solo pide PURIFICAR, LIANAS y SETAS;
  L4 → L8 pide AGUA (de L4) y SETAS; L8 → R1 pide EMBESTIDA (de L8). Promesas: puerta de glifos sumergida (LEER ya se
  tiene; AGUA en L4), pared de cristal de L5 (EMBESTIDA en L8), boca de G10 (AGUA en L4).
- **Setas usadas mucho antes del Agua:** obligatorias 1 (L1) + 3 (L2) + 4 islotes y 2 de pared (L3) + 1 (L4) = **11
  rebotes** en cuatro salas, más los 4 de B11. Después siguen vivas: seta sumergida en L7 y L10 (la de L8 se quitó en el rediseño 0w).
- **Agua usada mucho en su zona:** obligatoria en L4, L5, L6, L7, L8; opcional en L9, L10, G10, B9.
- **Ninguna corrupción sin propósito:** costra solo en la presa de L2; estera turbia solo en L4 (enseñar), G2 y B9
  (vueltas); el nodo del manantial da el poder. Sin raíces profundas ni nodos altos (LD7).
- **Validador:** plan de comprobación para `salas_lagos.py`: con {PURIFICAR, LIANAS, LEER, SETAS} se llega de L1.1 a
  L4 y al nodo, y **no** a L5, L10, G10, L9 ni a la repisa de la puerta del jefe de L7; con +AGUA se llega a L5–L7, L9,
  L10, G10 y a la puerta de L8; sin SETAS, con AGUA, **no** se llega a la repisa de L7 (la seta sumergida es la única
  forma); con +FUERZA (EMBESTIDA) se llega a R1 y a L5 desde L8.

## Lo que pide cada cosa (para quien construya las salas)

1. **`salas_lib.py`:** letras `~`, `^` `<` `>`, `{`, `y`, `u`, `z` (LD11); modelo del agua con y sin AGUA, `w` que
   pasa a `~` con AGUA purificable por arriba o por abajo, seta sumergida (§ "Modelo del validador"); dos lints
   nuevos (corriente fuerte sin columna tranquila; agua honda en el camino sin AGUA). La Embestida sigue siendo la
   llave `FUERZA` en el DSL (`F`).
2. **`salas_lagos.py`** (nuevo, → `Assets/Nucleo/Data/Zones/lagos.json`): L1–L10 según este documento; `gives`: L4
   `AGUA`, L6 `MEMORIA_3`, L8 `EMBESTIDA` (llave `FUERZA`) y `VETA:raiz_tensa`, L10 `FRAGMENTO`; `gifts`: L3
   `VETA:onda_ancha`, L7 `VETA:piel_de_roca`. Descansos en L1, L6, L7 (LD8). L8 `boss=True`.
3. **`salas_grieta.py`:** G10 nueva (puerta 1 ↔ G2.3, puerta a L3); `gives` FRAGMENTO.
4. **`salas_bosque.py`:** B9 puerta 3 → `L9.1` (ya está); B11 puerta 2 → `L1.1` (ya está).
5. **Juego (gameplay-programmer):** reglas del agua de § "El poder del Agua" en datos; vuelta a la orilla sin daño sin
   AGUA; estera purificable desde abajo; corrientes; seta sumergida; Embestida bajo el agua; la sombra de la serpiente
   (L4, L5) como decorado animado.
6. **Enemigos (ai-programmer):** cangrejo, medusa y anguila según la tabla, en `enemigos.json`.
7. **Jefe:** la Serpiente según la tabla de movimientos; datos en un `serpiente-lagos.json` como los guardianes.
8. **Arte (art-director):** agua honda clara y legible (se ve el fondo) frente a la estera turbia (oscura, raíces
   magenta encima, nunca el lila de la costra); compuerta y pared de cristal reforzadas distintas de las paredes
   agrietadas; nada repetido ni cuadrado (`nivel-de-estilo.md`).
9. **`design/mapa/puzzle-del-mundo.md`:** aristas y cerrojos de los Lagos (hecho en este cambio, § 3, § 6, § 7, § 11,
   § 12).
