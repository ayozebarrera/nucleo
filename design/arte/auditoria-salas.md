# Repaso de arte: enemigos y salas

> 2026-12-03. Origen (desarrollador): *"Dale un repaso a todo el estilo visual y al arte. Piensa qué mejorar en cada
> sala en las capas de fondo: hay mucha cosa suelta puesta por código y no acaba de tener sentido. Y los enemigos: he
> visto uno volador que no pega con el mundo ni con el gólem; tiene un contorno negro que otros, como el gólem y el
> amigo, no tienen."*
> Se aplica junto a `nivel-de-estilo.md`, `capas-de-vida.md`, `auditoria-arte-programado.md` y `corrupcion.md`.
> Rama `repaso-arte`. Este documento es también el cuaderno de trabajo: el apartado "Estado" dice qué está hecho.

## Estado (para retomar)

| Paso | Qué | Estado |
|---|---|---|
| 1 | Diagnóstico de enemigos + capturas "antes" | hecho |
| 2 | Tratamiento único de enemigos (datos) + capturas "después" | hecho |
| 3 | Juicio de cada criatura y propuestas | hecho (abajo) |
| 4 | Auditoría de salas (todas las capturas miradas) | pendiente |
| 5 | Arreglos seguros en las peores salas | pendiente |
| 6 | `tools/qa/pase.sh` | pendiente |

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
