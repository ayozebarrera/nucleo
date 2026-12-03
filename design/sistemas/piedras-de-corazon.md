# Piedras de corazón — la vida máxima crece explorando (PROPUESTA sobre una decisión)

> Estado: **la idea está decidida por el desarrollador (2026-12-02)**: la vida máxima crece con piedras de corazón,
> fragmentos escondidos como premio de exploración; varios forman un corazón. Sin moneda, sin tienda.
> Cuántas, dónde, tope, respuesta visual y sonora son **propuesta**, pendientes de jugar.
> Origen: `design/referencias/hollow-knight-silksong.md` (fila 9 de prioridades y "Decididas", punto 3);
> `design/mapa/puzzle-del-mundo.md` § 9. Datos: `Assets/Nucleo/Data/piedras-corazon.json`.
> Código: `Assets/Nucleo/Scripts/Gameplay/HeartStones.cs`.

**[D]** = decidido por el desarrollador; **[P]** = propuesto aquí.

## 1. Resumen

El gólem encuentra **piedras de corazón** en rincones opcionales y premios de vuelta **[D]**. Cada **3** piedras
**[P]** forman un corazón nuevo: la vida máxima sube 1 y el gólem se cura del todo **[P]**. No se compran ni se gastan.

## 2. Fantasía del jugador

"Mirar detrás de cada raíz merece la pena." Un trozo de roca viva que late encaja en el pecho del gigante; al tercero,
el pecho gana una capa. Es el premio que hace volver a salas ya vistas con un poder nuevo.

## 3. Reglas

1. **Llave nueva `PIEDRA_CORAZON` [P].** `FRAGMENTO` ya existe y es otra cosa: el *fragmento de núcleo*, que abre
   grietas para vetas cada 2 (`vetas.md`, 7 en el mundo). No se reutiliza ni se sustituye: son dos premios distintos
   (fragmento de núcleo = más ranuras; piedra de corazón = más vida) y cada uno tiene su contador en el HUD.
2. Se da como cualquier premio de sala: en `gives` de la sala o en `gifts` de un altar (`salas_*.py`). Cada altar la da
   una sola vez (misma regla que el resto de premios).
3. **3 piedras = 1 corazón [P]** (`fragmentsPerHeart`). Al completar: vida máxima +1 y **curación completa [P]**
   (`healOnHeart`). Las piedras sueltas (0–2) se guardan y se ven en el HUD.
4. **Tope [P]:** 4 corazones por piedras (`maxExtraHearts`), es decir 12 piedras en el juego completo: de 5 a 9
   corazones. Una piedra por encima del tope no cuenta (no debería existir: lo vigila un test de datos).
5. **Corteza [P]:** se suma aparte. La veta sigue dando +1 mientras esté puesta; el tope de las piedras no la cuenta
   (máximo real: 9 + 1 = 10). Las vetas que quitan vida (*Brasa*) siguen restando sobre el total. Al completar un
   corazón se cura hasta el máximo efectivo (con vetas).
6. **Morir** no quita piedras (decisión 4: morir no tiene consecuencia).
7. **Guardado:** se guarda el número de piedras (`heartStones`) y los corazones ya concedidos (`heartStoneHearts`); al
   cargar se reconcilia, así un guardado antiguo o un cambio de `fragmentsPerHeart` no deja la vida descuadrada.

### Dónde están [P]

En las dos zonas construidas se colocan ahora **4** (el primer corazón se puede completar sin salir del Bosque):

| # | Sala | Llave | Por qué ahí |
|---|---|---|---|
| 1 | B4 Árbol hueco, altar junto al descanso | — | Ese altar hoy no da nada (*Quietud* se movió a B1). Es la que enseña el sistema, en el camino |
| 2 | G5 Repisa alta | LIANAS | El primer "vuelve cuando puedas"; se suma al fragmento de núcleo y a *Latido breve* |
| 3 | B7 Copas, copa alta | SETAS | Premio del anillo de las copas; con ella se completa el primer corazón |
| 4 | G4 Galería de cristales, cámara tras el lecho de espinas de la galería baja (altar en x 41, fila 19) | PISOTON | **[D] 2026-12-03.** Premio de volver a La Grieta con el Pisotón: suelo de raíz seca junto al descanso y rebote sobre 7 m de espinas |

Propuestas para después (no colocadas; son salas que otro trabajo está tocando o premios que piden poderes futuros):
G12 nicho (EMBESTIDA), B5 nicho (CARGA), G1 escondite del techo (CARGA), G4 seta gris (SETAS), B12 repisas (LEER),
B6 nicho alto (LANZAR). Con 3 más en Grieta+Bosque quedarían 7 de 12 en la primera mitad del mundo.

## 4. Fórmulas

- `piedrasContadas = min(heartStones, fragmentsPerHeart × maxExtraHearts)`
- `corazonesPorPiedras = piedrasContadas ÷ fragmentsPerHeart` (entera)
- `sueltas = piedrasContadas mod fragmentsPerHeart` (0 si se alcanzó el tope)
- `vidaMáxima = 5 + corazonesPorPiedras + bonusVetas`, nunca por debajo de `minMaxHealth` (`vetas.json`)

## 5. Casos límite

- Un altar que da piedra y además otra cosa (G5): el aviso de la piedra sale en su panel; lo demás, en el texto de siempre.
- Recoger la piedra con la vida llena: igual cuenta; al completar corazón, el nuevo aparece lleno.
- Piedra por encima del tope: se ignora, sin aviso y sin sonido.
- Guardado sin los campos nuevos: 0 piedras, la vida que tuviera.
- Guardado con piedras suficientes pero sin el corazón concedido (datos cambiados): se concede al cargar, sin curar.

## 6. Dependencias

`GameState` (guardado), `VetaLoadout.MaxHealth` (Corteza y demás vetas), altares de sala (`GiveRoomKeys`), HUD
(`PixelUi`, `design/arte/ui-estilo.md`), audio (`heart_stone`, `heart_stone_full`; límites en `audio-mix.json`),
`tools/design/grafo.py` (se cuenta, no abre nada).

## 7. Valores ajustables (`piedras-corazon.json`)

| Campo | Valor [P] | Qué hace |
|---|---|---|
| `fragmentsPerHeart` | 3 | piedras por corazón |
| `maxExtraHearts` | 4 | tope de corazones por piedras |
| `healOnHeart` | true | curar del todo al completar |
| `toastSeconds` | 4.0 | cuánto dura el aviso |
| `sounds.*` | `heart_stone`, `heart_stone_full` | sonido de piedra y de corazón completo, con su volumen |

## 8. Qué ve y oye el jugador, y criterios de aceptación

**Ve [P]:** en el HUD, tras los corazones, un **corazón de piedra a medio llenar** (se llena de ámbar de abajo arriba
por tercios); solo aparece cuando hay piedras sueltas. Al recoger: un destello y un aviso tallado arriba, del mismo
kit que "NUEVO PODER" pero **sin pausar el juego**: "PIEDRA DE CORAZÓN", tres muescas (las conseguidas encendidas) y
"Faltan N para un corazón"; al completar, "CORAZÓN NUEVO" y "La vida máxima sube".
**Oye [P]:** una nota de litófono cálida y corta por piedra (`heart_stone`); al completar, el motivo que sube y una
campana (`heart_stone_full`), en la familia de `altar_pickup`. Sintetizados por código.

Criterios:
- [ ] 1ª y 2ª piedra: el contador sube, la vida máxima no cambia.
- [ ] 3ª piedra: vida máxima +1, vida llena, contador a 0.
- [ ] Guardar y cargar conserva piedras y corazones; cargar dos veces no concede dos veces.
- [ ] Con el tope alcanzado, otra piedra no cambia nada.
- [ ] Con *Corteza* puesta, el corazón de la veta se suma al de las piedras.
- [ ] El HUD y el aviso usan solo `PixelUi`.
- [ ] Los datos de sala no contienen más piedras que `fragmentsPerHeart × maxExtraHearts`.
