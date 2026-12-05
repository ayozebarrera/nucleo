# Roadmap: lista de pendientes

> Lista viva del juego. Se actualiza en cada hito, para no perder nada si se corta la sesión.
> Última actualización: 2026-12-04.
> Estados: **[en marcha]**, **[siguiente]**, **[cola]**, **[decide el desarrollador]**, **[jugar/escuchar]**.

## 1. Más vida en el mundo (aprobado por el desarrollador el 2026-12-04, los 6 puntos)

1. **El mundo reacciona al gólem**: **HECHO** y fusionado. Lo flojo:
   - los vencejos usan el modelo del murciélago;
   - los escarabajos y los restos se ven poco en lo oscuro;
   - los murciélagos colgados se confunden con raíces.

   Estas tres cosas se arreglan dentro del punto 3, la fauna de cada zona. Lo que hace:
   - la vegetación se dobla a su paso y vuelve;
   - caen polvo y hojas al aterrizar fuerte y con el pisotón;
   - bichos pequeños huyen y vuelven;
   - pájaros y murciélagos se espantan;
   - polillas acuden a la luz del núcleo.

   Los datos van en `vida.json`, pensado para ampliarlo con las especies de cada zona.
2. **Purificar se nota en el mundo** **[hecho en la rama `mundo-vivo-ac`; falta pasar `pase.sh` (bloqueado por disco) y fusionar]**. Queda sin hacer: el anillo de la ola de zona, el agua que se aclara, los ecos en G1 y los ciervos del Bosque. Los cambios son sutiles (rama `mundo-vivo-ac`, junto con el punto 6; los enemigos reaparecen como hasta ahora hasta que decida el desarrollador):
   - una sala purificada recupera vida poco a poco (flores, luciérnagas, agua clara);
   - al vencer al jefe cambia toda la zona (luz, niebla, música, fauna).

   Diseño hecho en `design/narrativa/mundo-vivo.md` (parte A): cada sala pasa por tres estados (corrupta, limpia y viva), y cada zona curada tiene su propia luz, niebla, música y fauna.
3. **Fauna propia de cada zona, sin combate**: **HECHO** y fusionado. Lo flojo: los peces se ven pálidos, el modelo de la ranita es pesado y faltan capturas de la salamandra en la pared y del Núcleo (rama `fauna-zonas`; también un pájaro CC0 de verdad):
   - Lagos: peces y medusas pequeñas.
   - Sima: murciélagos colgando.
   - Hornos: salamandras.
   - Aguas muertas: garzas de piedra.

   Los modelos serán CC0 adaptados, con el contorno y la paleta del gólem.
4. **Rastros de historia sin diálogo** **[espera las decisiones de canon 1 y 2]**:
   - objetos perdidos de los aldeanos;
   - inscripciones;
   - ecos o siluetas del pasado al tocar un glifo.

   Diseño hecho en `mundo-vivo.md` (parte B): 18 rastros (4 objetos, 6 inscripciones y 8 ecos). Cuentan para el porcentaje de completado.
5. **El mundo se mueve solo** **[hecho en la rama `mundo-se-mueve`; falta pasar `pase.sh` (bloqueado por disco) y fusionar]** (rama `mundo-se-mueve`):
   - ráfagas de viento en Cornisa;
   - erupciones pequeñas en Hornos;
   - el agua que respira en Lagos;
   - piedras que caen a lo lejos;
   - el latido del Núcleo, más fuerte cuanto más se baja.
6. **El campamento evoluciona** **[hecho en la rama `mundo-vivo-ac`; falta pasar `pase.sh` y fusionar; arte debe revisar el campamento, que queda apretado]** (rama `mundo-vivo-ac`; los objetos que vienen de los rastros esperan al punto 4):
   - cambia con el porcentaje de completado y con lo que trae el gólem (dibujos, plantas, objetos de cada zona);
   - el amigo comenta lo último que ha pasado.

   Diseño hecho en `mundo-vivo.md` (parte C): etapas al 25, 50, 75 y 100 % y por hitos, y 14 líneas nuevas del amigo.

## 2. Arte de salas

- Tandas 5 y 6: **HECHAS** y fusionadas. Lo que hicieron:
  - Lagos sin picos de luz;
  - pilares de G10 con forma orgánica;
  - forja de F3 con hornos y chimeneas;
  - pozos de Aguas muertas y de la Sima con paredes reales;
  - setas de la Sima con forma orgánica;
  - K3, Ruinas, N2, M1 y M2 arreglados.
- **Salas flojas, tanda 7** **[hecha en la rama; falta pasar `pase.sh` (bloqueado por disco)]** (rama `salas-flojas-7`):
  - columna de F3 con demasiado ruido;
  - pared del canal de G10;
  - losas en prisma de F4;
  - F6 facetada;
  - cajas de roca de L7;
  - barras rectangulares de M4 (no se sabe qué las dibuja);
  - haz de luz en el centro de R5;
  - bóveda oscura de N2;
  - distinguir el Pozo del Núcleo;
  - arco de R8.

- **Ampliar el campamento (G1)** **[cola, tras fusionar `mundo-vivo-ac`]**: pedido por el desarrollador el 2026-12-05.
- **Salas repetitivas**: revisión hecha en `design/mapa/salas-repetitivas.md`. Las zonas del Mundo C salen de cuatro plantillas: pozo de liana, pozo vacío, pasillo plano y caja.
  - Tanda A **[siguiente, cuando haya disco]**: F2, K8, F8 y K6.
  - Tanda B: K3, S5, F4 y M2.
  - Tanda C: S3, H2, R6 y L11/L12.
  - Tanda D: arenas de jefe, 5 salas nuevas opcionales y mecánicas nuevas (viento, losas que se hunden), que antes pasan por game-designer.
  - Decisiones R1–R4 tomadas con la opción recomendada:
    - solo con lo que ya existe;
    - las puertas se pueden mover dentro de su lado;
    - H2 sigue siendo solo de bajada;
    - el pogo de S5 será opcional, después de comprobarlo con el validador.

## 3. Builds y entrega

- **Rehacer la app del desarrollador** (`Builds/macOS`) con todo lo de main **[decide el desarrollador: avisar si está jugando]**.
- Al rehacerla, dejarle un resumen de qué probar y escuchar.
- **Borrar `Builds/macOS-recorrido` y `Builds/macOS-revision`**, copias temporales de unos 180 MB cada una **[decide el desarrollador]**: el borrado fue denegado una vez.

- **[decide el desarrollador]** **Disco casi lleno** (7 GB libres; `pase.sh` exige 10): liberar unos 5 GB. ¿Se borran las copias viejas de Builds?

## 4. Que juegue o escuche el desarrollador

- **[jugar/escuchar]** Dificultad de los jefes y el tope de 2 golpes útiles por hueco.
- **[jugar/escuchar]** Daño de los jefes durante sus ataques. Si las peleas deben durar más, es lo siguiente que hay que tocar.
- **[jugar/escuchar]** Controles con mando real y remapeo del teclado.
- **[jugar/escuchar]** Final: mantener pulsado para sacrificarse en el altar de N3, y el final B saliendo por la puerta.
- **[jugar/escuchar]** Menú del título (Salir no está probado) y la pantalla de Logros; los avisos de logro durante la partida.
- **[jugar/escuchar]** Música y sonidos sintetizados: ninguno está escuchado. Incluye el sonido `ach_unlock`.
- **[jugar/escuchar]** Salpicadura del agua, ya rebajada: probada con test, no vista en el juego.
- **[jugar/escuchar]** Escalada nueva del gólem (aprobada en capturas) y las lianas que ya no acaban en el aire.
- **[jugar/escuchar]** El campamento: el amigo de pie o sentado.

## 5. Decisiones abiertas

- **[decide el desarrollador]** Nombre del ejecutable y del producto: sigue siendo "Nucleo" y el título es "Heart of Tellur". Renombrar movería las partidas guardadas, así que habría que migrarlas antes.
- **[decide el desarrollador]** Logros: cerrada la lista de 29 (una sola rejilla, sin categorías). Falta decidir si hay más.

- **[decide el desarrollador]** Mundo vivo, preguntas abiertas en `mundo-vivo.md`:
  1. Canon: el pueblo bajaba niños con cuerdas a por piedras, y por eso el amigo estuvo abajo de niño.
  2. Canon: H1 y N1 insinúan que el sacrificio ya ocurrió una vez y que el gólem fue el que subió.
  3. Enemigos en salas curadas: (a) reaparecen como ahora, (b) reaparece la mitad (recomendada) o (c) no reaparecen.

## 6. Hecho el 2026-12-04 (referencia)

- Título: logo de piedra con las venas doradas y menú solo de texto.
- Logros (29) y su aviso durante la partida.
- Tipografía propia, la Tallada.
- Lianas que ya no se cortan en el aire.
- Escalada mano sobre mano.
- Salas flojas, tandas 1–4.
- Salpicadura del agua rebajada.
- Pogo decidido: no existe antes del PISOTON.
- Recorrido de todo el mundo: 96/96 salas sin atascos.
