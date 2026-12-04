# El mapa cuadra (2026-12-04)

Regla del desarrollador: *"El mapa tiene que cuadrar en la medida de lo posible para que el jugador no se pierda. Si
hay una bajada y miro el mapa, tiene que quedar claro que la sala de abajo es esa."*

Se aplica a la página **Mundo** del mapa (`WorldMap.cs`, espejo `tools/design/mapa_mundo.py`): cada sala en sus celdas
(`mapxy` en `tools/design/salas_*.py`), y cada puerta en la celda de su borde más cercana a su centro.

## Qué se exige

| Conexión | Debe quedar | Si no | Comprobado en |
|---|---|---|---|
| Bajada / subida (agujero de suelo o techo, liana, pozo) | la otra sala en la misma columna, justo debajo (o encima) del hueco | **falla** (`bajada desalineada`) | `check_rooms.sh`, `WorldMapTests` |
| Puerta lateral | la otra sala al lado, con su puerta a la misma altura | **falla** (`puerta a otra altura`, `puerta al revés`) | `check_rooms.sh`, `WorldMapTests` |
| Dos salas en la misma celda | nunca | **falla** (`solape`) | `check_rooms.sh`, `WorldMapTests` |
| Par en línea pero más lejos | se dibuja una barra que cruza el hueco; ninguna sala puede quedar debajo de la barra | observación (`puerta lejos (n)`); que la barra pase por debajo de otra sala falla en `WorldMapTests` | `check_rooms.sh`, `WorldMapTests` |

`python3 -I tools/design/mapa_mundo.py` lista todas las conexiones que no se tocan, con las celdas de desajuste y hacia
dónde, y los solapes. `--proponer [semilla [iteraciones]]` busca una colocación que cumple la tabla (unos minutos) y
`--aplicar FICHERO` la escribe en los `mapxy`.

## Regla nueva: una celda por destino en cada borde

G7 (Cámara del eco) tiene dos agujeros en el suelo: uno a G6 y otro a B12. Con 44 casillas de ancho ocupaba una sola
celda, así que los dos agujeros caían en la misma celda y solo una de las dos salas podía estar debajo. Ahora una sala
ocupa, a lo largo de cada borde, al menos tantas celdas como salas distintas alcanzan sus puertas en ese borde, y si dos
puertas a salas distintas caen en la misma celda se reparten en orden a las celdas vecinas. Solo cambia a dos salas:

- **G7** pasa a 2×1: G6 queda bajo el agujero izquierdo y **B12 justo debajo del agujero derecho** (el caso que
  motivó la regla; antes B12 estaba 5 celdas a la izquierda y 3 más abajo).
- **G3** pasa a 1×2: G2 a la altura de su puerta de arriba y S1 (la Sima) a la de abajo.

## Resultado (2026-12-04)

97 conexiones: **80 se tocan, 17 en línea más lejos, 0 desalineadas, 0 solapes.** Todas las bajadas quedan en la
misma columna que su hueco; todas las puertas laterales, a su altura.

## Lo que no cuadra del todo, y por qué

Las 17 conexiones que quedan "más lejos" están en su línea (misma columna o misma fila) pero no pegadas. No se pueden
pegar todas: el mundo tiene bucles, y las salas reales de un bucle no cierran sobre la rejilla de celdas (por ejemplo,
el bucle G2-G3-G4-G6-G7-G8 sube y baja con salas de tamaños distintos). Al cerrar el bucle una de sus puertas tiene que
estirarse. La búsqueda elige estirar la que menos estorba y mantiene el hueco vacío (la barra nunca pasa por debajo de
otra sala, para que no parezca que la puerta lleva a otra).

| Conexión | Celdas | Por qué |
|---|---|---|
| G2.4 → G8 (techo) | 2 | bucle G2-G3-G4-G6-G7-G8 |
| G6.2 → G7 (techo) | 3 | el mismo bucle |
| G7.2 → G8 (lateral) | 3 | el mismo bucle |
| G7.3 → G9 (lateral) | 2 | G9 no puede ir pegado: debajo de G12 baja la barra de B1 → G12 |
| B1.9 → G12 (techo) | 3 | bucle B1-B12-G7-G11-G12 |
| G2.3 → G10 (suelo) | 4 | bucle Grieta-Sima-Aguas (G2-G3-S1-…-M1-M0-G10) |
| G3.4 → S1 (lateral) | 3 | el mismo bucle |
| S2.2 → S3 (lateral) | 3 | el mismo bucle |
| M1.3 → S7 (techo) | 2 | el mismo bucle |
| B1.2 → B2 (lateral) | 3 | bucle Bosque-Grieta-Sima (B1-B12-G7-…-S6-B13-B4-B3-B2) |
| B3.2 → B4 (suelo) | 4 | el mismo bucle |
| K1.1 → G12 (lateral) | 8 | bucle Cornisa-Hornos-Bosque (K1-K4-F9-…-B1-G12) |
| F7.2 → F8 (lateral) | 2 | bucle Hornos-Bosque-Aguas-Lagos (F7-F3-…-L13-L5-L3-F8) |
| F8.2 → L3 (suelo) | 2 | el mismo bucle |
| L3.5 → L5 (suelo) | 2 | L5 (2 celdas) dejaría a L10 sin sitio bajo el otro agujero de L3; L10 va pegado y L5 una fila más abajo |
| R4.3 → R6 (lateral) | 4 | bucle Ruinas-Lagos-Hornos-Cornisa (R4-R2-…-K8-R9-R8-R6) |
| K8.2 → R9 (suelo) | 7 | el mismo bucle |

Otra observación que queda: **G10 suelta** (no toca ninguna sala de La Grieta). G10 baja de G2 y sale a las Aguas
muertas (M0), así que queda entre la Sima y las Aguas.

## Mapa de zona (página Mapa)

La página de zona no usa `mapxy`: coloca las salas desde su geometría real (`MapLayout.cs` / `mapa_layout.py`), con
cada puerta a la altura exacta de la otra. Ahí sigue una sola observación, del mismo bucle: G2.4 → G8 no cierra (el
bucle de La Grieta en casillas reales no cierra); arreglarlo pide cambiar la geometría de las salas, fuera de este
encargo.

## Mapa completo publicado

`design/mapa/mapa-completo.html` (`tools/design/mapa_completo.py`) dibuja ahora el mundo tal como lo coloca la página
Mundo (antes usaba un esquema de 2026-12-02 con zonas sin construir y ya no se podía generar).

## Comprobado en el juego

Capturas a zoom real de la página Mundo en `production/qa/evidence/mapa-cuadra/` (`tools/qa/mapa-cuadra-manifiesto.txt`):
`mc-gb.png` (La Grieta y el Bosque, en B12: B12 justo debajo del agujero derecho de G7) y `mc-todo.png` (todo el mundo
visitado). Al sacar la segunda salió un fallo que ya estaba en main: con el mundo entero visitado, la página Mundo
recolocaba los nombres de zona en cada evento de interfaz y el juego iba a pocos fotogramas por segundo. Ahora la
colocación se guarda hasta que cambian los nombres o las salas dibujadas (`MapScreen.DrawWorld`).
