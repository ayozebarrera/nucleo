# Prototipo de movimiento del gigante

> Estado: en curso (2026-12-02). Fuente: `design/concepto.md` (pilar 2, "El peso del gigante"; Decisiones de estilo).
> Es un prototipo: escena de bloques sin arte final, para afinar la sensación antes de diseñar salas.

## Qué se quiere sentir

Pesado y poderoso, pero **nunca lento de controlar**. El peso se nota en la inercia corta al arrancar y frenar, en caer
rápido, en el aterrizaje (pantalla que tiembla, cuerpo que se agacha) y en golpes con parada breve (*hitstop*). El control
responde siempre en el mismo fotograma: el peso es de presentación, no de retraso de entrada.

## Mecánicas

Las teclas de cada acción están en la sección **Controles** (más abajo); esta tabla dice qué hace cada una.

| Acción | Qué hace |
|---|---|
| Andar | Acelera y frena con poca inercia; al girar, frena y vuelve a acelerar |
| Saltar | Salto alto de lo que mide el gigante; soltar antes corta el salto; tiempo de coyote y búfer |
| Golpe | Puñetazo al frente: rompe bloques agrietados, parada breve al acertar. Abajo + golpe en el aire es el **pisotón** (poder PISOTON) |
| Concentrar y purificar | Mantener y soltar (el *Focus* de Hollow Knight): mientras se mantiene no se anda y la carga sube; al soltar golpea el suelo y una onda purifica con radio según la carga |
| Esquive | El *dash* de Hollow Knight (poder ESQUIVE, G11; roadmap 0ab): sale a toda velocidad en el mismo fotograma hacia donde mira (o hacia donde se pulse), ~6,2 m en 0,26 s, horizontal y sin gravedad. Invulnerable todo el *dash* y 0,08 s más; atraviesa enemigos y jefes (nunca termina dentro de uno). Solo rompe paredes reforzadas, compuertas y cristal con FUERZA ("embestida de piedra", L8); sin ella se para contra ellas con un golpe sordo y una chispa pequeña. En el aire, una vez por salto (la devuelven el suelo, una pared, una liana, una seta o un rebote). Cancela la recuperación del golpe y de los aterrizajes |
| Lanzar | Lanza una piedra de luz; arriba + lanzar, hacia arriba (poder LANZAR) |
| Interactuar | Hablar con el amigo, descansar en un altar (y, ya descansando, abrir las vetas), leer puertas antiguas. Aparece "Pulsa ↑ para …" (clásico) o "Pulsa E para …" (alternativo) abajo en el centro cuando se puede. En un diálogo, interactuar, saltar, golpe o Intro avanzan; al cerrar hay 0,4 s antes de poder volver a hablar. Mantener interactuar es Recogerse (recogerse.md) |
| Mapa | Tocar: abre el mapa y se queda abierto (mapa completo) hasta volver a pulsar, Esc o B. Mantener más de 0,35 s: vistazo rápido que se cierra al soltar |
| Inventario | Abre el mapa en la pestaña de inventario |
| Pausa | Pausa (Esc / Start, fijo) |

## Controles

Decisión del desarrollador (2026-12-04): **los controles se basan en Hollow Knight**. Hay dos esquemas de teclado,
elegibles en Opciones › Controles (por defecto el clásico), y cada acción se puede reasignar (como en HK: se elige la
acción y se pulsa la tecla nueva). Todo vive en `ControlMap` (datos y reglas puras) y `ControlKeys` (lectura de teclas
y nombres en pantalla); las asignaciones se guardan en `settings.json` (`GameSettings.controls` y `bindings`).

| Acción | Clásico (Hollow Knight, por defecto) | Alternativo (WASD) | Mando (Xbox) |
|---|---|---|---|
| Andar / mirar / apuntar | ← → ↑ ↓ | A D W S (y las flechas) | stick izquierdo / cruceta |
| Saltar | Z | Espacio | A |
| Golpe | X | J | X |
| Concentrar y purificar (mantener) | A (el *Focus* de HK) | K | B |
| Esquive (el *dash*) | C | L (y Mayús) | RT |
| Lanzar | S (el *Super Dash* de HK) | U | LT |
| Interactuar | E, y ↑ cuando hay algo con lo que interactuar | E, y W cuando hay algo | Y, y stick arriba |
| Mapa (mantener = vistazo, tocar = completo) | Tab | Tab (y M) | LB |
| Inventario | I | I | View (Select) |
| Pausa | Esc | Esc | Menu (Start) |

- **Correspondencia con HK** (decidida por recomendación): saltar Z, golpe X, la carga de purificar en A como el Focus
  (es una acción de mantener), embestida en C como el dash, lanzar en S, interactuar con arriba además de E, mapa Tab,
  inventario I, pausa Esc. HK no tiene equivalente de "Quick Cast" ni de "Dream Nail" aquí: D queda libre.
- **Arriba interactúa** solo en el fotograma en que se pulsa, con algo interactuable al alcance, de pie en el suelo y
  sin andar (como en HK); así mirar arriba, apuntar el lanzamiento y trepar una liana siguen funcionando. Los pilotos
  automáticos no usan esta regla (pulsan interactuar ellos).
- **Alternativo**: el esquema de antes, con dos cambios por choque con el inventario: lanzar pasa de I a U, e I es el
  inventario. M sigue abriendo el mapa.
- **Menús**: las flechas eligen siempre (WASD solo en el alternativo, porque en el clásico A y S son de juego).
  Aceptar: Z o Intro (clásico), J o Intro (alternativo), A en mando. Volver: X o Esc (clásico), Esc (alternativo), B.
  Esc e Intro no se pueden reasignar.
- **Mando**: las raíces se abren desde el descanso con RB (LB es el mapa); en el mapa las pestañas cambian con LT / RT
  / RB (Q / E en teclado).
- **Reasignar** (Opciones › Controles, pantalla `ControlsScreen`): pestañas Teclado / Mando, una losa por acción con
  su icono y su tecla; "Restablecer" vuelve al preajuste del esquema (o del mando). Una tecla que ya usa otra acción no
  se rechaza: las dos losas se ponen en rojo y se ofrece intercambiarlas (aceptar) o dejarlo así (volver). En mando
  las direcciones (stick y cruceta) y la pausa son fijas.
- **Avisos en pantalla**: todo texto que nombra una tecla (avisos "Pulsa … para …", ayudas al pie de los menús, panel
  de poder nuevo, descripciones del inventario) usa fichas como `{charge}` o `{down} + {punch}` que se rellenan con la
  tecla del esquema activo y del dispositivo en uso, incluida la reasignación. El prólogo no tiene avisos de tecla.
- **Combinaciones**: cada verbo es una acción del Input System con todas sus teclas, así que dirección + golpe, salto
  + golpe y abajo + golpe son varias acciones pulsadas a la vez, sin lecturas de teclas sueltas en el juego. (El
  límite físico de teclas simultáneas de algunos teclados no se puede corregir por software.)
- **Pogo** (abajo + golpe en el aire rebota en pinchos y enemigos, como en HK): **ya existe**, es el pisotón
  (`design/sistemas/pisoton.md` § 3.6: rebota en enemigos, jefes, costra, raíces, espinas y la estera del agua turbia;
  las cadenas no tienen límite). Diferencia con HK: se desbloquea con el poder PISOTON y es una caída a plomo, no un
  tajo hacia abajo. **Decidido por el desarrollador (2026-12-04):** no hay pogo antes del PISOTON. El gólem no ataca
  hacia abajo, así que sin el poder no rebota; toda zona que pida rebotar (espinas, enemigos, costra) va después de B8.

## Valores ajustables (`Assets/Nucleo/Data/giant-motor.json`)

| Valor | Inicial | Por qué |
|---|---|---|
| `maxSpeed` | 5.2 m/s | Era 3,4 m/s: "imagínate caminar a ese ritmo durante 6 horas" (feedback 2026-12-02). El peso lo da la inercia y la caída, no la lentitud |
| `accel` / `decel` | 18 / 26 m/s² | ~0,29 s hasta velocidad máxima, ~0,2 s para frenar: se nota el peso sin perder control |
| `airControl` | 0.65 | Fracción de la aceleración en el aire |
| `jumpHeight` | 2.3 m | Era 1,7 m. Cambiado al diseñar las salas (2026-12-02, decisión revisable): con 1,7 m solo se suben repisas de 1 m y las salas verticales necesitarían escaleras de escalones; con 2,3 m (algo menos que su altura) se suben repisas de 2 m |
| `timeToApex` | 0.46 s | Gravedad = 2·altura/tiempo² ≈ 21,7 m/s² |
| `fallGravityMult` | 1.7 | Cae más rápido de lo que sube: peso |
| `maxFallSpeed` | 20 m/s | |
| `jumpCutMult` | 0.45 | Al soltar el salto subiendo, la velocidad vertical se multiplica por esto |
| `coyoteTime` / `jumpBuffer` | 0.1 / 0.12 s | Tolerancias estándar |
| `heavyLandingSpeed` | 12 m/s | A partir de aquí, aterrizaje pesado: 0,16 s sin control y temblor. Con 9 m/s saltaba en cada salto normal (~10,6 m/s al caer); 12 m/s equivale a caer desde más de ~2,2 m |
| `punchWindup` / `punchActive` / `punchRecover` | 0.16 / 0.12 / 0.28 s | Con 0,12 / 0,1 / 0,22 el golpe se veía cortado (feedback 2026-12-02) |
| `hitstop` | 0.07 s | |
| `chargeTime` | 0.6 s | Carga completa (era 1,0 s: demasiado lenta) |
| `purifyRadiusMin` / `Max` | 2.5 / 8 m | Radio de la onda según la carga |
| `slamRecover` | 0.25 s | Recuperación tras el golpe purificador (era 0,35 s) |
| `waveTau` | 1.1 s | Rapidez de la onda: radio `R·(1 − e^(−t/τ))`; era 2,8 s (lenta) |
| `ramSpeed` / `ramTime` / `ramCooldown` | 26 m/s / 0.26 s / 0.2 s | Embestida como *dash* (2026-12-07, roadmap 0o): era 13 m/s × 0,3 s (3,9 m) y se sentía lenta. Ahora ~6,2 m, de sobra para cruzar el jefe más ancho (3 m + 2,2 m del gólem) |
| `ramTail` / `ramEndSpeed` | 0.06 s / 8 m/s | Los últimos 0,06 s frenan de 26 a 8 m/s: final corto y nítido, sale andando algo por encima de `maxSpeed` |
| `ramGrace` | 0.08 s | Invulnerabilidad extra tras el *dash* |
| `ramThroughMax` | 0.2 s | Si acabaría dentro de un enemigo o jefe, sigue a toda velocidad hasta salir (como mucho esto); contra una pared se para |
| `anim.dash.*` | | Solo aspecto (DashTrail): copias del gólem en ámbar que se quedan en el camino (cada 1,6 m, 2 pasos de 0,06 s: ámbar, ámbar oscuro), estelas de 1–2 píxeles, polvo al salir y al frenar, empujón de cámara de 0,35 m. Pose `ramDrive`/`ramStop` en golem-anim.json |

## Fórmulas

- Gravedad de subida `g = 2·jumpHeight / timeToApex²`; velocidad inicial `v0 = g·timeToApex`.
- Bajando (o tras cortar el salto) la gravedad es `g·fallGravityMult`, limitada por `maxFallSpeed`.
- Embestida: velocidad `v(t) = ramSpeed` hasta `ramTime − ramTail`, luego lineal hasta `ramEndSpeed`; distancia `D = ramSpeed·(ramTime − ramTail) + ½(ramSpeed + ramEndSpeed)·ramTail` (≈ 6,2 m).
- Radio de purificación `r = purifyRadiusMin + (purifyRadiusMax − purifyRadiusMin)·carga`, con carga ∈ [0,1].

## Caídas

Caer al hoyo (por debajo de `KillY` = −2,5 m) devuelve al gigante al último suelo seguro (de pie con los dos lados del
cuerpo sobre suelo). **R** vuelve al inicio de la pista. (Feedback 2026-12-02: caer al hueco dejaba el juego bloqueado.)

## Pista de pruebas

Suelo llano; escalón de 1 m; escalón de 1,6 m (límite del salto); hueco de 2,6 m (un salto completo recorre ~2,5 m con el centro del cuerpo: 3 m solo se salvaba saltando desde el filo exacto); pared agrietada; barrera de corrupción que
necesita una carga alta; escalera de repisas al final.

## Criterios de aceptación

1. Los tests de la lógica (`GiantMotor`) pasan: velocidad máxima y tiempos de aceleración, altura del salto ±5 %, coyote,
   búfer, corte del salto, máquina de estados del golpe y de la carga.
2. El escalón de 1,6 m se sube saltando y uno de 2,4 m no.
3. El golpe rompe la pared agrietada; la onda con carga alta disuelve la barrera y con carga baja no.
4. Capturas retenidas de cada acción en `production/qa/evidence/prototipo-movimiento/`.
5. **La sensación la juzga el desarrollador jugando** (no se puede automatizar).
