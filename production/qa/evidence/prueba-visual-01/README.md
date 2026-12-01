# Prueba visual 01 — 3D renderizado como pixel art (2026-12-01)

Build: `tools/build/build-macos.sh`. Capturas: `tools/qa/shots.sh <dir> "t:nombre,..."` (player oculto y sin sonido,
1920x1080 en ventana sin bordes). Todas las capturas están al zoom real del juego (480x270 escalado x4).

| Archivo | Qué muestra |
|---|---|
| `01-corrupcion.png` | t=0.8 s: zona gris, quieta; cristales tapando la cueva |
| `02-golpe.png` | t=1.8 s: el gigante con el brazo arriba |
| `02b-impacto.png` | t=2.1 s: el puño toca el suelo, destello del frente |
| `03-onda.png`, `04-onda-avanza.png` | el color vuelve desde el golpe con un frente brillante |
| `05-purificado.png` | t=10 s: todo purificado, los cristales han desaparecido |
| `05-sin-paleta.png`, `05-sin-contornos.png` | lo mismo sin el ajuste de paleta / sin contornos, para comparar |
| `06-viento.gif` | 2 s de hierba y árboles al viento (recorte 1:1) |

## Cómo está hecho

- `PixelCameraRig`: dos cámaras ortográficas a 482x272 (480x270 + 1 px de margen): color y normal+profundidad (mismos
  shaders; se distinguen por el plano cercano). La cámara se coloca en la rejilla de píxeles y el resto subpíxel se aplica
  al reescalar, así el mundo no "nada" y el scroll es suave.
- `Nucleo/Composite`: escala entera, contornos (saltos de profundidad oscurecen, pliegues convexos aclaran), cielo por
  bandas con nubes, y ajuste de cada píxel a una paleta de 51 colores (OKLab).
- `Nucleo/Toon`: luz en 4 bandas, sombras duras, musgo en caras hacia arriba. `Nucleo/Grass`: ~42 000 briznas con viento,
  sin contorno. `Nucleo/Water`: transparencia leyendo la textura opaca, color por profundidad, espuma y destellos.
- Corrupción: elipsoide global; desatura, oscurece y para el viento; borde con *dither* ordenado. La purificación es una
  esfera que crece desde el puño, con un frente brillante; los cristales se encogen al pasar la onda.
- Todo es geometría procedural (sin modelos importados ni imágenes de IA).

## Comprobado y no comprobado

- Comprobado mirando las capturas: lo de la tabla. Viento: entre dos fotogramas a 1 s, cambia el 35–43 % de los píxeles
  de la hierba purificada.
- **No comprobado:** que la hierba corrupta esté totalmente quieta en movimiento (solo hay capturas fijas de esa fase; el
  shader multiplica el viento por (1 − corrupción)); el scroll con la cámara en movimiento (en la prueba la cámara está
  fija salvo la sacudida del golpe); rendimiento (no medido); audio (no hay).
