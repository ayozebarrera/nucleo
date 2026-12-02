# La Grieta jugable: pruebas (2026-12-02, noche)

Primera zona de `design/progresion-y-mapa.md`, construida y recorrida con pilotos automáticos (`-nucleoPilot`).
Todas las capturas al zoom real del juego (640x360 x3).

| Archivo | Qué comprueba |
|---|---|
| `01-recorrido-g1-g2.png` | G1: el altar da PURIFICAR, salto, costra purificada, paso a G2 (el amigo sigue) |
| `03-jefe-secuencia.png` | G7 → trepar a G11; el guardián (lluvia de cristales, golpe recibido), 3 golpes cargados rompen sus nodos, se derrumba; el altar da FUERZA |
| `04-embestida-y-fin.png` | La embestida rompe la pared reforzada → G12 → caída: fin de la zona |
| `05-atajo-del-amigo.png` | G8: el amigo se cuela y abre el mecanismo; se trepa y se sale a G2 por arriba |
| `06-galeria.png` | G3 (repisas, costra) → G4: costra, pared agrietada (puñetazo), foso de espinas, guardado → G6 |
| `07-raiz-y-lianas.png` | G6: purificar la Raíz madre da LIANAS; se trepa (el cuerpo se centra en la liana) → G7 |
| `08-muerte-y-guardado.png` | Morir en las espinas devuelve a la piedra de guardado |
| `09-todas-las-salas.png` | Las 11 salas con el aspecto final de esta noche |

Validación de recorridos por casillas: `design/mapa/grieta-validacion.txt` (`tools/design/salas_grieta.py`).
Tests: `tools/qa/run-tests.sh` → 31/31 (motor, trepar, embestida, salas, puertas, guardado).

## Fallos que encontraron los pilotos y ya están arreglados
- Al trepar, el hombro se enganchaba en el techo del hueco → el cuerpo se centra en la liana.
- Al llegar a una sala por un agujero del suelo, si se soltaba "arriba" se volvía a caer → se aparece de pie junto al agujero.
- Una carga completa rompía los tres nodos del guardián a la vez → uno por golpe.
- La repisa alta de G8 exigía un salto al límite → bajada 1 m.
- `fill` sin carácter tallaba aire: todas las repisas eran aire (lo detectó el validador).

## No comprobado
- La sensación de jugar la zona entera seguida a mano (los pilotos la recorren por tramos).
- El mando en la zona (solo teclado en los pilotos).
- Rendimiento.
