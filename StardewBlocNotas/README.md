# Bloc de Notas para Stardew Valley

Un bloc de notas dentro del juego para apuntar objetivos y recordatorios. Se abre desde una libretita en la esquina superior izquierda.

Para instalarlo, sigue las [instrucciones generales](../README.md#instalar-en-windows).

## Uso

| Acción | Cómo |
|---|---|
| Abrir | Clic en la libretita o tecla `N` |
| Cerrar | `Esc` o la X |
| Cambiar de página | Flechas `<` `>` o `Re Pág` / `Av Pág` |
| Añadir página | **Nueva** |
| Borrar página | **Borrar** (si tiene texto, pide un segundo clic) |

Las notas se guardan solas y son distintas para cada partida y personaje. Actualizar o quitar el mod no las borra.

## Cooperativo

- Las notas viajan con tu personaje en la partida del anfitrión: las tendrás aunque entres desde otro ordenador.
- El botón de arriba a la derecha pasa de tus notas a las de los demás jugadores, en modo solo lectura.
- Todos los que quieran usarlo necesitan la versión 1.1 o posterior.
- Si no quieres que los demás lean tu bloc, pon `CompartirNotas` en `false`.
- Como el resto de la partida, las notas quedan grabadas al dormir. Además se guarda al momento una copia en tu ordenador y otra en el del anfitrión.

## Configuración

Después de abrir el juego una vez con el mod, edita `Mods/StardewBlocNotas/config.json`:

- `AbrirBloc`: tecla para abrirlo (`N`).
- `CompartirNotas`: permite que los demás jugadores lean tu bloc.
- `MostrarIcono`: muestra u oculta la libretita.
- `IconoX`, `IconoY`: posición del icono.

## Requisitos

Stardew Valley 1.6 y SMAPI 4.1 o posterior. Probado con Stardew Valley 1.6.15 y SMAPI 4.5.2.

## Desinstalar

Borra la carpeta `Mods/StardewBlocNotas` del juego.
