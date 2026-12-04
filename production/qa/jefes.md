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
