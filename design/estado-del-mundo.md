# Estado del mundo (índice corto, 2026-12-04)

Una línea por zona: salas, jefe, qué se gana, música y si se ha recorrido en juego. Lo construido manda:
fuentes `tools/design/salas_<zona>.py`, `Assets/Nucleo/Data/audio-mix.json` (`zoneMusic`, `bossMusic`),
`production/qa/recorrido-mundo.md` (piloto en juego), `production/qa/jefes.md` (piloto de combates). Llaves y orden:
`design/mapa/puzzle-del-mundo.md` (§ 14). Enemigos y jefes: `docs/enemigos.md`.

**86 salas en 11 zonas** (83 sin el Pueblo). 7 jefes. 10 poderes (`Completion.Abilities`). El % de completado cuenta
130 cosas (`production/qa/revision.md`).

| Zona | Salas | Jefe | Da (poderes y lo principal) | Música de zona / de jefe | Recorrido en juego |
|---|---|---|---|---|---|
| **Pueblo** (P) | P1–P3 (3) | — | prólogo | `prologue_theme` | sí: prólogo en el pase (`pase.sh`) |
| **La Grieta** (G) | G1–G13 (13; G13 descanso) | G11 Guardián de la grieta (gólem guardián) | PURIFICAR (G1), LIANAS (G6), INSCRIPCION → LEER (G9 y el amigo), MEMORIA_1 (G9); G11 da el ESQUIVE (roadmap 0ab); la veta *Corteza* está en el altar del fondo de G12 | `theme_grieta` / `boss_guardian` | sí: recorrido G1 → B1 del pase; G3, G4, G6, G7 cruzadas en el tramo de Sima |
| **Bosque Hundido** (B) | B1–B13 (13; B13 descanso) | B10 Guardiana del bosque (`ForestGuardian`) | PISOTON y MEMORIA_2 (B8), CORAZON (B6, estado de zona), SETAS (B10) | `theme_bosque` / `boss_guardiana` | sí: G1 → B1 del pase; B1–B4, B12, B13 cruzadas en el tramo de Sima (B12 con un atasco del piloto, corregido sin re-ejecutar) |
| **Lagos Turquesa** (L) | L1–L8, L10–L13 (12; L11 y L12 descanso; L9 no existe) | L8 Serpiente de cristal | AGUA (L4), MEMORIA_3 (L6), FUERZA (L8) | `theme_lagos` / `boss_serpiente` | sí, las 12 |
| **Aguas muertas** (M) | M0–M6 (7) | M3 El Ahogado | LANZAR (M3) | `theme_aguas` / `boss_ahogado` | sí salvo M2 de izquierda a derecha (cuerpo atascado a medio salir del agua: en estudio, rama agua-borde) |
| **Los Hornos** (F) | F1–F9 (9) | F6 El Capataz | CARGA (F6) | `theme_hornos` / `boss_capataz` | sí, las 9 |
| **La Sima** (S) | S1–S7 (7) | — | muro de S1 (estado), esquirla en S2 | `theme_sima` | sí (S7 arreglada: raíces bajo la puerta) |
| **La Cornisa** (K) | K1–K8 (8) | — | TREPAR (K6) | `theme_cornisa` | sí (9/9; K5 dintel arreglado) |
| **Las Ruinas** (R) | R1–R9 (9) | R9 Último Centinela | MEMORIA_4 (R9) | `theme_ruinas` / `boss_centinela` | sí salvo R2 tramo 2 (atasco del piloto en saltos de pared) |
| **El Pozo** (H) | H1–H2 (2) | — | paso al Núcleo (sello 'Q' en K5: LEER y los 4 recuerdos) | `theme_nucleo` (usa el bioma del Núcleo) | sí (3/3; el sello 'Q' no se construía: arreglado) |
| **El Núcleo** (N) | N1–N3 (3) | N2 Sombra del núcleo | FINAL (N3) | `theme_nucleo` / `boss_sombra` (3 fases) | sí (4/4) |

Cada jefe tiene tema de fase 2 (`boss_<jefe>_2`); la Sombra además fase 3 (`boss_sombra_3`).

## Verificación: qué está comprobado y qué no

- **Recorrido en juego (2026-12-04):** todas las zonas. Pendientes solo M2 de izquierda a derecha (en estudio) y
  R2 tramo 2 (atasco del piloto). Detalle en `production/qa/recorrido-mundo.md`.
- **Alcance teórico:** el validador (`tools/design/mundo_recorrido.py`) alcanza las 83 salas y el final desde G1. Desde el
  2026-12-04 el validador centra el cuerpo en la liana y usa el salto real (1,66 m), como el juego.
- **Jefes:** los 5 jefes nuevos cargan y se vencen con el piloto (`production/qa/jefes.md`); G11 y B10 no se pueden
  medir con él. Ninguno jugado a mano. Decisión 2026-12-04: castigar quedarse pegado (vida igual), pendiente de hacer.
- **Música y sonidos:** temas propios por zona y de jefe; **ninguno escuchado** por una persona.
