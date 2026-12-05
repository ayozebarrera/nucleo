# Preferencias del desarrollador (solo este proyecto)

Traídas de The Pilgrim's Penance (proyecto hermano) el 2026-12-01. Aplican a todo el trabajo en Nucleo.

## Comunicación
- Responder siempre en **español**. El código, los commits y la documentación técnica pueden ir en inglés.
- Si algo no se ha podido comprobar (por ejemplo, audio que no se ha escuchado), decirlo claramente.

## Autonomía
- Trabajar de forma autónoma: cuando haya una opción recomendada, tomarla, anotarla y seguir. Parar solo en puertas
  de fase o para decisiones que solo puede tomar el desarrollador; juntar esas preguntas en vez de interrumpir una a una.
- Esta preferencia prevalece sobre el protocolo de la plantilla que pide permiso antes de cada escritura: escribir
  documentos y código del proyecto no necesita preguntar; mostrar después un resumen de lo hecho.
- Se pueden usar varios agentes a la vez cuando el trabajo sea independiente (el desarrollador lo autorizó el 2026-12-02; antes eran 2 como máximo).
- Si un comando es denegado, no buscar formas de saltárselo: cambiar de enfoque o preguntar.

## Git
- Commit en cada hito; push a origin periódicamente.
- `rm` sobre variables siempre con la forma `"${VAR:?}"`.

## Ejecutar el juego
- Lanzarlo siempre oculto y sin sonido (`open -g -j`, y el flag de mute del juego cuando exista). Nunca abrir Finder ni
  imágenes en pantalla: las capturas se leen con la herramienta de lectura.
- Antes de decir que una build está lista: abrirla oculta, sacar una captura y mirarla.
- Las capturas y comparaciones, siempre al zoom real del juego, no de cerca.
- Antes de entregar una build: ejecutar `tools/qa/pase.sh` y mirar la comparación antes | después (`comparacion/index.html`) y el resumen del recorrido (production/qa/README.md).

## Estilo
- Lo nuevo tiene que encajar con el estilo elegido; mejorar el estilo, no cambiarlo. Una vez elegido un aspecto, borrar
  las variantes y no mantener estilos paralelos.
- Arte: modelos y sonidos CC0/CC-BY con créditos, adaptados; sin imagen ni audio de IA generativa (la música y los
  efectos se sintetizan por código).

## Marca y consistencia
- El juego tiene una marca: toda la interfaz (HUD, menús, avisos, diálogos, vetas, mapa, título) usa el mismo kit de
  pixel art (`PixelUi`). Las reglas están en `design/arte/ui-estilo.md`. Nada con la fuente o las cajas por defecto de Unity.

## Ritmo del juego (regla de todo el proyecto, 2026-12-05)
- La clave es la **velocidad**: que el juego se sienta fresco y exija habilidad para esquivar y estar atento. Por eso al principio se aceleró el ataque básico del gólem.
- Jefes y enemigos rápidos: avisos claros pero cortos, movimientos encadenados, ritmo variable. Nada de esperas largas ni de ataques torpes y lentos. Las ventanas para castigar sí pueden ser generosas.
