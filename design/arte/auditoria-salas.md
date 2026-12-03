# Repaso de arte: enemigos y salas

> 2026-12-03. Origen (desarrollador): *"Dale un repaso a todo el estilo visual y al arte. Piensa qué mejorar en cada
> sala en las capas de fondo: hay mucha cosa suelta puesta por código y no acaba de tener sentido. Y los enemigos: he
> visto uno volador que no pega con el mundo ni con el gólem; tiene un contorno negro que otros, como el gólem y el
> amigo, no tienen."*
> Se aplica junto a `nivel-de-estilo.md`, `capas-de-vida.md`, `auditoria-arte-programado.md` y `corrupcion.md`.
> Rama `repaso-arte`. Este documento es también el cuaderno de trabajo: el apartado "Estado" dice qué está hecho.

## Estado (para retomar)

**Ronda 2 (2026-12-03, parada por falta de uso de la sesión; orden del coordinador):**
- Hecho y en commit: (1) escarabajo. Las "patas magenta" eran el submesh `Plate` (cabeza, tórax y quelíceros, 476 triángulos) encendido como parte corrupta; ahora es cristal violeta oscuro sin luz y solo brillan los ojos (`Material.001`) y los cristales. Captura: `enemigos/despues/escarabajo-B2-1.png`.
- Hecho: (2) copas con "cara". Causa comprobada: la bruma crece con la profundidad y el composite ajusta el resultado a los pocos colores de fondo del bioma; una copa que abultaba 2-3 m hacia la cámara tenía su parte más cercana un escalón de paleta más oscura (un óvalo, o dos "ojos" donde dos lóbulos venían hacia delante). Arreglo en `ProcMesh.Soft.cs`: la copa conserva las normales del volumen pero solo 0,3 de su fondo (`CrownDepthKept`), aplastada sobre el eje de vista (cuenta el giro del árbol). Capturas: `salas/c6-antes/` y `salas/c6-despues/` (B10, B3, B9, G3). B10 y G3 limpias. **Queda en B3**: el árbol grande de la derecha (más cerca, con luz verde) enseña un aro tramado en un lóbulo; ya no es una cara, pero no está limpio.
- Hecho: (5) lianas y agua con curva (C9, commit `fd2dea3`; las de G3 son las trepables, curva limitada a 0,14 m de su columna; sin probar trepando) y (6) menos roca negra de primer plano (C10, datos).
- Sin empezar: (3) menos siluetas y abertura despejada (mejor con el desarrollador: cambia todas las salas), (4) un valor para el matorral de detrás, (7) borde izquierdo del pueblo, (8) brote hacia bulbo/seta (Blender).
- Sin hacer en la ronda 2: `tools/qa/pase.sh` y la actualización de B.5/B.6. Galería de referencia de la ronda 2 (tras el merge de `main`): `Builds/galeria-antes2/`.

| Paso | Qué | Estado |
|---|---|---|
| 1 | Diagnóstico de enemigos + capturas "antes" | hecho |
| 2 | Tratamiento único de enemigos (datos) + capturas "después" | hecho |
| 3 | Juicio de cada criatura y propuestas | hecho (abajo) |
| 4 | Auditoría de salas (todas las capturas miradas) | hecho (Parte B) |
| 5 | Arreglos seguros en las peores salas | hecho (B.4); el resto son propuestas (B.5, B.6) |
| 6 | `tools/qa/pase.sh` | ver B.7 |

Herramientas de este repaso: build de referencia en `Builds/macOS-antes/` (estado de `main` + la opción
`-nucleoFeet`), galería de referencia en `Builds/galeria-antes/` (no se versionan); manifiesto de enemigos
`tools/qa/repaso-enemigos-manifiesto.txt`; opción nueva del jugador `-nucleoFeet <col>,<fila>` (con `-nucleoRoom`):
el gólem empieza de pie en esa casilla de la sala (columna y fila como en el fichero de zona, fila 0 arriba).

## Parte A. Enemigos

### A.1 Por qué se veían distintos del gólem y del amigo

Capturas: `production/qa/evidence/repaso-arte/enemigos/antes/`.

1. **Contorno de tinta solo en los enemigos.** Todo el juego recibe el contorno suave del composite
   (`NucleoComposite`, salto de profundidad: oscurece el propio color al 55 %). Los enemigos, además, se dibujaban
   dos veces: `Enemy.cs` añadía un "casco" (`_HullWidth` de `NucleoToon`, caras traseras empujadas 0,055 m, un píxel
   de juego) en casi negro (`110e17`). Venía del pase `enemigos-legibles`. El gólem, el amigo, los guardias y los
   jefes no lo tienen: por eso la polilla, la larva, el brote, el escarabajo y el enjambre parecían recortables
   pegados encima de la escena. En el enjambre (0,8 m) el casco era casi la mitad del dibujo: manchas negras.
2. **Colores más saturados que el mundo.** El gólem es piedra gris (`5f5a5c`–`a99f8f`) con musgo. La larva llegaba
   hasta `f2d27a`/`fffbe3` (amarillo crema) y el élitro del escarabajo hasta `e8c070`: un escalón por encima de
   cualquier cosa viva de la sala.
3. **Ruido magenta en el cuerpo de la polilla.** Las franjas del abdomen (material `Yellow` del modelo "Wasp") eran
   violeta con luz propia y rampa hasta `9c3c9e`: a 3-4 píxeles de ancho se leían como una mancha magenta ruidosa.
4. **Tamaño.** La polilla medía 2,0 m de envergadura, casi la altura del gólem.
5. La densidad de píxel es la misma (todo pasa por la misma cámara de 270 px de alto): no era un problema.
6. Ninguna criatura lleva textura: los `.bytes` horneados solo traen posiciones y nombres de material; el borde
   oscuro no venía de una textura.

### A.2 Tratamiento único (hecho)

- **Contorno:** en reposo, ninguno propio (`look.outlineRest` = 0): solo el del composite, igual que el gólem y el
  amigo. En la primera vuelta el casco se dejó como señal magenta durante el aviso
  (`look.outlineTelegraph` = 0,055 m); en la segunda se quitó también (ver abajo). Ahorra una llamada de dibujo por material y enemigo en reposo.
- **Paleta:** los colores salen de `enemigos.json` (`paint`, por material del modelo), todos de la paleta global.
  Base viva en los materiales del mundo (pardos de corteza y raíz, verde salvia, gris piedra), un escalón menos
  saturada; la corrupción solo en cristales, placas y ojos (violeta/magenta de `corrupcion.md`).
  - larva: lomo `3a2921 7f5738 a6784b c99e68` (antes hasta `f2d27a`), vientre hasta `f2d27a` (antes `fffbe3`).
  - polilla: franjas `1a0d1f 2e1636 4a2156 6b2d78` con luz 0,15 (antes hasta `9c3c9e`, luz 0,3); tamaño 1,7 m (antes 2,0).
  - brote: ojo `2e1636 6b2d78 9c3c9e d055c9` (antes blanco-rosa `f29be6`).
  - escarabajo: élitro `2a1d17 5a3d2b 7f5738 b8813f` (antes hasta `e8c070`).
  - enjambre: cuerpo `1c1924 2e2a36 3f3b45 5f5a5c` y alas `2e2a36 3f3b45 5f5a5c 837b75` (antes casi negro).
  - raíz acechante: sin cambios (es la propia corrupción, hecha por código con la rampa de `corrupcion.md`).
- **Segunda vuelta (misma noche, tras mirar `despues/polilla-G4-2`).** Regla: *el magenta de la corrupción es un
  acento pequeño sobre una criatura natural, nunca el cuerpo entero* (`corrupcion.md`).
  - El casco magenta del aviso teñía de rosa la criatura entera cuando es fina (alas de la polilla, enjambre): el
    casco son caras traseras empujadas hacia fuera y en piezas finas lo tapa todo. `look.outlineTelegraph` pasa a 0:
    **ningún enemigo tiene contorno propio, ni en reposo ni al avisar.** El aviso son los cristales y partes corruptas
    que se encienden, el gesto (se encoge, tiembla, se alza) y el sonido.
  - polilla: cuerpo corteza `2a1d17 3a2921 5a3d2b 7f5738`, patas/antenas `3a2921 5a3d2b 7f5738 a6784b`, alas ocre apagado
    `5a3d2b 7f5738 a6784b c99e68`, franjas del abdomen verde musgo apagado `2f4438 4f6b52 7d9a6e a9c47a` (ya no son
    corrupción ni brillan). Magenta: solo los tres cristales del lomo.
  - brote: ojo violeta oscuro `1c1924 2e1636 4a2156 6b2d78` (luz 0,15); brotes corruptos hasta `6b2d78` (luz 0,1).
  - escarabajo: el material `Material.001` (patas, 768 triángulos) caía en la rampa de "ojos" magenta con luz 0,6: ahora
    quitina oscura `110e17 1c1924 3a2921 5a3d2b`. Magenta: la placa de cristal (que es la coraza que rebota los golpes) y los cristales.
  - larva y enjambre: cumplen la regla; sin cambios.
  - No comprobado: el aviso sin contorno en una pelea real jugada (solo capturas con piloto parado e invulnerable).
- **Valores en datos:** `size`, `paint` y `look` en `Assets/Nucleo/Data/enemigos.json` (esquema en `docs/enemigos.md`).
  Ya no hay rampas ni tamaños de enemigo en los `*Enemy.cs` (quedan en código la rampa de los cristales, la de las
  púas del brote y la de la raíz: son piezas de corrupción, no el cuerpo).
- Capturas: `production/qa/evidence/repaso-arte/enemigos/despues/` (mismos nombres que `antes/`).
- **Decisión tomada sin el desarrollador (revisar):** quitar el contorno de tinta deshace parte del pase
  `enemigos-legibles`. La lectura se apoya ahora en el valor (cuerpos más oscuros o más cálidos que el fondo
  turquesa), en los cristales magenta y en el contorno magenta del aviso. Si en juego algún enemigo se pierde contra
  el fondo, subir `look.outlineRest` a 0,03 devuelve un contorno fino violeta a todos a la vez (no negro).

### A.3 ¿Pertenece cada criatura a este mundo?

Mundo: un gólem de piedra, raíces, corrupción de costra magenta y cristales, cueva húmeda y bosque hundido.

| Enemigo | Modelo | Juicio | Propuesta |
|---|---|---|---|
| Larva de costra | Quaternius "Snake" | **Encaja.** Un gusano gordo de cueva con cresta de cristal; sin contorno se lee del mismo mundo. | Nada. |
| Raíz acechante | código (`RootTangle`) | **Encaja mejor que ninguno:** es la corrupción misma. | Nada. |
| Escarabajo acorazado | Quaternius "Spider" remodelado | **Encaja.** Bicho de bosque, placa de cristal. El élitro es una cúpula lisa. | Blender: dos o tres surcos en el élitro y un borde, para que no sea media esfera. |
| Enjambre corrupto | Quaternius "Wasp" pequeño | **Aceptable.** A 0,8 m son siluetas; el farol enfermo las explica. | Nada por ahora. |
| Polilla de esporas | Quaternius "Wasp" | **No encaja del todo.** Es una avispa: abdomen segmentado largo con aguijón y dos alas de pala. De frente se lee como una mosca con dos raquetas, no como una polilla. El recoloreado no lo arregla: es la silueta. | **Candidata nº 1 para Blender:** dos pares de alas anchas y triangulares (polilla), abdomen corto y grueso, tórax peludo (un collar de bultos), antenas. Mantener el esqueleto y las animaciones de "Wasp" y volver a hornear con `tools/art/bake_creature.py`. Alternativa sin Blender: otro volador del mismo pack ya acreditado (Quaternius Animated Enemies / Ultimate Monsters); *sin verificar qué modelos traen: no se ha descargado nada esta noche.* |
| Brote espinoso | Quaternius "Cactoro" | **Es el que menos encaja.** Un cactus de dibujos animados (cuerpo de barril, ojo redondo) en una cueva húmeda. Con el ojo violeta y sin contorno molesta menos, pero la forma sigue siendo de otro juego. | **Candidata nº 2:** sustituirlo por una criatura-seta o un bulbo de raíz (encaja con las setas y raíces del bioma) del pack Ultimate Monsters de Quaternius (*verificar nombres: creo que hay monstruos seta; no comprobado*), o en Blender: quitar brazos, alargar el cuerpo en capullo cerrado que se abre al escupir. El comportamiento (torreta que escupe semillas) no cambia. |

Los jefes (`Guardian`, `ForestGuardian`) no se han tocado: no usan el casco y la cierva ya está en la lista de
`auditoria-arte-programado.md` (fila 4).

## Parte B. Salas

Método: build de `main` (`Builds/macOS-antes`), `tools/qa/galeria.sh --jobs 4` con el manifiesto por defecto, y las 26
capturas de sala (P1-P3, G1-G12, B1-B12) miradas una a una al zoom real (1920x1080). Cada sala es **una** captura: la
vista de llegada con la cámara asentada. Lo que queda fuera de esa vista no se ha mirado (salas de 44-78 casillas de
ancho enseñan 15 m por captura). Los tamaños de G4, B4, B8 y B12 han cambiado en `main` después de estas capturas.

### B.1 Causas que se repiten (de más a menos visible)

| # | Causa | Qué se ve | Dónde | Tipo de arreglo | Estado |
|---|---|---|---|---|---|
| C1 | **Hojas sueltas flotando.** `play.back` ponía `Fern_1`, `Grass_Wispy_Tall` y `Grass_Common_Tall` a 1,0-2,4 m detrás del plano de juego. A ese tamaño los tallos miden menos de un píxel y desaparecen: quedan folíolos oscuros sueltos en el aire ("peces") y columnas de puntos | manchas oscuras con forma de lenteja a 0,5-1,5 m sobre el suelo o sobre una plataforma; columnas punteadas | B3, B7, B11, B2, B5, B8, G7, G9, G8, G4, G11, B6 | datos (`play.back` en `grieta.json` y `bosque.json`) | **hecho** |
| C2 | **Árbol seco boca abajo.** `ceil.roots` usaba `DeadTree_1..3` girados 180° | un árbol entero colgando del techo, a veces delante de la abertura de luz | B8, B2, B7, B4, G6 | datos (densidad 0) ahora; modelo de raíz de techo después (Blender) | **hecho** (a 0) |
| C3 | **Parches de damero.** El musgo de `boulder` (0,22) y `backWall` (0,28) se decide con un umbral con ruido; con niebla encima se rompe en un tablero de ajedrez | rectángulos de damero sobre las rocas de Medio y la pared del fondo | G1, G2, G6, G8, G11, G12, B12 | datos (`moss` 0 en esos dos materiales) | **hecho** |
| C4 | **Cosas que flotan o no tocan suelo.** El mural de glifos se colocaba a la altura de su casilla, "en la pared del fondo", pero la pared está abierta | una losa oscura con signos suspendida en el aire | G9 (y el escondite de G1) | código (`RoomDecor`) | **hecho** |
| C5 | **Ruido de brillo sobre el fondo.** La vista de G12 usaba el material `cracked` con su luz ámbar de grietas (0,5) y un halo en modo "motas" | colinas poligonales translúcidas cubiertas de puntos naranjas | G12 | código (`RoomDecor.BuildVista`) | **hecho** |
| C6 | **Copas con "cara".** En los árboles `proc:` de Medio, los bultos de la copa que miran hacia atrás caen en el valor más oscuro: uno o dos óvalos oscuros dentro de la copa | un árbol con un agujero o dos ojos | B3, B10, B9, G3, B2 | código (`ProcMesh.Soft.cs`: limitar la copa a 2 valores o quitar el bulto trasero) | propuesta |
| C7 | **Fondo de manchas que se pisan.** `far.trees` + `mid.trees` + `back.wall` + lomas: 6-8 siluetas grandes de valores vecinos solapadas sin jerarquía | no hay un punto al que mirar; la abertura de luz queda tapada a trozos | G2, G4, G7, B9, B10, G3 | datos (densidad de `far.trees` 0,8→0,5 y `mid.trees` 0,8/1,2→0,6/0,8) + código (dejar libre la columna de la abertura) | propuesta |
| C8 | **Mismo matorral, dos valores.** `Bush_Common` aparece verde vivo en el plano de juego y casi negro detrás, uno junto al otro | un arbusto negro al lado de uno verde | G5, G8, B7, G12 | datos/código: un solo valor para `play.back` (su propio material, un paso más oscuro que `play.plants`) | **hecho**: no era el material ni la bruma, era la sombra proyectada de la roca: el matorral trasero caía entero en el primer paso de la rampa `bush` (`0f2b2e`, casi negro); ese paso sube a `1d4a2c` en grieta y bosque |
| C9 | **Líneas rectas de código.** Lianas (`ProcMesh.Strand`) perfectamente verticales y de grosor constante; hilos de agua (`mid.falls`) como una raya clara | 4-6 rayas verticales paralelas | G6, G3, G12 | código (curva y grosor variable; agruparlas de 2 en 2) | **hecho** |
| C10 | **Primer plano que tapa.** Rocas y setas de `near.*` casi negras ocupan el tercio inferior | un bloque negro grande bajo el suelo; nunca tapa al gólem, pero come pantalla | G8, G9, B2, B8 | datos (`near.stones` 0,8→0,5) | **hecho** (0,8→0,5 en grieta y bosque; mejora modesta: el bloque negro es menor, no desaparece) |
| C11 | **Objetos hechos con formas** (regla 6): pilar del nodo corrupto (pila de rocas con un rayo), menhires y losa de glifos (huevo), setas de la vista de G12 (conos facetados), pilares retorcidos bajo las plataformas, pared del laboratorio | se nota la primitiva | G6, G1, G9, B8, G12, G11, B12, B7, P1 | **modelos / Blender** (B.6) | propuesta |
| C12 | **Silueta de capas apiladas** en el borde izquierdo del pueblo: una masa negra de discos apilados sin tronco, y una losa plana verde azulada detrás del gólem | una pila de tortitas negras flotando | P2, P3 | código (`PrologueSets`, primer plano del borde) o modelo de árbol | **hecho**: la pila era el risco de rocas CC0 apiladas sobre la puerta (`EdgeWalls`), ahora un árbol de borde (`EdgeTrees`: tronco tras el gólem, copa delante de la columna de roca); la losa era la sombra de esa columna sobre la loma del fondo, que ya no se proyecta |

### B.2 Sala por sala

"Suelto" = lo que se lee como puesto por código. Entre paréntesis, la causa de B.1. Las propuestas son una o dos por
sala; las marcadas **(hecho)** están aplicadas.

**El Pueblo**

| Sala | Lejos / Medio / Cerca | Suelto | Propuesta |
|---|---|---|---|
| P1 Celda | Sin capas: pared de ladrillo, ventana con luna, estantería, mesas | Ladrillo de cuadrícula regular arriba y abajo; el foco (ventana) compite con dos halos de farol iguales | Bajar un halo; pared con sillares de anchos distintos (ya en `auditoria-arte-programado.md`, fila 6) |
| P2 Calles | Lejos: cielo, nube, campanario. Medio: tres casas, faroles, cartel. Cerca: masa negra a la izquierda | La pila negra de discos del borde izquierdo y la losa plana detrás del gólem (C12) | Sustituir la pila por un árbol del kit en silueta con tronco; quitar la losa |
| P3 Salida | Lejos: colina con iglesia y torre, luna. Medio: tres árboles, valla. Cerca: la misma pila negra | La pila negra (C12); el carro/rueda del fondo se monta sobre la torre | Igual que P2; separar el carro de la torre |

**La Grieta**

| Sala | Lejos / Medio / Cerca | Suelto | Propuesta |
|---|---|---|---|
| G1 Entrada | Lejos: abertura a la derecha, árbol grande. Medio: rocas y lomas. Cerca: hojas oscuras | Damero en la roca de la izquierda (C3, **hecho**); la losa-huevo de glifos (C11) | Foco: la luz del altar; quitar un bulto de Medio detrás del altar para que respire |
| G2 Sala del musgo | Lejos: 5-6 copas solapadas. Medio: árbol central. Cerca: seta oscura | Fondo de manchas (C7); damero (C3, **hecho**) | Menos copas de Lejos; dejar la abertura limpia a la derecha |
| G3 | Lejos: troncos y abertura. Medio: árbol con hueco oscuro. Cerca: roca | Copa con "cara" (C6); cuatro lianas rectas (C9) | Arreglo de C6; curvar las lianas |
| G4 Galería de cristales | Lejos: abertura central. Medio: copas y lomas. Tronco corrupto en el plano de juego | Hojas sueltas (C1, **hecho**); fondo cargado (C7) | El tronco corrupto ya es el foco: aclarar el fondo detrás de él |
| G5 | Marco de roca muy oscuro, ventana pequeña al fondo | Arbustos casi negros junto al gólem (C8) | Un solo valor para el matorral de detrás |
| G6 | Lejos: abertura. Medio: lomas. Pilar del nodo en el centro | Pilar = pila de rocas con rayo (C11); 5 lianas rectas (C9); damero grande a la derecha (C3, **hecho**); árbol seco colgando (C2, **hecho**) | Nodo modelado (Blender nº 2) |
| G7 | Lejos: árbol alto y abertura. Dos cortinas de lianas | Hojas sueltas a la izquierda (C1, **hecho**) | Bien compuesta: las cortinas enmarcan. Nada más |
| G8 Grieta estrecha | Techo bajo, franja de fondo estrecha | Roca negra grande de primer plano en el centro (C10); arbusto negro junto a uno verde (C8); hojas sueltas (C1, **hecho**) | Bajar `near.stones` |
| G9 | Lejos: abertura central. Medio: lomas. Menhires a la izquierda | **Mural flotando** (C4, **hecho**: ahora es una piedra en pie detrás de la piedra de guardado); hojas sueltas (C1, **hecho**) | Mural modelado como estela (Blender nº 3) |
| G11 Jefe | Lejos: copa grande y abertura. Plataformas sobre pilares | Damero a la izquierda (C3, **hecho**); columnas de puntos (C1, **hecho**); pilares retorcidos (C11) | Pilar de roca modelado |
| G12 Mirador | Lejos: abertura. Vista del bosque gris | **Colinas translúcidas con puntos naranjas** (C5, **hecho**); raya vertical de agua (C9) | Las setas muertas siguen siendo conos facetados: setas modeladas (Blender nº 4) |

**Bosque Hundido**

| Sala | Lejos / Medio / Cerca | Suelto | Propuesta |
|---|---|---|---|
| B1 | Lejos: troncos y claro. Medio: lomas. Liana central | Poco. Una seta de primer plano corta el borde | La mejor del bosque: usarla de referencia |
| B12 | Dos plataformas-seta sobre pilares, pared de lianas a la izquierda | Pilares retorcidos (C11); damero a la derecha (C3, **hecho**) | Pilar modelado |
| B2 Claro de setas muertas | Lejos: troncos. Medio: loma doble | Árbol seco colgando en el centro (C2, **hecho**); hojas sueltas a la derecha (C1, **hecho**) | Foco: la seta rebote; despejar la loma de detrás |
| B3 | Lejos: claro central. Medio: dos árboles grandes | **La peor del bosque antes:** dos nubes de hojas sueltas (C1, **hecho**); copa con cara (C6); santuario de la izquierda hecho de aletas marrones (C11) | Arreglo de C6 |
| B4 | Pozo alto: lianas, plataforma central | Poco: rayo de luz como raya vertical (C9) | Bien |
| B5 Nido corrompido | Lejos: árbol y claro. Dos marañas (profunda y costra) | Hojas sueltas en el centro (C1, **hecho**) | Las dos marañas son buen foco. Nada más |
| B6 | Roca arriba a la izquierda, claro a la derecha | Columna de puntos (C1, **hecho**); media pantalla es roca negra | Depende de la geometría (otra rama) |
| B7 | Dos plataformas sobre pilares, árbol lejano | **Nube de hojas sueltas sobre la plataforma** (C1, **hecho**); árbol seco colgando (C2, **hecho**); pilares (C11) | Pilar modelado |
| B8 | Lejos: claro. Menhires en el centro | **Árbol boca abajo delante de la luz** (C2, **hecho**); roca negra de primer plano (C10) | Bajar `near.stones` |
| B9 | Lejos: troncos. Medio: dos copas | Copas con hueco oscuro (C6); fondo cargado (C7) | C6 y C7 |
| B10 Jefa | Lejos: troncos. Medio: dos copas | **Copa con dos "ojos"** (C6), justo donde se pelea | C6 primero aquí |
| B11 | Plataformas, cortina de lianas | Hojas sueltas y columnas de puntos (C1, **hecho**) | Bien tras el arreglo |

### B.3 Orden de peor a mejor (estado de `main`, antes de los arreglos)

1. **G12** (ruido naranja translúcido en media pantalla) · 2. **G9** (losa flotando) · 3. **B3** (hojas sueltas + cara) ·
4. B7 · 5. B8 · 6. G6 · 7. B10 · 8. B2 · 9. B11 · 10. G2 · 11. G8 · 12. P2/P3 (pila negra) · 13. G3 · 14. B9 · 15. G4 ·
16. G5 · 17. G11 · 18. B12 · 19. B5 · 20. B6 · 21. G1 · 22. P1 · 23. B4 · 24. G7 · 25. **B1** (la mejor).

Tras los arreglos, lo que más se nota es C6 (B10, B3, B9), C7 (G2) y C11 (G6).

### B.4 Arreglos aplicados (bajo riesgo)

Capturas antes | después al zoom real: `production/qa/evidence/repaso-arte/salas/antes` y `despues` (G1, G6, G9, G12,
B2, B3, B5, B7, B8, B11).

| Arreglo | Fichero | Qué se vio después |
|---|---|---|
| `play.back`: solo `Bush_Common`, alto 1,0-1,9 (antes hasta 2,4), densidad 0,7 (antes 1,0) | `Biomes/grieta.json`, `Biomes/bosque.json` | B3, B7, G9: ya no hay hojas sueltas ni columnas de puntos; quedan matorrales enteros, menos y en grupos |
| `ceil.roots` densidad 0 (nota en el JSON) | los dos biomas | B8: la abertura de luz queda limpia; B7 y B2 sin árbol colgado |
| `moss` 0 en `boulder` y `backWall` | los dos biomas | G4/G1: sin damero; las rocas de Medio son una silueta lisa |
| El mural se apoya en el suelo bajo su casilla, con el pie enterrado 0,35 m | `RoomDecor.cs` | G9: estela de glifos detrás de la piedra de guardado; se lee como un santuario. La piedra tapa el signo central: mover la casilla del mural una o dos columnas es cosa de la rama de salas |
| Vista de G12: halo suave (modo 2) y setas en gris muerto sin luz de grietas ni musgo | `RoomDecor.cs` | G12: masas grises limpias en la bruma con un resplandor cálido detrás. Siguen siendo conos facetados (C11) |

No se ha tocado la geometría de ninguna sala ni `tools/design/salas_*.py` ni `Data/Zones/*.json`.
No comprobado: el mural del escondite de G1 (no sale en la captura de llegada) ni las partes de cada sala fuera de la
vista de llegada.

### B.5 Propuestas que no se han aplicado (necesitan al desarrollador o más riesgo)

- **C6, copas con cara** (código, `ProcMesh.Soft.cs`): recomendado; es lo siguiente que más se nota. Riesgo bajo-medio:
  cambia todos los árboles de fondo a la vez.
- **C7, menos siluetas de fondo y abertura despejada** (datos + código): cambia el aspecto de todas las salas; mejor
  con el desarrollador delante, sala de referencia B1.
- **C8, un valor para el matorral de detrás** (material nuevo en el bioma).
- **C9, lianas y agua con curva**; **C10, menos roca negra de primer plano**; **C12, borde izquierdo del pueblo**.
- Decisión de arte que queda abierta: `ceil.roots` a 0 deja el techo del bosque sin "raíces enormes" hasta que haya
  modelo. Si se prefiere tenerlas ya, volver a 0,4/0,7 en el JSON.

### B.6 Candidatos para Blender (por orden de ganancia)

1. **Polilla de esporas**: remodelar "Wasp" (alas de polilla en dos pares, abdomen corto, tórax peludo); ver A.3.
2. **Nodo corrupto (G6, `N`)**: un tronco-nudo de raíces con cristales, en vez de la pila de rocas con el rayo.
   `corrupcion.md` ya lo tenía pendiente.
3. **Estela de glifos y menhires (G1, G9, B8)**: una losa de piedra tallada y 3-4 menhires distintos; los signos siguen
   siendo los quads de `GlyphArt` encima.
4. **Raíz de techo** (para devolver `ceil.roots`): 3 variantes de raíz gruesa que sale del techo y se afila, con raicillas.
5. **Setas muertas gigantes de la vista de G12** y **pilar de roca bajo las plataformas** (G11, B7, B12): 2-3 variantes
   de cada uno.
6. **Brote espinoso**: criatura-seta o bulbo (A.3).
7. **Élitros del escarabajo**: surcos y borde.
8. **Árbol de borde del pueblo (P2, P3)** en lugar de la pila de discos.

### B.7 Pase (2026-12-03 01:11, commit 0c06cb0)

`tools/qa/pase.sh --antes Builds/galeria-antes` (antes = `main` de esta noche + `-nucleoFeet`). Copia del resumen en
`production/qa/evidence/repaso-arte/pase.txt` y de las diferencias por captura en `diferencias.txt`.

| Paso | Resultado |
|---|---|
| lint de salas | OK (solo las observaciones de puertas desalineadas B1-B12 y B3-B8, que ya estaban) |
| tests EditMode | OK (255 de 255 en la ejecución anterior de esta noche) |
| build de prueba | OK |
| galería después | OK, 44 capturas, ninguna fallida |
| comparar | OK. P1-P3 y la escena del prólogo: 0,00 % de diferencia. Salas de La Grieta y el bosque: 0,3-1,1 % |
| recorrido G1 → B1 | OK, llegada a B1 en 216,7 s; 5 golpes registrados, todos en G11 (el jefe); no se ha comparado con el número de `main` |
| prólogo P1 → G1 | OK, 0 golpes |

Mirado a mano en la comparación: G3 (polilla en tonos corteza, sin contorno), G6, G9, G12, B2, B3, B5, B7, B8, B11 y el
jefe de G11 en combate. No mirado una a una: el resto de capturas "después" (solo su porcentaje de diferencia).
Efecto lateral visto: al bajar la densidad de `play.back`, las setas que brillan y las flores caen en otras casillas
(cada casilla tira un solo dado repartido entre los huecos); la cantidad total no cambia a propósito.
