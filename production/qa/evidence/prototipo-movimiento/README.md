# Prototipo de movimiento: pruebas (2026-12-02)

Diseño: `design/prototipos/movimiento.md`. Capturas de una demo con guion (`-nucleoDemo`, paso fijo de 1/60 s para que las
capturas no desplacen el guion), pixelado 640x360 x3, al zoom real.

| Archivo | Criterio |
|---|---|
| `01-salto-escalon.png`, `02-escalon-1-6m.png` | Sube el escalón de 1 m y el de 1,6 m (límite del salto) |
| `03-hueco.png` | Salva el hueco de 2,6 m |
| `04-golpe.png`, `05-escombros.png` | El golpe rompe la pared agrietada (escombros, parada breve y temblor) |
| `06-carga-debil.png` | La carga débil purifica poco y la barrera resiste |
| `07-carga-llena.png`, `08-golpe-purificador.png`, `09-onda.png` | Carga completa: golpe al suelo y onda que limpia la corrupción |
| `10-paso-libre.png` | La barrera se ha disuelto y el gigante pasa |

Registro de la demo (posición x): 1 m (y=1,01 a t=3,0) → 1,6 m (y=1,60 a t=4,5) → hueco superado (x=21,05 a t=7,5) →
pared rota (x pasa de 25,8 a 28,4) → barrera disuelta (x pasa de 33,4 a 36,0 tras la carga completa).

Tests de lógica: `tools/qa/run-tests.sh`, 12/12 en verde (`Assets/Tests/EditMode/GiantMotorTests.cs`).

**No comprobado:** la sensación al mando (la tiene que juzgar el desarrollador jugando); el mando de consola (solo teclado
en el guion; los bindings de mando están puestos pero no probados); que el pilar de 2,4 m no se pueda subir (cubierto por
el test de altura del salto, 1,7 m, no por la demo).

## Cambios tras jugar (2026-12-02)

- **Golpe (J) "raro, se corta"**: el impacto se registraba antes de que el brazo se extendiera y las poses saltaban de golpe.
  Ahora el brazo se recoge en el 65 % de la preparación y se lanza en el 35 % final, de modo que el puño llega en el
  fotograma del impacto; todas las poses se suavizan (más rápido durante el golpe) y las fases son algo más largas
  (0,16 / 0,12 / 0,28 s). `11-golpe-secuencia.png`: 16 fotogramas cada 35 ms.
- **Atascado en el hueco**: caer por debajo de −2,5 m devuelve al último suelo seguro; R vuelve al inicio.
  Registro de `-nucleoDemoFall`: cae en x=21,05 → `respawn` → x=19,61 sobre el suelo, y sigue. `12-reaparece-tras-caer.png`.

## Ritmo (2026-12-02, segunda ronda)

"La purificación demasiado lenta… y el movimiento al caminar, ¿imagínate a ese ritmo 6 horas?": andar 3,4 → 5,2 m/s
(accel/decel 18/26), carga completa 1,0 → 0,6 s, recuperación del golpe 0,35 → 0,25 s, onda τ 2,8 → 1,1 s. La demo ahora
la guía la posición del gigante (`PilotGiantInput`), no el reloj, así que sobrevive a estos ajustes.
Registro: recorrido completo en ~12 s (antes ~18 s). `13-purificacion-rapida-secuencia.png`: 16 fotogramas cada 0,1 s;
la barrera desaparece ~0,7 s después del golpe.
