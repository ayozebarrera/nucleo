# Nivel de estilo exigible (decisión del desarrollador, 2026-12-02)

"Ese nivel de estilo es inaceptable": una pila de piedras exactamente iguales en la Galería de cristales. Reglas
para todo el juego:

1. **Nada repetido idéntico.** Ningún elemento visible se construye apilando o alineando copias iguales (piedras,
   raíces, hojas, bloques). Cada pieza varía en forma, tamaño, giro y color, y el conjunto se lee como una sola cosa
   natural (una pared agrietada, una maraña de raíces), no como una pila de clones.
2. **Nada cuadrado.** La corrupción, los bloqueos y los obstáculos no muestran el contorno de la cuadrícula: sus
   bordes son orgánicos y se meten en la roca de alrededor. La colisión puede ser rectangular; lo que se ve, no.
3. **Lo que no se puede abrir aún se distingue a primera vista** de lo que sí: otro material y otro color (agua
   turbia que parece agua, raíces profundas rojo oscuro), nunca el mismo lila de la costra que se purifica.
4. **Profundidad legible.** Cada capa del fondo tiene su valor y su color; nada flota (todo árbol o roca del fondo se
   apoya en un suelo de su misma capa); no se mezclan colores de capas distintas en la misma silueta.
5. **Se comprueba antes de entregar** con `tools/qa/pase.sh`. Si la comprobación de salas falla, la build no se
   entrega sin avisar y sin que el desarrollador lo acepte.
