# Luz por zona

Decidido por el desarrollador el 2026-12-03 (ronda 3, opción **B**): cada zona tiene su propia fuente de luz y es el
aspecto normal del juego, no una variante. El juego es un descenso, así que la luz cuenta el viaje: de la luna y el sol de
arriba a la luz que sube desde abajo, cada vez más fuerte, hasta el propio núcleo.

## Cómo funciona

- Datos: `Assets/Nucleo/Data/Resources/luz-zonas.json`, un bloque `lights` por id de bioma. Todos los números están ahí.
- Código: `ZoneLight` / `ZoneLightDriver` (`Assets/Nucleo/Scripts/Rendering/`) empujan cada frame la luz del bioma actual
  al composite (`NucleoComposite.shader`, función `ZoneLight`): luz clave escalonada, haces opcionales, contraste, sombras
  teñidas, luces teñidas, oscurecer la corrupción, borde de luz (rim) en el plano de juego y exposición de zona.
- Un bioma **sin bloque** se dibuja sin el pase de luz. Así quedan Lagos, Ruinas y Núcleo hasta que se construyan.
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

## Zonas previstas (sin bloque todavía)

| Zona | Fuente | Plan |
|---|---|---|
| **Lagos** | Anochecer en ruinas ahogadas | Elegida la dirección C (2026-12-03): luz fría violeta desde arriba a la izquierda, sombras índigo, niebla, sin haces; destellos ámbar que anuncian las Ruinas. Más oscura que el Bosque (luminancia media ~0,24 frente a ~0,36 en B1/B2). |
| **Ruinas** | Vetas de ámbar | Luz ámbar desde abajo que sale de las vetas; sombras frías para que el ámbar destaque. |
| **Núcleo** | El propio núcleo | La luz más fuerte del juego, desde abajo; el final del descenso. |

Las tres previstas necesitan luz desde abajo: la luz clave admite `keyY` fuera de la pantalla, pero los haces están
pensados para caer desde arriba. Al construir Lagos habrá que comprobar si basta con `keyY < 0` o hace falta invertir los
haces en el shader.
