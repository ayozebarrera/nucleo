# Los finales (guion en viñetas, 2026-12-04)

> Primera versión 2026-12-03 (rama `final`: un solo final, el de sacrificio, con movimiento guionizado). Rehecho el
> 2026-12-04 por decisiones del desarrollador: **(1) el final tiene elección y su consecuencia se ve** (A: el gólem se
> funde con el núcleo y el mundo se cura; B: no lo hace y el mundo queda condenado, el pueblo se lo buscó); **(2) los
> dos finales van en viñetas como el prólogo** (planos quietos y vivos, franjas, una frase por viñeta, avance con
> botón, saltar), y solo la elección en N3 es jugable; **(3) en los dos finales el amigo se queda en G1** (no sube al
> pueblo ni al borde) y **está feliz por el gólem**: fue libre, hizo lo que quiso y aprendió cosas. La consecuencia en
> el pueblo se ve en una viñeta sin él.
> Fuentes: `design/concepto.md` § Historia, `design/narrativa/prologo-escena.md` (reglas de las viñetas, borde jugable),
> `design/narrativa/campamento-y-peticiones.md` § 1 (el amigo vive en G1), `tools/design/salas_nucleo.py` (altar de N3).
> Lo marcado **(propuesta)** es mío; lo demás es decisión del desarrollador o ya existe.

## Reglas de las viñetas (las del prólogo)

Se aplican tal cual las "Reglas de la escena" de `prologo-escena.md`: viñetas quietas compuestas con el motor, vivas
solo en respiración, núcleo latiendo, polvo, faroles, vaho y empuje lento de cámara (3–4 %, nunca paneo); fundido
desde negro 0,6 s, a negro 0,5 s, 0,3 s de negro entre viñetas; **franjas de 40 px** arriba y abajo, sin HUD; una
frase por viñeta como mucho, sobre la franja inferior, 0,8 s después del fundido; **avance con botón** tras la
duración mínima; **saltar** manteniendo 1 s (`SkipHold`). Solo habla el amigo, con su nombre, "Orin" (`final.speaker`; se presenta en el campamento,
`campamento-y-peticiones.md` § 6.4; una partida que no le oyó presentarse ve sus líneas sin nombre); el gólem nunca.

Diferencias con el prólogo:
- **Las franjas entran en el momento de decidir** (ver "Cómo elige el jugador") y ya no salen: tras la última viñeta
  vienen los créditos sobre negro.
- **Saltar** lleva a los créditos; saltar los créditos lleva al título. La elección ya está registrada antes de la
  primera viñeta, así que saltar no cambia nada.
- Nadie anda por guion: lo que en la versión de 2026-12-03 era movimiento (el gólem andando al altar, la cámara que se
  alejaba) ahora es la parte jugable o un corte entre viñetas.
- **El amigo habla solo en las viñetas en que sale** (todas en G1). Las de N3 y la del pueblo van sin texto: la
  consecuencia se ve, no se dice.

---

## Final rehecho (2026-12-07) — manda sobre lo de 2026-12-04

> Del guion aprobado el 2026-12-07 (storyboard "El final, rehecho"), tras las notas del desarrollador: la escena era
> cutre, había raíces flotando, la elección no se veía ("no hay decisión salvo apretar la E") y las viñetas estaban
> quietas. Lo de abajo de esta sección (2026-12-04) queda como historia donde no coincida.

### La elección se ve (N3)

- **Cuándo:** el altar despierta a 3 m (igual que antes). Al llegar a él, despierto, se abre la **pantalla de
  elección** (`FinalChoiceMenu`, `ZoneGame.Final.cs`). Se dibuja con `PixelUi` (reglas de `design/arte/ui-estilo.md`):
  la sala se oscurece al 45 % y **sigue viéndose**; arriba, pequeña, "Delante, el núcleo. Detrás, el farol."; en
  grande, dos losas (`Slab` / `SlabLit`) con su título a escala 2 y su línea debajo; la elegida lleva el cristal del
  cursor y un surco que se llena; abajo, en `Dim`, los controles.
- **Orden de las opciones:** **VOLVER a la izquierda y SACRIFICIO a la derecha**, como están en la sala (la puerta de
  N2 queda a la izquierda y el altar a la derecha). El storyboard las dibujaba al revés; se cambió para que izquierda
  sea "hacia la puerta" y derecha "hacia el altar". Al abrirse, marcada SACRIFICIO (el gólem acaba de llegar al altar).
- **Colores:** SACRIFICIO en lila (`PixelUi.Lilac` f29be6 / `LilacLight` ffd6f7, rampa `Corrupt` de la paleta: el
  núcleo); VOLVER en ámbar (`Amber` / `AmberLight`, el farol de Orin).
- **Controles:** izquierda / derecha (teclado y mando) cambian la marcada; **mantener interactuar 1 s** confirma
  (al soltar antes, el surco se vacía en 0,25 s; la pulsación que la reabre no cuenta). **Esc / B del mando** la
  cierra; **mantener una dirección 0,7 s** más allá del toque, o alejarse del altar, también (el gólem echa a andar).
  Cerrada, el aviso "Pulsa E para elegir" la reabre, o volver a acercarse tras alejarse. En el esquema clásico,
  arriba vale como interactuar (roadmap 0ai).
- **La sala responde:** la opción marcada hace crecer su luz: el altar (lila, late con el núcleo del gólem) o la
  puerta (ámbar); al llenar el surco crece más.
- **Salir por la puerta ya no elige nada** (antes era el final B).
- **El gesto (1,5 s, jugable, sin corte):** SACRIFICIO → el gólem se arrodilla y se encaja en el altar, su núcleo pasa
  de ámbar a blanco; VOLVER → da la espalda al altar y echa a andar hacia la luz ámbar de la puerta. Después entran
  las franjas (0,5 s) y empiezan las viñetas.
- **La partida:** igual que antes: `fin:sacrificio` / `fin:sobrevive`, `fin:completado` y la llave `FINAL`, guardados
  **antes** de la primera viñeta. Los dos finales se pueden elegir siempre (B ya no es "solo la primera vez": lo era
  porque salir de N3 es frecuente).
- **Ajustes:** `Resources/final-eleccion.json` (`confirmSeconds`, `walkAwaySeconds`, `drainSeconds`,
  `gestureSeconds`, `dim`, `highlightBoost`, colores de altar y puerta). QA: `-nucleoChoicePick b@6.5,a@8` (marca esas
  opciones a esos segundos) y `-nucleoAltarHold <s>` (mantiene interactuar desde ese segundo).

Las olas del final (A2, A3, A5) no usan el golpe de purificar (anillo y polvo blanco): sueltan motas de la paleta (`f2d27a`, `ffd6f7`, `fffbe3`).

### Nada flota

Las raíces grises de N3 (`FinalAltarLook`) **nacen de la roca**: la mitad tumbadas por el suelo con la base hundida
en él, la otra mitad saliendo de la pared del fondo; todas acaban en el altar. Las que colgaban del techo y
terminaban en el aire se han quitado. Al latir se **estiran** hacia el altar (la base no se despega); en A2 se
deshacen en motas **desde la punta hacia la roca**; en B1 las del suelo avanzan un palmo hacia la puerta. El brillo
del altar de G1 (A4, A8) era un halo redondo: ahora es el contorno del propio altar crecido en escalones (luces-emisor).

### Viñetas vivas

Las mismas reglas del prólogo (fundidos, franjas, una frase, avance con botón, saltar manteniendo 1 s), con encuadres
más cerrados para que se lean las poses (los personajes nunca se encogen ni giran: se acerca la cámara). Lo que se
mueve en cada una:

- **Orin** anima con poses clave (`Resources/orin-anim.json`, `OrinAnim`, mismo formato de clips que
  `golem-anim.json`): de espaldas, girarse, mirar abajo, arrodillarse y acercar la mano sin tocar, secarse la cara
  con la manga, pasar los dedos por los dibujos, apoyarse y cerrar los ojos, levantarse de un salto y pararse a medio
  paso, soltar el aire, la mano en el pecho, dar palmadas en el suelo. Camina con su paso cuando el guion lo pide.
- **Musgo** con su propio sistema: arrodillado en el altar (curl), andar, sentarse, y poses mantenidas de
  `golem-anim.json` (`sceneBow`: la cabeza baja; `sceneLookHand`: mira la mano en su pecho). Su núcleo cambia de
  color y de ritmo dentro del plano.
- **Las dos luces:** el núcleo (lila y blanco) y el farol (ámbar). En A el núcleo blanquea y el color vuelve; en B el
  campamento se apaga (preset de luz `apagado`, fundido dentro del plano) hasta que quedan el farol y el núcleo.

| # | Sala | Dura | Qué se mueve | Frase |
|---|---|---|---|---|
| A1 · Se encaja | N3 | 5 s | Musgo de rodillas, el pecho contra el altar; las raíces (suelo y pared) se tensan hacia él a cada latido; su núcleo pasa de ámbar a blanco. | — |
| A2 · La ola | N3 | 6 s | La ola sale del altar; las raíces se deshacen en motas desde la punta; vuelve la luz; el núcleo se apaga: piedra con su musgo. | — |
| A3 · Arriba | G1 | 5 s | Orin de espaldas junto al farol; el color baja; se gira despacio y mira abajo. | final.line.1 |
| A4 · El altar late | G1 | 5 s | El altar late con la luz de Musgo; Orin arrodillado acerca la mano y se para sin tocarlo. | final.line.2 |
| A5 · El pueblo | P2 | 6 s | Amanece: el cielo pasa de la noche a azul claro con horizonte dorado y nubes rosas (cue `room sky`), la luna y las estrellas se ponen (`moon-set`), luz y bruma cálidas (`amanecer`); las raíces de las fachadas se deshacen en motas; los faroles y ventanas se encienden uno a uno. | — |
| A6 · Su sitio | G1 | 5 s | Orin sentado junto al sitio de Musgo, vacío y con hierba; se seca la cara con la manga. | final.a.free |
| A7 · Los dibujos | G1 | 5 s | Orin pasa los dedos por los dibujos de la cuerda, andando despacio a lo largo. | final.chose |
| A8 · Compañía | G1 | 6 s | Orin sentado, la espalda en el altar que late; se recuesta y cierra los ojos. | final.a.end |
| B1 · La espalda | N3 | 5 s | Musgo anda hacia la luz ámbar de la puerta; detrás, el altar se apaga y las raíces del suelo avanzan. | — |
| B2 · Llega | G1 | 6 s | Musgo entra en el campamento; Orin se levanta de un salto, se acerca y se para a medio paso. | final.b.back |
| B3 · Lo mira | G1 | 5 s | Musgo baja la cabeza, el núcleo late despacio; Orin suelta el aire y sonríe a medias. | final.b.see |
| B4 · El pueblo | P2 | 6 s | No amanece: gris casi total, el cielo va a piedra gris y la luz se apaga con los faroles (`apagado`); la luna sigue; raíces grises suben por las fachadas; los faroles se apagan uno a uno. A5 y B4 deben leerse opuestos de un vistazo. | — |
| B5 · Tu pecho | G1 | 5 s | La mano de Orin en el pecho de Musgo, que la mira; el núcleo late bajo ella. | final.b.respect |
| B6 · Dos luces | G1 | 7 s | Orin, sentado, da palmadas en el suelo; Musgo se acerca y se sienta; el campamento se apaga y quedan el farol y el núcleo. | final.b.place |

Los datos los escribe `tools/design/final_escenas.py` (A ~48 s, B ~38,5 s sin contar las esperas del botón).

### Sin presentación de Orin

Si se llega a N3 sin `orin:presentado`, las frases que dicen "Musgo" usan su variante sin nombre (`<clave>.anon`,
`StoryText.Anonymous`): `final.a.free.anon` "No te merecíamos. Ninguno." / "We didn't deserve you. None of us.",
`final.b.back.anon` "¿Qué ha pasado?" / "What happened?", y en la pantalla `final.choice.b.sub.anon` "Volver al
campamento…" / "Go back to the camp…" (sin "Orin"). El nombre del que habla ya se ocultaba (`Orin.Label`).

### Música

Se mantienen `ending_theme` y `ending_theme_gris` (60 s, en bucle, siguen en los créditos). Las escenas nuevas duran
casi lo mismo que las anteriores (~48 s y ~38,5 s más las esperas), así que no se han recortado: la resolución del
tema A cae al final de la escena o entrando en los créditos. Sin escuchar (ver "Pendiente").

---

## Final con elección (2026-12-04, sustituido en la elección y las viñetas por el de 2026-12-07)

### 1. Cómo elige el jugador (sin menú, por acción)

**El lugar.** N3 (El núcleo) tiene dos salidas posibles para la historia: **el altar**, al fondo, y **la puerta por la
que entró** (la de N2). Nada más en la sala.

**La frase antes (G1).** Cuando cae el jefe de N2 (La Sombra del núcleo) y se abre la puerta de N3, el amigo tiene una
entrada nueva en el campamento, `fin_cerca`, la última de la partida **(propuesta)**:

| es | en |
|---|---|
| Hagas lo que hagas abajo, aquí tienes sitio. | Whatever you do down there, there's a place here. |

No explica nada: dice que hay algo que hacer abajo y que volver es legítimo. Si el jugador no pasa por G1, la sala
basta (siguiente punto); la frase es refuerzo, no requisito.

**La señal en N3: el altar despierta.** Al entrar, el altar está gris como el resto. Cuando el gólem se acerca a
**3 m** del altar, **despierta** (una vez por visita):
- el núcleo del gólem y el altar **laten a la vez** (eco de "Ese altar late igual que tu pecho" y de la viñeta 5 del
  prólogo, "Brillan igual");
- las raíces grises de la sala **se tensan hacia el altar** (pulso lento, como si tiraran);
- a la vez, **la puerta de atrás se tiñe de luz cálida** de farol (la luz del amigo, el ámbar del campamento): las dos
  luces del mundo del gólem, una delante y otra detrás. Esa es la pregunta, sin texto.

**A · Fundirse (sacrificio).** El gesto es el de los descansos ("se encaja en un altar, se colapsa y se ilumina"),
pero **mantenido**: con el botón de interactuar **mantenido 2 s** el gólem se arrodilla, se encaja poco a poco y el
núcleo sube de brillo; **soltar antes cancela** y el gólem se levanta. Así nadie se sacrifica por costumbre de
descansar. Al completarse los 2 s entran las franjas (0,5 s) y empieza el final A. Aviso propio de mantener
("Mantén E para fundirte con el corazón", con la tecla en uso; en el esquema clásico vale mantener arriba, roadmap 0ai).

**B · Darse la vuelta (sobrevivir).** Con el altar despierto en esta visita, **salir por la puerta de N2**
(**decidido por el desarrollador, 2026-12-04**). Al cruzar la puerta, en lugar de cargar N2, entran las franjas y
empieza el final B. Si el gólem sale sin haber despertado el altar, no pasa nada: es una salida normal.

**Qué pasa con la partida** (en línea con Hollow Knight):
- La elección se registra y se guarda **antes** de la primera viñeta (`fin:sacrificio` o `fin:sobrevive`, más
  `fin:completado` y la llave `FINAL`): cerrar el juego durante la escena no la deshace.
- Tras los créditos, el título. **Al cargar**, el gólem vuelve a su último descanso (N1) y puede seguir explorando.
  **El mundo jugable queda como está tras cualquier final** (**decidido por el desarrollador, 2026-12-04**): el final
  se ve en viñetas, no se vive en las salas.
- **Se puede ver el otro final:** volver a N3 y elegir lo contrario. El final A se reproduce cada vez que se elige
  (el gesto es deliberado, y se puede saltar); el B, **solo la primera vez** (salir de N3 es frecuente y repetirlo
  cansaría). Visto el B, la puerta de N3 vuelve a ser una puerta.
- La ranura del título lleva un icono por final visto (ver "Para programación"): el progreso se lee en la marca.

### Tono del amigo en los dos finales

El amigo **está feliz por el gólem**. Lo liberó para que fuera libre, y lo ha sido: bajó, hizo lo que quiso, recordó y
aprendió (los dibujos de la cuerda del toldo son la prueba). En A celebra que eligiera darse; en B celebra que vuelva.
**Nunca reprocha nada al gólem.** En B la condena del pueblo **se ve** (viñeta sin él) y no se comenta con rencor. Las
dos escenas comparten dos frases a propósito: lo que el amigo piensa del gólem no depende de lo que eligió.

### 2. Final B: condenados (viñeta a viñeta, ~40 s + botón)

**Quién está.** El gólem vuelve a G1 y el amigo le recibe. Nadie sube: arriba es donde lo encadenaron, y el amigo vive
abajo desde el prólogo. El pueblo aparece en una sola viñeta, sin ellos.

**Tono:** cálido. El gólem no ha fallado a nadie; el pueblo se lo buscó, y eso solo lo cuenta la imagen. La última
imagen son dos luces juntas en un mundo gris, y el amigo contento de tenerlo cerca.

**Música:** `ending_theme_gris` **(nuevo, sintetizado)**: el motivo del prólogo solo y lento, la respuesta sin
campanas ni coro, y el motivo **sin resolver** (se queda en la dominante): la pregunta del mundo queda abierta, pero en
mayor y sin disonancia, para que no suene a castigo del gólem. Suena durante escena y créditos.

| # | Sala | Dura | Qué pasa | Frase (es / en) |
|---|---|---|---|---|
| B0 · Negro | — | 1,5 s | Las franjas ya han entrado al cruzar la puerta. Entra `ending_theme_gris` (fundido 2 s). | — |
| B1 · La espalda | N3 | 5 s | Encuadre desde el altar: el gólem en la puerta, de espaldas, con la luz cálida de la puerta delante. El altar, al fondo, **se apaga** durante la viñeta (vivo); las raíces grises avanzan un palmo hacia la puerta. Sonido nuevo `altar_fade`. | — |
| B2 · Has vuelto | G1 | 6 s | El campamento con todo lo que ha crecido. El gólem en su sitio; el amigo de pie junto al farol, sonriendo. **Raíces grises bajan por las paredes** de G1; el altar K, apagado. | ¡Has vuelto! Fuiste libre todo el camino. / You're back! You were free the whole way. |
| B3 · Los dibujos | G1, primer plano | 5 s | El amigo junto a la cuerda del toldo, señalando los dibujos de los recuerdos del gólem. | Mira todo lo que aprendiste ahí abajo. / Look at everything you learned down there. |
| B4 · El pueblo | P2, de lejos | 6 s | **Sin el amigo ni el gólem.** El pueblo visto desde el camino: **la corrupción gris ha subido hasta él**, raíces por las fachadas y los tejados, color apagado. Vivo: los faroles **se apagan uno a uno** durante la viñeta. | — |
| B5 · Tu pecho | G1, primer plano | 5 s | La mano del amigo sobre el pecho del gólem; el núcleo late. Lo único con color junto al farol. | Nunca te has resistido. Esta vez decidiste tú. / You never fought back. This time, you chose. |
| B6 · Dos luces | G1 | 6 s | El campamento ya gris. El amigo sentado junto al gólem, apoyado en él; **el farol y el núcleo son las dos únicas luces**. Se queda la imagen. | Aquí tienes sitio. Siempre lo tuviste. / There's a place here. There always was. |
| B7 · Negro | — | 1,5 s | Negro → créditos. | — |

Cuatro frases, ninguna de más de 10 palabras en ninguna lengua. Ecos: B2 → el prólogo ("No eres malo. Te llevaré a
donde te encontré": fue libre desde ahí); B3 → los dibujos del campamento (`campamento-y-peticiones.md` § 1); B5 →
"Nunca te has resistido" (prólogo, viñeta 7), girado: resistirse no, elegir sí; B6 → `fin_cerca` ("aquí tienes sitio").
B3 y B5 son las mismas frases que A7 y A8.

**Créditos de B:** el mismo rollo con `ending_theme_gris`; solo cambia la última línea: "Gracias por volver con él." /
"Thanks for coming back with him." (en A sigue "Gracias por bajar con él.").

**Salas:** todo reusa N3, G1 y P2. Lo nuevo es la corrupción gris en G1 y P2 (la señal `room corrupt` ya existe para
N3; hay que comprobar que sirve con los biomas `grieta` y del pueblo), las raíces por las fachadas de P2 (mismo kit de
raíces de la corrupción) y los faroles que se apagan.

### 3. Final A rehecho en viñetas (~50 s + botón)

Cambios respecto al 2026-12-03: (a) viñetas en vez de movimiento: el gólem ya no anda al altar por guion (eso lo ha
hecho el jugador) y la cámara no se aleja; (b) una frase por viñeta; (c) **el amigo no sube al borde**: se queda en
G1, y el pueblo curado se ve en una viñeta sin él; (d) tono **feliz por el gólem**: fuera "No vas a volver. Ya lo sé."
y las frases de contar la leyenda (4–6); quedan la 1 y la 2, y entran tres nuevas.

| # | Sala | Dura | Qué pasa | Frase (es / en) |
|---|---|---|---|---|
| A0 · Negro | — | 1,5 s | Las franjas ya han entrado al completar el gesto. Entra `ending_theme`. | — |
| A1 · Encajado | N3 | 5 s | El gólem acurrucado sobre el altar (`Rest()`), el núcleo al máximo; la sala entera gris, las raíces tensas hacia él. Vivo: núcleo latiendo rápido, polvo. `altar_pickup`. | — |
| A2 · La ola | N3 | 6 s | Mismo encuadre después de la **ola de purificación**: color y movimiento de vuelta, luz `alba`, motas de luz subiendo donde estaban las raíces. `purify_slam` al entrar. | — |
| A3 · El color | G1 | 5 s | El campamento con todo lo que ha crecido, en color. El amigo de pie mirando abajo, sonriendo. | ¿Lo notas? Hasta aquí arriba ha vuelto el color. / Feel it? Even up here, the colour is back. |
| A4 · El altar late | G1, primer plano | 5 s | El altar K **late con la luz ámbar del gólem**; el amigo a su lado, con la mano cerca. | Ese altar late igual que tu pecho. / That altar beats just like your chest. |
| A5 · El pueblo | P2, de lejos | 6 s | **Sin el amigo.** El pueblo visto desde el camino, **con color**: la ola llega hasta él, las raíces de los bordes se deshacen en motas, los faroles encendidos. Luz `alba`. | — |
| A6 · Fuiste libre | G1 | 5 s | El amigo sentado junto al farol; al lado, el sitio del gólem, vacío y en color. Él sonríe. | Fuiste libre hasta el final. Me alegro mucho. / You were free to the end. I'm so glad. |
| A7 · Los dibujos | G1, primer plano | 5 s | El amigo junto a la cuerda del toldo, mirando los dibujos de los recuerdos del gólem. | Mira todo lo que aprendiste ahí abajo. / Look at everything you learned down there. |
| A8 · Compañía | G1 | 6 s | El amigo sentado, apoyado en el altar K, que late ámbar a su lado: le hace compañía. Se queda la imagen. | Nunca te has resistido. Esta vez decidiste tú. / You never fought back. This time, you chose. |
| A9 · Negro | — | 1,5 s | Negro → créditos. | — |

Cinco frases, ninguna de más de 10 palabras. Ecos: A3 y A4 como antes ("¿Ves ese altar? Brilla igual que tu pecho",
`amigo.json`, y la viñeta 5 del prólogo); A6 → la huida del prólogo (lo soltó para esto); A7 → los dibujos;
A8 → "Nunca te has resistido" (prólogo, viñeta 7), girado; el corazón del título lo cuenta la imagen (el altar que
late con la luz del gólem). A7 y A8 son las mismas frases que B3 y B5.

### 4. Para programación (no he tocado código ni datos)

- **Datos:** `final-escena.json` se rehace en el formato de viñetas de `prologo-escena.json` (A0–A9). Nuevo
  `final-b-escena.json` (B0–B7). Frases con `loc:` como ahora. Claves **(propuesta)**: `final.line.1` y `final.line.2`
  se quedan (A3, A4); `final.line.3..6` se borran; nuevas `final.a.free` (A6), `final.learned` (A7/B3, compartida),
  `final.chose` (A8/B5, compartida), `final.b.back` (B2), `final.b.place` (B6) y `amigo.fin_cerca`. Créditos: misma
  `creditos.json` con la última línea por final (`credits.last.a` / `credits.last.b`). El test de "ninguna frase de
  más de 10 palabras" debe cubrir las nuevas claves.
- **Banderas y llaves:** `fin:sacrificio` (A), `fin:sobrevive` (B); se mantienen `fin:completado` y la llave `FINAL`
  (cualquiera de los dos). Partidas guardadas con `FINAL` sin ninguna de las dos nuevas: tratar como `fin:sacrificio`
  (era el único final).
- **N3:** el altar **ya no dispara el final al tocarlo** (hoy `AltarEntity` → `GiveRoomKeys` da `FINAL`). Nuevo
  estado de sala "altar despierto" (radio 3 m, una vez por visita, no se guarda): latido sincronizado con el núcleo del
  gólem, raíces tensas, luz cálida en la puerta de N2. Gesto de **mantener 2 s** con cancelación al soltar → A. Cruzar
  la puerta de N2 con el altar despierto y sin `fin:sobrevive` → B. A se repite siempre que se elija; B solo una vez.
- **Después del final:** nada del mundo jugable cambia; se carga en el último descanso (N1).
- **Reproductor:** el mismo de las viñetas del prólogo (`PrologueStory` adaptado: fundidos, franjas, avance con botón,
  `SkipHold`). Diferencia: las franjas entran al decidir y no salen; `onFinish` → créditos → título. Dejan de usarse
  en el final: `giant hide|show` y los movimientos de actor. Nuevas: `altar wake`, `altar fade`, `room corrupt` en
  G1/P2, `room wave` en P2 (pueblo curado), faroles que se apagan (P2, B4). P3 ya no sale en los finales.
- **Amigo:** entrada `fin_cerca` en `amigo.json`, condición: N2 derrotado y sin `fin:*`; última entrada de la partida.
  Poses nuevas para viñetas: sonriendo de pie, sentado apoyado (en el gólem / en el altar), señalando los dibujos.
- **Audio (sintetizado):** `ending_theme_gris` (motivo sin resolver, en mayor), `altar_fade`.
- **Título después de cada final** **(propuesta; lo decide arte)**: el set del título es el borde de P3 de noche.
  Tras A: color, barrera sin raíces, luz ámbar subiendo de la grieta. Tras B: raíces grises por la barrera y la boca,
  y la misma luz cálida subiendo (el farol y el gólem siguen ahí abajo). Si ha visto los dos, manda el último visto.
  Ranura: en vez de "Fin · <zona>", **un icono por final visto** (núcleo encendido = A, farol = B), con la zona del
  último descanso.
- **QA:** `-nucleoEnding [a|b] [scene|credits]` en lugar de `-nucleoEnding [scene|credits]`. Evidencia en
  `production/qa/evidence/final/`: una captura por viñeta de cada final y las dos variantes del título.

### 5. Decisiones del desarrollador (2026-12-04)

1. **B empieza al cruzar la puerta de N3** con el altar despierto (no al volver a G1).
2. **El mundo jugable queda como está** tras cualquier final (como Hollow Knight).
3. **El amigo se queda en G1 en los dos finales**; el pueblo se ve sin él.
4. **El amigo está feliz por el gólem en los dos finales**; sin reproches; la condena del pueblo se ve, no se dice.

---

## Localización

El final usa el mecanismo que ya existe (`Loc`, tablas planas `es`/`en`): las líneas y el nombre del que habla se
escriben `loc:clave` en los datos y se resuelven al empezar (`StoryText.Localize`), antes de medir cuánto dura cada
línea. "Mantén para saltar" está en la tabla (`ui.story.hold_skip`).

## Créditos (`Assets/Nucleo/Data/creditos.json`, ~33 s)

Generados por `tools/design/creditos.py` desde el párrafo "Texto para los créditos del juego" de `Assets/Art/CREDITS.md`
(una frase por línea, sin traducir: son atribuciones de licencia) más los créditos del proyecto. Un test comprueba que
siguen llevando a todos los autores de `CREDITS.md`: si se edita, volver a ejecutar el script.

Orden: el logo tallado del título (`PixelUi.CarvedTitle`, con el núcleo latiendo) · Un juego de: Capua Studios · Música y
sonido: sintetizados por código · Letra e interfaz: dibujadas en código · Modelos y efectos de terceros (CREDITS.md) ·
"Sin imágenes ni sonidos de IA generativa" (en `Dim`) · la última línea según el final ("Gracias por bajar con él" /
"Gracias por volver con él"). Suben sobre negro a 22 px/s en la rejilla de 640×360; la última línea se para en el centro
4 s y funde a negro. Después, el título.

## Música

- **A:** `ending_theme` (60 s, 60 BPM, `tools/audio/synth/gen_music.py`): el motivo solo y lento como en
  `prologue_theme`, luego la respuesta (La–Mi–Re–Fa#) con campanas sobre Re–Sol–Re, y por fin el motivo **resuelto en
  la tónica** (La–Mi–Fa#–Re) con coro: la pregunta abierta del prólogo se cierra. Acorde de Re mantenido al final.
- **B:** `ending_theme_gris` (nuevo): mismo tempo; motivo y respuesta sin campanas ni coro; el motivo se corta antes de
  resolver, en mayor. La pregunta se queda abierta, sin sonar a castigo.

## Código (estado del 2026-12-03, a revisar con la sección 4)

- Lógica pura (`Assets/Nucleo/Scripts/Gameplay/Ending.cs`, probada en EditMode en `EndingTests`): `EndingRules`
  (dispara/completa), `EndingFlow` (máquina de estados Escena → Créditos → Hecho), `CreditsData` / `CreditsRoll`,
  `StoryText` (resolución `loc:`). `EndingRules` tendrá que distinguir A y B.
- La escena la reproduce `PrologueStory` con otro guion y un `onFinish`; `CreditsScreen` dibuja el rollo con
  `PixelUi`; `ZoneGame.StartEnding` lo encadena todo y vuelve al título.

## Pendiente / provisional

- **N3** es una sala de bloques con un altar genérico (arte-final, 2026-12-05: ya tiene el corazón del gigante al fondo, detrás del altar, latiendo; `design/arte/luz-zonas.md`). El gólem se encaja sobre el
  altar en vez de fundirse con un núcleo. La luz cálida de la puerta de N2 y el latido del altar son lo mínimo para que
  la elección se lea; si N3 se rehace, la elección debe seguir siendo "delante el altar, detrás la luz del amigo".
- **Créditos con nombres propios:** solo "Capua Studios". Los nombres de personas los decide el desarrollador
  (`PROJECT` en `tools/design/creditos.py`).
- La corrupción gris en el pueblo (B4) es la primera vez que la corrupción aparece arriba: arte debe confirmar que las
  raíces se leen sobre fachadas y tejados. P2 "de lejos" necesita un encuadre abierto que hoy no existe (cámara fija
  en el camino).

## Historial

- 2026-12-03: un final (sacrificio), ~55 s, 6 planos con movimiento guionizado, en `final-escena.json` (rama `final`).
- 2026-12-04 (mañana): revisado con el prólogo nuevo (el amigo baja con el gólem y vive en G1).
- 2026-12-04: final con elección (A/B) y los dos en viñetas.
- 2026-12-04 (tarde): el amigo se queda en G1 en los dos finales y está feliz por el gólem; el pueblo se ve sin él;
  B empieza en la puerta de N3; el mundo jugable no cambia tras el final.
- 2026-12-06: el amigo se llama Orin y el nombre sale sobre sus líneas en los dos finales; el gólem es Musgo (Moss).
