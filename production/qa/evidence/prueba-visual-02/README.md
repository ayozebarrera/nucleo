# Prueba visual 02: más lejos y con modelos CC0 (2026-12-01)

Feedback de la 01: "muy cerca y todo muy grande", el agua cortada de frente queda rara, la cueva es horrible, probar con
un modelo CC0 para el gigante.

| Archivo | Qué muestra |
|---|---|
| `01-corrupcion.png` … `05-purificado.png` | Zoom **lejos** (por defecto): 640x360 x3, 41,6 x 23,4 m en pantalla, gigante de 7,6 m |
| `06-…-zoom-medio.png`, `07-…-zoom-medio.png` | Zoom **medio** (`-nucleoZoom medio`): 640x360 x3, 32 x 18 m |
| `08-golem-piezas.png` | Mapa de piezas del golem (perfil y frente) usado para agruparlas en cuerpo y brazos |

## Cambios

- Escala: resolución interna 640x360 (x3) en lugar de 480x270 (x4), y más metros por píxel. Cámara inclinada 18° en vez de 12°, para ver algo de suelo.
- Gigante: "Golem" de Darwin Yamamoto (CC-BY 3.0). Convertido por piezas, sin maza; el brazo libre se duplica en espejo para el otro lado y los brazos se alargan (x1,3). Golpe animado por código con IK de dos huesos.
- Cueva: arco `gate-rock` y aguja del Modular Cave Kit de Kenney (CC0) metidos en una colina de rocas con mucho musgo; el interior es un plano oscuro.
- Árboles, arbustos, rocas, tronco y setas: Nature Kit de Kenney (CC0), recoloreados con la paleta.
- Agua: estanque detrás del borde del prado; ya no hay corte frontal.
- Créditos en `Assets/Art/CREDITS.md`.

## No comprobado

Movimiento de cámara/scroll, rendimiento (~95 000 briznas de hierba, no medido) y la hierba corrupta en movimiento.
