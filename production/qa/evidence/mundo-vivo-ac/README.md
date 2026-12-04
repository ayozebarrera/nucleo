# Mundo vivo, partes A y C (2026-12-04)

Build `--test`, 1920x1080, zoom real, sin sonido. Diseño: `design/narrativa/mundo-vivo.md`.

- `sala-g4/`: G4 corrupta / limpia etapa 0 / etapa 2 con brotes / viva (G11 vencido) / transición de 2 s al volver
  (a mitad) / limpiar en vivo (a mitad). Flags: `-nucleoNewGame -nucleoRoom G4 -nucleoKeys PURIFICAR,LIANAS` +
  `-nucleoPurified G4 [-nucleoLifeAge 3] [-nucleoFlags G11:boss] [-nucleoLifeSeen 0 -nucleoVisited G4] [-nucleoBloomAt 1.5]`.
- `zona-aguas/`: M1 antes y después de M3 (exposición 0,68 → 0,78, peces ciegos). Media de brillo +8 %: el cambio es
  pequeño, como pide el doc.
- `campamento/`: G1 en etapa 0 a 4 (mesa, lona trasera y estera, carrillón, sitio del gólem, cuenco, brasa, maceta,
  pluma, mapa de tiza con bandas). Flags por etapa con `-nucleoFlags` (ver el commit).

Corregido tras mirar: brotes con verde joven (salían grises); mesa y sitio fuera de detrás del altar; el mapa de tiza
sobre una losa (flotaba en el aire). No comprobado: lo que se mueve (ola, fundidos, fauna, carrillón) y todo el audio
(temas `_viva`, `room_bloom`, `zone_heal`, `chime_stones`: no escuchados).
