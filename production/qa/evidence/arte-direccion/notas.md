# Dirección de arte, ronda 2: A / B / C (2026-12-03)

Capturas: `<sala>-A|B|C.png` en G1, G2, G7, B1, B3, B10 y P2 (1920x1080, zoom real, mismo instante t=3 s, entrada por la puerta izquierda).
Flag de desarrollo: `-nucleoArtVariant B|C`. Sin flag = A, idéntico a main (el composite no ejecuta el bloque de arte).
Datos: `Assets/Nucleo/Data/Resources/variantes-arte.json`; código: `ArtVariant.cs`, `ArtVariantDriver.cs`, bloque `Art*` en `NucleoComposite.shader`.

**A (main):** sin cambios.

**B, la luz cuenta la historia:** luz clave cálida desde arriba a la derecha con 4 escalones de valor (arriba +22 %, abajo -45 %),
abanico de rayos cálidos (más fuertes con abertura, a un 35 % sobre el plano de juego), contraste x1.3, sombras hacia azul frío
(3a4f9a), luces hacia ámbar (ffcf7a), corrupción oscurecida un 55 % y borde superior cálido (ffc35a) en el gólem y el suelo jugable.
Coste: un pase de pantalla en baja resolución (3 lecturas extra de profundidad por píxel); tiempo de frame no medido. Riesgo: los
rayos son de pantalla, no del mundo (no siguen la abertura real de cada sala) y el borde cálido también aparece en lianas y matas del plano.

**C, profundidad de cuadro:** plano de juego saturado x1.55 y contraste x1.2; detrás, 4 escalones de bruma (33.5/38/46/60 m,
22/42/60/76 % hacia la niebla aclarada x1.25); siluetas casi negras delante: tronco a la izquierda, raíz colgante a la derecha,
labio de roca arriba con hebras, montículos en las esquinas de abajo; el primer plano del mundo pasa a casi negro (020405).
Coste: un pase de pantalla con ~5 evaluaciones de ruido por píxel en los bordes; no medido. Riesgo: el marco es de pantalla con
parallax (x0.8 de la cámara), no geometría; puede leerse como máscara. El tronco izquierdo llega cerca del gólem al entrar por la puerta izquierda (P2).

No verificado: movimiento (parallax del marco, parpadeo de los rayos al moverse la cámara), saltos de escalón al andar, rendimiento real,
cinemáticas, título y mapa con las variantes.
