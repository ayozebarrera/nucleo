# Rendimiento: medidas (Apple M4, 16 GB)

Generado por `tools/qa/rendimiento.sh` + `tools/qa/rendimiento_informe.py` (corrida `despues`). Datos crudos en `production/qa/rendimiento/despues/` (CSV por frame y por sección, `*.info.txt`, logs). Solo observaciones: los avisos marcan números frente a los presupuestos, no deciden nada.

**Presupuestos.** Objetivo: 60 fps estables en un portátil Windows modesto. En el M4 sin límite (vsync off) se marca toda sección con media < 200 fps, con algún frame > 16,7 ms o con asignaciones de GC en más de la mitad de los frames. Los primeros 0,75 s de cada sección (la carga de la sala) no cuentan en la media: van en «carga».

**Contadores.** Ventana 1920x1080, GPU Apple (Metal), build de desarrollo: False. Válidos en esta build: GC en frame=False, Main Thread=True, draw calls=True, batches=False, SetPass=True, triángulos=True, memoria total=True; tiempos CPU/GPU por FrameTimingManager: gpu+render. Sin el contador de GC (no existe en builds de release) los bytes por frame salen del crecimiento del heap gestionado (`GC.GetTotalMemory`); un frame con recolección cuenta como desconocido.

## Arranque, carga de salas, memoria y tamaño

- **Arranque hasta el título:** 3.14 s de reloj desde `open` hasta el primer frame del título (2.32 s según el propio motor, `realtimeSinceStartup`).
- **Pantalla de título:** 569 fps de media, 1% low 408, frame más lento 3 ms, 1199 draw calls.
- **Carga de sala (LoadRoom síncrono, 88 salas):** mediana 39 ms, máximo 355 ms. Las más lentas: P2 355 ms, M3 140 ms, F6 116 ms, G1 105 ms, R9 103 ms. La transición de puerta del juego tapa la carga con el fundido a negro.
- **Memoria en el recorrido largo (89 salas):** 330 MB al empezar, 648 MB al acabar, pico 657 MB (memoria total usada por el player). Recolecciones gen0 en el recorrido: 181.
- **Tamaño:** app de macOS (test) 188 MB; zip de Windows 81 MB.

## Recorrido: todas las salas (sin límite de fps)

**Las 10 salas más lentas (fps medio):**

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| G7 | 537 | 350 | 1.86 | 4.1 | 0 | 1.18 | 0.38 | 3.47 | 1540 | 1336 | 285 | 371053 |  |
| S2 | 547 | 416 | 1.83 | 2.5 | 0 | 1.17 | 0.40 | 3.41 | 1635 | 1364 | 307 | 340893 |  |
| B5 | 559 | 411 | 1.79 | 2.7 | 0 | 1.08 | 0.48 | 3.37 | 1685 | 822 | 290 | 415052 |  |
| G11 | 574 | 353 | 1.74 | 6.6 | 0 | 1.06 | 0.46 | 3.31 | 1446 | 933 | 320 | 283641 |  |
| M6 | 574 | 428 | 1.74 | 2.5 | 0 | 1.08 | 0.40 | 3.29 | 1487 | 769 | 268 | 205590 |  |
| M4 | 574 | 412 | 1.74 | 2.8 | 0 | 1.06 | 0.41 | 3.29 | 1471 | 909 | 307 | 243244 |  |
| G6 | 576 | 422 | 1.74 | 2.5 | 0 | 1.07 | 0.40 | 3.32 | 1713 | 953 | 275 | 287633 |  |
| S6 | 578 | 425 | 1.73 | 2.4 | 0 | 1.08 | 0.41 | 3.26 | 1554 | 891 | 287 | 263617 |  |
| S5 | 580 | 428 | 1.72 | 2.5 | 0 | 1.06 | 0.49 | 3.25 | 1767 | 850 | 337 | 301500 |  |
| B7 | 581 | 422 | 1.72 | 2.5 | 0 | 1.09 | 0.37 | 3.24 | 1616 | 937 | 243 | 366309 |  |

<details><summary>Todas las salas</summary>

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P1 | 731 | 476 | 1.37 | 3.8 | 0 | 0.83 | 0.43 | 2.55 | 1800 | 722 | 311 | 148710 |  |
| P2 | 589 | 369 | 1.70 | 4.7 | 0 | 1.03 | 0.40 | 3.21 | 1506 | 920 | 285 | 284042 |  |
| P3 | 681 | 471 | 1.47 | 2.5 | 0 | 0.88 | 0.41 | 2.77 | 1780 | 700 | 301 | 115280 |  |
| G1 | 629 | 444 | 1.59 | 2.4 | 0 | 0.95 | 0.40 | 3.01 | 2080 | 861 | 312 | 228778 |  |
| G2 | 666 | 473 | 1.50 | 2.2 | 0 | 0.91 | 0.40 | 2.84 | 1846 | 643 | 282 | 194421 |  |
| G3 | 614 | 430 | 1.63 | 2.9 | 0 | 0.99 | 0.41 | 3.06 | 1602 | 871 | 280 | 256566 |  |
| G4 | 586 | 425 | 1.71 | 2.5 | 0 | 1.04 | 0.45 | 3.26 | 1824 | 878 | 317 | 320615 |  |
| G13 | 681 | 488 | 1.47 | 2.1 | 0 | 0.91 | 0.47 | 2.78 | 4410 | 704 | 359 | 92759 | GC cada frame |
| G5 | 612 | 443 | 1.63 | 2.4 | 0 | 1.01 | 0.42 | 3.09 | 1691 | 792 | 279 | 214122 |  |
| G6 | 576 | 422 | 1.74 | 2.5 | 0 | 1.07 | 0.40 | 3.32 | 1713 | 953 | 275 | 287633 |  |
| G7 | 537 | 350 | 1.86 | 4.1 | 0 | 1.18 | 0.38 | 3.47 | 1540 | 1336 | 285 | 371053 |  |
| G8 | 621 | 450 | 1.61 | 2.5 | 0 | 0.98 | 0.44 | 3.05 | 1676 | 714 | 298 | 210074 |  |
| G9 | 594 | 434 | 1.68 | 2.5 | 0 | 1.01 | 0.46 | 3.22 | 1638 | 817 | 343 | 235770 |  |
| G10 | 627 | 447 | 1.59 | 2.4 | 0 | 0.95 | 0.35 | 3.01 | 1621 | 839 | 275 | 466211 |  |
| G11 | 574 | 353 | 1.74 | 6.6 | 0 | 1.06 | 0.46 | 3.31 | 1446 | 933 | 320 | 283641 |  |
| G12 | 619 | 363 | 1.62 | 3.1 | 0 | 1.00 | 0.34 | 2.99 | 1513 | 831 | 259 | 213413 |  |
| B1 | 621 | 434 | 1.61 | 3.1 | 0 | 0.98 | 0.42 | 3.06 | 1577 | 943 | 309 | 301400 |  |
| B12 | 627 | 441 | 1.59 | 2.5 | 0 | 0.99 | 0.41 | 3.03 | 1493 | 877 | 293 | 312376 |  |
| B2 | 628 | 444 | 1.59 | 2.4 | 0 | 0.96 | 0.44 | 3.01 | 1583 | 842 | 328 | 309949 |  |
| B3 | 625 | 437 | 1.60 | 2.5 | 0 | 0.97 | 0.42 | 3.02 | 1666 | 763 | 296 | 292488 |  |
| B8 | 671 | 394 | 1.49 | 6.2 | 0 | 0.90 | 0.42 | 2.78 | 1095 | 722 | 325 | 223170 |  |
| B4 | 654 | 453 | 1.53 | 2.5 | 0 | 0.96 | 0.36 | 2.86 | 1703 | 1072 | 267 | 266763 |  |
| B13 | 635 | 455 | 1.58 | 2.7 | 0 | 0.96 | 0.47 | 2.96 | 1745 | 629 | 308 | 185191 |  |
| B5 | 559 | 411 | 1.79 | 2.7 | 0 | 1.08 | 0.48 | 3.37 | 1685 | 822 | 290 | 415052 |  |
| B6 | 657 | 400 | 1.52 | 6.5 | 0 | 0.94 | 0.42 | 2.85 | 1283 | 863 | 303 | 254367 |  |
| B9 | 640 | 432 | 1.56 | 2.4 | 0 | 1.01 | 0.35 | 2.88 | 1874 | 908 | 304 | 293163 |  |
| B10 | 658 | 460 | 1.52 | 2.3 | 0 | 0.92 | 0.44 | 2.87 | 2058 | 680 | 315 | 257374 |  |
| B11 | 640 | 450 | 1.56 | 2.3 | 0 | 0.97 | 0.38 | 2.93 | 1674 | 960 | 296 | 336285 |  |
| B7 | 581 | 422 | 1.72 | 2.5 | 0 | 1.09 | 0.37 | 3.24 | 1616 | 937 | 243 | 366309 |  |
| S1 | 624 | 414 | 1.60 | 3.2 | 0 | 0.99 | 0.40 | 3.02 | 1487 | 889 | 284 | 229693 |  |
| S2 | 547 | 416 | 1.83 | 2.5 | 0 | 1.17 | 0.40 | 3.41 | 1635 | 1364 | 307 | 340893 |  |
| S3 | 711 | 419 | 1.41 | 6.2 | 0 | 0.88 | 0.41 | 2.61 | 1452 | 657 | 309 | 156138 |  |
| S4 | 672 | 468 | 1.49 | 2.3 | 0 | 0.93 | 0.39 | 2.80 | 1856 | 660 | 283 | 189915 |  |
| S5 | 580 | 428 | 1.72 | 2.5 | 0 | 1.06 | 0.49 | 3.25 | 1767 | 850 | 337 | 301500 |  |
| S6 | 578 | 425 | 1.73 | 2.4 | 0 | 1.08 | 0.41 | 3.26 | 1554 | 891 | 287 | 263617 |  |
| S7 | 654 | 404 | 1.53 | 5.5 | 0 | 0.97 | 0.38 | 2.85 | 6476 | 894 | 296 | 230263 | GC cada frame |
| M0 | 659 | 463 | 1.52 | 2.6 | 0 | 0.94 | 0.41 | 2.87 | 1256 | 560 | 262 | 195311 |  |
| M1 | 685 | 422 | 1.46 | 5.8 | 0 | 0.91 | 0.35 | 2.77 | 1073 | 774 | 276 | 191752 |  |
| M2 | 636 | 455 | 1.57 | 2.5 | 0 | 1.00 | 0.37 | 2.96 | 1569 | 699 | 247 | 160590 |  |
| M3 | 676 | 410 | 1.48 | 6.2 | 0 | 0.90 | 0.33 | 2.80 | 1515 | 821 | 259 | 121416 |  |
| M4 | 574 | 412 | 1.74 | 2.8 | 0 | 1.06 | 0.41 | 3.29 | 1471 | 909 | 307 | 243244 |  |
| M5 | 668 | 458 | 1.50 | 2.5 | 0 | 0.95 | 0.40 | 2.82 | 1542 | 562 | 247 | 137479 |  |
| M6 | 574 | 428 | 1.74 | 2.5 | 0 | 1.08 | 0.40 | 3.29 | 1487 | 769 | 268 | 205590 |  |
| L1 | 688 | 477 | 1.45 | 2.3 | 0 | 0.91 | 0.34 | 2.73 | 1525 | 595 | 248 | 80639 |  |
| L11 | 655 | 456 | 1.53 | 2.4 | 0 | 0.93 | 0.37 | 2.90 | 1827 | 632 | 260 | 100463 |  |
| L2 | 632 | 444 | 1.58 | 2.4 | 0 | 0.97 | 0.40 | 3.02 | 1550 | 806 | 288 | 151448 |  |
| L3 | 714 | 480 | 1.40 | 2.2 | 0 | 0.90 | 0.36 | 2.64 | 1340 | 789 | 273 | 168447 |  |
| L4 | 744 | 437 | 1.34 | 5.6 | 0 | 0.85 | 0.32 | 2.51 | 1185 | 703 | 271 | 113796 |  |
| L5 | 714 | 423 | 1.40 | 7.4 | 0 | 0.89 | 0.38 | 2.60 | 1377 | 588 | 278 | 87435 |  |
| L14 | 592 | 368 | 1.69 | 7.9 | 0 | 1.00 | 0.41 | 3.21 | 1519 | 935 | 314 | 137921 |  |
| L6 | 755 | 453 | 1.32 | 5.3 | 0 | 0.83 | 0.38 | 2.45 | 1034 | 635 | 309 | 72193 |  |
| L7 | 600 | 374 | 1.67 | 7.9 | 0 | 1.03 | 0.37 | 3.14 | 1115 | 725 | 258 | 172562 |  |
| L12 | 612 | 423 | 1.63 | 2.6 | 0 | 1.00 | 0.39 | 3.08 | 1781 | 775 | 264 | 99242 |  |
| L8 | 743 | 495 | 1.35 | 2.3 | 0 | 0.84 | 0.38 | 2.50 | 1743 | 640 | 318 | 115071 |  |
| L13 | 599 | 435 | 1.67 | 2.5 | 0 | 1.03 | 0.45 | 3.15 | 1476 | 645 | 295 | 100948 |  |
| L10 | 611 | 438 | 1.64 | 2.4 | 0 | 1.01 | 0.37 | 3.11 | 1410 | 894 | 285 | 171234 |  |
| F1 | 723 | 495 | 1.38 | 2.1 | 0 | 0.88 | 0.39 | 2.58 | 1461 | 608 | 289 | 99807 |  |
| F2 | 709 | 423 | 1.41 | 6.9 | 0 | 0.87 | 0.43 | 2.61 | 1040 | 613 | 307 | 94162 |  |
| F3 | 784 | 498 | 1.28 | 2.5 | 0 | 0.82 | 0.34 | 2.37 | 1479 | 529 | 243 | 84987 |  |
| F4 | 704 | 492 | 1.42 | 2.1 | 0 | 0.90 | 0.44 | 2.67 | 1434 | 546 | 310 | 110714 |  |
| F6 | 714 | 488 | 1.40 | 2.2 | 0 | 0.88 | 0.36 | 2.65 | 1786 | 689 | 280 | 98574 |  |
| F5 | 758 | 437 | 1.32 | 7.4 | 0 | 0.84 | 0.41 | 2.45 | 1524 | 553 | 317 | 79065 |  |
| F10 | 714 | 489 | 1.40 | 2.6 | 0 | 0.87 | 0.38 | 2.64 | 1534 | 641 | 315 | 84919 |  |
| F9 | 742 | 434 | 1.35 | 7.5 | 0 | 0.86 | 0.41 | 2.51 | 1180 | 473 | 269 | 61626 |  |
| F7 | 727 | 404 | 1.38 | 10.7 | 0 | 0.86 | 0.37 | 2.56 | 1797 | 526 | 246 | 80441 |  |
| F8 | 743 | 488 | 1.35 | 2.5 | 0 | 0.85 | 0.40 | 2.50 | 1469 | 624 | 294 | 91396 |  |
| K1 | 669 | 407 | 1.50 | 7.5 | 0 | 0.93 | 0.44 | 2.81 | 882 | 474 | 287 | 104239 |  |
| K2 | 736 | 504 | 1.36 | 2.2 | 0 | 0.83 | 0.42 | 2.54 | 1796 | 571 | 316 | 76096 |  |
| K3 | 676 | 404 | 1.48 | 8.1 | 0 | 0.91 | 0.47 | 2.76 | 1053 | 534 | 350 | 133934 |  |
| K9 | 805 | 501 | 1.24 | 2.3 | 0 | 0.77 | 0.40 | 2.32 | 1788 | 525 | 324 | 65126 |  |
| K4 | 665 | 479 | 1.50 | 2.4 | 0 | 0.92 | 0.43 | 2.84 | 1403 | 456 | 271 | 101706 |  |
| K5 | 656 | 461 | 1.52 | 2.4 | 0 | 0.95 | 0.45 | 2.90 | 1716 | 476 | 295 | 135216 |  |
| K6 | 762 | 510 | 1.31 | 2.3 | 0 | 0.84 | 0.42 | 2.45 | 1591 | 669 | 306 | 107350 |  |
| K7 | 658 | 479 | 1.52 | 2.4 | 0 | 0.93 | 0.46 | 2.89 | 1439 | 500 | 309 | 107501 |  |
| K8 | 727 | 491 | 1.38 | 2.3 | 0 | 0.86 | 0.43 | 2.58 | 1587 | 784 | 340 | 129461 |  |
| R1 | 688 | 473 | 1.45 | 2.6 | 0 | 0.89 | 0.40 | 2.74 | 1842 | 707 | 325 | 109000 |  |
| R2 | 703 | 480 | 1.42 | 2.3 | 0 | 0.91 | 0.39 | 2.66 | 1393 | 603 | 277 | 95632 |  |
| R3 | 670 | 451 | 1.49 | 2.6 | 0 | 0.92 | 0.38 | 2.81 | 1801 | 903 | 307 | 149823 |  |
| R7 | 726 | 491 | 1.38 | 2.2 | 0 | 0.87 | 0.38 | 2.57 | 1335 | 446 | 237 | 62032 |  |
| R4 | 645 | 450 | 1.55 | 2.3 | 0 | 0.98 | 0.38 | 2.92 | 1378 | 779 | 244 | 246087 |  |
| R5 | 733 | 501 | 1.36 | 2.2 | 0 | 0.87 | 0.35 | 2.56 | 1359 | 780 | 265 | 192645 |  |
| R6 | 679 | 475 | 1.47 | 2.4 | 0 | 0.91 | 0.42 | 2.76 | 1171 | 810 | 345 | 119111 |  |
| R8 | 729 | 484 | 1.37 | 2.7 | 0 | 0.86 | 0.37 | 2.56 | 1803 | 556 | 248 | 81137 |  |
| R9 | 710 | 479 | 1.41 | 2.4 | 0 | 0.87 | 0.39 | 2.63 | 1834 | 702 | 303 | 84373 |  |
| H1 | 772 | 445 | 1.29 | 7.7 | 0 | 0.83 | 0.37 | 2.39 | 1060 | 490 | 228 | 67348 |  |
| H2 | 720 | 467 | 1.39 | 2.7 | 0 | 0.85 | 0.46 | 2.58 | 1652 | 573 | 350 | 128645 |  |
| N1 | 805 | 517 | 1.24 | 2.1 | 0 | 0.78 | 0.37 | 2.29 | 1424 | 465 | 252 | 55646 |  |
| N2 | 740 | 492 | 1.35 | 2.2 | 0 | 0.84 | 0.41 | 2.51 | 1815 | 571 | 286 | 89240 |  |
| N3 | 729 | 439 | 1.37 | 6.4 | 0 | 0.85 | 0.42 | 2.57 | 795 | 675 | 312 | 63045 |  |

</details>

## Jefes (~30 s de pelea con el piloto de combate, invulnerable, sin límite)

El piloto de combate no llega a pelear con G11, B10 ni F6 (se queda a la entrada y el jefe sigue quieto): sus filas `jefe-…` miden la sala del jefe en reposo. Las filas `jefe-activo-…` repiten esas tres con `-nucleoBossWake 60` (el jefe despierta al momento y va a por el gólem).

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| jefe-G11 | 599 | 386 | 1.67 | 8.2 | 0 | 1.04 | 0.35 | 3.12 | 2098 | 851 | 226 | 290914 |  |
| jefe-B10 | 650 | 426 | 1.54 | 7.9 | 0 | 0.93 | 0.35 | 2.89 | 2152 | 692 | 212 | 273022 |  |
| jefe-M3 | 666 | 433 | 1.50 | 5.2 | 0 | 0.93 | 0.40 | 2.81 | 2954 | 980 | 348 | 139025 | GC cada frame |
| jefe-F6 | 704 | 453 | 1.42 | 7.6 | 0 | 0.91 | 0.33 | 2.65 | 2343 | 602 | 233 | 94581 |  |
| jefe-L8 | 687 | 427 | 1.46 | 5.3 | 0 | 1.00 | 0.49 | 2.66 | 2571 | 1307 | 445 | 139872 |  |
| jefe-R9 | 687 | 430 | 1.46 | 6.7 | 0 | 0.91 | 0.47 | 2.72 | 2633 | 962 | 420 | 95848 |  |
| jefe-N2 | 693 | 432 | 1.44 | 5.5 | 0 | 0.88 | 0.48 | 2.69 | 2514 | 955 | 408 | 103945 |  |
| jefe-activo-G11 | 548 | 212 | 1.82 | 197.0 | 2 | 1.11 | 0.55 | 3.34 | 2581 | 1237 | 475 | 299710 | pico 197 ms |
| jefe-activo-B10 | 584 | 280 | 1.71 | 16.9 | 1 | 1.12 | 0.56 | 3.02 | 2696 | 1026 | 466 | 275328 | pico 17 ms |
| jefe-activo-F6 | 606 | 294 | 1.65 | 11.2 | 0 | 1.10 | 0.43 | 2.90 | 2800 | 919 | 386 | 110017 |  |

## Ajustes reales (vsync 1, tope de 60 fps)

Ajustes en esa corrida: vsync=1, targetFrameRate=60 (los pone `ZoneGame.Awake`; `QualitySettings` trae vSyncCount 0 en sus dos niveles). La ventana va oculta (`open -g -j`): macOS puede no sincronizar una ventana tapada igual que una visible.

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| G1 | 60 | 57 | 16.67 | 17.6 | 145 | 16.64 | 1.59 | 2.81 | 2237 | 835 | 281 | 228726 | <200 fps, pico 18 ms |
| B3 | 60 | 57 | 16.67 | 17.6 | 128 | 16.64 | 1.65 | 2.89 | 1661 | 742 | 270 | 292447 | <200 fps, pico 18 ms |
| L5 | 60 | 57 | 16.67 | 17.6 | 125 | 16.65 | 1.71 | 2.34 | 483 | 564 | 256 | 87653 | <200 fps, pico 18 ms |
| F2 | 60 | 44 | 16.73 | 33.4 | 121 | 16.26 | 2.00 | 2.31 | 345 | 584 | 276 | 93836 | <200 fps, pico 33 ms |
| R4 | 60 | 44 | 16.73 | 33.5 | 128 | 16.67 | 1.55 | 2.60 | 415 | 775 | 240 | 247596 | <200 fps, pico 34 ms |
| N1 | 60 | 57 | 16.67 | 17.7 | 123 | 6.28 | 1.77 | 2.32 | 1797 | 453 | 237 | 55856 | <200 fps, pico 18 ms |
| jefe-L8 | 77 | 8 | 12.93 | 922.5 | 282 | 10.90 | 1.54 | 3.26 | 3125 | 1304 | 444 | 139619 | <200 fps, pico 923 ms, GC cada frame |

## Pantallas abiertas (pausa, mapa, inventario, opciones)

Cada pantalla se abre 4 s (la sección «+pantalla»), en las peleas con L8 y con G11 (esta solo desde la corrida `despues`) y en la sala G3.

| Sección | fps medio | 1% low | ms medio | ms máx | >16,7 ms | CPU main | render | GPU | GC B/frame | draw calls | SetPass | triángulos | Avisos |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| jefe-L8 | 662 | 390 | 1.51 | 5.4 | 0 | 1.00 | 0.47 | 2.76 | 2504 | 1276 | 427 | 139907 |  |
| jefe-L8+pausa | 456 | 279 | 2.19 | 5.5 | 0 | 1.47 | 1.07 | 4.23 | 7817 | 1880 | 996 | 142255 | GC cada frame |
| jefe-L8+mapa | 196 | 152 | 5.10 | 9.4 | 0 | 3.25 | 1.83 | 11.25 | 20860 | 1872 | 994 | 142120 | <200 fps, GC cada frame |
| jefe-L8+inventario | 238 | 171 | 4.19 | 7.8 | 0 | 2.48 | 1.95 | 8.99 | 37311 | 2421 | 1536 | 143520 | GC cada frame |
| jefe-L8+opciones | 383 | 283 | 2.61 | 4.0 | 0 | 1.69 | 1.31 | 5.16 | 2457 | 2096 | 1192 | 142763 |  |
| jefe-G11 | 549 | 296 | 1.82 | 16.6 | 0 | 1.11 | 0.55 | 3.36 | 2645 | 1215 | 472 | 293187 |  |
| jefe-G11+pausa | 402 | 242 | 2.49 | 6.4 | 0 | 1.50 | 1.13 | 4.96 | 7628 | 1712 | 1008 | 292772 | GC cada frame |
| jefe-G11+mapa | 186 | 143 | 5.37 | 7.3 | 0 | 3.02 | 1.72 | 12.11 | 22025 | 1802 | 1001 | 306378 | <200 fps, GC cada frame |
| jefe-G11+inventario | 216 | 142 | 4.64 | 7.7 | 0 | 2.77 | 2.00 | 9.69 | 37099 | 2340 | 1530 | 316761 | GC cada frame |
| jefe-G11+opciones | 344 | 210 | 2.90 | 5.7 | 0 | 1.91 | 1.40 | 5.62 | 2271 | 2035 | 1200 | 308314 |  |
| G3 | 635 | 394 | 1.57 | 8.2 | 0 | 0.95 | 0.36 | 2.94 | 1806 | 589 | 216 | 220727 |  |
| G3+pausa | 443 | 299 | 2.26 | 5.9 | 0 | 1.27 | 0.97 | 4.70 | 7292 | 1105 | 731 | 221758 | GC cada frame |
| G3+mapa | 196 | 153 | 5.11 | 9.6 | 0 | 2.92 | 1.61 | 11.45 | 23439 | 1072 | 699 | 221692 | <200 fps, GC cada frame |
| G3+inventario | 237 | 167 | 4.22 | 9.3 | 0 | 2.46 | 1.93 | 9.10 | 37515 | 1628 | 1252 | 222804 | GC cada frame |
| G3+opciones | 382 | 270 | 2.62 | 4.2 | 0 | 1.50 | 1.20 | 5.45 | 1714 | 1295 | 923 | 222138 |  |

Estado del mundo al abrir y cerrar cada pantalla (pantallas-jefe; `time` es el reloj del juego):

```
close - time=5.890 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.152 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open pausa time=5.890 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.152 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close pausa time=5.905 scale=0.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.152 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open - time=5.905 scale=0.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.152 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close - time=9.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.158 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open mapa time=9.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.158 y=11.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close mapa time=13.903 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.158 y=11.000 hp=5 hits=1] enemies[n=0 sum=0.000]
open - time=13.903 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.158 y=11.000 hp=5 hits=1] enemies[n=0 sum=0.000]
close - time=17.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=9.987 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
open inventario time=17.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=9.987 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
close inventario time=21.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.138 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
open - time=21.901 scale=1.00 boss[hp=100.00 x=28.500 y=10.000] golem[x=10.138 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
close - time=25.902 scale=1.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.842 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
open opciones time=25.902 scale=1.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.842 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
close opciones time=25.920 scale=0.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.928 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
open - time=25.920 scale=0.00 boss[hp=92.80 x=28.500 y=10.000] golem[x=9.928 y=11.000 hp=5 hits=2] enemies[n=0 sum=0.000]
```

Estado del mundo al abrir y cerrar cada pantalla (pantallas-guardian; `time` es el reloj del juego):

```
close - time=5.907 scale=1.00 boss[hp=100.00 x=36.497 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open pausa time=5.907 scale=1.00 boss[hp=100.00 x=36.497 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close pausa time=5.924 scale=0.00 boss[hp=100.00 x=36.497 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open - time=5.924 scale=0.00 boss[hp=100.00 x=36.497 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close - time=9.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open mapa time=9.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close mapa time=13.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open - time=13.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close - time=17.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
open inventario time=17.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=0] enemies[n=0 sum=0.000]
close inventario time=21.928 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
open - time=21.928 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
close - time=25.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
open opciones time=25.922 scale=1.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
close opciones time=25.941 scale=0.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
open - time=25.941 scale=0.00 boss[hp=100.00 x=22.000 y=3.000] golem[x=14.347 y=3.000 hp=5 hits=1] enemies[n=0 sum=0.000]
```

Estado del mundo al abrir y cerrar cada pantalla (pantallas-sala; `time` es el reloj del juego):

```
close - time=5.888 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open pausa time=5.888 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close pausa time=5.910 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open - time=5.910 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close - time=9.907 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open mapa time=9.907 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close mapa time=13.908 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open - time=13.908 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close - time=17.908 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open inventario time=17.908 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close inventario time=21.909 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open - time=21.909 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close - time=25.907 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open opciones time=25.907 scale=1.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
close opciones time=25.930 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
open - time=25.930 scale=0.00 boss[-] golem[x=1.750 y=6.000 hp=5 hits=0] enemies[n=1 sum=23.250]
```

## Antes | después

| Sección | fps antes | fps después | 1% low antes | 1% low después | ms máx antes | después | CPU main antes | después | GPU antes | después | GC B/frame antes | después |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P2 | 232 | 589 | 147 | 369 | 9.6 | 4.7 | 2.43 | 1.03 | 8.38 | 3.21 | 39714 | 1506 |
| B5 | 234 | 559 | 152 | 411 | 11.6 | 2.7 | 2.59 | 1.08 | 8.30 | 3.37 | 36786 | 1685 |
| B7 | 238 | 581 | 160 | 422 | 11.0 | 2.5 | 2.74 | 1.09 | 8.16 | 3.24 | 36588 | 1616 |
| M4 | 240 | 574 | 168 | 412 | 10.0 | 2.8 | 2.22 | 1.06 | 8.12 | 3.29 | 36020 | 1471 |
| G7 | 240 | 537 | 165 | 350 | 9.6 | 4.1 | 2.42 | 1.18 | 8.09 | 3.47 | 41180 | 1540 |
| L10 | 243 | 611 | 165 | 438 | 7.9 | 2.4 | 2.45 | 1.01 | 8.04 | 3.11 | 34961 | 1410 |
| S2 | 243 | 547 | 166 | 416 | 9.6 | 2.5 | 2.53 | 1.17 | 8.00 | 3.41 | 36956 | 1635 |
| L7 | 243 | 600 | 151 | 374 | 10.5 | 7.9 | 2.51 | 1.03 | 8.00 | 3.14 | 36112 | 1115 |
| K5 | 245 | 656 | 142 | 461 | 12.9 | 2.4 | 2.56 | 0.95 | 7.94 | 2.90 | 36217 | 1716 |
| B1 | 245 | 621 | 148 | 434 | 10.9 | 3.1 | 2.41 | 0.98 | 7.91 | 3.06 | 36916 | 1577 |
| (media de las 89 salas) | 258 | 667 | | | | | | | | | | |
| jefe-G11 | 250 | 599 | 155 | 386 | 11.1 | 8.2 | 2.57 | 1.04 | 7.77 | 3.12 | 31118 | 2098 |
| jefe-B10 | 260 | 650 | 162 | 426 | 10.5 | 7.9 | 2.33 | 0.93 | 7.47 | 2.89 | 32565 | 2152 |
| jefe-M3 | 253 | 666 | 157 | 433 | 10.1 | 5.2 | 2.21 | 0.93 | 7.69 | 2.81 | 33856 | 2954 |
| jefe-F6 | 268 | 704 | 157 | 453 | 11.6 | 7.6 | 2.41 | 0.91 | 7.23 | 2.65 | 32560 | 2343 |
| jefe-L8 | 252 | 687 | 153 | 427 | 10.5 | 5.3 | 2.33 | 1.00 | 7.73 | 2.66 | 33412 | 2571 |
| jefe-R9 | 262 | 687 | 160 | 430 | 12.0 | 6.7 | 2.19 | 0.91 | 7.45 | 2.72 | 34295 | 2633 |
| jefe-N2 | 262 | 693 | 160 | 432 | 10.2 | 5.5 | 2.16 | 0.88 | 7.44 | 2.69 | 34870 | 2514 |
| titulo | 162 | 569 | 127 | 408 | 9.2 | 2.9 | 2.81 | 1.03 | 12.16 | 3.30 | 8764 | 1145 |
| jefe-L8 | 252 | 662 | 153 | 390 | 10.3 | 5.4 | 2.34 | 1.00 | 7.75 | 2.76 | 36957 | 2504 |
| jefe-L8+pausa | 217 | 456 | 155 | 279 | 8.5 | 5.5 | 2.68 | 1.47 | 9.50 | 4.23 | 44610 | 7817 |
| jefe-L8+mapa | 134 | 196 | 107 | 152 | 11.2 | 9.4 | 4.24 | 3.25 | 16.87 | 11.25 | 78433 | 20860 |
| jefe-L8+inventario | 153 | 238 | 109 | 171 | 9.9 | 7.8 | 3.39 | 2.48 | 14.72 | 8.99 | 110140 | 37311 |
| jefe-L8+opciones | 200 | 383 | 171 | 283 | 6.6 | 4.0 | 2.84 | 1.69 | 10.56 | 5.16 | 33911 | 2457 |
| G3 | 260 | 635 | 154 | 394 | 11.6 | 8.2 | 2.41 | 0.95 | 7.44 | 2.94 | 30776 | 1806 |
| G3+pausa | 223 | 443 | 159 | 299 | 8.9 | 5.9 | 2.51 | 1.27 | 9.27 | 4.70 | 38892 | 7292 |
| G3+mapa | 137 | 196 | 106 | 153 | 10.7 | 9.6 | 3.95 | 2.92 | 16.59 | 11.45 | 77247 | 23439 |
| G3+inventario | 156 | 237 | 100 | 167 | 11.8 | 9.3 | 3.38 | 2.46 | 14.40 | 9.10 | 104942 | 37515 |
| G3+opciones | 206 | 382 | 164 | 270 | 8.7 | 4.2 | 2.75 | 1.50 | 10.24 | 5.45 | 27991 | 1714 |
| vsync-salas: G1 | 60 | 60 | 43 | 57 | 34.3 | 17.6 | 16.62 | 16.64 | 6.00 | 2.81 | 34936 | 2237 |
| vsync-salas: B3 | 60 | 60 | 56 | 57 | 17.7 | 17.6 | 16.57 | 16.64 | 6.40 | 2.89 | 32143 | 1661 |
| vsync-salas: L5 | 60 | 60 | 43 | 57 | 34.3 | 17.6 | 12.99 | 16.65 | 6.13 | 2.34 | 30846 | 483 |
| vsync-salas: F2 | 60 | 60 | 57 | 44 | 17.7 | 33.4 | 16.65 | 16.26 | 5.83 | 2.31 | 33094 | 345 |
| vsync-salas: R4 | 60 | 60 | 43 | 44 | 34.2 | 33.5 | 15.02 | 16.67 | 6.04 | 2.60 | 33577 | 415 |
| vsync-salas: N1 | 60 | 60 | 56 | 57 | 17.7 | 17.7 | 16.65 | 6.28 | 5.78 | 2.32 | 32638 | 1797 |
| vsync-jefe: jefe-L8 | 60 | 77 | 46 | 8 | 34.4 | 922.5 | 10.81 | 10.90 | 6.93 | 3.26 | 35563 | 3125 |

Memoria del recorrido: antes 399 → 940 MB; después 330 → 648 MB.

## Análisis (escrito a mano, 2026-12-06, rama `windows-rendimiento`)

### Resumen

- **Antes:** ninguna sala bajaba de 60 fps en el M4, pero toda la partida tenía tres problemas que en un portátil modesto sí
  pesan: el composite (contornos, paleta, luz de zona) se calculaba **por píxel de pantalla** (9 veces de más a 1080p,
  36 a 4K), el juego generaba **31–41 KB de basura por frame** (392 recolecciones en el recorrido) y la memoria **crecía
  sin parar**: +540 MB en un recorrido por todo el mundo (cada sala dejaba vivas sus mallas y materiales).
- **Después:** media de las 89 salas **258 → 667 fps**, 1% low peor sala 133 → 350 fps, GPU (Metal) ~7,7 → ~2,9 ms,
  título 162 → 569 fps, jefes 250–268 → 600–704 fps, basura 31–41 KB → 1–3 KB por frame, y la memoria ya no crece al
  volver a salas visitadas (ver «Memoria»). **El aspecto no cambia:** capturas píxel a píxel iguales (abajo).

### Arreglos hechos (sin cambiar el aspecto)

1. **Composite a baja resolución** (`PixelCameraRig.cs`, `NucleoComposite.shader`). Todo lo que calcula el composite
   depende solo del texel de baja resolución (640x360 + margen), pero se ejecutaba por cada píxel de la pantalla, con un
   bucle de hasta 96 colores de paleta en OKLab, la luz de zona y, en el título, un desenfoque con bucle. Ahora una cámara
   lo calcula una vez por texel en una textura de baja resolución y la cámara de pantalla solo la amplía (mismo escalado
   entero, mismo desplazamiento sub-texel). GPU por frame en el M4 7,4–8,4 → 2,3–3,5 ms; título 12,2 → 3,3 ms.
2. **Línea de comandos leída una vez** (`ZoneGame.Arg/ArgValue`, `TitleScreen.NoMenu`): `Environment.GetCommandLineArgs()`
   copia el array y sus cadenas en cada llamada y se preguntaba muchas veces por frame (HUD, OnGUI, SeatTick…).
   El perfil profundo (`--perfil`) lo señaló como el 80 % de la basura.
3. **Colores hex en caché** (`NucleoPalette.Hex`, `PixelUi.Hex`, `ZoneLight.Lin`): se parseaban cada frame con `"#" + hex`.
4. **`useGUILayout = false`** en `ZoneGame`: toda la interfaz se pinta a mano (PixelUi), así que el evento Layout de IMGUI
   recorría todo el HUD y los menús por nada.
5. **Fuga de mallas y materiales al cambiar de sala** (`ZoneGame.Rendimiento.cs`, `UnloadTick`): destruir el GameObject de
   la sala no destruye sus `Mesh`/`Material` creados en ejecución. Prueba G1→G5 cinco veces: antes 608 → 5 665 mallas y
   207 → 604 materiales; después se queda en 330–545 mallas y 175–217 materiales. Ahora, el frame después de cambiar de
   sala, `Resources.UnloadUnusedAssets` libera lo que ya nada referencia (asíncrono, bajo el fundido de la puerta). Coste:
   +3–8 ms en el frame de carga (ya tapado por el fundido).
6. **Excepción en cada frame tras una sala inundada** (`UnderwaterFx.Configure`): al pasar a una sala seca, los grumos de
   limo seguían vivos y leían `look` (nulo): 1 864 `NullReferenceException` seguidas en el recorrido (L8 → F2). Ahora los
   grumos mueren con la sala. 0 excepciones en el recorrido de después.
7. **Windows, primera ventana** (`SettingsStore.FitFirstWindow`, solo en el player de Windows): la ventana por defecto de
   1920x1080 no cabe en un portátil 1920x1080 con barra de título y de tareas; en el primer arranque (sin modo elegido)
   se abre con el mismo tamaño que elegiría Opciones (`GameSettings.WindowSize`). macOS no cambia.

**Comprobación visual.** Mismas salas (G1, G3, B3, L5, F2, R4, N1, K5, M3) con la build de antes y la de después, por el
mismo recorrido determinista (`-nucleoTour`), comparadas píxel a píxel a 1920x1080: G1, G3 y L5 idénticas (0 píxeles);
en las otras cambian 504–3 276 píxeles, y dos corridas de la **misma** build de antes difieren igual o más (504 en F2 y K5,
6 129 en B3): es la animación del corazón del HUD y de algún bicho, que van con tiempo real. Mapa, inventario y pausa: 0
píxeles distintos. Capturas en `Builds/comparar-vis/` (no se suben).

### Pantallas abiertas: ¿se para el mundo? (pregunta del desarrollador)

Medido con `-nucleoPerfModals` (pausa, mapa, inventario y opciones 4 s cada una, en las peleas L8 y G11 y en la sala G3)
y revisado en el código:

- **Pausa y Opciones: sí, el mundo se para del todo.** `Time.timeScale = 0`: el reloj del juego avanza solo el primer
  frame (5,894 → 5,917 s en 4 s reales) y el jefe, los enemigos y el gólem siguen en la misma posición y vida. Enemigos,
  jefes, proyectiles, física (FixedUpdate no corre), animaciones y los shaders con `_Time` (agua, hierba, rayos, nubes) se
  congelan. Siguen, a propósito: la música y los sonidos ya lanzados (NucleoAudio usa tiempo real), las animaciones del
  HUD (vida, barra del jefe) y el propio menú. Ningún golpe entra (contador de golpes igual al abrir y al cerrar).
  Coste: +0,7 ms por frame en el M4 (la pausa pinta ~500 draw calls de IMGUI encima del mundo, que sigue dibujándose).
- **Mapa e inventario: no, el mundo sigue.** Es el diseño actual, al estilo Hollow Knight (`ZoneGame.MapKeys`): el reloj
  avanzó 4 s con cada uno, el gólem se queda quieto (`MapHeld` anula la entrada del jugador) y el jefe se movió (G11:
  x 36,5 → 22,0) y **le dio un golpe con el inventario abierto** (`hits` 0 → 1). El «recogerse» sí se congela
  (recogerse.md). **Decisión del desarrollador:** si el mapa y el inventario deben pausar como la pausa, es un cambio de
  una línea (`Time.timeScale = paused || showMap ? 0 : …`); no lo he hecho porque es diseño, no un fallo.
- **Coste del mapa y del inventario: lo más caro del juego ahora.** Con el mapa abierto el frame pasa de 1,5 a 5,0–5,4 ms
  (GPU 11–12 ms en Metal) y el inventario a 4,1–4,4 ms; además generan 21–37 KB de basura por frame y 1 900–2 400 draw
  calls (cada letra e icono de PixelUi es un draw call de IMGUI). En el M4 siguen a 185–245 fps; en un portátil es el
  primer sitio donde notaría bajadas (estimación). Recomendación abajo.
- **Entrada:** en el código no hay fuga: la pausa pone `InputLocked`, el mapa `MapHeld`, y la tecla que cierra un menú no
  llega al gólem (`pauseUnlockFrame`, `mapClosedFrame`, `panelUnlockFrame`). Los pilotos de QA (`ScriptInput`) se saltan
  esos bloqueos a propósito, por eso en la corrida el gólem del piloto se movió con el inventario abierto: es del piloto,
  no del jugador. **No probado con teclas reales.**

### Memoria

- Dentro de una zona ya no crece (G1–G5 cinco veces: estable). En el recorrido completo pasa de 330 a 648 MB (antes 343 →
  940 MB): lo que queda sube al entrar por primera vez en una zona o en la sala de un jefe (M2–M3, F6, K5, R9) y se queda
  en cachés (el heap gestionado pasa de 42 a 166 MB). No es una fuga por sala, pero conviene revisar qué guarda cada jefe
  al salir de su sala (recomendación).

### Estimación para un portátil Windows modesto (es una estimación, no una medida)

- **Salas:** 446–1 364 draw calls (media 731), 228–359 SetPass, hasta ~466 000 triángulos, todo dibujado dos veces (color
  y normales) más el mapa de sombras de 2048. En D3D11 son ~1–3 ms de CPU de render en un portátil: bien.
- **GPU:** en el M4, ~2,3–3,5 ms por frame (Metal, `FrameTimingManager`). Una Iris Xe tiene más o menos la mitad de
  potencia: ~5–7 ms, holgado para 60 fps. Una UHD 620 (portátiles viejos) es ~8–10 veces más lenta: ~20–30 ms, **justo o
  por debajo de 60 fps a 1080p**. Antes del arreglo del composite habría estado en ~60–80 ms (15 fps). A 1440p/4K el
  arreglo ahorra todavía más (el composite ya no crece con la pantalla).
- **Mapa e inventario:** 1 900–2 400 draw calls de IMGUI: el riesgo más claro en CPU (estimado 5–15 ms en D3D11).

### Otras observaciones

- **vsync (ajustes reales):** `ZoneGame.Awake` pone `vSyncCount = 1` y `targetFrameRate = 60` (con vsync, Unity ignora el
  segundo). Medido con la ventana oculta (`open -g -j`) no es fiable: media 60 fps pero frames de 33 ms y, en la pelea,
  frames de ~9 ms (vsync no se aplica a una ventana tapada) y una parada de 0,9 s (Metal esperando la ventana). Hay que
  mirarlo con la ventana visible. En monitores de 120/144 Hz el juego irá a 120/144 fps con vsync 1.
- **Un pico de 197 ms** en G11 con el jefe despierto, al empezar su primera embestida; repetida la misma pelea no salió.
  Parece del sistema (ventana oculta) o un primer uso (shader/PSO); no confirmado.
- **Carga de sala** (LoadRoom síncrono): mediana ~50 ms, P2 355 ms, salas de jefe 100–140 ms; queda bajo el fundido.
- **Arranque:** 3,1 s desde `open` hasta el primer frame del título; el primer frame cuesta ~2,5 s (construcción del
  mundo en `Awake`).

### Recomendaciones (no hechas)

1. *(Hecho: dibujo en caché, sección de abajo.)* **Mapa e inventario sin IMGUI por letra:** pintar el mapa en una textura o malla que solo se rehaga cuando cambia
   (sala, cursor, página), y quitar la basura por frame de su dibujo. Es lo más caro del juego ahora.
2. **Texto de PixelUi agrupado:** cada letra (y su sombra) es un draw call; agrupar el HUD en una malla por frame
   bajaría ~500 draw calls en pausa y menús.
3. **Sombras:** distancia 80 m y mapa de 2048 para una vista lateral; ajustarlas a lo que ve la cámara bajaría GPU,
   pero puede cambiar el borde de las sombras: probar con comparación antes | después.
4. **Calentar shaders** al arrancar (colección de variantes) para evitar tirones la primera vez que sale un efecto, sobre
   todo en D3D11/D3D12.
5. **Cachés de jefes y zonas:** revisar qué se queda en memoria al salir (heap 42 → 166 MB en el recorrido).
6. **Decidir** si mapa e inventario pausan el mundo (ver arriba). *Hecho: pausan (sección «Mapa e inventario: pausan…» abajo).*
7. **Windows:** icono de la aplicación (no hay ninguno: Windows mostrará el de Unity), y el exe sin firmar hará que
   SmartScreen avise al abrirlo la primera vez.

### Qué NO se ha verificado

- **No se ha ejecutado en Windows** (no hay Windows ni wine aquí): la build compila, sus shaders compilan para D3D11 y
  D3D12 sin errores y el zip está completo, nada más.
- La medida con vsync y ventana visible, la entrada con teclas reales durante los menús, el sonido (va silenciado) y el
  rendimiento real en un portátil con gráfica integrada (todo lo de arriba sobre portátiles es estimación).


## Mapa e inventario: pausan y se dibujan en caché (2026-12-06, rama `menus-pausa`)

**Decisión del desarrollador aplicada:** el mapa (páginas Zona y Mundo) y el inventario paran el mundo igual que la pausa.

### Qué para cada pantalla

| Pantalla | Mundo debajo | Notas |
|---|---|---|
| Pausa, Opciones (y Controles/Logros desde ella) | parado (ya lo estaba) | sin cambios de lógica; la pausa ahora se dibuja en caché |
| Mapa (Zona, Mundo) e inventario | **parado (nuevo)** | `ModalPause`: `timeScale` 0 como la pausa; música y animaciones del menú siguen en tiempo real; ningún golpe entra; el gólem sigue retenido el frame después de cerrar (B del mando también es Carga); el reloj de capturas sigue corriendo |
| Mapa abierto con `-nucleoMap` (capturas, galerías, tráiler) | sigue andando, como antes | es una «foto» de QA: así las capturas salen iguales |
| Panel de poder nuevo | parado (ya lo estaba) | sin cambios |
| Altar (vetas), red de raíces, taller del amigo | sigue andando (sin cambios) | solo se abren descansando en un altar o junto al amigo; en los datos ninguna sala con altar tiene enemigos ni jefe y el gólem está bloqueado; el fuego y el agua siguen, como los bancos de Hollow Knight. **Pregunta abierta:** ¿también deben parar? |
| Diálogo e inscripciones | sigue andando (sin cambios) | son texto dentro del mundo, como en Hollow Knight; el diálogo bloquea al gólem |
| Mapa desde la pausa | no existe | con el mapa abierto Esc lo cierra sin abrir la pausa |

También quedan parados bajo el mapa el golpe final de un jefe (cámara lenta, antes solo miraba la pausa) y las reliquias (no se recogen con el mapa abierto).

Comprobado con `-nucleoPerfModals` (`menus-despues/*.log`): al abrir el mapa o el inventario el reloj del juego avanza solo el frame de apertura y luego `scale=0.00`; jefe, enemigos, vida y contador de golpes iguales al abrir y al cerrar (antes, en G11 el jefe se movía y le daba un golpe al gólem con el inventario abierto).

### Dibujo en caché (mismo aspecto)

Cada letra, cada capa de color de un icono y cada capa de los marcos de piedra de PixelUi era una llamada de IMGUI por frame. Ahora el mapa, el inventario y la pausa **graban** sus llamadas: las fijas se pintan una vez en una textura sRGB del tamaño de la pantalla y solo se repintan si alguna cambia (otra página, otra selección, el coloreado de una sala); las que se mueven solas (cursores, el parpadeo del gólem) se pintan encima cada frame, en su orden (`PixelUi.Cache.cs`, `UiLayerPlan`). La piedra del panel es opaca, así que se copia sin mezclar (shader `NucleoUiLayer`; el camino de texturas de IMGUI añadía una codificación sRGB de más) y la textura se pinta en la misma orientación que la pantalla para que el rasterizador redondee igual. Además, el mapa ya no recalcula en cada evento lo que no cambia (posiciones de las salas, grupos de casillas, enlaces del mundo) y el inventario solo rehace sus casillas y textos si cambia algo del estado que lee. `-nucleoUiDirect` dibuja como antes (comparaciones A/B).

**Capturas:** `tools/qa/menus-cache-manifiesto.txt` (14: mapa de zona con pocas y muchas salas, purificadas, Bosque, inglés; mundo parcial y completo; inventario inicial, con rastros, a medias y completo con distintos objetos elegidos; pausa; opciones), build de main frente a esta rama, píxel a píxel a 1920x1080: fuera de los elementos que se animan con el reloj real (cursor de pestaña, cursor del mapa, parpadeo del gólem, cursor de casilla, cursor de la pausa) **0 píxeles distintos**. Dentro de esos elementos cambian 243–1 305 píxeles, igual que entre dos corridas de la misma build de main (la animación depende del momento real de la captura).

### Antes | después (Apple M4, ventana oculta, sin límite de fps)

Corridas `menus-antes` (app de main) y `menus-despues` (esta rama) con `tools/qa/rendimiento.sh --only pantallas` (ahora también F6). La app de main no tiene los contadores de hilo principal separados: su «CPU main» es el frame entero.

| Sección | fps | ms medio | CPU main ms | GC B/frame | draw calls |
|---|---|---|---|---|---|
| G3 (sala normal) | 664 → 636 | 1.51 → 1.57 | 1.50 → 0.95 | 1815 → 1859 | 589 → 590 |
| G3+mapa | 206 → 601 | 4.83 → 1.66 | 4.83 → 1.24 | 23407 → 11541 | 1072 → 589 |
| G3+inventario | 249 → 599 | 4.00 → 1.67 | 4.00 → 1.28 | 36554 → 5731 | 1628 → 500 |
| G3+pausa | 467 → 594 | 2.14 → 1.68 | 2.14 → 1.14 | 7187 → 7258 | 1105 → 750 |
| jefe-L8 | 696 → 663 | 1.44 → 1.51 | 1.44 → 1.07 | 2550 → 2590 | 1264 → 1269 |
| jefe-L8+mapa | 209 → 573 | 4.78 → 1.75 | 4.78 → 1.74 | 20830 → 8811 | 1872 → 1361 |
| jefe-L8+inventario | 255 → 580 | 3.91 → 1.72 | 3.91 → 1.72 | 35916 → 6268 | 2418 → 1261 |
| jefe-L8+pausa | 481 → 621 | 2.08 → 1.61 | 2.07 → 1.45 | 7845 → 8080 | 1858 → 1529 |
| jefe-G11 | 575 → 548 | 1.74 → 1.82 | 1.74 → 1.09 | 2553 → 2799 | 1215 → 1207 |
| jefe-G11+mapa | 198 → 517 | 5.05 → 1.93 | 5.05 → 1.72 | 22090 → 8969 | 1802 → 1280 |
| jefe-G11+inventario | 230 → 508 | 4.33 → 1.97 | 4.33 → 1.72 | 36364 → 6156 | 2343 → 1208 |
| jefe-G11+pausa | 425 → 528 | 2.35 → 1.89 | 2.35 → 1.45 | 7582 → 7800 | 1712 → 1356 |
| jefe-F6 | 661 → 627 | 1.51 → 1.59 | 1.51 → 1.01 | 2917 → 2731 | 906 → 907 |
| jefe-F6+mapa | 203 → 591 | 4.92 → 1.69 | 4.92 → 1.52 | 18476 → 9224 | 1445 → 947 |
| jefe-F6+inventario | 244 → 594 | 4.09 → 1.68 | 4.09 → 1.59 | 36594 → 6171 | 2001 → 864 |
| jefe-F6+pausa | 461 → 588 | 2.17 → 1.70 | 2.17 → 1.27 | 7835 → 8063 | 1494 → 1139 |

- Mapa e inventario: de 4–5 ms a 1,7–2,0 ms por frame (×2,5–3), draw calls a la mitad o menos, basura de 21–37 KB a 6–11 KB por frame. Ahora cuestan **lo mismo que la sala de debajo** (+0,1–0,2 ms); no bajan de ella porque el mundo, aunque parado, se sigue dibujando detrás.
- Pausa: 2,1–2,4 → 1,6–1,9 ms. Opciones no ha cambiado (2,5–3 ms, ~2 000 draw calls): es la siguiente candidata a la misma caché.
- Las salas sin pantalla no cambian (las diferencias de ±0,1 ms son ruido entre corridas).
- El primer frame que se abre el mapa en una partida tarda ~60 ms antes y después (se crean las texturas de las salas); la pausa 17–21 → 21–25 ms la primera vez (crea su textura). No es de esta rama arreglarlo.

### Qué NO se ha verificado

- Teclado y mando reales al abrir y cerrar el mapa (la retención de un frame del gólem está probada en tests, no a mano).
- El sonido (va silenciado): la música debería seguir bajo el mapa como bajo la pausa.
- La medida en Windows / gráfica integrada.

## Mapa e inventario más baratos que una sala (2026-12-07, rama `mapa-pausa`)

El mapa y el inventario ya paraban el mundo (sección de arriba, `ModalPause`), pero seguían costando lo mismo que la sala de debajo: el mundo, aunque quieto, se volvía a pintar entero cada frame (500–1 300 draw calls), y las páginas generaban 6–11 KB de basura por frame. Objetivo del roadmap: más baratos que un frame de juego, sin basura propia, mismo aspecto.

### Qué se ha hecho

1. **El mundo parado se pinta una vez** (`PixelCameraRig.Hold`, regla en `WorldHold`, con tests): con el mapa o el inventario abiertos (y el mundo parado) las cámaras del mundo pintan un frame más y luego descansan; la textura de baja resolución se queda con esa imagen y solo la cámara de pantalla la amplía. Mismos píxeles (a escala de tiempo 0 nada se mueve). Si la ventana cambia de tamaño, se vuelve a pintar una vez. No se aplica a la pausa (Opciones puede cambiar el aspecto del mundo) ni al mapa de QA `-nucleoMap` (ahí el mundo sigue). `-nucleoWorldLive` lo desactiva (comparaciones A/B).
2. **Sin basura de las páginas** (perfil profundo `rendimiento.sh --perfil`, ahora con `perfil-mapa`, `perfil-mundo` y `perfil-inventario`): el estado de cada sala (purificada, corrupta), las salas vistas y los nombres se guardan mientras no cambie nada de lo que vigila `StateSignature` (y se rehacen al volver a abrir el mapa); la página Mundo repite sus dibujos de una lista (`PixelUi.Memo`) en vez de recalcular bloques, enlaces y cajas cada frame; la línea de controles, las pestañas, los textos «3 / 7» del inventario y los puntos de las grietas se calculan una vez; fuera los arrays de tuplas por frame, la clave «nombre|locked» de los iconos y la lambda de `MapColorsDef.Find`.
3. **Lectura de teclas sin basura** (toda la partida): `ControlMap` ya no hace `Enum.ToString` ni crea listas por cada tecla leída (`KeysInto`, nombres en caché, arrays de menú estáticos), los botones del mando se buscan una vez, las claves de nombres de sala y zona se construyen una vez, y `VetaLoadout.Modifiers`, `VetaCatalog.Find` y el ámbar del HUD dejan de crear iteradores, lambdas y cierres cada frame.
4. **`UiLayerPlan.Split`**: comprobación previa con la caja que envuelve a los dibujos que se mueven (el bucle por pares era O(n²) con ~500 dibujos); mismo resultado (test contra la regla por pares).

### Antes | después (Apple M4, ventana oculta, sin límite de fps)

`tools/qa/rendimiento.sh --only pantallas`, corridas `mapa-antes` (app de main) y `mapa-despues` (esta rama). Cada pantalla 4 s; `+mundo` es la página Mundo del mapa (nueva en la corrida; main no la sabe abrir, por eso sin «antes»; antes costaba como `+mapa`).

| Sección | fps | ms medio | CPU main ms | GPU ms | GC B/frame | draw calls | SetPass |
|---|---|---|---|---|---|---|---|
| G3 | 632 → 631 | 1.58 → 1.58 | 0.96 → 0.96 | 2.96 → 2.97 | 1918 → 469 | 592 → 593 | 216 → 216 |
| G3+mapa | 600 → 1632 | 1.67 → 0.61 | 1.22 → 0.60 | 3.12 → 0.36 | 11271 → 447 | 591 → 188 | 213 → 188 |
| G3+mundo | – → 1633 | – → 0.61 | – → 0.60 | – → 0.37 | – → 478 | – → 188 | – → 188 |
| G3+inventario | 596 → 1195 | 1.68 → 0.84 | 1.34 → 0.83 | 3.13 → 0.51 | 5721 → 443 | 502 → 101 | 126 → 101 |
| G3+pausa | 590 → 591 | 1.70 → 1.69 | 1.13 → 1.11 | 3.25 → 3.26 | 7158 → 5263 | 748 → 748 | 372 → 372 |
| jefe-L8 | 641 → 645 | 1.56 → 1.55 | 1.08 → 1.07 | 2.82 → 2.81 | 2570 → 1251 | 1251 → 1249 | 444 → 444 |
| jefe-L8+mapa | 588 → 1112 | 1.70 → 0.90 | 1.70 → 0.89 | 2.02 → 0.57 | 8923 → 1245 | 1362 → 455 | 478 → 455 |
| jefe-L8+mundo | – → 1106 | – → 0.90 | – → 0.90 | – → 0.57 | – → 976 | – → 455 | – → 455 |
| jefe-L8+inventario | 555 → 894 | 1.80 → 1.12 | 1.80 → 1.12 | 1.82 → 0.61 | 6309 → 1258 | 1297 → 368 | 391 → 368 |
| jefe-L8+pausa | 605 → 607 | 1.65 → 1.65 | 1.35 → 1.32 | 2.97 → 2.98 | 7946 → 5922 | 1527 → 1518 | 637 → 637 |
| jefe-G11 | 535 → 555 | 1.87 → 1.80 | 1.11 → 1.09 | 3.49 → 3.37 | 2837 → 1423 | 1191 → 1171 | 457 → 457 |
| jefe-G11+mapa | 504 → 1216 | 1.98 → 0.82 | 1.69 → 0.82 | 3.62 → 0.51 | 8681 → 1192 | 1281 → 455 | 486 → 455 |
| jefe-G11+mundo | – → 1220 | – → 0.82 | – → 0.82 | – → 0.50 | – → 1036 | – → 455 | – → 455 |
| jefe-G11+inventario | 467 → 950 | 2.14 → 1.05 | 2.09 → 1.05 | 2.71 → 0.62 | 6271 → 1419 | 1191 → 368 | 397 → 368 |
| jefe-G11+pausa | 517 → 526 | 1.93 → 1.90 | 1.42 → 1.35 | 3.64 → 3.60 | 7644 → 6461 | 1353 → 1365 | 645 → 645 |
| jefe-F6 | 651 → 655 | 1.54 → 1.53 | 0.98 → 0.95 | 2.83 → 2.83 | 2927 → 1582 | 861 → 857 | 379 → 379 |
| jefe-F6+mapa | 616 → 1234 | 1.62 → 0.81 | 1.52 → 0.80 | 2.74 → 0.49 | 9257 → 1178 | 989 → 351 | 400 → 351 |
| jefe-F6+mundo | – → 1293 | – → 0.77 | – → 0.77 | – → 0.46 | – → 1337 | – → 351 | – → 351 |
| jefe-F6+inventario | 576 → 971 | 1.74 → 1.03 | 1.74 → 1.03 | 1.77 → 0.61 | 6305 → 1219 | 858 → 264 | 313 → 264 |
| jefe-F6+pausa | 613 → 613 | 1.63 → 1.63 | 1.17 → 1.15 | 3.07 → 3.05 | 8074 → 6067 | 1015 → 1015 | 551 → 551 |

- **Mapa y Mundo:** 1,6–2,0 → 0,6–0,9 ms por frame; ahora cuestan **la mitad que la sala de debajo** (1,5–1,8 ms). GPU 2–3,6 → 0,4–0,6 ms. Draw calls de 590–1 360 a 188–455 (lo que queda es el HUD y la propia interfaz).
- **Inventario:** 1,7–2,1 → 0,8–1,1 ms, también por debajo de la sala.
- **Basura:** mapa 8,7–11,3 KB → 0,4–1,3 KB por frame, inventario 5,7–6,3 KB → 0,4–1,4 KB: lo mismo que la sala parada debajo. Lo que queda **no es del mapa**: son los ticks del juego que siguen corriendo con el mundo parado (perfil: `GiantController.Update`, `RoomLife.Critters`, `GolemLife.Gaze`, `TickBarriers`, `ThrowTick`, ~0,5 KB). No es cero; la parte del mapa sí (en el perfil solo quedan ~40 B de `EndLayer`).
- **Salas y jefes sin pantalla:** la basura baja también (G3 1,9 → 0,5 KB, jefes 2,6–2,9 → 1,3–1,6 KB por frame) por la lectura de teclas; el tiempo de frame no cambia.
- **Pausa:** igual (no se toca su dibujo; basura 7–8 → 5–6 KB por la lectura de teclas). Opciones y pausa siguen siendo candidatas a lo mismo.
- **El mundo parado:** al abrir el mapa o el inventario el reloj del juego avanza solo el frame de apertura y después `scale=0.00` (logs `mapa-despues/*.log`, no se suben).

**Mismo aspecto.** `tools/qa/mapa-pausa-manifiesto.txt`, capturas a 1920x1080 en `production/qa/evidence/mapa-pausa/` (`comparacion/`: main | rama; `comparacion-mundo-guardado/`: «antes» = mundo guardado, «después» = `-nucleoWorldLive`; `n2/`: la Sombra, roadmap 0o): mapa de zona, página Mundo e inventario, en español e inglés. (a) Main frente a la rama con el mapa de QA: 0 píxeles distintos en zona ES y Mundo EN; en las otras cambian 243–1 836 píxeles, todos dentro del cursor de pestaña y del cursor de casilla, que respiran con el reloj real (recortes comparados a ojo: es el cursor en su otra fase). (b) La rama con el mapa abierto como el jugador (`-nucleoMapPlay`, mundo guardado) frente a lo mismo con `-nucleoWorldLive` (mundo pintado cada frame): 0 píxeles distintos en 4 de 6; en las otras dos, 243–252 píxeles en el cursor de pestaña.

**No verificado:** teclado y mando reales abriendo y cerrando el mapa (probado en tests y con los pilotos), el sonido (todo silenciado), Windows y gráficas integradas, y un cambio de tamaño de ventana con el mapa abierto (el código vuelve a pintar el mundo una vez; sin probar a mano).
