# Prueba visual 03: una sala de metroidvania (2026-12-01)

Dirección acordada tras la 02 (referencia Silksong, ver `design/concepto.md` § Decisiones de estilo): sala cerrada, cámara
en perspectiva, composición por capas y gigante de unos 2,4 m (el amigo, de 1,7 m, al lado para comparar).

| Archivo | Qué muestra |
|---|---|
| `01-pixel-…` a `04-pixel-…` | Versión **pixelada**: 640x360 x3, paleta de 58 colores |
| `05-suave-…` a `08-suave-…` | Versión **suave**: resolución completa, sin ajuste de paleta (mismo sombreado por bandas y contornos) |

Momentos de cada serie: corrupción (t=0,8), impacto (2,1), onda (3,0) y purificado (10).

## Capas

- Delante (z −4 a −7): siluetas oscuras de setas, plantas y lianas que bajan del techo (se oscurecen con la cercanía).
- Plano de juego (z 0): suelo de musgo, tres repisas, el gigante y el amigo; a la derecha, salida tapada por cristales de corrupción.
- Detrás: muro de rocas apiladas con un hueco central; más allá, pilares hundidos en niebla verde-amarilla y un fondo luminoso.
- Atmósfera: niebla por profundidad, rayos de luz por una grieta del techo, ~260 esporas flotando y un viñeteado que oscurece los bordes.

## No comprobado

Scroll con cámara en movimiento (la perspectiva hace paralaje real, pero no se ha probado moviendo la cámara), rendimiento
y movimiento de lianas y esporas (solo hay capturas fijas).
