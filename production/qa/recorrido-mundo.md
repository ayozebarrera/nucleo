# Recorrido en juego de las zonas nuevas (2026-12-04)

Story: recorrido-mundo. Herramienta: `tools/qa/recorrido-mundo.sh` (planificador `tools/qa/recorrido_mundo_plan.py`,
piloto `NavPilot.cs`, `-nucleoPilot mundo -nucleoPlan <json>`, `-nucleoDoor <d>`).

## Cómo se recorre

- El planificador toma las esferas de llaves de `tools/design/mundo_recorrido.py`: un **tramo** por zona y esfera, con
  las llaves de esa esfera (`-nucleoKeys`, `-nucleoFlags` para TAPON/MURO y jefes del camino dados por vencidos: los
  jefes son de `tools/qa/jefes.sh`). Empieza en la sala de fuera de la zona y entra por su **puerta real**.
- Para cada sala, un campo de flujo sobre la rejilla hecho con el modelo de cuerpo del validador
  (`salas_lib.analyse(..., graph_out=)`): cada celda sabe cuál es la siguiente hacia la puerta de salida y cómo
  (andar, saltar N filas, salto corto, trepar/nadar, pisotón). El piloto lo sigue y abre en juego lo que siga sólido
  (carga para costra/agua turbia, puñetazo para pared agrietada, embestida, leer puertas de glifos, lanzar).
- Juego oculto y mudo, invulnerable (los golpes se cuentan, no se reciben). Una sala que no se cruza en 14 s sin moverse,
  30 s sin acercarse a la puerta o 90 s en total se marca ATASCO y el tramo sigue en la siguiente sala del plan.
- Excepciones: 0 en todos los logs revisados.

## Pasada lianas-validador (2026-12-04)

Validador (`tools/design/salas_lib.py`) ajustado al juego: la liana centra el cuerpo (ZoneGame), el salto desde liana
sale de `GiantMotor.StepClimb` + `giant-motor.json` (1.66 m: 1 fila a media liana, 2 desde su borde superior, 5 celdas
de alcance), una liana de 1 de ancho deja el cuerpo (1.3 m) sobre 3 celdas, y una puerta de techo pide los pies en su
fila (`ZoneGame.CheckExits`), no estar 3 filas debajo. Autotests en `test_salas_lib.py`.

Salas que el validador nuevo marcó y se corrigieron: **S7** (raíces bajo la puerta), **L10** (liana de 2 bajo el pozo),
**G4** (las repisas a G13 se quedaban 0.5 m cortas y el último cruce era de 6 m: zigzag nuevo con una repisa bajo el
hueco), **B6** (liana de 2 bajo la salida a F1), **F8** (liana de 2 por el hueco de la repisa). Capturas: `production/qa/evidence/lianas-validador/` (S7, L10, G4; B6 sin
captura nueva).

Recorrido en juego (`Builds/recorrido-lianas*`):

| Zona | Resultado | Notas |
|---|---|---|
| Cornisa | 9/9 | tras corregir: el sello `Q` de K5 nunca se construía (`RoomView`: faltaba en la lista de entidades) y se caía a H1 sin los cuatro recuerdos; la puerta derecha de K5 tenía el suelo una fila alto (el cuerpo daba con el dintel). Piloto: agarra la liana al centrarse y salta entero los huecos largos (G12, K4) |
| Ruinas | 12/12 | R2 (tramo 2, salida por arriba con TREPAR): piloto, corregido en la pasada piloto-r2 (10.7 s, 0 golpes) |
| Pozo | 3/3 | |
| Núcleo | 4/4 | |
| Aguas | B9 y M6 OK; M2 atasco | M2: el piloto flota en la superficie y el campo le pide bucear. Piloto, corregido en la pasada agua-borde (13/13) |
| Hornos | B6 atasco; F3 1ª pasada atasco (2ª OK) | B6: el pisotón ya abre la raíz (piloto se centra sobre ella), luego no podía salir por la liana de 1 (sala, corregido después; no re-recorrido). F3: piloto |

No recorridas en juego tras la última corrección: B6 y F8 (lianas nuevas), M2 y el tramo 2 de Ruinas (atascos del piloto). B6, F8 y M2 (2>1) recorridas en la pasada piloto-atascos; el tramo 2 de Ruinas, en la pasada piloto-r2.

## Pasada piloto-atascos (2026-12-04)

Piloto (`NavPilot.cs`): en agua, si el camino baja (pared colgante) suelta el salto y pulsa abajo; flotando con el
centro fuera del agua y el campo pidiendo bucear, empuja abajo; el salto desde una liana mueve de lado desde el
despegue (antes subía recto y la volvía a agarrar: F3); con TREPAR, un `Climb` sin liana junto a una pared se hace con
saltos de pared encadenados (zigzag en un pozo, re-agarre en una pared sola). La línea de estado del ATASCO lleva
ahora `g`/`v`/`w`/`p` (suelo, liana, agua, pared) y `vy`.

Recorrido (`Builds/rec/run1`, tramos aguas-1, ruinas-2, hornos-1, planes nuevos con B6 y F8 corregidas):

| Sala | Resultado | Notas |
|---|---|---|
| M2 (2>1) | OK, 71 s | antes atasco; lento pero cruza |
| M2 (1>2) | ATASCO 90 s | piloto: queda en (66,3) con `vy=-4.3`, sin suelo ni agua ni liana y sin bajar de y=6.3. Resuelto en la pasada agua-borde: era del piloto (ver abajo) |
| R2 (tramo 2) | ATASCO | piloto: no llega a la parte de pared; se queda saltando en (44,11) al pie del pozo (el campo pide `j2` a (44,10), y 13 golpes de la `d`). La trepa por pared no se llegó a probar en juego |
| F3 | OK (17.2 s y 8.8 s) | |
| B6 | OK, 18.8 s | liana de 2 corregida: sala buena |
| F8 | OK (llegada) | |

Ningún fallo de sala nuevo. EditMode 636/636.

## Pasada piloto-r2 (2026-12-04): el pozo de la torre en R2

**Del piloto, no de la sala.** Reproducido con la build de main (`Builds/r2/antes`): ATASCO a los 38 s en x=45, y=2.1,
13 golpes, saltando en el sitio al pie del pozo. Traza (`NUCLEO_TRAZA=1 tools/qa/recorrido-mundo.sh`, nueva: una línea
del piloto cada 0.2 s, `[Mundo] traza`): el pozo (x 44-47) empieza 4 m sobre la calle y el salto desde el suelo llega a
2.3 m, así que la sonda de pared del juego (`GiantController.WallTouch`, caja del cuerpo menos 0.25 m: hasta 2.05 m sobre
los pies) solo toca la pared en lo alto del salto, 0.35 m, y solo si el cuerpo se pega a ella. El piloto saltaba centrado
(a 0.35 m de la pared, `pared=0` siempre), miraba la pared solo a media altura del cuerpo (nunca la veía) y al caer de
la celda de trepa soltaba el salto (cortándolo).

Piloto (`NavPilot.cs`): un salto cuyo destino el campo trepa como pared se pasa a la trepa en cuanto la pared queda a la
altura de la cabeza, se arrima a ella sin soltar el salto, suelta un fotograma y pulsa el salto de pared; la pared se
busca en las filas de la sonda del juego (tobillo, medio, cabeza); y la trepa sigue en el aire hasta posarse (o hasta
una celda más cerca de la puerta que ya no trepa). Tests `NavPilotWallTests` (2).

| Sala | Resultado | Notas |
|---|---|---|
| R2 (tramo 2) | OK, 10.7 s, 0 golpes | `Builds/r2/traza2`: 6 saltos de pared en zigzag (y de 2.8 a 13.3 en 2.2 s). R7 llegada OK |
| aguas-1 (13 salas, regresión) | 13/13 OK | M2 26.9 s y 26.3 s; el paso a la trepa no se activa con un destino de nado |

La sala se sube de verdad con TREPAR (`GiantMotor.StepWall`): el validador no la da por buena de más, aunque el primer
agarre es justo (0.35 m de pared a la altura de la cabeza en lo alto del salto; un jugador tiene ~0.3 s para pegarse).
Las `d` (x=30 y x=62, a 0.7 m/s) no están al pie del pozo: llegan solo si el gólem se queda abajo; dentro del pozo (4 m
sobre la calle, `sightHeight` 2.5) no lo ven. No se mueven. Sin cambios en la sala (no hay capturas antes/después).

## Pasada agua-borde (2026-12-04): M2 de izquierda a derecha

**Del piloto, no del juego.** Traza fotograma a fotograma colocando el gólem en M2 (`-nucleoRoom M2 -nucleoAt
119,6.5`): no estaba suspendido, rebotaba. El campo pide en la superficie "bajar una fila y saltar en horizontal a la
fila de flotar" ((66,3)→(66,4)→(71,3)). Con el centro fuera del agua el piloto soltaba el salto y empujaba abajo con
`move=0`; al volver a entrar el centro, lo pulsaba otra vez, y un salto pulsado con la cabeza fuera es un salto fuera
del agua (`Swimmer`, LD2, como está diseñado): subía a 10 m/s, daba en el techo (y=9) y caía, en un ciclo de ~0.5 s
que la muestra del atasco veía como `vy=-4.3` en y≈6.3. Sin pulsar nada el cuerpo se hunde (lo mismo en la traza),
así que un jugador no puede quedarse flotando ni atascado en el borde.

Arreglo en `NavPilot.cs`: flotando (cabeza fuera) y con el camino cruzando a la misma fila, el piloto mantiene el salto
como estaba (nunca una pulsación nueva) y nada en horizontal; sólo empuja abajo cuando el camino de verdad bucea
(pared colgante). Tests `NavPilotTests` (4). La línea `[Zone]` del log del piloto lleva ahora `vy`, `g`/`w` y el
estado del piloto. Juego (`GiantController`, `Swimmer`) sin cambios: nadar, bucear, salir por la orilla y la seta
sumergida de L7/L8 no se tocan.

Recorrido `aguas-1` (`Builds/agua-borde/mundo`): **13/13 OK**, M2 (1>2) en 26.9 s y M2 (2>1) en 26.3 s (antes 71 s).
Capturas: `production/qa/evidence/agua-borde/m2-flota-superficie.png` (flotando con la cabeza fuera) y
`m2-cruza-hacia-puerta-2.png`. EditMode 640/640.

## Pasada atascos-dia (2026-12-04)

Story: atascos-dia. Rama `atascos-dia` (desde main `fbfcbcf`), build `tools/build/build-macos.sh --test`. Los 4 atascos
de la pasada de la tarde y la cámara de H1, sala a sala, preguntando primero si un jugador también se quedaría.
Planes de dos salas (la del atasco y la siguiente) en `Builds/atascos-dia/planes`; después, para ver regresiones de
los cambios del juego (agua y lianas), los tramos completos de Lagos, Aguas, Sima, Cornisa y Hornos con los planes de
la tarde. Excepciones: 0.

**Atascos: 9/9 salas OK. Zonas tocadas: 75/75 OK** (Lagos, Aguas, Sima, Cornisa, Hornos). Tests EditMode 786/786.

| Sala | Antes | Ahora | Causa | De quién |
|---|---|---|---|---|
| L5 (2>1) | ATASCO | OK 3.9 s (r4: 19.2 s) | Hundiéndose en agua profunda, mantener el salto no volvía a subir: la gravedad de caída del motor de tierra (21.7 × 1.7 = 37 m/s²) ganaba a la subida del nadador (35 m/s²) y el gólem bajaba hasta el fondo. Un jugador que suelta el salto un momento a media agua bajaba 20 m sin poder evitarlo | **Juego** (`Agua.cs Swimmer.Step` sube desde la velocidad de antes del paso del motor) |
| B12 (1>2) | ATASCO | OK 15.9 s | (a) El salto sobre la cima de una liana iba marcado como salto "subiendo", y sin el botón de salto pulsado se cortaba al 45 % al paso siguiente: 0.2 m en vez de 1 m, corto para salir por la puerta del techo (los pies tienen que pasar de H − 1.2). Un jugador subiendo con ↑ se quedaba igual, botando bajo la boca. (b) El piloto entraba en trepa-paredes sin TREPAR | **Juego** (`GiantMotor.StepClimb`) y piloto (`CanWallClimb`) |
| G12 (1>2) | ATASCO | OK 5.8 s | Tocar una liana en el aire no es agarrarla (hace falta ↑); el piloto contaba el toque como agarre, pulsaba salto (que en el aire no hace nada) y caía a B1. Un jugador con ↑ la agarra: comprobado en juego (`g12-agarra-liana.png`). No era 8fce220 (sólo tocó el piloto); el fallo estaba desde el primer piloto | Piloto (`Gripping`, espera a que el juego le centre en la liana) |
| K5 (1>3) | ATASCO | OK 25.5 s | El piloto no miraba los sellos de suelo (L/Q) bajo los pies; ahora se pone en medio del sello y lo lee con ↑. La placa "Pulsa ↑ para leer" sale bien | Piloto |
| H1 | gólem medio fuera por abajo al caer | dentro del encuadre | La cámara (SmoothDamp 0.22 s) se quedaba ~4.4 m detrás en una caída a 20 m/s. Ahora mira hacia abajo en caídas largas (`CameraFraming.FallLead`: desde 8 m/s, 0.3 s, máx. 4.5 m; los saltos normales casi no lo notan) | Juego (cámara) |

Regresiones encontradas al repasar las zonas (todas del piloto, arregladas): B9 y S6 (tras el arreglo de G12 el
piloto intentaba deslizarse por la liana, y el juego no desliza a un cuerpo agarrado: ahora espera 0.4 s al centrado
y salta), M5 2>3 (con la subida arreglada el piloto metía la cabeza en la corriente ^ y ésta lo subía: no sube bajo
una corriente ascendente cuando el camino va de lado), B3 (cayó en el foso de pinchos de cols 27-28; el validador
despega desde lo alto de los pinchos como si fueran suelo, el juego no: ahora sale al escalón de roca de al lado y
salta desde allí; además, un salto "subir 1 en el sitio" seguido de otro salto se hace de una vez).

Lo de B12 que pedía mirar una persona:

- El hueco del techo de B12 (cols 22-25) y el del suelo de G7 (cols 25-28) no tienen que coincidir en columnas: al
  llegar por abajo el juego te deja de pie al lado del hueco (`RoomGrid.ArrivalPoint`, lado B), y así pasa
  (`b12-llega-g7.png`). Lo que sí está torcido es el **mapa del mundo**: B12 en mapxy (6,5) y G7 en (11,1), cinco
  celdas a un lado (`mapa_mundo.py`: "puerta torcida: B12.2 -> G7", una de las 9 observaciones conocidas). Sin tocar:
  mover salas en el mapa es decisión de diseño.
- La cámara en la boca del techo sigue sin subir más allá del techo de la sala (sólo se ven las piernas), pero ahora
  dura unos fotogramas antes del cambio de sala (`b12-sale-por-techo.png`); ya no es un sitio donde quedarse.

Capturas a zoom real en `production/qa/evidence/atascos-dia/`, miradas: `g12-agarra-liana.png` (agarrado a la liana
sobre el pozo), `b12-sale-por-techo.png`, `b12-llega-g7.png`, `l5-boca-techo.png` (en la superficie bajo la puerta),
`k5-lee-sello.png` (encima del sello con la placa), `h1-caida.png` y `h1-caida-suelo.png` (cayendo en H1, entero en
pantalla). Visto de paso: L5 sigue muy oscura a la derecha (la roca casi negra de la tabla de la tarde).

## Pasada 2026-12-04 tarde

Story: recorrido-dia. Build de pruebas de main `7773be7` (controles HK, ritmo de jefes, luz del campamento, audio
Compressed In Memory, campamento fases 2-3, red de raíces), `Builds/macOS-test/Nucleo.app` copiada con `cp -c` a
`Builds/recorrido-dia/Nucleo.app` sin reconstruir. Orden: `NUCLEO_TRAZA=1 tools/qa/recorrido-mundo.sh --app
Builds/recorrido-dia/Nucleo.app --out Builds/recorrido-dia/mundo` (planes nuevos, 12 tramos, todas las zonas). Sin
peleas de jefes (los del camino van dados por vencidos). Excepciones: 0 en los 12 logs.

**92/96 salas OK; 4 atascos, los 4 del piloto** (ninguno de sala ni de juego). Los cuatro se reproducen igual
relanzando sólo esa sala con su plan (`Builds/recorrido-dia/atascos/<tramo>-<n>.log`, con traza y `-nucleoShots`).

| Zona | Salas OK/total | s (suma) | Golpes | Atascos |
|---|---|---|---|---|
| Lagos (3 tramos) | 16/17 | 240.0 | 10 | L5 (2>1) |
| Aguas | 13/13 | 165.0 | 4 | (M2 26.9 s y 26.3 s, como en agua-borde) |
| Hornos (2 tramos) | 14/14 | 172.1 | 7 | |
| Sima (incluye B13-B1, B12, G7-G3) | 21/22 | 216.6 | 12 | B12 (1>2) |
| Cornisa | 8/9 | 126.2 | 6 | G12 (1>2, sala de entrada) |
| Ruinas (2 tramos) | 14/14 | 110.1 | 3 | (R2 tramo 2 en 10.7 s, como en piloto-r2) |
| Pozo | 2/3 | 59.7 | 1 | K5 (1>3, sala de entrada) |
| Núcleo | 4/4 | 27.7 | 0 | |

Atascos (capturas a zoom real en `production/qa/evidence/recorrido-dia/`, miradas):

1. **L5 (2>1), Lagos: piloto.** La sala está toda bajo el agua y sale por la puerta del techo (cols 18-21) a L3. El
   gólem sube nadando por x=19.9 hasta y≈22-24 (`sale por 1 (T)`), y en cuanto la cabeza asoma bajo la puerta (la fila
   de la puerta no es agua: `HeadOut`) el piloto deja de pulsar el salto (`jumpHeld = prevJump && ...`, regla de la
   pasada agua-borde) y se hunde los 20 m hasta el fondo; allí vuelve a nadar y repite el ciclo (traza: tres subidas de
   y≈1 a y≈24 en 33 s, `vy` ±3.5). El juego no ha cambiado en el agua (`Agua.cs` sólo aspecto desde r4) y en r4 esta
   misma sala pasó en 19.2 s: un jugador que sube con el salto y pulsa al asomar sale. Arreglo propuesto (piloto):
   bajo una puerta de techo en agua, no aplicar la regla de "no volver a pulsar al flotar". Capturas
   `atasco-l5-arriba.png` (bajo la puerta) y `atasco-l5-hundiendose.png` (en el fondo, de vuelta).
2. **B12 (1>2), Sima: piloto.** Con `TAPON:B12` el tapón está abierto (es la misma bandera para el de G7, `WorldLocks.
   PlugFlag`). El piloto sube la liana y en lo alto pasa a `trepa pared` (`NavPilot.Leave`, rama `WallDir`), que no
   mira si se tiene TREPAR (el tramo de Sima no lo tiene): se queda 15 s saltando en el sitio en x=22.65, en el borde
   izquierdo del hueco (cols 22-25; la liana acaba en cols 23-24), con la cabeza contra la roca (y no pasa de 32.7).
   Arreglo propuesto: la trepa por pared sólo con TREPAR, y centrarse bajo la puerta (x≈24) antes del salto final.
   Para mirar una persona: que el hueco del techo de B12 y el agujero del suelo de G7 (cols 25-28 en G7) casen en el
   mundo; en la captura el claro de luz queda a la derecha del gólem. Capturas `atasco-b12-arriba.png` (saltando hacia
   la liana del hueco) y `atasco-b12-tapon.png` (atascado: sólo asoman las piernas en el borde superior, la cámara
   no sube más allá del techo de la sala).
3. **G12 (1>2), Cornisa: piloto.** Al cruzar el pozo de lianas del Mirador (cols 13-16, lianas en 14-15) el piloto
   salta a la liana (`salto (12,6)->(14)`), no la agarra y cae por la puerta 9 a B1 en 2.4 s (`desvío`). El salto
   entero del hueco o el agarre bastan (en la pasada lianas-validador pasó 9/9). Probable regresión del salto lateral
   desde liana (8fce220). Capturas `atasco-g12-salto.png` y `atasco-g12-cae.png`. El resto de la Cornisa, 8/8.
4. **K5 (1>3), Pozo: piloto.** El gólem llega a 2 m y se queda de pie sobre el sello `Q` del suelo (cols 124-128) 50 s.
   El juego lo ofrece: la captura muestra la placa "Pulsa ↑ para leer" (PixelUi, con la tecla del esquema HK). El
   piloto no lo abre porque `NavPilot.Blocked` sólo busca bajo los pies `M` y `p`, no una puerta de suelo `L`/`Q`
   (estado `(124,7)->(125,11) t0`, `obstaculo=-x0`). Arreglo propuesto: añadir `L` y `Q` a lo que se mira bajo los
   pies. Captura `atasco-k5-sello.png`.

Capturas de zona del recorrido (una por zona, `zona-*.png`): L11, M5, F1, S6, K1, R9, H1, N1.

### Cosas raras vistas en las capturas (sin arreglar)

| Prioridad | Dónde | Qué |
|---|---|---|
| Media (arreglado en arte-salas-dia) | K5, sello del Pozo (`atasco-k5-sello.png`) | La losa del sello se ve como un disco plano con hierba encima, no como piedra tallada, y los tres glifos salen diminutos y en su borde de abajo, medio fuera, sobre el hueco: `AncientDoorEntity` los reparte a lo alto (`Cells.height * 0.3`, tamaño `min(ancho*0.42, alto*0.26)`), y una puerta de suelo de 1 fila los deja de 0.26 m y apretados. Es lo que el jugador tiene que "leer" para entrar al Pozo |
| Media (arreglado en arte-salas-dia) | M5, Aguas muertas (`zona-aguas-M5.png`) | Sala casi negra fuera de la columna de agua; el agua es un bloque azul plano con rayas verticales y el gólem apenas se distingue dentro. Ilegible a zoom real |
| Media (arreglado en arte-salas-dia) | R9, Ruinas (`zona-ruinas-R9.png`) | Muy oscura; el fondo son bloques rectangulares lisos (pilares cuadrados), contra la regla "nada cuadrado" |
| Baja (arreglado en arte-salas-dia) | L5, Fondo del lago (`atasco-l5-*.png`) | La roca entre la cámara alta y el pasillo (cols 24-28) es un bloque casi negro sin textura: se lee como un vacío, no como roca |
| Baja (arreglado en arte-salas-dia) | F1, Hornos (`zona-hornos-F1.png`) | Detrás del gólem, rectángulos oscuros de fondo y un pilar de bloques apilados; se nota lo cuadrado |
| Baja (arreglado en atascos-dia) | H1, Pozo (`zona-pozo-H1.png`) | A los 2.5 s de entrar (cayendo del sello) el gólem queda medio fuera por abajo de la pantalla: la cámara va por detrás en la caída |
| Baja | B12 arriba (`atasco-b12-tapon.png`) | Con el gólem en la boca del techo la cámara no sube: sólo se le ven las piernas en el borde superior |
| Baja (arreglado en arte-salas-dia) | K1, Cornisa (`zona-cornisa-K1.png`) | Una rama suelta asoma en el borde izquierdo a media altura, sin tronco que la sostenga |

Sin texto con la fuente por defecto ni cajas que no sean PixelUi en lo que se vio (HUD, nombre de sala "Mirador",
placa de "Pulsa ↑ para leer"). No se probaron menús ni la pantalla de controles nueva (fuera del recorrido).

## Resultado por sala (pasada anterior)

Fuentes: `Builds/recorrido-mundo/r2` (build con las correcciones hasta el agua) y `r4` (Lagos con nado y la puerta de
glifos del suelo corregida). "Piloto" = el fallo es del piloto, no de la sala; "Sala" = fallo real de la sala o del juego.

| Zona | Sala | Llegó | s | Golpes | Observación |
|---|---|---|---|---|---|
| Lagos | L11 | sí | 2.7 | 0 | |
| Lagos | L1 | sí | 8.0 | 0 | |
| Lagos | L2 | sí | 26.1 | 1 | |
| Lagos | L3 | sí | 29.5 / 20.7 | 3 / 1 | Sala/juego (CORREGIDO): la puerta de glifos `L` del suelo (hacia L10) no se podía leer de pie sobre ella (`feet.y <= max.y` con los pies un skin por encima). En r2 9 intentos sin abrir; con el arreglo en `AncientDoorEntity` pasa |
| Lagos | L4 | sí | 2.5 | 0 | final del tramo (AGUA) |
| Lagos | L13 | sí (r4) | 20.7 | 2 | en r2 atasco del piloto al nadar (no sabía nadar: en agua se sube con salto mantenido) |
| Lagos | L5 | sí (r4) | 5.3 / 19.2 | 0 / 1 | |
| Lagos | L6 | sí | 14.6 | 0 | |
| Lagos | L10 | sí | 2.5 | 0 | |
| Lagos | L7 | sí | 13.7 | 1 | |
| Lagos | L12 | sí | 2.7 | 0 | |
| Lagos | L8 | sí | 2.5 | 0 | |
| Aguas | M6 | no (r4) | 27 | 0 | Piloto: flota en la superficie y el campo alterna arriba/abajo; corregido el código (mira más allá de pasos verticales) pero no re-ejecutado |
| Aguas | M5 | sí | 13.9 / 4.1 | 0 | |
| Aguas | M4 | sí | 30.9 / 34.0 | 1 / 2 | |
| Aguas | M3 | sí | 7.0 / 7.3 | 0 | |
| Aguas | M2 | no (r2) | 17 | 0 | Piloto: nado (build sin nado); no re-ejecutado |
| Aguas | M1 | sí (2ª pasada) | 14.8 | 1 | 1ª pasada: piloto, nado |
| Aguas | M0 | sí | 4.6 | 0 | |
| Aguas | (B9 entrada) | no | 23 | 1 | Piloto: la bajada por agua turbia `w` se abre con la carga (con AGUA); añadido al piloto, no re-ejecutado |
| Hornos | F1 | sí | 7.4 | 1 | |
| Hornos | F2 | sí | 18.1 | 0 | |
| Hornos | F3 | sí (2ª) | 7.9 | 0 | 1ª pasada: el piloto salió por la puerta 3 (a F7) en vez de la 2. Piloto |
| Hornos | F4 | sí | 20.3 / 19.0 | 2 | |
| Hornos | F6 | sí | 10.3 / 9.2 | 0 | |
| Hornos | F5 | sí | 0.5 / 21.3 | 0 | |
| Hornos | F7 | sí | 10.0 | 1 | |
| Hornos | F8 | sí | 2.5 | 0 | |
| Hornos | F9 | sí | 2.5 | 0 | |
| Hornos | (B6 entrada) | no | 17 | 0 | Piloto/plan: el nodo `N` de B6 ya sanado (CORAZON) seguía sólido porque el estado del mundo no venía purificado; el planificador ya pasa `-nucleoPurified` con las salas de esferas anteriores, no re-ejecutado |
| Sima | S6 | sí | 13.2 | 0 | |
| Sima | S5 | sí | 19.6 / 21.8 | 1 | |
| Sima | S3 | sí | 2.1 | 0 | |
| Sima | S4 | sí | 5.9 / 6.4 | 0 | |
| Sima | S7 | **no** | 31 | 0 | **Sala (fallo real, sin corregir)**: caída sin salida sin AGUA. La puerta de arriba (cols 6-9) está al lado de las raíces (cols 10-11), con roca encima de ellas; en el juego la liana centra el cuerpo y el salto desde liana es el 85 % (≈1.7 m), así que no se llega a meter el cuerpo bajo la puerta. El validador lo da por bueno porque deja el cuerpo medio fuera de la liana. Arreglo propuesto: raíces en cols 8-9 bajo la puerta y recortar las repisas de las filas 6 y 22 a cols 1-7 (`salas_sima.py`) |
| Sima | S1 | sí | 4.6 | 0 | (en una pasada anterior del mismo tramo) |
| Sima | S2 | sí | 2.5 | 0 | (pasada anterior) |
| Cornisa | K1-K8 | no recorridas | | | el tiempo se acabó antes del tramo |
| Ruinas | R1-R9 | no recorridas | | | |
| Pozo | H1-H2 | no recorridas | | | |
| Núcleo | N1-N3 | no recorridas | | | |

Salas de otras zonas que el tramo cruza (B13, B4, B3, B2, B1, B12, G7, G6, G4, G3): todas llegaron en la última pasada
de Sima salvo B12 (salida superior por el tapón: atasco del piloto, ya corregido para trepar la liana).

## Fallos reales encontrados

1. **L3, puerta de glifos en el suelo** (juego): no se podía leer de pie encima. Corregido en `RoomEntities.cs`
   (`AncientDoorEntity`: una puerta más ancha que alta admite los pies hasta 0.6 m sobre su tapa).
2. **S7, sin salida sin AGUA** (sala): corregido en la pasada lianas-validador (raíces bajo la puerta).
3. **Diferencia del modelo**: corregida en el validador (ver arriba); encontró además L10, G4 y B6.
4. **Pendiente del modelo**: las puertas laterales siguen contando como tocadas a 2 celdas aunque el cuerpo no quepa
   (K5 lo escondía); un barrido de puertas laterales con suelo interior elevado no encontró más casos.

## Pendiente

- Piloto: R2 tramo 2 resuelto (pasada piloto-r2). M2 de izquierda a derecha resuelto (pasada agua-borde).
- Piloto (pasada 2026-12-04 tarde): L5 bajo la puerta del techo en agua, trepa por pared sin TREPAR en B12, agarre de
  la liana del pozo en G12, abrir el sello `Q` del suelo en K5. Recorrido sin atascos del juego: 92/96.

- Hecho en la pasada 2026-12-04 tarde: todas las zonas recorridas en juego con la build de main, capturas de las ocho en
  `production/qa/evidence/recorrido-dia/`.
