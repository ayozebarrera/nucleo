# Campamento grande (G1 de 58 m), 2026-12-05

Build `--test`, 1920x1080, zoom real, sin sonido (`tools/qa/galeria.sh --jobs 1`).

- `etapa0-*.png`: `-nucleoRoom G1 -nucleoKeys PURIFICAR -nucleoAt 7,3|19.5,3 -nucleoFlags campamento:montado`.
- `etapa4-*.png`: todas las llaves, `-nucleoPurified G1` y `-nucleoFlags` con `campamento:montado`, `campamento:etapa:1..4`,
  los jefes de cada zona (`G11:boss`... `N2:boss`, `zona:S:curada`, `zona:K:curada`), `dlg:tras-guardian`, `dlg:fin_cerca`
  y los `dlg:` de briznas, recuerdos, etapas y peticiones (pide/trae).
- `antes/`: el mismo encuadre con el commit adcdbdd (etapa 4 sin `-nucleoPurified G1`, golem en 9,5).
- `finales/`: las viñetas de G1 de los dos finales (`-nucleoEnding a|b scene` con las banderas de etapa 4). Capturadas
  con la luz de radio 11,5 y la brasa en z -0,35 (la versión final: radio 10,5 y z 0,3; diferencia mínima).

Corregido tras mirar: la luz del fuego no llegaba al rincón alto ni a la losa del mapa (centro -1,6, radios 10,5 x 4);
la mesa y la maceta quedaban sobre la mata del fondo y no se leían (5,6 → 6,9); la brasa se perdía entre la hierba y
las piedras de glifos del amigo (1,4 → 2,3, sobre una piedra de hogar). No comprobado: movimiento y audio.
