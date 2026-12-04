# Logros (2026-12-04, rama `logros`)

Encargo aprobado por el desarrollador: ampliar los dos logros que había (LIBRE, PURIFICADOR) y avisar al conseguirlos.
Datos en `Assets/Nucleo/Data/Resources/logros.json`; reglas en `Assets/Nucleo/Scripts/Gameplay/Achievements.cs`;
textos en `loc/es.json` y `loc/en.json` (`ach.<id>.name`, `ach.<id>.desc`, `ach.cat.<grupo>`); iconos en
`ui-sprites.txt` (`ach_*`).

## Decisión: los logros son del jugador, no de la partida

Como los trofeos de una consola: se guardan en `logros-perfil.json` (carpeta de datos persistentes, junto a las ranuras y
`settings.json`) y no se pierden al borrar una ranura. El perfil guarda los logros conseguidos y los **contadores
globales** (muertes, caídas al agua…), que suman entre todas las partidas.

- Lo que es de una partida sigue en la partida: banderas, llaves, salas visitadas, colecciones. Un logro de colección
  pide que **una** partida lo tenga todo (no se suman ranuras).
- La partida guarda además `deaths` (muertes de esa partida) y, si empezó con este sistema, la bandera
  `logros:partida-nueva`: sin ella no se puede probar "sin morir" (las partidas viejas cargan con 0 muertes).
- Descansar en un altar deja la bandera `descanso:<sala>` (para "todos los descansos").
- Al abrir la pantalla de Logros, lo que ya tengan las ranuras entra en el perfil (las partidas de antes no pierden
  LIBRE ni PURIFICADOR). Al cargar una partida, lo que ya tiene entra **sin aviso**: solo es noticia lo que pasa jugando.
- Las ejecuciones desatendidas (capturas, pilotos, recorrido) empiezan con un perfil vacío y nunca lo escriben.

## Condiciones (sin lógica por logro)

Cada logro es una lista `all` de condiciones; se consigue cuando se cumplen todas.

| Tipo | Se cumple si |
|---|---|
| `flag` / `key` | la partida tiene la bandera / llave `id` |
| `flags` / `anyFlag` | la partida tiene todas / alguna de `ids` |
| `achievements` | ya están conseguidos todos los logros de `ids` (en cualquier partida) |
| `counter` | el contador global `id` llega a `n` |
| `stat` | el dato `id` de la partida llega a `n`; `n = -1` es **el total del mundo** |
| `statMax` | el dato `id` de la partida no pasa de `n` |

Datos de partida (`stat`): `rooms` (salas del mapa visitadas; el pueblo del prólogo no cuenta), `rests`, `bosses`,
`memories`, `vetas`, `fragments` (esquirlas), `heartStones`, `deaths`. Los totales se cuentan de los archivos de zona,
`mapa-progreso.json` y `vetas.json`, nunca a mano (hoy: 83 salas, 10 descansos, 7 jefes, 4 recuerdos, 23 vetas,
11 esquirlas, 4 piedras de corazón).

Contadores globales y qué los mueve (`ZoneGame.Logros.cs` y los ganchos en `ZoneGame.cs`):

| Contador | Suma 1 cuando |
|---|---|
| `muertes` | el gólem muere |
| `agua` | entra en agua honda tras llevar `waterRearmSeconds` fuera (chapotear en la superficie es una sola caída) |
| `puno_aire` | un puñetazo no toca nada |
| `romper` | se rompe un muro agrietado o reforzado, una raíz seca (pisotón), una corrupción purificada o el trozo de ámbar |
| `quieto_amigo` | `stillFriendSeconds` (120) sin tocar nada a menos de `stillFriendRadius` del amigo |
| `jefe_intacto` | cae un jefe sin que el gólem reciba un golpe desde que empezó el combate (morir y volver lo reinicia) |
| `hablar` | empieza una conversación con el amigo |
| `aplastar` | el pisotón rebota sobre un enemigo |

Ajustes en `logros.json` → `tuning`: tiempos del aviso (`toastSeconds` 3,2, `toastSlideSeconds` 0,3), cada cuánto se
comprueban (`checkSeconds` 0,5; además al moverse un contador), sonido y volumen.

## La lista (29)

**Historia** (ocultos hasta conseguirlos: "Logro oculto", "???")

| Id | Nombre (es / en) | Se consigue | Icono |
|---|---|---|---|
| LIBRE | Libre / Free | bandera `P1:libre` | `ach_libre` |
| PURIFICADOR | Purificador / Purifier | llave `PURIFICAR` | `PURIFICAR` |
| SACRIFICIO | Fundirse / Become One | bandera `fin:sacrificio` | `end_core` |
| SOBREVIVE | Darse la vuelta / Turn Back | bandera `fin:sobrevive` | `end_lantern` |
| DOS_FINALES | Las dos caras / Both Sides | logros SACRIFICIO y SOBREVIVE | `ach_endings` |

**Jefes**

| Id | Nombre | Se consigue | Icono |
|---|---|---|---|
| JEFE_G11 | Grieta en calma / Quiet Rift | `G11:boss` (Guardián de la grieta) | `ach_boss` |
| JEFE_B10 | Bosque en paz / Forest at Peace | `B10:boss` (Guardiana del bosque) | `ach_boss` |
| JEFE_L8 | Cristal roto / Shattered Glass | `L8:boss` (Serpiente de cristal) | `ach_boss` |
| JEFE_F6 | Sin capataz / No More Foreman | `F6:boss` (El Capataz) | `ach_boss` |
| JEFE_R9 | Relevo de guardia / Changing of the Guard | `R9:boss` (Último Centinela) | `ach_boss` |
| JEFE_M3 | Agua clara / Clear Water | `M3:boss` (El Ahogado) | `ach_boss` |
| JEFE_N2 | Sin sombra / No Shadow | `N2:boss` (Sombra del núcleo, el jefe de N2) | `ach_boss` |
| JEFE_INTACTO | Ni un rasguño / Not a Scratch | contador `jefe_intacto` ≥ 1 | `ach_intacto` |

**Colección**

| Id | Nombre | Se consigue | Icono |
|---|---|---|---|
| RECUERDOS | Memoria de piedra / Stone Memory | todos los recuerdos | `MEMORIA_1` |
| VETAS | Veteado / Fully Veined | todas las vetas | `ach_vetas` |
| ESQUIRLAS | Losa entera / Whole Tablet | todas las esquirlas | `ach_shard` |
| CORAZONES | Corazón de piedra / Heart of Stone | todas las piedras de corazón | `heart_stone` |
| MAPA | Paso a paso / Every Step | todas las salas del mapa visitadas | `ach_map` |
| PETICIONES | Buen amigo / Good Friend | `dlg:trae-piedra`, `-semilla`, `-agua`, `-brujula` (las 4 de `campamento.json`) | `ach_amigo` |

**Tonterías**

| Id | Nombre | Se consigue | Icono |
|---|---|---|---|
| MORIR_1 | Primer tropiezo / First Stumble | `muertes` ≥ 1 | `ach_rubble` |
| MORIR_20 | Montón de grava / Pile of Gravel | `muertes` ≥ 20 | `ach_rubble` |
| AGUA_50 | La piedra no flota / Stones Don't Float | `agua` ≥ 50 | `ach_splash` |
| AIRE_100 | Boxeo de sombras / Shadowboxing | `puno_aire` ≥ 100 | `ach_air` |
| QUIETO | Buena compañía / Good Company | `quieto_amigo` ≥ 1 | `ach_still` |
| ROMPER_50 | Manazas / Butterfingers | `romper` ≥ 50 | `ach_break` |
| SIN_MORIR | Ni una grieta / Not a Crack | `fin:completado` + `logros:partida-nueva` + `deaths` ≤ 0 | `ach_flawless` |
| DESCANSOS | Siesta de piedra / Stone Nap | descansar en todos los altares | `map_rest` |
| PESADO | Pesado / Heavy Company | `hablar` ≥ 30 ("pesado": de piedra y de insistente) | `ach_talk` |
| APLASTAR | Pisapapeles / Paperweight | `aplastar` ≥ 25 | `PISOTON` |

Un logro nuevo es una entrada en `logros.json`, sus textos y su icono; `AchievementsTests` falla si falta algo, si un
contador no lo mueve el juego, si un jefe de los archivos de zona no tiene logro o si las peticiones no coinciden con
`campamento.json`. Un contador nuevo sí necesita código (el sensor) y entrar en `Achievements.Counters`.

## Aviso en partida (`AchievementToast`)

Placa pequeña del kit (`Frame.Plaque`) arriba a la derecha, lejos de la vida (arriba a la izquierda), del nombre de la
sala (centro), de la barra de jefe y de los avisos (abajo): el icono en su loseta encendida, "Logro conseguido" en
`Dim` y el nombre en `AmberLight`. Entra deslizándose desde el borde derecho, se queda y sale (3,2 s). No pausa ni
toma entrada; varios a la vez van en cola. Se ve también en las escenas contadas y en los créditos (el prólogo pedía un
"aviso discreto del logro LIBRE"). Sonido `ach_unlock` (sintetizado en `tools/audio/synth/gen_new.py`: golpe suave de
piedra y el salto del motivo La4–Mi5–Fa#5 en litófono con una campanilla; familia de `heart_stone`, −26 LUFS).

## Pantalla de Logros (`AchievementsScreen`, desde el título)

El panel de la pausa con una fila de losetas por grupo (Historia, Jefes, Colección, Tonterías) y, a la derecha, el
elegido como en el inventario: su icono a escala 2, el nombre, cómo se consigue, el progreso ("12 / 20") y
"Conseguido" / "Sin conseguir". Sin conseguir: la silueta tallada del icono; los ocultos, una piedra con "?" y "???".
Una línea ámbar fina bajo la loseta marca un contador en camino. Flechas para moverse, ratón por encima, Esc / B /
Enter para volver. "n de N" pequeño abajo a la derecha.

## QA

- Argumentos (solo en memoria): `-nucleoAchGot ID,ID`, `-nucleoAchCount nombre=n,...`, `-nucleoAchToast ID[,ID]` con
  `-nucleoAchToastAt s`, y `-nucleoAchSelect ID` con `-nucleoTitlePage logros`.
- Galería: `tools/qa/galeria-logros.txt`; capturas en `production/qa/evidence/logros/` (pantalla es/en, oculto
  elegido, aviso entrando / quieto / ya fuera, aviso en inglés sobre un fondo claro).

## Pendiente / sin comprobar

- El sonido `ach_unlock` no se ha escuchado (solo medido: −26 LUFS, pico −14,8 dBTP).
- Los sensores (agua, quieto junto al amigo, jefe sin golpes) tienen tests de su regla, no de una partida jugada.
