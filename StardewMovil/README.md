# Móvil del Valle

Elio, un antiguo empleado de Joja que habla poco de ello, ha abierto un taller de electrónica en la montaña, al este de la casa de Robin.

## Conseguir el móvil

1. A partir del segundo día recibirás una carta de Elio.
2. Llévale 3 lingotes de cobre.
3. Cómprale el móvil en el mostrador por 2.000 o. Atiende de 9:00 a 17:00, menos los domingos.

El móvil aparece arriba a la izquierda. Ábrelo con `P` o con el ratón. En cooperativo cada jugador tiene su encargo, su móvil y sus apps, y el anfitrión de la partida debe tener el mod instalado para que se pueda entrar en la tienda.

## Apps

La tienda explica para qué sirve cada una; toca una app para ver todo lo que hace antes de comprarla.

| App | Precio | Qué muestra |
|---|---|---|
| Notas | Gratis | Tu [Bloc de Notas](../StardewBlocNotas/), si lo tienes instalado |
| Calendario | 500 o | Cumpleaños, festivales y visitas del librero |
| Horarios | 750 o | Qué tiendas están abiertas y quién atiende |
| Carpintería | 1.000 o | Precios, materiales y horario de Robin |
| IPTV | 1.250 o | Los programas de la tele del día |
| Agricultura | 1.500 o | Cultivos, flores, árboles, plantas silvestres y setas: fases, estaciones, precios, dónde comprar la semilla, qué plantar hoy y una guía básica |
| Combate | 1.500 o | Monstruos por zona: vida, daño, defensa, botín y cómo vencerlos; objetivos del gremio y una guía básica |
| Equipo | 1.500 o | Anillos, botas y amuletos: qué hacen, cómo se consiguen, lo que llevas puesto y qué ponerse para cada actividad |
| Cocina | 1.500 o | Recetas y comidas: ingredientes, efectos, cómo aprenderlas, qué puedes cocinar ya y qué comer para cada actividad |
| Peces, Minerales, Vecinos | 1.500 o cada una | Enciclopedias |

## Personalizar

- `config.json`: tecla (`AbrirMovil`) y posición del icono (`IconoX`, `IconoY`).
- `assets/elio.json`: diálogos, rutina y textos de Elio.
- `arte/`: scripts de Python, sin nada más que instalar, que dibujan los gráficos y el mapa. `movil.py` dibuja el móvil, sus iconos y los fondos de cada estación. Si cambias `taller.py`, ejecuta después `mapa.py`. También puedes editar los PNG de `assets/` directamente.
