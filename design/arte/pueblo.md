# El Pueblo: dirección de arte (prólogo, P1–P3)

> 2026-12-02. Autor: dirección de arte. Origen: el desarrollador ve el pueblo "un poco soso". Este documento es el
> encargo para el artista técnico: qué hace que **este** pueblo sea este pueblo, cómo se compone cada sala, capas, luz,
> movimiento, de dónde sale cada pieza (solo CC0/CC-BY oficiales) y una lista ordenada por vida/esfuerzo.
> Se aplica junto a `design/arte/nivel-de-estilo.md` (nada repetido, nada cuadrado, profundidad legible) y
> `design/arte/capas-de-vida.md` (todos los huecos rellenos, a propósito). Referencia de nivel: `docs/referencias/idea-grieta-final.png`.
> Mejorar el estilo, no cambiarlo: mismo render (3D low-poly a píxel, luz por bandas, contornos, paleta limitada).

## 1. Diagnóstico (capturas `production/qa/evidence/prologo-arte/despues-P1/P2/P3.png`)

**Lo que funciona y se queda:** los tejados color vino contra el azul de la noche (el par cálido/frío ya está ahí),
el humo de las chimeneas como idea, la ventana del laboratorio con la luna y el haz frío en el suelo, el guardia de
Quaternius, el carro, la luna como luz principal de P3.

**Por qué se ve soso:**

1. **La mitad de arriba es un azul plano.** En P2 el 50 % del encuadre es cielo `1a2747` sin forma. Un pueblo de montaña
   no tiene horizonte vacío: tiene montes detrás y tejados que suben por la ladera.
2. **Las casas son cajas.** Fachadas planas de frente, un solo valor (granate o marrón), sin aleros, sin entramado,
   sin balcones ni voladizo; enormes respecto al gigante y todas en la misma línea de profundidad. Se leen como bloques
   de color, no como casas de piedra y madera.
3. **Las ventanas son barras blancas `||`.** Blanco puro sin marco ni cruz: se leen como el icono de pausa, no como luz
   de hogar. Es el fallo más visible y el más barato de arreglar.
4. **No hay un punto focal.** Nada en P2 dice "aquí está el centro del pueblo": ni campanario, ni plaza, ni la torre del
   laboratorio de la que acabas de salir.
5. **No hay historia en las cosas.** Nada cuenta que este pueblo estudia y teme al gigante y a la corrupción: ni
   amuletos, ni carteles, ni puestos de guardia. Podría ser cualquier pueblo.
6. **No hay vida pequeña.** Ni gato, ni polillas, ni ropa tendida, ni farolas que se mecen: solo humo.
7. **El suelo es de bosque, no de calle.** Labio de hierba y franja de tierra de cueva bajo la calle; helechos en
   mitad de la calle.
8. **Errores sueltos:** en P3 una casa marrón plana en campo abierto a la derecha; una mancha verde oscura triangular
   bajo el suelo (planta de Cerca enorme, se lee como losa); la luna cruzada por una banda gris/turquesa que parece un
   fallo; el cono del guardia es un triángulo naranja pegado en la pared. En P1 la pared de ladrillo parece una
   cuadrícula regular y los halos de las lámparas se leen como discos marrones opacos, no como luz.

## 2. Qué hace específico a este pueblo

**Una frase:** *un pueblo de piedra y madera colgado en la ladera de una montaña, que vive pegado a una grieta que le
da miedo, y que ha convertido ese miedo en estudio.*

Tres ideas que se tienen que ver en cada sala:

| Idea | Cómo se ve |
|---|---|
| **Montaña** | Casas escalonadas por la ladera (tejados unos sobre otros), montes con nieve en Lejos, bajos de piedra gris y pisos altos de madera, tejados empinados, escaleras de piedra, muros de contención. |
| **Miedo (a la corrupción y al gigante)** | Amuletos de protección en puertas y aleros (piedras pálidas colgadas de cuerdas, manojos de hierbas secas, marcas de tiza en dinteles), estandartes en la puerta, puestos de guardia con braseros, contraventanas cerradas, carteles con el dibujo del gigante, una barrera de estacas con amuletos al borde de la grieta. |
| **Estudio** | La torre del laboratorio, la única ventana de luz **turquesa** del pueblo (el color del cristal del laboratorio, `lab.lab_glass`), instrumentos y una polea en lo alto, papeles clavados en el tablón. |

Y la vida normal que el miedo no ha borrado: ropa tendida entre casas, jardineras en las ventanas, un pozo, puestos de
mercado tapados para la noche, barriles, un gato, polillas en las farolas, alguna silueta en una ventana.

**Regla de color de los amuletos y la tela:** nada de violeta o lila en el pueblo. El violeta/magenta es la
corrupción (`design/concepto.md`; `nivel-de-estilo.md` regla 3). Hoy `town_cloth` es violeta (`42305e`) y las flores
son lila: **cambiar** la tela a vino/ocre y las flores a cálidas. Los amuletos son claros y fríos (hueso, tiza,
piedra pálida `9fb4e8`–`c9d8ff` bajo la luna), lo contrario de la corrupción: se leen como "protección".

## 3. Composición por sala

La cámara es lateral y en perspectiva; el gigante (2,4 m) y su núcleo son siempre lo más legible. Nada de Cerca tapa
al gigante ni a los guardias; los conos de visión son lo más legible de la calle después del gigante.

### P1 · Celda del laboratorio (interior, 36 × 13)

Está bien encaminada; es la de menos ganancia por esfuerzo. Composición actual (celda izquierda → laboratorio →
tarima y puerta a la derecha) se mantiene.

- **Punto focal:** el gigante encadenado bajo la ventana con la luna, en el tercio izquierdo. El haz frío de la ventana
  cae sobre él (hoy cae en el centro): moverlo o añadir un segundo ventanuco sobre la celda.
- **La pared:** romper la cuadrícula. Hiladas de alto variable ya existen en el código; en la captura se lee regular:
  más variación de ancho, alguna piedra grande de sillar, una zona de enlucido caído, manchas de humedad bajo la
  ventana, una grieta. Menos contraste entre piedra y mortero en la zona de sombra.
- **Contar el estudio:** dibujos del gigante clavados en la pared (papeles `lab.lab_paper` torcidos, uno con su
  silueta), una pizarra con marcas de medidas junto a la celda (la altura del gigante marcada), muestras de piedra del
  gigante en tarros, un amuleto colgado en los barrotes (el miedo también aquí).
- **Luz:** los halos de las lámparas hoy son discos marrones opacos: deben ser aditivos, en 2–3 escalones de ámbar que
  caen a cero sobre la pared, nunca un anillo marrón.
- **Movimiento:** llama de velas (parpadeo), polvo flotando en el haz de luna, una polilla en la lámpara de la mesa.

### P2 · Calles de noche (78 × 16, tres tiempos de sigilo)

Tres calles distintas, cada una con su carácter, su luz dominante y su objeto propio. Se recorre de izquierda a
derecha; el pueblo **sube** en el fondo hacia el centro, donde está el campanario.

| Tramo | x | Juego | Carácter | Fondo y Lejos detrás |
|---|---|---|---|---|
| **1. Calle del laboratorio** | 0–30 | calle baja, carro, guardia 1 | La calle de los sabios: bajos de piedra, contraventanas cerradas, **más amuletos que en ningún sitio** (es donde duerme el gigante), tablón con el cartel del gigante, farol de pared. | **La torre del laboratorio** (x 2–9, Fondo): piedra, alta y estrecha, coronada por un piso de madera con la ventana **turquesa** encendida y una polea con cadena. Se ve al empezar, a tu espalda. |
| **2. Terraza del mercado** | 31–52 | calle alta (+2 m), carro, guardia 2 | La vida del pueblo: puestos tapados con lonas atadas, bancos, barriles, el **pozo** (x ~44, delante del guardia, sin colisión), **ropa tendida** entre las fachadas sobre la calle, jardineras con flores, el **gato**. Más ventanas encendidas que en el tramo 1. | **El campanario** (x 40–46, Fondo), el punto focal de la sala: el más alto, campanario abierto con la campana visible y un farol dentro, borde de luna en su lado derecho. Los tejados escalonados de Fondo suben hacia él desde los dos lados (composición en triángulo). |
| **3. La puerta** | 53–77 | último carro, arco, centinela | El pueblo se defiende: muralla, el arco de la puerta (x 62–76), **puesto de guardia con brasero** sobre el arco (luz naranja grande que parpadea), estandartes colgando del arco, empalizada, amuletos grandes en la puerta. Las casas se acaban: menos ventanas, más muro. | La ladera se abre: menos tejados, más monte; el cielo empieza a ganar espacio (prepara P3). |

- **Ritmo:** casas de Medio de anchos distintos, con huecos entre ellas (callejones oscuros, escaleras que suben al
  Fondo) para que no sean una pared continua. Nunca dos fachadas iguales seguidas ni con el alero a la misma altura.
- **Escala:** las fachadas de Medio hoy miden 4,6–7,2 m y se comen el encuadre. Bajar a 3,5–5,5 m, con la puerta a
  ~2 m (la puerta tiene que verse más baja que el gigante: es lo que cuenta que es enorme para el pueblo).
- **Cielo:** que ocupe como mucho un tercio del encuadre, con montes, tejados de Fondo y humo cortándolo.

### P3 · Borde de la grieta (40 × 16)

Una despedida: el pueblo queda atrás a la izquierda, delante la grieta y la noche abierta.

- **Lectura de izquierda a derecha:** último tramo de muralla (x 0–4) con un farol → ladera de hierba con un camino de
  tierra y un árbol torcido solo (x 8–14) → **la barrera de estacas** (x 17–18) → el labio de hierba donde esperan el
  gólem (x 22) y el amigo (x 24,5) → **la boca de la grieta** (x 26–31, abajo) → el risco (x 33–39). **Sin campamento
  arriba** (canon del 2026-12-04: el amigo baja con el gólem y vive en G1).
- **La barrera:** el pueblo marca la grieta como prohibida: una empalizada de estacas afiladas en dos filas (x 17–18,
  **sólida** y más alta que el salto del gólem: `E` en `salas_pueblo.py`), con un travesaño, una cuerda de la que
  cuelgan piedras pálidas y manojos de hierbas, y un cartel de aviso del lado del pueblo. Detrás, en el camino, los
  faroles quietos de los guardias. Es lo más específico de la sala: cuenta el miedo en un solo objeto y cierra la
  vuelta atrás.
- **La boca:** oscura, no negra plana: borde de roca con musgo y helechos que caen dentro, y un vaho **turquesa** que
  sube de abajo (el color de La Grieta, `2f7f7a`–`5fb3a3`): el hilo que une el pueblo con la cueva. Nada violeta.
  Luciérnagas alrededor de la boca.
- **Detrás (Fondo/Lejos, izquierda):** el pueblo pequeño en la ladera, con **la torre del laboratorio y el campanario**
  reconocibles en silueta y cuatro o cinco ventanas encendidas. La última mirada atrás.
- **Luna:** arriba a la derecha, sobre el risco (donde está), sin la banda gris/turquesa que la cruza; si se quiere
  nube, que sea una nube de verdad: una forma alargada `24365c` con borde de luna, delante del halo.
- **Quitar:** la casa marrón plana de la derecha (no hay casas fuera de la muralla) y la losa verde de Cerca bajo el
  suelo.

## 4. Capas: valor y color por banda

> **Dirección revisada (desarrollador, 2026-12-02): atardecer verde, el mismo mundo que La Grieta.** La primera
> versión (noche azul marino) se leía como "otra región del mundo". El pueblo está justo encima de La Grieta, que es
> verde y bonita: el pueblo tiene que ser igual de bonito y de la misma familia. Hora: **final del atardecer**, la hora
> dorada-azul: cielo cálido en el horizonte (ámbar suave/melocotón) que sube a turquesa-azul arriba; faroles y ventanas
> ya encendidos. Valle de montaña frondoso: los materiales y la paleta de `grieta.json` (hierba, musgo, helechos, lianas
> de hoja, vaho turquesa, la misma roca). Se quedan los tejados vino, las casas de piedra y madera y los objetos de
> identidad (amuletos, tiza, estacas, torre del laboratorio, campanario). **Nada violeta en ningún sitio** (tampoco las
> raíces del labio de la grieta en P3: la corrupción se anuncia con el vaho, no con color).

Cada banda un escalón más clara y más turquesa hacia el fondo (niebla `5f9f94`, la de La Grieta un poco más
apagada); verdes de la familia de La Grieta delante, cálidos solo en luces, tejados y el horizonte.

| Banda | z | Qué hay | Colores | Valor |
|---|---|---|---|---|
| **Cielo** | — | degradado vertical en 4 escalones planos, luna pálida saliendo, pocas estrellas arriba | arriba `1f4f63` → `2f6f7a` → `9fc0a8` → horizonte `f2c48a` (melocotón); luna `c9fff0` (el blanco de La Grieta) con halo `3f8a86`/`2f727a` | turquesa oscuro arriba, el horizonte lo más claro del fondo |
| **Lejos** | 15–19 | dos lomas verdes suaves (la lejana más clara y turquesa), bosque en silueta sobre ellas; en P3 el pueblo pequeño | loma lejana `3c7a6c`–`5b9b85`, loma cercana `1f5f50`–`3e7a55`, árboles `17434a`–`2a5a48` | claro, cerca del color de la niebla |
| **Fondo** | 8,8–13,2 | tejados escalonados por la ladera, campanario, torre del laboratorio, humo, árboles | casas `1f3f44`–`4f7a6c` (piedra en la bruma), tejados vino apagados, ventanas `d97a3e`, torre turquesa `2f7f7a`; humo `9fc0a8` | medio |
| **Medio** | 4–7,6 | fachadas, hiedra y musgo, ropa tendida, faroles, pozo, árboles | piedra cálida `26232c`–`837b75` con musgo `2b6b35`–`5ea83f` en lo alto; enlucido `5f5a5c`–`a99f8f`; madera `3a2921`–`7f5738`; tejados vino `2e1a2a`–`8a3a3e` con musgo; ventanas `d97a3e`–`f2d27a` | contraste alto dentro de la fachada |
| **Juego** | -1,5–1,5 | calle de tierra y piedra, bordillo, puestos, carro, guardias, gigante | hierba de La Grieta `1b2a24`–`5ea83f` en los bordes (no en la calle pisable), tierra `3a2921`–`7f5738`, roca `0b1a12`–`4f6b52`; charcos de farol `d97a3e`→`f5b45c` | todo el rango |
| **Cerca** | -4–-7 | matas, helechos, aleros, postes | `050c0b`–`17302c` (las siluetas de La Grieta) | casi negro |
| **Aire** | toda | polillas, luciérnagas, humo, vaho turquesa de la grieta (P3) | polillas `f2d27a`; luciérnagas `9fe0cf`; vaho `5fb3a3` | puntos |

**Jerarquía de brillos:** el núcleo del gigante → los conos de los guardias (lo más fuerte de la calle) → llamas de
faroles y brasero → ventanas (`f2d27a` como máximo) → el horizonte. Los charcos de farol son redondos y más apagados
que los conos.

**Paleta de fondo (`backPalette`, máx. 32):** cielo (4), verdes y turquesas de La Grieta, piedra cálida, vino, ámbares
de luz y el turquesa del laboratorio. Nada de azul marino ni violeta.

## 5. Luz

| Fuente | Color | Dónde | Cómo |
|---|---|---|---|
| **Sol poniente (luz principal)** | `f2c48a` | P2 y P3, baja, desde el horizonte | Luz cálida y baja; el borde (`rim`) de las siluetas de fondo toma el color del horizonte. Es lo que separa las capas. |
| **Ambiente del cielo** | `2f6f7a` | todo | Relleno turquesa (el de La Grieta); las sombras nunca son negras salvo en Cerca. |
| **Ventanas** | `d97a3e`–`f2d27a` | 30–40 % de las ventanas de Medio, 15 % en Fondo | Cristal ámbar con marco y cruz oscuros; un brillo pequeño en el alféizar y en la pared debajo; 1 de cada 6 con una silueta (cortina a medio correr, una cabeza, una vela). |
| **Faroles de calle** | `f5b45c`, llama `fffbe3` | 1 por tramo de calle, nunca alineados a la misma distancia | Charco **redondo** en los adoquines (2–3 escalones), halo aditivo en la pared, polillas. |
| **Brasero del puesto de guardia** | `d97a3e`–`f5b45c` | sobre el arco (P2 tramo 3) | La luz cálida más grande de la sala; parpadea; chispas que suben. |
| **Torre del laboratorio** | `2f7f7a`–`5fb3a3` | ventana alta de la torre | La única luz turquesa del pueblo. Señal: ahí se estudia. |
| **Farol del guardia (cono)** | ámbar más saturado | guardias | Ver el conflicto abajo. |
| **Vaho de la grieta** | `2f7f7a`–`5fb3a3` | boca de la grieta, P3 | Sube de la boca: el hilo que une el pueblo con la cueva. |

**Conflicto a decidir (juego frente a arte, para el diseñador y el desarrollador):** el cono de visión del guardia es
información de juego y tiene que ser lo más claro de la calle. Hoy es un triángulo plano. Propuesta de arte: mantener
la forma del cono exacta (lo que se ve es lo que detecta), pero pintarlo en 3 escalones de ámbar que se apagan hacia la
punta, con polvo flotando dentro. Y, para que no se confunda con la luz de ambiente, **los faroles de calle dan
charcos redondos y más apagados, nunca conos**. Si el cono escalonado se lee peor en las pruebas, gana la legibilidad.

## 6. Movimiento

Un solo viento por sala, de izquierda a derecha (hacia la grieta), para humo, banderas, ropa y faroles: todo se mueve
en la misma dirección y con el mismo ritmo de ráfaga. Sin viento, el pueblo parece una maqueta.

| Qué | Dónde | Cómo | Notas |
|---|---|---|---|
| **Humo** | chimeneas (ya existe) | Menos bocanadas y más finas que hoy, se tuercen con el viento y se deshacen en 2–3 escalones de alfa. 1 de cada 3 chimeneas apagada (ya hay 25 %). | Hoy son bolas azules demasiado grandes: reducir a la mitad. |
| **Estandartes y banderas** | arco de la puerta, campanario, puestos | `sway` del material (0,3–0,5), más en el borde libre. | `banner-red` y `banner-green` del kit ya convertidos. |
| **Ropa tendida** | P2 tramo 2, entre fachadas | Cuerda curvada (catenaria) con 4–7 prendas distintas (tamaño, color apagado), cada una con su fase. | Hecha por código: tiras de quads con `sway`. |
| **Faroles colgados** | faroles de pared y de soporte | Balanceo ±3–5°, 0,4–0,6 Hz, desfasados; el halo se mueve con ellos. | Los de poste no se mueven: solo su llama. |
| **Llamas** | faroles, velas, brasero | Emisión que parpadea entre 0,85 y 1,0, sin patrón. | |
| **Polillas** | cada farol encendido | 2–4 puntos de 1 px orbitando en elipses irregulares; se van si el gigante pasa muy cerca. | Partículas o código. |
| **Gato** | P2 tramo 2 (tejado bajo o muro) | Sentado, mueve la cola; cuando el gigante se acerca, salta y se va por el tejado. Una vez por visita. | Es el momento de ternura de la sala. Sin colisión, sin juego. |
| **Ventanas** | Medio | Cada 20–40 s una ventana se apaga o se enciende; una silueta pasa tras una cortina. | Muy raro: si se nota el patrón, sobra. |
| **Campana** | campanario | Quieta; si el diseño quiere que la alarma la toque (centinela), que oscile. | Decisión del diseñador, no de arte. |
| **Luciérnagas** | P3, alrededor de la boca; muy pocas en los jardines de P2 | `air.fireflies` del bioma. | |
| **Nubes** | P3 | Una o dos cruzan delante del halo de la luna, muy lentas. | |
| **Hierba** | P3, ladera | `sway` de hierba ya existente, con el viento de la sala. | |
| **Polvo en el haz** | P1, ventana | Motas que flotan en el haz de luna. | |

## 7. Piezas y fuentes

Solo fuentes oficiales con licencia clara; todo se recolorea con la paleta del bioma y se anota en
`Assets/Art/CREDITS.md`. Lo marcado *verificar* existe en el kit según su descripción oficial, pero el nombre exacto del
fichero hay que comprobarlo al descargar. Si una pieza no está, se hace por código (como las cadenas y los barrotes).

| Pieza | Fuente | Estado | Banda |
|---|---|---|---|
| Casas (módulos de muro, ventanas, puertas, tejados, chimeneas) | Kenney Fantasy Town Kit 2.0 (CC0), `tools/art/kenney_town.py` | en el repo | Medio, Fondo |
| Voladizos, balcones, escaleras de piedra, muros de contención | Kenney Fantasy Town Kit 2.0 | *verificar* nombres (el kit los tiene como módulos); convertirlos en `kenney_town.py` | Medio, Juego |
| Campanario | `church` de `kenney_town.py` (ya tiene torre de 5 pisos) | en el repo; abrir el último piso (campanario hueco con campana y farol) y quitar la nave si estorba | Fondo |
| Torre del laboratorio | módulos de piedra del Fantasy Town Kit + `roof-high-point`; polea y cadena por código (`PrologueArt.Bar`/`Link`) | componer en `kenney_town.py` (`lab_tower`) | Fondo |
| Puestos cerrados, bancos, taburetes | `stall`, `stall-bench`, `stall-stool` (Fantasy Town) | en el repo; la lona por encima, hecha por código o recoloreada `town_cloth` | Juego, Medio |
| Carro, rueda, tablones, postes | `cart`, `cart-high`, `wheel`, `planks`, `poles` (Fantasy Town) | en el repo | Juego, Medio |
| Estandartes | `banner-red`, `banner-green` (Fantasy Town) | en el repo | Medio |
| Farol de calle | `lantern` (Fantasy Town) | en el repo | Medio, Juego |
| Pozo | fuente `fountain-round` (Fantasy Town) rebajada y con tejadillo de `roof` + polea por código; o pozo del Fantasy Town Kit si lo hay | *verificar*; si no, componer | Juego |
| Vallas, muros rotos, pilares | `fence`, `fence-broken`, `wall-broken`, `wall-wood-broken`, `pillar-stone`, `pillar-wood` (Fantasy Town) | en el repo | Cerca, Medio |
| Árbol torcido de P3 | `tree-crooked`, `tree-high-crooked` (Fantasy Town) | en el repo | Medio |
| Faroles de vela, velas, brasero | Kenney Graveyard Kit 5.0 (CC0) | en el repo (`Models/KenneyLab/`) | Medio, Juego |
| Valla de hierro, farola de poste | Kenney Graveyard Kit 5.0 | *verificar* nombres; convertir con `tools/art/kenney_lab.py` | Medio |
| Mesas, estanterías, libros (P1) | Kenney Furniture Kit (CC0) | en el repo | Juego |
| Muralla, torre de la puerta, almenas, banderas | Kenney Castle Kit 2.0 (CC0), https://kenney.nl/assets/castle-kit | por descargar | Medio, Fondo |
| Tienda, hoguera, mochila, barriles, cajas | Kenney Survival Kit (CC0), https://kenney.nl/assets/survival-kit | por descargar; *verificar* que trae tienda y hoguera | Juego (P3) |
| Entramado de madera, balcones, enredaderas (solo si el Fantasy Town no basta) | Quaternius Medieval Village MegaKit, versión Standard (CC0), https://quaternius.com/packs/medievalvillagemegakit.html | **solo de reserva**: antes de mezclar dos kits en las fachadas, hacer una captura de prueba; si se nota la diferencia de estilo, no se usa | Medio |
| Plantas de jardinera, hierba entre adoquines | Quaternius Stylized Nature MegaKit (CC0) | en el repo | Juego |
| Guardias | Quaternius Knight (CC0) | en el repo | Juego |
| Montes de Lejos | por código (crestas suaves, como `ProcMesh.Soft`) | nuevo | Lejos |
| Amuletos (piedras colgadas, manojos de hierbas, marcas de tiza) | por código: discos y gotas de 6–10 caras en cuerdas; marcas como calcomanía en dinteles | nuevo | Medio, Juego |
| Ropa tendida | por código: cuerda en catenaria y quads con `sway` | nuevo | Medio, Cerca |
| Jardineras | por código (caja de tablas) + `Flower_3_Group` | nuevo | Medio |
| Cartel del gigante, tablón | `planks` + papel (`lab.lab_paper`) por código | nuevo | Juego |
| Gato | por código: silueta low-poly (cuerpo, cabeza, orejas, cola de 3 segmentos), ~40 triángulos, 2 píxeles de ojos. No se ha encontrado un gato CC0 oficial de Kenney ni de Quaternius. | nuevo | Medio/Juego |
| Polillas, luciérnagas, chispas, motas | partículas del juego / `FX/` (pixelfx, MIT) | parcial | Aire |

## 8. Qué quitar

- Las ventanas de barras blancas (todas): sustituir por cristal ámbar con marco.
- Las fachadas de un solo color plano: toda casa de Medio tiene al menos tres valores (bajo de piedra, enlucido claro,
  vigas oscuras) y un tejado con borde de luna.
- Las casas a 4,6–7,2 m: bajar escala.
- Cualquier casa repetida a la vista: con 6 modelos y `yawJitter` no basta; añadir 3–4 casas más en `kenney_town.py`
  (una con el hastial de frente, una con voladizo, una con balcón, una estrecha y alta) y no poner nunca la misma dos
  veces en una pantalla.
- El cielo vacío: ningún encuadre de P2 con más de un tercio de cielo liso.
- Las bocanadas de humo grandes y redondas.
- Helechos y helechos grandes (`play.plants`, `near.plants` con `Plant_1_Big`) en las calles: en P2 van matas pequeñas
  entre adoquines y jardineras; los helechos solo en P3 (ladera).
- Las flores lila y la tela violeta (se confunden con la corrupción).
- El labio de hierba de bosque bajo la calle: en P2 el borde es un bordillo de piedra con hierba solo en las juntas.
- En P3: la casa marrón de la derecha, la losa verde de Cerca y la banda que cruza la luna.
- En P1: los halos de lámpara opacos.

## 9. Lista de trabajo (por vida/esfuerzo, de más a menos)

> **Progreso (artista técnico, 2026-12-02):** Bloques A y B hechos (evidencia `antes/`, `despues-A/`, `despues-B/`,
> manifiesto `tools/qa/pueblo-arte-manifiesto.txt`, que también captura G1 y G2 para comparar). Después, por dirección
> del desarrollador, **paso a atardecer verde** (sección 4): evidencia `despues-verde/`. Notas: las salas pueden
> sobrescribir una ranura del bioma con `"<ranura>@<escena>"` y limitarla con `xFrom`/`xTo`; los kits Kenney se bajan de
> kenney.nl (no se guardan en el repo).

Cada paso termina con captura a tamaño real en `production/qa/evidence/pueblo-arte/` (antes/después) y
`tools/qa/pase.sh`. No se pasa al siguiente bloque si el anterior empeora la lectura del gigante o de los conos.

### Bloque A: arreglos baratos que cambian la impresión (P2 y P3)

1. **Ventanas** (`kenney_town.py`, `pane`; `PrologueSets.Glow`): cristal ámbar `d97a3e`–`f2d27a` en vez de blanco,
   marco y cruz oscuros, brillo pequeño en el alféizar; 30–40 % encendidas; 1 de cada 6 con silueta.
2. **Quitar** lo de la sección 8 que no necesita piezas nuevas: losa verde y casa de P3, banda de la luna, helechos de
   calle, tela y flores violetas (paleta en `pueblo.json`).
3. **Humo**: la mitad de tamaño, más fino, inclinado con el viento.
4. **Faroles de calle**: charco redondo en los adoquines, halo aditivo en escalones, parpadeo, 2–4 polillas.

### Bloque B: profundidad y punto focal (P2, luego P3)

5. **Montes de Lejos**: dos crestas por código con nieve y borde de luna; cortan el cielo.
6. **Tejados escalonados en Fondo**: la loma de Fondo (`BuildBandGround`) sube hacia el centro de P2; casas de Fondo a
   alturas distintas siguiendo la ladera, 15 % de ventanas encendidas, humo.
7. **Campanario** en Fondo, x 40–46 de P2: el más alto, campanario abierto, borde de luna. Comprobar en captura que es
   lo primero que mira el ojo después del gigante.
8. **Torre del laboratorio** en Fondo, x 2–9 de P2, con su ventana turquesa; las dos torres otra vez en silueta en P3.

### Bloque C: casas con carácter (P2)

9. **Fachadas**: escala 3,5–5,5 m; tres valores por casa; borde de luna en cumbreras; 3–4 casas nuevas en
   `kenney_town.py` (hastial de frente, voladizo, balcón, estrecha y alta). Huecos entre casas con callejón oscuro o
   escalera.
10. **Bordillo de calle** en vez de labio de hierba; matas entre adoquines.

### Bloque D: el pueblo cuenta su historia (P2, P3)

11. **Amuletos**: piedras colgadas, manojos y marcas de tiza en puertas y aleros; densos en el tramo 1, grandes en la
    puerta.
12. **Tramo 3**: muralla y torre de la puerta (Castle Kit), estandartes en el arco, brasero del centinela con chispas.
13. **Tramo 2**: puestos tapados, barriles, el pozo, jardineras, ropa tendida entre fachadas.
14. **Tramo 1**: tablón con el cartel del gigante, contraventanas cerradas.
15. **P3**: barrera de estacas con amuletos y cartel de aviso; campamento del amigo (Survival Kit); boca de la grieta
    con vaho turquesa.

### Bloque E: vida pequeña

16. **Viento común** por sala para humo, banderas, ropa y faroles.
17. **Gato** en el tramo 2 (sentado, cola, salta y se va al acercarse el gigante).
18. **Ventanas vivas** (se encienden y apagan, una silueta pasa).
19. **Luciérnagas** en P3 alrededor de la boca, nubes lentas delante de la luna.
20. **Cono del guardia** escalonado, si el diseñador lo aprueba (sección 5).

### Bloque F: P1

21. Pared: más variación de piedras, enlucido caído, humedad, grieta.
22. Halos de lámpara aditivos en escalones.
23. Dibujos del gigante y la pizarra de medidas; un amuleto en los barrotes; haz de luna sobre la celda con polvo.

## 10. Cómo se da por bueno

- En cada sala, a tamaño real: se reconoce un pueblo de montaña de piedra y madera en menos de 2 segundos; se ve un
  punto focal (P2 el campanario, P3 la boca de la grieta); se cuentan al menos 3 cosas que se mueven sin que el jugador
  haga nada.
- Ninguna casa ni pieza grande repetida en la misma pantalla; nada flota; nada violeta salvo las raíces de la grieta.
- El gigante y los conos de los guardias se leen antes que cualquier luz del decorado.
- Capturas antes/después en `production/qa/evidence/pueblo-arte/` y comparación con `docs/referencias/idea-grieta-final.png`
  (la densidad de capas y la familia de color: P1–P3 y G1–G2 seguidas se leen como un solo mundo).

## Casas CC0 (estado 2026-12-02)

Las casas de la calle se montan con piezas del Quaternius Medieval Village MegaKit (CC0) mediante `tools/art/cc0_town.py`
y salen en `Assets/Art/Models/Town` (variantes `house-a`…`house-f`, ladrillo y entramado, 30-40 % de ventanas encendidas,
puertas abiertas con luz cálida y sin hoja). Las columnas sobre las puertas laterales de P2/P3 se
visten con un risco de roca del valle (la de La Grieta: rocas CC0 del hueco `near.stones`, musgo y hiedra; `EdgeTrees`, que desde C12 pone ahí un árbol de borde en vez del risco, en
`PrologueSets.cs`); la torre del Castle Kit que hubo ahí se leía como una losa oscura. La torre del laboratorio es una
torre cuadrada baja del Kenney Castle Kit (CC0), sin balcón, con el piso de ventanas turquesa y un halo suave (`LabGlow`). Colores por grupo en el bioma `Assets/Nucleo/Data/Biomes/pueblo.json` (`house.*`).
El relleno de la calle (`mid.bushes`) queda en piezas bajas (valla rota, rueda): el puesto, los carros, las vallas
enteras y el estandarte rojo se quitaron porque, en el color único `prop`, se leían como losas granate delante de las puertas.
