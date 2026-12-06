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

La fuente del juego (la Tallada) es un mapa de bits propio y no está en itch, y el logo ya lleva la marca, así que la
fuente de la página solo tiene que no estorbar. Propuesta, sin comprobar contra la lista actual del desplegable de itch:

- Títulos: una de píxel si la lista la ofrece (VT323 o Press Start 2P, la primera más legible en titulares largos);
  si no, una mayúscula tallada (Cinzel) o estrecha (Fjalla One).
- Texto: la que viene por defecto (Lato u otra sans legible) en tamaño normal o grande.

## Imágenes del tema

- **Cabecera (Header image / banner):** `banner-bosque.png` (960x400): el Bosque purificado a pantalla con el logo a
  escala de píxel 2. Es distinta de la portada (el pueblo). Con la cabecera puesta, marcar en itch que no se muestre el
  título de texto encima (la cabecera ya lo dice). `banner.png` (los Lagos) se queda como estaba.
- **Fondo (Background image):** `fondo.png` (1920x1080), el Bosque de `capturas/10` oscurecido y desaturado que se
  funde con el color de fondo `#121a17` por abajo y por los lados. Ajustes: **no repetir** (no-repeat), posición
  **arriba y centrado** (top center), y que no se fije al hacer scroll si itch da esa opción. Solo se ven las franjas a
  los lados de la columna; si en pantallas estrechas distrae, quitarlo: el color de fondo solo ya funciona.
- **Logo transparente:** `logo.png` (1200x700, letras a escala de píxel 4), `logo-630.png` (630x360, escala 2) y
  `logo-x3.png` (849x507, escala 3). Las letras salen del propio título del juego (la escena de título renderizada
  sobre tres salas distintas y recortada por diferencia; sin redibujar), a escalas enteras para que el píxel no se
  emborrone. El lienzo de 1200 y 630 lleva margen transparente alrededor.
