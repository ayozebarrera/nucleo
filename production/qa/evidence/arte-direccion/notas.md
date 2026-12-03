# Dirección de arte, ronda 3: luz por zona (2026-12-03)

Capturas: `<sala>-A|B|C.png` en P2, G1, G2, G7, B1, B3 y B10 (1920x1080, zoom real, t=3 s, `-nucleoNewGame -nucleoMute -nucleoRoom <sala>`).
Flag de desarrollo: `-nucleoArtVariant B|C`. Sin flag = A, idéntico a main (el composite no ejecuta el bloque de arte).
Datos: `Assets/Nucleo/Data/Resources/variantes-arte.json` (`lights`, una por bioma: pueblo, grieta, bosque); código: `ArtVariant.cs`,
`ArtVariantDriver.cs` (lee el bioma de la zona cada frame), `ArtLight`/`ArtHaze` en `NucleoComposite.shader`.

**A (main):** sin cambios. **B:** solo la luz de cada zona (sin bruma, sin marco, sin realce del plano de juego).
**C:** B más la bruma por distancia de la ronda 2 (4 escalones a 33.5/38/46/60 m, 22/42/60/76 % hacia la niebla del bioma aclarada x1.25), y nada más.
El marco oscuro, el realce de saturación/contraste del plano y el ennegrecimiento del primer plano de la ronda 2 están borrados.

## La luz de cada zona
- **Pueblo (superficie, noche):** luna plateada fría (c4d4ee) desde arriba a la izquierda, 7 rayos suaves, sombras hacia azul noche (1e2a5c).
  Borde plateado (b4c8ee) en el gólem y el suelo; contraste x1.25, exposición 0.95.
- **La Grieta (justo bajo tierra):** penumbra; luz pálida (d2d6c2) que entra por grietas del techo: 4 rayos estrechos (ancho 0.12) y débiles (0.25).
  Exposición 0.6 y caída fuerte hacia abajo (0.65): la zona más oscura de las tres; sombras hacia azul profundo (1c2446), borde tenue.
- **Bosque Hundido:** "el último sol", la B de la ronda 2 tal cual (ffcf7a, 9 rayos, sombras 3a4f9a, borde ámbar ffc35a, contraste x1.3).
  Único cambio: los rayos sobre el cielo y el fondo lejano (más de 38 m) bajan al 35 % para no lavar el fondo (B1-B era demasiado fuerte).

## Lo que añade C sobre B
Solo perspectiva atmosférica: el fondo se aclara y se funde con el color de niebla del bioma por escalones según la distancia.
Separa planos, pero apaga la luz de cada zona (P2-C pierde la noche y queda verde azulado; en el Bosque la bruma tapa parte del sol).

## Visto en las capturas (las 21 miradas)
- Pueblo: luna fría clara en P2-B. La Grieta queda más oscura que el Bosque, pero en G2 el fondo luminoso de la sala sigue claro: la diferencia
  es menor de lo deseable ahí; si hace falta, bajar más `exposure` o `colorK` de la grieta en el JSON.
- Gólem: no se lava en ninguna (G7-B/C igual de legible que A); B y C apagan algo su color al aplicar el tono frío de las sombras.
- Rayos del Bosque en B1-B/B3-B aún muy presentes en el centro (cielo abierto): el recorte solo actúa en el fondo lejano.

No verificado: movimiento (parpadeo de rayos al moverse la cámara), cambio de luz al cruzar de zona (se conserva la última luz mientras la
zona cambia de bioma), crepúsculo del pueblo, rendimiento real, cinemáticas, título y mapa con las variantes.
