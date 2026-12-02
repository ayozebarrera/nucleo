# Auditoría: arte hecho por código frente a arte modelado

> 2026-12-02. Autor: dirección de arte. Origen: el desarrollador dice *"Casi todo el diseño son figuras puestas
> programando y no quedan muy bien, por ejemplo las casas quedan muy extrañas."*
> Se aplica junto a `nivel-de-estilo.md`, `pueblo.md`, `capas-de-vida.md`, `corrupcion.md` y `ui-estilo.md`.
> No cambia el render (3D low-poly a píxel, paleta, contornos): cambia **de dónde salen las formas**.
> Capturas revisadas: `scratchpad/it4/p2.png` y `it7/p3.png` (pueblo, sesión del 2026-12-02), y
> `pueblo-arte/despues-verde/` (p1, g1) del worktree `agent-a964cd73cbd55a5db`; esas capturas todavía no están en `main`.

## 1. Diagnóstico en una frase

Lo que se ve "programado" no es lo hecho por código en general: el terreno, la corrupción, el cielo y los efectos hechos
por código **funcionan**. Fallan los **objetos con forma reconocible** (casas, torres, personas, animales, muebles)
cuando se arman con cajas, tubos y líneas pintadas. El ojo sabe cómo es una casa y detecta enseguida el error de
proporción: el alero que no vuela, la viga sin grosor, el tejado que no apoya.

**Caso de las casas:** son módulos de 1 m del Kenney Fantasy Town Kit (CC0) unidos por `tools/art/kenney_town.py`, y
encima `dress_front()` (worktree) **dibuja** el entramado con cajas planas (`box`, `brace`), sillares, musgo y jardineras.
Resultado en `it4/p2.png`: fachadas sin profundidad, vigas que parecen rayas pintadas sobre una caja, tejados de
tablas que no casan con los muros, la casa de la derecha tiene un muro de bloques de cuadrícula regular (rompe la regla
1 de `nivel-de-estilo.md`), y cada casa tiene una proporción distinta porque las reglas de composición son genéricas.
Se nota que no lo ha diseñado nadie como casa.

## 2. Inventario ordenado

Puntuación: **V** = visibilidad (cuánto rato y qué tamaño en pantalla, 1–5); **P** = cuánto se nota "programado"
(1–5). Orden por V × P.

| # | Qué | Dónde (código) | Dónde se ve | V | P | Lectura en captura |
|---|---|---|---|---|---|---|
| 1 | **Casas del pueblo** (Medio y Fondo) | `tools/art/kenney_town.py` (`house`, `dress_front`), colocadas por `RoomDressing.PutSlot` desde `pueblo.json` | P2 entera, P3 al fondo, título | 5 | 5 | Cajas con rayas; proporciones raras; módulos de 1 m a la vista |
| 2 | **Campanario y torre del laboratorio** | `kenney_town.py` (`belltower`, `lab_tower`, `church`): cubos de módulos apilados con un cono | P2 (punto focal), P3 (silueta) | 4 | 5 | Un prisma con un capirote; no se lee como campanario |
| 3 | **Muralla del pueblo / bloque de piedra de P3** | `PrologueSets` + `Masonry` (`RoomView`) | P3 izquierda, P2 tramo 3 | 3 | 5 | Pila de ladrillos iguales flotando (`it7/p3.png`): una pila de clones, justo lo que prohíbe la regla 1 |
| 4 | **La jefa del bosque** (cierva de raíces) | `ForestGuardian.cs` (`BuildRig`, lofts y cajas) | B10, todo el combate | 4 | 4 | Animal hecho de tubos: la anatomía de un cuadrúpedo se nota enseguida |
| 5 | **El amigo** | `Friend.cs` (lofts y cajas, animado por código) | Prólogo, campamentos de La Grieta, título | 4 | 3 | Funciona a la escala real, pero de cerca el cuerpo es de tubos; contrasta con los guardias de Quaternius en la misma sala |
| 6 | **Pared y ventana del laboratorio (P1)** | `PrologueSets.BuildLab` (`Masonry`, `BuildLabWindow`) | P1 entera | 5 | 3 | Ladrillo de cuadrícula regular; ventana de barras torcidas. Los muebles (Kenney) están bien |
| 7 | **Campamento del amigo** | `Friend.BuildCamp` (cajas: tienda, manta, hoguera, caja) | Campamentos, título | 3 | 4 | Tienda y caja de cubos |
| 8 | **Mural de glifos / losa** | `GlyphArt.Mural`, `RoomDecor` ("mural") | G1, G9 | 3 | 3 | Huevo oscuro con pegatinas (`g1.png`): la losa no parece de piedra |
| 9 | **Altares, puerta antigua, trampilla, reliquia** | `RoomEntities` (`AltarEntity`, `SaveEntity`, `AncientDoorEntity`, `MechanismEntity`), `AbilityRelic` | Una vez por sala especial | 2 | 3 | Piedras correctas pero genéricas |
| 10 | **Setas rebote** | `RoomDecor` / `MushroomEntity` (`MushroomLathe`) | Bosque | 3 | 2 | Torneado limpio; aguanta |
| 11 | **Árboles `proc:` de fondo** (`proc:round/tall/lean`, `proc:bush`, `proc:boulder`) | `RoomDressing.PutSlot`; `grieta.json` (9), `bosque.json` (8) | Fondo de La Grieta y el bosque | 3 | 2 | Masas suaves de silueta; tras la niebla se leen como fondo pintado. Aguantan |
| 12 | **Cadenas, barrotes, ropa tendida, amuletos, cartel, polea** | `Prologue.BuildChain`, `PrologueSets`, `pueblo.md` §7 | Prólogo | 2 | 2 | Piezas finas; a un píxel no se distingue código de modelo |

**Ya son modelos y se quedan** (`Assets/Art/CREDITS.md`): gólem (Darwin Yamamoto, CC-BY), guardias (Quaternius Knight),
enemigos (Quaternius horneados), vegetación (Quaternius Stylized Nature MegaKit, Kenney Nature), cueva (Kenney Cave),
props del pueblo (carros, farol, puestos, vallas, estandartes de Kenney Fantasy Town), laboratorio (Kenney Graveyard y
Furniture).

## 3. Lo hecho por código que está bien y se queda

Esto **no** se sustituye. Es donde el código gana a un modelo: formas que dependen de la sala, que cambian en juego o
que no tienen una forma "correcta" que el ojo conozca.

| Qué | Código | Por qué se queda |
|---|---|---|
| Roca y terreno de cada sala, hierba, labio, pilares bajo plataformas | `RoomView.BuildRock/BuildGrass`, `RoomSupports` | Sigue la cuadrícula de juego de cada sala; ningún kit lo puede dar |
| Toda la corrupción: costra, corrupción profunda, espinas, agua turbia, bloqueos del bosque, la Raíz acechante | `CorruptRoots`, `ForestLocks`, `RaizEnemy`, `LockLooks` | Es el lenguaje propio del juego (`corrupcion.md`), crece y se retira en juego, rellena celdas exactas. Ya es orgánica y no repite piezas |
| Muros rompibles | `LockLooks.Wall` | Son trozos de la roca de la sala |
| Cielo, luna, halo, estrellas, nubes, niebla, humo, montes de Lejos | `PrologueSets`, `RoomDressing.BuildBackdrop/BuildAir` | Degradados y siluetas suaves; un modelo no aporta nada |
| Luces, halos, charcos de farol, conos de los guardias | `RoomView.BuildLight`, `Glow` | Efecto e información de juego |
| Efectos: impactos, onda, esquirlas, motas, esporas, flores que se abren | `Fx`, `EnemyShards`, `HeartBloom`, pixelfx (MIT) | Efectos, no objetos |
| Glifos (los signos) | `GlyphArt` (la hoja de signos) | Son la escritura del juego, en 2D a propósito. Solo cambia la **losa** que los lleva (fila 8) |
| UI | `PixelUi` | Tiene su propia marca (`ui-estilo.md`) |
| Piezas finas: cadenas, cuerdas, ropa tendida, amuletos | varios | A la escala real no se distingue un modelo de una pieza hecha por código, y dependen de la escena |

## 4. Recomendación por objeto

Fuentes oficiales solamente. La licencia está comprobada en la página oficial o en el espejo oficial del autor (ver
Fuentes al final). Los nombres de ficheros concretos se marcan *verificar*: las páginas no los listan, se comprueban al
descargar. Todo se recolorea con la paleta del bioma y se anota en `Assets/Art/CREDITS.md`.

**Cómo entra en el proyecto (ya probado):**
- Estático: OBJ → `.obj.txt` con un script en `tools/art/` que agrupa las caras por material o por color del atlas
  (`kenney_town.py`, `kenney_lab.py`), y `ObjLoader` lo carga en ejecución.
- Animado: glTF binario (`.glb`) → `tools/art/bake_creature.py` → fotogramas de vértices `.bytes` (como los enemigos);
  o esqueleto con animaciones (como `QuaterniusKnight`).
- Unity 6 no importa glTF sin un paquete: preferir packs con **OBJ** para lo estático y **glTF** para lo animado.

**Condición para que un pack sobreviva a la pixelación con nuestra paleta:** el detalle tiene que estar **en la
geometría**, no en la textura. Al recolorear por grupos de material, todo lo que el pack pinte en una textura (vigas,
ladrillos, tejas) se pierde. Por eso los packs de **atlas de degradado o color plano** (KayKit, Kenney, Quaternius de
color plano) encajan y los que traen texturas pintadas no.

### 4.1 Casas del pueblo (primera prioridad)

| Opción | Qué es | Licencia | Formatos | A favor | En contra |
|---|---|---|---|---|---|
| **A. Quaternius Medieval Village MegaKit, versión Standard (gratis)** | 300+ piezas modulares: muros que traen cara exterior e interior, tejados, escaleras, puertas, ventanas, enredaderas, carros | CC0 (también Pro y Source) | FBX, OBJ, glTF, Blend | Es el pueblo de piedra y madera que pide `pueblo.md`: la fachada ya viene **modelada** por un artista (sin rayas pintadas). Mismo autor que los guardias y la vegetación: una sola familia de formas | Sigue siendo modular (hay que componer las casas, ahora con piezas buenas). La Standard trae solo una parte de las piezas. *Verificar* que el entramado es geometría y no textura antes de comprometerse |
| **B. KayKit Medieval Hexagon Pack (Kay Lousberg)** | 200+ piezas: casillas hexagonales, **edificios enteros** y props | CC0 (pago voluntario, se puede bajar gratis) | *verificar* (los KayKit suelen traer FBX, OBJ y glTF) | Edificios **ya enteros** (casas, iglesia, torre, molino, pozo: *verificar* lista), formas gruesas y achatadas que aguantan bien la pixelación, un atlas de degradado (recolorear por color, como `kenney_town.py`) | Escala de juego de tablero: puertas pequeñas y edificios bajos. Bien para Fondo, peor para fachadas de Medio a 3,5–5,5 m |
| C. KayKit Medieval Builder Pack (legado) | 200+ piezas, 10+ edificios enteros, murallas | CC0 | *verificar* | Edificios enteros | Marcado "Legacy"; el autor remite a la versión nueva. Es la reserva de B |
| D. Seguir con Kenney Fantasy Town + entramado por código | lo actual | CC0 | OBJ | Ya está en el repo | Es lo que se ve raro: módulos de 1 m sin voladizo ni grosor, vigas dibujadas |

**Recomendación: A para Medio y B para Fondo** (la decisión es del desarrollador):
- **Medio (fachadas de la calle):** casas compuestas **solo** con piezas del MegaKit (muro de piedra abajo, muro con
  entramado arriba, tejado del kit, aleros, balcones y enredaderas del kit). Se borra `dress_front()`: ni vigas, ni
  sillares, ni musgo dibujados. El script de conversión hace lo mismo que `kenney_town.py` (unir módulos y agrupar por
  material), pero ya no inventa geometría.
- **Fondo y Lejos (siluetas de la ladera, campanario):** edificios enteros de KayKit Hexagon, recoloreados a
  `farHouse`. A esa distancia el problema de escala no se ve y una silueta hecha por un artista se lee como pueblo.
- **Riesgo de mezclar kits:** paleta y contornos ya unifican Kenney, Quaternius y KayKit, pero antes de cambiar el
  pueblo entero hay que hacer **una captura de prueba** (2 casas de A en Medio y 3 de B en Fondo, junto a un carro y un
  farol de Kenney). Si se nota la mezcla, Medio y Fondo salen del mismo kit (A).

### 4.2 Resto del inventario

| # | Qué | Recomendación | Licencia / formato | Por qué encaja |
|---|---|---|---|---|
| 2 | Campanario y torre del laboratorio | Iglesia o torre **entera** de KayKit Medieval Hexagon (*verificar* nombres); la torre del laboratorio, una torre del Kenney Castle Kit con el piso de madera del MegaKit. La polea y la ventana turquesa siguen hechas por código | CC0; OBJ | Son el punto focal de P2: tienen que ser lo mejor dibujado de la sala, no lo más genérico |
| 3 | Muralla, puerta y bloque de P3 | **Kenney Castle Kit** (muros, torre de puerta, almenas, *verificar* nombres). Ya estaba previsto en `pueblo.md` §7 | CC0; OBJ, FBX, glTF | Mismo autor y conversor que el resto de Kenney; acaba con la pila de ladrillos iguales |
| 4 | Jefa del bosque | Cuerpo de **Quaternius Animated Animal Pack** (Deer o Stag, 12 animales con 12+ animaciones cada uno), horneado con `bake_creature.py`; las raíces, el árbol-cornamenta, la corrupción y las flores **por código encima** (como los cristales de los enemigos) | CC0 (Quaternius vía Poly Pizza); FBX, OBJ, glTF | La anatomía la pone un modelo animado; lo que es solo nuestro (raíces, corrupción) sigue siendo código. Mismo método que la larva o el escarabajo |
| 5 | El amigo | **Quaternius Ultimate Modular Men Pack** ("Adventurer", 24 animaciones) o el Adventurer suelto de Poly Pizza; abrigo, bufanda turquesa y morral recoloreados; los tarros brillantes por código | CC0 (*verificar* por modelo: el pack de mujeres mezcla licencias); FBX, OBJ, glTF, Blend | Mismo autor que los guardias: el amigo y los guardias se ven de la misma familia. **Riesgo:** `Friend.cs` hace mirada al gigante, gestos y sentarse por código; hay que mantenerlo con huesos (como `QuaterniusKnight`), no con fotogramas horneados. Probar antes de borrar el actual |
| 6 | Pared y ventana de P1 | La pared se queda en código (es el "terreno" del interior), pero con sillares de anchos variados y enlucido caído (`pueblo.md` Bloque F). Ventana: marco de ventana del MegaKit o de Kenney Castle Kit | — / CC0 | Los muebles ya son modelos; el fallo es la cuadrícula de la pared |
| 7 | Campamento del amigo | **Kenney Survival Kit** 2.0 (80 ficheros; tienda y hoguera: *verificar* nombres en el zip) | CC0; OBJ, FBX, glTF | Previsto en `pueblo.md` §7; mismo conversor que Kenney |
| 8 | Losa del mural de glifos | Una roca plana de **Stylized Nature MegaKit** (ya en el repo) o una lápida o losa del **Kenney Graveyard Kit** (ya en el repo) como soporte; los signos siguen siendo los quads de `GlyphArt` | CC0, en el repo | Coste casi cero; la losa pasa a ser piedra de verdad |
| 9 | Altares, puerta antigua, trampilla | Pilares, lápidas y losas de Kenney Graveyard Kit (en el repo) o Castle Kit como base, con el brillo y los glifos por código | CC0 | Baja prioridad |
| 10–12 | Setas, árboles `proc:`, piezas finas | Se quedan. Si los árboles `proc:` de Medio llegan a molestar, ya están los árboles de Stylized Nature MegaKit en el repo | — | Aguantan a escala real |

## 5. Plan: qué cambiar primero (5 cambios)

Cada paso termina con capturas antes y después a tamaño real en `production/qa/evidence/` y `tools/qa/pase.sh`. El
siguiente paso no empieza si el anterior empeora la lectura del gigante, los guardias o los conos.

| Orden | Cambio | Ganancia esperada | Esfuerzo |
|---|---|---|---|
| 1 | **Casas de Medio con el Quaternius Medieval Village MegaKit**, empezando por la captura de prueba de §4.1; borrar `dress_front()` | La mayor: el "se ve raro" del desarrollador es sobre todo esto. P2 pasa a leerse como pueblo de verdad en menos de 2 s (`pueblo.md` §10) | Medio: conversor nuevo con el patrón de `kenney_town.py` y 6–8 casas compuestas |
| 2 | **Fondo, campanario y torre con KayKit Medieval Hexagon** (edificios enteros) | P2 gana punto focal; P3 gana la "última mirada atrás" con siluetas creíbles | Bajo: piezas enteras, solo conversión y colocación |
| 3 | **Muralla, puerta y campamento con Kenney Castle Kit y Survival Kit** | Desaparece la pila de ladrillos de P3; el tramo 3 de P2 y el campamento dejan de ser cajas | Bajo: mismo conversor de Kenney |
| 4 | **Jefa del bosque sobre el ciervo de Quaternius** (horneado) con las raíces por código encima | El combate más largo deja de ser un animal de tubos | Medio-alto: hornear, unir los puntos de ataque, mantener los mismos tiempos del combate |
| 5 | **El amigo con el Adventurer de Quaternius**, con huesos | El amigo y los guardias se ven del mismo mundo | Alto: hay que rehacer la vida procedural sobre un esqueleto. Hacerlo solo si la captura de prueba gana claramente |

Fuera de los 5, baratos y cuando se pueda: losa de glifos sobre una roca del repo (fila 8) y la pared de P1 con más
variación (fila 6).

## 6. Regla propuesta (para añadir a `nivel-de-estilo.md` como regla 6)

> **6. El código construye efectos, terreno y disposición; los objetos salen de modelos.**
> Por código: el terreno de la sala (roca, hierba, pilares), la corrupción en todas sus formas, el cielo, la niebla,
> el humo, la luz, los efectos, la UI, las piezas finas que dependen de la escena (cadenas, cuerdas, ropa tendida) y la
> **colocación** de todo.
> Con modelos CC0/CC-BY de fuentes oficiales (con créditos en `Assets/Art/CREDITS.md`): **edificios, props,
> personajes y criaturas**. Nada con una forma que el ojo conozca (casa, torre, mueble, persona, animal) se arma con
> cajas, tubos o líneas pintadas por código. Lo propio del juego se añade **encima** del modelo (cristales, raíces,
> brillos, glifos).
> Un pack entra si su detalle está en la geometría (atlas de degradado o color plano), no en texturas pintadas, y si una
> captura de prueba junto a lo existente no delata la mezcla. Si no hay modelo para algo, se pregunta antes de hacerlo
> por código.

## Fuentes (licencias comprobadas el 2026-12-02)

- Quaternius Medieval Village MegaKit, CC0, 304 modelos, FBX/OBJ/glTF/Blend: https://quaternius.com/packs/medievalvillagemegakit.html ;
  https://quaternius.itch.io/medieval-village-megakit ; https://opengameart.org/content/medieval-village-megakit
- Quaternius LowPoly Medieval Village Pack (diciembre de 2020), CC0, FBX/OBJ/Blend, reserva por si el MegaKit Standard no basta; contenido sin comprobar: https://opengameart.org/content/lowpoly-medieval-village-pack
- KayKit Medieval Hexagon Pack, CC0, 200+ piezas con edificios: https://kaylousberg.itch.io/kaykit-medieval-hexagon
- KayKit Medieval Builder Pack (legado), CC0, 10+ edificios: https://kaylousberg.itch.io/kaykit-medieval-builder-pack ;
  https://opengameart.org/content/kaykit-medieval-builder-pack-10
- Kenney Survival Kit 2.0, CC0, OBJ/FBX/glTF: https://www.kenney.nl/assets/survival-kit
- Kenney Castle Kit, CC0: https://kenney.nl/assets/castle-kit
- Quaternius Animated Animal Pack (Deer, Stag, entre otros), CC0: https://poly.pizza/bundle/Animated-Animal-Pack-ILAPXeUYiS
- Quaternius Ultimate Modular Men Pack, CC0: https://quaternius.com/packs/ultimatemodularcharacters.html ;
  Adventurer suelto: https://poly.pizza/m/5EGWBMpuXq
