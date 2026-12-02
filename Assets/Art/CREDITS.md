# Créditos de arte de terceros

Los modelos se guardan como OBJ con extensión `.obj.txt` (Unity los trata como TextAsset y `ObjLoader` los carga en
ejecución; así controlamos ejes, sombreado plano y materiales). Todos se recolorean con los shaders y la paleta de Nucleo.

| Carpeta | Autor | Licencia | Origen | Cambios |
|---|---|---|---|---|
| `Models/KenneyNature/` | Kenney (www.kenney.nl) | CC0 1.0 | Nature Kit 2.1, https://opengameart.org/content/nature-kit | Selección de árboles, arbustos y rocas; materiales sustituidos |
| `Models/KenneyCave/` | Kenney (www.kenney.nl) | CC0 1.0 | Modular Cave Kit 1.0, https://opengameart.org/content/modular-cave-kit | Arco, muros y agujas de roca; materiales sustituidos |
| `Models/Golem/` | Darwin Yamamoto | CC-BY 3.0 (atribución obligatoria) | "Golem", https://poly.pizza/m/1JrbPYnWdeA | Convertido de GLB a OBJ por piezas; sin dientes ni maza; brazo libre duplicado para el otro lado; animado por código |
| `Models/QuaterniusNature/` | Quaternius | CC0 1.0 | Stylized Nature MegaKit (Standard), https://opengameart.org/content/stylized-nature-megakit | Árboles retorcidos y secos, helechos, plantas, setas, hierba, flores y rocas; las texturas de hojas solo se usan como silueta (el color sale de la paleta) |
| `Models/Creatures/` | Quaternius (quaternius.com) | CC0 1.0 | Vía Poly Pizza (autor original Quaternius): "Snake" (Animated Enemies), https://poly.pizza/m/x9x0viZs8V; "Wasp" (Animated Enemies), https://poly.pizza/m/3aQgc75sUR; "Cactoro" (Ultimate Monsters), https://poly.pizza/m/66CYX5UhRK | Animaciones de esqueleto horneadas a fotogramas de vértices con `tools/art/bake_creature.py` (`.bytes`); recoloreados con la paleta de corrupción y con cristales añadidos en el juego: larva de costra (Snake), polilla de esporas (Wasp), brote espinoso (Cactoro) |
| `Models/KenneyTown/` | Kenney (www.kenney.nl) | CC0 1.0 | Fantasy Town Kit 2.0, https://opengameart.org/content/fantasy-town-kit | Carros, farol, puestos, vallas, árboles y piezas de muro; las casas se componen con sus módulos (muros, ventanas, puertas, tejados, chimeneas) en `tools/art/kenney_town.py`, que agrupa las caras por color del atlas para recolorearlas con la paleta |
| `Models/KenneyLab/` | Kenney (www.kenney.nl) | CC0 1.0 | Graveyard Kit 5.0, https://opengameart.org/content/graveyard-kit ; Furniture Pack 1.0, https://opengameart.org/content/furniture-kit | El laboratorio de P1: velas, farol, tarros de muestras (urnas), matraz (cáliz), cuenco, mesa de trabajo (altar de madera) y brasero del Graveyard Kit; estanterías, libros y mesas del Furniture Pack. `tools/art/kenney_lab.py` agrupa las caras por color (atlas o material) para recolorearlas con la paleta |
| `Models/QuaterniusKnight/` | Quaternius | CC0 1.0 | Knight Character, https://opengameart.org/content/lowpoly-animated-knight | Los guardias del pueblo: el personaje con su esqueleto y sus animaciones (Idle, Walking, Run) y el casco 1; materiales sustituidos por la paleta |
| `FX/` | patch-gg (pixelfx), método de Hugo Duprez | MIT (`FX/LICENSE-pixelfx.txt`) | https://github.com/patch-gg/pixelfx | Hojas de sprites exportadas con la paleta de Nucleo, a 15 fps, con `tools/art/fx_sheets.py` |

Texto para los créditos del juego: *"Golem" by Darwin Yamamoto (CC-BY 3.0), via Poly Pizza. Nature Kit and Modular Cave
Kit and Fantasy Town Kit, Graveyard Kit and Furniture Pack by Kenney (CC0). Knight Character by Quaternius (CC0). Stylized Nature MegaKit by Quaternius (CC0). Snake, Wasp and Cactoro creatures by Quaternius (CC0). Pixel effects from pixelfx by patch-gg (MIT).*
