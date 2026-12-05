# Mundo vivo 2 (parte A completada, 2026-12-05)

Build `--test`, 1920x1080, zoom real, sin sonido. Manifiesto: `tools/qa/galeria-mundo-vivo-2.txt`.

- `estados/`: G4 (Grieta) y L2 (Lagos) en corrupta / limpia (crecida) / viva, `antes-` (main) y `despues-` (esta rama).
- `agua/`: L3 turbia (corrupta) y clara (limpia, cáusticas x1,5); `w04-*`: aclarándose en vivo (0,8 s + 4 s).
- `ola-de-zona/`: anillo de la zona saliendo del gólem (QA `-nucleoZoneCureAt 1`).
- `ecos-g1/`: G1 sin zonas curadas y con B, L, M, F, S, K curadas (hojas doradas, chispas, esporas).
- `ciervos/`: B2 con el Bosque curado: silueta de ciervo en la banda Lejos (centro-derecha, en la neblina).

No comprobado: lo que se mueve (ola, aclarado, cabeza del ciervo, farolillos), las gotas turquesa (no salen en una
captura fija) y todo el audio (rumor de agua de Aguas: bucle `water_flow` ya existente; no escuchado).
