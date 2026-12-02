# La corrupción: lenguaje de raíces

Decisión del desarrollador (2026-12-02, `design/concepto.md`, "La corrupción son raíces"). Sustituye a los bultos de
costra y los cristales pegados. Todo lo corrupto que tape el paso se dibuja con estas reglas en todas las zonas.

## Reglas

1. **Ocupa exactamente las casillas.** Lo que se dibuja llena las casillas sólidas y nada más: sin huecos a los lados,
   sin sobresalir al aire. En los bordes libres (los que dan al aire) se tienden raíces a ras del borde, a varias
   profundidades, que dibujan el contorno exacto. Si se pisa, la parte de arriba está a la altura del suelo vecino y el
   gólem se ve apoyado encima.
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
| `w` agua turbia | charca corrupta sellada | agua violeta oscura (algo por debajo del borde) tapada por una estera de raíces a ras de suelo; algunas raíces se hunden en el agua |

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
- Pendiente: el nodo grande (`N`) y la corrupción de los jefes siguen con bultos y cristales; pasarlos a raíces con
  este mismo lenguaje.
