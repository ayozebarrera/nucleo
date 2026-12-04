# Red de raíces sanas (viaje rápido)

Decisión del desarrollador (2026-12-04): "Viaje: red de raíces". Origen: `design/referencias/hollow-knight-silksong.md`
(adaptación de viaje rápido, fila "Red de raíces sanas").

## Reglas
- Cada zona con jefe y altar de descanso tiene un **altar principal** en la red. Queda **conectado** cuando todas sus
  `needFlags` están puestas en la partida: el corazón de la zona curado = su jefe purificado (`<sala>:boss`).
- Datos en `Assets/Nucleo/Data/Resources/red-raices.json` (zona, sala del altar, condición, fundidos). Hoy:
  Grieta G9 (G11), Bosque B8 (B10), Lagos L6 (L8). Aguas muertas, Hornos y Ruinas no tienen altar de descanso;
  el Núcleo (N1/N2) queda fuera por ser el final.
- Descansando en un altar conectado con al menos otro destino, la pantalla del altar (vetas) ofrece **Q / LB / RB
  → red de raíces**. Flechas eligen, J viaja, Q vuelve a las vetas, E / Espacio / Esc cierran.
- Viajar: fundido a negro, el punto de guardado pasa al altar elegido, se carga la sala y el gólem despierta
  acurrucado en el altar (vida y núcleo llenos, partida guardada). Aviso "Las raíces sanas te llevan."
- No hay estado nuevo en la partida: la conexión se deduce de las banderas de jefe ya guardadas.

## Pantalla
Kit PixelUi: panel con título, un mundo en miniatura (salas visitadas como bloques de piedra, posiciones `mapX/mapY`),
altares conectados con el icono `map_root` (llama del descanso con raíces verdes), raíces verdes del altar actual a
cada destino, cabeza del gólem en el actual, cursor del mapa en el elegido. Texto solo del elegido (zona + sala).
En el mapa (zona y mundo) los altares conectados usan `map_root` y la leyenda "Raíz sana".

## Código y pruebas
- Reglas puras: `Assets/Nucleo/Scripts/Gameplay/RootNetwork.cs`; tests `Assets/Tests/EditMode/RootNetworkTests.cs`.
- Pantalla: `Assets/Nucleo/Scripts/World/RootScreen.cs`; juego: `ZoneGame.Raices.cs`.
- QA: `-nucleoRoots <s>[,destino[,espera]]` acurruca al gólem en el altar de la sala, abre la red y viaja.
  Evidencia: `production/qa/evidence/red-raices/`.

## Pendiente
- Animación propia de "hundirse en la roca" (ahora solo fundido) y sonido propio.
- El mundo en miniatura usa la rejilla gruesa `mapX/mapY`, no la forma real de las salas del mapa del mundo.
- Abrir la red directamente al descansar (ahora se llega desde la pantalla de vetas).
