using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.Characters;
using StardewValley.Locations;

namespace StardewMovil.Apps;

public static class FishApp
{
    public static RowsScreen Create() => new("Peces", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        List<Fish> found = GameData.AllFish.Where(f => screen.Matches(f.Name)).ToList();
        List<Fish> today = found.Where(f => f.AvailableToday()).ToList();
        if (today.Count > 0)
        {
            yield return Row.Header($"Hoy se pueden pescar ({today.Count})");
            foreach (Fish fish in today)
                yield return ToRow(screen, fish);
        }
        yield return Row.Header(found.Count == 0 ? "Sin resultados" : "El resto");
        foreach (Fish fish in found.Except(today))
            yield return ToRow(screen, fish);
    }

    private static Row ToRow(RowsScreen screen, Fish fish) => new()
    {
        Kind = RowKind.Item,
        Icon = Art.Item(fish.Id),
        Text = fish.Name,
        Sub = fish.IsTrap ? "Nasa" : fish.Hours,
        Right = fish.Caught ? "Pescado" : null,
        RightColor = Theme.Good,
        OnClick = () => screen.Phone.Open(new RowsScreen(fish.Name, s => Details(s, fish))),
    };

    private static IEnumerable<Row> Details(RowsScreen screen, Fish fish)
    {
        var data = ItemRegistry.GetDataOrErrorItem(fish.Id);
        yield return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(fish.Id), Text = fish.Name,
            Sub = fish.Legendary ? "Legendario" : null, Right = fish.Caught ? "Pescado" : "Sin pescar", RightColor = fish.Caught ? Theme.Good : Theme.Warn,
        };
        foreach (Row row in Row.Paragraph(data.Description, screen.TextWidth))
            yield return row;
        yield return new Row { Kind = RowKind.Item, Text = "Precio base", Right = Text.Money(ItemRegistry.Create(fish.Id).salePrice(true) / 2) };
        if (fish.IsTrap)
        {
            yield return new Row { Kind = RowKind.Item, Text = "Se captura con nasa", Right = fish.TrapWater };
            yield break;
        }
        yield return new Row { Kind = RowKind.Item, Text = "Hora", Right = fish.Hours };
        yield return new Row { Kind = RowKind.Item, Text = "Clima", Right = fish.Weather };
        yield return new Row { Kind = RowKind.Item, Text = "Dificultad", Right = $"{fish.Difficulty} / 110" };
        yield return Row.Header("Dónde");
        if (fish.Places.Count == 0)
            yield return new Row { Kind = RowKind.Text, Text = "El juego no indica una zona fija." };
        foreach (FishPlace place in fish.Places)
            yield return new Row { Kind = RowKind.Item, Text = place.Name, Sub = place.Note ?? Text.Seasons(place.Seasons) };
    }
}

public static class MineralApp
{
    public static RowsScreen Create() => new("Minerales", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        foreach (var group in GameData.AllMinerals.Where(m => screen.Matches(m.Name)).GroupBy(m => m.Gem).OrderByDescending(g => g.Key))
        {
            yield return Row.Header(group.Key ? "Gemas" : "Minerales");
            foreach (Mineral mineral in group)
            {
                bool donated = LibraryMuseum.HasDonatedArtifact(mineral.Id);
                yield return new Row
                {
                    Kind = RowKind.Item,
                    Icon = Art.Item(mineral.Id),
                    Text = mineral.Name,
                    Sub = Text.Money(mineral.Price),
                    Right = donated ? "Donado" : null,
                    RightColor = Theme.Good,
                    OnClick = () => screen.Phone.Open(new RowsScreen(mineral.Name, s => Details(s, mineral))),
                };
            }
        }
    }

    private static IEnumerable<Row> Details(RowsScreen screen, Mineral mineral)
    {
        bool donated = LibraryMuseum.HasDonatedArtifact(mineral.Id);
        yield return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(mineral.Id), Text = mineral.Name,
            Right = donated ? "Donado" : "Falta en el museo", RightColor = donated ? Theme.Good : Theme.Warn,
        };
        foreach (Row row in Row.Paragraph(ItemRegistry.GetDataOrErrorItem(mineral.Id).Description, screen.TextWidth))
            yield return row;
        yield return new Row { Kind = RowKind.Item, Text = "Precio base", Right = Text.Money(mineral.Price) };
        yield return Row.Header("Cómo se consigue");
        if (mineral.MineNote != null)
            foreach (Row row in Row.Paragraph(mineral.MineNote, screen.TextWidth))
                yield return row;
        foreach (string geode in mineral.Geodes)
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(geode), Text = ItemRegistry.GetDataOrErrorItem(geode).DisplayName, Sub = "Ábrela en la herrería" };
        if (mineral.MineNote == null && mineral.Geodes.Count == 0)
            yield return new Row { Kind = RowKind.Text, Text = "El juego no indica un origen fijo." };
    }
}

public static class VillagerApp
{
    public static RowsScreen Create() => new("Vecinos", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        foreach (NPC npc in GameData.KnownVillagers().Where(n => screen.Matches(n.displayName)))
        {
            Friendship? friendship = Game1.player.friendshipData.GetValueOrDefault(npc.Name);
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = Art.Face(npc),
                Text = npc.displayName,
                Sub = Birthday(npc),
                Right = npc.isBirthday() ? "¡Hoy!" : friendship != null ? $"{friendship.Points / 250} <" /* la fuente dibuja "<" como un corazón */ : null,
                RightColor = Theme.Bad,
                OnClick = () => screen.Phone.Open(new RowsScreen(npc.displayName, s => Details(s, npc))),
            };
        }
    }

    private static string Birthday(NPC npc) =>
        Utility.TryParseEnum(npc.Birthday_Season, out Season season) ? $"{npc.Birthday_Day} de {Text.SeasonName(season).ToLower()}" : "Cumpleaños desconocido";

    private static IEnumerable<Row> Details(RowsScreen screen, NPC npc)
    {
        CharacterData? data = npc.GetData();
        yield return new Row { Kind = RowKind.Item, Icon = Art.Face(npc), Text = npc.displayName, Sub = Birthday(npc) };
        string home = data?.Home?.FirstOrDefault()?.Location is { } name ? GameData.PlaceName(name) : "";
        if (home.Length > 0)
            yield return new Row { Kind = RowKind.Item, Text = "Vive en", Sub = home };
        if (Game1.player.friendshipData.TryGetValue(npc.Name, out Friendship? friendship))
        {
            yield return new Row { Kind = RowKind.Item, Text = "Amistad", Right = $"{friendship.Points / 250} corazones" };
            yield return new Row
            {
                Kind = RowKind.Item, Text = "Regalos esta semana", Right = $"{friendship.GiftsThisWeek} / 2",
                Sub = friendship.GiftsToday > 0 ? "Hoy ya le has regalado" : null,
            };
            yield return new Row { Kind = RowKind.Item, Text = "Habéis hablado hoy", Right = friendship.TalkedToToday ? "Sí" : "No", RightColor = friendship.TalkedToToday ? Theme.Good : Theme.Warn };
        }
        foreach ((string title, List<string> gifts) in GameData.GiftsOf(npc))
        {
            if (gifts.Count == 0)
                continue;
            yield return Row.Header(title);
            foreach (string gift in gifts)
            {
                yield return int.TryParse(gift, out int category) && category < 0
                    ? new Row { Kind = RowKind.Item, Text = Object.GetCategoryDisplayName(category), Sub = "Cualquiera, con excepciones" }
                    : new Row { Kind = RowKind.Item, Icon = Art.Item(gift), Text = ItemRegistry.GetDataOrErrorItem(gift).DisplayName };
            }
        }
    }
}
