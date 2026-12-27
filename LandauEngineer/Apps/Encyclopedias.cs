using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.Characters;
using StardewValley.Locations;

namespace LandauEngineer.Apps;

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
    private static readonly (MineralKind Kind, string Title)[] Sections =
    {
        (MineralKind.Ore, "Menas y carbón"), (MineralKind.Bar, "Lingotes"), (MineralKind.Gem, "Gemas"),
        (MineralKind.Geode, "Geodas"), (MineralKind.Material, "Otros materiales"), (MineralKind.Mineral, "Minerales"),
    };

    public static RowsScreen Create() => new("Minerales", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        List<Mineral> found = GameData.AllMinerals.Where(m => screen.Matches(m.Name)).ToList();
        if (found.Count == 0)
            yield return Row.Header("Sin resultados");
        foreach ((MineralKind kind, string title) in Sections)
        {
            List<Mineral> here = found.Where(m => m.Kind == kind).ToList();
            if (here.Count == 0)
                continue;
            yield return Row.Header(title);
            foreach (Mineral mineral in here)
                yield return ToRow(screen, mineral);
        }
    }

    /// <summary>Los materiales no se donan: solo gemas y minerales.</summary>
    private static bool ForMuseum(Mineral mineral) => mineral.Kind is MineralKind.Gem or MineralKind.Mineral;

    private static Row ToRow(RowsScreen screen, Mineral mineral) => new()
    {
        Kind = RowKind.Item,
        Icon = Art.Item(mineral.Id),
        Text = mineral.Name,
        Sub = mineral.Price > 0 ? Text.Money(mineral.Price) : null,
        Right = ForMuseum(mineral) && LibraryMuseum.HasDonatedArtifact(mineral.Id) ? "Donado" : null,
        RightColor = Theme.Good,
        OnClick = () => screen.Phone.Open(new RowsScreen(mineral.Name, s => Details(s, mineral))),
    };

    private static IEnumerable<Row> Details(RowsScreen screen, Mineral mineral)
    {
        bool museum = ForMuseum(mineral), donated = museum && LibraryMuseum.HasDonatedArtifact(mineral.Id);
        yield return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(mineral.Id), Text = mineral.Name,
            Right = !museum ? null : donated ? "Donado" : "Sin donar", RightColor = donated ? Theme.Good : Theme.Warn,
        };
        foreach (Row row in Row.Paragraph(ItemRegistry.GetDataOrErrorItem(mineral.Id).Description, screen.TextWidth))
            yield return row;
        if (mineral.Price > 0)
            yield return new Row { Kind = RowKind.Item, Text = "Precio base", Right = Text.Money(mineral.Price) };
        if (!museum)
            yield return new Row { Kind = RowKind.Item, Text = "Llevas encima", Right = $"{Game1.player.Items.CountId(mineral.Id)}" };

        yield return Row.Header("Cómo se consigue");
        if (mineral.MineNote != null)
            foreach (Row row in Row.Paragraph(mineral.MineNote, screen.TextWidth))
                yield return row;
        foreach (string geode in mineral.Geodes)
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(geode), Text = ItemRegistry.GetDataOrErrorItem(geode).DisplayName, Sub = "Se abre en la herrería" };
        if (mineral.MineNote == null && mineral.Geodes.Count == 0)
            yield return new Row { Kind = RowKind.Text, Text = "El juego no indica un origen fijo." };

        foreach ((string ore, var smelt) in GameData.Smelting)
        {
            if (mineral.Id != ore && mineral.Id != smelt.Bar)
                continue;
            yield return Row.Header("En el horno");
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(ore), Text = ItemRegistry.GetDataOrErrorItem(ore).DisplayName, Right = $"x{smelt.Count}" };
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item("(O)382"), Text = ItemRegistry.GetDataOrErrorItem("(O)382").DisplayName, Right = "x1" };
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(smelt.Bar), Text = ItemRegistry.GetDataOrErrorItem(smelt.Bar).DisplayName, Sub = "Lo que obtienes", Right = smelt.Time };
        }
        if (GameData.ToolUpgrades.TryGetValue(mineral.Id, out int cost))
        {
            yield return Row.Header("Para qué sirve");
            foreach (Row row in Row.Paragraph($"Con 5 y {Text.Money(cost)}, Clint te mejora una herramienta.", screen.TextWidth))
                yield return row;
        }

        List<PlantData.Offer> offers = museum ? new() : PlantData.OffersOf(mineral.Id);
        if (offers.Count > 0)
            yield return Row.Header("Dónde se compra");
        foreach (PlantData.Offer offer in offers)
            yield return new Row { Kind = RowKind.Item, Text = offer.Shop, Sub = offer.Price.Contains(" x ") ? $"Por {offer.Price}" : offer.When, Right = offer.Price.Contains(" x ") ? null : offer.Price };

        var monsters = MonsterData.All.SelectMany(m => m.Drops.Where(d => d.Id == mineral.Id && d.Chance >= 0.05).Select(d => (Monster: m, d.Chance))).OrderByDescending(p => p.Chance).ToList();
        if (monsters.Count > 0)
            yield return Row.Header("Monstruos que lo sueltan");
        foreach (var (monster, chance) in monsters)
            yield return new Row { Kind = RowKind.Item, Icon = MonsterData.Portrait(monster), Text = monster.Name, Right = MonsterData.ChanceText(chance) };

        if (mineral.Kind != MineralKind.Geode)
            yield break;
        yield return Row.Header("Puede llevar dentro");
        foreach (Mineral inside in GameData.AllMinerals.Where(m => m.Geodes.Contains(mineral.Id)))
            yield return ToRow(screen, inside);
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
