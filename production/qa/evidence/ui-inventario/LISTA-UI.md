# Lista de la interfaz (repaso de consistencia, 2026-12-04)

Todo lo que el juego dibuja en pantalla, con su captura (`despues/`, 1920x1080, zoom real) y lo que se hizo.
Reglas: `design/arte/ui-estilo.md`. Las capturas se rehacen con `capturar.sh <carpeta>`.

| Elemento | Código | Captura | Marco / paleta / contorno / iconos | Estado |
|---|---|---|---|---|
| HUD de vida | `HudLife` | `hud-*.png` (6 biomas; golpe `hud-golpe-1..3`, cura `hud-cura-1..2`) | Pieza de piedra con musgo, corazones ámbar, contorno `Ink` | REHECHO |
| Barra de jefe | `BossBar` | `jefe-F6-*.png`, `jefe-L8-*.png`, `jefe-grieta.png` (combate real), `jefe-rotura-1..3.png` | Marco de piedra, cristal violeta, nombre con contorno | REHECHA |
| Mapa: Zona | `MapScreen` | `mapa-zona.png`, `mapa-zona-bosque.png` | Panel del kit, lecho de piedra, salas talladas, iconos del archivo | RETOCADO |
| Mapa: Mundo | `MapScreen` | `mapa-mundo.png` | Igual que Zona | RETOCADO |
| Inventario | `InventoryPage` | `inv-*.png` (vacío, medio, lleno, EN) | Losetas de icono, placa de descripción | NUEVO (sustituye a Progreso) |
| Taller | `ShopScreen` | `tienda.png`, `tienda-nudillos.png`, `tienda-en.png` | Losetas de icono, precio en ámbar, placa | REHECHO; textos a `Loc` |
| Vetas (altar) | `VetaScreen` | `vetas.png` | Filas `Slab` con el icono de cada veta | RETOCADO; textos a `Loc` |
| Piedra de corazón | `HeartStoneToast` | `ui-piedra-corazon.png` | Panel del kit | Ya encajaba; textos a `Loc` |
| Nombre de sala | `ZoneGame` | `ui-nombre-de-sala.png` | Fuente del kit, sin caja | Ya encajaba; sin cambios |
| Aviso "Pulsa E" | `ZoneGame` | `ui-aviso.png` | `Frame.Plaque` | Ya encajaba; sin cambios |
| Diálogo / mensajes (`Say`) | `ZoneGame` | `ui-dialogo.png` | `Frame.Panel` y placa del nombre | Ya encajaba; sube 34 px cuando hay barra de jefe |
| Aviso "Guardado" | `ZoneGame` | `ui-guardado.png` | `Frame.Plaque` | Ya encajaba; sin cambios |
| Pausa | `PauseMenu` | `pausa.png` | Pantalla de referencia del kit | Sin cambios |
| Título | `TitleScreen` | `ui-titulo.png` | Letras de piedra, ranuras `Slab` | Sin cambios (ver nota) |
| Prólogo | `PrologueStory` | `ui-prologo.png` | Fuente del kit | Sin cambios |
| Créditos | `CreditsScreen` | `ui-creditos.png` | Fuente del kit, línea tallada | Sin cambios |
| Poder nuevo | `AbilityPanel` | `ui-poder-nuevo.png` (de la galería del pase, `m01-G1-panel-purificar`) | Panel del kit | Sin cambios |

Nada usa la fuente ni las cajas por defecto de Unity (`GUI.Label`, `GUI.Box`, `GUIStyle`, Canvas: ninguna aparición
en `Assets/Nucleo/Scripts`).

Notas:
- El título dice "esquirlas 0/7" y el inventario "0 / 11": el 7 viene de `Completion.Fragments`, que se quedó
  atrás respecto a las 11 esquirlas que hay en las salas. Es una regla de juego (cambia el porcentaje), no se tocó.
- El contador de esquirlas del HUD se quitó: ahora es la losa del inventario.
- `antes/` son las mismas tomas con el build anterior a esta rama.
