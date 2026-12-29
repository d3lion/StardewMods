using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Characters;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Objects;

namespace StardewMovil;

public sealed record DayEvent(string Text, bool Festival, Action<SpriteBatch, Rectangle>? Icon);
public sealed record FishPlace(string Name, HashSet<Season>? Seasons, List<string> Maps, string? Note = null, string? Gate = null);
public enum MineralKind { Ore, Bar, Gem, Geode, Material, Mineral }
public sealed record Mineral(string Id, string Name, int Price, MineralKind Kind, List<string> Geodes, string? MineNote);

public sealed class Fish
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public bool IsTrap { get; init; }
    public string TrapWater { get; init; } = "";
    public string Difficulty { get; init; } = "";
    public List<(int From, int To)> Times { get; init; } = new();
    public string RawWeather { get; init; } = "both";
    public bool Legendary { get; init; }
    public List<FishPlace> Places { get; init; } = new();

    public bool Caught => Game1.player.fishCaught.ContainsKey(this.Id);
    public string Hours => this.Times.Count == 0 || this.Times.Count == 1 && this.Times[0] == (600, 2600)
        ? "Todo el día" : string.Join(" y ", this.Times.Select(t => $"{Text.Clock(t.From)} - {Text.Clock(t.To)}"));
    public string Weather => this.RawWeather switch { "sunny" => "Sin lluvia", "rainy" => "Lluvia", _ => "Cualquiera" };

    /// <summary>Si la estación y el clima de alguna de sus zonas lo permiten hoy, sea cual sea la hora.</summary>
    public bool AvailableToday() => !this.IsTrap && !(this.Legendary && this.Caught) && this.Places.Any(place => place.Maps.Any(map =>
    {
        GameLocation? location = Game1.getLocationFromName(map);
        if (location == null || !GameData.CanReach(map) || (place.Gate != null && !GameStateQuery.CheckConditions(place.Gate)))
            return false;
        if (map == "Mine" && !GameData.HasReachedMineFish(this.Id))
            return false;
        if (place.Seasons != null && !place.Seasons.Contains(location.GetSeason()))
            return false;
        return this.RawWeather == "both" || this.RawWeather == "rainy" == location.IsRainingHere();
    }));
}

/// <summary>Consultas a los datos del juego, calculadas una vez al día.</summary>
public static class GameData
{
    private static List<Fish>? FishCache;
    private static List<Mineral>? MineralCache;
    private static readonly Dictionary<string, (int Open, int Close)?> DoorCache = new();

    private static readonly HashSet<string> SkippedMaps = new() { "Default", "fishingGame", "Temp", "DesertFestival", "BeachNightMarket" };

    // Zonas a las que el juego no pone nombre visible.
    private static readonly Dictionary<string, string> PlaceNames = new()
    {
        ["WitchSwamp"] = "Pantano de la bruja", ["BugLand"] = "Guarida de los bichos mutantes", ["Submarine"] = "Submarino del mercado nocturno",
        ["Caldera"] = "Volcán de la isla", ["IslandSouthEastCave"] = "Cueva pirata de la isla", ["UndergroundMine"] = "Minas",
        ["SebastianRoom"] = "Carpintería", ["HarveyRoom"] = "Clínica de Harvey", ["SandyHouse"] = "Oasis", ["LeoTreeHouse"] = "Casa del árbol",
        ["BoatTunnel"] = "Trastienda de Willy",
    };

    // Los peces y gemas de las minas dependen del piso, y eso está en el código del juego y no en sus datos.
    private static readonly Dictionary<string, string> MineFish = new()
    {
        ["(O)158"] = "Piso 20", ["(O)161"] = "Piso 60", ["(O)162"] = "Piso 100", ["(O)156"] = "Pisos 20 y 60",
    };

    private static readonly Dictionary<string, string> MineNotes = new()
    {
        ["(O)80"] = "Suelo de las minas, en cualquier zona.",
        ["(O)86"] = "Suelo de las minas, pisos 1 a 39.",
        ["(O)84"] = "Suelo de las minas, pisos 40 a 79.",
        ["(O)82"] = "Suelo de las minas, pisos 80 a 119.",
        ["(O)66"] = "Vetas de las minas, desde los primeros pisos.",
        ["(O)68"] = "Vetas de las minas, desde los primeros pisos.",
        ["(O)62"] = "Vetas de las minas, a partir del piso 40.",
        ["(O)70"] = "Vetas de las minas, a partir del piso 40.",
        ["(O)60"] = "Vetas de las minas, a partir del piso 80.",
        ["(O)64"] = "Vetas de las minas, a partir del piso 80.",
        ["(O)72"] = "Vetas de las minas, a partir del piso 50.",
        ["(O)74"] = "Muy rara. Más probable en la Caverna Calavera y en geodas omni.",
    };

    /// <summary>Menas, lingotes, geodas y otros materiales, en el orden en que se consiguen.</summary>
    private static readonly (string Id, MineralKind Kind, string Note)[] Materials =
    {
        ("(O)382", MineralKind.Ore, "Sale al romper rocas y en vetas de carbón. Los duendes del polvo, en los pisos 40 a 79 de las minas, sueltan mucho."),
        ("(O)378", MineralKind.Ore, "Vetas de las minas, pisos 2 a 39. También en la cantera."),
        ("(O)380", MineralKind.Ore, "Vetas de las minas, pisos 40 a 79. También en la cantera."),
        ("(O)384", MineralKind.Ore, "Vetas de las minas, pisos 80 a 119, y Caverna Calavera."),
        ("(O)386", MineralKind.Ore, "Vetas de la Caverna Calavera: cuanto más bajes, más hay. También en el volcán de la isla."),
        ("(O)909", MineralKind.Ore, "Vetas de las minas y la Caverna Calavera, solo en modo peligroso."),
        ("(O)334", MineralKind.Bar, "Funde mena de cobre en un horno."),
        ("(O)335", MineralKind.Bar, "Funde mena de hierro en un horno."),
        ("(O)336", MineralKind.Bar, "Funde mena de oro en un horno."),
        ("(O)337", MineralKind.Bar, "Funde mena de iridio en un horno."),
        ("(O)910", MineralKind.Bar, "Funde mineral radiactivo en un horno."),
        ("(O)535", MineralKind.Geode, "Al romper rocas de las minas, pisos 1 a 39."),
        ("(O)536", MineralKind.Geode, "Al romper rocas de las minas, pisos 40 a 79."),
        ("(O)537", MineralKind.Geode, "Al romper rocas de las minas, pisos 80 a 119."),
        ("(O)749", MineralKind.Geode, "Al romper rocas de las minas a partir del piso 20 y, sobre todo, en la Caverna Calavera."),
        ("(O)390", MineralKind.Material, "Pica cualquier roca de la granja, las minas o la cantera."),
        ("(O)330", MineralKind.Material, "Cava la tierra con la azada."),
        ("(O)338", MineralKind.Material, "Funde cuarzo en un horno, o recicla cristal y CD rotos."),
        ("(O)848", MineralKind.Material, "Rocas y monstruos del volcán de la Isla Jengibre."),
        ("(O)881", MineralKind.Material, "Lo sueltan los esqueletos. También sale en los yacimientos de huesos de la isla."),
    };

    /// <summary>Lo que se funde: qué sale, cuántos hacen falta y cuánto tarda.</summary>
    public static readonly Dictionary<string, (string Bar, int Count, string Time)> Smelting = new()
    {
        ["(O)378"] = ("(O)334", 5, "30 min"), ["(O)380"] = ("(O)335", 5, "2 h"), ["(O)384"] = ("(O)336", 5, "5 h"),
        ["(O)386"] = ("(O)337", 5, "8 h"), ["(O)909"] = ("(O)910", 5, "10 h"), ["(O)80"] = ("(O)338", 1, "1 h 30 min"),
    };

    /// <summary>Mejora de herramientas que pide cada lingote.</summary>
    public static readonly Dictionary<string, int> ToolUpgrades = new() { ["(O)334"] = 2000, ["(O)335"] = 5000, ["(O)336"] = 10000, ["(O)337"] = 25000 };

    private static readonly HashSet<string> OpenMaps = new() { "Town", "Beach", "Mountain", "Forest", "Backwoods" };

    /// <summary>Las zonas que se desbloquean cuentan solo si el jugador ya ha estado en ellas.</summary>
    public static bool CanReach(string map) => OpenMaps.Contains(map) || Game1.player.locationsVisited.Contains(map);

    public static bool HasReachedMineFish(string id) =>
        StardewValley.Locations.MineShaft.lowestLevelReached >= id switch { "(O)161" => 60, "(O)162" => 100, _ => 20 };

    /// <summary>Apariciones que solo ocurren en un evento o encargo: aviso y condición del juego.</summary>
    private static (string? Note, string? Gate) SpecialCase(string map, SpawnFishData entry)
    {
        if (map == "Submarine")
            return ("Mercado nocturno: invierno, 15 a 17", "SEASON winter, DAY_OF_MONTH 15 16 17");
        if (entry.RequireMagicBait)
            return ("Solo con cebo mágico", "FALSE");
        foreach (string part in (entry.Condition ?? "").Split(','))
        {
            string condition = part.Trim();
            if (condition.StartsWith("PLAYER_SPECIAL_ORDER_RULE_ACTIVE"))
                return ("Solo con el encargo especial del Sr. Qi", condition);
            if (condition.StartsWith("IS_PASSIVE_FESTIVAL"))
                return ("Solo durante su festival", condition);
        }
        return (null, null);
    }

    public static void Clear()
    {
        FishCache = null;
        MineralCache = null;
        DoorCache.Clear();
        Apps.PlantData.Clear();
        Apps.MonsterData.Clear();
        Apps.FoodData.Clear();
        Apps.GearData.Clear();
    }

    public static string PlaceName(string map)
    {
        if (PlaceNames.TryGetValue(map, out string? name))
            return name;
        if (map.StartsWith("Island"))
            return "Isla Jengibre";
        return DataLoader.Locations(Game1.content).TryGetValue(map, out LocationData? data) ? Text.Parse(data.DisplayName) : "";
    }

    /*** Peces ***/

    public static List<Fish> AllFish => FishCache ??= BuildFish();

    private static List<Fish> BuildFish()
    {
        var places = new Dictionary<string, Dictionary<string, FishPlace>>();
        var legendary = new HashSet<string>();
        foreach ((string map, LocationData data) in DataLoader.Locations(Game1.content))
        {
            if (data.Fish == null || SkippedMaps.Contains(map) || map.StartsWith("Farm"))
                continue;
            string place = PlaceName(map);
            if (place.Length == 0)
                place = map;
            foreach (SpawnFishData entry in data.Fish)
            {
                IEnumerable<string?> ids = entry.RandomItemId is { Count: > 0 } ? entry.RandomItemId : new[] { entry.ItemId };
                foreach (string? raw in ids)
                {
                    if (raw == null || ItemRegistry.QualifyItemId(raw) is not { } id)
                        continue;
                    if (entry.IsBossFish)
                        legendary.Add(id);
                    HashSet<Season>? seasons = SeasonsOf(entry.Season, entry.Condition);
                    if (!places.TryGetValue(id, out var byName))
                        places[id] = byName = new();
                    (string? note, string? gate) = SpecialCase(map, entry);
                    byName.TryGetValue(place, out FishPlace? known);
                    if (known != null && known.Gate == null && gate != null)
                        continue; // ya sale ahí de forma normal
                    if (known != null && (known.Gate == null || gate != null))
                    {
                        if (!known.Maps.Contains(map))
                            known.Maps.Add(map);
                        HashSet<Season>? union = known.Seasons == null || seasons == null ? null : known.Seasons.Union(seasons).ToHashSet();
                        byName[place] = known with { Seasons = union };
                    }
                    else
                        byName[place] = new FishPlace(place, seasons, new() { map }, note, gate);
                }
            }
        }

        var list = new List<Fish>();
        foreach ((string key, string value) in DataLoader.Fish(Game1.content))
        {
            string id = "(O)" + key;
            string[] f = value.Split('/');
            if (!Game1.objectData.TryGetValue(key, out ObjectData? data) || data.Category != StardewValley.Object.FishCategory || f.Length < 5)
                continue;
            bool trap = f[1] == "trap";
            var where = places.GetValueOrDefault(id)?.Values.ToList() ?? new();
            if (MineFish.TryGetValue(id, out string? floors))
            {
                where.RemoveAll(p => p.Name == PlaceNames["UndergroundMine"]);
                where.Add(new FishPlace("Minas", null, new() { "Mine" }, floors));
            }
            list.Add(new Fish
            {
                Id = id,
                Name = ItemRegistry.GetDataOrErrorItem(id).DisplayName,
                IsTrap = trap,
                TrapWater = trap ? (f[4] == "ocean" ? "Mar" : "Agua dulce") : "",
                Difficulty = trap ? "" : f[1],
                Times = trap ? new() : ParseTimes(f[5]),
                RawWeather = trap ? "both" : f[7],
                Legendary = legendary.Contains(id),
                Places = where,
            });
        }
        return list.OrderBy(x => x.Name, StringComparer.CurrentCulture).ToList();
    }

    private static List<(int, int)> ParseTimes(string text)
    {
        int[] n = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        return Enumerable.Range(0, n.Length / 2).Select(i => (n[i * 2], n[i * 2 + 1])).ToList();
    }

    /// <summary>Estaciones de una aparición o de una venta; null si es todo el año.</summary>
    public static HashSet<Season>? SeasonsOf(Season? season, string? condition)
    {
        if (season is { } single)
            return new() { single };
        foreach (string part in (condition ?? "").Split(','))
        {
            string[] words = part.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // "LOCATION_SEASON <lugar> <estaciones>" o "SEASON <estaciones>".
            int skip = words.Length == 0 ? 0 : words[0].ToUpperInvariant() switch { "LOCATION_SEASON" => 2, "SEASON" => 1, _ => 0 };
            if (skip > 0 && words.Length > skip)
                return words.Skip(skip).Where(w => Enum.TryParse(w, true, out Season _)).Select(w => Enum.Parse<Season>(w, true)).ToHashSet();
        }
        return null;
    }

    /*** Minerales ***/

    public static List<Mineral> AllMinerals => MineralCache ??= BuildMinerals();

    private static List<Mineral> BuildMinerals()
    {
        var geodes = new Dictionary<string, List<string>>();
        foreach ((string key, ObjectData data) in Game1.objectData)
        {
            if (data.GeodeDrops == null)
                continue;
            foreach (ObjectGeodeDropData drop in data.GeodeDrops)
                foreach (string? raw in drop.RandomItemId is { Count: > 0 } ? drop.RandomItemId : new List<string> { drop.ItemId })
                    if (raw != null && ItemRegistry.QualifyItemId(raw) is { } id)
                    {
                        if (!geodes.TryGetValue(id, out var list))
                            geodes[id] = list = new();
                        if (!list.Contains("(O)" + key))
                            list.Add("(O)" + key);
                    }
        }
        List<string> order = Materials.Select(m => m.Id).ToList();
        var materials = Materials.Where(m => ItemRegistry.Exists(m.Id)).Select(m =>
        {
            var data = ItemRegistry.GetDataOrErrorItem(m.Id);
            return new Mineral(m.Id, data.DisplayName, Game1.objectData[data.ItemId].Price, m.Kind, geodes.GetValueOrDefault(m.Id) ?? new(), m.Note);
        });
        return Game1.objectData
            .Where(p => p.Value.Category is StardewValley.Object.GemCategory or StardewValley.Object.mineralsCategory)
            .Select(p => new Mineral("(O)" + p.Key, ItemRegistry.GetDataOrErrorItem("(O)" + p.Key).DisplayName, p.Value.Price,
                p.Value.Category == StardewValley.Object.GemCategory ? MineralKind.Gem : MineralKind.Mineral, geodes.GetValueOrDefault("(O)" + p.Key) ?? new(), MineNotes.GetValueOrDefault("(O)" + p.Key)))
            .OrderBy(m => m.Name, StringComparer.CurrentCulture)
            .Where(m => !order.Contains(m.Id)).Concat(materials).ToList();
    }

    /*** Vecinos ***/

    /// <summary>Vecinos con ficha social. A quien el juego oculta hasta conocerlo, también lo oculta el móvil.</summary>
    public static List<NPC> KnownVillagers()
    {
        var list = new List<NPC>();
        Utility.ForEachVillager(npc =>
        {
            CharacterData? data = npc.GetData();
            bool met = Game1.player.friendshipData.ContainsKey(npc.Name);
            if (data != null && npc.CanSocialize && data.SocialTab != SocialTabBehavior.HiddenAlways
                && (met || data.SocialTab != SocialTabBehavior.HiddenUntilMet) && list.All(n => n.Name != npc.Name))
                list.Add(npc);
            return true;
        });
        return list.OrderBy(n => n.displayName, StringComparer.CurrentCulture).ToList();
    }

    public static IEnumerable<(string Title, List<string> Gifts)> GiftsOf(NPC npc)
    {
        Dictionary<string, string> tastes = DataLoader.NpcGiftTastes(Game1.content);
        if (!tastes.TryGetValue(npc.Name, out string? raw))
            yield break;
        string[] f = raw.Split('/');
        string universal = tastes.GetValueOrDefault("Universal_Love") ?? "";
        yield return ("Le encanta", Resolve(npc, Field(f, 1) + " " + universal, NPC.gift_taste_love));
        yield return ("Le gusta", Resolve(npc, Field(f, 3), NPC.gift_taste_like));
        yield return ("Odia", Resolve(npc, Field(f, 7), NPC.gift_taste_hate));
    }

    private static string Field(string[] fields, int index) => index < fields.Length ? fields[index] : "";

    private static List<string> Resolve(NPC npc, string ids, int taste)
    {
        var result = new List<string>();
        foreach (string token in ids.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct())
        {
            if (int.TryParse(token, out int category) && category < 0)
            {
                if (!string.IsNullOrEmpty(StardewValley.Object.GetCategoryDisplayName(category)))
                    result.Add(token);
            }
            else if (ItemRegistry.Exists("(O)" + token) && npc.getGiftTasteForThisItem(ItemRegistry.Create("(O)" + token)) == taste)
                result.Add("(O)" + token);
        }
        return result;
    }

    /*** Calendario ***/

    public static Dictionary<int, List<DayEvent>> EventsOf(Season season)
    {
        var days = new Dictionary<int, List<DayEvent>>();
        void Add(int day, DayEvent e)
        {
            if (!days.TryGetValue(day, out var list))
                days[day] = list = new();
            list.Add(e);
        }

        Dictionary<string, string> festivals = DataLoader.Festivals_FestivalDates(Game1.content);
        for (int day = 1; day <= 28; day++)
            if (festivals.TryGetValue($"{Utility.getSeasonKey(season)}{day}", out string? name))
                Add(day, new DayEvent(name, true, Art.Festival()));

        foreach ((string id, PassiveFestivalData data) in DataLoader.PassiveFestivals(Game1.content))
        {
            if (data.Season != season || (!string.IsNullOrEmpty(data.Condition) && !GameStateQuery.CheckConditions(data.Condition)))
                continue;
            string name = Text.Parse(data.DisplayName);
            if (name.Length == 0)
                name = id switch { "TroutDerby" => "Concurso de truchas", "SquidFest" => "Festival del calamar", _ => id };
            for (int day = data.StartDay; day <= data.EndDay; day++)
                Add(day, new DayEvent(name, true, id is "TroutDerby" or "SquidFest" ? Art.FishingDerby : Art.Star));
        }

        foreach (NPC npc in KnownVillagers())
            if ((npc.GetData()?.Calendar != CalendarBehavior.HiddenUntilMet || Game1.player.friendshipData.ContainsKey(npc.Name)) && npc.Birthday_Day > 0 && Utility.TryParseEnum(npc.Birthday_Season, out Season birth) && birth == season)
                Add(npc.Birthday_Day, new DayEvent($"Cumpleaños de {npc.displayName}", false, Art.Face(npc)));

        if (season == Game1.season)
            foreach (int day in Utility.getDaysOfBooksellerThisSeason())
                Add(day, new DayEvent("Viene el librero", false, Art.Bookseller));
        return days;
    }

    /*** Puertas ***/

    /// <summary>Horario de la puerta exterior, leído del mapa: así respeta los mods que lo cambian.</summary>
    public static (int Open, int Close)? DoorHours(string outside, string inside)
    {
        string key = outside + ">" + inside;
        if (DoorCache.TryGetValue(key, out var cached))
            return cached;
        (int, int)? result = null;
        if (Game1.getLocationFromName(outside)?.Map?.GetLayer("Buildings") is { } layer)
        {
            for (int x = 0; x < layer.LayerWidth && result == null; x++)
                for (int y = 0; y < layer.LayerHeight && result == null; y++)
                {
                    xTile.Tiles.Tile? tile = layer.Tiles[x, y];
                    if (tile == null || !(tile.Properties.TryGetValue("Action", out var action) || tile.TileIndexProperties.TryGetValue("Action", out action)))
                        continue;
                    string[] a = action.ToString().Split(' ');
                    // Con más de 6 campos la puerta exige amistad: no es la de la tienda.
                    if (a.Length == 6 && a[0] == "LockedDoorWarp" && a[3] == inside && int.TryParse(a[4], out int open) && int.TryParse(a[5], out int close))
                        result = (open, close);
                }
        }
        return DoorCache[key] = result;
    }
}
