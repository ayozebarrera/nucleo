# Los finales (guion en viñetas, 2026-12-04)

> Primera versión 2026-12-03 (rama `final`: un solo final, el de sacrificio, con movimiento guionizado). Rehecho el
> 2026-12-04 por dos decisiones del desarrollador: **(1) el final tiene elección y su consecuencia se ve** (A: el gólem
> se funde con el núcleo y el mundo se cura; B: no lo hace y el mundo queda condenado; en los dos el amigo vuelve
> arriba a contar lo que ha hecho), y **(2) los dos finales van en viñetas como el prólogo** (planos quietos y vivos,
> franjas, una frase por viñeta, avance con botón, saltar). Solo la elección en N3 es jugable.
> Fuentes: `design/concepto.md` § Historia, `design/narrativa/prologo-escena.md` (reglas de las viñetas, borde jugable),
> `design/narrativa/campamento-y-peticiones.md` § 1 (el amigo vive en G1), `tools/design/salas_nucleo.py` (altar de N3).
> Lo marcado **(propuesta)** es mío; lo demás es decisión del desarrollador o ya existe.

## Reglas de las viñetas (las del prólogo)

Se aplican tal cual las "Reglas de la escena" de `prologo-escena.md`: viñetas quietas compuestas con el motor, vivas
solo en respiración, núcleo latiendo, polvo, faroles, vaho y empuje lento de cámara (3–4 %, nunca paneo); fundido
desde negro 0,6 s, a negro 0,5 s, 0,3 s de negro entre viñetas; **franjas de 40 px** arriba y abajo, sin HUD; una
frase por viñeta como mucho, sobre la franja inferior, 0,8 s después del fundido; **avance con botón** tras la
duración mínima; **saltar** manteniendo 1 s (`SkipHold`). Solo habla el amigo ("Tu amigo"); el gólem nunca.

Diferencias con el prólogo:
- **Las franjas entran en el momento de decidir** (ver "Cómo elige el jugador") y ya no salen: tras la última viñeta
  vienen los créditos sobre negro.
- **Saltar** lleva a los créditos; saltar los créditos lleva al título. La elección ya está registrada antes de la
  primera viñeta, así que saltar no cambia nada.
- Nadie anda por guion: lo que en la versión de 2026-12-03 era movimiento (el gólem andando al altar, la cámara que se
  alejaba) ahora es la parte jugable o un corte entre viñetas.

---

## Final con elección (2026-12-04)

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
descansar. Al completarse los 2 s entran las franjas (0,5 s) y empieza el final A. Mismo aviso de botón que los demás
altares, sin texto añadido.

**B · Darse la vuelta (sobrevivir).** Con el altar despierto en esta visita, **salir por la puerta de N2**. Al cruzar
la puerta, en lugar de cargar N2, entran las franjas y empieza el final B. Si el gólem sale sin haber despertado el
altar, no pasa nada: es una salida normal.

**Qué pasa con la partida** (recomendación, en línea con Hollow Knight):
- La elección se registra y se guarda **antes** de la primera viñeta (`fin:sacrificio` o `fin:sobrevive`, más
  `fin:completado` y la llave `FINAL`): cerrar el juego durante la escena no la deshace.
- Tras los créditos, el título. **Al cargar**, el gólem vuelve a su último descanso (N1) y puede seguir explorando; el
  mundo jugable no cambia con el final (como en HK: el final se ve, no se vive) **(pregunta 2)**.
- **Se puede ver el otro final:** volver a N3 y elegir lo contrario. El final A se reproduce cada vez que se elige
  (el gesto es deliberado, y se puede saltar); el B, **solo la primera vez** (salir de N3 es frecuente y repetirlo
  cansaría). Visto el B, la puerta de N3 vuelve a ser una puerta.
- La ranura del título lleva un icono por final visto (ver "Para programación"): el progreso se lee en la marca.

### 2. Final B: condenados (viñeta a viñeta, ~45 s + botón)

**Quién sube.** **El gólem vuelve a G1 con el amigo, pero solo el amigo sube** al pueblo. Justificación: arriba es
donde lo encadenaron y lo iban a abrir; subirlo sería entregarlo otra vez, y el amigo lo liberó precisamente para que
no pasara. El que tiene algo que contar es el amigo (lo que hizo: soltarlo). Luego **vuelve abajo**, con él: es el
eco del "Bajamos juntos" del prólogo, y deja al gólem acompañado y sin culpa. El castigo lo ve el pueblo, no el gólem.

**Tono:** el gólem no ha fallado a nadie; el pueblo se lo buscó encadenando y abriendo a lo único que podía salvarlo.
Triste, no amargo: la última imagen son dos luces juntas en un mundo gris.

**Música:** `ending_theme_gris` **(nuevo, sintetizado)**: el motivo del prólogo solo y lento, la respuesta sin
campanas ni coro, y el motivo **sin resolver** (se queda en la dominante, La–Mi–Re… y silencio): la pregunta del
prólogo queda abierta. Suena durante escena y créditos.

| # | Sala | Dura | Qué pasa | Frase (es / en) |
|---|---|---|---|---|
| B0 · Negro | — | 1,5 s | Las franjas ya han entrado al cruzar la puerta. Entra `ending_theme_gris` (fundido 2 s). | — |
| B1 · La espalda | N3 | 5 s | Encuadre desde el altar: el gólem en la puerta, de espaldas, con la luz cálida de la puerta delante. El altar, al fondo, **se apaga** durante la viñeta (vivo); las raíces grises avanzan un palmo hacia la puerta. Sonido nuevo `altar_fade` (el pulso del altar que se pierde). | — |
| B2 · Has vuelto | G1 | 6 s | El campamento con todo lo que ha crecido. El gólem sentado en su sitio; el amigo de pie junto al farol, mirándole. **Raíces grises bajan por las paredes** de G1; el altar K, apagado. | Has vuelto. No te voy a pedir nada más. / You came back. I won't ask you for anything else. |
| B3 · Tu pecho | G1, primer plano | 5 s | La mano del amigo sobre el pecho del gólem; el núcleo late. Es lo único con color del plano junto al farol. | Nunca les debiste nada. Ni el corazón. / You never owed them anything. Not even your heart. |
| B4 · Subir | P3, hora azul | 5 s | El amigo **solo** en el labio de la grieta, de cara al pueblo. Raíces grises salen de la boca de la grieta y trepan por la barrera de estacas; de los tres faroles de guardias del camino, uno ya está apagado. | Voy a contarles lo que hice. / I'm going to tell them what I did. |
| B5 · El pueblo | P2, de lejos | 6 s | El pueblo visto desde el camino, abierto: **la corrupción gris ha subido hasta él**, raíces por las fachadas y los tejados, color apagado. Vivo: un farol se apaga durante la viñeta. El amigo pequeño, de espaldas, en el camino. | Encadenasteis al único que podía salvaros. / You chained the only one who could save you. |
| B6 · Me quedo | G1 | 6 s | El campamento ya gris. El amigo sentado junto al gólem; **el farol y el núcleo del gólem son las dos únicas luces**. Se queda la imagen. | Ya se lo he dicho. Me quedo contigo. / I told them. I'm staying with you. |
| B7 · Negro | — | 1,5 s | Negro → créditos. | — |

Cinco frases, ninguna de más de 10 palabras en ninguna lengua. Ecos: B2 → `fin_cerca` ("aquí tienes sitio"); B3 →
el título, *Heart of Tellur*, y la sustitución de "No les debo nada" (el amigo habla del gólem, no de sí mismo);
B5 → el prólogo (las cadenas, "Matarte no arregla nada"); B6 → "Bajamos juntos".

**Créditos de B:** el mismo rollo con `ending_theme_gris`; solo cambia la última línea: "Gracias por volver con él." /
"Thanks for coming back with him." (en A sigue "Gracias por bajar con él.").

**Salas:** todo reusa N3, G1, P3 y P2. Lo nuevo es la corrupción gris en G1, P3 y P2 (la señal `room corrupt` ya
existe para N3; hay que comprobar que sirve con los biomas `grieta` y del pueblo) y las raíces trepando por la barrera
de P3 y por las fachadas de P2 (arte, mismo kit de raíces de la corrupción).

### 3. Final A rehecho en viñetas (~50 s + botón)

Cambios respecto al 2026-12-03: (a) viñetas en vez de movimiento: el gólem ya no anda al altar por guion (eso lo ha
hecho el jugador) y la cámara no se aleja; (b) una frase por viñeta, así que G1 y P3 pasan de un plano de tres frases a
tres viñetas cada uno; (c) la razón del amigo ya no es "No les debo nada" (no existe): **sabe que el gólem no hizo nada
malo y le duele el encierro**, que es justo lo que dicen las frases 4–6. Las seis frases no cambian.
(d) Ya **no es la única vez que el amigo vuelve arriba**: vuelve en los dos finales.

| # | Sala | Dura | Qué pasa | Frase |
|---|---|---|---|---|
| A0 · Negro | — | 1,5 s | Las franjas ya han entrado al completar el gesto. Entra `ending_theme`. | — |
| A1 · Encajado | N3 | 5 s | El gólem acurrucado sobre el altar (`Rest()`), el núcleo al máximo; la sala entera gris, las raíces tensas hacia él. Vivo: núcleo latiendo rápido, polvo. `altar_pickup`. | — |
| A2 · La ola | N3 | 6 s | Mismo encuadre después de la **ola de purificación**: color y movimiento de vuelta, luz `alba`, motas de luz subiendo donde estaban las raíces. `purify_slam` al entrar. | — |
| A3 · Hasta aquí arriba | G1 | 5 s | El campamento con todo lo que ha crecido, en color. El amigo de pie mirando abajo. | 1 · ¿Lo notas? Hasta aquí arriba ha vuelto el color. |
| A4 · El altar late | G1, primer plano | 5 s | El altar K **late con la luz ámbar del gólem**; el amigo a su lado. | 2 · Ese altar late igual que tu pecho. |
| A5 · El sitio vacío | G1 | 5 s | El amigo sentado junto al farol; al lado, el hueco donde se sentaba el gólem. | 3 · No vas a volver. Ya lo sé. |
| A6 · El borde | P3, hora azul | 5 s | El amigo en el labio, de cara al pueblo, junto al vigía; la barrera de estacas detrás de él, sin raíces. | 4 · Les contaré quién eras. |
| A7 · La leyenda | P3, más cerca | 5 s | El amigo hablando; el vigía escucha, el farol bajado. | 5 · Un gigante de piedra que nunca se resistió. |
| A8 · Sentado | P3 | 6 s | El amigo sentado en el labio; desde la grieta sube la luz ámbar. | 6 · Y que bajó a darnos su corazón. |
| A9 · Negro | — | 1,5 s | Negro → créditos. | — |

Ecos de A (sin cambios salvo la 4): 2 → "¿Ves ese altar? Brilla igual que tu pecho" (`amigo.json`) y la viñeta 5 del
prólogo; 3 → "La cuelgo aquí. Para que sepas volver" (`trae-brujula`) y, ahora, `fin_cerca` ("aquí tienes sitio"):
el sitio queda vacío; 4 → el amigo vuelve a los que le echaron a contar lo que hizo, sin rencor; 5 → "Nunca te has
resistido" (prólogo, viñeta 7); 6 → el título.

### 4. Para programación (no he tocado código ni datos)

- **Datos:** `final-escena.json` se rehace en el formato de viñetas de `prologo-escena.json` (A0–A9). Nuevo
  `final-b-escena.json` (B0–B7). Las frases, `loc:` como ahora: claves `final.line.1..6` (A, sin cambios),
  `final.b.line.1..5` (B) y `amigo.fin_cerca` (es/en, tablas de arriba). Créditos: misma `creditos.json` con la última
  línea por final (`credits.last.a` / `credits.last.b`) **(propuesta)**.
- **Banderas y llaves:** `fin:sacrificio` (A), `fin:sobrevive` (B); se mantienen `fin:completado` y la llave `FINAL`
  (cualquiera de los dos). Partidas guardadas con `FINAL` sin ninguna de las dos nuevas: tratar como `fin:sacrificio`
  (era el único final).
- **N3:** el altar **ya no dispara el final al tocarlo** (hoy `AltarEntity` → `GiveRoomKeys` da `FINAL`). Nuevo
  estado de sala "altar despierto" (radio 3 m, una vez por visita, no se guarda): latido sincronizado con el núcleo del
  gólem, raíces tensas, luz cálida en la puerta de N2. Gesto de **mantener 2 s** con cancelación al soltar → A. Cruzar
  la puerta de N2 con el altar despierto y sin `fin:sobrevive` → B. A se repite siempre que se elija; B solo una vez.
- **Reproductor:** el mismo de las viñetas del prólogo (`PrologueStory` adaptado: fundidos, franjas, avance con botón,
  `SkipHold`). Diferencia: las franjas entran al decidir y no salen; `onFinish` → créditos → título. Señales que dejan
  de usarse en el final: `giant hide|show` y los movimientos de actor. Nuevas: `altar wake`, `altar fade`, `room
  corrupt` en G1/P3/P2.
- **Amigo:** entrada `fin_cerca` en `amigo.json`, condición: N2 derrotado y sin `fin:*`; última entrada de la partida.
- **Audio (sintetizado):** `ending_theme_gris` (motivo sin resolver), `altar_fade`.
- **Título después de cada final** **(propuesta; lo decide arte)**: el set del título es el borde de P3 de noche.
  Tras A: color, barrera sin raíces, luz ámbar subiendo de la grieta. Tras B: raíces grises por la barrera y la boca,
  y la misma luz cálida subiendo (el farol y el gólem siguen ahí abajo). Si ha visto los dos, manda el último visto.
  Ranura: en vez de "Fin · <zona>", **un icono por final visto** (núcleo encendido = A, farol = B), con la zona del
  último descanso.
- **QA:** `-nucleoEnding [a|b] [scene|credits]` en lugar de `-nucleoEnding [scene|credits]`. Evidencia en
  `production/qa/evidence/final/`: una captura por viñeta de cada final y las dos variantes del título.

### 5. Preguntas para el desarrollador

1. **Cómo se dispara B.** Propongo "salir por la puerta de N3 con el altar despierto": es inmediato pero se puede
   hacer sin querer (acercarse, dudar y salir a explorar). La alternativa es que B empiece al **volver hasta el amigo
   en G1** tras despertar el altar: más deliberado y con más peso (el gólem elige volver con él), pero es un paseo largo
   entre la decisión y la escena. ¿Puerta de N3 (recomendado) o llegada a G1?
2. **El mundo tras el final.** Recomiendo lo de Hollow Knight: el final se ve en viñetas y el mundo jugable no cambia
   (se carga en N1 y se sigue explorando). La otra opción es que el mundo jugable muestre la consecuencia (todo curado
   tras A, todo gris tras B), que es mucho más trabajo de salas y luz. ¿Sin cambios (recomendado) o con cambios?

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
  resolver. La pregunta se queda abierta.

## Código (estado del 2026-12-03, a revisar con la sección 4)

- Lógica pura (`Assets/Nucleo/Scripts/Gameplay/Ending.cs`, probada en EditMode en `EndingTests`): `EndingRules`
  (dispara/completa), `EndingFlow` (máquina de estados Escena → Créditos → Hecho), `CreditsData` / `CreditsRoll`,
  `StoryText` (resolución `loc:`). `EndingRules` tendrá que distinguir A y B.
- La escena la reproduce `PrologueStory` con otro guion y un `onFinish`; `CreditsScreen` dibuja el rollo con
  `PixelUi`; `ZoneGame.StartEnding` lo encadena todo y vuelve al título.

## Pendiente / provisional

- **N3** es una sala de bloques con un altar genérico: no hay "corazón del mundo" modelado. El gólem se encaja sobre el
  altar en vez de fundirse con un núcleo. La luz cálida de la puerta de N2 y el latido del altar son lo mínimo para que
  la elección se lea; si N3 se rehace, la elección debe seguir siendo "delante el altar, detrás la luz del amigo".
- **Créditos con nombres propios:** solo "Capua Studios". Los nombres de personas los decide el desarrollador
  (`PROJECT` en `tools/design/creditos.py`).
- En P3 las viñetas son de noche (hora azul): el cielo de P3 lleva luna fija, y así los dos finales acaban donde empieza
  el título.
- La corrupción gris en el pueblo (B5) es la primera vez que la corrupción aparece arriba: arte debe confirmar que las
  raíces se leen sobre fachadas y tejados.

## Historial

- 2026-12-03: un final (sacrificio), ~55 s, 6 planos con movimiento guionizado, en `final-escena.json` (rama `final`).
- 2026-12-04 (mañana): revisado con el prólogo nuevo (el amigo baja con el gólem y vive en G1).
- 2026-12-04: final con elección (A/B) y los dos en viñetas. Sustituye a lo anterior.
