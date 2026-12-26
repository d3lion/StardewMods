# Trasplantador

Una herramienta para mover un cultivo a otra tierra arada sin que pierda ni un día de crecimiento.

Para instalarlo, sigue las [instrucciones generales](../README.md#instalar-en-windows).

## Conseguirlo

Al llegar a nivel 3 de Agricultura, Pierre te escribe y lo pone a la venta en su tienda por 2.000 o.

## Uso

1. Con el trasplantador en la mano, haz clic en la planta. Se marca en verde y sigue en su sitio.
2. Haz clic en la tierra arada y vacía de destino. Tienes que estar al lado, como con las demás herramientas.

Para cancelar, haz clic derecho, pulsa otra vez la misma planta o cambia de objeto. La planta no se mueve hasta el segundo clic: nunca se pierde.

## Reglas

- Cada planta gasta 4 de energía. Cada nivel de Agricultura lo reduce un 5 %.
- El fertilizante y el riego se quedan en la tierra original.
- El destino tiene que estar en el mismo mapa: todavía no se puede pasar de la granja al invernadero.
- No mueve plantas muertas, silvestres, cultivos gigantes, árboles, arbustos ni macetas.

## Configuración

Después de abrir el juego una vez con el mod, edita `Mods/StardewTrasplante/config.json`:

- `EnergiaPorPlanta`: energía por planta con nivel 0 (`4`). Con `0` no gasta.
- `Precio`: lo que cuesta en la tienda de Pierre (`2000`).
- `NivelAgricultura`: nivel necesario para comprarlo (`3`).

## Requisitos

Stardew Valley 1.6 y SMAPI 4.1 o posterior. Probado con Stardew Valley 1.6.15 y SMAPI 4.5.2.

## Desinstalar

Borra la carpeta `Mods/StardewTrasplante` del juego. Las plantas que hayas movido se quedan donde están.
