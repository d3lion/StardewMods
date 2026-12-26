# Trasplantador

Una herramienta para mover un cultivo a otra tierra arada o a una maceta, aunque sea en otro lugar, sin que pierda ni un día de crecimiento.

Para instalarlo, sigue las [instrucciones generales](../README.md#instalar-en-windows).

## Conseguirlo

Al llegar a nivel 3 de Agricultura, Pierre te escribe y lo pone a la venta en su tienda por 2.000 o.

## Uso

1. Con el trasplantador en la mano, haz clic en la planta. Se marca en verde y sigue en su sitio.
2. Ve al destino, en el mismo mapa o en otro: la casa, el invernadero, un cobertizo... No cambies de objeto por el camino.
3. Haz clic en la tierra arada o en la maceta vacía. Tienes que estar al lado, como con las demás herramientas.

Para cancelar, haz clic derecho, pulsa otra vez la misma planta o cambia de objeto. La planta no se mueve hasta el segundo clic: nunca se pierde.

## Reglas

- Cada planta gasta 4 de energía. Cada nivel de Agricultura lo reduce un 5 %.
- El fertilizante y el riego se quedan en la tierra o la maceta original.
- También saca plantas de las macetas, y las pasa de una a otra.
- Al aire libre no deja plantar fuera de temporada, porque la planta moriría esa noche.
- Sirve cualquier tierra arada, también en el pueblo o el bosque, aunque ahí no se pueda sembrar. Los emparrados no: cortarían el paso a los vecinos. Ara el hueco el mismo día: el juego borra por la noche la tierra vacía de esos sitios.
- Si el juego prohíbe un cultivo en un sitio concreto, como un cactus al aire libre, te dice el motivo.
- En cooperativo, los invitados pueden llevar plantas desde la granja, la casa y el invernadero. Desde otros mapas, la elección se cancela al salir y la planta se queda donde estaba.
- No mueve plantas muertas, silvestres, cultivos gigantes, árboles ni arbustos, ni la propia maceta.

## Configuración

Después de abrir el juego una vez con el mod, edita `Mods/StardewTrasplante/config.json`:

- `EnergiaPorPlanta`: energía por planta con nivel 0 (`4`). Con `0` no gasta.
- `Precio`: lo que cuesta en la tienda de Pierre (`2000`).
- `NivelAgricultura`: nivel necesario para comprarlo (`3`).

## Requisitos

Stardew Valley 1.6 y SMAPI 4.1 o posterior. Probado con Stardew Valley 1.6.15 y SMAPI 4.5.2.

## Desinstalar

Borra la carpeta `Mods/StardewTrasplante` del juego. Las plantas que hayas movido se quedan donde están.
