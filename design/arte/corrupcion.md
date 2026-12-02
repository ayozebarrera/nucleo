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
6. **Al resistir** (carga insuficiente, `D` sin CARGA, `n` sin LANZAR) las raíces se tensan (adelgazan y se recogen un
   poco) y dan un tirón, sin palabras.

## Variantes

| Casilla | Qué es | Diferencia |
|---|---|---|
| `c` costra | raíces jóvenes | maraña densa de raíces medianas, muchas ramas |
| `D` / `n` profunda | raíces viejas que resisten | más gruesas y oscuras, menos ramas, **placas de corteza** encima |
| `X` espinas | corredores con púas | raíces tendidas por el fondo del foso, de pared a pared, a varias profundidades, erizadas de púas; las más altas llegan justo bajo el borde, la línea de daño está 0,3 m por debajo: lo que hace daño es lo que se ve |
| `w` agua turbia | charca corrupta sellada | agua violeta oscura (algo por debajo del borde) tapada por una estera de raíces a ras de suelo; algunas raíces se hunden en el agua |

## Implementación

- `Assets/Nucleo/Scripts/World/CorruptRoots.cs`: `RootStyle` (parámetros por variante: grosor, densidad, ramas, nudos,
  placas, raíces de borde, fondo), `RootTangle` (malla de tubos con conicidad y piezas pegadas; cada vértice sabe su
  distancia a la grieta, así la contracción se hace en CPU sin shader nuevo) y los constructores `Blocker` y `Thorns`.
- Rendimiento: **una malla por entidad** con dos submallas (raíz + nudo/púa) más la masa del fondo: 3 llamadas de dibujo
  por bloqueo, 2 por foso de espinas. La malla solo se recalcula mientras se contrae o tiembla.
- Materiales en `ZoneGame.BuildKit`: `root`, `rootDeep`, `rootKnot`, `rootMass`, `water`, `thorn`.
- Pendiente: el nodo grande (`N`) y la corrupción de los jefes siguen con bultos y cristales; pasarlos a raíces con
  este mismo lenguaje.
