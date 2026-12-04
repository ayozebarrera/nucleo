# Prólogo: viñetas y salto final (guion viñeta a viñeta)

> 2026-12-04. Autor: dirección narrativa. Aplica la decisión del desarrollador del 2026-12-04: prólogo en viñetas
> (A), secuencia nueva (B), final jugable en el borde (C), el amigo vive siempre en G1 (D), retoque de todo lo afectado
> (E), y franjas de cinemática que se retiran al pasar a jugable (añadido del mismo día). Sustituye al guion de 13 planos
> animados del 2026-12-02 (ver "Historial"). `prologo-guion-grafico.md` queda como historia de la idea.
> Sets: `tools/design/salas_pueblo.py` (P1 36×13, P2 78×16, P3 40×16; 1 casilla = 1 m, fila 0 arriba) y G1
> (`salas_grieta.py`: `P` x 2 fila 15, amigo `A` x 6, descanso `S` x 9, altar `K` x 14). Arte: `design/arte/pueblo.md`.
> Lo marcado **(propuesta)** es mío; lo demás es decisión del desarrollador o ya existe.

## Reglas de la escena

- **Viñetas, no animación.** Cada viñeta es un plano quieto compuesto con el motor en P1, P2 o P3: los actores están
  colocados y en pose, nadie anda ni corre por guion, no hay vecinos. Entre viñetas: fundido a negro; cada viñeta
  entra con fundido desde negro.
- **Viñetas vivas** (lo único que se mueve): respiración / idle de los actores, el núcleo del gólem latiendo, polvo en
  la luz, faroles que parpadean, el vaho de la grieta, y un **empuje lento de cámara** (acercamiento del 3–4 % en toda
  la viñeta, nunca paneo).
- **Franjas de cinemática.** Durante todas las viñetas hay franjas negras arriba y abajo: **40 px cada una** sobre la
  rejilla de 640×360 (≈ 11 % del alto; imagen útil 640×280). **Entran** deslizándose desde fuera en **0,5 s** durante
  el negro inicial, así que la primera viñeta ya aparece enmarcada. Sin HUD mientras estén. **Salen** (deslizan hacia
  fuera) en **0,8 s** en el momento exacto en que el jugador recibe el control en el borde, y a continuación el HUD
  aparece con fundido de **0,4 s**: esa es la señal de "ahora juegas tú". Franjas en negro puro, sin borde ni adorno.
- **Texto:** una frase por viñeta como mucho, en la fuente de `PixelUi`, centrada **sobre la franja inferior** (el
  nombre del que habla, pequeño y en ámbar, delante) **(propuesta: lo valida `design/arte/ui-estilo.md`)**. El texto
  aparece 0,8 s después del fundido de entrada.
- **Avance con botón:** cada viñeta dura lo que dice su ficha como mínimo; después aparece la marca de "seguir" del
  kit y el botón de aceptar pasa a la siguiente. Pulsar antes de tiempo completa el texto; no se salta la viñeta.
  Avance automático tras 8 s sin pulsar: **apagado por defecto** (perilla de ajuste) **(propuesta)**.
- **Saltar:** mantener cualquier tecla o botón **1 s** (`SkipHold`, placa "Mantén para saltar", igual que hoy; no en
  el primer segundo). Lleva directamente al borde con control (ver "Saltar").
- **Quién habla:** el gólem nunca. El amigo ("Tu amigo"). Por primera vez hablan **dos humanos del laboratorio**
  (nombre en la caja: "Científico" / "Científica"), solo en las viñetas 2 y 6.
- **Luz:** se reutilizan las luces por sala ya decididas: P1 noche de luna, P1 de día (fría, la de los estudios), P1 al
  atardecer (ventana naranja), P2 atardecer verde, P3 final del atardecer / hora azul. Sin variantes nuevas.
- **Música:** `prologue_theme` de principio a fin; se agacha casi a nada en la viñeta 6 y vuelve en la 8. En el borde,
  `title_night` como ambiente bajo el tema.
- **Duración:** 10 viñetas de 4–6 s (≈ 52 s más fundidos ≈ 1 min) + borde (≈ 10 s guiados + lo que tarde el jugador).
- **Fundidos:** desde negro 0,6 s; a negro 0,5 s; 0,3 s de negro entre viñetas.

Columna **Construir / reusar**: "reusar" = existe hoy; "nuevo" = falta.

## Las viñetas

**Franjas en cada viñeta:** puestas (40 px arriba y abajo, sin HUD) de la 0 a la 10 y en los pasos 1–6 del borde; no
se mueven entre viñetas (los fundidos pasan por debajo de ellas). Solo se retiran en el paso 7 del borde.

### 0 · Negro (2 s)
- Negro. Entran las franjas (0,5 s) y `prologue_theme` con fundido de 2 s. Sin texto.

### 1 · La jaula (P1, 5 s)
- **Plano:** la celda con la ventana, encuadre centrado en x 6. **Quién:** el gólem solo, acurrucado en `Rest()` en
  x 3, encadenado a la pared. **Luz:** noche; haz de luna sobre él con polvo. **Cámara:** empuje lento.
- **Vivo:** respiración, núcleo latiendo despacio, polvo en el haz.
- **Texto:** —. **Sonido:** `prologue_theme`; una cadena que tintinea al respirar (bajo).
- **Construir / reusar:** reusar celda, barrotes cerrados, `Rest()`, luz de luna de P1. Nuevo: haz de luna con polvo
  (`pueblo.md` punto 23, pendiente), sonido de cadena (sintetizar).

### 2 · Los experimentos (P1, 6 s)
- **Plano:** celda y laboratorio, x 1–16. **Quién:** el gólem sentado contra la pared (pose "sentado y alerta"); **tres
  humanos** quietos: uno de pie con una tablilla (x 10), otra agachada junto al brazo del gólem con un frasco que brilla
  ámbar (la muestra; x 5, dentro de la celda, barrotes abiertos), un tercero en la puerta de la celda con un farol.
- **Luz:** P1 de día, fría. **Cámara:** empuje lento hacia el frasco.
- **Vivo:** el frasco late con el núcleo; respiración de los cuatro.
- **Texto:** Científico: "Anota: tampoco hoy se ha resistido."
- **Sonido:** murmullo de laboratorio, pluma rascando (bajo).
- **Construir / reusar:** humanos a partir del `Friend` con perfiles (decisión del 2026-12-02 sobre los vecinos) y
  ropa de laboratorio **(propuesta: lo decide arte)**; frasco brillante (el tarro del campamento con relleno emisivo
  ámbar). Nuevo: pose sentado-alerta del gólem; pose agachada con frasco.

### 3 · Solo (P1, 4 s)
- **Plano:** igual que la 1 pero más cerrado. **Quién:** el gólem solo, acurrucado, más pequeño en el encuadre. En el
  suelo, el frasco vacío que se dejaron. **Luz:** noche de luna. **Cámara:** empuje lento.
- **Vivo:** respiración, núcleo más tenue que en la 1.
- **Texto:** —. **Sonido:** solo el tema.
- **Construir / reusar:** reusar todo; el frasco apagado.

### 4 · La visita (P1, 5 s)
- **Plano:** los barrotes de frente, x 8–16. **Quién:** el gólem al fondo de la celda; **el amigo** delante de los
  barrotes (x 12), agachado, el farol en el suelo a su lado, la bufanda turquesa. **No dice nada.** En el suelo, entre
  los barrotes, **la piedra pequeña que brilla**, recién deslizada.
- **Luz:** noche; el farol del amigo es la única luz cálida además del núcleo. **Cámara:** empuje lento.
- **Vivo:** llama del farol parpadeando, respiración, la piedra con su brillo.
- **Texto:** —. **Sonido:** el tema, una nota sola.
- **Construir / reusar:** reusar `Friend` (agachado), farol, la piedra que brilla (existe en `PrologueStory` y en el
  campamento: `PIEDRA_LUZ`).

### 5 · Brillan igual (P1, primer plano, 4 s)
- **Plano:** cercano: la piedra en el suelo y, detrás, desenfocado por la distancia, el pecho del gólem. **Quién:**
  nadie más a la vista.
- **Vivo:** **la piedra y el núcleo laten a la vez** (el latido sincronizado que ya existe en `PrologueStory` y en el
  farolillo del campamento).
- **Texto:** —. **Sonido:** el latido grave del tema, acompasado.
- **Construir / reusar:** reusar el latido sincronizado; plano de cámara cercano (nuevo encuadre, nada que modelar).

### 6 · La decisión (P1, 6 s)
- **Plano:** todo el laboratorio, x 1–34. **Quién:** los tres humanos en primer término, de pie, juntos junto a la
  pizarra de medidas (x 14–18), uno señalando al gólem; el gólem al fondo de la celda, sentado. **Al fondo, en la
  puerta (x 31, fila 8), el amigo**, quieto, con un **"!"** sobre la cabeza.
- **Luz:** P1 de día, fría. **Cámara:** empuje lento.
- **Vivo:** el "!" aparece 0,4 s después del texto con un pequeño salto (2 px) y se queda; respiración.
- **Texto:** Científica: "El núcleo se muere. Mañana abrimos al gigante."
- **Sonido:** la música se agacha casi a nada; un acorde que se tuerce (el del guion gráfico antiguo).
- **Construir / reusar:** reusar los humanos de la 2, la pizarra (`pueblo.md` punto 23). Nuevo: el **"!"** como
  sprite del kit `PixelUi` (ámbar, contorno de piedra), anclado sobre la cabeza del amigo.

### 7 · No eres tú (P1, al atardecer, 6 s)
- **Plano:** la celda, x 1–14. **Quién:** el amigo **dentro de la celda** (barrotes subidos, `Open()`), de pie frente
  al gólem sentado, una mano abierta hacia él. **Luz:** P1 al atardecer, ventana naranja. **Cámara:** empuje lento.
- **Vivo:** respiración de los dos; el núcleo sube un escalón de brillo al aparecer el texto.
- **Texto:** Tu amigo: "Nunca te has resistido. Matarte no arregla nada."
- **Sonido:** el tema vuelve, bajo; `voice_friend`.
- **Construir / reusar:** reusar `Open()`, luz de atardecer de P1, gesto de mano abierta del `Friend`.

### 8 · Libre (P1, al atardecer, 6 s)
- **Plano:** cercano al grillete, x 1–8. **Quién:** el amigo agachado junto al tobillo del gólem; **las cadenas en el
  suelo**, abiertas. El gólem empieza a incorporarse (pose a medio levantar, quieta).
- **Vivo:** respiración; polvo levantado por las cadenas, que se posa.
- **Texto:** Tu amigo: "No eres malo. Te llevaré a donde te encontré."
- **Sonido:** cadenas que caen (un golpe al empezar la viñeta), luego silencio y el tema; `voice_friend`.
- **Logro LIBRE:** se concede aquí, sin aviso en pantalla; el aviso discreto sale con el HUD al pasar a jugable.
- **Construir / reusar:** nuevo: cadenas sueltas en el suelo (prop), sonido de cadenas (sintetizar).

### 9 · Por aquí (P2, 5 s)
- **Plano:** calle del laboratorio, x 6–26. **Quién:** solo el amigo y el gólem. El amigo 4 m por delante, girado hacia
  él, un brazo señalando a la derecha; el gólem en pose de echar a andar. **Sin vecinos.** Al fondo de la calle
  (capa de Fondo, x 2–8), **tres faroles de guardias** lejanos: la amenaza.
- **Luz:** P2 al atardecer verde. **Cámara:** empuje lento.
- **Vivo:** los faroles de los guardias parpadean y **se mecen un poco** (como llevados en la mano), sin acercarse;
  humo de chimeneas.
- **Texto:** Tu amigo: "¡Por aquí! ¡Sígueme!"
- **Sonido:** perros y voces lejanas; `voice_friend`.
- **Construir / reusar:** reusar P2, `Friend` (gesto de señalar), guardias solo como faroles (luz puntual + llama, sin
  modelo). Nuevo: el vaivén de los faroles del fondo.

### 10 · El borde (P3, 5 s)
- **Plano:** P3, x 14–34: la boca de la grieta con su vaho turquesa, el risco al fondo. **Quién:** el amigo y el gólem
  de perfil, parados en el borde, **ya del lado de la grieta**: detrás de ellos, a la izquierda, la barrera de estacas
  con amuletos (en su sitio nuevo, x 17–18; ver "El borde, jugable").
- **Luz:** P3 final del atardecer / hora azul. **Cámara:** empuje lento.
- **Vivo:** vaho de la grieta, luciérnagas en la boca, amuletos que se mecen, el farol del amigo.
- **Texto:** Tu amigo: "Aquí te encontré."
- **Sonido:** `title_night` entra (viento sobre la grieta, grillos); `voice_friend`.
- **Construir / reusar:** reusar P3, vaho; mover la barrera (ver abajo).

## El borde, jugable (P3)

### Qué hay en la sala
- **Suelo:** fila 12 (el aire de P3 es x 0–39, filas 0–11). La boca de la grieta es x 26–31, abajo (puerta `9` → G1.P).
- **El gólem aparece** en **x 22, fila 11**, de cara a la derecha. **El amigo** en **x 24,5**, en el labio (x 25), de
  cara a la grieta, con el farol en la mano y la mochila a la espalda.
- **La izquierda está cerrada a la vista:** la **barrera de estacas con amuletos** (`pueblo.md` § P3, la que hoy va en
  x 24–26) se **mueve a x 17–18** y se hace sólida: estacas torcidas, cuerda con piedras pálidas y hierbas, el cartel de
  aviso inclinado mirando al pueblo. Alto de colisión **por encima del salto máximo del gólem** (lo mide programación;
  sin techo invisible ni muro invisible: si no basta con las estacas, se suben las estacas). Se ve entera en pantalla
  desde la posición de inicio.
- **Detrás de la barrera**, en el camino del pueblo (capa Medio, x 4–14): los **tres faroles de guardias** de la
  viñeta 9, más cerca, quietos y parpadeando. Es la razón visible de no volver.
- **El campamento del amigo en P3** (`pueblo.md`, x 16–23: tienda, hoguera, mochila, farol) **desaparece**: nunca
  acampó arriba.

### Secuencia
1. **Entrada (franjas puestas, sin control).** Fundido desde negro 0,6 s. El gólem quieto y respirando; el amigo de
   espaldas, mirando abajo. Al segundo, se vuelve.
2. **Línea A** (Tu amigo): "Ya no puedo volver. Lo supe al soltarte." Avanza con botón.
3. **Línea B** (Tu amigo) **(propuesta: la razón)**: "De niño me dejaron ahí abajo. No les debo nada." Avanza con botón.
4. **El farol.** El amigo **tira su farol a la grieta** (gesto de lanzar, el farol cae en arco por x 27–29 y se pierde
   abajo). 1,2 s después, `land` pequeño y lejano y **una luz cálida sube por la boca de la grieta** (luz puntual ámbar
   abajo, fuera de cuadro; el vaho turquesa se tiñe de ámbar en su base). Así hay luz al llegar.
5. **Línea C** (Tu amigo): "Bajamos juntos." Avanza con botón.
6. **Al hombro** **(propuesta por recomendación del desarrollador)**: el gólem se agacha (0,4 s), el amigo trepa y se
   sienta en su **hombro**, el mismo anclaje que usa el campamento para lo que el gólem lleva encima (la cantimplora,
   `campamento-y-peticiones.md` § 5 regla 3). El gólem se incorpora. Total ≈ 1,2 s.
7. **Ahora juegas tú.** Las franjas salen en 0,8 s, el HUD entra en 0,4 s, aviso discreto del logro LIBRE. El jugador
   tiene el control completo, con el amigo al hombro.
8. **El salto.** El jugador anda 3–4 m a la derecha y salta o se deja caer en la boca (x 26–31). Si va a la izquierda,
   choca con la barrera; el amigo mira hacia los faroles y luego a la grieta (gesto, sin texto). No hay otro sitio a
   donde ir. Sin aviso de botón: la grieta iluminada es la pista.
9. **Paso a G1.** Al cruzar la puerta `9`: fundido a negro 1 s durante la caída; `land_heavy` lejano y bajo (0,4) en
   el negro; `prologue_theme` resuelve.

Duración de la parte guiada (1–6): ≈ 10 s más lo que tarde en pulsar. Jugable (7–8): 2–5 s.

**Por qué el control llega después del farol y no antes:** si el jugador se moviera desde el primer instante podría
saltar a la grieta antes de que el amigo tire el farol o se suba, y habría que inventar un caso para "baja sin él".
Así no hay forma de bajar solo y el único gesto jugable es el que importa: saltar con él.

### Llegada a G1
- Fundido desde negro 1,2 s. El gólem en su `P` (x 2, fila 15), aterrizado en `Rest()`, **con el amigo al hombro**.
- **El farol ya está en el suelo, encendido**, en el sitio de siempre del campamento (local x 0,6 del amigo = x 6,6 de
  sala): es lo que cayó primero. El charco de luz cálida del campamento (`luz-zonas.md`, "Luz local") ya brilla.
- Durante el fundido el amigo se baja del hombro (0,5 s), anda hasta el farol (≈ 2 s a 2,4 m/s), deja la mochila y se
  sienta junto a él: **fase E0 del campamento** (`campamento-y-peticiones.md` § 3.1). No dice nada; hablar con él da
  la entrada `hola`.
- El gólem se levanta con cualquier entrada, como al descansar. Control normal, HUD puesto. Sonido: `cave_drone`,
  `theme_grieta`, `corruption_hum` de la costra de la salida, como hoy.
- Se guarda aquí (primera partida guardada). Se marcan las banderas del prólogo (ver "Para programación").

## Saltar
- Desde cualquier viñeta (o la parte guiada del borde): fundido a negro 0,6 s, la música baja en ese tiempo, y se entra
  en el borde en el **paso 7**: el amigo ya al hombro, el farol ya abajo (luz subiendo por la grieta), franjas
  saliendo y HUD entrando. Logro LIBRE concedido. El jugador siempre da el salto.
- Nada se guarda durante el prólogo: si se cierra el juego antes de llegar a G1, la partida nueva lo vuelve a empezar.

## Texto total

| # | Quién | Español | English |
|---|---|---|---|
| V2 | Científico | Anota: tampoco hoy se ha resistido. | Write it down: he didn't fight back today either. |
| V6 | Científica | El núcleo se muere. Mañana abrimos al gigante. | The core is dying. Tomorrow we open up the giant. |
| V7 | Tu amigo | Nunca te has resistido. Matarte no arregla nada. | You've never fought back. Killing you won't fix anything. |
| V8 | Tu amigo | No eres malo. Te llevaré a donde te encontré. | You're not evil. I'll take you back to where I found you. |
| V9 | Tu amigo | ¡Por aquí! ¡Sígueme! | This way! Follow me! |
| V10 | Tu amigo | Aquí te encontré. | This is where I found you. |
| A | Tu amigo | Ya no puedo volver. Lo supe al soltarte. | I can't go back. I knew it when I set you free. |
| B | Tu amigo | De niño me dejaron ahí abajo. No les debo nada. **(propuesta)** | When I was small they left me down there. I owe them nothing. |
| C | Tu amigo | Bajamos juntos. | We go down together. |

9 frases, 66 palabras, ninguna de más de 10. Claves propuestas para `loc/{es,en}.json`: `prologue.v2`, `prologue.v6`
… `prologue.v10`, `prologue.edge.a|b|c`, y los nombres `prologue.speaker.lab_m` ("Científico" / "Scientist"),
`prologue.speaker.lab_f` ("Científica" / "Scientist"); `prologue.speaker` ("Tu amigo") se queda. **No las he añadido**
a los archivos de idioma: serían claves huérfanas hasta que exista el guion nuevo; las `prologue.line.1..13` actuales
se retiran cuando el nuevo `prologo-escena.json` las sustituya.

**La razón del amigo (línea B, propuesta):** de niño, el pueblo bajaba a los críos a la grieta a por piedras que brillan
(caben por las rendijas) y una vez **lo dejaron abajo**. Encaja con lo escrito: las piedras que le llevaba a la celda
"eran de aquí" (`pide-piedra`, canon del 2026-12-03); sabe moverse por la grieta porque es explorador desde niño; y el
**segundo recuerdo** (MEMORIA_2: "el amigo, pequeño, dormido sobre tu brazo de piedra", decidido el 2026-12-03) pasa a
contar quién lo cuidó aquella vez. El amigo no lo sabe al decir la línea B; el jugador lo entiende al recuperar el
recuerdo. No cambia ninguna línea existente. Arco del amigo: empieza con "No les debo nada" y acaba volviendo arriba a
contarles quién era el gólem (`final.md`, plano 5).

## Para programación (no he tocado código)

- **Retirar la lógica `amigo:arriba` / `amigo:abajo`** (`Camp.FriendUpFlag` / `FriendDownFlag` en `Camp.cs:90`,
  duplicadas en `ZoneGame.cs:56`). Usos a cambiar:
  - `RoomEntities.cs:430` (`FriendEntity.Build`, rama `away`: "solo el farol"): el amigo **se construye siempre** en
    G1.
  - `Camp.CampSet` (`Camp.cs:132`) y lo que dependa: la fase del campamento ya no depende de si está o no, sino de
    **E0 frente a E1** (ver `campamento-y-peticiones.md` § 3.1). Propuesta: una sola bandera `campamento:montado`, que
    se pone la primera vez que el gólem sale de G1 (el sitio de `ZoneGame.cs:989`, sin la condición de `FriendUpFlag`).
  - `ZoneGame.cs:2285` (fin del prólogo): quitar `FriendUpFlag` y `"P3:campamento"`.
  - `ZoneGame.cs:2199` (final): poner `campamento:montado` en vez de las dos banderas.
  - Partidas guardadas con `amigo:arriba` sin `amigo:abajo` (el jugador aún no había salido de G1): cargan en E0 con
    el amigo presente, que es lo correcto. Con `amigo:abajo`: tratar como `campamento:montado`.
- **`PrologueStory`** (reproductor de planos) sirve para las viñetas: hacen falta fundido por viñeta, franjas de
  cinemática, avance con botón y el "!" sobre el amigo; las señales de mover actores por puntos dejan de usarse.
  `prologo-escena.json` se rehace con las 10 viñetas.
- **El borde jugable** es P3 cargada como sala normal con una secuencia de entrada (pasos 1–6) y el amigo al hombro
  durante el control. Mover la barrera de estacas en `salas_pueblo.py` (x 17–18, sólida) y pasar el lint de salas.
- **El amigo al hombro en G1** hasta que se baja: un actor anclado al hombro (el ancla que ya usa `CampKit` para lo que
  lleva el gólem).
- **El set del título** (`Camped`, campamento arriba en el borde) contradice el canon nuevo: arriba nunca hubo
  campamento. Recomiendo que el título pase a ser **el borde vacío de noche, con la barrera y la luz cálida del farol
  subiendo desde la grieta** (lo decide arte; lo apunto aquí para que no se quede atrás).

## Cambios de diálogo (`amigo.json` y `loc/en.json`)

Aplicados (solo texto; ninguna condición tocada):

| Entrada | Español viejo → nuevo | English viejo → nuevo |
|---|---|---|
| `hola` línea 0 | "Al final he bajado. Hasta la entrada, no más." → **"El farol ha aguantado la caída. Nosotros también."** | "I came down in the end. Only as far as the entrance." → **"The lantern survived the fall. So did we."** |
| `pista-santuario` línea 0 | "Las lianas han vuelto. Hasta aquí arriba huele distinto." → **"Las lianas han vuelto. Hasta la entrada huele distinto."** | "The vines are back. Even up here it smells different." → **"The vines are back. Even the entrance smells different."** |

Revisadas y **sin cambio**: `hola` líneas 1–2 ("Yo me quedo aquí, junto a la luz…" ahora es el farol que tiró: encaja
mejor que antes); `pide-semilla` ("Arriba ya no crece nada": habla del pueblo, que él conoce); `pide-piedra`,
`pide-brujula`, `defecto`, `tras-guardian`. Las frases del prólogo viejo que lo dejaban arriba ("Yo no puedo bajar
contigo.", "Me quedo aquí, a la entrada.", "Vuelve y cuéntame lo que encuentres.") están en `loc/es.json` /
`en.json` como `prologue.line.11..13` y se van con el guion viejo (arriba). `final.line.1` ("Hasta aquí arriba ha
vuelto el color") se dice en G1 y "arriba" es respecto al núcleo: se queda.

Condiciones a quitar (programación): ninguna entrada de `amigo.json` usa `amigo:arriba` / `amigo:abajo`; solo el
código de arriba.

## Preguntas para el desarrollador

1. **La razón del amigo (línea B):** "De niño me dejaron ahí abajo. No les debo nada." ¿Te vale como canon? Ata el
   prólogo con el segundo recuerdo (el niño dormido sobre el brazo del gólem). Si no, alternativa más suave: "Me
   echaron del laboratorio por defenderte." (solo explica la traición, no el daño antiguo).
2. **¿Vuelve arriba en el final?** El plano 5 de `final.md` lo pone en el borde contando la leyenda al pueblo. Con el
   canon nuevo es su único regreso, después del sacrificio. Recomiendo mantenerlo (cierra el arco de "no les debo
   nada" a "les contaré quién eras"); la alternativa es acabar en G1, junto al altar.

## Historial

- 2026-12-02: prólogo jugable de 3 salas con sigilo → sustituido el mismo día por **escena contada** de 13 planos
  animados (~2 min): tres noches en la celda, huida por P2 con vecinos que huyen y guardias que se apartan, despedida
  en el borde ("Yo no puedo bajar contigo. Me quedo aquí, a la entrada.") y el gólem bajaba solo.
- El amigo se quedaba arriba; G1 la primera vez tenía solo su farol (`amigo:arriba`) y su campamento aparecía al
  volver (`amigo:abajo`, "Al final he bajado").
- 2026-12-04: el desarrollador lo rehace en viñetas quietas, añade la decisión de matar al gólem, el amigo como
  fugitivo que baja con él (al hombro, tras tirar su farol) y vive siempre en G1.
