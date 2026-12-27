# LandauEngineer

Antes se llamaba **Móvil del Valle**. Tu partida conserva el móvil, las apps y la amistad con Elio.

Elio, un antiguo empleado de Joja que habla poco de ello, ha abierto un taller de electrónica en la montaña, al este de la casa de Robin.

## Conseguir el móvil

1. A partir del segundo día recibirás una carta de Elio.
2. Llévale 3 lingotes de cobre.
3. Cómprale el móvil en el mostrador por 2.000 o. Atiende de 9:00 a 17:00, menos los domingos.

El móvil aparece arriba a la izquierda. Ábrelo con `P` o con el ratón. En cooperativo cada jugador tiene su encargo, su móvil y sus apps.

## Apps

La tienda explica para qué sirve cada una; toca una app para ver todo lo que hace antes de comprarla.

| App | Precio | Qué muestra |
|---|---|---|
| Notas | Gratis | Tu [Bloc de Notas](../StardewBlocNotas/), si lo tienes instalado |
| Energía | Gratis | Tus generadores, la energía que queda y cómo montar cintas |
| Calendario | 500 o | Cumpleaños y festivales |
| Horarios | 750 o | Qué tiendas están abiertas y quién atiende |
| Carpintería | 1.000 o | Precios, materiales y horario de Robin |
| IPTV | 1.250 o | Los programas de la tele del día |
| Agricultura | 1.500 o | Cultivos, flores, árboles, plantas silvestres y setas: fases, estaciones, precios, dónde comprar la semilla, qué plantar hoy y una guía básica |
| Combate | 1.500 o | Monstruos por zona: vida, daño, defensa, botín y cómo vencerlos; objetivos del gremio y una guía básica |
| Peces, Minerales, Vecinos | 1.500 o cada una | Enciclopedias |

## Energía, cintas y filtros

Cuando tienes el móvil, Elio te escribe y te manda diez cintas. En su tienda vende los aparatos montados y los planos para fabricarlos.

| Objeto | Precio | Planos | Materiales |
|---|---|---|---|
| Motor Landau | 3.000 o | 2.000 o | 5 lingotes de hierro, 5 de cobre, 25 piedras |
| Placa solar Landau | 6.000 o | 5.000 o | 10 cuarzos refinados, 3 lingotes de oro, 1 pila |
| Aerogenerador | 5.000 o | 4.000 o | 5 lingotes de hierro, 10 maderas nobles, 1 tela |
| Rueda hidráulica | 4.000 o | 3.000 o | 15 maderas nobles, 3 lingotes de hierro, 3 de cobre |
| Cinta transportadora | 100 o | 1.000 o | Salen 10 con 1 lingote de hierro, 1 de cobre y 5 fibras |
| Filtro para cintas | 400 o | 1.000 o | 1 cuarzo refinado, 1 lingote de cobre |

### Generadores

Toda la energía va a un almacén común: un generador en la granja sirve también a las cintas de un cobertizo. Cada traspaso gasta 1.

| Generador | Energía cada 10 minutos | Capacidad |
|---|---|---|
| Motor | 5 con combustible: cada carbón da 25 y cada pila, 300 | 200 |
| Placa solar | 3 con sol, 1 con lluvia o nieve, nada desde las 19:00 | 100 |
| Aerogenerador | 5 con viento o tormenta, 3 con lluvia o nieve, 1 los demás días | 100 |
| Rueda hidráulica | 2, si toca el agua | 100 |

El motor solo quema lo que falta para llenar el almacén. Si lo retiras, pierdes el combustible que tenga dentro.

### Cintas

1. Pon la primera cinta pegada a un cofre o a una máquina, con la flecha saliendo de él.
2. Sigue hasta otro cofre u otra máquina. Si las pones seguidas, se encaminan solas.
3. Haz clic en una cinta para girarla. Levántala con el pico o el hacha.

- De los cofres se lleva montones enteros; a las máquinas, solo lo que necesitan. El carbón de los hornos sale del mismo cofre.
- Recoge lo que han terminado las máquinas y lo que guarda el recolector automático.
- Para repartir, saca una cinta por un lado del camino. Si un destino está ocupado o lleno, prueba el siguiente.
- Los objetos no se pierden: no salen de su sitio hasta que llegan al otro lado.
- Funcionan con cofres normales y grandes. Mientras alguien tiene un cofre abierto, las cintas esperan.

### Filtros

Haz clic en una cinta con el filtro en la mano. Después haz clic con cada objeto que quieras dejar pasar, hasta seis. Vuelve a hacer clic con uno para quitarlo. En los cruces, las cintas cuyo filtro pide el objeto van primero. Al levantar la cinta recuperas el filtro.

En cooperativo todos necesitan la misma versión del mod. Las cintas las mueve el anfitrión.

## Personalizar

- `config.json`: tecla (`AbrirMovil`) y posición del icono (`IconoX`, `IconoY`).
- `assets/elio.json`: diálogos, rutina y textos de Elio.
- `arte/`: scripts de Python, sin nada más que instalar, que dibujan los gráficos y el mapa. `movil.py` dibuja el móvil, sus iconos y los fondos de cada estación; `energia.py`, los generadores y las cintas. Si cambias `taller.py`, ejecuta después `mapa.py`. También puedes editar los PNG de `assets/` directamente.

## Desinstalar

Antes de borrar la carpeta `Mods/LandauEngineer`, levanta las cintas y guarda los generadores: sin el mod no se pueden usar.
