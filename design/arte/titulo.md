# Pantalla de título (2026-12-04, rama `titulo-piedra`)

## Decisión

Encargo del desarrollador: una pasada visual al título con letras de piedra en 3D, no tipografía. Primera versión con
el gólem de frente en primerísimo plano; tras verla, el desarrollador dio libertad de composición pidiendo algo
**diferente, llamativo y muy verde**, y que las letras (que le gustaron) fueran más juntas. Versión entregada:

- **HEART OF TELLUR en piedra tallada** asentado en la cresta de una **ladera de césped muy verde** con matas y flores
  (rosa y amarillo), bajo un **cielo luminoso** de tarde con haces de sol.
- **El gólem del juego, pequeño**, de pie en la ladera a la derecha, de espaldas, mirando hacia las letras. Es la malla
  del juego sin deformar (mismas piezas que `StoneGiant`, brazo libre duplicado como en el juego, escala uniforme).
- Detrás, el set del título (bioma `titulo`, cielo abierto y colinas lejanas verdes) **difuminado** por el composite.
- Menú y ranuras con el kit `PixelUi` encima de la ladera; subtítulo y línea de controles en `Bone` con contorno para
  leerse sobre el verde. Los iconos de final visto en las ranuras se conservan.

Descartado (queda en git y en `production/qa/evidence/titulo-piedra/descartado-cabeza.png`): la cabeza del gólem en
primerísimo plano. Con volúmenes añadidos se reconocía peor que la del juego; con la malla original (146 caras) a ese
tamaño se leía como una caja. El desarrollador la dejó opcional y se eligió la ladera.

## Método

- **Modelo:** `tools/art/titulo_piedra.py`, Blender sin ventana:
  `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -noaudio --python-exit-code 1 -P tools/art/titulo_piedra.py`.
  Escribe `Assets/Art/Models/Titulo/Resources/titulo-ladera.obj.txt` (formato `.obj.txt` del juego, lo lee `ObjLoader`).
  - Letras: cada letra son unos pocos trazos (polígonos convexos en una celda de altura 1) escritos en el script,
    **sin fuente**; extrusión con chaflán frontal irregular, fusión con remesh de vóxel, ruido de superficie,
    desconchones planos en las aristas convexas y diezmado a facetas. "OF" pequeño y centrado. Musgo (material
    `moss`) en caras hacia arriba, colgando un poco por el frente y con cojines de musgo.
  - Ladera: campo de alturas con cresta plana bajo las letras (que se hunden 0,07), pendiente fuerte hacia la cámara,
    ondulaciones suaves; dos verdes (`grass`, `grass_dark`) por manchas.
  - Matas (`sway_*`, un objeto cada una para que el viento las doble desde su base) y flores (`flower_a`, `flower_b`).
  - Determinista con `--seed` (7 por defecto). `--preview <dir>` deja un render de Workbench.
- **Juego:** `TitleProps` (`Assets/Nucleo/Scripts/World/TitleProps.cs`) carga la escena y la sujeta a la rejilla
  640x360 delante del set (sigue a la cámara ya ajustada al texel, sin temblor). Todo se dibuja con `Nucleo/Toon`
  (rampas de la paleta) bajo su **propia luz clave** (`_OwnKey`: sol de tarde) y con el viento del shader en las matas.
- **Composite** (`NucleoComposite.shader`, global `_NucleoTitle`): lo más cercano que `heroDepth` es la escena (sin luz
  de zona ni viñeta); lo más lejano que `blurFrom` se difumina en un disco de `blurRadius` píxeles y luego se ajusta a la
  paleta (sigue siendo pixel art). Sin el título, `_NucleoTitle` es 0 y nada cambia.
- **Datos:** `Assets/Nucleo/Data/Resources/titulo.json` (posición, tamaño, luz, rampas por material, desenfoque, sitio
  del menú), `Assets/Nucleo/Data/Biomes/titulo.json` (cielo y colinas del set) y el bloque `titulo` de
  `Resources/luz-zonas.json`.
- **Capturas:** `production/qa/evidence/titulo-piedra/` (antes-*, despues-ranuras, despues-sin-menu, despues-en).
  `-nucleoTitleNoMenu` (QA) enseña la composición sin ranuras.

## Notas

- El encargo citaba el shader `Nucleo/Light`; ese es el de luz aditiva (haces, motas). Las superficies sólidas del juego
  (gólem, roca) usan `Nucleo/Toon`, así que las letras y la ladera van con `Nucleo/Toon` para ser el mismo material.
- Sin IA generativa y sin fuente tipográfica: las letras se modelan en el script.
