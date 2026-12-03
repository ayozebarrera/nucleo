# Estilo de interfaz (marca de Nucleo)

Decisión del desarrollador (2026-12-02): el juego tiene que tener una marca, un estilo y una consistencia. **Toda**
pantalla, menú, HUD, aviso o diálogo usa el mismo kit; nada se dibuja con la fuente o las cajas por defecto de Unity.

## Reglas

1. **Un solo kit:** `Assets/Nucleo/Scripts/World/PixelUi.cs`. Prohibido `GUIStyle`, `GUI.skin`, `GUI.Label`,
   `GUI.Box` y `GUI.DrawTexture` con colores sueltos en pantallas del juego. Si falta algo (un icono, un marco), se
   añade al kit y se reutiliza.
2. **Rejilla de píxel:** todo se dibuja entre `PixelUi.Begin()` y `PixelUi.End()`, en la rejilla 640x360 del juego a
   escala entera. Un píxel de UI es un píxel del juego.
3. **Materiales:** piedra cincelada con grietas ámbar.
   - `Frame.Panel` para paneles grandes (pausa, vetas, mapa, título).
   - `Frame.Slab` / `Frame.SlabLit` para opciones y ranuras; la elegida lleva `SlabLit` y el cursor de cristal.
   - `Frame.Plaque` para avisos pequeños (HUD, "Pulsa E…", "Guardado").
4. **Tipografía:** la fuente bitmap del kit. Escala 1 para texto normal, escala 2 para títulos de panel, escala mayor
   solo para el título del juego y el cambio de zona.
5. **Paleta del kit**, sin colores inventados por pantalla:
   - `Bone` para el texto;
   - `Dim` para la ayuda de controles;
   - `Amber` / `AmberLight` para títulos y selección;
   - `Teal` para estado activo ("puesta", sala actual);
   - `Danger` solo para peligro;
   - `Ink` para las líneas talladas.
6. **Marcas pequeñas del kit** (se leen al zoom real, de un vistazo):
   - Corazón en formación (`PixelUi.HeartPart`): mismo tamaño y contorno que un corazón; el hueco va en `Ink` (más oscuro que un corazón perdido, sin grieta) y se llena desde abajo en ámbar liso hasta un nivel por piedra, con una línea clara de 1 px en la superficie.
   - Pasadizo del mapa (`PixelUi.Passage`): rombo hueco de 7x7 px en `Bone`, pared de 2 px, con contorno y centro en `Ink`; en la leyenda el texto empieza 1 px más a la derecha que tras una muestra de bloqueo.
7. **Composición:**
   - El título del panel va en ámbar, centrado, con una línea tallada debajo y un cristal en el centro.
   - La ayuda de controles va en `Dim`, centrada bajo el panel.
   - El mundo sigue viéndose detrás, oscurecido.
8. **Tamaño de los mensajes:** los avisos son pequeños (placa). Lo grande se reserva al título y al cambio de zona.
9. **Verificación:** cada pantalla nueva o tocada lleva una captura retenida en `production/qa/evidence/` y se compara
   con la pausa (`PauseMenu.cs`), que es la pantalla de referencia.
