# Economía, comprador y mejoras del gigante (propuesta)

> **Estado:** propuesta para revisar con el desarrollador.
>
> **Origen:** el desarrollador, 2026-12-03: "hay que implementar la moneda del juego y un comprador, que puede ser tu
> amigo", "mejoras en el personaje como el ataque", "jefes que te den algún fragmento para mejorar el ataque y
> defensa", "comprar piezas para ponerte encima como pasiva y aumentar el número que puedes llevar", "marcadores de
> mapa gratis", "tampoco quiero copiar Hollow Knight".
>
> **Lo que cambia:** sustituye la regla "sin moneda, sin tienda" de `design/narrativa/campamento-y-peticiones.md`
> (§ Lo que no es) y de `design/referencias/hollow-knight-silksong.md`.

## 1. Idea en una frase

El gigante cura el mundo y el mundo le devuelve ámbar. El amigo, que no puede bajar, convierte ese ámbar en lo que el
gigante necesita para ir más hondo.

## 2. La moneda: **ámbar**

- **Qué es.** Gotas de savia endurecida que la corrupción tenía presas. No son oro: son lo que queda vivo cuando se
  purifica. Encaja con la luz ámbar del núcleo y con la marca (`PixelUi`, ámbar sobre piedra).
- **De dónde sale.**
  - Cada enemigo deshecho suelta de 1 a 3.
  - Cada nodo o costra grande purificada suelta 5–10, solo la primera vez.
  - Algunas vetas de ámbar escondidas en las paredes se rompen a puñetazos: son el premio de los rincones.
  - Los jefes no sueltan ámbar. Dan otra cosa (§ 4).
- **Al morir.** El ámbar que llevas se queda **cuajado en el sitio** como una piedrecita que late. Vuelves a por él y
  lo recuperas entero. Si mueres antes de llegar, la piedra anterior se pierde y queda la nueva. No hay sombra que te
  pegue: es menos castigo que en Hollow Knight, como pide el tono del juego.
- **Tope.** No hay cartera que comprar. El tope sube solo con las grietas del cuerpo (§ 5), para no añadir otra cosa
  que gestionar.

## 3. El comprador: **el amigo**, en su campamento de G1

- No es una tienda con mostrador. El amigo **talla y engarza** lo que el gigante le trae: le das ámbar y él trabaja
  con lo que ha ido encontrando río arriba.
- **Lo que ofrece crece con la historia.** Cada petición cumplida de `campamento-y-peticiones.md` y cada zona curada
  añaden 1–2 objetos a su lista. Así volver al campamento siempre tiene algo nuevo, que es el bucle de un buen
  metroidvania.
- **Atajos al campamento.** Los que ya hay (S1 → G3, K8 → La Cornisa → G12) más uno por zona, para que volver a
  comprar no sea un paseo de diez minutos.

| Objeto | Qué hace | Precio orientativo |
|---|---|---|
| **Vetas** (las pasivas: nuestras "charms") | Las que hoy solo están en altares, más otras que solo vende él | 80–300 |
| **Grieta nueva** | +1 hueco para llevar vetas (hoy: `extraSlots`) | 150 · 300 · 500 |
| **Piedra de corazón** | Un trozo; cuatro hacen un corazón (ya existe) | 200 (2 de las 8 se venden; el resto se encuentran) |
| **Tinta de glifo** | Marcadores de mapa con forma (§ 6) | Gratis: la primera vez que hablas con él |
| **Farolillo** | Revela en el mapa las salas vecinas por las que aún no has pasado | 120 |

## 4. Los jefes: **fragmentos de núcleo**

- No todos los jefes dan un poder. Los que no lo dan (y también los opcionales) dan un **fragmento de núcleo**.
- **3 fragmentos = 1 mejora.** En un altar de descanso eliges:
  - **Puño:** +1 de daño al puñetazo.
  - **Piedra:** recibes medio golpe menos de los enemigos de corrupción profunda.
- **Por qué funciona.** Las zonas hondas (Hornos, Ruinas, Núcleo) pegan más fuerte y aguantan más. Quien pelea a los
  jefes opcionales llega con ventaja. Quien no, llega justo, pero puede llegar.
- **Reparto propuesto, 12 fragmentos (4 mejoras):**
  - El Ahogado y el Capataz dan además un fragmento cada uno.
  - 4 jefes opcionales, 1 por zona honda: Sima, Aguas muertas, Hornos y Ruinas.
  - 6 escondidos detrás de TREPAR y LANZAR.

> Ojo: "FRAGMENTO" ya existe en el juego (se cuenta en G4, G5, G10, F5…). Propuesta: renombrar esos a **"esquirla
> de memoria"**, coleccionables que cuentan la historia, y dejar "fragmento de núcleo" para las mejoras. Decisión
> del desarrollador.

## 5. Las vetas y sus grietas

- Ya existen: 19 vetas, huecos y `extraSlots` en `GameState`.
- **Huecos:** se empieza con 3. Se ganan hasta 3 más comprándolos al amigo y 1 más en un altar escondido de La Cornisa.
- **Vetas nuevas** para el mundo C. Hay 4 en `vetas.json` sin altar todavía: `eco_hondo`, `brasa`, `corazon_de_vidrio`,
  `raiz_tensa`. `brasa` ya está en R3. Las otras tres, al amigo.

## 6. El mapa

- **Marcadores gratis.** Con el mapa abierto pones uno de 6 glifos (los del mural de G9) donde quieras: un sitio al
  que volver, una pared sospechosa. No se compran.
- **Ecos** (lo nuestro, no de Hollow Knight). Cada inscripción leída con LEER deja su glifo en el mapa; pulsándolo, se
  relee. El mapa se convierte en el diario del gigante.
- **El mapa ya cuenta lo purificado** (`progresion-y-mapa.md`). Las salas curadas brillan en el color de su zona.

## 7. Coleccionables, por zona

| Qué | Cuántos | Para qué |
|---|---|---|
| Piedras de corazón | 8 trozos (2 vendidos) | +2 corazones |
| Fragmentos de núcleo | 12 | 4 mejoras de puño/piedra |
| Esquirlas de memoria (los "FRAGMENTO" de hoy) | ~12 | Historia; con todas, un final un poco más largo |
| Vetas | 19 + las nuevas | Pasivas |
| Peticiones del amigo | 3 (ya diseñadas) + 1 por zona nueva | Cambian el campamento |

## 8. Lo que no hacemos

- No hay tienda en cada zona: solo el amigo. Eso hace volver.
- No hay bancos de pago ni mapas de pago.
- No se pierde lo comprado al morir.
- No hay moneda premium ni ruleta.

## 9. Orden de construcción propuesto

1. **Ámbar:** contador en el HUD (PixelUi), soltarlo al morir y recuperarlo, y su sonido.
2. **El amigo como comprador:** una página más en su diálogo, con la lista y los precios en `Assets/Nucleo/Data/tienda.json`.
3. **Fragmentos de núcleo y la elección en el altar.** Los jefes del mundo C ya tienen sala.
4. **Marcadores y ecos en el mapa.**
5. **Equilibrio:** daño y vida de los enemigos por zona, pensado para quien llega con 0, 2 o 4 mejoras.

## 10. Preguntas para el desarrollador

1. ¿Al morir se recupera el ámbar entero (propuesta), o solo una parte?
2. ¿"FRAGMENTO" de hoy pasa a ser "esquirla de memoria"?
3. ¿Mejoras de puño y piedra a elegir (propuesta), o fijas por jefe?

## 11. Decisiones del desarrollador (2026-12-03, noche)

1. **Morir:** como en Hollow Knight y Blasphemous, el ámbar se queda donde caíste y hay que volver a por él. Propuesta en
   § 2: una lasca del gigante con el ámbar dentro; se recupera de un puñetazo; si mueres otra vez antes, se pierde.
2. **"FRAGMENTO" (coleccionable de historia) pasa a llamarse "esquirla de memoria".**
3. **Fuerza y defensa las controlamos nosotros:** cada jefe da un **núcleo de guardián**; el amigo lo cambia por un
   nivel de uno de dos objetos concretos (tope = número de jefes):
   - **Nudillos de magma** (fuerza): +1 de daño al puñetazo por nivel; cada golpe que acierta llena más el núcleo del
     pecho (Recogerse), así que pegar más es también curarse antes. Con la embestida y el pisotón, el mismo daño.
   - **Coraza de basalto** (defensa): los golpes fuertes quitan medio corazón menos por nivel (nunca menos de medio);
     y mientras te recoges, el primer golpe no te interrumpe: el gólem es una piedra que aguanta.
