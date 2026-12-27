using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Buildings;

namespace LandauEngineer.Apps;

/// <summary>Obras de Robin. Solo consulta: el encargo se hace en persona.</summary>
public static class CarpenterApp
{
    private sealed record Project(string Name, string Description, int Cost, int Days, List<(string Id, int Amount)> Materials,
        System.Action<SpriteBatch, Rectangle>? Icon, string? UpgradeFrom = null, Point? Size = null);

    public static RowsScreen Create() => new("Carpintería", Build);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        (string state, Color color) = ShopHoursApp.State(ShopHoursApp.Carpenter);
        yield return new Row
        {
            Kind = RowKind.Item,
            Icon = Game1.getCharacterFromName("Robin") is { } robin ? Art.Face(robin) : null,
            Text = "Robin",
            Sub = "Ver su horario de hoy",
            Right = state,
            RightColor = color,
            OnClick = () => screen.Phone.Open(new RowsScreen("Carpintería", s => ShopHoursApp.Details(s, ShopHoursApp.Carpenter))),
        };
        yield return Row.Header("Obras disponibles");
        foreach (Project project in Projects())
        {
            bool ready = Game1.player.Money >= project.Cost && project.Materials.All(m => Carried(m.Id) >= m.Amount);
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = project.Icon,
                Text = project.Name,
                Sub = Text.Money(project.Cost),
                Right = ready ? "Listo" : null,
                RightColor = Theme.Good,
                OnClick = () => screen.Phone.Open(new RowsScreen(project.Name, s => Details(s, project))),
            };
        }
    }

    private static IEnumerable<Project> Projects()
    {
        // Las ampliaciones de la casa no están en los datos del juego: precios de la versión 1.6.
        Project? house = Game1.player.HouseUpgradeLevel switch
        {
            0 => new("Ampliar la casa", "Añade una cocina.", 10000, 3, new() { ("(O)388", 450) }, Art.Item("(O)388")),
            1 => new("Ampliar la casa", "Añade dos habitaciones, una de ellas infantil.", 65000, 3, new() { ("(O)709", 100) }, Art.Item("(O)709")),
            2 => new("Construir la bodega", "Un sótano para envejecer queso y vino.", 100000, 3, new(), Art.Item("(O)348")),
            _ => null,
        };
        if (house != null)
            yield return house;

        foreach ((_, BuildingData data) in Game1.buildingData)
        {
            if (data.Builder != "Robin" || (data.BuildCondition != null && !GameStateQuery.CheckConditions(data.BuildCondition)))
                continue;
            string? from = data.BuildingToUpgrade != null && Game1.buildingData.TryGetValue(data.BuildingToUpgrade, out BuildingData? old) ? Text.Parse(old.Name) : null;
            yield return new Project(Text.Parse(data.Name), Text.Parse(data.Description), data.BuildCost, data.BuildDays,
                (data.BuildMaterials ?? new()).Select(m => (ItemRegistry.QualifyItemId(m.ItemId) ?? m.ItemId, m.Amount)).ToList(),
                (b, area) =>
                {
                    Texture2D texture = Game1.content.Load<Texture2D>(data.Texture);
                    Art.Fit(b, texture, data.SourceRect.IsEmpty ? texture.Bounds : data.SourceRect, area);
                },
                from, data.Size);
        }
    }

    private static IEnumerable<Row> Details(RowsScreen screen, Project project)
    {
        yield return new Row { Kind = RowKind.Item, Icon = project.Icon, Text = project.Name, Sub = project.Days > 0 ? $"Tarda {project.Days} días" : "Inmediato" };
        foreach (Row row in Row.Paragraph(project.Description, screen.TextWidth))
            yield return row;
        if (project.UpgradeFrom != null)
            foreach (Row row in Row.Paragraph($"Mejora de: {project.UpgradeFrom}", screen.TextWidth, Theme.Warn))
                yield return row;
        if (project.Size is { X: > 0 } size)
            yield return new Row { Kind = RowKind.Text, Text = $"Ocupa {size.X} x {size.Y} casillas" };

        yield return Row.Header("Qué necesitas");
        yield return Need("Dinero", Art.Coin, Game1.player.Money, project.Cost, 0, Text.Money(project.Cost));
        foreach ((string id, int amount) in project.Materials)
            yield return Need(ItemRegistry.GetDataOrErrorItem(id).DisplayName, Art.Item(id), Carried(id), amount, Stored(id), $"{Carried(id)} / {amount}");

        if (ModEntry.Notes != null)
            yield return new Row
            {
                Kind = RowKind.Button,
                Text = "Apuntar en el bloc",
                OnClick = () => Game1.playSound(ModEntry.Notes.AddPage(AsNote(project)) ? "newRecipe" : "cancel"),
            };
    }

    private static Row Need(string name, System.Action<SpriteBatch, Rectangle> icon, int have, int need, int stored, string right) => new()
    {
        Kind = RowKind.Item,
        Icon = icon,
        Text = name,
        Sub = have >= need ? "Lo llevas encima" : stored > 0 ? $"Faltan {need - have:N0}; {stored:N0} en cofres" : $"Faltan {need - have:N0}",
        Right = right,
        RightColor = have >= need ? Theme.Good : Theme.Bad,
    };

    private static string AsNote(Project project)
    {
        var text = new StringBuilder($"{project.Name}\n- {Text.Money(project.Cost)}\n");
        foreach ((string id, int amount) in project.Materials)
            text.Append($"- {amount} x {ItemRegistry.GetDataOrErrorItem(id).DisplayName}\n");
        return text.ToString();
    }

    private static int Carried(string id) => Game1.player.Items.CountId(id);

    private static int Stored(string id)
    {
        int count = 0;
        Utility.ForEachLocation(location =>
        {
            foreach (Object obj in location.Objects.Values)
                if (obj is StardewValley.Objects.Chest { playerChest.Value: true } chest)
                    count += chest.Items.CountId(id);
            return true;
        });
        return count;
    }
}
