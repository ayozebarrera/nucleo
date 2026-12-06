# El campamento que crece y las peticiones del amigo (propuesta, 2026-12-03)

> Autor: dirección narrativa. Estado: **propuesta de diseño**, lista para construir por fases. No toca código ni datos:
> las entradas de `amigo.json` van aquí como propuesta (§ 6).
> Aplica la decisión del desarrollador del 2026-12-02 (`design/referencias/hollow-knight-silksong.md`, "Decididas", punto 5):
> "campamento que cambia + 3–4 peticiones pequeñas (traerle algo de cada zona)".
> Leído para escribirlo: `design/concepto.md`, `design/narrativa/prologo-escena.md`,
> `Assets/Nucleo/Data/Dialogue/amigo.json`, `design/mapa/puzzle-del-mundo.md`, `design/zonas/la-grieta.md`,
> `design/zonas/bosque-hundido.md` y `bosque-hundido-m3.md`, `design/zonas/lagos-turquesa.md`, y el código que ya
> existe del campamento (`Friend.cs`, `FriendEntity` en `RoomEntities.cs`, `Dialogue.cs`, `ZoneGame.cs`) y las
> cuadrículas de G1, G4 y B4 en `Assets/Nucleo/Data/Zones/`.

## 1. La idea

> **Cambio del 2026-12-04** (`prologo-escena.md`): el amigo baja con el gólem en el prólogo (al hombro, tras tirar su
> farol a la grieta) y **vive siempre en G1**, desde la primera llegada. Ya no hay despedida arriba ni "primera llegada
> sin él". Es un fugitivo: ha elegido al gólem frente a su pueblo y no puede volver. Lo de abajo se ha corregido.

El amigo se queda en la entrada, junto a la luz ("Yo me quedo aquí, junto a la luz", `hola`), y el gólem vuelve a él
una y otra vez. Pero **el gigante no habla**. Lo
que sube pegado a su cuerpo, lo que recuerda y lo que el amigo le pide es su manera de contar. El campamento es esa
conversación hecha objetos, y de paso es la pantalla de progreso puesta en el mundo.

Tres clases de cambio, cada una con su sitio fijo:

| Qué sube el gigante | Qué pasa en el campamento | Dónde |
|---|---|---|
| Algo de una zona curada (se le queda pegado, no se recoge) | un **tarro** se llena | repisa bajo el toldo |
| Un recuerdo | un **dibujo** colgado | cuerda del toldo |
| Lo que el amigo le pidió (se recoge a mano) | un **objeto grande y con luz** | un sitio propio para cada uno |

Reglas de tono: una frase por momento, como en el prólogo; el amigo nunca explica una mecánica; nada de lo de aquí
da poder, vida ni llaves.

## 2. Qué existe hoy (para no duplicar)

- **Primera llegada a G1 (canon del 2026-12-04):** el amigo está, recién bajado del hombro del gólem, sentado junto
  al farol que tiró a la grieta, con su mochila (E0). **Hoy el código aún hace lo de antes** (solo el farol, con
  `amigo:arriba` sin `amigo:abajo`): esa lógica se retira, ver `prologo-escena.md`, "Para programación".
- **Desde la primera vez que el gigante sale de G1** (hoy `amigo:abajo`; propuesta: `campamento:montado`): el
  campamento montado con lo que llevaba en la mochila, construido por código
  en `Friend.BuildCamp` y `BuildGlyphWork`: cajón-asiento, hoguera con halo, petate, cajón de muestras con tres tarros
  pequeños y un farol, la losa con los tres signos en tiza, dos páginas clavadas, dos piedras con signos y una hoja
  suelta.
- **Diálogo:** `amigo.json`, entradas por prioridad; condiciones `needKeys` / `lackKeys` (una llave, o `flag:ID`);
  `once`; `giveKey`. Al decir una entrada se marca la bandera `dlg:{id}`. **Todo lo de este documento se dispara con
  esas banderas y con llaves que ya existen**; lo único nuevo son las llaves de los objetos de las peticiones (§ 4).
- **No hay tienda.** La fila de la referencia dice "dibujos colgados en la tienda": hay que añadirla (§ 3.1).

Medidas: en G1 el amigo (`A`) está en x 6, el descanso (`S`) en x 9 y el altar (`K`) en x 14, suelo en la fila 15.
Las posiciones de abajo van en **metros locales al amigo** (x a la derecha, y arriba, z hacia el fondo, como en
`Friend.cs`); x de sala = 6 + x local. La vista son 15 m de alto en 360 px: **unos 24 px por metro**. Por eso los
objetos pequeños van **más grandes de lo real**: un tarro de 10 cm serían 2 px. Todo lo nuevo va detrás del carril de
juego (z ≥ 0,7): no tiene colisión ni tapa al gigante.

## 3. El campamento, etapa a etapa

### 3.1 Tabla de cambios

"Existe" = el disparador ya está en el juego de hoy. "M4" / "Ruinas" = existirá cuando se construya esa zona (las
llaves están en `puzzle-del-mundo.md` § 2).

| # | Momento | Disparador | Qué aparece | Dónde (local al amigo) | Con qué se construye |
|---|---|---|---|---|---|
| E0 | Primera llegada | sin `campamento:montado` (nuevo; sustituye a `amigo:arriba` sin `amigo:abajo`) | **El amigo**, sentado junto al farol que cayó primero, y su **mochila** en el suelo. Nada más: acaban de llegar | Farol x 0,6; mochila x −0,5, z 0,8 | Farol y amigo: ya hechos (hoy el amigo falta: quitar la rama `away` de `FriendEntity`). Mochila: la del Survival Kit si se descarga, o un saco por código como el petate |
| E1 | Primera vuelta | `campamento:montado` (hoy `amigo:abajo`; se pone al salir de G1 la primera vez) | El campamento de hoy, más: **el toldo** (lona a un agua sobre dos palos, abierta hacia la cámara), **una cuerda** entre los palos, vacía, y **la repisa** (un tablón sobre dos piedras) con **cuatro tarros vacíos** | Toldo: palos en x −4,3 y x −1,5, z 1,0, altura 2,1; la lona cae hacia atrás hasta z 2,3. Cuerda a y 1,85. Repisa: x −3,6 a −2,2, y 0,5, z 1,5. Tarros en x −3,45 / −3,08 / −2,72 / −2,35 | Toldo: **modelo nuevo** (por código, al estilo del petate y el cajón: dos palos, una lona, una cuerda), o una tienda CC0 si se prefiere (el Survival Kit que cita `prologo-escena.md` no está en el repo y no lo he abierto). Tablón y piedras: cajas y `ProcMesh.Rock` como el resto. Tarros: el tarro del cajón de muestras, a 0,28 × 0,36 m (7 × 9 px), con material de vidrio apagado |
| T1 | La Grieta curada | `dlg:brizna-grieta` (la entrada pide `LIANAS`; existe) | Tarro 1: **musgo con un brote de liana**, verde vivo | Tarro 1 | El mismo tarro con relleno emisivo verde y una hoja (una caja inclinada) asomando |
| T2 | El bosque curado | `dlg:brizna-bosque` (pide `CORAZON`; existe) | Tarro 2: **una flor ámbar** del Corazón | Tarro 2 | Relleno ámbar; la flor, de `Assets/Art/Models/KenneyNature` si hay una que sirva (no he abierto el pack) o cuatro pétalos por código |
| T3 | Los lagos curados | `dlg:brizna-lagos` (pide `AGUA`; M4) | Tarro 3: **una esquirla de cristal turquesa** | Tarro 3 | `ProcMesh.Spike` emisivo turquesa |
| T4 | Las Ruinas | por definir con las Ruinas | Tarro 4 | Tarro 4 | Por definir: no hay documento de la zona |
| D1 | Primer recuerdo | `dlg:recuerdo-1` (pide `MEMORIA_1`; existe) | Dibujo 1 colgado de la cuerda con una pinza: **una ciudad de piedra vista desde arriba, muy abajo** (el texto actual de `MEMORIA_1`) | Cuerda, x −3,75 | Papel: `GlyphArt.PaperMat` y `PaperQuad`, 0,5 × 0,62 m (12 × 15 px). **Arte nuevo:** el dibujo, a carboncillo, hecho a mano en pixel art (4 en total); a ese tamaño es una silueta, no un detalle |
| D2 | Segundo recuerdo | `dlg:recuerdo-2` (pide `MEMORIA_2`; existe) | Dibujo 2. **Contenido pendiente** (pregunta 1, § 9) | Cuerda, x −3,15 | Igual |
| D3 | Tercer recuerdo | `dlg:recuerdo-3` (pide `MEMORIA_3`; M4) | Dibujo 3: lo que cuente el recuerdo del lago; propuesta, la del mural de L6: los suyos bebiendo del manantial | Cuerda, x −2,55 | Igual |
| D4 | Cuarto recuerdo | `dlg:recuerdo-4` (pide `MEMORIA_4`; Ruinas) | Dibujo 4: por definir con el recuerdo del Último Centinela | Cuerda, x −1,95 | Igual |
| P1 | Petición 1 abierta | `dlg:pide-piedra` | **Un farolillo vacío y apagado** colgado del palo derecho del toldo | x −1,5, y 1,95, z 0,95; 0,3 × 0,4 m | El farol del cajón de muestras, más grande, con el material de luz apagado |
| P1' | Petición 1 cumplida | `dlg:trae-piedra` | El farolillo **encendido con la piedra dentro**: luz ámbar-turquesa que **late a la vez que el núcleo del gigante** cuando está en la sala, como en la tercera noche del prólogo | El mismo | La piedra que brilla y el latido sincronizado del prólogo (`PrologueStory`), reutilizados. Una luz puntual pequeña |
| P2 | Petición 2 abierta | `dlg:pide-semilla` | **Un montículo de tierra** con un cerco de piedras y un palito clavado, junto al descanso | x 4,3, z 0,7 (x de sala 10,3) | Piedras de la hoguera y una caja |
| P2' | Petición 2 cumplida | `dlg:trae-semilla` | **Un brote** de dos hojas (0,35 m), verde vivo, que se mece | El mismo | Dos hojas por código o un brote de KenneyNature; el vaivén del follaje que ya existe |
| P3 | Petición 3 abierta | `dlg:pide-agua` | El brote **mustio** (caído, apagado). El gigante lleva la **cantimplora** del amigo al hombro | El mismo; cantimplora en el hombro del gólem | **Modelo nuevo, pequeño:** cantimplora (un cilindro con correa turquesa, el color de la bufanda del amigo), anclada al hombro del gólem |
| P3' | Petición 3 cumplida | `dlg:trae-agua` | El brote pasa a **mata en flor** (0,9 m, flores ámbar como las del bosque) con **luciérnagas** alrededor. La cantimplora vuelve al cinto del amigo | El mismo | Planta de KenneyNature o por código; las luciérnagas de las salas |
| P4 | Petición 4 abierta | `dlg:pide-brujula` | **Un clavo vacío** con un cordel en el palo izquierdo del toldo | x −4,3, y 1,5, z 0,95 | Una caja y una línea |
| P4' | Petición 4 cumplida | `dlg:trae-brujula` | **La brújula** colgada del cordel; su aguja **apunta siempre al gigante** | El mismo; disco de 0,3 m | **Modelo nuevo, pequeño:** disco de latón y aguja emisiva (por código); la aguja mira a `PlayerPosition` |

### 3.2 Cómo se lee el conjunto

- **Bajo el toldo está el progreso:** cuatro tarros (zonas) y, encima, cuatro sitios en la cuerda (recuerdos). Los
  tarros vacíos se ven desde la primera vuelta: es una promesa de cuatro zonas, igual que el sello de los cuatro
  recuerdos. La cuerda no marca huecos: los dibujos van llegando.
- **Fuera del toldo están las peticiones**, cada una con su luz: el farolillo a la derecha del toldo, la mata junto al
  descanso, la brújula a la izquierda. Con todo cumplido, el campamento tiene tres luces más que el primer día.
- **El cambio se ve ocurrir:** las cosas aparecen al terminar la conversación (no al entrar en la sala), con un
  aparecer corto (0,3 s) y un sonido pequeño. El amigo las pone delante del gigante.
- **El gesto de los recuerdos:** al decir una entrada `recuerdo-N` el amigo pone la mano en el pecho del gigante (el
  parámetro `Reach` de `Friend`, el gesto de la despedida) y el núcleo se enciende un instante. Así "ve" lo que el
  gigante recordó y lo dibuja. Es propuesta (§ 8).
- **El set del título** (`Camped`, el campamento arriba en el borde) no lleva nada de esto. Con el canon del
  2026-12-04 arriba nunca hubo campamento: se recomienda que el título pase a ser el borde vacío con la luz del farol
  subiendo de la grieta (decide arte; `prologo-escena.md`). Lo nuevo se construye solo en G1, desde `FriendEntity`.

### 3.3 Fases de construcción

| Fase | Con qué zonas | Entra |
|---|---|---|
| 1 (se puede construir ya) | La Grieta y el Bosque Hundido | E1, T1, T2, D1, D2, peticiones 1 y 2 |
| 2 | Lagos (M4) | T3, D3, petición 3 |
| 3 | Ruinas | T4, D4, petición 4 |

## 4. Las peticiones

Cada objeto es **uno solo**, está en una sala que ya existe y se recoge con el botón de interactuar. Las llaves
nuevas son `PIEDRA_LUZ`, `SEMILLA`, `CANTIMPLORA`, `AGUA_LIMPIA` y `BRUJULA`.

### 4.1 La piedra que brilla (La Grieta)

- **Qué cuenta:** de los dos. En el prólogo él le llevaba piedras a la celda; ahora es el gigante quien se la lleva a él.
- **Pide:** "Las piedras que te llevaba eran de aquí. ¿Queda alguna?" (10 palabras). Desde la primera vuelta.
- **Objeto:** una piedra pequeña que brilla, la misma del prólogo. Llave `PIEDRA_LUZ`.
- **Dónde:** **G4 Galería de cristales**, en el suelo entre la pared agrietada y el descanso: **x 24, fila 11**
  (pared `k` en x 21, descanso `S` en x 27; la larva está en x 16, al otro lado de la pared). Camino crítico, sin
  llave: muchos jugadores la llevarán encima antes de que él la pida.
- **Cambia:** el farolillo se enciende y late con el núcleo (P1').
- **Al entregar:** "Esta vez me la traes tú." (6)

### 4.2 La semilla (Bosque Hundido)

- **Qué cuenta:** de él y de su mundo. Arriba ya no crece nada; es la primera vez que dice lo que se juega su gente.
- **Pide:** "Arriba ya no crece nada. Tráeme una semilla." (8). Cuando el descenso está abierto (`flag:G11:boss`).
- **Objeto:** una semilla grande, del tamaño de un puño, entre las flores del descanso. Llave `SEMILLA`.
- **Dónde:** **B4 Árbol hueco**, a la izquierda del descanso: **x 4, fila 30** (descanso `S` en x 7; la raíz acechante
  vive entre x 18 y 25, a más de 6 m). Camino crítico, lugar seguro, y B4 se pisa al menos dos veces.
- **Cambia:** la planta junto al descanso del campamento: allí porque en este mundo las flores crecen junto a la luz
  del núcleo (`bosque-hundido.md`: flores alrededor de los altares). Brote (P2').
- **Al entregar:** "La planto aquí, junto a tu luz." (7)

### 4.3 El agua (Lagos Turquesa)

- **Qué cuenta:** de él. No se mueve de la entrada, así que baja su cantimplora. Y lo que cura el mundo de abajo cura lo de arriba.
- **Pide:** "No crece. Toma mi cantimplora: agua limpia, si hay." (9). Con la semilla plantada y las Setas
  (`flag:dlg:trae-semilla` y `SETAS`: los Lagos ya se alcanzan). La entrada da la llave `CANTIMPLORA`.
- **Objeto:** agua del manantial en su cantimplora. Llave `AGUA_LIMPIA`.
- **Dónde:** **L4 Manantial**, en la boca de la fuente sobre el peñasco, **cuando ya mana** (nodo purificado, llave
  `AGUA`): aviso de interactuar "llenar". Pide `CANTIMPLORA` y `AGUA`. Sin enemigos en la sala. La vuelta al
  campamento es el atajo L3 → G10 → G2 → G1, que así tiene un motivo más.
- **Cambia:** la mata florece y llegan las luciérnagas (P3').
- **Al entregar:** "Mira qué rápido. Le gusta tu agua." (7)
- Es la única petición que **no** se puede cumplir antes de que la pida (hace falta la cantimplora). Si la petición 2
  no se hizo, esta no llega nunca: no pasa nada.

### 4.4 La brújula (vuelta a La Grieta con la Carga; es la cuarta, opcional)

- **Qué cuenta:** el día que se conocieron. Y deja una frase puesta antes del final con elección.
- **Pide:** "El día que te encontré perdí mi brújula. Donde dormías." (10). Tras vencer a la Serpiente
  (`flag:L8:boss`): se pide antes de tener la Carga, para que las raíces profundas del techo de G1, que se ven
  desde el primer minuto, tengan por fin un motivo personal.
- **Objeto:** su brújula de latón. Llave `BRUJULA`.
- **Dónde:** **G1, el escondite del techo** (`la-grieta.md` GD6: la cavidad donde el explorador encontró al gigante),
  tras las raíces profundas (`CARGA`): **x 35, fila 6**, en el suelo, antes del altar de la veta (x 37).
- **Cambia:** la brújula cuelga del toldo y su aguja sigue al gigante (P4').
- **Al entregar:** "La cuelgo aquí. Para que sepas volver." (7)
- No es "de las Ruinas": esa zona no tiene documento y no se puede colocar un objeto en una sala que no existe. Usa el
  poder de las Ruinas para volver a casa. Si se prefiere un objeto en las Ruinas, se decide al diseñarlas (§ 9).

## 5. Reglas

1. **De una en una, por zona alcanzada.** Cada petición se abre cuando su zona ya se puede pisar (condiciones del
   § 4). No hay tope: si el jugador las deja, pueden quedar varias abiertas. Nunca caducan.
2. **Los objetos están en el mundo desde el principio** (menos el agua, que pide la cantimplora). Quien recoge la
   piedra o la semilla antes de que se la pidan, la entrega igual: las frases de entrega se entienden solas, y la de
   pedir ya no se dice (`lackKeys`).
3. **Cómo se sabe que hay algo que recoger** (sin registro de misiones):
   - **En el mundo:** sobre el objeto hay **un corro de 3–5 luciérnagas** y el objeto tiene un brillo propio. En una
     sala corrupta todo está quieto: luz que se mueve en un punto se lee de lejos. Aviso de interactuar "coger".
     Recogerlo: un sonido pequeño, sin texto en pantalla ni panel.
   - **Encima del gigante:** lo recogido se ve **en su hombro** hasta que lo entrega (un punto de luz; la cantimplora,
     con su correa turquesa). Es la única "lista" que hay.
   - **En el campamento:** una petición abierta deja **su sitio vacío a la vista** (farolillo apagado, montículo sin
     brote, brote mustio, clavo vacío).
   - **El amigo:** cuando tiene algo nuevo que decir, al acercarse el gigante **se levanta y saluda con la mano** (el
     gesto de mano abierta que ya tiene). Si no tiene nada nuevo, solo se levanta.
4. **Si el jugador las ignora:** no se cierra nada. Ninguna petición da llave, veta, fragmento, vida ni cambia el
   final. Los tarros y los dibujos tampoco: si no se habla con el amigo, no aparecen, y ya está.
5. **Morir** no quita lo recogido (decisión: morir no tiene consecuencia).
6. **Ritmo de las conversaciones.** En la primera vuelta se pueden juntar el saludo, la inscripción, el recuerdo 1,
   el musgo y la primera petición: cinco conversaciones seguidas en un juego callado. Propuesta: **como mucho dos
   entradas "de campamento" por visita a G1** (recuerdos, tarros y peticiones nuevas); las demás esperan a la
   siguiente. No cuentan ni esperan nunca: `hola`, `inscripcion` y las entregas `trae-*`. Pide un cambio pequeño en
   `DialogueDef.Pick` (§ 6.3).

Casos límite:

- **Entrega sin petición** (regla 2): el sitio aparece ya lleno (farolillo encendido, brote), sin pasar por el vacío.
- **Varias cosas a la vez:** cada pulsación de "hablar" dice una entrada, en el orden del § 6.2: primero lo que traes
  en la mano, luego recuerdos, luego tarros, luego lo que pide.
- **Partidas guardadas antes de esto:** las entradas son `once` y dependen de llaves que la partida ya tiene, así que
  se dirán en las siguientes visitas, dos por visita.
- **La cantimplora llena** sigue al hombro hasta la entrega; `AGUA_LIMPIA` no se puede coger dos veces.

## 6. Líneas nuevas

Voz: la de `amigo.json` (tuteo, frases llanas, alguna pregunta que el gigante no contesta), pero más cortas: como
mucho 10 palabras. Nombre en la caja: ninguno hasta que se presenta; desde entonces, "Orin" (§ 6.4).

### 6.1 Tabla

| Clave | Cuándo se dice | Texto | Palabras |
|---|---|---|---|
| `trae-piedra` | lleva `PIEDRA_LUZ` | Esta vez me la traes tú. | 6 |
| `trae-semilla` | lleva `SEMILLA` | La planto aquí, junto a tu luz. | 7 |
| `trae-agua` | lleva `AGUA_LIMPIA` | Mira qué rápido. Le gusta tu agua. | 7 |
| `trae-brujula` | lleva `BRUJULA` | La cuelgo aquí. Para que sepas volver. | 7 |
| `recuerdo-1` | tiene `MEMORIA_1` | Te brilla distinto el pecho. ¿Has recordado algo? | 8 |
| `recuerdo-2` | tiene `MEMORIA_2` | Otro. Déjame verlo... Lo cuelgo con el primero. | 8 |
| `recuerdo-3` | tiene `MEMORIA_3` | Cada vez te pareces más a ti. | 7 |
| `recuerdo-4` | tiene `MEMORIA_4` | Ya está entero. Ya sabes quién eres. | 7 |
| `brizna-grieta` | tiene `LIANAS` | Traes musgo en el hombro. Me lo quedo. | 8 |
| `brizna-bosque` | tiene `CORAZON` | Tienes una flor en la espalda. No te muevas. | 9 |
| `brizna-lagos` | tiene `AGUA` | Llevas cristal entre las grietas. Qué azul. | 7 |
| `pide-piedra` | tras `hola`; no lleva `PIEDRA_LUZ` | Las piedras que te llevaba eran de aquí. ¿Queda alguna? | 10 |
| `pide-semilla` | `flag:G11:boss`; no lleva `SEMILLA` | Arriba ya no crece nada. Tráeme una semilla. | 8 |
| `pide-agua` | `flag:dlg:trae-semilla` y `SETAS`; da `CANTIMPLORA` | No crece. Toma mi cantimplora: agua limpia, si hay. | 9 |
| `pide-brujula` | `flag:L8:boss`; no lleva `BRUJULA` | El día que te encontré perdí mi brújula. Donde dormías. | 10 |

Todas son `once`.

### 6.2 Entradas para `Assets/Nucleo/Data/Dialogue/amigo.json` (propuesta; el archivo no se ha tocado)

Formato de hoy, sin campos nuevos. **Van, en este orden, entre `inscripcion` y `pista-altar`**: el orden del archivo
es la prioridad, y así `hola` e `inscripcion` siguen delante y las pistas de hoy detrás.

```json
    {
      "id": "trae-piedra",
      "once": true,
      "needKeys": ["PIEDRA_LUZ"],
      "lines": ["Esta vez me la traes tú."]
    },
    {
      "id": "trae-semilla",
      "once": true,
      "needKeys": ["SEMILLA"],
      "lines": ["La planto aquí, junto a tu luz."]
    },
    {
      "id": "trae-agua",
      "once": true,
      "needKeys": ["AGUA_LIMPIA"],
      "lines": ["Mira qué rápido. Le gusta tu agua."]
    },
    {
      "id": "trae-brujula",
      "once": true,
      "needKeys": ["BRUJULA"],
      "lines": ["La cuelgo aquí. Para que sepas volver."]
    },
    {
      "id": "recuerdo-1",
      "once": true,
      "needKeys": ["MEMORIA_1"],
      "lines": ["Te brilla distinto el pecho. ¿Has recordado algo?"]
    },
    {
      "id": "recuerdo-2",
      "once": true,
      "needKeys": ["MEMORIA_2"],
      "lines": ["Otro. Déjame verlo... Lo cuelgo con el primero."]
    },
    {
      "id": "recuerdo-3",
      "once": true,
      "needKeys": ["MEMORIA_3"],
      "lines": ["Cada vez te pareces más a ti."]
    },
    {
      "id": "recuerdo-4",
      "once": true,
      "needKeys": ["MEMORIA_4"],
      "lines": ["Ya está entero. Ya sabes quién eres."]
    },
    {
      "id": "brizna-grieta",
      "once": true,
      "needKeys": ["LIANAS"],
      "lines": ["Traes musgo en el hombro. Me lo quedo."]
    },
    {
      "id": "brizna-bosque",
      "once": true,
      "needKeys": ["CORAZON"],
      "lines": ["Tienes una flor en la espalda. No te muevas."]
    },
    {
      "id": "brizna-lagos",
      "once": true,
      "needKeys": ["AGUA"],
      "lines": ["Llevas cristal entre las grietas. Qué azul."]
    },
    {
      "id": "pide-piedra",
      "once": true,
      "needKeys": ["flag:dlg:hola"],
      "lackKeys": ["PIEDRA_LUZ"],
      "lines": ["Las piedras que te llevaba eran de aquí. ¿Queda alguna?"]
    },
    {
      "id": "pide-semilla",
      "once": true,
      "needKeys": ["flag:G11:boss"],
      "lackKeys": ["SEMILLA"],
      "lines": ["Arriba ya no crece nada. Tráeme una semilla."]
    },
    {
      "id": "pide-agua",
      "once": true,
      "needKeys": ["flag:dlg:trae-semilla", "SETAS"],
      "giveKey": "CANTIMPLORA",
      "lines": ["No crece. Toma mi cantimplora: agua limpia, si hay."]
    },
    {
      "id": "pide-brujula",
      "once": true,
      "needKeys": ["flag:L8:boss"],
      "lackKeys": ["BRUJULA"],
      "lines": ["El día que te encontré perdí mi brújula. Donde dormías."]
    },
```

Las entradas de la fase 2 y 3 (`trae-agua`, `trae-brujula`, `recuerdo-3`, `recuerdo-4`, `brizna-lagos`, `pide-agua`,
`pide-brujula`) se pueden añadir ya: sus llaves no existen todavía, así que no se dicen. `MEMORIA_3`, `MEMORIA_4`,
`AGUA` y `L8:boss` son los nombres de `puzzle-del-mundo.md` y de la convención `{sala}:boss`; confirmarlos al
construir M4.

### 6.3 Lo que pide a quien lo construya (resumen)

1. **Un recogible pequeño** (entidad nueva): celda, llave que da, aspecto, corro de luciérnagas, aviso "coger", sin
   texto. Hoy solo dan llaves los altares (`gifts`) y los nodos; un altar es demasiado para una semilla. En los datos
   de sala: G4 (24, 11) `PIEDRA_LUZ`; B4 (4, 30) `SEMILLA`; G1 (35, 6) `BRUJULA`; L4, la boca de la fuente,
   `AGUA_LIMPIA` con condición `CANTIMPLORA` + `AGUA`. Pasar el lint de salas tras colocarlos.
2. **El campamento lee banderas** (`dlg:*` de la tabla 3.1) al construirse y **se refresca al acabar una
   conversación**. Solo en G1, no en el set del título.
3. **Lo que lleva encima el gigante:** una llave de objeto en mano y su `dlg:trae-*` sin decir → punto de luz o
   cantimplora en el hombro.
4. **`pide-agua` da una llave que no es un poder:** hoy eso muestra el nombre de la llave en pantalla
   (`ZoneGame.UpdateDialogue`, rama `Say`). Aquí no debe salir texto.
5. **Saludo:** si `Pick` devolvería una entrada `once` aún no dicha, el amigo saluda al levantarse.
6. **Ritmo (regla 6):** un campo opcional en la entrada (por ejemplo `"paced": true`, por defecto `false`) en las
   `recuerdo-*`, `brizna-*` y `pide-*`, y un contador por visita a G1 en `Pick`. Es una ampliación del formato: por
   eso no está en el JSON de arriba. Decide programación.
7. **Gesto de la mano en el pecho** (`Reach`) durante las `recuerdo-*`.
8. Colores de tarros, lona y flores: entrada para dirección de arte (`design/arte/`), que decide. Capturas a zoom real
   para comprobar que tarros y dibujos se leen a 24 px/m: **no lo he podido comprobar**, este pase es solo de diseño.

### 6.4 Orin y Musgo (decisión del desarrollador, 2026-12-06)

- **El amigo se llama Orin.** Hasta que se presenta, sus líneas no llevan nombre en la caja (ni "Tu amigo": nada).
- **Se presenta en el campamento** la primera vez que el gólem vuelve a G1 *después* de una visita en la que ya dijo
  `hola` (normalmente la segunda visita; la tercera si en la primera no se habló con él). Al entrar en G1 con
  `dlg:hola` dicho se pone `orin:volvio`; la entrada `presentacion` de `amigo.json` (la primera de la lista, `once`,
  `paced`) pide esa bandera y, al decirse, pone `orin:presentado` (campo `setFlag`). Las dos se guardan con la
  partida. Código: `Orin` en `Assets/Nucleo/Scripts/Gameplay/Dialogue.cs`; pruebas: `OrinTests`.
  - "Ah, por cierto… nunca te lo dije. Me llamo Orin." / "Oh, by the way… I never told you. I'm Orin."
  - "¿Y tú? … Ya, no hablas." / "And you? … Right, you don't talk."
  - "Con ese musgo en la cabeza… te llamaré Musgo." / "With that moss on your head… I'll call you Moss."
- **Desde entonces la caja dice "Orin"** en el campamento y en los finales (`final.speaker`). El prólogo es anterior:
  sin nombre. Si una partida llega al final sin haberle oído presentarse, el final tampoco lleva nombre.
- **El gólem es Musgo (Moss en inglés)**, por el musgo de la cabeza. No sale en la interfaz; Orin lo usa a veces, solo
  en líneas que suenan después de la presentación: `recuerdo-1`, `tras-guardian`, `brizna-hornos`, `peticiones-todas`.
- Logros y textos del inventario que hablan del taller, los núcleos, el ámbar o la brújula usan "Orin"; los objetos que
  se pueden coger antes de que se presente (`INSCRIPCION`, `PIEDRA_LUZ`) y los recuerdos siguen diciendo "tu amigo" /
  "el amigo".

## 7. Presupuesto de palabras

| Bloque | Líneas | Palabras |
|---|---|---|
| Peticiones (4 de pedir + 4 de entregar) | 8 | 64 |
| Recuerdos | 4 | 30 |
| Tarros (3 escritos) | 3 | 24 |
| **Total nuevo** | **15** | **118** |
| Reserva: tarro de las Ruinas | 1 | ≤ 9 |

Fase 1 (lo que se puede construir ya): 8 líneas, 64 palabras. Referencia: el prólogo son 13 líneas y 57 palabras; el
`amigo.json` de hoy, 20 líneas. Ninguna línea nueva pasa de 10 palabras.

## 8. Qué decidió el desarrollador y qué es propuesta

**Decidido por el desarrollador:**

- El campamento cambia con lo que subes; 3–4 peticiones pequeñas, algo de cada zona.
- Sin moneda, sin tienda, sin tablón de encargos; morir no tiene consecuencia.
- ~~El amigo no baja ni es jugable; no está en G1 la primera vez (solo su farol) y su campamento aparece después.~~
  **Sustituido el 2026-12-04:** el amigo baja con el gólem en el prólogo y vive siempre en G1 (nunca en otras zonas);
  está desde la primera llegada (E0) y monta el campamento al salir el gólem por primera vez (E1). Sigue sin ser jugable.
- Casi sin texto; solo habla el amigo; tono callado y cálido.
- De la referencia que aprobó: recuerdos como dibujos colgados, un tarro con algo de cada zona curada, las piedras del
  prólogo que vuelven como luz, ningún "trae 10".

**Propuesta mía (todo lo demás), en especial:**

- **Dato nuevo de mundo:** las piedras que brillan del prólogo salían de La Grieta. No contradice nada escrito (nadie
  dice de dónde eran), pero es canon nuevo (pregunta 2).
- **Dato nuevo de mundo:** el amigo "ve" los recuerdos poniendo la mano en el pecho del gigante. Se apoya en el gesto
  de la despedida y en "Brillan como tú".
- Los tarros se llenan con lo que el gigante trae pegado (sin recoger nada); "zona curada" = Raíz madre (`LIANAS`),
  Corazón (`CORAZON`), Manantial (`AGUA`), el mismo criterio que la música por zona y el viaje rápido.
- Los cuatro objetos, sus salas y celdas; la cadena semilla → agua → flor; la brújula en el escondite de G1.
- El toldo (hace falta: hoy no hay tienda) y la distribución; las cuatro señales diegéticas; la regla de dos por visita.
- Todas las líneas.

**Alcance que añade** (para producción): una entidad recogible, cuatro dibujos en pixel art, tres modelos pequeños
(toldo, cantimplora, brújula), el refresco del campamento, el objeto al hombro y la regla de ritmo. La fase 1 cabe sin
los dos últimos modelos.

**Fuera de este documento:** el cuaderno de criaturas purificadas (otra fila de la referencia, no decidida). El toldo
deja sitio en la losa para él.

**Visto al leer, sin tocar:** `tras-bosque` en `amigo.json` pide `FUERZA` y no es `once`, así que en cuanto se cumple
tapa para siempre a `defecto`; y habla de "paredes con vetas ámbar", de un orden de poderes anterior. Conviene
revisarla cuando se toque el archivo.

## 9. Decisiones del desarrollador (2026-12-03)

1. **El segundo recuerdo (B8) enseña al amigo de niño**, dormido sobre el brazo de piedra del gólem. El dibujo 2 del
   campamento es ese. Los documentos que hablen de "recuerdos del pueblo del gigante" para MEMORIA_2 se corrigen.
2. **Las piedras que brillan del prólogo salían de La Grieta.** Es canon: sostiene la primera petición.
3. **Cuatro peticiones, con la brújula.**

Con esto el documento deja de ser propuesta en esos tres puntos; el resto sigue marcado como propuesta en § 8.

## 9 bis. Las preguntas tal como se plantearon (registro)

1. **¿Qué enseña el segundo recuerdo?** El juego dice hoy "el amigo, pequeño, dormido sobre tu brazo de piedra"
   (`ZoneGame.KeyNames`), y el diseño de B8 habla de un mural "del pueblo del gigante y el bosque cuando estaba vivo";
   `concepto.md` dice que los recuerdos devuelven la memoria de su pueblo. De eso depende el dibujo 2. Si es el amigo
   dormido, el dibujo es él dibujándose a sí mismo visto por el gigante, y la línea podría cambiar.
2. **¿Vale que las piedras que brillan salgan de La Grieta?** Es lo que sostiene la primera petición y su frase.
3. **¿Tres o cuatro?** La cuarta (la brújula, con "Para que sepas volver") es tardía, vuelve a G1 y prepara el final
   con elección. Sin ella quedan tres, una por zona construida o especificada. ¿La dejamos, la quitamos o prefieres
   esperar a diseñar las Ruinas para poner allí la cuarta?

## 10. Estado de la implementación (2026-12-03, fase 1, rama `campamento`)

| Paso | Estado | Notas |
|---|---|---|
| 1. Lógica pura + tests EditMode | **Hecho** (commit `7f45b7a`) | `Camp.cs`, ritmo en `Dialogue.cs` (`paced`, `maxPacedPerVisit` = 2), `CampTests.cs`. Entradas del § 6.2 en `amigo.json`; **`pide-agua` se dejó fuera** (sus condiciones, semilla entregada + `SETAS`, ya se cumplen hoy y daría la cantimplora sin Lagos). `tras-bosque` ahora es `once` (su texto no se tocó). 287 tests en verde con main fusionado (2026-12-03) |
| 2. Recogible, llaves, luciérnagas, salas, hombro | **Hecho y visto en captura** | `PickupEntity`/`CampKit.cs`, `pickups` en los datos de sala. `PIEDRA_LUZ` en G4 **x 36, fila 11, pasadas las espinas del descanso**: en x 22 quedaba dentro del pie del tronco agrietado, en x 29 la tapa la cuna del descanso y en x 30 el borde del lecho de espinas. `SEMILLA` en B4 x 4, fila 30. Piedra de corazón en la cámara tras las espinas de G4 (altar x 41, fila 19). El aviso "Pulsa E para coger" sale en las dos. **Sin probar jugando**: pulsar coger y llevarla hasta el amigo (lo cubren los tests de reglas, no una partida) |
| 3. Set del campamento por etapas | **Hecho; visto en parte** | `CampSet.cs` + `campamento.json`. Los dibujos se rehicieron: hoja de 16x20 px, papel claro plano y línea de 1 px (rellenos, a zoom real eran manchas). Visto en captura: toldo, cuerda, repisa con tarros, dos dibujos legibles, farolillo, brote. Sin ver: latido del farolillo, aparición animada, saludo, mano en el pecho (son movimiento; una captura no los enseña) |
| 4. Evidencia | **Hecho** | `production/qa/evidence/campamento/` (e2, e4, g4-piedra, b4-semilla rehechas el 2026-12-03 con `-nucleoNewGame -nucleoFeet`; e0, e1, e3 y g4-al-hombro son las de antes de rehacer los dibujos) |
| 5. `tools/qa/pase.sh` | Ver `production/qa/README.md` | |

Necesitan modelo propio (hoy son apaños con piezas CC0 del repo): **toldo** (lona = `planks` con material de tela; cuerda = `planks` fina), **semilla** (un guijarro estirado), brazo del farolillo. Sonidos: se reutiliza `altar_pickup` para coger y para aparecer.

### 10.1 Fases 2 y 3 (2026-12-04, rama `campamento-2`)

| Paso | Estado | Notas |
|---|---|---|
| Reglas + tests EditMode | **Hecho** (676 tests en verde, 2026-12-04) | `Camp.cs`: una petición puede **prestar** una llave (`lent`: `CANTIMPLORA`) y **ocupar el sitio** de otra (`site`: el agua crece en el sitio de la semilla). `Camp.CarriedKey` (al hombro: la cantimplora vacía, luego llena), `Camp.LentAway` (en el cinto del amigo o no), `Camp.SiteLook` (qué se ve en cada sitio). `CampTests.cs`: cadena del agua, sin semilla no hay agua, la fuente solo llena con cantimplora y manando y una sola vez, la brújula entregada sin pedir, el tarro de las Ruinas, frases de ≤ 10 palabras, todo lo del campamento se puede decir con lo que da el mundo |
| Diálogo | **Hecho** | `amigo.json`: entra `pide-agua` (semilla entregada + `SETAS`, da `CANTIMPLORA`, sin texto en pantalla: `silentKeys`) y **`brizna-ruinas`** (nueva, § 7 "reserva"): "Traes polvo de piedra tallada. ¿Es de tu casa?" (8). Inglés en `en.json` (`dlg.amigo.*`); `hud.verb.llenar` en los dos idiomas |
| Recogible del agua | **Hecho** | L4, **x 25, fila 14**, en el peñasco a la derecha del manantial (`salas_lagos.py`; `pickups` admite ahora `verb`): pide `CANTIMPLORA` y `AGUA`; aviso "Pulsa E para llenar". Lint de salas de Lagos sin problemas |
| Set del campamento | **Hecho** | `campamento.json`: tarro 3 (vidrio turquesa con una esquirla de cristal), tarro 4 (vidrio hueso con una piedra tallada pálida, brillo ámbar tenue), dibujos 3 (`manantial`) y 4 (`centinela`) en `CampArt`; la cuerda se reparte en cuatro (x −3,92 / −3,22 / −2,52 / −1,86); la brújula cuelga por fuera del palo izquierdo (x −4,5), para no taparla con el dibujo 1; P3 brote mustio (`agua:open`), P3' mata en flor con flores ámbar y luciérnagas de sala (`agua:done`, `fireflies` en el look); cantimplora colgada del hombro a la espalda con correa turquesa (vacía / llena con brillo turquesa) y en el cinto del amigo (`belt`, en sus caderas); P4 clavo y cordel (`brujula:open`), P4' brújula (guijarro de Kenney aplanado en disco de latón con brillo; la rueda del carro no se veía) con aguja turquesa que sigue al gigante (`CampAim`). Todo con piezas CC0 del repo y la paleta del kit |
| Evidencia | **Hecho** | `production/qa/evidence/campamento-2/` (1920x1080, zoom real; `-nucleoNewGame -nucleoRoom -nucleoFeet -nucleoKeys -nucleoFlags`): f2a petición del agua abierta (brote mustio, cantimplora vacía colgada a la espalda del gólem: se lee la correa turquesa), f2b-f2c L4 con la cantimplora y el agua del manantial con luciérnagas, aviso "Pulsa E para llenar", f2d agua entregada (mata en flor ámbar, tarro 3, dibujo 3), f3a petición de la brújula (clavo vacío: casi no se ve, es a propósito un hueco), f3b brújula en el escondite de G1 (se ve el disco ámbar entre la hierba), f3c fase 3 completa (cuatro tarros, cuatro dibujos, brújula a la izquierda del palo con la aguja hacia el gólem). G1 está hoy mucho más oscuro que en las capturas de la fase 1: lo pequeño (clavo, cantimplora en el cinto del amigo) apenas se distingue; L4 sale con niebla morada |

**Decidido por recomendación 2026-12-04:**

- **Tarro 4 (T4):** se llena tras vencer al Último Centinela (`flag:R9:boss`, la "zona curada" de las Ruinas, que no tienen nodo con poder) y guarda **una piedra tallada** de la ciudad del gigante. Línea `brizna-ruinas` (arriba).
- **Dibujo 4 (D4):** el Último Centinela de guardia, con lanza y escudo, visera encendida (el texto de `MEMORIA_4` en `mapa-progreso.json`). **Dibujo 3 (D3):** la propuesta del § 3.1: los suyos, con el núcleo encendido, bebiendo del manantial.
- **Recompensa:** el cambio del campamento (la mata en flor con luciérnagas, la brújula que sigue al gigante) y, por la decisión de economía (`economia-y-mejoras.md` § 13.11: cada petición añade objetos al taller), una veta nueva en el taller del amigo por cada entrega: **Agua del manantial** (purificación: radio ×1,1, +0,25 de núcleo a carga completa; 180 de ámbar, tras `trae-agua`) y **Rumbo** (movimiento: velocidad ×1,08, coyote ×1,3; 200 de ámbar, tras `trae-brujula`). Solo datos (`vetas.json`, `tienda.json`, icono en `ui-sprites.txt`, textos es/en) y apuntadas en `vetas.md` § 3.5.
- **La cantimplora no entra en el inventario:** se ve al hombro (regla 3) y vuelve al cinto del amigo; `AGUA_LIMPIA` tampoco.
- **El agua ocupa el sitio de la semilla:** una sola planta (montículo → brote → brote mustio → mata en flor), no dos.
- **`pide-agua` con solo semilla entregada + `SETAS`**, como dice el § 4.3: los Lagos ya están construidos y se alcanzan con las Setas.
- **Brújula del mundo** (`item:BRUJULA`, en el escondite de G1): disco de latón con su aguja, brillo ámbar; faltaba su aspecto.

Necesitan modelo propio (apaños con piezas CC0 del repo): **cantimplora** (`lab-flask` en cuero con correa = `planks` turquesa), **brújula** (`Pebble_Round_1` aplanado), clavo y aguja (`planks`). Sin probar jugando: llenar la cantimplora y subirla hasta el amigo, el giro de la aguja en movimiento y el aparecer de la mata (lo cubren los tests de reglas y las capturas quietas).

**Pendiente (fases 2 y 3):** pase completo (`tools/qa/pase.sh`, lo lanza la sesión principal); probar jugando la cadena del agua y el giro de la aguja; modelos propios de cantimplora y brújula; si L4 con AGUA debería perder la niebla morada.

**Luz del campamento (2026-12-04, rama `luz-g1`):** G1 sigue tan oscuro como la Grieta (decisión del desarrollador), pero
el campamento tiene ya su propia luz: el fuego del amigo levanta la exposición en un charco cálido escalonado alrededor
del campamento y da un borde de luz ámbar a lo pequeño (`light` en `campamento.json`; `design/arte/luz-zonas.md`, "Luz
local"). La cantimplora del cinto se movió al lado de la cámara y brilla un poco. Capturas antes y después de las cinco
fases en `production/qa/evidence/luz-g1/`. El clavo vacío sigue siendo una marca pequeña (ahora ámbar), a propósito.

**Dibujos que se juntaban (2026-12-04, rama `dibujos-y-piloto`):** con tres o cuatro dibujos colgados la cuerda se leía
como dos: las hojas de 16 px de ancho con centros a 0,7 m (16,8 px) se tocaban y la inclinación alterna las juntaba aún
más. La lógica estaba bien (`recuerdo-3` colgaba el tercero). Las hojas pasan a **14x20 px** (los dibujos pierden las
columnas vacías de los bordes; el manantial se redibujó a 14), con centros a 16 px (x −3,825 / −3,158 / −2,492 / −1,825)
e inclinación en abanico (−2, −1, 1, 2), que deja al menos 1,5 px de cuerda entre hojas y las cuatro entre los palos.
`CampTests`: qué dibujo cuelga cada `recuerdo-N` y que las hojas no se tocan ni pasan de los palos. Capturas antes y
después en `production/qa/evidence/dibujos/`.

### 10.2 E0 y la bandera única (2026-12-04, rama `prologo-vinetas`)

| Paso | Estado | Notas |
|---|---|---|
| Bandera | **Hecho** | `campamento:montado` (`Camp.SetUpFlag`) sustituye a `amigo:arriba` / `amigo:abajo`: se pone la primera vez que el gólem sale de G1 (`Camp.OnRoomEntered`); las partidas viejas se migran al cargar (`Camp.Migrate`; tests en `CampTests.cs`) |
| E0 | **Hecho y visto en captura** | El amigo está siempre en G1. En E0: el farol que tiró por la grieta, encendido, en x local 0,6; la mochila a la izquierda; sentado en una piedra aunque el gólem esté cerca (`FriendEntity.BuildE0`). Captura `production/qa/evidence/prologo-vinetas/g1d.png` |
| Llegada | **Hecho** | La primera vez llega al hombro del gólem, se baja (0,5 s), anda a 2,4 m/s hasta el farol y se sienta (`g1a.png`) |
