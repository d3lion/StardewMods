# Mods de Stardew Valley

Mis mods para Stardew Valley 1.6, en español.

| Mod | Qué hace |
|---|---|
| [Bloc de Notas](StardewBlocNotas/) | Un bloc dentro del juego, con varias páginas. En cooperativo podéis leer el bloc de los demás. |
| [Móvil del Valle](StardewMovil/) | Una tienda de electrónica en la montaña, un vecino nuevo y un móvil con apps: calendario, horarios, IPTV, carpintería y enciclopedias. |
| [Trasplantador](StardewTrasplante/) | Una herramienta para mover tus cultivos de sitio sin perder su crecimiento. |
| [Silbido](StardewSilbido/) | Pulsa Z para silbar y que tu caballo venga a tu lado, estés donde estés al aire libre. |
| [BiggerBackpack](BiggerBackpack/) | Pierre vende una mochila más: 12 huecos extra por 50.000 de oro, hasta 48. |
| [Armario](StardewArmario/) | Un armario que te regala Robin: guarda conjuntos de equipo y herramientas con nombre y cámbiate con un clic. |
| [Cocina exterior](StardewCocina/) | Robin construye en tu granja una cocina al aire libre con su propia nevera. |
| [Permiso](StardewPermiso/) | Pulsa B para pedir a un vecino o a tu mascota que se aparte cuando te corta el paso. |
| [Riego de techo](StardewRiego/) | Robin instala regaderas de iridio en el techo del invernadero: riegan solas todas las parcelas cada mañana. |
| [Ascensor de la Caverna Calavera](StardewAscensor/) | Robin arregla un ascensor en la Caverna Calavera, con una parada cada 5 niveles ya alcanzados. |

Son independientes: puedes instalar uno solo. Si tienes el bloc y el móvil, el bloc aparece también como app del móvil.

## Instalar en Windows

**[⬇ Descargar el instalador](https://github.com/d3lion/StardewMods/releases/latest/download/StardewMods-Instalador.zip)**

1. Clic derecho en el ZIP → **Extraer todo**.
2. Abre la carpeta extraída y haz doble clic en **`Instalar.bat`**.
3. Elige los mods que quieras. Descarga siempre la última versión.

Vuelve a abrirlo para actualizar: indica qué tienes instalado y qué ha cambiado. Conserva tu configuración y tus partidas. Si encuentra un mod repetido, que SMAPI no cargaría, deja una sola copia y aparta las demás sin borrarlas. Si falta [SMAPI](https://smapi.io), el cargador de mods, lo descarga de su GitHub oficial y lo instala.

Si Windows muestra un aviso azul, es porque el instalador no está firmado: **Más información → Ejecutar de todas formas**. Es un script de texto que puedes leer en [`instalador/`](instalador/).

> Juega abriendo `StardewModdingAPI.exe` o el acceso directo «Stardew Valley (con mods)». Desde el ejecutable normal los mods no se cargan.

### Un solo mod

En la [última versión](https://github.com/d3lion/StardewMods/releases/latest) está también el ZIP de cada mod, con su propio `Instalar.bat`.

### Linux, macOS o instalación manual

Instala SMAPI y copia en `Mods` la carpeta del mod que hay dentro de `archivos` en su ZIP.

## Cooperativo

Todos los jugadores deben tener los mismos mods y la misma versión. Las excepciones son Silbido y BiggerBackpack, que basta con que los tenga quien quiera usarlos, y Permiso, que necesitan el anfitrión y quien quiera usarlo.

## Compilar

Necesitas el SDK de .NET 6 o posterior y el juego con SMAPI.

- `dotnet build StardewMovil` compila un mod y lo copia a `Mods`.
- `empaquetar.ps1` crea en `dist/` todo lo que se sube a cada publicación.

## Licencia

[MIT](LICENSE). Proyecto de aficionado, sin relación con ConcernedApe.
