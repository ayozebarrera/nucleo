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

## Resultado por sala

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
2. **S7, sin salida sin AGUA** (sala): ver tabla; anotado, sin corregir (cambia el aspecto de la sala).
3. **Diferencia del modelo**: el validador da al salto desde liana 2 filas y deja el cuerpo medio fuera de la liana;
   el juego centra el cuerpo en la liana y salta un 85 %. Puede haber más casos como S7 en salas no recorridas.

## Pendiente

- Re-ejecutar con la build actual: `tools/qa/recorrido-mundo.sh` (todas las zonas, ~1 h; planes en ~4 min, o
  `--planes Builds/recorrido-mundo/planes-v3` ya hechos con `-nucleoPurified`).
- Cornisa, Ruinas, Pozo y Núcleo sin recorrer en juego; capturas sólo de Lagos, Aguas, Hornos y Sima
  (`production/qa/evidence/recorrido-mundo/`).
