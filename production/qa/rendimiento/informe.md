# Rendimiento: medidas (Apple M4, 16 GB)

Generado por `tools/qa/rendimiento.sh` + `tools/qa/rendimiento_informe.py` (corrida `antes`). Datos crudos en `production/qa/rendimiento/antes/` (CSV por frame y por sección, `*.info.txt`, logs). Solo observaciones: los avisos marcan números frente a los presupuestos, no deciden nada.

**Presupuestos.** Objetivo: 60 fps estables en un portátil Windows modesto. En el M4 sin límite (vsync off) se marca toda sección con media < 200 fps, con algún frame > 16,7 ms o con asignaciones de GC en más de la mitad de los frames. Los primeros 0,75 s de cada sección (la carga de la sala) no cuentan en la media: van en «carga».

**Contadores.** Ventana 1920x1080, GPU Apple (Metal), build de desarrollo: False. Válidos en esta build: GC en frame=False, Main Thread=True, draw calls=True, batches=False, SetPass=True, triángulos=True, memoria total=True; tiempos CPU/GPU por FrameTimingManager: gpu+render. Sin el contador de GC (no existe en builds de release) los bytes por frame salen del crecimiento del heap gestionado (`GC.GetTotalMemory`); un frame con recolección cuenta como desconocido.

## Arranque, carga de salas, memoria y tamaño

- **Arranque hasta el título:** 3.15 s de reloj desde `open` hasta el primer frame del título (2.32 s según el propio motor, `realtimeSinceStartup`).
- **Pantalla de título:** 162 fps de media, 1% low 127, frame más lento 9 ms, 1199 draw calls.
- **Carga de sala (LoadRoom síncrono, 88 salas):** mediana 49 ms, máximo 384 ms. Las más lentas: P2 384 ms, M3 162 ms, F6 133 ms, G1 126 ms, K5 116 ms. La transición de puerta del juego tapa la carga con el fundido a negro.
- **Memoria en el recorrido largo (89 salas):** 399 MB al empezar, 940 MB al acabar, pico 946 MB (memoria total usada por el player). Recolecciones gen0 en el recorrido: 392.
- **Tamaño:** app de macOS (test) 188 MB; zip de Windows 81 MB.

## Recorrido: todas las salas (sin límite de fps)

**Las 10 salas más lentas (fps medio):**

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P2 | 232 | 147 | 4.30 | 9.6 | 0 | 2.43 | 0.76 | 8.38 | 39714 | 920 | 285 | 284043 | GC cada frame |
| B5 | 234 | 152 | 4.28 | 11.6 | 0 | 2.59 | 0.91 | 8.30 | 36786 | 820 | 284 | 414490 | GC cada frame |
| B7 | 238 | 160 | 4.20 | 11.0 | 0 | 2.74 | 0.76 | 8.16 | 36588 | 938 | 238 | 366790 | GC cada frame |
| M4 | 240 | 168 | 4.17 | 10.0 | 0 | 2.22 | 0.72 | 8.12 | 36020 | 910 | 298 | 243559 | GC cada frame |
| G7 | 240 | 165 | 4.17 | 9.6 | 0 | 2.42 | 0.72 | 8.09 | 41180 | 1335 | 282 | 371033 | GC cada frame |
| L10 | 243 | 165 | 4.12 | 7.9 | 0 | 2.45 | 0.77 | 8.04 | 34961 | 893 | 286 | 171283 | GC cada frame |
| S2 | 243 | 166 | 4.12 | 9.6 | 0 | 2.53 | 0.82 | 8.00 | 36956 | 1365 | 298 | 341293 | GC cada frame |
| L7 | 243 | 151 | 4.11 | 10.5 | 0 | 2.51 | 0.74 | 8.00 | 36112 | 723 | 250 | 172339 | GC cada frame |
| K5 | 245 | 142 | 4.09 | 12.9 | 0 | 2.56 | 1.04 | 7.94 | 36217 | 474 | 289 | 135037 | GC cada frame |
| B1 | 245 | 148 | 4.08 | 10.9 | 0 | 2.41 | 0.88 | 7.91 | 36916 | 944 | 308 | 301753 | GC cada frame |

<details><summary>Todas las salas</summary>

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P1 | 276 | 159 | 3.62 | 9.9 | 0 | 2.08 | 0.88 | 7.02 | 40625 | 722 | 311 | 148709 | GC cada frame |
| P2 | 232 | 147 | 4.30 | 9.6 | 0 | 2.43 | 0.76 | 8.38 | 39714 | 920 | 285 | 284043 | GC cada frame |
| P3 | 249 | 152 | 4.01 | 10.4 | 0 | 2.37 | 0.93 | 7.82 | 38874 | 698 | 300 | 115135 | GC cada frame |
| G1 | 254 | 170 | 3.94 | 10.1 | 0 | 2.26 | 0.82 | 7.66 | 39657 | 861 | 304 | 229064 | GC cada frame |
| G2 | 262 | 150 | 3.82 | 11.0 | 0 | 2.33 | 0.85 | 7.40 | 37525 | 642 | 279 | 194419 | GC cada frame |
| G3 | 253 | 176 | 3.95 | 9.7 | 0 | 2.37 | 0.81 | 7.69 | 37979 | 871 | 275 | 256880 | GC cada frame |
| G4 | 247 | 166 | 4.06 | 10.1 | 0 | 2.36 | 0.87 | 7.89 | 38328 | 878 | 313 | 320614 | GC cada frame |
| G13 | 272 | 151 | 3.68 | 9.7 | 0 | 2.18 | 1.00 | 7.15 | 39718 | 703 | 353 | 92794 | GC cada frame |
| G5 | 255 | 161 | 3.92 | 9.8 | 0 | 2.43 | 0.84 | 7.60 | 37379 | 791 | 276 | 214120 | GC cada frame |
| G6 | 248 | 155 | 4.03 | 10.4 | 0 | 2.40 | 0.74 | 7.83 | 35626 | 951 | 272 | 287268 | GC cada frame |
| G7 | 240 | 165 | 4.17 | 9.6 | 0 | 2.42 | 0.72 | 8.09 | 41180 | 1335 | 282 | 371033 | GC cada frame |
| G8 | 258 | 156 | 3.88 | 11.5 | 0 | 2.36 | 0.87 | 7.54 | 37720 | 712 | 295 | 209818 | GC cada frame |
| G9 | 252 | 176 | 3.97 | 9.0 | 0 | 2.36 | 0.91 | 7.74 | 36864 | 816 | 333 | 235768 | GC cada frame |
| G10 | 258 | 165 | 3.87 | 9.7 | 0 | 2.18 | 0.71 | 7.52 | 37492 | 838 | 273 | 466377 | GC cada frame |
| G11 | 247 | 162 | 4.05 | 10.7 | 0 | 2.40 | 0.86 | 7.85 | 35849 | 933 | 320 | 283640 | GC cada frame |
| G12 | 258 | 161 | 3.88 | 10.3 | 0 | 2.47 | 0.78 | 7.52 | 37677 | 829 | 252 | 213411 | GC cada frame |
| B1 | 245 | 148 | 4.08 | 10.9 | 0 | 2.41 | 0.88 | 7.91 | 36916 | 944 | 308 | 301753 | GC cada frame |
| B12 | 248 | 147 | 4.04 | 10.4 | 0 | 2.41 | 0.83 | 7.80 | 36854 | 877 | 288 | 312375 | GC cada frame |
| B2 | 249 | 154 | 4.02 | 10.5 | 0 | 2.39 | 0.94 | 7.81 | 36972 | 841 | 323 | 309949 | GC cada frame |
| B3 | 247 | 162 | 4.05 | 11.3 | 0 | 2.40 | 0.85 | 7.88 | 36874 | 762 | 291 | 292858 | GC cada frame |
| B8 | 260 | 160 | 3.85 | 10.0 | 0 | 2.34 | 0.95 | 7.46 | 36943 | 721 | 319 | 223168 | GC cada frame |
| B4 | 258 | 159 | 3.88 | 9.7 | 0 | 2.38 | 0.77 | 7.51 | 36979 | 1071 | 262 | 266818 | GC cada frame |
| B13 | 256 | 142 | 3.91 | 11.2 | 0 | 2.40 | 0.97 | 7.56 | 36808 | 628 | 305 | 185189 | GC cada frame |
| B5 | 234 | 152 | 4.28 | 11.6 | 0 | 2.59 | 0.91 | 8.30 | 36786 | 820 | 284 | 414490 | GC cada frame |
| B6 | 258 | 166 | 3.87 | 9.9 | 0 | 2.34 | 0.89 | 7.52 | 36739 | 863 | 298 | 254674 | GC cada frame |
| B9 | 250 | 164 | 4.00 | 10.5 | 0 | 2.18 | 0.65 | 7.76 | 40232 | 907 | 300 | 293253 | GC cada frame |
| B10 | 253 | 152 | 3.95 | 11.4 | 0 | 2.36 | 0.96 | 7.66 | 36462 | 680 | 311 | 257369 | GC cada frame |
| B11 | 254 | 165 | 3.94 | 10.6 | 0 | 2.27 | 0.75 | 7.64 | 37139 | 959 | 289 | 336290 | GC cada frame |
| B7 | 238 | 160 | 4.20 | 11.0 | 0 | 2.74 | 0.76 | 8.16 | 36588 | 938 | 238 | 366790 | GC cada frame |
| S1 | 259 | 169 | 3.86 | 9.5 | 0 | 2.41 | 0.84 | 7.49 | 36491 | 889 | 283 | 229969 | GC cada frame |
| S2 | 243 | 166 | 4.12 | 9.6 | 0 | 2.53 | 0.82 | 8.00 | 36956 | 1365 | 298 | 341293 | GC cada frame |
| S3 | 275 | 171 | 3.63 | 9.6 | 0 | 2.15 | 0.86 | 7.05 | 37194 | 657 | 301 | 156138 | GC cada frame |
| S4 | 260 | 153 | 3.85 | 11.4 | 0 | 2.34 | 0.80 | 7.46 | 36042 | 659 | 278 | 189686 | GC cada frame |
| S5 | 245 | 156 | 4.08 | 11.9 | 0 | 2.38 | 0.87 | 7.90 | 36398 | 850 | 330 | 301887 | GC cada frame |
| S6 | 247 | 153 | 4.06 | 10.3 | 0 | 2.52 | 0.81 | 7.85 | 35571 | 890 | 282 | 263948 | GC cada frame |
| S7 | 264 | 171 | 3.79 | 8.8 | 0 | 2.32 | 0.80 | 7.38 | 39948 | 894 | 287 | 230505 | GC cada frame |
| M0 | 265 | 136 | 3.77 | 12.0 | 0 | 2.32 | 0.84 | 7.27 | 34927 | 559 | 257 | 195027 | GC cada frame |
| M1 | 259 | 161 | 3.85 | 9.8 | 0 | 2.20 | 0.73 | 7.49 | 35676 | 772 | 270 | 191829 | GC cada frame |
| M2 | 252 | 157 | 3.96 | 9.5 | 0 | 2.37 | 0.72 | 7.70 | 36632 | 698 | 238 | 160588 | GC cada frame |
| M3 | 257 | 160 | 3.90 | 9.6 | 0 | 2.14 | 0.72 | 7.59 | 36429 | 821 | 250 | 121632 | GC cada frame |
| M4 | 240 | 168 | 4.17 | 10.0 | 0 | 2.22 | 0.72 | 8.12 | 36020 | 910 | 298 | 243559 | GC cada frame |
| M5 | 264 | 158 | 3.79 | 10.8 | 0 | 2.29 | 0.77 | 7.34 | 35656 | 560 | 246 | 137318 | GC cada frame |
| M6 | 245 | 176 | 4.07 | 7.7 | 0 | 2.34 | 0.72 | 7.95 | 36468 | 768 | 261 | 205588 | GC cada frame |
| L1 | 256 | 133 | 3.91 | 11.7 | 0 | 2.45 | 0.79 | 7.56 | 34954 | 595 | 241 | 80731 | GC cada frame |
| L11 | 259 | 140 | 3.86 | 10.5 | 0 | 2.35 | 0.78 | 7.46 | 35616 | 631 | 257 | 100341 | GC cada frame |
| L2 | 246 | 144 | 4.07 | 12.1 | 0 | 2.48 | 0.86 | 7.92 | 36177 | 805 | 284 | 151446 | GC cada frame |
| L3 | 256 | 149 | 3.90 | 11.6 | 0 | 2.44 | 0.83 | 7.58 | 36091 | 787 | 272 | 168239 | GC cada frame |
| L4 | 261 | 171 | 3.83 | 10.1 | 0 | 2.29 | 0.77 | 7.45 | 35940 | 702 | 268 | 113788 | GC cada frame |
| L5 | 258 | 153 | 3.88 | 11.1 | 0 | 2.42 | 0.88 | 7.55 | 35724 | 587 | 277 | 87433 | GC cada frame |
| L14 | 247 | 148 | 4.05 | 10.6 | 0 | 2.27 | 0.82 | 7.87 | 33980 | 935 | 312 | 138031 | GC cada frame |
| L6 | 270 | 167 | 3.71 | 8.9 | 0 | 2.15 | 0.80 | 7.20 | 36632 | 634 | 305 | 72310 | GC cada frame |
| L7 | 243 | 151 | 4.11 | 10.5 | 0 | 2.51 | 0.74 | 8.00 | 36112 | 723 | 250 | 172339 | GC cada frame |
| L12 | 253 | 154 | 3.95 | 11.1 | 0 | 2.47 | 0.81 | 7.67 | 35723 | 774 | 259 | 99240 | GC cada frame |
| L8 | 258 | 160 | 3.87 | 10.5 | 0 | 2.35 | 0.94 | 7.53 | 35288 | 639 | 313 | 115208 | GC cada frame |
| L13 | 247 | 146 | 4.04 | 11.5 | 0 | 2.44 | 0.90 | 7.87 | 35259 | 644 | 290 | 101073 | GC cada frame |
| L10 | 243 | 165 | 4.12 | 7.9 | 0 | 2.45 | 0.77 | 8.04 | 34961 | 893 | 286 | 171283 | GC cada frame |
| F1 | 268 | 162 | 3.73 | 11.1 | 0 | 2.30 | 0.83 | 7.21 | 42895 | 607 | 282 | 99785 | GC cada frame |
| F2 | 270 | 140 | 3.70 | 11.5 | 0 | 2.22 | 0.89 | 7.15 | 39291 | 612 | 305 | 94167 | GC cada frame |
| F3 | 275 | 140 | 3.63 | 10.8 | 0 | 2.32 | 0.79 | 7.00 | 34512 | 529 | 244 | 85082 | GC cada frame |
| F4 | 268 | 153 | 3.72 | 13.4 | 0 | 2.19 | 0.91 | 7.23 | 35747 | 545 | 305 | 110712 | GC cada frame |
| F6 | 265 | 163 | 3.77 | 10.8 | 0 | 2.34 | 0.80 | 7.33 | 36104 | 688 | 279 | 98609 | GC cada frame |
| F5 | 272 | 145 | 3.68 | 11.2 | 0 | 2.23 | 0.96 | 7.13 | 35317 | 551 | 308 | 79063 | GC cada frame |
| F10 | 266 | 140 | 3.76 | 12.0 | 0 | 2.31 | 0.87 | 7.28 | 35398 | 640 | 307 | 84969 | GC cada frame |
| F9 | 275 | 140 | 3.64 | 12.1 | 0 | 2.24 | 0.94 | 7.03 | 35178 | 472 | 266 | 61552 | GC cada frame |
| F7 | 270 | 154 | 3.70 | 11.6 | 0 | 2.34 | 0.81 | 7.18 | 34347 | 525 | 241 | 80433 | GC cada frame |
| F8 | 276 | 152 | 3.62 | 10.5 | 0 | 2.20 | 0.89 | 7.02 | 34204 | 624 | 294 | 91497 | GC cada frame |
| K1 | 246 | 160 | 4.07 | 11.5 | 0 | 2.54 | 1.05 | 7.93 | 36489 | 473 | 284 | 104238 | GC cada frame |
| K2 | 259 | 151 | 3.86 | 13.8 | 0 | 2.35 | 1.01 | 7.49 | 35802 | 571 | 316 | 76095 | GC cada frame |
| K3 | 249 | 140 | 4.02 | 13.9 | 0 | 2.43 | 1.08 | 7.82 | 35751 | 532 | 346 | 133765 | GC cada frame |
| K9 | 258 | 167 | 3.87 | 9.6 | 0 | 2.35 | 1.06 | 7.55 | 35099 | 525 | 322 | 65127 | GC cada frame |
| K4 | 248 | 135 | 4.04 | 12.7 | 0 | 2.52 | 1.04 | 7.83 | 34852 | 455 | 268 | 101705 | GC cada frame |
| K5 | 245 | 142 | 4.09 | 12.9 | 0 | 2.56 | 1.04 | 7.94 | 36217 | 474 | 289 | 135037 | GC cada frame |
| K6 | 266 | 150 | 3.76 | 12.0 | 0 | 2.29 | 1.01 | 7.30 | 35882 | 668 | 305 | 107348 | GC cada frame |
| K7 | 249 | 167 | 4.02 | 10.5 | 0 | 2.49 | 1.08 | 7.86 | 35483 | 499 | 302 | 107499 | GC cada frame |
| K8 | 266 | 150 | 3.76 | 11.7 | 0 | 2.26 | 0.99 | 7.31 | 35641 | 784 | 339 | 129457 | GC cada frame |
| R1 | 265 | 166 | 3.78 | 10.0 | 0 | 2.26 | 0.89 | 7.36 | 34823 | 706 | 310 | 109125 | GC cada frame |
| R2 | 269 | 161 | 3.72 | 12.3 | 0 | 2.32 | 0.85 | 7.21 | 34401 | 603 | 269 | 95631 | GC cada frame |
| R3 | 261 | 160 | 3.83 | 9.7 | 0 | 2.32 | 0.82 | 7.44 | 35734 | 903 | 301 | 149821 | GC cada frame |
| R7 | 273 | 165 | 3.66 | 9.5 | 0 | 2.29 | 0.86 | 7.10 | 34964 | 445 | 230 | 62031 | GC cada frame |
| R4 | 257 | 148 | 3.89 | 12.3 | 0 | 2.41 | 0.75 | 7.54 | 35353 | 779 | 239 | 246440 | GC cada frame |
| R5 | 273 | 160 | 3.67 | 11.1 | 0 | 2.28 | 0.76 | 7.13 | 35007 | 779 | 260 | 192655 | GC cada frame |
| R6 | 263 | 174 | 3.80 | 10.4 | 0 | 2.23 | 0.88 | 7.39 | 34770 | 809 | 339 | 119111 | GC cada frame |
| R8 | 268 | 146 | 3.73 | 11.7 | 0 | 2.35 | 0.84 | 7.23 | 34608 | 556 | 239 | 81135 | GC cada frame |
| R9 | 264 | 156 | 3.78 | 10.8 | 0 | 2.24 | 0.86 | 7.35 | 36022 | 701 | 292 | 84371 | GC cada frame |
| H1 | 272 | 150 | 3.67 | 12.0 | 0 | 2.31 | 0.85 | 7.13 | 35977 | 489 | 229 | 67371 | GC cada frame |
| H2 | 270 | 157 | 3.71 | 12.4 | 0 | 2.13 | 1.01 | 7.20 | 35960 | 571 | 349 | 128635 | GC cada frame |
| N1 | 279 | 168 | 3.59 | 9.2 | 0 | 2.27 | 0.94 | 6.95 | 35564 | 464 | 250 | 55583 | GC cada frame |
| N2 | 268 | 150 | 3.74 | 12.9 | 0 | 2.28 | 0.92 | 7.25 | 35769 | 570 | 285 | 89238 | GC cada frame |
| N3 | 268 | 154 | 3.73 | 11.1 | 0 | 2.22 | 0.91 | 7.26 | 37590 | 674 | 311 | 63045 | GC cada frame |

</details>

## Jefes (~30 s de pelea con el piloto de combate, invulnerable, sin límite)

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| jefe-G11 | 250 | 155 | 4.01 | 11.1 | 0 | 2.57 | 0.70 | 7.77 | 31118 | 850 | 225 | 290914 | GC cada frame |
| jefe-B10 | 260 | 162 | 3.85 | 10.5 | 0 | 2.33 | 0.71 | 7.47 | 32565 | 691 | 212 | 273025 | GC cada frame |
| jefe-M3 | 253 | 157 | 3.95 | 10.1 | 0 | 2.21 | 0.85 | 7.69 | 33856 | 978 | 347 | 137938 | GC cada frame |
| jefe-F6 | 268 | 157 | 3.74 | 11.6 | 0 | 2.41 | 0.71 | 7.23 | 32560 | 601 | 232 | 94603 | GC cada frame |
| jefe-L8 | 252 | 153 | 3.97 | 10.5 | 0 | 2.33 | 1.03 | 7.73 | 33412 | 1307 | 444 | 139995 | GC cada frame |
| jefe-R9 | 262 | 160 | 3.82 | 12.0 | 0 | 2.19 | 1.02 | 7.45 | 34295 | 961 | 419 | 95874 | GC cada frame |
| jefe-N2 | 262 | 160 | 3.82 | 10.2 | 0 | 2.16 | 1.04 | 7.44 | 34870 | 955 | 407 | 104003 | GC cada frame |

## Ajustes reales (vsync 1, tope de 60 fps)

Ajustes en esa corrida: vsync=1, targetFrameRate=60 (los pone `ZoneGame.Awake`; `QualitySettings` trae vSyncCount 0 en sus dos niveles). La ventana va oculta (`open -g -j`): macOS puede no sincronizar una ventana tapada igual que una visible.

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| G1 | 60 | 43 | 16.72 | 34.3 | 149 | 16.62 | 1.48 | 6.00 | 34936 | 834 | 280 | 228725 | <200 fps, pico 34 ms, GC cada frame |
| B3 | 60 | 56 | 16.67 | 17.7 | 128 | 16.57 | 1.45 | 6.40 | 32143 | 740 | 269 | 292443 | <200 fps, pico 18 ms, GC cada frame |
| L5 | 60 | 43 | 16.74 | 34.3 | 121 | 12.99 | 1.53 | 6.13 | 30846 | 567 | 257 | 88358 | <200 fps, pico 34 ms, GC cada frame |
| F2 | 60 | 57 | 16.67 | 17.7 | 121 | 16.65 | 1.55 | 5.83 | 33094 | 583 | 276 | 93825 | <200 fps, pico 18 ms, GC cada frame |
| R4 | 60 | 43 | 16.73 | 34.2 | 120 | 15.02 | 1.35 | 6.04 | 33577 | 771 | 231 | 246564 | <200 fps, pico 34 ms, GC cada frame |
| N1 | 60 | 56 | 16.67 | 17.7 | 125 | 16.65 | 1.52 | 5.78 | 32638 | 452 | 236 | 55848 | <200 fps, pico 18 ms, GC cada frame |
| jefe-L8 | 60 | 46 | 16.71 | 34.4 | 705 | 10.81 | 1.96 | 6.93 | 35563 | 1292 | 436 | 139672 | <200 fps, pico 34 ms, GC cada frame |

## Pantallas abiertas (pausa, mapa, inventario, opciones)

Cada pantalla se abre 4 s (la sección «+pantalla»), primero en la pelea con L8 y después en la sala G3.

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| jefe-L8 | 252 | 153 | 3.98 | 10.3 | 0 | 2.34 | 0.99 | 7.75 | 36957 | 1279 | 426 | 140104 | GC cada frame |
| jefe-L8+pausa | 217 | 155 | 4.61 | 8.5 | 0 | 2.68 | 1.79 | 9.50 | 44610 | 1883 | 995 | 142349 | GC cada frame |
| jefe-L8+mapa | 134 | 107 | 7.44 | 11.2 | 0 | 4.24 | 1.93 | 16.87 | 78433 | 1871 | 993 | 142122 | <200 fps, GC cada frame |
| jefe-L8+inventario | 153 | 109 | 6.55 | 9.9 | 0 | 3.39 | 2.30 | 14.72 | 110140 | 2417 | 1533 | 143333 | <200 fps, GC cada frame |
| jefe-L8+opciones | 200 | 171 | 4.99 | 6.6 | 0 | 2.84 | 2.07 | 10.56 | 33911 | 2095 | 1191 | 142761 | GC cada frame |
| G3 | 260 | 154 | 3.84 | 11.6 | 0 | 2.41 | 0.73 | 7.44 | 30776 | 588 | 215 | 220725 | GC cada frame |
| G3+pausa | 223 | 159 | 4.48 | 8.9 | 0 | 2.51 | 1.70 | 9.27 | 38892 | 1106 | 731 | 222064 | GC cada frame |
| G3+mapa | 137 | 106 | 7.29 | 10.7 | 0 | 3.95 | 1.81 | 16.59 | 77247 | 1071 | 698 | 222198 | <200 fps, GC cada frame |
| G3+inventario | 156 | 100 | 6.41 | 11.8 | 0 | 3.38 | 2.33 | 14.40 | 104942 | 1627 | 1251 | 222802 | <200 fps, GC cada frame |
| G3+opciones | 206 | 164 | 4.85 | 8.7 | 0 | 2.75 | 2.06 | 10.24 | 27991 | 1294 | 922 | 222136 | GC cada frame |

Estado del mundo al abrir y cerrar cada pantalla (pantallas-jefe; `time` es el reloj del juego):

```
close - time=5.887 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.143 y=11.000 hp=5] enemies[n=0 sum=0.000]
open pausa time=5.887 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.143 y=11.000 hp=5] enemies[n=0 sum=0.000]
close pausa time=5.914 scale=0.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.143 y=11.000 hp=5] enemies[n=0 sum=0.000]
open - time=5.914 scale=0.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.143 y=11.000 hp=5] enemies[n=0 sum=0.000]
close - time=9.911 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.141 y=11.000 hp=5] enemies[n=0 sum=0.000]
open mapa time=9.911 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.141 y=11.000 hp=5] enemies[n=0 sum=0.000]
close mapa time=13.913 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.141 y=11.000 hp=5] enemies[n=0 sum=0.000]
open - time=13.913 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.141 y=11.000 hp=5] enemies[n=0 sum=0.000]
close - time=17.909 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=9.972 y=11.000 hp=5] enemies[n=0 sum=0.000]
open inventario time=17.909 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=9.972 y=11.000 hp=5] enemies[n=0 sum=0.000]
close inventario time=21.913 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.133 y=11.000 hp=5] enemies[n=0 sum=0.000]
open - time=21.913 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.133 y=11.000 hp=5] enemies[n=0 sum=0.000]
close - time=25.908 scale=1.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.776 y=11.000 hp=5] enemies[n=0 sum=0.000]
open opciones time=25.908 scale=1.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.776 y=11.000 hp=5] enemies[n=0 sum=0.000]
close opciones time=25.937 scale=0.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.892 y=11.000 hp=5] enemies[n=0 sum=0.000]
open - time=25.937 scale=0.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.892 y=11.000 hp=5] enemies[n=0 sum=0.000]
```

Estado del mundo al abrir y cerrar cada pantalla (pantallas-sala; `time` es el reloj del juego):

```
close - time=5.892 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open pausa time=5.892 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close pausa time=5.925 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open - time=5.925 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close - time=9.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open mapa time=9.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close mapa time=13.924 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open - time=13.924 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close - time=17.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open inventario time=17.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close inventario time=21.919 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open - time=21.919 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close - time=25.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open opciones time=25.918 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
close opciones time=25.958 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
open - time=25.958 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5] enemies[n=1 sum=23.250]
```

