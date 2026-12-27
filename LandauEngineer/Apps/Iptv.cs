using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace LandauEngineer.Apps;

/// <summary>Da acceso a la programación de la televisión del juego, para emitir exactamente lo mismo.</summary>
internal sealed class PhoneTv : TV
{
    public string Weather() => this.getWeatherForecast();

    // Método privado del juego: si una versión futura lo quita, la isla se queda sin pronóstico y nada más.
    public string IslandWeather() => typeof(TV)
        .GetMethod("getIslandWeatherForecast", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, System.Type.EmptyTypes)
        ?.Invoke(this, null) as string ?? "";

    public string Fortune() => this.getFortuneForecast(Game1.player);
    public string Tip() => this.getTodaysTip();

    /// <summary>Emite la receta de la semana y, como en la tele, el jugador la aprende.</summary>
    public string[] Recipe() => this.getWeeklyRecipe();
}

public static class IptvApp
{
    private sealed record Channel(string Name, string Tagline, Action<SpriteBatch, Microsoft.Xna.Framework.Rectangle> Icon, Func<IEnumerable<string>> Watch);

    private static readonly string[] Ads =
    {
        "¡Enhorabuena! Eres el visitante 1.000.000 del valle. Reclama tu chirivía.",
        "Lewis lo odia: descubre el truco para no pagar en la feria.",
        "Hay 7 limos solteros cerca de tu granja.",
        "Tu antivirus ha caducado. (No tenías.)",
        "Cargando en 4K... en 144p... en acuarela...",
        "Si la imagen se congela, sopla el móvil.",
        "Señal 100% legal. No preguntes de quién es la antena.",
    };

    public static RowsScreen Create() => new("IPTV Pelícano Premium", Build);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        List<Channel> channels = Channels();
        yield return Row.Header($"En directo ({channels.Count})");
        foreach (Channel channel in channels)
        {
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = channel.Icon,
                Text = channel.Name,
                Sub = channel.Tagline,
                Right = "Ver",
                RightColor = Theme.Good,
                OnClick = () => Open(screen, channel),
            };
        }
        if (Game1.dayOfMonth % 7 is not (0 or 3))
            yield return Off("La Reina de la Salsa", "Domingos; repetición los miércoles");
        if (Game1.dayOfMonth % 7 is not (1 or 4))
            yield return Off("Vivir de la tierra", "Lunes y jueves");
        yield return Row.Header("Publicidad");
        foreach (Row row in Row.Paragraph(Ads[Game1.stats.DaysPlayed % Ads.Length], screen.TextWidth))
            yield return row;
    }

    private static Row Off(string name, string when) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item("(F)1466"), Text = name, Sub = when, Color = Theme.Ink * 0.6f, Right = "Sin señal", RightColor = Theme.Bad,
    };

    private static List<Channel> Channels()
    {
        var tv = new PhoneTv();
        int weekday = Game1.dayOfMonth % 7;
        var list = new List<Channel>
        {
            new("El tiempo", "El pronóstico para mañana", Art.Item("(O)681"), () =>
                Game1.player.hasOrWillReceiveMail("Visited_Island") ? new[] { tv.Weather(), tv.IslandWeather() } : new[] { tv.Weather() }),
            new("La pitonisa", "Tu suerte de hoy", Art.Item("(O)74"), () => new[] { tv.Fortune() }),
        };
        if (weekday is 1 or 4)
            list.Add(new("Vivir de la tierra", "El consejo de hoy", Art.Item("(O)472"), () => new[] { tv.Tip() }));
        // La repetición de los miércoles empieza en la segunda semana, igual que en la tele.
        if (weekday == 0 || weekday == 3 && Game1.stats.DaysPlayed > 7)
            list.Add(new("La Reina de la Salsa", weekday == 0 ? "Receta nueva" : "Repetición", Art.Item("(O)194"), () => tv.Recipe()));
        return list;
    }

    private static void Open(RowsScreen screen, Channel channel)
    {
        // Se emite una sola vez al abrir: volver a dibujar la pantalla no debe repetir la receta.
        List<string> lines = channel.Watch().Where(text => !string.IsNullOrWhiteSpace(text)).ToList();
        screen.Phone.Open(new RowsScreen(channel.Name, s => lines.SelectMany(text =>
            Row.Paragraph(text.Replace("^", "\n").Replace("#", " "), s.TextWidth).Append(new Row { Kind = RowKind.Text }))));
    }
}
