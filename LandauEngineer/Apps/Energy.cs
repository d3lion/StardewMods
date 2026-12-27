using System;
using System.Collections.Generic;
using System.Linq;
using LandauEngineer.Energia;
using Microsoft.Xna.Framework;
using StardewValley;

namespace LandauEngineer.Apps;

/// <summary>Estado de la red de energía y guía para montar cintas.</summary>
public static class EnergyApp
{
    private static readonly string[] Guide =
    {
        "Pon la primera cinta pegada a un cofre o a una máquina, con la flecha saliendo de él.",
        "Sigue el camino con más cintas hasta otro cofre u otra máquina. Se encaminan solas si las pones seguidas.",
        "Haz clic en una cinta para girarla. Para levantarla, usa el pico o el hacha.",
        "Para repartir, saca una cinta por un lado del camino. Si un destino está ocupado, prueba el siguiente.",
        "Pon un filtro en una cinta y haz clic con lo que quieras dejar pasar. Haz clic otra vez para quitarlo.",
        "Para que un horno funcione, guarda también carbón en el cofre del que sale la cinta.",
        "Cada traspaso gasta 1 de energía. Los generadores sirven a todas las cintas, estén donde estén.",
    };

    public static RowsScreen Create() => new("Energía", Build);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        int energy = Grid.Energy, capacity = Grid.Capacity;
        var sources = Grid.Summary().ToList();
        int output = sources.Sum(s => s.Output);

        yield return Row.Header("Almacén");
        yield return new Row
        {
            Kind = RowKind.Picture, PictureHeight = 56,
            Icon = (b, area) =>
            {
                var bar = new Rectangle(area.X + 12, area.Y + 12, area.Width - 24, area.Height - 26);
                Art.Rounded(b, bar, Theme.Edge, 2);
                if (energy > 0)
                    Art.Rounded(b, new Rectangle(bar.X, bar.Y, Math.Max(16, bar.Width * energy / Math.Max(1, capacity)), bar.Height), energy * 5 < capacity ? Theme.Warn : Theme.Good, 2);
                Art.Centered(b, $"{energy} / {capacity}", Game1.smallFont, bar, Theme.Ink);
            },
        };
        string state = capacity == 0 ? "Aún no tienes generadores. Elio los vende en su tienda, y también sus planos."
            : energy == 0 ? "Sin energía: las cintas están paradas."
            : energy == capacity ? "El almacén está lleno."
            : $"Produces hasta {output} cada 10 minutos.";
        foreach (Row row in Row.Paragraph(state, screen.TextWidth, capacity > 0 && energy == 0 ? Theme.Bad : null))
            yield return row;
        yield return new Row { Kind = RowKind.Text, Text = $"Traspasos de hoy: {Grid.MovedToday}" };

        yield return Row.Header("Generadores");
        foreach (Generator generator in Factory.Generators)
        {
            var source = sources.FirstOrDefault(s => s.Generator == generator);
            yield return new Row
            {
                Kind = RowKind.Item, Icon = Art.Item("(BC)" + generator.Id), Text = generator.Name,
                Sub = source.Count == 0 ? "No tienes ninguno" : generator.Id == Factory.MotorId ? $"Tienes {source.Count}. Combustible: {source.Fuel}" : $"Tienes {source.Count}",
                Right = source.Count == 0 ? null : $"+{source.Output}", RightColor = source.Output > 0 ? Theme.Good : Theme.Bad,
                OnClick = () => screen.Phone.Open(new RowsScreen(generator.Name, s => Detail(s, generator))),
            };
        }

        yield return Row.Header("Cómo se montan las cintas");
        foreach (Row row in Guide.SelectMany(g => Row.Bullet(g, screen.TextWidth)))
            yield return row;
    }

    private static IEnumerable<Row> Detail(RowsScreen screen, Generator generator)
    {
        yield return new Row
        {
            Kind = RowKind.Card, Icon = Art.Item("(BC)" + generator.Id), Text = generator.Name, Lines = Row.CardLines(generator.Description, screen.TextWidth),
        };
        yield return Row.Header("Energía cada 10 minutos");
        string[] rates = generator.Id switch
        {
            Factory.MotorId => new[] { "5, mientras tenga combustible y quede sitio en el almacén.", $"Cada carbón da {Grid.FuelOf(ItemRegistry.Create("(O)382"))} en total y cada pila, {Grid.FuelOf(ItemRegistry.Create("(O)787"))}.", "También se puede cargar con una cinta." },
            Factory.SolarId => new[] { "3 con el cielo despejado.", "1 con lluvia o nieve.", "Nada a partir de las 19:00." },
            Factory.WindId => new[] { "5 con viento o tormenta.", "3 con lluvia o nieve.", "1 los demás días." },
            _ => new[] { "2, siempre que toque el agua." },
        };
        foreach (Row row in rates.SelectMany(r => Row.Bullet(r, screen.TextWidth)))
            yield return row;
        yield return Row.Header("Almacén");
        foreach (Row row in Row.Paragraph($"Cada uno añade {generator.Capacity} de capacidad.", screen.TextWidth))
            yield return row;
        yield return Row.Header("Materiales");
        string[] parts = generator.Ingredients.Split(' ');
        for (int i = 0; i < parts.Length; i += 2)
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item("(O)" + parts[i]), Text = ItemRegistry.GetDataOrErrorItem("(O)" + parts[i]).DisplayName, Right = "x" + parts[i + 1] };
        bool known = Game1.player.craftingRecipes.ContainsKey(generator.Id);
        foreach (Row row in Row.Paragraph(known ? "Ya tienes los planos: puedes fabricarlo." : $"Elio vende los planos por {Text.Money(generator.RecipePrice)}, o el aparato montado por {Text.Money(generator.Price)}.", screen.TextWidth, known ? Theme.Good : null))
            yield return row;
    }
}
