# Tema de la página de itch.io (Heart of Tellur)

Colores sacados de la marca del juego: la paleta de `PixelUi` (`Assets/Nucleo/Scripts/World/PixelUi.cs`) y el
relleno de los paneles de piedra (`Frame.Panel`), las reglas de `design/arte/ui-estilo.md`. Así la página se ve como
el menú de pausa: piedra oscura verdosa, texto hueso, ámbar de las grietas del gólem.

## Dónde va cada color (itch: Edit game → Edit theme)

| Campo de itch | Hex | De dónde sale en el juego |
|---|---|---|
| Background (fondo de la página) | `#121a17` | Relleno oscuro de los paneles (`fillC`) |
| Inner background (la columna central) | `#1a2622` | Relleno de los paneles (`fillB`) |
| Text | `#ece3cc` | `Bone`, el texto del juego |
| Link | `#f5b45c` | `Amber`, títulos y selección |
| Button (botones de compra y descarga) | `#d97a3e` | `AmberDeep`, el canto de las losas elegidas (con texto claro se lee mejor que el ámbar claro) |
| Headers / acento (si el tema separa el color de los títulos) | `#f2d27a` | `AmberLight` |

Otros tonos de la marca por si hacen falta (bordes, separadores): piedra `#6e6a5a` y `#9a9480` (marco de los paneles),
`Dim` `#8f8a78` (texto secundario), `Teal` `#4fd0c4` (estado activo; no para texto largo), `Ink` `#0b0e0d`.

Contraste (texto sobre la columna): `#ece3cc` sobre `#1a2622` y `#f5b45c` sobre `#1a2622` se leen con holgura; el
botón `#d97a3e` lleva el texto en el color que itch le ponga (si itch lo pone oscuro, probar `#f5b45c`).

## Fuentes

La fuente del juego (la Tallada) es un mapa de bits propio y no está en itch. El logo está compuesto en **Cinzel**
(con la T y la R de Cinzel Decorative), así que los títulos de la página la llevan para que casen con él.
Propuesta, sin comprobar contra la lista actual del desplegable de itch:

- Títulos: **Cinzel** (la del logo). Si la lista no la ofrece, una mayúscula con serifa clásica parecida (Cormorant,
  Marcellus o Trajan si aparecen); no una de píxel, que ya no casa con el logo.
- Texto: la que viene por defecto (Lato u otra sans legible) en tamaño normal o grande.

## Imágenes del tema

- **Cabecera (Header image / banner):** `banner-bosque.png` (960x400): el Bosque purificado (la captura 10, las setas
  gigantes) con el logo arriba a la derecha, fuera del gólem (`tools/art/logo2d.py --over`). Es distinta de la portada
  (el pueblo). Con la cabecera puesta, marcar en itch que no se muestre el título de texto encima (la cabecera ya lo
  dice). `banner.png` (los Lagos) es la otra cabecera, con el mismo logo.
- **Fondo (Background image):** `fondo.png` (1920x1080), el Bosque de `capturas/10` oscurecido y desaturado que se
  funde con el color de fondo `#121a17` por abajo y por los lados. Ajustes: **no repetir** (no-repeat), posición
  **arriba y centrado** (top center), y que no se fije al hacer scroll si itch da esa opción. Solo se ven las franjas a
  los lados de la columna; si en pantallas estrechas distrae, quitarlo: el color de fondo solo ya funciona.
- **Logo transparente:** `logo.png` (1200 de ancho), `logo-630.png` (630) y `logo-x3.png` (1920): el logo del juego
  "Ámbar vivo" con su bruma, su cama oscura suave y unas chispas, sobre transparente (`tools/art/logo2d.py --press`;
  es liso, no pixel art, así que vale a cualquier tamaño). El lienzo lleva margen transparente para la bruma.