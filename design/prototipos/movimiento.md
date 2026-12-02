# Prototipo de movimiento del gigante

> Estado: en curso (2026-12-02). Fuente: `design/concepto.md` (pilar 2, "El peso del gigante"; Decisiones de estilo).
> Es un prototipo: escena de bloques sin arte final, para afinar la sensación antes de diseñar salas.

## Qué se quiere sentir

Pesado y poderoso, pero **nunca lento de controlar**. El peso se nota en la inercia corta al arrancar y frenar, en caer
rápido, en el aterrizaje (pantalla que tiembla, cuerpo que se agacha) y en golpes con parada breve (*hitstop*). El control
responde siempre en el mismo fotograma: el peso es de presentación, no de retraso de entrada.

## Mecánicas

| Acción | Teclado | Mando | Qué hace |
|---|---|---|---|
| Andar | A/D o flechas | stick izquierdo | Acelera y frena con poca inercia; al girar, frena y vuelve a acelerar |
| Saltar | Espacio | A / Cruz | Salto alto de lo que mide el gigante; soltar antes corta el salto; tiempo de coyote y búfer |
| Golpe | J | X / Cuadrado | Puñetazo al frente: rompe bloques agrietados, parada breve al acertar |
| Concentrar y purificar | K (mantener y soltar) | B / Círculo o gatillo derecho | Mientras se mantiene no se anda y la carga sube; al soltar golpea el suelo y una onda purifica con radio según la carga |
| Interactuar | E | Y / Triángulo (botón norte) | Hablar con el amigo, descansar en un altar (y, ya descansando, abrir las vetas), leer puertas antiguas. Aparece "Pulsa E para …" abajo en el centro cuando se puede. Arriba ya no interactúa: solo trepa. En un diálogo, E, Espacio, J o Intro (A, X o Y en mando) avanzan; al cerrar hay 0,4 s antes de poder volver a hablar |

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

## Fórmulas

- Gravedad de subida `g = 2·jumpHeight / timeToApex²`; velocidad inicial `v0 = g·timeToApex`.
- Bajando (o tras cortar el salto) la gravedad es `g·fallGravityMult`, limitada por `maxFallSpeed`.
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
