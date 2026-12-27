using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.GameData.FruitTrees;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Shops;
using StardewValley.GameData.WildTrees;
using SObject = StardewValley.Object;

namespace LandauEngineer.Apps;

public enum PlantKind { Crop, Flower, FruitTree, WildTree, Bush, Wild, Mushroom }

/// <summary>Una ficha de la enciclopedia. <c>Id</c> es lo que da la planta y <c>Seed</c> lo que se planta.</summary>
public sealed record PlantInfo(PlantKind Kind, string Name, string Id, string? Seed, IReadOnlyCollection<Season>? Seasons)
{
    public CropData? Crop { get; init; }
    public FruitTreeData? FruitTree { get; init; }
    public WildTreeData? WildTree { get; init; }
    public List<(string Place, HashSet<Season>? Seasons)> Places { get; init; } = new();
    public string? Note { get; init; }
    /// <summary>Solo se puede cultivar bajo techo (o en la isla).</summary>
    public bool Indoors { get; init; }

    /// <summary>Solo se tiene durante un encargo: no se recomienda para plantar hoy.</summary>
    private const string QiBean = "(O)890";

    public bool InSeason => this.Seasons == null || this.Seasons.Contains(Game1.season);
    public int GrowDays => this.Crop?.DaysInPhase.Sum() ?? 0;

    /// <summary>Días que quedan al aire libre antes de que la planta muera por el cambio de estación.</summary>
    public int DaysLeft
    {
        get
        {
            if (this.Seasons == null || this.Seasons.Count == 4)
                return int.MaxValue;
            if (!this.InSeason)
                return -1;
            int days = 28 - Game1.dayOfMonth;
            for (int next = ((int)Game1.season + 1) % 4; this.Seasons.Contains((Season)next); next = (next + 1) % 4)
                days += 28;
            return days;
        }
    }

    public bool PlantToday => this.Crop != null && this.Seed != QiBean && !this.Indoors && this.DaysLeft >= this.GrowDays;
}

public static class PlantData
{
    private static List<PlantInfo>? Cache;

    private static readonly Season[] Outdoor = { Season.Spring, Season.Summer, Season.Fall };

    // El juego no da nombre a los árboles silvestres; los tipos repetidos (otra palmera, otro árbol musgoso) se omiten.
    private static readonly Dictionary<string, (string Name, string? Note)> TreeNames = new()
    {
        ["1"] = ("Roble", null), ["2"] = ("Arce", null), ["3"] = ("Pino", null),
        ["8"] = ("Caoba", "Da madera noble al talarlo."),
        ["7"] = ("Árbol seta", "En invierno se queda en un tocón y vuelve a brotar en primavera."),
        ["6"] = ("Palmera", "Crece en el desierto y en la Isla Jengibre. Sacúdela por si cae un coco."),
        ["10"] = ("Árbol musgoso", "Aparece con la lluvia verde del verano."),
        ["12"] = ("Helecho gigante", "Aparece con la lluvia verde del verano."),
        ["13"] = ("Árbol místico", "Aprendes a fabricar su semilla con la maestría de recolección."),
    };

    // Lo que está en el código del juego y no en sus datos.
    private static readonly Dictionary<string, (Season[]? Seasons, string Note)> WildNotes = new()
    {
        ["(O)296"] = (new[] { Season.Spring }, "Sacude los arbustos con bayas del 15 al 18 de primavera."),
        ["(O)410"] = (new[] { Season.Fall }, "Del 8 al 11 de otoño también sale al sacudir los arbustos con bayas."),
        ["(O)399"] = (new[] { Season.Spring }, "Brota en el sur del bosque."),
        ["(O)412"] = (new[] { Season.Winter }, "Cava con la azada en invierno, sobre todo donde asoman gusanos."),
        ["(O)416"] = (new[] { Season.Winter }, "Cava con la azada en invierno, sobre todo donde asoman gusanos."),
        ["(O)78"] = (null, "Rompe cajas y cava en las minas."),
        ["(O)422"] = (null, "Busca en las minas, a partir del piso 81."),
        ["(O)420"] = (null, "También sale en las minas."),
        ["(O)829"] = (null, "Cava con la azada en la Isla Jengibre."),
        ["(O)851"] = (null, "Crece dentro del volcán de la Isla Jengibre."),
    };

    private static readonly Dictionary<string, string> CropNotes = new()
    {
        ["499"] = "Dona al museo el artefacto Semilla milenaria: Gunther te da una semilla y la receta.",
        ["433"] = "Cada grano sirve de cosecha y de semilla.",
        ["885"] = "No necesita riego.",
        ["890"] = "Solo durante el encargo del Sr. Qi.",
        ["495"] = "Se fabrican con plantas silvestres de primavera. Dan una de ellas al azar.",
        ["496"] = "Se fabrican con plantas silvestres de verano. Dan una de ellas al azar.",
        ["497"] = "Se fabrican con plantas silvestres de otoño. Dan una de ellas al azar.",
        ["498"] = "Se fabrican con plantas silvestres de invierno. Dan una de ellas al azar.",
    };

    public static bool IsWildSeed(string? seed) => seed is "(O)495" or "(O)496" or "(O)497" or "(O)498";

    public static void Clear() => Cache = null;

    public static List<PlantInfo> All => Cache ??= Crops().Concat(FruitTrees()).Concat(WildTrees()).Append(Tea()).Concat(Wild())
        .OrderBy(p => p.Name, StringComparer.CurrentCulture).ToList();

    public static string NameOf(string id) => ItemRegistry.GetDataOrErrorItem(id).DisplayName;

    private static IEnumerable<PlantInfo> Crops()
    {
        foreach ((string key, CropData data) in Game1.cropData)
        {
            string seed = "(O)" + key;
            if (data.HarvestItemId == null || ItemRegistry.QualifyItemId(data.HarvestItemId) is not { } id || !ItemRegistry.Exists(seed))
                continue;
            bool wild = IsWildSeed(seed);
            bool flower = ItemRegistry.GetDataOrErrorItem(id).Category == SObject.flowersCategory;
            yield return new PlantInfo(flower ? PlantKind.Flower : PlantKind.Crop, NameOf(wild ? seed : id), wild ? seed : id, seed, data.Seasons)
            {
                Crop = data,
                Note = CropNotes.GetValueOrDefault(key),
                Indoors = data.PlantableLocationRules?.Any(rule => rule.Condition?.Contains("LOCATION_IS_OUTDOORS") == true) == true,
            };
        }
    }

    private static IEnumerable<PlantInfo> FruitTrees()
    {
        foreach ((string key, FruitTreeData data) in Game1.fruitTreeData)
            if (data.Fruit?.FirstOrDefault()?.ItemId is { } fruit && ItemRegistry.QualifyItemId(fruit) is { } id && ItemRegistry.Exists("(O)" + key))
                yield return new PlantInfo(PlantKind.FruitTree, NameOf("(O)" + key).Replace("Brote de ", "").Capital(), id, "(O)" + key, data.Seasons) { FruitTree = data };
    }

    private static IEnumerable<PlantInfo> WildTrees()
    {
        foreach ((string key, WildTreeData data) in DataLoader.WildTrees(Game1.content))
            if (TreeNames.TryGetValue(key, out var info) && data.SeedItemId != null && ItemRegistry.QualifyItemId(data.SeedItemId) is { } seed)
                yield return new PlantInfo(PlantKind.WildTree, info.Name, seed, seed, null) { WildTree = data, Note = info.Note };
    }

    private static PlantInfo Tea() => new(PlantKind.Bush, "Planta de té", "(O)815", "(O)251", Outdoor)
    {
        Note = "Caroline te enseña a fabricar el arbolito cuando os hacéis amigos. Tarda 20 días en crecer, no necesita riego y da una hoja al día la última semana de cada estación, menos en invierno. Bajo techo también da en invierno.",
    };

    private static IEnumerable<PlantInfo> Wild()
    {
        var found = new Dictionary<string, Dictionary<string, HashSet<Season>?>>();
        foreach ((string map, LocationData data) in DataLoader.Locations(Game1.content))
            foreach (SpawnForageData entry in data.Forage ?? new())
            {
                if (entry.ItemId == null || ItemRegistry.QualifyItemId(entry.ItemId) is not { } id || !IsPlant(id))
                    continue;
                string place = GameData.PlaceName(map);
                if (!found.TryGetValue(id, out var places))
                    found[id] = places = new();
                HashSet<Season>? seasons = GameData.SeasonsOf(entry.Season, entry.Condition);
                places[place.Length == 0 ? map : place] = places.TryGetValue(place, out var known) ? known == null || seasons == null ? null : known.Union(seasons).ToHashSet() : seasons;
            }
        foreach (string id in found.Keys.Union(WildNotes.Keys))
        {
            List<(string, HashSet<Season>?)> places = found.GetValueOrDefault(id)?.Select(p => (p.Key, p.Value)).ToList() ?? new();
            bool noted = WildNotes.TryGetValue(id, out var note);
            var seasons = places.Select(p => p.Item2).ToList();
            if (noted && (places.Count == 0 || note.Seasons == null))
                seasons.Add(note.Seasons?.ToHashSet());
            var data = ItemRegistry.GetDataOrErrorItem(id);
            bool mushroom = id == "(O)420" || Game1.objectData.TryGetValue(data.ItemId, out var item) && item.ContextTags?.Contains("edible_mushroom") == true;
            yield return new PlantInfo(data.Category == SObject.flowersCategory || id is "(O)18" or "(O)22" /* narciso y diente de león */ ? PlantKind.Flower : mushroom ? PlantKind.Mushroom : PlantKind.Wild, data.DisplayName, id, null,
                seasons.Contains(null) ? null : seasons.SelectMany(s => s!).ToHashSet())
            {
                Places = places,
                Note = noted ? note.Note : null,
            };
        }
    }

    private static bool IsPlant(string id) =>
        ItemRegistry.GetDataOrErrorItem(id).Category is SObject.GreensCategory or SObject.flowersCategory or SObject.FruitsCategory or SObject.VegetableCategory;

    /*** Dónde se compra ***/

    public sealed record Offer(string Shop, string? When, string Price);

    private static readonly Dictionary<string, string> ShopNames = new()
    {
        ["Blacksmith"] = "Herrería de Clint", ["Carpenter"] = "Carpintería de Robin", ["SeedShop"] = "Tienda de Pierre", ["Joja"] = "JojaMart", ["Sandy"] = "Oasis, en el desierto", ["DesertTrade"] = "Mercader del desierto",
        ["IslandTrade"] = "Mercader de la isla", ["Raccoon"] = "Mapaches del bosque", ["Traveler"] = "Carro ambulante", ["Festival_EggFestival_Pierre"] = "Festival del huevo",
    };

    private static readonly Dictionary<string, string> Days = new()
    {
        ["Monday"] = "lunes", ["Tuesday"] = "martes", ["Wednesday"] = "miércoles", ["Thursday"] = "jueves", ["Friday"] = "viernes", ["Saturday"] = "sábados", ["Sunday"] = "domingos",
    };

    public static List<Offer> OffersOf(string seed)
    {
        var offers = new List<(string Shop, HashSet<Season>? Seasons, List<string> Extra, string Price)>();
        foreach ((string id, ShopData shop) in DataLoader.Shops(Game1.content))
        {
            string? name = ShopNames.GetValueOrDefault(id) ?? (id.StartsWith("Festival_NightMarket") ? "Mercado nocturno" : id.StartsWith("DesertFestival") ? "Festival del desierto" : null);
            if (name == null)
                continue;
            foreach (ShopItemData item in shop.Items ?? new())
            {
                if (item.ItemId == null || ItemRegistry.QualifyItemId(item.ItemId) != seed || IsOldPrice(item.Condition))
                    continue;
                bool desert = id.StartsWith("DesertFestival");
                HashSet<Season>? seasons = id.StartsWith("Festival_NightMarket") ? new() { Season.Winter } : desert || id == "Festival_EggFestival_Pierre" ? new() { Season.Spring } : GameData.SeasonsOf(null, item.Condition);
                var extra = new List<string>();
                foreach (string part in (item.Condition ?? "").Split(','))
                {
                    string[] words = part.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (words.Length > 1 && words[0] == "YEAR" && int.TryParse(words[1], out int year) && year > Game1.year)
                        extra.Add($"desde el año {words[1]}");
                    else if (!desert && words.Length > 1 && words[0] == "DAY_OF_WEEK" && Days.TryGetValue(words[1], out string? day))
                        extra.Add(day);
                    else if (words.Length > 0 && words[0] is "SYNCED_RANDOM" or "WORLD_STATE_FIELD")
                        extra.Add("a veces");
                }
                string price = item.TradeItemId != null ? $"{item.TradeItemAmount} x {NameOf(ItemRegistry.QualifyItemId(item.TradeItemId) ?? item.TradeItemId).Trim()}"
                    : item.Price > 0 ? Text.Money(item.Price)
                    // Joja y los puestos aplican sus propios recargos.
                    : id is "SeedShop" or "Sandy" or "Carpenter" ? Text.Money(ItemRegistry.Create(seed).salePrice()) : "";
                int known = offers.FindIndex(o => o.Shop == name);
                if (known < 0)
                    offers.Add((name, seasons, extra, price));
                else if (offers[known].Seasons != null && seasons != null)
                    offers[known].Seasons!.UnionWith(seasons);
            }
        }
        return offers.Select(o => new Offer(o.Shop, When(o.Seasons, o.Extra), o.Price)).ToList();
    }

    /// <summary>Clint sube los precios el segundo año: la venta del primero lleva "!YEAR 2".</summary>
    private static bool IsOldPrice(string? condition) =>
        (condition ?? "").Split(',').Select(part => part.Trim().Split(' ')).Any(w => w.Length > 1 && w[0] == "!YEAR" && int.TryParse(w[1], out int limit) && Game1.year >= limit);

    private static string? When(HashSet<Season>? seasons, List<string> extra)
    {
        IEnumerable<string> parts = seasons == null ? extra : extra.Prepend(Text.Seasons(seasons));
        string text = string.Join(", ", parts);
        return text.Length == 0 ? null : text.Capital();
    }
}

public static class FarmingApp
{
    private static readonly (string Title, string Sub, string Icon, PlantKind[] Kinds)[] Sections =
    {
        ("Cultivos", "Verduras, frutas y cereales", "(O)24", new[] { PlantKind.Crop }),
        ("Flores", "De semilla y silvestres", "(O)591", new[] { PlantKind.Flower }),
        ("Árboles y arbustos", "Frutales, silvestres y té", "(O)633", new[] { PlantKind.FruitTree, PlantKind.WildTree, PlantKind.Bush }),
        ("Silvestres y setas", "Lo que crece solo", "(O)20", new[] { PlantKind.Wild, PlantKind.Mushroom }),
    };

    public static RowsScreen Create() => new("Agricultura", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        if (screen.Query.Trim().Length > 0)
        {
            List<PlantInfo> found = PlantData.All.Where(p => screen.Matches(p.Name) || p.Seed != null && screen.Matches(PlantData.NameOf(p.Seed))).ToList();
            yield return Row.Header(found.Count == 0 ? "Sin resultados" : $"Resultados ({found.Count})");
            foreach (PlantInfo plant in found)
                yield return ToRow(screen, plant, true);
            yield break;
        }

        int today = PlantData.All.Count(p => p.PlantToday);
        yield return Row.Header($"{Game1.dayOfMonth} de {Text.SeasonName(Game1.season).ToLower()}");
        yield return Link(screen, "Para plantar hoy", "Lo que aún da tiempo", "(O)495", today, Today);
        yield return Row.Header("Enciclopedia");
        foreach (var section in Sections)
            yield return Link(screen, section.Title, section.Sub, section.Icon, PlantData.All.Count(p => section.Kinds.Contains(p.Kind)), s => List(s, section.Kinds));
        yield return Row.Header("Aprender");
        yield return Link(screen, "Guía del buen granjero", "Riego, abonos, cuervos y más", "(O)368", null, FarmingGuide.Build);
    }

    private static Row Link(RowsScreen screen, string title, string sub, string icon, int? count, Func<RowsScreen, IEnumerable<Row>> build) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item(icon), Text = title, Sub = sub, Right = count?.ToString(),
        OnClick = () => screen.Phone.Open(new RowsScreen(title, build)),
    };

    private static IEnumerable<Row> Today(RowsScreen screen)
    {
        List<PlantInfo> plants = PlantData.All.Where(p => p.PlantToday).ToList();
        if (plants.Count == 0)
            foreach (Row row in Row.Paragraph("Hoy ya no da tiempo a que crezca nada al aire libre. En el invernadero y en macetas bajo techo puedes plantar todo el año.", screen.TextWidth))
                yield return row;
        foreach (PlantInfo plant in plants.OrderBy(p => p.GrowDays))
            yield return new Row
            {
                Kind = RowKind.Item, Icon = Art.Item(plant.Id), Text = plant.Name, Sub = $"Listo el {DateAfter(plant.GrowDays)}",
                Right = Days(plant.GrowDays), OnClick = Open(screen, plant),
            };
    }

    private static IEnumerable<Row> List(RowsScreen screen, PlantKind[] kinds)
    {
        foreach (var group in PlantData.All.Where(p => kinds.Contains(p.Kind)).GroupBy(p => GroupOf(p, kinds)).OrderBy(g => g.Key.Order))
        {
            yield return Row.Header($"{group.Key.Title} ({group.Count()})");
            foreach (PlantInfo plant in group)
                yield return ToRow(screen, plant, false);
        }
    }

    private static (int Order, string Title) GroupOf(PlantInfo plant, PlantKind[] kinds) => plant.Kind switch
    {
        PlantKind.FruitTree => (0, "Árboles frutales"),
        PlantKind.WildTree => (1, "Árboles silvestres"),
        PlantKind.Bush => (2, "Arbustos"),
        PlantKind.Wild => (0, "Plantas silvestres"),
        PlantKind.Mushroom => (1, "Setas"),
        PlantKind.Flower => plant.Crop != null ? (0, "De semilla") : (1, "Silvestres"),
        _ => plant.InSeason ? (0, "De temporada") : (1, "Fuera de temporada"),
    };

    private static Row ToRow(RowsScreen screen, PlantInfo plant, bool showKind)
    {
        string seasons = Text.Seasons(plant.Seasons);
        return new Row
        {
            Kind = RowKind.Item,
            Icon = Art.Item(plant.Id),
            Text = plant.Name,
            Sub = showKind ? $"{KindName(plant)} - {seasons}" : seasons,
            Right = plant.Kind != PlantKind.WildTree && plant.InSeason ? "Ahora" : null,
            RightColor = Theme.Good,
            OnClick = Open(screen, plant),
        };
    }

    private static string KindName(PlantInfo plant) => plant.Kind switch
    {
        PlantKind.Crop => "Cultivo", PlantKind.Flower => "Flor", PlantKind.FruitTree => "Frutal", PlantKind.WildTree => "Árbol",
        PlantKind.Bush => "Arbusto", PlantKind.Mushroom => "Seta", _ => "Silvestre",
    };

    private static Action Open(RowsScreen screen, PlantInfo plant) => () => screen.Phone.Open(new RowsScreen(plant.Name, s => Details(s, plant)));

    private static string Days(int days) => days == 1 ? "1 día" : $"{days} días";

    private static string DateAfter(int days)
    {
        int total = Game1.dayOfMonth - 1 + days;
        return $"{total % 28 + 1} de {Text.SeasonName((Season)(((int)Game1.season + total / 28) % 4)).ToLower()}";
    }

    /*** Fichas ***/

    private static IEnumerable<Row> Details(RowsScreen screen, PlantInfo plant)
    {
        yield return new Row { Kind = RowKind.Item, Icon = Art.Item(plant.Id), Text = plant.Name, Sub = KindName(plant) };
        string description = plant.Kind == PlantKind.WildTree ? "" : ItemRegistry.GetDataOrErrorItem(plant.Id).Description;
        foreach (string text in new[] { description, plant.Note ?? "" }.Where(t => t.Length > 0))
            foreach (Row row in Row.Paragraph(text, screen.TextWidth))
                yield return row;

        IEnumerable<Row> rows = plant.Crop != null ? CropRows(screen, plant, plant.Crop) : plant.FruitTree != null ? FruitTreeRows(screen, plant, plant.FruitTree)
            : plant.WildTree != null ? WildTreeRows(screen, plant, plant.WildTree) : plant.Kind == PlantKind.Bush ? BushRows(plant) : WildRows(plant);
        foreach (Row row in rows)
            yield return row;
    }

    private static Row Fact(string text, string right, string? sub = null, Color? color = null) => new() { Kind = RowKind.Item, Text = text, Sub = sub, Right = right, RightColor = color };

    private static Row Price(string id, string text = "Se vende por")
    {
        int price = ItemRegistry.Create(id).salePrice(true) / 2;
        return Fact(text, Text.Money(price), (price < 1000 ? $"Plata {price * 5 / 4}, oro" : "Oro") + $" {price * 3 / 2}, iridio {price * 2}");
    }

    private static IEnumerable<Row> CropRows(RowsScreen screen, PlantInfo plant, CropData data)
    {
        yield return Row.Header("Si la plantas hoy");
        foreach (Row row in TodayRows(screen, plant, data))
            yield return row;

        yield return Row.Header("Cómo crece, día a día");
        yield return new Row { Kind = RowKind.Picture, PictureHeight = 140, Icon = Growth(data) };
        yield return Fact("Estaciones", Text.Seasons(plant.Seasons));
        yield return Fact("Tarda en crecer", Days(plant.GrowDays), data.NeedsWatering ? "Con riego diario" : "Sin riego");
        if (data.RegrowDays > 0)
            yield return Fact("Vuelve a dar", data.RegrowDays == 1 ? "Cada día" : $"Cada {data.RegrowDays} días", "Sin replantar");
        int most = Math.Max(data.HarvestMinStack, data.HarvestMaxStack);
        if (most > 1)
            yield return Fact("Da por cosecha", most > data.HarvestMinStack ? $"{data.HarvestMinStack} a {most}" : $"{most}");
        if (!PlantData.IsWildSeed(plant.Seed))
            yield return Price(plant.Id);

        List<string> tips = Tips(plant, data).ToList();
        if (tips.Count > 0)
        {
            yield return Row.Header("Ten en cuenta");
            foreach (Row row in tips.SelectMany(t => Row.Bullet(t, screen.TextWidth)))
                yield return row;
        }
        foreach (Row row in SeedRows(screen, plant.Seed!, "Dónde conseguir la semilla"))
            yield return row;
    }

    private static IEnumerable<Row> TodayRows(RowsScreen screen, PlantInfo plant, CropData data)
    {
        if (plant.Seed == "(O)890")
        {
            yield return Fact("Estará lista", DateAfter(plant.GrowDays), color: Theme.Good);
            yield break;
        }
        if (!plant.PlantToday)
        {
            string why = plant.Indoors ? "No crece al aire libre en el valle: plántala bajo techo." : plant.InSeason ? "Ya no le da tiempo a crecer antes de que cambie la estación." : "Está fuera de temporada: al aire libre se moriría.";
            foreach (Row row in Row.Paragraph(why, screen.TextWidth, Theme.Bad))
                yield return row;
            foreach (Row row in Row.Paragraph($"En el invernadero estaría lista el {DateAfter(plant.GrowDays)}.", screen.TextWidth))
                yield return row;
            yield break;
        }
        yield return Fact("Estará lista", DateAfter(plant.GrowDays), color: Theme.Good);
        if (data.RegrowDays > 0 && plant.DaysLeft != int.MaxValue)
            yield return Fact("Cosechas que dará", $"{1 + (plant.DaysLeft - plant.GrowDays) / data.RegrowDays}", "Hasta que acabe su temporada");
    }

    private static IEnumerable<string> Tips(PlantInfo plant, CropData data)
    {
        if (data.IsRaised)
            yield return "Crece en un emparrado: no podrás pasar por encima.";
        if (data.IsPaddyCrop)
            yield return "Cerca del agua se riega sola y crece antes.";
        if (!data.NeedsWatering)
            yield return "No hace falta regarla.";
        if (data.HarvestMethod == HarvestMethod.Scythe)
            yield return "Se cosecha con la guadaña.";
        if (data.ExtraHarvestChance >= 0.05)
            yield return "A veces da alguna más por cosecha.";
        if (DataLoader.GiantCrops(Game1.content).Values.Any(g => ItemRegistry.QualifyItemId(g.FromItemId) == plant.Id))
            yield return "Puede hacerse gigante si plantas un cuadrado de 3 x 3.";
        if (plant.Kind == PlantKind.Flower)
            yield return "Junto a una colmena, cambia el tipo de miel y su precio.";
        if (data.PlantableLocationRules?.Any(rule => rule.Id == "NoGardenPots") == true)
            yield return "No se puede plantar en macetas.";
    }

    private static IEnumerable<Row> SeedRows(RowsScreen screen, string seed, string title)
    {
        yield return Row.Header(title);
        yield return new Row { Kind = RowKind.Item, Icon = Art.Item(seed), Text = PlantData.NameOf(seed) };
        List<PlantData.Offer> offers = PlantData.OffersOf(seed);
        foreach (PlantData.Offer offer in offers)
        {
            bool trade = offer.Price.Contains(" x ");
            yield return new Row { Kind = RowKind.Item, Text = trade && offer.When != null ? $"{offer.Shop}, {offer.When.ToLower()}" : offer.Shop, Sub = trade ? $"Por {offer.Price}" : offer.When, Right = trade ? null : offer.Price };
        }
        if (offers.Count == 0)
            foreach (Row row in Row.Paragraph("No se vende en ninguna tienda fija.", screen.TextWidth))
                yield return row;
    }

    private static IEnumerable<Row> FruitTreeRows(RowsScreen screen, PlantInfo plant, FruitTreeData data)
    {
        yield return Row.Header("Cómo es");
        yield return new Row { Kind = RowKind.Picture, PictureHeight = 176, Icon = Seasonal(season =>
            (Game1.content.Load<Texture2D>(data.Texture), new Rectangle((4 + (int)season) * 48, data.TextureSpriteRow * 80, 48, 80))) };
        yield return Fact("Da fruta en", Text.Seasons(plant.Seasons), "Bajo techo, siempre");
        yield return Fact("Tarda en crecer", "28 días", "No necesita riego");
        yield return Fact("Cosecha", "1 al día", "Guarda hasta 3 en el árbol");
        yield return Price(plant.Id, PlantData.NameOf(plant.Id));
        yield return Row.Header("Ten en cuenta");
        foreach (Row row in new[]
        {
            "Mientras crece, deja libres las 8 casillas de alrededor.",
            "Plántalo en cualquier estación: el árbol no muere en invierno.",
            "Cada año que cumple, su fruta sube de calidad.",
        }.SelectMany(t => Row.Bullet(t, screen.TextWidth)))
            yield return row;
        foreach (Row row in SeedRows(screen, plant.Seed!, "Dónde conseguir el brote"))
            yield return row;
    }

    private static IEnumerable<Row> WildTreeRows(RowsScreen screen, PlantInfo plant, WildTreeData data)
    {
        yield return Row.Header("Cómo es");
        yield return new Row { Kind = RowKind.Picture, PictureHeight = 208, Icon = TreePicture(data) };
        if (data.SeedPlantable)
        {
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(plant.Seed!), Text = PlantData.NameOf(plant.Seed!), Sub = "Es su semilla" };
            yield return Fact("Crece cada noche", $"{data.GrowthChance * 100:0} %", data.FertilizedGrowthChance > data.GrowthChance ? $"Con abono para árboles, {data.FertilizedGrowthChance * 100:0} %" : null);
            yield return Fact("En invierno", data.GrowsInWinter ? "Crece" : "No crece", data.GrowsInWinter ? null : "Salvo con abono");
        }
        var taps = (data.TapItems ?? new()).Where(t => t.ItemId != null && ItemRegistry.Exists(t.ItemId)).GroupBy(t => t.ItemId).Select(g => g.OrderByDescending(t => t.DaysUntilReady).First()).ToList();
        if (taps.Count == 0)
            yield break;
        yield return Row.Header("Con un extractor da");
        foreach (WildTreeTapItemData tap in taps)
            yield return new Row { Kind = RowKind.Item, Icon = Art.Item(tap.ItemId), Text = PlantData.NameOf(tap.ItemId), Sub = Text.Money(ItemRegistry.Create(tap.ItemId).salePrice(true) / 2), Right = tap.DaysUntilReady == 1 ? "Cada día" : $"Cada {tap.DaysUntilReady} días" };
    }

    private static IEnumerable<Row> BushRows(PlantInfo plant)
    {
        yield return new Row { Kind = RowKind.Item, Icon = Art.Item(plant.Seed!), Text = PlantData.NameOf(plant.Seed!), Sub = "Es lo que se planta" };
        yield return Fact("Tarda en crecer", "20 días");
        yield return Fact("Da hojas", "Del 22 al 28", "Menos en invierno");
        yield return Fact(PlantData.NameOf(plant.Id), Text.Money(ItemRegistry.Create(plant.Id).salePrice(true) / 2));
    }

    private static IEnumerable<Row> WildRows(PlantInfo plant)
    {
        yield return Fact("Estaciones", Text.Seasons(plant.Seasons), color: plant.InSeason ? Theme.Good : null);
        yield return Price(plant.Id);
        if (plant.Places.Count == 0)
            yield break;
        yield return Row.Header("Dónde crece");
        foreach ((string place, HashSet<Season>? seasons) in plant.Places)
            yield return new Row { Kind = RowKind.Item, Text = place, Sub = Text.Seasons(seasons) };
    }

    /*** Dibujos ***/

    /// <summary>Las fases del cultivo, con el día en que llega a cada una.</summary>
    private static Action<SpriteBatch, Rectangle> Growth(CropData data) => (b, area) =>
    {
        Texture2D texture = Game1.content.Load<Texture2D>(data.Texture);
        int stages = data.DaysInPhase.Count + 1, cell = area.Width / stages, day = 0;
        int left = data.SpriteIndex % 2 * 128, top = data.SpriteIndex / 2 * 32;
        for (int i = 0; i < stages; i++)
        {
            var spot = new Rectangle(area.X + (area.Width - cell * stages) / 2 + i * cell + cell / 2 - 24, area.Y + 4, 48, 96);
            var source = new Rectangle(left + (i + (i == 0 ? 0 : 1)) * 16, top, 16, 32);
            b.Draw(texture, spot, source, Color.White);
            // Los pétalos van aparte, porque cada flor sale de un color.
            if (i == stages - 1 && data.TintColors is { Count: > 0 } && Utility.StringToColor(data.TintColors[0]) is { } tint)
                b.Draw(texture, spot, new Rectangle(source.X + 16, top, 16, 32), tint);
            Art.Centered(b, $"{day}", Game1.smallFont, new Rectangle(spot.X, area.Y + 102, 48, 28), i == stages - 1 ? Theme.Good : Theme.Ink * 0.7f);
            if (i < data.DaysInPhase.Count)
                day += data.DaysInPhase[i];
        }
    };

    private static Action<SpriteBatch, Rectangle> Seasonal(Func<Season, (Texture2D Texture, Rectangle Source)> sprite) => (b, area) =>
    {
        int cell = area.Width / 4;
        for (int i = 0; i < 4; i++)
        {
            (Texture2D texture, Rectangle source) = sprite((Season)i);
            b.Draw(texture, new Rectangle(area.X + i * cell + (cell - source.Width * 2) / 2, area.Y + 4, source.Width * 2, source.Height * 2), source, Color.White);
        }
    };

    /// <summary>El árbol adulto en cada estación: la copa y, por debajo, el tronco.</summary>
    private static Action<SpriteBatch, Rectangle> TreePicture(WildTreeData data)
    {
        var textures = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            string? name = data.Textures?.FirstOrDefault(t => (t.Season == null || t.Season == (Season)i) && string.IsNullOrEmpty(t.Condition))?.Texture;
            if (name != null && !textures.Contains(name))
                textures.Add(name);
        }
        return (b, area) =>
        {
            int cell = area.Width / Math.Max(1, textures.Count);
            for (int i = 0; i < textures.Count; i++)
            {
                Texture2D texture = Game1.content.Load<Texture2D>(textures[i]);
                int x = area.X + i * cell + cell / 2;
                b.Draw(texture, new Rectangle(x - 16, area.Y + 4 + 128, 32, 64), new Rectangle(32, 96, 16, 32), Color.White);
                b.Draw(texture, new Rectangle(x - 48, area.Y + 4, 96, 192), new Rectangle(0, 0, 48, 96), Color.White);
            }
        };
    }
}

/// <summary>Lo básico para quien empieza.</summary>
public static class FarmingGuide
{
    private static readonly (string Title, string[] Tips, (string Id, string Text)[] Items)[] Chapters =
    {
        ("Empezar", new[]
        {
            "Ara la tierra con la azada, siembra y riega cada día. La lluvia riega por ti.",
            "Una planta sin regar no se muere: ese día no crece.",
            "Al cambiar la estación, mueren los cultivos que no son de la nueva.",
        }, Array.Empty<(string, string)>()),
        ("Riego automático", new[] { "Los aspersores riegan solos cada mañana." }, new[]
        {
            ("(O)599", "Riega 4 casillas"), ("(O)621", "Riega 8 casillas"), ("(O)645", "Riega 24 casillas"),
        }),
        ("Abonos", new[] { "Se ponen en la tierra arada, uno por casilla." }, new[]
        {
            ("(O)368", "Mejora la calidad"), ("(O)369", "Mejora mucho la calidad"), ("(O)465", "Crece un 10 % antes"), ("(O)466", "Crece un 25 % antes"),
            ("(O)370", "A veces conserva el riego"), ("(O)371", "A menudo conserva el riego"), ("(O)805", "Para árboles silvestres"),
        }),
        ("Cuervos", new[] { "Se comen los cultivos de la granja que no protege un espantapájaros. Cada uno cubre un círculo a su alrededor." }, new[]
        {
            ("(BC)8", "Protege 8 casillas"), ("(BC)167", "Protege 16 casillas"),
        }),
        ("Todo el año", new[]
        {
            "En el invernadero crece cualquier cultivo, también en invierno.",
            "En una maceta bajo techo, también.",
        }, new[] { ("(BC)62", "Riégala como la tierra") }),
        ("Ganar más", new[]
        {
            "Subir de nivel en agricultura mejora la calidad de tus cosechas.",
            "Casi todo vale más si lo conviertes en vino, zumo, mermelada o encurtido.",
        }, new[] { ("(BC)12", "Vino y zumo"), ("(BC)15", "Mermelada y encurtidos"), ("(BC)10", "Miel, mejor con flores cerca") }),
    };

    public static IEnumerable<Row> Build(RowsScreen screen)
    {
        foreach (var chapter in Chapters)
        {
            yield return Row.Header(chapter.Title);
            foreach (Row row in chapter.Tips.SelectMany(t => Row.Bullet(t, screen.TextWidth)))
                yield return row;
            foreach ((string id, string text) in chapter.Items)
                yield return new Row { Kind = RowKind.Item, Icon = Art.Item(id), Text = PlantData.NameOf(id), Sub = text };
        }
    }
}