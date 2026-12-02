# Trabajo de la noche (2026-12-02) — lista viva

Pedido por el desarrollador. Orden de trabajo; se marca al hacerse. Decisiones en `design/concepto.md`.

1. [x] Aspecto hacia `docs/referencias/idea-grieta-final.png`: fondo por capas, tierra bajo la hierba, vegetación en primer
       plano (CC0: Quaternius Stylized Nature MegaKit), paleta turquesa con acentos cálidos.
2. [x] Partículas por sala: luciérnagas, niebla, gotas que caen del techo.
3. [x] Altares de descanso: el gigante se encaja en el altar, se colapsa y se ilumina conectando con la energía del
       planeta (vetas del suelo que se encienden). Único sitio donde se cambian las mejoras.
4. [x] Jefes y minijefes cierran la sala hasta vencerlos; recompensa presentada.
5. [x] Mejoras equipables (como amuletos/rosarios): diseño + implementación básica; solo se cambian en altares.
6. [x] Pantalla de progreso (habilidades, recuerdos, mejoras, mapa).
7. [x] Sonido (sintetizador de Pilgrim): ambiente por sala (agua fluyendo donde hay agua, goteo), música de jefe, sonido para cada ataque y acción, conversaciones estilo Hollow Knight (sílabas sintetizadas por personaje, sin voces); flag de silencio.
6b. [x] Mapa: visitadas, vistas sin visitar (tenues), pasos bloqueados con lo que los bloquea, posición actual.
8. [ ] Más zonas: Bosque Hundido (diseño, validación, construcción), luego las siguientes.
2b. [x] Efectos de ataques e impactos con pixelfx (MIT, github.com/patch-gg/pixelfx): exportar hojas de sprites de
       golpe al suelo, aterrizaje pesado, impacto, polvo, ondas, roturas; reproducirlos como láminas en el mundo a la
       escala de la resolución baja (la paleta los ajusta). Crédito MIT en Assets/Art/CREDITS.md.
9. [x] Guion gráfico del prólogo para revisar: `design/narrativa/prologo-guion-grafico.md`.
10. [x] Quitar pistas cuando algo bloquea (como Hollow Knight).
9. [x] Menú de inicio con 3 ranuras de guardado (cada una con su % completado, zona, tiempo y progresión propia).
10. [x] Capas de vida por bioma (design/arte/capas-de-vida.md): contrato de huecos, Biomes/grieta.json y bosque.json.

## Pendiente tras la noche (2026-12-02)
- Bosque: jefa probada solo hasta el primer ataque; falta pasar el combate entero con piloto. Las vetas solo cambian números del motor, vida y daño: faltan los efectos especiales (aura, Savia, Quietud, luciérnagas, onda al caer, combos).
- Setas secretas en La Grieta (1–2) para volver con SETAS.
- Voz del amigo en los diálogos (sílabas) — en curso.
- Sonido sin escuchar: revisar volúmenes (boss_slam bajo).

## Después de lo actual (decidido 2026-12-02)
- Probar Blender + MCP (sin integraciones de IA generativa) con UNA pieza: borde de roca de La Grieta o rasgos propios del gólem. Si mejora claramente, adoptarlo como tubería: kits CC0 → Blender (adaptar, no inventar) → juego.
