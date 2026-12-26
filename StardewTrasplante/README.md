# Trasplantador

Una herramienta para arrancar un cultivo, guardarlo en el inventario y plantarlo después en otra tierra arada o en una maceta, sin que pierda ni un día de crecimiento.

Para instalarlo, sigue las [instrucciones generales](../README.md#instalar-en-windows).

## Conseguirlo

Al llegar a nivel 3 de Agricultura, Pierre te escribe y lo pone a la venta en su tienda por 2.000 o.

## Uso

1. Con el trasplantador en la mano, haz clic en la planta. Pasa a tu inventario tal como está.
2. Lleva la planta en la mano, como si fuera una semilla.
3. Haz clic en tierra arada o en una maceta vacía que tengas al lado. Puede ser en cualquier otro lugar: la casa, el invernadero, un cobertizo...

Puedes arrancar varias seguidas, guardarlas en un cofre o dejarlas para otro día. Las que son idénticas se apilan. El nombre dice cuánto les falta: «Planta de melón (faltan 4 días)».
## Reglas

- Arrancar una planta gasta 4 de energía. Cada nivel de Agricultura lo reduce un 5 %. Plantarla no gasta nada.
- Fuera de la tierra no crece ni se estropea.
- No se puede tirar a la basura, vender ni regalar, para que no la pierdas por error.
- El fertilizante y el riego se quedan en la tierra o la maceta original.
- También saca plantas de las macetas, y las pasa de una a otra.
- Al aire libre no deja plantar fuera de temporada, porque la planta moriría esa noche.
- Sirve cualquier tierra arada, también en el pueblo o el bosque, aunque ahí no se pueda sembrar. Los emparrados no: cortarían el paso a los vecinos. Ara el hueco el mismo día: el juego borra por la noche la tierra vacía de esos sitios.
- Si el juego prohíbe un cultivo en un sitio concreto, como un cactus al aire libre, te dice el motivo.
- En cooperativo, todos los jugadores necesitan la misma versión del mod.
- No mueve plantas muertas, silvestres, cultivos gigantes, árboles ni arbustos, ni la propia maceta.

## Configuración

Después de abrir el juego una vez con el mod, edita `Mods/StardewTrasplante/config.json`:

- `EnergiaPorPlanta`: energía por planta con nivel 0 (`4`). Con `0` no gasta.
- `Precio`: lo que cuesta en la tienda de Pierre (`2000`).
- `NivelAgricultura`: nivel necesario para comprarlo (`3`).

## Requisitos

Stardew Valley 1.6 y SMAPI 4.1 o posterior. Probado con Stardew Valley 1.6.15 y SMAPI 4.5.2.

## Desinstalar

Borra la carpeta `Mods/StardewTrasplante` del juego. Las plantas que hayas movido se quedan donde están, pero planta antes las que lleves en el inventario o en cofres: sin el mod no se pueden usar.
