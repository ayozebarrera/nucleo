# El gólem escalando (lianas y paredes)

Revisión del 2026-12-04 (rama `golem-escalada`). Encargo: "revisa el gólem escalando, que los brazos siguen viéndose
raro". Capturas antes/después en `production/qa/evidence/golem-escalada/` (B1, liana central de dos celdas, mirando a
la derecha `-d` y a la izquierda `-i`; las `-sin-hojas` se hacen con `-nucleoBareVines` solo para leer los brazos).

## Diagnóstico (capturas `antes-*`)

El gólem no tiene esqueleto: son piezas rígidas del modelo CC-BY con IK de dos huesos en código (`StoneGiant`), y la
pose de escalada es procedural (`GiantController.ClimbPose`). Lo que estaba mal, medido:

1. **Brazos rectos.** La mano objetivo iba a y = 2,2 (unidades del modelo), más allá del alcance (hombro ~0,5 + brazo
   1,72): el IK estiraba los dos brazos del todo, como dos postes, también colgado quieto.
2. **Manos en el aire.** Las manos iban a 0,44 m de profundidad; las cuerdas de la liana cuelgan a 1,3 m
   (`RoomView`, z = 1,3). Las manos "agarraban" 0,85 m por delante de la liana.
3. **Manos cruzadas.** Las dos manos iban casi al mismo punto (separación 0,04 m): el brazo cercano cruzaba por detrás
   de la cabeza.
4. **Codos al revés.** El polo del codo, en el espacio ya girado del modelo, apuntaba hacia la liana y hacia dentro.
5. **Hombros fijos** al alzar el brazo.
6. **Cadencia de fase**: un agarre cada 0,75 m (4,5 agarres/s a 3,4 m/s) y la mano "fija" se calculaba por fase, no
   por posición: al parar, las manos se deslizaban a una pose de colgado distinta.
7. **Pared (TREPAR)**: la mano de atrás se iba 0,07 m dentro de la roca, con el codo apuntando a la pared.

## Cómo es ahora

- **Mano sobre mano con agarres en el mundo.** Cada mano guarda la altura del mundo donde agarra; mientras el cuerpo
  sube, esa mano baja en el espacio del cuerpo exactamente lo que sube el cuerpo (no resbala). Cuando la de abajo
  llega a `climbGripLow` (a la altura de la cabeza), se suelta y va a `climbGripTop`, por encima de la otra: se separa
  de la liana hacia la cámara (`climbReachOff`) y vuelve a cerrarse. Solo viaja una mano a la vez. Bajando, al revés.
- **Colgado quieto**: las manos se quedan donde agarran y el cuerpo respira debajo. Si al parar una mano quedó baja
  (tras bajar), vuelve a agarrar por encima de la cabeza (`climbHangLow`): siempre cuelga de los dos brazos alzados.
- **Peso**: cada agarre deja caer el cuerpo un poco (`climbGripSag`) y se recupera en ~0,2 s; la pierna contraria a la
  mano alta sube (ritmo de escalera).
- **Brazos**: alcance como máximo ~91 % (nunca rectos), codos abajo y hacia fuera, cada uno a su lado
  (`GiantPose.backElbowPole`), y el hombro sube y se recoge hacia el cuello con su mano (`GiantPose.shrug`).
- **Liana**: el cuerpo gira de espaldas (75°) y centra los hombros en la liana; en una liana de dos celdas cada mano
  coge su par de cuerdas (`RoomView.VineWidth`). El cuerpo encorvado es hondo (~1,3 unidades por delante de la raíz),
  así que no se mete en la liana: los puños llegan hasta 0,95 unidades, justo delante de las cuerdas.
- **Hojas de la liana** en una capa fina detrás de las cuerdas (`RoomView`: `VineLeafBack` 0,8 m, aplastada en
  profundidad a `VineLeafFlat` 0,2). Los modelos de hoja son anchos e inclinados y a profundidad completa llegaban
  0,8 m por delante de las cuerdas, encima de la espalda y los brazos del gólem; ahora toda la capa queda detrás del
  punto más hondo del cuerpo trepando, así que el gólem siempre se lee delante del follaje. Las rodillas van menos
  metidas hacia la liana (`legTuck` 12°) para que los pies no se hundan en las hojas. Vista sin gólem, la liana sigue
  igual de frondosa (se comprobó en las capturas a zoom real).
- **Pared**: la mano de atrás va a la cara de la pared (borde de la caja del cuerpo), el codo hacia delante y abajo, y
  el cuerpo visible se separa 0,25 m de la roca (`wallSlideOffset`). Sin verificar del todo: el piloto de TREPAR
  apenas desliza (salta cada 0,6 s) y en las capturas el cambio casi no se ve.

Números en el bloque `anim` de `Assets/Nucleo/Data/giant-motor.json` (solo visuales, el motor no los lee).

## Cómo repetir las capturas

```
tools/qa/shots.sh <dir> "10.2:fin" -nucleoNewGame -nucleoPilot escalada -nucleoRoom B1 -nucleoAt 21,6 \
  -nucleoKeys PURIFICAR,LIANAS,LEER -nucleoInvulnerable -nucleoSeq 0.9:90:0.1:s [-nucleoBareVines]
```

`escalada-i` mira a la izquierda. Fotogramas usados: s020 colgado, s033 subiendo, s050 bajando, s085 colgado tras bajar.
Pared: `-nucleoPilot trepar -nucleoRoom B11 -nucleoFeet 3,27` con `TREPAR` en las llaves.

## Pendiente / ideas

- No se ha usado Blender: el gólem no tiene rig (piezas rígidas), y la IK en código bastó para lo pedido. Unos dedos que
  envuelvan la cuerda pedirían modelar un puño abierto/cerrado (piezas nuevas en Blender) — no hecho.
- La pose de pared merece una pasada propia con un piloto que se quede deslizando.
