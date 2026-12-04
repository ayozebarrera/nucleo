# Red de raíces sanas (viaje rápido)

Decisión del desarrollador (2026-12-04): "Viaje: red de raíces". Origen: `design/referencias/hollow-knight-silksong.md`
(adaptación de viaje rápido, fila "Red de raíces sanas").

## Reglas
- Cada zona con jefe y altar de descanso tiene un **altar principal** en la red. Queda **conectado** cuando todas sus
  `needFlags` están puestas en la partida: el corazón de la zona curado = su jefe purificado (`<sala>:boss`).
- Datos en `Assets/Nucleo/Data/Resources/red-raices.json` (zona, sala del altar, condición, fundidos). Hoy:
  Grieta G9 (G11), Bosque B8 (B10), Lagos L6 (L8). Aguas muertas, Hornos y Ruinas no tienen altar de descanso;
  el Núcleo (N1/N2) queda fuera por ser el final.
- Descansando en un altar conectado con al menos otro destino, junto a la placa "Pulsa E para ver las vetas" aparece
  una placa pequeña del kit con el icono `map_root` (respira) y la tecla **Q** (mando: **LB**); esa tecla abre la red
  directamente. La pantalla del altar (vetas) sigue ofreciendo **Q / LB / RB → red de raíces**. En la red: flechas
  eligen, J viaja, Q va a las vetas, E / Espacio / Esc cierran.
- Viajar: raíces sanas (verdes, gruesas, con una rama cada una) crecen del suelo alrededor del gólem acurrucado y se
  cierran sobre él como un capullo; el gólem se hunde en la roca, las raíces bajan con él, suben motas verdes y ámbar y
  la pantalla se funde a negro (empieza al 80 % del hundimiento). El punto de guardado pasa al altar elegido, se carga la
  sala; mientras se aclara el fundido las raíces brotan del altar, el gólem emerge de la roca y las raíces vuelven a las
  grietas (vida y núcleo llenos, partida guardada). Aviso "Las raíces sanas te llevan." Tiempos en
  `red-raices.json` (`sinkSeconds` 1,1 s, `emergeSeconds` 1,2 s; curvas en `RootTravelAnim`).
- No hay estado nuevo en la partida: la conexión se deduce de las banderas de jefe ya guardadas.

## Pantalla
Kit PixelUi: panel ancho (600x316) con título y, en el lecho de piedra del mapa (`PixelUi.Well`), el mismo mundo que la
página Mundo del mapa (`MapScreen.DrawWorldRooms`: salas visitadas con su tamaño y lugar reales, color de zona al
purificar, puertas, salas vistas en contorno), sin las marcas del mapa. Encima: altares conectados con el icono
`map_root` donde está de verdad el altar en su sala (`WorldMap.RestPoint`), raíces verdes con raicillas que crecen
(0,5 s) del altar actual a cada destino, cabeza del gólem en el actual, cursor del mapa en el elegido. Texto solo del
elegido (zona + sala).
En el mapa (zona y mundo) los altares conectados usan `map_root` y la leyenda "Raíz sana".

## Código y pruebas
- Reglas puras: `Assets/Nucleo/Scripts/Gameplay/RootNetwork.cs`; tests `Assets/Tests/EditMode/RootNetworkTests.cs`.
- Pantalla: `Assets/Nucleo/Scripts/World/RootScreen.cs`; juego: `ZoneGame.Raices.cs`; aviso al descansar, tecla
  directa y animación del viaje: `ZoneGame.RaicesViaje.cs` (curvas puras en `Gameplay/RootTravelAnim.cs`, tests
  `Assets/Tests/EditMode/RootTravelTests.cs`).
- QA: `-nucleoRoots <s>[,destino[,espera]]` acurruca al gólem en el altar de la sala, abre la red y viaja;
  `-nucleoRootsOpen <s>` solo lo acurruca y abre la red más tarde (captura del aviso).
  Evidencia: `production/qa/evidence/red-raices/` y `production/qa/evidence/raices-pulido/`.

## Pendiente
- Nada de lo listado el 2026-12-04: el aviso y la tecla al descansar, el mundo con la forma real de las salas y la
  animación de hundirse y emerger están hechos (raices-pulido). Los sonidos propios (`raices_open/select/sink/wake`)
  los conecta otra rama.
