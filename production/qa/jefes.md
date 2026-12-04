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

Decisión: no subir vidas; cada jefe de suelo (F6, R9, M3, N2) responde a quien se le pega (`Gameplay/CrowdGuard.cs`,
bloque `crowd` de cada json). Se arma con 3 puñetazos seguidos (huecos ≤ 1 s) o 2 s a menos de 2,2 m de su cuerpo; se
dispara en cuanto el jefe está libre (andando o en su ventana de castigo, nunca a mitad de un ataque suyo). Aviso de 0,5 s
en el lenguaje de cada uno (Capataz: se echa atrás, grietas y ascuas; Centinela: runas y lente turquesa; Ahogado: se
yergue goteando, brillo ahogado; Sombra: puños arriba, cristales). Luego una onda baja alrededor (2,4 m por lado, 1,4 m de
alto: se salta o se huye), 1 corazón con retroceso. Durante aviso, onda y recuperación (≈1,35 s) está **en guardia**: los
puñetazos rebotan (chispa y `ultimo_shield`). Enfriamiento 0,8 s. El piloto lo lee como peligro (informe id 90) y no pega
mientras el jefe está en guardia.

Atrevido, reacción 0,30, una pelea por jefe (`Builds/jefes-castigo/c/combates.txt`):

| Jefe | Antes | Ahora | Golpes recibidos |
|---|---|---|---|
| Capataz F6 | 20 s | 27,6 s | 1 |
| Centinela R9 | 14 s | 24,7 s | 0 |
| Ahogado M3 | 17 s | 23,8 s | 0 |
| Sombra N2 | 20 s | 27,2 s | 1 |

**No llega al objetivo orientativo de 40–90 s.** Las peleas se alargan un 40–75 % pero el piloto, con información
perfecta, sale siempre a tiempo. Casi todo el daño sigue entrando durante los avisos de los ataques propios del jefe y
en sus ventanas, no en "andando". Primera tanda (sin guardia, 5 golpes): mismo tiempo y 1–3 golpes recibidos. Palancas
siguientes, sin probar: `hits` 2, `recover` más largo, `closeTime` 1,2, o que los puñetazos durante los avisos de sus
propios ataques no cuenten (decisión de diseño). Capturas del aviso: `production/qa/evidence/jefes-castigo/` (solo he
mirado la del Capataz; las otras tres se eligieron por el registro de tiempos, sin comprobar a ojo).
