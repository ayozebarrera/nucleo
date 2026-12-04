# El final (escena contada, 2026-12-03)

> Implementado en la rama `final`. Fuentes: `design/concepto.md` § Historia ("solo fundiéndote con el núcleo… tu amigo
> es testigo y vuelve para contar la leyenda"), `design/narrativa/prologo-escena.md` (mismos medios: escena en el motor,
> una frase por momento, solo habla el amigo), `design/narrativa/campamento-y-peticiones.md` (el campamento de G1),
> `tools/design/salas_nucleo.py` (el altar de N3 da `FINAL`). Revisado el 2026-12-04 con el prólogo nuevo (el amigo baja
> con el gólem y vive en G1): solo cambian la descripción del plano 5 y los ecos; frases y código, igual.
> Decisiones tomadas por delegación (trabajo autónomo); lo que es provisional va en "Pendiente".

## Qué lo dispara

El gólem toca el altar de **N3 (El núcleo)**, que da la llave `FINAL` (`AltarEntity` → `ZoneGame.GiveRoomKeys`). Si es la
primera vez (no tenía `FINAL`), empieza el final. Al empezar, la partida se marca **completada** (llave `FINAL` y bandera
`fin:completado`, `EndingRules.MarkCompleted`) y se guarda: aunque se cierre el juego durante la escena o los créditos,
cuenta. En el título, la ranura de una partida completada dice "Fin · <zona>" ("The end · <zone>").

## La escena, plano a plano (`Assets/Nucleo/Data/final-escena.json`, ~55 s)

| # | Sala | Dura | Qué pasa |
|---|---|---|---|
| 1 · El altar | N3 | 8 s | Fundido corto. Entra `ending_theme`. Toda la sala queda bajo la corrupción gris. El gólem anda hasta el altar, su núcleo sube de brillo, se acurruca sobre él (`Rest()`, como en los descansos: "se encaja en un altar, se colapsa y se ilumina") y su núcleo arde al máximo. Suena `altar_pickup`. Empuje lento de cámara. |
| 2 · La ola | N3 | 9 s | Desde el altar sale la **ola de purificación** (la misma del golpe y de los jefes, radio 40 m): el color y el movimiento vuelven a la sala. Luz cálida ("alba"). `purify_slam`. La cámara **se aleja** 5 m mientras tanto. Fundido a negro. |
| 3 | — | 1,2 s | Negro. |
| 4 · El campamento | G1 | 17 s | El campamento del amigo, con todo lo que ha ido creciendo (tarros, dibujos, peticiones). La ola llega hasta aquí arriba desde el altar de G1, y ese altar **late con la luz ámbar del gólem**. El gólem no está. Tres frases del amigo. |
| 5 · El borde | P3 | 18 s | El borde de la grieta a la hora azul, desde donde los dos saltaron juntos en el prólogo y donde empieza el título. **Es la única vez que el amigo vuelve arriba** (canon del 2026-12-04: era un fugitivo que no podía volver; con el mundo curado, vuelve como testigo). El amigo, de cara a la grieta, junto al vigía del pueblo: **cuenta la leyenda** a los que le echaron. Tres frases; al final se sienta. |
| 6 | — | 1,5 s | Negro → créditos. |

Saltar: igual que el prólogo, **mantener cualquier tecla o botón 1 s** (`SkipHold`, placa "Mantén para saltar" del kit).
Saltar la escena lleva a los créditos; saltar los créditos lleva al título.

## Las frases (el amigo; `Assets/Nucleo/Data/Resources/loc/{es,en}.json`, claves `final.line.1..6`)

| # | Español | English |
|---|---|---|
| 1 | ¿Lo notas? Hasta aquí arriba ha vuelto el color. | Feel it? Even up here, the colour is back. |
| 2 | Ese altar late igual que tu pecho. | That altar beats just like your chest. |
| 3 | No vas a volver. Ya lo sé. | You're not coming back. I know. |
| 4 | Les contaré quién eras. | I'll tell them who you were. |
| 5 | Un gigante de piedra que nunca se resistió. | A stone giant who never fought back. |
| 6 | Y que bajó a darnos su corazón. | And who went down to give us his heart. |

Seis frases, 41 palabras, ninguna de más de 10 (test). Ecos: 2 → "¿Ves ese altar? Brilla igual que tu pecho"
(`amigo.json`) y el latido piedra-núcleo de la viñeta 5 del prólogo; 3 → "La cuelgo aquí. Para que sepas volver"
(`trae-brujula`); 4 → cierra el "No les debo nada" del borde (prólogo, línea B, propuesta): les cuenta quién era el gólem
igualmente; 5 → "Nunca te has resistido" (prólogo, viñeta 7, y el "tampoco hoy se ha resistido" del científico);
6 → el título, *Heart of Tellur*. El gólem no habla. (Hasta el 2026-12-04 la 3 hacía eco de la despedida "Vuelve y
cuéntame lo que encuentres", que ya no existe; las frases no cambian.)

**Localización:** el texto de historia del prólogo no está localizado (solo español en `prologo-escena.json`). Para el
final se usa el mecanismo que ya existe (`Loc`, tablas planas `es`/`en`): las líneas y el nombre del que habla se
escriben `loc:clave` en los datos y se resuelven al empezar (`StoryText.Localize`), antes de medir cuánto dura cada línea.
"Mantén para saltar" pasa a la tabla (`ui.story.hold_skip`), también en el prólogo.

## Créditos (`Assets/Nucleo/Data/creditos.json`, ~33 s)

Generados por `tools/design/creditos.py` desde el párrafo "Texto para los créditos del juego" de `Assets/Art/CREDITS.md`
(una frase por línea, sin traducir: son atribuciones de licencia) más los créditos del proyecto. Un test comprueba que
siguen llevando a todos los autores de `CREDITS.md`: si se edita, volver a ejecutar el script.

Orden: el logo tallado del título (`PixelUi.CarvedTitle`, con el núcleo latiendo) · Un juego de: Capua Studios · Música y
sonido: sintetizados por código · Letra e interfaz: dibujadas en código · Modelos y efectos de terceros (CREDITS.md) ·
"Sin imágenes ni sonidos de IA generativa" (en `Dim`) · "Gracias por bajar con él". Suben sobre negro a 22 px/s en la
rejilla de 640×360; la última línea se para en el centro 4 s y funde a negro. Después, el título (mismo plano que su
fondo: el campamento al borde de la grieta).

## Música

`ending_theme` (60 s, 60 BPM, `tools/audio/synth/gen_music.py`): el motivo solo y lento como en `prologue_theme`, luego
la respuesta (La–Mi–Re–Fa#) con campanas sobre Re–Sol–Re, y por fin el motivo **resuelto en la tónica** (La–Mi–Fa#–Re)
con coro: la pregunta abierta del prólogo se cierra. Acorde de Re mantenido al final. Suena durante escena y créditos.

## Código

- Lógica pura (`Assets/Nucleo/Scripts/Gameplay/Ending.cs`, probada en EditMode en `EndingTests`): `EndingRules`
  (dispara/completa), `EndingFlow` (máquina de estados con tabla explícita Escena → Créditos → Hecho), `CreditsData` /
  `CreditsRoll` (maquetación y tiempos del rollo), `StoryText` (resolución `loc:`).
- La escena la reproduce el mismo `PrologueStory` (reproductor de planos del prólogo) con otro guion y un `onFinish`.
  Señales nuevas: `giant hide|show`, `room corrupt|wave`, `light <preset>`, `altar glow`. Luz nueva `alba`.
- `CreditsScreen` dibuja el rollo con `PixelUi`; `ZoneGame.StartEnding` lo encadena todo y vuelve al título.
- QA: `-nucleoEnding [scene|credits]` empieza el final al cargar (capturas). Evidencia: `production/qa/evidence/final/`.

## Pendiente / provisional

- **Final con elección** (`concepto.md`: sacrificarse o sobrevivir): no está. Se construye el final de sacrificio, que es
  el que la historia escrita sostiene; la elección queda para cuando exista el jefe final.
- **N2, el jefe final**: hecho (2026-12-04), La Sombra del núcleo (`docs/enemigos.md`): el gólem del jugador hecho de corrupción; al caer se deshace en luz que fluye hacia la puerta del núcleo. El final no depende de él.
- **N3** es una sala de bloques con un altar genérico: no hay "corazón del mundo" modelado; la sala se ve como una cueva
  de La Grieta (bioma `grieta`). El gólem se acurruca sobre el altar en vez de fundirse con un núcleo.
- **Créditos con nombres propios:** solo "Capua Studios" (el `companyName` del proyecto). Los nombres de personas los
  decide el desarrollador (`PROJECT` en `tools/design/creditos.py`).
- Lo que el jugador encuentra al **cargar una partida completada**: vuelve a su último descanso (N1) y puede seguir
  explorando; el final no se repite.
- En P3 la escena es de noche (hora azul) aunque se pensó al alba: el cielo de P3 lleva luna fija, y así la escena acaba
  donde empieza el título, como el prólogo.
