# La corrupción: lenguaje de raíces

Decisión del desarrollador (2026-12-02, `design/concepto.md`, "La corrupción son raíces"). Sustituye a los bultos de
costra y los cristales pegados. Todo lo corrupto que tape el paso se dibuja con estas reglas en todas las zonas.

## Reglas

1. **Silueta orgánica, nunca la cuadrícula** (`nivel-de-estilo.md`, regla 2; decisión del desarrollador 2026-12-02,
   sustituye a "ocupa exactamente las casillas"). La colisión sigue siendo la caja de las casillas; lo que se ve no:
   - En los bordes libres el contorno ondula (lóbulos y cinturas de hasta ~0,3 m hacia fuera y ~0,45 m hacia dentro;
     por debajo, lóbulos colgantes más grandes). Las raíces de borde son tramos solapados de largo distinto que se
     afilan en las puntas, no una raíz recta de esquina a esquina. Raicillas finas y torcidas salen del borde y lo
     deshilachan (cuelgan por debajo, se doblan hacia los lados).
   - Arriba, donde se pisa, el contorno se queda a pocos centímetros de la línea del suelo y el gólem se ve apoyado.
   - En los lados anclados la maraña invade la roca: raíces que salen de las casillas por delante de la cara de la roca
     y trepan por ella 0,5-1,5 m, afilándose y bifurcándose, también pasadas las esquinas. Si el suelo vecino está a la
     altura de la parte de arriba, unas raíces se derraman sobre él.
2. **Crece de grietas.** Cada raíz nace dentro de la roca de un lado anclado (pared, suelo o techo con roca) y cruza las
   casillas; donde sale, una raicilla fina trepa por la cara de la roca (la grieta). Nada flota: si no hay roca alrededor,
   crece desde abajo.
3. **Maraña, no bloque.** Raíces principales gruesas que se cruzan y se entrelazan en profundidad, ramas finas, y unos
   pocos **nudos** abultados con una luz magenta que late despacio por dentro. Entre ellas, una masa casi negra que
   llena las casillas por detrás.
4. **Color.** Violetas oscuros de la paleta de la corrupción (`1c1924`, `2e1636`, `4a2156`), vetas `6b2d78` que laten
   (el brillo de grietas del shader Toon), nudos hasta `9c3c9e`. No les afecta el tinte gris del campo de corrupción
   (`_CorruptImmune`), igual que antes la costra.
5. **Al purificar, se contraen.** La colisión desaparece en cuanto empieza. En ~0,8 s las raíces se retiran a lo largo
   de su longitud hacia la grieta de la que salen (las puntas adelgazan primero), se secan a gris pardo
   (`3a2921`, `5a3d2b`, `837b75`) y se apaga su luz; suben motas de la luz del planeta y suena la limpieza. Queda la roca
   limpia.
6. **Al resistir**, sin palabras. La costra `c` con carga insuficiente se tensa (adelgaza y se recoge un poco) y da un
   tirón. La profunda (`D` sin CARGA, `n` sin LANZAR) **rechaza**: no cede ni adelgaza, se hincha un poco con un tirón
   seco, se oscurece y sus vetas se encienden en carmesí (~0,7 s), suelta una bocanada de ceniza oscura y suena un golpe
   sordo con un crujido grave de madera (`deep_reject`). Sin motas de limpieza ni sonido de purificar (lo filtra
   `ZoneGame.CanCleanse`).

## Variantes

| Casilla | Qué es | Diferencia |
|---|---|---|
| `c` costra | raíces jóvenes | maraña densa de raíces medianas, muchas ramas |
| `D` / `n` profunda | raíces viejas que resisten (piden CARGA / LANZAR) | **otra familia de color**: raíces casi negras con tono sangre de buey (`140a0e`, `2a0d12`, `4a1219`), vetas carmesí (`7a1a22`), nudos carmesí (`a8262c`), nunca magenta; más gruesas y rectas, una rama por raíz, **placas de corteza petrificada** gris piedra oscura (`1c1924`, `26232c`, `3f3b45`); latido lento y pesado (casi apagado, una subida cada ~5 s); unas pocas motas de ceniza oscura suben despacio |
| `X` espinas | corredores con púas | raíces tendidas por el fondo del foso, de pared a pared, a varias profundidades, erizadas de púas; las más altas llegan justo bajo el borde, la línea de daño está 0,3 m por debajo: lo que hace daño es lo que se ve |
| `w` agua turbia | **ya no es corrupción que se purifique**: ver "Bloqueos de más adelante" | — |

## Bloqueos de más adelante

Lo que no se puede abrir aún se distingue a primera vista de lo que sí (`nivel-de-estilo.md`, regla 3). Lo que se abre
ya en La Grieta es la costra lila-magenta `c` (PURIFICAR) y la pared agrietada `k` (puñetazo). Cada bloqueo de más
adelante tiene **otro material y otra familia de color**, nunca el lila de la costra:

| Casilla | Se abre con | Cómo se ve |
|---|---|---|
| `c` costra | PURIFICAR (ahora) | raíces lila-magenta con nudos que laten deprisa |
| `k` pared agrietada | puñetazo (ahora) | un tramo de la propia roca de la cueva: un pilar continuo con el suelo y el techo (se ensancha al tocarlos), con unas pocas losas angulosas de tamaños, giros y tonos distintos (tres tonos, nunca clones), costuras ámbar que brillan entre ellas y se meten un poco en la roca vecina, cascotes de tamaños distintos al pie. Al romperse salta en trozos de roca de formas y tamaños distintos |
| `D` / `n` profunda | CARGA / LANZAR | raíces casi negras sangre de buey con placas de corteza petrificada, vetas carmesí, latido lento (ver Variantes) |
| `w` agua turbia | AGUA (zona de los Lagos) | **agua**: una superficie quieta casi negra verde azulada (`050d0b`, `0b1a12`, `0f2b2e`, `17434a`) a ras del suelo (el gólem se apoya en ella), unos reflejos alargados claros (`2f7f7a`, `5fb3a3`, `9fe0cf`) y dos o tres burbujas sobre la superficie; vista de frente es un cuenco en la roca, con las orillas que se cierran de forma irregular; raíces muertas pardas (`1b120e`-`5a3d2b`) y lodo en las orillas, algunas tendidas sobre la superficie y otras bajando por la cara de la roca; unas piedras de orilla de tamaños muy distintos. Sin violeta ni magenta |
| `F` pared reforzada | FUERZA (embestida) | el mismo pilar de losas, en piedra vieja pálida (`26232c`-`a99f8f`), sin brillo, atado por dos o tres bandas antiguas oscuras de grosor e inclinación distintos, con remaches. El puñetazo rebota |

## Implementación

- `Assets/Nucleo/Scripts/World/CorruptRoots.cs`: `RootStyle` (parámetros por variante: grosor, densidad, ramas, nudos,
  placas, raíces de borde, fondo), `RootTangle` (malla de tubos con conicidad y piezas pegadas; cada vértice sabe su
  distancia a la grieta, así la contracción se hace en CPU sin shader nuevo) y los constructores `Blocker` y `Thorns`.
- Rendimiento: **una malla por entidad** con dos submallas (raíz + nudo/púa) más la masa del fondo: 3 llamadas de dibujo
  por bloqueo, 2 por foso de espinas. La malla solo se recalcula mientras se contrae o tiembla.
- Materiales en `ZoneGame.BuildKit`: `root`, `rootKnot`, `rootMass`, `water`, `thorn`; la profunda usa `rootDeep`,
  `rootDeepKnot` y `rootBark` (tres submallas: raíz, nudo, placa). Los colores profundos son el grupo
  `NucleoPalette.DeepCorrupt` (sin él el composite los llevaría al magenta). El latido sale de `_CrackPulse` del shader
  Toon (velocidad, profundidad, dureza; por defecto el de siempre). Todos con `_CorruptImmune`; el campo de corrupción
  de la sala cuenta también `n` (antes una sala solo con `n` quedaba sin tinte).
- Coste de la profunda: +1 llamada de dibujo por bloqueo (placas) y, solo en pantalla, una ráfaga de 3 motas de ceniza
  (1 llamada, ~3 s) cada ~2,5 s; el rechazo, una ráfaga de 6-14 motas.
- `Assets/Nucleo/Scripts/World/LockLooks.cs`: `BuildWall` (pilar, losas por partición aleatoria de las casillas, costuras
  o bandas, cascotes) y `BuildPool` (cuerpo del agua, reflejos y burbujas, raíces muertas y lodo, piedras de orilla).
  Materiales `crackedWall`, `crackSeam`, `band`, `water`, `waterSheen`, `deadRoot` en `ZoneGame.BuildKit` (`cracked`
  sigue siendo la carne y madera muertas de otros sitios). Coste: pared 5 llamadas de dibujo (3 tonos de losa, pilar
  dentro de uno de ellos, costuras/bandas); charca 4.
- Pendiente: el nodo grande (`N`) y la corrupción de los jefes siguen con bultos y cristales; pasarlos a raíces con
  este mismo lenguaje.
