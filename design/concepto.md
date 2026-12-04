# Núcleo — concepto (borrador para revisión)

> Título: **Heart of Tellur** (decisión del desarrollador, 2026-12-03). Tellur es el planeta; el título no se traduce
> (como Hollow Knight). Libre en Steam e itch y sin juego ni obra con ese nombre; "Tellur" a secas es una marca de
> electrónica europea, por eso el título compuesto. Falta una búsqueda formal de marcas (EUIPO/OEPM, clases 9 y 41)
> antes de publicar. Nombre en clave del proyecto y del código: **nucleo** (no se renombra: cambiar `productName`
> movería la carpeta de partidas guardadas).
> Fuente: notas del desarrollador de 2018 + conversación del 2026-12-01. Nada inventado más allá de ordenar las notas;
> lo que es propuesta va marcado con **(propuesta)**.

## La idea en una frase

Un gigante de piedra, encerrado y estudiado por un pueblo que le teme, es liberado por el único que lo trató bien, y
baja con él al centro de un planeta precioso que se muere para devolverle la vida, aunque le cueste la suya.

## Pilares

1. **Un mundo precioso que merece salvarse.** Verde de césped y bosque, turquesa de lago, luz cálida, un lugar pacífico
   e idílico. Lo contrario de Pilgrim's Penance. La corrupción es lo que le quita el color; purificar es devolvérselo.
   Cada avance se ve: el mundo se vuelve bonito otra vez por donde pasas.
2. **El peso del gigante.** Te abres paso con tu tamaño y tu fuerza: saltos, golpes, empujar, romper. Moverte tiene
   que sentirse pesado y poderoso.
3. **Dos que se necesitan.** El amigo científico es jugable a ratos **(propuesta)**: él cabe por grietas, maneja
   mecanismos y lee inscripciones; tú rompes, cargas y purificas. De ahí salen los puzzles.
4. **Bajar es descubrir.** Cada sector, más hondo, más fantasioso y único. Restos de tu pueblo, que murió antes por
   estar más cerca del núcleo, te devuelven la memoria y más razones para seguir.

## Cómo se juega

- **Género:** metroidvania de perfil, en 2.5D: mundo en 3D renderizado como pixel art (estilo t3ssel8r / Dead Cells),
  juego en 2D.
- **Mecánica central — purificar:** concentrarte para cargar y golpear para liberar. Sirve de arma (contra lo
  corrompido) y de llave (caminos bloqueados por la corrupción). Nuevas formas de purificar abren zonas antiguas: la
  vuelta atrás del metroidvania.
- **Progresión:** el gigante crece según juegas, con más complejidad que solo números (equipo encontrado, poderes
  recuperados con la memoria). Por definir.
- **Peligro:** enemigos corrompidos cada vez más peligrosos según la profundidad, pero el peso está en explorar y en
  los puzzles **(propuesta)**: a muchos enemigos se les purifica más que se les mata.
- **Puzzles:** de fuerza (gigante), de precisión y mecanismos (amigo) y de purificación (abrir, reordenar, iluminar).

## Historia

- **Intro:** imágenes del planeta y del pueblo; científicos en el laboratorio; exploradores en una cueva ven las primeras
  trazas de corrupción y recogen muestras. Un explorador encuentra a un ser enorme inconsciente. Lo encadenan en el
  laboratorio por miedo y lo estudian.
- **El amigo:** el explorador que te encontró no está de acuerdo con cómo te tratan; te lleva comida, te entretiene, te
  intenta conocer. Ve que nunca te resistes.
- **El giro:** te sacan muestras (tu luz cura la corrupción), pero el núcleo del mundo se muere y tienen prisa:
  deciden matarte para buscar la solución dentro de ti. Tu amigo lo oye desde la puerta.
- **La huida (2026-12-04):** al atardecer tu amigo te libera ("Nunca te has resistido. Matarte no arregla nada.";
  "No eres malo. Te llevaré a donde te encontré."). *Logro LIBRE.* Huis por las calles con los faroles de los
  guardias detrás. En el borde de la grieta sabe que ha traicionado a su pueblo y no puede volver; además, su pueblo le
  hizo daño (**propuesta:** de niño lo dejaron abajo, en la grieta). Tira su farol a la grieta, se sube a tu hombro y
  bajáis juntos. Guion: `design/narrativa/prologo-escena.md`.
- **La cueva:** la grieta donde te encontraron está bloqueada por la corrupción, peor que antes. Se desbloquea la
  mecánica de purificar y abres el camino. *Logro PURIFICADOR.* Empieza la bajada.
- **La bajada:** sectores cada vez más profundos; restos de tu pueblo; recuperas la memoria. Pregunta abierta: ¿subiste
  huyendo del peligro a pedir ayuda y caíste inconsciente? ¿Pasó tanto tiempo que todos los tuyos murieron?
- **El núcleo:** un ser oscuro absorbe la vida del planeta. Al derrotarlo o purificar el núcleo, este queda débil.
- **El final:** solo fundiéndote con el núcleo (convertirte en parte de él, una piedra mística, un ser antiguo)
  salvarías a gente como tu amigo. **Final con elección (2026-12-04):** en N3, encajarte en el altar (el mundo se cura)
  o darte la vuelta (el pueblo queda condenado: se lo buscó). En los dos tu amigo se queda en G1, feliz por ti: fuiste
  libre. Los dos finales van en viñetas. Guion: `design/narrativa/final.md`.

## Estilo visual

- 3D low-poly (modelos CC0 adaptados + piezas hechas por código) renderizado a pixel art en tiempo real: resolución baja
  real, cámara anclada a la rejilla de píxeles, luz por bandas, contornos calculados, paleta limitada, hierba y follaje
  al viento, agua clara.
- Paleta sana: verdes vivos, turquesas, cielo limpio, luz cálida. Bajo tierra sigue habiendo color: bosques
  subterráneos, lagos turquesa, hongos y cristales que brillan, ruinas con musgo. Solo lo más corrupto y el núcleo se
  acercan a la oscuridad.
- Corrupción = capa magenta/violeta antinatural encima del mundo, que lo apaga y lo deja quieto (ver Decisiones de alcance y diseño). Purificación = el color y el movimiento vuelven extendiéndose desde el golpe.
- El gigante de piedra: rocoso, sin cara expresiva, movimiento pesado (la rigidez de la piedra juega a favor). Unos 2,4 m
  (ver Decisiones de estilo).

## Decisiones de estilo (2026-12-01, tras las pruebas visuales 01 y 02)

- Referencia del desarrollador: Silksong (no copiar; lo que gusta es la composición por capas, la atmósfera, un color
  dominante por zona con un acento para el personaje y los espacios cerrados que enmarcan).
- Sigue siendo 3D visto de perfil (2.5D), pero con **cámara en perspectiva** y composición por capas: siluetas oscuras
  delante, sala jugable en medio y fondo en niebla. Pixelado sí o no: se decide comparando la prueba 03 en las dos versiones.
- Las pruebas se hacen en **salas de metroidvania**, no en paisajes abiertos.
- **El gigante mide unos 2,4 m**: le saca unas tres cabezas a una persona normal (1,7 m). Sigue siendo "enorme" para el
  pueblo, pero no colosal. Base: el modelo "Golem" (CC-BY), simplificado. Su color de acento es el **núcleo** brillante
  del pecho.

## Decisiones de alcance y diseño (2026-12-02)

- **Acabado pixelado** (prueba 03): 640x360 escalado x3, paleta limitada.
- **Corrupción magenta/violeta**: una capa antinatural *encima* del mundo (venas, costras y cristales que laten), con el
  color de debajo apagado pero visible. No gris. Complementaria del verde de la cueva y distinta del ámbar del núcleo.
- **Alcance de entrada: 4–6 horas, 3–4 zonas de 10–15 salas.** Se diseña por zonas independientes para poder añadir más
  si el bucle funciona; no se empieza apuntando a algo grande.
- **Purificar devuelve cosas al mundo y lo devuelto es lo que permite moverse** (lianas para trepar, setas que rebotan,
  agua que se puede nadar, raíces que hacen de puente, viento que empuja). Las habilidades (golpe, carga, purificar a
  distancia, fuerza, el amigo) son las capas de llaves; la corrupción "profunda" se ve desde el principio pero no se puede
  tocar hasta tener más poder. **(propuesta)**
- Orden: prototipo de movimiento → documento de habilidades y mapa por zonas, con un script que compruebe el grafo de
  llaves → una zona pequeña completa.

## Decisiones tras jugar La Grieta (2026-12-02)

- **Descanso (guardado):** nada de bancos. El gigante se acurruca como una roca y se ilumina por dentro: la luz ámbar del
  núcleo sale por las grietas del cuerpo. Se descansa en grietas del suelo que laten con esa luz; pocas por zona.
- **El amigo:** no te sigue. **Vive en un campamento en G1** (entrada de La Grieta, junto a un descanso; desde el
  2026-12-04 baja contigo en el prólogo y está ahí desde la primera llegada; nunca va a otras zonas) y se usa con
  **conversaciones**: reacciona a lo que traes, da pistas y cuenta la historia; descifra lo que le llevas (p. ej. una
  inscripción del santuario → te enseña a leer los glifos, llave LEER). (Se descartó "lanzar al amigo", 2026-12-02.)
- **Jefes con barra de vida:** se les quita vida a golpes; al 66 % y al 33 % quedan aturdidos y exponen un nodo que hay que
  purificar para seguir; al final, la purificación última.
- El aspecto actual "se ve muy feo": prioridad en objetos, fondos y color general. Objetivo: `docs/referencias/idea-grieta-final.png`.
- **Sin pistas** cuando algo bloquea (como Hollow Knight): el jugador deduce.
- **Descanso en altares:** el gigante se encaja en un altar, se colapsa y se ilumina, conectando con la energía del planeta.
  Es el único sitio donde se cambian las mejoras equipables.
- **Mejoras equipables** (como los amuletos de Hollow Knight o los rosarios de Blasphemous): dan al jugador la opción de
  elegir cómo jugar. Propuesta en `design/sistemas/vetas.md`.
- **Jefes y minijefes** cierran la sala hasta vencerlos y dan recompensa y progresión; hace falta una **pantalla de
  progreso** para consultar lo conseguido.
- **Partículas** en los mapas: luciérnagas, niebla, gotas que caen del techo.

## Primer paso propuesto

1. Revisar este concepto (desarrollador).
2. **Prueba visual:** el gigante en una cueva con el shader de pixel art y un trozo de corrupción purificándose con
   color. Decisión con capturas.
3. **Prototipo de movimiento:** peso, salto, golpe, concentración.
4. **Primer trozo jugable:** la huida del pueblo con el amigo hasta el logro PURIFICADOR.

## Preguntas abiertas

- ¿Cuánto combate frente a exploración y puzzles?
- ¿Cómo progresa el gigante (equipo, poderes, memoria)?
- ¿Cuántos sectores y qué tiene de único cada uno?
- ¿Cómo llegó el gigante a la superficie?
- Nombre final.

## Decisiones del 2026-12-02 (noche)

- Vetas: los fragmentos del núcleo abren grietas (cada 2, de 3 a 7); la vida extra y la carga son vetas. Sin sobrecarga.
- La jefa del Bosque Hundido da una veta además de abrir el camino a los Lagos.
- Setas de rebote también en La Grieta: 1–2 secretos para volver con SETAS.
- Prólogo: tono callado y contemplativo; las tres noches se juegan; huida por el pueblo en línea recta (sin sigilo);
  el amigo le lleva al gigante piedras que brillan.

## Decisión de combate (2026-12-02, tarde)

Tras jugar al guardián de G11, el desarrollador decidió:

- **Gólem más ágil.** Antes iba demasiado lento para reaccionar a los ataques del jefe. Sigue siendo pesado en cómo se
  ve (anticipación, aterrizajes), pero responde rápido.
- **El golpe tiene que ser súper rápido**, casi sin preparación.
- **Fuera purificar en medio del combate.** El combate tiene que ser fluido: se gana a golpes y la purificación queda
  como cierre al derrotar al jefe, no como fase intermedia (adiós a nodos expuestos y aturdimientos que exigen una carga).
- **Más margen al recibir daño:** unos 1,2 s de invulnerabilidad con parpadeo y un pequeño retroceso, para que un
  combo no quite varios corazones seguidos.

Esto se aplica a los dos jefes (guardián de G11 y jefa cierva de B10).

**Referencia de sensación: Hollow Knight** ("es bueno porque su combate se siente ligero y responde rápido"). El gólem
puede *parecer* pesado, pero tiene que *sentirse* ligero: respuesta inmediata a la entrada, sin bloqueos de animación que
retrasen el control, control aéreo firme, giros rápidos, hitstop corto y nada de bloqueo por aterrizaje en combate.

Cómo quedó (2026-12-02; números en `Assets/Nucleo/Data/giant-motor.json`, `guardian-grieta.json`, `guardian-bosque.json`):

- **Movimiento:** velocidad 5,2 → 6,5 m/s; aceleración 18 → 45 y frenada 26 → 60 m/s² (alcanza la velocidad máxima en
  ~0,14 s y frena en ~0,11 s); control aéreo 0,65 → 0,9. El aterrizaje pesado ya solo bloquea con caídas muy largas
  (≥ 17 m/s, antes 12, que saltaba en cada salto completo), dura 0,06 s (antes 0,16) y un salto o un golpe lo cancelan.
  La pinta pesada (agacharse antes del salto, aplastarse al caer) sigue igual, pero es solo visual: el salto sale en el
  mismo fotograma en que se pulsa.
- **Golpe:** preparación 0,16 → 0,05 s, golpe activo 0,12 → 0,06 s, recuperación 0,28 → 0,12 s; hitstop 0,07 → 0,04 s.
  Se puede andar mientras se golpea; la recuperación se cancela con un salto o con el siguiente golpe (y un golpe
  pulsado durante el anterior se recuerda 0,15 s), así que los golpes se encadenan unas 4 veces por segundo.
- **Recibir daño:** 1,0 → 1,2 s de invulnerabilidad con parpadeo; retroceso 6 × 7 → 4,5 × 5 m/s, con 0,12 s en los que
  la entrada horizontal no frena el retroceso.
- **Jefes:** sin nodos ni aturdimientos; 1,6 de daño por golpe (unos 63 golpes); avisos ≥ 0,6 s (≥ 0,5 s en fase 2),
  ondas por el suelo más lentas que la carrera del héroe (5,5 m/s), como mucho dos ataques seguidos. Al llegar a 0 el
  jefe cae y 1,2 s después la purificación se dispara sola desde su cuerpo como cierre (onda, sala limpia, altar,
  puertas).
- **Pendiente de jugar:** la sensación solo se puede juzgar jugando. La duración del combate (60–90 s) es una
  estimación: un piloto automático invulnerable que no esquiva tardó ~15 s con 2,5 de daño por golpe.

## Prioridad (2026-12-02, tarde)

El combate ágil funciona ("lo he disfrutado", el desarrollador). **Antes de añadir más contenido (Lagos, nuevas zonas)
se pule lo que hay:** acabado visual (fondos, efectos), poderes que se recogen y se explican con una pausa, rutas de
vuelta claras entre zonas, y que todo elemento a purificar se entienda y esté anclado en el escenario.

## La corrupción son raíces (2026-12-02, tarde)

La corrupción hecha de "piedras pegadas" (bultos de costra, cristales) no funciona: parece un pegote ajeno al mapa.
Nuevo concepto, decidido por el desarrollador: **la corrupción es un sistema de raíces** (tentáculos/raíces
magenta oscuro que invaden la roca, se enredan, tapan pasos y laten). **Al purificar, las raíces se contraen**: se
retraen hacia la grieta de la que salen, se secan y desaparecen, dejando la roca limpia. Aplica a la costra (`c`), la
corrupción profunda (`D`, raíces más gruesas y viejas que resisten), las espinas (`X`, raíces con púas) y a todo lo
corrupto que tape el paso. Lo que se dibuja ocupa exactamente las casillas sólidas: nunca huecos a los lados ni el gólem
apoyado en el aire.

## Ritmo de poderes: uno grande por zona (2026-12-02, tarde)

El desarrollador nota que se desbloquea demasiado y demasiado rápido (5 poderes en ~15 salas). Decidido:

- **La Grieta:** Purificar (G1) y Lianas (G6). Leer lo sigue enseñando el amigo.
- **Jefe de G11:** ya no da la Embestida. Da su veta y abre el paso al descenso (la pared de salida se rompe a golpes).
  Las paredes reforzadas que queden en La Grieta pasan a ser secretos para volver con la Embestida.
- **Bosque Hundido:** se juega con Purificar + Lianas. El Corazón del bosque (B6) da la **Carga** (corrupción profunda).
  La **Embestida** es la recompensa de la jefa del bosque (B10).
- **Setas** pasan a los Lagos: en el bosque las setas mustias quedan como promesa para volver.

## Decisiones sobre el plan v2 (2026-12-02, noche)

- **Bosque Hundido: un único poder, las Setas, como recompensa de la jefa (B10).** El Corazón del bosque ya no da
  poderes.
- **La Embestida pasa al jefe de la siguiente zona (Lagos).** La purificación profunda (Carga) va más adelante todavía.
- **Los enemigos se destruyen al derrotarlos** (se deshacen en corrupción) y reaparecen al volver a la sala.
- **Orden de trabajo:** primero las pruebas (como en Pilgrim), luego enemigos de La Grieta, luego rediseño del bosque.
- **Antes de construir más:** una visión del juego entero (mapa del mundo, poderes, enemigos, jefes y roadmap) que el
  desarrollador revisa y aprueba (design/vision.md y su página).

## Decisiones sobre la visión (2026-12-02, noche)

- **El amigo no es jugable:** vive en su campamento a la entrada de La Grieta (G1). Allí se vuelve a hablar con él
  (enseña a leer). Se descarta el "amigo jugable a ratos". (El "no baja / siempre arriba" de aquí quedó sustituido el
  2026-12-04: baja con el gólem en el prólogo y no sale de G1.)
- **Dos poderes en Lagos y en Ruinas** (uno a mitad y otro del jefe); se revisa si no funciona.
- **Jefes:** Guardián de la grieta, Guardiana del bosque (cierva), **la Serpiente de cristal** (Lagos: la guardiana del
  manantial, cristalizada por dentro), **el Último Centinela** (Ruinas: un gigante de piedra del pueblo del gólem que
  se quedó vigilando la ciudad muerta; al purificarlo devuelve el último recuerdo), **la Sombra del núcleo** (final).
- **Prólogo jugable y corto** (recomendación aceptada como punto de partida): 3 salas, ~5 min, sin combate. Celda del
  laboratorio (el amigo te suelta) → calles de noche con sigilo sencillo (conos de visión, empujar carros) → borde de
  la grieta, donde el amigo se queda y monta su campamento.

## Prólogo contado, no jugado (2026-12-02, noche; decide el desarrollador)

- **Sustituye al "prólogo jugable y corto".** La intro se cuenta y el juego empieza a jugarse dentro de La Grieta.
- Forma (recomendación del líder): escena animada con el propio motor, reutilizando las salas del pueblo ya
  construidas (laboratorio → calles al atardecer → borde de la grieta). Cámara guiada, el amigo y el gigante se mueven
  solos, frases cortas en pantalla con la caja de diálogo de PixelUi. Se puede saltar (mantener una tecla), dura ~2 min.
- Sin sigilo ni conos jugables: los guardias y los vecinos que huyen son parte de la escena.
- Al terminar, el gigante baja a la grieta y la partida empieza en G1.

## Prólogo en viñetas y el amigo fugitivo (2026-12-04; decide el desarrollador)

- **Sustituye a la escena animada de arriba.** Viñetas quietas compuestas con el motor en P1/P2/P3 (fundido desde
  negro y a negro, sin movimientos guionizados ni vecinos), "vivas" (respiración, núcleo, polvo, faroles, empuje lento
  de cámara), una frase por viñeta, avance con botón, saltable, **franjas de cinemática** que se retiran cuando empieza
  a jugarse.
- Secuencia: el gólem solo en la jaula → humanos experimentando → solo → el amigo y la piedra que brilla → los humanos
  deciden matarlo para buscar la solución (el amigo lo oye, "!") → el amigo lo libera → huida por la calle (solo los
  dos, faroles de guardias al fondo) → el borde.
- **Final jugable en el borde:** izquierda cerrada por la barrera de estacas; el amigo tira su farol a la grieta y
  **bajan juntos**, él al hombro del gólem (al hombro: propuesta por recomendación del desarrollador).
- **El amigo vive siempre en G1**, desde la primera llegada; nunca va a otras zonas. Es un fugitivo: ha elegido al
  gólem frente a su pueblo. Guion completo: `design/narrativa/prologo-escena.md`.

## Puzzle del mundo aprobado (2026-12-02, tarde; decide el líder por delegación del desarrollador)

Se aprueban las opciones recomendadas de design/mapa/puzzle-del-mundo.md (D1–D10), design/zonas/la-grieta.md (GD1–GD6)
y design/zonas/bosque-hundido-m3.md (BD1–BD8). Lo esencial:

- **LEER es obligatorio:** puerta de glifos entre G7 y el guardián; primer puzzle del juego (G9 inscripción → el amigo
  la lee en su campamento). Sin texto de ayuda: el campamento muestra cuadernos con glifos copiados.
- **Cerrojo nuevo "tapón de raíz":** se ve en un lado y se abre purificando su fuente desde el otro (atajo G7 ↔ B12).
- **Corazón del bosque (B6):** no da poder; tres raíces alimentadoras en cualquier orden. Curarlo cambia el bosque
  (estado CORAZÓN: luz, raíces dormidas que abren B4 → B9, el nido de B5 se calma) y da la veta Savia.
- **B11 pasa a ser la Sima de las setas**, examen de rebotes entre la jefa y los Lagos. Setas de juego (grandes) siempre
  rebotan; las de fondo nunca.
- **G12 es mirador y respiro** tras el jefe; vetas recolocadas (Zancada para la jefa del bosque, Enjambre en G8).
- **Ruinas de 9 salas** (51 en total). El cuarto recuerdo lo da el Último Centinela.
