# Revisión del mundo: zonas nuevas (2026-12-04)

Rama `revision-mundo`. Galería: `tools/qa/galeria.sh --manifest tools/qa/galeria-revision.txt --dest Builds/galeria-revision`
(57 salas de Lagos, Aguas muertas, Hornos, Sima, Cornisa, Ruinas, Pozo y Núcleo; entrada por defecto, todas las
llaves, 1920×1080). **Alcance real de la revisión:** las 57 capturas se miraron en hojas de contacto reducidas (12 por
hoja) y solo tres recortes a tamaño real (H1, R4, L4). Sirve para lo grueso (salas vacías, bloques negros, enemigos
en la entrada); no para el detalle fino del pixel art, que queda sin revisar. Solo se ve el encuadre de llegada de
cada sala, no el resto.

## Arreglado en esta rama

| Sala | Qué pasaba | Arreglo |
|---|---|---|
| L8 | La Serpiente no despertaba: está a 18 m de la orilla y el umbral era 13 m en horizontal y 6 m en vertical. Comprobado en juego: el héroe cruzó el fondo del lago de orilla a orilla con la jefa dormida. | `wakeDistance` 20 en `serpiente.json`, solo horizontal. Despierta con el héroe en x=8,6. |
| L8 | Los dos islotes (5 m sobre el agua) no tenían subida. | Una seta sumergida al pie exterior de cada uno; el lint lo exige ahora. Captura: `evidence/revision-mundo/l8-islote-con-seta.png`. |
| L7 y L8 | La seta sumergida no sacaba del agua: el agua frenaba el lanzamiento y el tope quedaba 5 m sobre el fondo (medido en L8: y máx. 7,3 con la superficie en 10). La seta de L7, a la misma profundidad, es la única subida a la repisa del jefe. | El lanzamiento conserva su velocidad hasta salir del agua (LD5). Comprobado en juego en L8 y en L7 (pies en y=15 en las dos). El "antes" de L7 no se midió en juego: se deduce de L8. |

## Arreglado después (rama `textos-arreglos`, 2026-12-04)

| Sala | Arreglo | Comprobación |
|---|---|---|
| H1 | La escoria pasa de la columna 22 del suelo (bajo la puerta del techo) a la repisa de la izquierda (8, fila 10), a unos 14 m de donde se cae. | Capturas de llegada a 1,5 s: antes el héroe llega con un golpe (corazones perdidos), después llega intacto: `evidence/textos-arreglos/h1-llegada-antes.png` / `h1-llegada-despues.png`. |
| R4 | El centinela pasa de la columna 32 a la 36 (de ~5 m a ~9 m de la liana de la puerta del techo), aún antes de las raíces profundas. | Lint sin problemas; `evidence/textos-arreglos/tx05-R4-centinela-apartado.png`. No se jugó la bajada. |
| L4 | La estera turbia sobre el agua limpia del manantial ya no es un bloque negro de borde recto: sin roca detrás, turbia un tono más clara, borde de abajo ondulado con lenguas de turbio que se hunden en el agua y raíces muertas colgando (`LockLooks.BuildPool(..., overWater)`). El charco turbio de G2 (sobre roca) no cambia. | `evidence/textos-arreglos/l4-agua-turbia-antes.png` / `tx03-L4-agua-turbia.png`. El agua limpia de debajo apenas se ve con la luz de esa sala (no se tocó). |

**Título y % de completado.** La ranura decía "esquirlas 0/7": `Completion.Fragments` era una constante. Ahora se
cuentan de las salas (`Inventory.ShardTotal`): 11. Revisado el %: cada cosa pesa lo mismo; hoy son 130 cosas
(83 salas sin el Pueblo, 7 jefes, 10 poderes, 11 esquirlas, 19 vetas: 16 en altares y 3 en el taller), así que cada
una vale ~0,8 %. Faltaban dos poderes en la lista (`PISOTON`, `TREPAR`); un test exige ahora que estén todos los del
catálogo. Todo es alcanzable, así que el 100 % es posible; no se ha jugado una partida completa para comprobarlo.

## Anotado, sin arreglar

Por orden de importancia.

1. ~~**H1 (Pozo):**~~ (arreglado, ver arriba) un enemigo (`x`, columna 22) está justo debajo de la puerta del techo (columnas 20–24). En la
   captura de llegada el héroe aparece pegado a él. Posible golpe forzado al entrar; no se ha comprobado si llega a
   golpear. Arreglo pequeño (moverlo unas columnas en `tools/design/salas_pozo.py`); no se hizo porque el pase ya
   estaba en marcha.
2. **Combate:** los cuatro jefes de suelo caen en 14–20 s pegando sin parar y sin recibir golpes (piloto). Ver
   `production/qa/jefes.md`; decisión de diseño.
3. **L8, diseño frente a lo construido:** el documento pide peñascos a 2 m; están a 5 m. Se dejó como estaba
   (la pelea y sus capturas están hechas a esa altura) y se anotó en `design/zonas/lagos-turquesa.md`.
4. ~~**L4 (Manantial):**~~ (arreglado, ver arriba) el agua turbia se ve como un rectángulo negro plano de borde recto junto a la orilla;
   desentona con el agua clara del resto de la zona. Puede ser lo querido antes de purificar el nodo.
5. **L5 y L6:** en el encuadre de llegada hay una franja vertical negra ancha y casi nada de decoración; se ven
   vacías al lado de L7 o L10.
6. ~~**R4 (Ruinas):**~~ (arreglado, ver arriba) un enemigo a unos 5 m de donde se cae al entrar por la puerta del techo. Menos grave que H1.
7. **Pozos y chimeneas (M0, M5, S1, F8, R7, H2):** más de media pantalla en negro a los lados. Es coherente entre
   zonas; se anota por si se quiere fondo.
8. **Aguas muertas (M0–M6):** muy oscura en miniatura; los contornos se leen, el fondo apenas. Sin juzgar a tamaño real.

Sin nada que anotar a esta escala: Hornos (F1–F9), Sima (S2–S7), Cornisa (K1–K8), Ruinas (resto), Núcleo (N1–N3).

## Sin hacer

- Recorrido de extremo a extremo por las zonas nuevas (el recorrido automático sigue siendo G1 → B1).
- Mirar las 57 capturas a tamaño real, y el interior de las salas más allá de la entrada.
