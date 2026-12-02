# Prólogo: la escena (guion plano a plano)

> 2026-12-02. Autor: dirección narrativa. Aplica la decisión del desarrollador "Prólogo contado, no jugado"
> (`design/concepto.md`). Sustituye como guion a `design/narrativa/prologo-guion-grafico.md` (prólogo jugable; queda
> como historia de la idea) y al guion por salas de `Assets/Nucleo/Data/prologo.json` (`scenes`).
> Sets: `tools/design/salas_pueblo.py` (P1 36×13, P2 78×16, P3 40×16; 1 casilla = 1 m, fila 0 arriba). Arte:
> `design/arte/pueblo.md`. Actores existentes: el gigante (`GiantController`, incluido `Rest()`), el amigo (`Friend`:
> andar, agacharse, sentarse, gesto por línea, campamento), los guardias (`Prologue.cs`, Knight de Quaternius) y los
> barrotes de la celda (`Open()`).

## Reglas de la escena

- **Tono:** callado y cálido. El gigante nunca habla. El amigo dice una frase por momento. Sin narrador ni carteles
  ("Noche 2" no existe): el tiempo pasa con fundidos y con la luz de la ventana.
- **Sin juego:** el jugador no controla nada. Los guardias no tienen cono ni pillan; los carros son decorado. El
  gigante y el amigo se mueven por puntos (x de la sala) a sus velocidades normales (amigo 2,4 m/s, gigante andando).
- **Texto:** caja de diálogo de `PixelUi`, nombre "Tu amigo" (como `amigo.json`), avance automático sin pulsar
  (propuesta: 1,2 s + 0,07 s por carácter), `Utter("friend")` al empezar cada línea, música agachada como siempre.
  Total en pantalla: 13 líneas, 57 palabras.
- **Luz:** P1 de noche (las tres noches) y al atardecer (plano 5); P2 al atardecer, cálido y bajo; P3 en la hora azul
  que cae a noche (la misma hora que el set del título: la escena termina donde empieza el título).
- **Música:** `prologue_theme` de principio a fin (el motivo solo y lento); se agacha en el plano 8 y resuelve en el 11.
- **Duración:** ~2 min 3 s.

Columna **Falta**: lo que no existe hoy. Sin marca = ya existe.

## A · Las tres noches (P1, ~54 s)

### 0 · Negro (3 s)
- Negro. `prologue_theme` entra con fundido de 3 s. Sin texto.

### 1 · El encadenado (P1, x 1–13, 5 s)
- **Cámara:** fija, centrada en x 6, encuadre de la celda con la ventana.
- **Acción:** el gigante acurrucado en `Rest()` en x 3, encadenado a la pared; el haz de luna cae sobre él. Solo late
  su núcleo. Polvo en el haz.
- **Texto:** —
- **Sonido:** `prologue_theme`.
- **Falta:** haz de luna sobre la celda y polvo flotando (`pueblo.md` bloque F, punto 23).

### 2 · Primera noche: la piedra (P1, pan x 30 → x 12, 11 s)
- **Cámara:** paneo lento de x 30 a x 12 (5 s) siguiendo al amigo; luego fija en x 10.
- **Acción:** se abre la puerta (x 31, fila 8); entra el amigo con un farol, baja la tarima, llega a los barrotes
  (x 12), se agacha y desliza por el suelo, entre los barrotes, **una piedra pequeña que brilla**. Se sienta en x 13.
  Al llegar la piedra, el núcleo del gigante sube un escalón de brillo, un instante.
- **Texto:** Tu amigo: "Hola. Te he traído esto."
- **Sonido:** puerta, pasos del amigo, la piedra rodando; `voice_friend`.
- **Falta:** la piedra que brilla (prop + luz pequeña ámbar-turquesa, por código); el farol en la mano del amigo; la
  puerta que se abre (o fundido de luz en el marco); sentarse sin campamento (hoy el `Friend` solo se sienta con
  hoguera); sonido de puerta y de piedra rodando (sintetizar).

### 3 · Segunda noche (P1, x 1–16, 10 s)
- **Cámara:** fundido a negro 0,8 s; fija en x 8.
- **Acción:** la luna está en otro sitio de la ventana. Dos piedras junto al gigante. El amigo sentado de espaldas a
  los barrotes, más cerca. El gigante levanta la cabeza y se vuelve hacia él (sale del `Rest()` a medias, sentado).
- **Texto:** "Dicen que eres peligroso." / "Nunca te has resistido."
- **Sonido:** `voice_friend` ×2.
- **Falta:** luna con posición por noche en la ventana; pose "sentado y alerta" del gigante (entre `Rest()` y de pie).

### 4 · Tercera noche: el giro (P1, empuje lento x 4–14, 12 s)
- **Cámara:** fundido 0,8 s; empuje lento de plano general a medio sobre x 9.
- **Acción:** tres piedras. Su brillo late **a la vez** que el núcleo del gigante. El amigo mira las piedras, luego
  la puerta; se levanta.
- **Texto:** "Brillan como tú." / "Tu sangre cura la corrupción." / "Mañana vienen a por ti."
- **Sonido:** `voice_friend` ×3; al levantarse, el latido de la música se queda solo.
- **Falta:** latido sincronizado piedras-núcleo.

### 5 · Atardecer: libre (P1, fija x 1–34 y paneo a x 29, 13 s)
- **Cámara:** fundido 1 s; plano fijo de todo el laboratorio (x 17); al final, paneo hasta x 29.
- **Acción:** la ventana es naranja (atardecer). El amigo entra corriendo sin farol, los barrotes suben (`Open()`), se
  agacha en el grillete; las cadenas caen. El gigante se pone de pie (despertar de `Rest()`). Logro LIBRE, discreto.
  El amigo sale hacia la puerta; el gigante le sigue y salta la tarima.
- **Texto:** "Te llevaré a donde te encontré."
- **Sonido:** barrotes (`gate_open` a 0,5 si encaja; si no, sintetizar), cadenas que caen, `step_stone`, `jump`,
  `land`, `voice_friend`.
- **Falta:** luz de atardecer en la ventana de P1; cadenas que se sueltan y caen; sonido de cadenas.

## B · La huida al atardecer (P2, ~35 s)

Sin conos ni carros que empujar. Los vecinos y los guardias reaccionan al paso del gigante; nadie le corta el paso.

### 6 · Calle del laboratorio (P2, x 0–30, cámara que sigue, 12 s)
- **Cámara:** sigue al gigante en x (como en juego), sin adelantarse.
- **Acción:** el amigo va 4–6 m por delante. En x ~18 una vecina recoge ropa o un cesto en su puerta: ve al gigante,
  suelta el cesto, entra; la puerta se cierra y se cierran las contraventanas; al momento se enciende la ventana. El
  guardia 1 (x 24) se vuelve, levanta el farol, retrocede hasta la pared (x 27) y les deja pasar.
- **Texto:** —
- **Sonido:** `step_stone`, `guard_step`, `guard_alert` (bajo, 0,6); portazo.
- **Falta:** **vecinos** (modelo CC0 animado: andar, correr, gesto de susto; un Quaternius de la misma familia que el
  guardia); cesto que cae; puertas y contraventanas que se cierran; ventanas que se encienden por guion; luz de
  atardecer de P2; lecho de ambiente del pueblo al atardecer (viento, pájaros, campanas lejanas) y portazo (sintetizar).

### 7 · Terraza del mercado (P2, x 31–52, cámara que sigue, 10 s)
- **Cámara:** sigue al gigante.
- **Acción:** el gigante sube el escalón de 2 m (x 30–31). Dos o tres vecinos en los puestos se van deprisa por los
  callejones; el gato salta del muro y se va por el tejado. El guardia 2 (x 46) grita y se queda quieto. En el
  campanario empieza a sonar la campana.
- **Texto:** "¡No pares!"
- **Sonido:** `jump`, `land`, `guard_alert`, campana, `voice_friend`.
- **Falta:** vecinos (ver plano 6); gato (`pueblo.md` bloque E); campana que oscila y su sonido (sintetizar).

### 8 · La puerta (P2, fija en x 66, 13 s)
- **Cámara:** fija, plano general del arco (x 55–77).
- **Acción:** el amigo cruza bajo el arco y se para en x 72. Los guardias 1 y 2 llegan por detrás, a ~6 m; el
  centinela del arco (x 67) apunta el farol hacia abajo. El gigante se para, se vuelve hacia ellos y se queda quieto;
  su núcleo brilla más. Los guardias se paran, bajan los faroles y retroceden un paso. Nadie ataca. El gigante se da la
  vuelta y los dos salen por la derecha.
- **Texto:** "Vamos."
- **Sonido:** la música se agacha a casi nada mientras el gigante mira a los guardias; `guard_step`; `voice_friend`.
- **Falta:** guardias que andan por guion (hoy patrullan entre marcas `h`) y retroceden; el brillo del núcleo por guion.

## C · El borde de la grieta (P3, ~32 s)

### 9 · Fuera del pueblo (P3, paneo x 6 → x 18, 10 s)
- **Cámara:** paneo lento de izquierda a derecha.
- **Acción:** salen por la muralla (x 0–4). El cielo ya es azul; la grieta exhala vaho turquesa. El amigo anda hasta
  x 21, junto a la barrera de estacas; el gigante se para en x 19.
- **Texto:** "Aquí te encontré."
- **Sonido:** `title_night` entra como ambiente (viento sobre la grieta, grillos); `voice_friend`.
- **Falta:** barrera de estacas con amuletos y vaho de la boca (`pueblo.md` bloque D, punto 15); luciérnagas en la boca.

### 10 · La despedida (P3, empuje lento sobre x 20, 14 s)
- **Cámara:** empuje lento de plano general a medio, los dos de perfil.
- **Acción:** el amigo mira la grieta y luego al gigante. Tras la segunda línea pone la mano en el pecho del gigante;
  el núcleo se enciende un instante (el mismo gesto con el que lo encontró). El gigante responde con su voz.
- **Texto:** "Yo no puedo bajar contigo." / "Me quedo aquí, a la entrada." / "Vuelve y cuéntame lo que encuentres."
- **Sonido:** `voice_friend` ×3; `voice_giant` tras la última línea (sin texto).
- **Falta:** gesto "mano en el pecho" del amigo (alcanza ~1,4 m de alto: el gigante se agacha un poco o el amigo
  estira el brazo).

### 11 · La bajada (P3, fija x 14–34, 8 s)
- **Cámara:** fija.
- **Acción:** el gigante pasa la barrera, llega al borde (x 27), se vuelve una vez (1 s), se gira y se deja caer en
  la grieta. El amigo se queda solo arriba; deja la mochila, se agacha y enciende un farol en el suelo: el principio
  del campamento.
- **Texto:** —
- **Sonido:** `land_heavy` lejos y bajo (0,4) 1,2 s después de la caída; `prologue_theme` resuelve.
- **Falta:** mochila y farol en el suelo (Survival Kit, por descargar, o del campamento del `Friend`).

### 12 · Corte a G1 (2 s)
- Fundido a negro 1,5 s; 0,5 s de negro; empieza G1 (abajo).

## Saltar la escena

- **Cómo:** mantener pulsada cualquier tecla o botón **1 s**. Al primer toque aparece abajo a la derecha, en `PixelUi`,
  "Mantén para saltar" con una barra que se llena; si se suelta, se vacía y desaparece a los 2 s. No se puede saltar
  en el primer segundo (evita saltarla con la pulsación que la arrancó).
- **Qué hace:** fundido a negro 0,6 s, la música se apaga en ese tiempo y se aplica el mismo estado que al terminar
  (prólogo visto, logro LIBRE, campamento puesto). Después, igual que el plano 12.
- **Cuándo se ve:** al empezar partida nueva, siempre (saltable). No se guarda nada durante la escena: si se cierra el
  juego a mitad, la partida nueva la vuelve a empezar.

## Paso a G1

- G1 empieza con fundido desde negro (1,2 s). El gigante está en su `P` (x 2, fila 15) acurrucado en `Rest()`, como
  tras la caída; se levanta con cualquier entrada, como cuando descansa. Sin texto. A unos metros, el altar (x 14)
  brilla como su pecho: lo primero que se ve.
- Sonido: `cave_drone` y `theme_grieta` como en cualquier entrada a la zona (con fundido), `corruption_hum` por la
  costra de la salida.
- Nada del pueblo vuelve a verse en juego; el campamento del amigo (G1 / título) es lo que queda de él.

## Decisiones abiertas (para el desarrollador)

1. **¿Está el amigo en G1 la primera vez?** Hoy `salas_grieta.py` pone su campamento (`A`, x 6) dentro de G1, y
   `concepto.md` dice "a la entrada de La Grieta". La escena le hace quedarse arriba.
   - **Recomendado:** G1 la primera vez sin el amigo (el sitio del campamento vacío, solo un farol en el suelo); desde
     la siguiente visita está allí con su campamento: "ha bajado hasta la entrada, no más". La primera frase de
     `amigo.json` ("hola") se reescribe para eso (hoy repite "esta es la grieta donde te encontré", que ya se dice en
     el plano 9).
   - Alternativa: está en G1 desde el principio (más simple; contradice un poco el "no baja" de la despedida).
2. **Luz del pueblo:** `pueblo.md` está escrito para noche; la escena pide P2 al atardecer y P3 en hora azul. Hace
   falta que dirección de arte fije una sola luz por sala (sin variantes de noche paralelas).
3. **`prologo.json` (`scenes`) y la lógica de sigilo** quedan sin uso con la escena: retirar cuando la escena funcione.

## Decisiones tomadas (2026-12-02, líder por delegación del desarrollador)

- **Campamento en G1:** la primera vez G1 está sin el amigo; desde la siguiente visita su campamento está allí (bajó a
  la entrada). Se reescribe la entrada "hola" de `amigo.json` para no repetir "Aquí te encontré".
- **Luz por sala:** P1, las tres noches de interior con luz de luna por la ventana, y la última funde a atardecer; P2 al
  atardecer verde de `design/arte/pueblo.md`; P3 al final del atardecer, la misma familia de color. Ya no hay noche cerrada
  en el pueblo.
- **Vecinos:** se construyen a partir del amigo (perfiles de altura, pelo, ropa y modo de andar), no con un modelo CC0.
- **Sigilo:** la lógica de sigilo, los carros y la lista `scenes` de `prologo.json` se retiran al implementar la escena.

## Estado de la implementación (2026-12-02, rama retoques-pueblo)

**Implementado:** el prólogo contado (`Assets/Nucleo/Scripts/World/PrologueStory.cs`) con los 13 planos de
`Assets/Nucleo/Data/prologo-escena.json`: celda, salida, terraza, despedida, bajada a la grieta (P3) y fundido a negro.
Gigante, amigo, guardias y aldeanos actúan por cues; luces por plano (hora azul en la bajada); música `prologue_theme`.
Los aldeanos asustados solo huyen por la calle que pisan: nunca cruzan la grieta por el aire (plano 11; el vigía de P3
vuelve hacia P2 o se queda quieto si no tiene salida andando).

**Falta:**
- Sonidos de cadenas (barrotes de la celda), de la puerta y de la campana.
- El rayo de luna sobre el gigante.
- El gigante agachado (la pose de crouch del gigante; hoy solo se agacha el amigo).
