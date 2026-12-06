# Calendario de 30 días: Instagram (y lo mismo en TikTok, Shorts y Bluesky si se quiere)

Una publicación al día. Los archivos están en `production/press/redes/` (fuera de git: se rehacen con
`tools/press/redes.sh`, `tools/press/mundo-vivo.sh` y `tools/press/imagenes.py`). Donde pone `-es|en` hay dos archivos,
uno por idioma; los vídeos de "vida del mundo" no llevan texto y sirven para los dos.

- **Empezar un lunes.** El día 1 es el bosque vivo, sin el gólem (decisión del desarrollador).
- **Ritmo de la semana:** reel corto, imagen (arte o carrusel), reel, post del desarrollo o story, reel... Lo más fuerte
  (jefes, curar una zona, los paseos de arte) va repartido por todo el mes, no al principio.
- **Hora:** orientativa (18:30 entre semana, 11:00 el fin de semana, hora de España). No está comprobada con datos de
  la cuenta: a las dos semanas, mirar las estadísticas de Instagram y mover la hora a la de más alcance.
- **Música:** solo la del juego, sintetizada por código. Los reels la llevan dentro (mezcla a -14 LUFS). Ninguna pista
  se repite en días seguidos ni más de 2 veces en el mes. Cuando una pista se repite, empieza en otra parte. Se
  comprueba con `tools/press/redes/variedad.py`. Las imágenes y los carruseles van sin música: Instagram solo deja
  poner en ellos música de su biblioteca, y la del juego no está ahí. **La mezcla no se ha escuchado.**
- **Stories:** son extra, en los días marcados. La encuesta o la pregunta la pone el desarrollador con el sticker; la
  imagen ya lleva la pregunta.
- **Hashtags base** (al final de cada texto): `#indiegame #pixelart #metroidvania #gamedev #indiedev`. En la tabla
  van solo los propios de cada día; en total no pasar de unos 8.

| Día | Tipo | Archivo | Música (pista @ inicio) | Hora | Texto ES | Texto EN | Hashtags del día |
|---|---|---|---|---|---|---|---|
| 01 | Reel (vida del mundo) | `reels/d01-vida-bosque.mp4` | theme_bosque_viva @ 0 s | 18:30 | Un bosque que respira. Bienvenidos a Tellur. | A forest that breathes. Welcome to Tellur. | #cozygames #pixelartanimation #forest |
| 02 | Post de arte | `posts/d02-arte-bosque.png` | (imagen) | 18:30 | La luz entra entre los troncos del Bosque Hundido. | Light falls between the trunks of the Sunken Forest. | #pixelartist #environmentart |
| 03 | Reel (vida del mundo) + story | `reels/d03-vida-pueblo.mp4`, `stories/d03-vivirias-aqui-es\|en.png` | prologue_theme @ 0 s | 18:30 | El pueblo de noche, con las farolas encendidas. | The village at night, lamps lit. | #cozygames #pixelartanimation |
| 04 | Carrusel | `carruseles/d04-regiones-01..08-es\|en.png` | (imagen) | 18:30 | 8 lugares de Tellur. ¿Cuál te llama más? | 8 places in Tellur. Which one calls to you? | #worldbuilding #pixelartist |
| 05 | Reel corto (poder) | `reels/d05-embestida-es\|en.mp4` | theme_ruinas_viva @ 0 s | 18:30 | La embestida rompe los muros reforzados. | The ram breaks reinforced walls. | #platformer #gamemechanics |
| 06 | Reel (jefe) | `reels/d06-capataz-es\|en.mp4` | boss_capataz @ 0 s | 11:00 | Al Capataz no se le gana a golpes: haz que embista contra el fuego. | You don't beat the Foreman by hitting him: bait him into the fire. | #bossfight #metroidvaniagame |
| 07 | Post del desarrollo | `posts/d07-musica-codigo-es\|en.png` | (imagen) | 11:00 | Toda la música y los efectos salen de Python y numpy. Sin muestras grabadas, sin IA generativa. | All the music and sound effects come from Python and numpy. No recorded samples, no generative AI. | #gamemusic #proceduralaudio #noai |
| 08 | Reel corto (poder) + story | `reels/d08-trepar-es\|en.mp4`, `stories/d08-que-poder-es\|en.png` | theme_cornisa_viva @ 12 s | 18:30 | Ningún muro es demasiado alto. | No wall is too tall. | #platformer #gamemechanics |
| 09 | Post de arte | `posts/d09-arte-pueblo.png` | (imagen) | 18:30 | Una casa, una cuerda de ropa, una noche tranquila. | A house, a washing line, a quiet night. | #pixelartist #cozygames |
| 10 | Reel | `reels/d10-aguas-es\|en.mp4` | theme_aguas_viva @ 0 s | 18:30 | La piedra no flota: el gólem camina por el fondo de las Aguas muertas. | Stone doesn't float: the golem walks the bed of the Dead Waters. | #underwater #pixelartanimation |
| 11 | Carrusel | `carruseles/d11-jefes-01..07-es\|en.png` | (imagen) | 18:30 | 6 jefes, ninguno a golpes. Desliza. | 6 bosses, none by brute force. Swipe. | #bossfight #metroidvaniagame |
| 12 | Reel (jefe) | `reels/d12-serpiente-es\|en.mp4` | boss_serpiente @ 0 s | 18:30 | La Serpiente de Cristal se mueve entre los islotes. | The Crystal Serpent moves between the islets. | #bossfight #pixelartanimation |
| 13 | Reel (montaje del mundo) + story | `reels/d13-mundo-es\|en.mp4`, `stories/d13-bosque-o-lagos-es\|en.png` | trailer_c @ 0 s | 11:00 | Baja al corazón de un planeta. 10 zonas conectadas. | Descend to the heart of a dying planet. 10 connected zones. | #metroidvaniagame #exploration |
| 14 | Post del desarrollo | `posts/d14-sin-ia-es\|en.png` | (imagen) | 11:00 | Sin IA generativa: modelos CC0 y CC-BY adaptados a mano, con sus créditos, y el sonido sintetizado por código. | No generative AI: CC0 and CC-BY models adapted by hand, with credits, and the sound synthesized by code. | #noai #humanmade #cc0 |
| 15 | Reel (curar una zona) | `reels/d15-curacion-es\|en.mp4` | theme_grieta_viva @ 16 s | 18:30 | Cada zona que curas vuelve a la vida. | Every zone you heal comes back to life. | #cozygames #pixelartanimation |
| 16 | Reel corto (poder) | `reels/d16-setas-es\|en.mp4` | theme_bosque_viva @ 24 s | 18:30 | Las setas vivas te lanzan muy alto. | Living mushrooms launch you high. | #platformer #gamemechanics |
| 17 | Carrusel | `carruseles/d17-poderes-01..07-es\|en.png` | (imagen) | 18:30 | Cada poder del gólem abre un camino nuevo. | Every one of the golem's powers opens a new path. | #gamemechanics #metroidvaniagame |
| 18 | Reel (jefe) + story | `reels/d18-ahogado-es\|en.mp4`, `stories/d18-a-la-primera-es\|en.png` | boss_ahogado @ 0 s | 18:30 | El Ahogado nunca se está quieto. | The Drowned One never sits still. | #bossfight #metroidvaniagame |
| 19 | Post de arte | `posts/d19-arte-lagos.png` | (imagen) | 18:30 | Cristal y agua clara en los Lagos Turquesa. | Crystal and clear water in the Turquoise Lakes. | #pixelartist #environmentart |
| 20 | Reel corto (poder) | `reels/d20-lianas-es\|en.mp4` | theme_bosque @ 0 s | 11:00 | Las lianas han vuelto: ahora se trepa por ellas. | The vines are back, and you can climb them. | #platformer #gamemechanics |
| 21 | Post del desarrollo | `posts/d21-musgo-golem-es\|en.png` | (imagen) | 11:00 | El musgo del gólem: un shader toon pinta de musgo las caras que miran arriba, y un ruido rompe el borde. | The golem's moss: a toon shader paints the up-facing faces as moss, and a noise breaks the edge. | #shaders #techart #gamedev |
| 22 | Carrusel | `carruseles/d22-antes-despues-01..07-es\|en.png` | (imagen) | 18:30 | Antes y después de curar. Desliza. | Before and after healing. Swipe. | #beforeandafter #pixelartist |
| 23 | Reel (jefe) + story | `reels/d23-guardian-es\|en.mp4`, `stories/d23-que-zona-es\|en.png` | boss_guardian @ 0 s | 18:30 | El primer jefe no perdona: lee sus golpes. | The first boss doesn't forgive: read his blows. | #bossfight #metroidvaniagame |
| 24 | Reel (vida del mundo) | `reels/d24-vida-lagos.mp4` | theme_lagos_viva @ 10 s | 18:30 | Peces, cristal y luz en los Lagos Turquesa. | Fish, crystal and light in the Turquoise Lakes. | #cozygames #pixelartanimation |
| 25 | Reel corto (poder) | `reels/d25-pisoton-es\|en.mp4` | theme_hornos_viva @ 0 s | 18:30 | Cae a plomo y rompe lo que hay debajo. | Drop like a stone and break what's below. | #platformer #gamemechanics |
| 26 | Reel (jefe) | `reels/d26-centinela-es\|en.mp4` | boss_centinela @ 0 s | 18:30 | Sube a los pilares y cáele en la cabeza al Último Centinela. | Climb the pillars and land on the Last Sentinel's head. | #bossfight #metroidvaniagame |
| 27 | Carrusel | `carruseles/d27-vida-01..06-es\|en.png` | (imagen) | 11:00 | Cuando curas, vuelve la vida: luciérnagas, peces, pájaros. | When you heal, life comes back: fireflies, fish, birds. | #cozygames #pixelartist |
| 28 | Reel (antes y después) + story | `reels/d28-antesdespues-es\|en.mp4`, `stories/d28-antes-o-despues-es\|en.png` | theme_lagos @ 0 s | 11:00 | Antes. Después. El lago turbio se aclara. | Before. After. The murky lake clears. | #beforeandafter #pixelartanimation |
| 29 | Reel (vida del mundo) | `reels/d29-vida-cornisa.mp4` | theme_cornisa_viva @ 22 s | 18:30 | Noche en la Cornisa: luna, pájaros y hojas al viento. | Night on the Ledge: moon, birds and leaves in the wind. | #cozygames #pixelartanimation |
| 30 | Reel (jefe) | `reels/d30-guardiana-es\|en.mp4` | boss_guardiana_2 @ 0 s | 18:30 | La Guardiana del Bosque: lee su carga y esquívala. | The Forest Guardian: read her charge and dodge it. | #bossfight #metroidvaniagame |

## Pistas del juego que no salen en este mes

El catálogo tiene más pistas que días con música (19 reels), así que no hace falta repetir mucho ni hacer música
nueva. Quedan libres para el mes siguiente: theme_aguas, theme_hornos, theme_ruinas, theme_cornisa, theme_grieta,
theme_sima, theme_sima_viva, theme_nucleo y las segundas fases boss_guardian_2, boss_ahogado_2, boss_capataz_2,
boss_serpiente_2 y boss_centinela_2. No se usan ending_theme ni ending_theme_gris (son del final) ni las de La Sombra
(boss_sombra*), para no destripar nada.
