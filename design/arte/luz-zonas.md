# Luz por zona

Decidido por el desarrollador el 2026-12-03 (ronda 3, opción **B**): cada zona tiene su propia fuente de luz y es el
aspecto normal del juego, no una variante. El juego es un descenso, así que la luz cuenta el viaje: de la luna y el sol de
arriba a la luz que sube desde abajo, cada vez más fuerte, hasta el propio núcleo.

## Cómo funciona

- Datos: `Assets/Nucleo/Data/Resources/luz-zonas.json`, un bloque `lights` por id de bioma. Todos los números están ahí.
- Código: `ZoneLight` / `ZoneLightDriver` (`Assets/Nucleo/Scripts/Rendering/`) empujan cada frame la luz del bioma actual
  al composite (`NucleoComposite.shader`, función `ZoneLight`): luz clave escalonada, haces opcionales, contraste, sombras
  teñidas, luces teñidas, oscurecer la corrupción, borde de luz (rim) en el plano de juego y exposición de zona.
- Un bioma **sin bloque** se dibuja sin el pase de luz.
- Test: `Assets/Tests/EditMode/ZoneLightTests.cs` (los biomas construidos tienen luz, rangos sanos, la Grieta más oscura
  que el Bosque, el Pueblo sin haces).
- Capturas de referencia: `production/qa/evidence/luz-zonas/` (P2, G1, G2, G7, B1, B3, B10, título, mapa).

## Zonas construidas

| Zona | Fuente | Carácter | Valores clave |
|---|---|---|---|
| **Pueblo** | Luna | Plata suave y fría, sin abanico de haces; sombras azul noche, borde plateado | `exposure 0.95`, `shaftStrength 0`, `rimK 0.6` |
| **Grieta** | Grietas del techo | Penumbra, la zona más oscura de las tres; el gólem y las plataformas se siguen leyendo por el borde de luz | `exposure 0.32`, `colorK 0.18`, haces finos `0.25` |
| **Bosque** | Último sol | Cálido, haces de luz dorada, borde ámbar | `exposure 1.0`, `shaftStrength 0.55`, `rimK 0.85` |
| **Sima** | Setas que brillan desde abajo | Verde oscuro; luz clave bajo la pantalla (`keyY -0.25`), sin haces; raíces muertas colgando y esporas que suben. Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.55`, `colorK 0.55`, `shaftStrength 0` |
| **El Pozo y El Núcleo** | Rojo desde el fondo: el corazón del gigante | Roca rojiza sin vegetación, vetas de ámbar, brasas que suben; el musgo de las caras de arriba es rojo oscuro (`moss`), no el verde de cueva por defecto | `exposure 0.6`, `keyY -0.35` |
| **La Cornisa** | Atardecer frío y luna, al aire libre | Acantilado ventoso: cielo violeta a naranja, crestas con nieve, árboles sueltos doblados, viento que arrastra hojas. Sin casas del pueblo. Dentro de la piedra (K2 ermita, K6 torre, K8 ascensor): sillería oscura, columnas enteras rotas a distinta altura y luz por saeteras | `exposure 0.85`, luz cálida rasante `keyX 0.85` |
| **Las Ruinas** | Haces fríos entre columnas | Ciudad del pueblo de piedra: columnas y muros rotos de piedra clara, runas turquesa en piedras caídas | `exposure 0.6`, `shaftStrength 0.5` |
| **Los Hornos** | Brasas que suben desde abajo | Forja del pueblo de piedra: humo marrón, pilares perdidos en la oscuridad, escoria que brilla en el suelo, chispas que suben. Sombra cálida (no morada). Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.85`, `colorK 0.85`, `keyY -0.15`, `shadow 2a0e06` |
| **Aguas muertas** | Casi ninguna: el núcleo del gigante | Agua negra azulada, árboles muertos ahogados, niebla espesa; pocos destellos de alga azul pálido. Decidido por mí siguiendo la línea elegida (2026-12-03, noche) | `exposure 0.36`, `colorK 0.25`, `shaftStrength 0` |
| **Lagos** | El agua turquesa y las setas, desde abajo | Caverna lacustre (arte-lagos, 2026-12-04): paleta de agua honda, del azul casi negro al turquesa; luz clave turquesa bien por debajo de la pantalla (`keyY -0.55`, 5 escalones, `keyFalloff 0.22`: un halo suave, no una cúpula que lave la escena), apertura tenue (0,12), sin haces; las sombras índigo de la dirección C (elegida el 2026-12-03) se quedan. Estalagmitas y estalactitas mojadas en la niebla, arcos de roca, juncos, algas colgando, setas turquesa que brillan, nenúfares sobre el agua honda; el agua más visible (`agua.json`: cuerpo 0,2, superficie 1,0, banda clara bajo la superficie en dos escalones y destellos que derivan; G10 y Aguas muertas comprobadas, capturas G10 y M1). Pocas esquirlas de ámbar: anuncian las Ruinas. Capturas: `production/qa/evidence/arte-lagos/` (antes y después) | `exposure 0.76`, `colorK 0.3`, `keyY -0.55`, `shadow 0c1440` |

## Luz local

Una zona oscura puede tener un sitio con su propia luz sin aclarar el resto (2026-12-04, rama `luz-g1`). Primer caso: el
**campamento del amigo en G1**. La Grieta sigue igual de oscura (decisión del desarrollador); el fuego del amigo levanta la
exposición solo alrededor del campamento, para que se lea lo pequeño (tarros, dibujos, clavo y brújula, cantimplora, mata).

- Código: `LightPool` (`Assets/Nucleo/Scripts/Rendering/LightPool.cs`) empuja un charco de luz al composite
  (`NucleoComposite.shader`, dentro de `ZoneLight`, antes de la exposición de zona). Un charco a la vez en pantalla.
- Datos: `Assets/Nucleo/Data/campamento.json`, bloque `light` (lo crea `CampSet`, en el set del campamento de G1: no sale en
  el título; desde 2026-12-04 el amigo está siempre en G1, también en E0, con el farol que tiró por la grieta). Sin bloque, no hay charco.
- Aspecto: una elipse en anillos escalonados (`steps` 3, no un degradado: pixel art), plana por dentro y con borde
  (`edge` 0,35); dentro, exposición `1.0` (la Grieta está a `0.32`), tinte ámbar `f5b45c` (`colorK 0.3`) y el borde de
  luz del plano de juego pasa a ámbar y más fuerte (`rim 0.65`) y salta con escalones más pequeños (`rimGap 0.4` m): los
  objetos pequeños ganan un contorno de luz de fuego. Detrás del plano de juego el charco casi no llega (`far 0.15`): el
  fondo de la cueva sigue oscuro. Centro `x 0.6`, semiejes `6.6 x 2.8` m: del palo de la brújula a la mata.
- La cantimplora en el cinto pasó al lado de la cámara (donde va el morral) y brilla un poco (`cueroCinto`): en el otro
  lado la tapaba su cuerpo.
- Test: `Assets/Tests/EditMode/LightPoolTests.cs`. Capturas antes y después de cada fase: `production/qa/evidence/luz-g1/`.

## Zonas previstas (sin bloque todavía)

| Zona | Fuente | Plan |
|---|---|---|
| **Ruinas** | Vetas de ámbar | Luz ámbar desde abajo que sale de las vetas; sombras frías para que el ámbar destaque. |
| **Núcleo** | El propio núcleo | La luz más fuerte del juego, desde abajo; el final del descenso. |

Luz desde abajo: basta con `keyY < 0` y sin haces (Sima, Hornos, Lagos); los haces siguen pensados para caer desde
arriba.
