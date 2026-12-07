# Combates de jefe con el piloto (2026-12-04)

Herramienta: `tools/qa/jefes.sh` (ver `production/qa/README.md`, "Combates de jefe"). Rama `revision-mundo`, build de
pruebas, 5 corazones, sin vetas, llaves PURIFICAR, LIANAS, LEER, SETAS, AGUA, CARGA. Datos brutos:
`Builds/jefes/atrevido/combates.txt` y `Builds/jefes/cauto/combates.txt` (no versionados).

**Qué mide y qué no.** El piloto no mira la pantalla: lee lo que el jefe declara (zona de daño, cuándo, dónde se le
pega). Esquiva con información perfecta. Sus tiempos son un **suelo** de duración y sus golpes recibidos un suelo de
daño; no dicen nada de cómo se lee o se siente la pelea. No sustituye a jugarla.

## Resultados

Modo atrevido (pega siempre que el golpe cuenta), tres tiempos de reacción:

| Jefe | Sala | Reacción 0,20 | 0,30 | 0,45 | Puñetazos | Golpes recibidos |
|---|---|---|---|---|---|---|
| Serpiente de cristal | L8 | victoria 136 s | victoria 146 s | victoria 136 s | 42 | 3 / 2 / 3 |
| El Capataz | F6 | victoria 20 s | victoria 20 s | victoria 18 s | 42 / 42 / 39 | 0 |
| Último Centinela | R9 | victoria 14 s | victoria 14 s | victoria 14 s | 34 / 34 / 36 | 0 |
| El Ahogado | M3 | victoria 17 s | victoria 17 s | victoria 17 s | 39 | 0 |
| Sombra del núcleo | N2 | victoria 20 s | victoria 20 s | victoria 20 s | 48 | 0 / 0 / 2 |

Modo cauto (pega solo en las ventanas de castigo), reacción 0,30, una pelea por jefe:

| Jefe | Resultado | Notas |
|---|---|---|
| Serpiente | victoria 146 s, 2 golpes | igual que atrevido: solo se le puede pegar cuando descansa |
| Capataz | sin acabar en 240 s (jefe al 50 %), 0 golpes | 76 saltos y 18 puñetazos: el piloto cauto se queda saltando ondas y casi no se acerca; es un fallo del piloto, no un dato del jefe |
| Centinela | victoria 36 s, 1 golpe | |
| Ahogado | victoria 46 s, 0 golpes | |
| Sombra | derrota a los 42 s (jefe al 34 %) | 5 golpes recibidos esperando a distancia |

## Lectura

1. **Los cuatro jefes de suelo caen en 14–20 s si se les pega sin parar, sin recibir un golpe** (12 peleas de 12, una
   con 2 golpes). El piloto se pega al jefe y da un puñetazo cada 0,3 s; entre aviso y aviso solo se aparta lo justo.
   La Serpiente dura 7–10 veces más porque solo se la alcanza cuando descansa. El objetivo escrito para la Serpiente
   es 60–90 s (`design/zonas/lagos-turquesa.md`, L8); para los otros cuatro no he encontrado cifra.
2. **No se ha tocado ninguna vida.** El dato dice que quedarse pegado golpeando no tiene coste para quien esquiva
   perfecto; no dice cuánto dura la pelea de una persona. Subir la vida alargaría también la pelea del jugador
   cauto (36–46 s, y la Sombra ya lo mata). Es una decisión de diseño: ver "Preguntas".
3. **El tiempo de reacción casi no cambia nada** (0,20 a 0,45 s dan la misma pelea, salvo la Sombra a 0,45): los
   avisos de 0,6–1 s dejan margen de sobra a quien sabe dónde va a caer el golpe. Además las peleas son deterministas
   (semilla fija y paso fijo), así que tres reacciones no son tres muestras independientes.
4. **Serpiente:** los 2–3 golpes recibidos son siempre el mismo caso: durante el **aviso** del barrido la cabeza se
   alza a 1,5 m del borde de la orilla y toca al héroe si está saltando junto al borde (x≈10,2, el borde está en 11).
   El contacto con la cabeza hace daño también durante el aviso (`CrystalSerpent`, contacto). El piloto espera en el
   mismo borde; un jugador un paso atrás no lo sufriría. Sin comprobar a mano.
5. **Serpiente desde la orilla:** se gana entera sin subir a los islotes ni mojarse (el piloto no deja la orilla de
   llegada). Los islotes son opcionales.

## Límites de esta tanda

- Una sola semilla por jefe; el piloto no usa pisotón, embestida ni lanzar; siempre 5 corazones y sin vetas.
- El piloto cauto no sirve para el Capataz (se queda saltando).
- La Serpiente solo se ha peleado desde la orilla izquierda.
- No están el guardián de la Grieta (G11) ni la guardiana del bosque (B10): no declaran sus ataques al piloto.

## Preguntas para diseño

- ¿Debe costar algo quedarse pegado al jefe golpeando (daño por contacto, empujón, golpes que no cuentan durante sus
  ataques)? Hoy solo el Ahogado sumergido y la Serpiente lo impiden.
- ¿Qué duración se quiere para Capataz, Centinela, Ahogado y Sombra?

## Castigo por quedarse pegado (rama jefes-castigo, 2026-12-04)

Decisión (por recomendación, 2026-12-04): no subir vidas. Cada jefe de suelo (F6, R9, M3, N2) responde a quien se le
pega (`Gameplay/CrowdGuard.cs`, bloque `crowd` de cada json):

- **Se arma** con **2 puñetazos seguidos** (huecos ≤ 1 s) o **1,5 s** a menos de 2,2 m de su cuerpo. Los puñetazos durante
  los avisos de sus ataques normales **sí cuentan** (pegar en el aviso es arriesgado y legítimo).
- **Se dispara** cuando el jefe lleva 0,6 s libre (andando o en su ventana de castigo; nunca a mitad de un ataque suyo ni
  justo al acabarlo, cuando el héroe aún salta la onda). Si salta en la ventana, se come lo que quede de ella.
- **Aviso de 0,5 s** en el lenguaje de cada uno: Capataz se echa atrás y rasca ascuas; Centinela se agacha con runas y
  lente turquesa; Ahogado se yergue goteando; Sombra sube los puños y brillan los cristales.
- **Onda** baja alrededor (2,4 m por lado, 1,4 m de alto: se salta o se huye), 1 corazón con retroceso.
- **En guardia** durante aviso, onda y recuperación (Capataz 1,0 s; los otros 1,5 s): los puñetazos rebotan (chispa y
  `ultimo_shield`). Enfriamiento 0,8 s.
- El piloto lo lee como peligro (informe id 90) y no pega mientras el jefe está en guardia.

Atrevido, reacción 0,30, una pelea por jefe (`Builds/jefes-castigo/f` y `g`):

| Jefe | Antes | Ahora | Golpes recibidos |
|---|---|---|---|
| Capataz F6 | 20 s | 43,1 s | 0 |
| Centinela R9 | 14 s | 25,2 s | 1 |
| Ahogado M3 | 17 s | 30,7 s | 1 |
| Sombra N2 | 20 s | 30,8 s | 1 |

**Solo el Capataz entra en 35–60 s.** En los otros tres casi todo el daño entra durante los avisos y golpes de sus
ataques normales (que cuentan, por decisión) y, en el Centinela, en su despertar de fase 2 (5 puñetazos libres). Alargar
la recuperación de 1,0 a 1,5 s solo sumó 2–3 s. Una tanda intermedia en la que la onda podía salir justo al caer el
martillo mató al piloto en el Capataz (caía de saltar la onda encima de la otra): de ahí `minFree`.

Capturas del aviso, miradas a zoom real: `production/qa/evidence/jefes-castigo/`.

## Ritmo de los jefes (rama jefes-ritmo, 2026-12-04)

Decisión (por recomendación, 2026-12-04): sin subir vidas, combate estilo Hollow Knight justo y legible, en el
Centinela (R9), el Ahogado (M3) y la Sombra (N2) (`Gameplay/BossRhythm.cs`, bloque `rhythm` de cada json):

1. **Cambios de fase invulnerables.** Centinela al despertar los pilares (1,6 s), Sombra en su rugido (1,4 s) y el
   Ahogado en un estado nuevo, el **desborde** (1,4 s, `phaseShiftTime`: se yergue con el brillo ahogado a tope, agua
   hirviendo a sus flancos, `ahogado_phase`). Los golpes rebotan con chispa y el sonido de rebote existente
   (`crowd.deflectSound`, `ultimo_shield`). Si la vida cruza el umbral dentro de una ventana, la ventana se corta ahí
   y el cambio de fase empieza en el acto (antes el Centinela regalaba el resto de la ventana y ~5 puñetazos más).
2. **Ventanas más cortas y con tope.** Recuperaciones recortadas ~20 % sin bajar de 1 s (el suelo que fijan sus tests):
   Centinela 1,05 / 1,0 / 1,05; Ahogado 1,3 / 1,05 / 1,0; Sombra 1,0 / 1,05 / 1,0 / 1,0 / 1,45 (choque 1,45).
   Cada ventana da **2 puñetazos útiles** (`windowHits`); el que la agota la cierra y el jefe **se recompone** (polvo o
   salpicadura a sus pies) y vuelve a andar. La primera tanda mostró tantos puñetazos al jefe **andando** justo después
   de la ventana como dentro de ella, así que la ventana es todo el hueco entre dos ataques (recuperación + paseo):
   agotada, el jefe queda en guardia y los golpes rebotan (`guardWhenSpent`) **hasta su siguiente aviso**.
   **Cambiado (roadmap 0x/0aa, 2026-12-07):** solo el Centinela bloquea (tiene escudo): `windowHits` 4. El Ahogado y la
   Sombra no bloquean nunca: `windowHits` 0 (sin tope), `guardWhenSpent` y `shiftBraced` apagados. El castigo es no esquivar.
3. **Pegar durante los avisos sigue contando** (decisión del desarrollador): no se ha tocado; los avisos no gastan la
   ventana ni rebotan.

El piloto lo lee: no pega mientras el jefe cambia de fase o está recompuesto. El Capataz no cambia.

Atrevido, reacción 0,30, una pelea por jefe (`Builds/jefes-ritmo/final`, no versionado):

| Jefe | Castigo (antes) | Tope 3 por ventana | Ahora (tope 2, hueco entero) | Golpes recibidos | Puñetazos |
|---|---|---|---|---|---|
| Capataz F6 | 43,1 s | 43,1 s | **43,1 s** (sin cambios) | 0 | 46 |
| Centinela R9 | 25,2 s | 28,3 s | **37,4 s** | 0 | 36 |
| Ahogado M3 | 30,7 s | 33,3 s | **40,5 s** | 2 | 41 |
| Sombra N2 | 30,8 s | 37,8 s | **46,0 s** | 1 | 50 |

**Los cuatro entran en 35–60 s.** El Centinela gana sin recibir golpe (el piloto esquiva perfecto). Dónde entra ahora el
daño (puñetazos por estado del jefe):

- Centinela: aviso de embestida 12, paseo 9, ventana 6, **durante la embestida** 6 (por la espalda).
- Ahogado: **durante el barrido** 16 (el tentáculo corre por el suelo y el cuerpo queda quieto), aviso del barrido 9,
  paseo 7, ventanas 6.
- Sombra: paseo 13, avisos 24, ventanas 6.

Lo que queda abierto: los puñetazos durante el ataque en curso (barrido del Ahogado, embestida del Centinela) cuentan
como los de los avisos; si se quieren más largas esas dos peleas, es la palanca siguiente (decisión de diseño). Los
tiempos son del piloto, que pega en cuanto puede y esquiva con información perfecta: un suelo, no la pelea de una
persona. No se ha repetido el piloto cauto (antes la Sombra ya lo mataba; con ventanas topadas será más largo).

Captura del rebote en el rugido de la Sombra, mirada a zoom real:
`production/qa/evidence/jefes-ritmo/sombra-N2-fase-rebote.png` (chispa en el puño del gólem, anillo del rugido).

## Tras los controles Hollow Knight (2026-12-04, rama `dibujos-y-piloto`)

Comprobado que el piloto sigue funcionando con el esquema nuevo (`ControlMap.cs` / `ControlKeys.cs`, preset HK por
defecto): `tools/qa/jefes.sh --out Builds/jefes-hk --reactions 0.3 R9`, build de pruebas de la rama.

| Jefe | Resultado | Tiempo | Golpes recibidos | Puñetazos | Saltos |
|---|---|---|---|---|---|
| Centinela R9 (atrevido, 0,30) | victoria | **37,4 s** (igual que en `jefes-ritmo`) | 0 | 36 | 7 |

El piloto mete sus acciones por `FightPilotInput`, no por teclas, así que el cambio de esquema no le afecta; no hizo
falta tocar nada. Solo se probó el Centinela.

## G11 da el ESQUIVE (rama esquive-g11, 2026-12-07; roadmap 0ab)

El piloto no pelea a G11 (no declara sus ataques), así que solo se comprueba la recompensa:
`tools/qa/jefes.sh --reactions 0.3 --kill 4 G11` (el jefe cae a los 4 s, el héroe es invulnerable; empieza en el suelo
de la arena con `-nucleoAt 25,3`). Resultado: `resultado=victoria ... recompensa=OK` con ESQUIVE (llaves de partida
PURIFICAR, LIANAS, LEER). Los demás jefes llevan ESQUIVE en sus llaves. Captura del panel de NUEVO PODER:
`production/qa/evidence/esquive-g11/nuevo-poder-esquive.png`.
