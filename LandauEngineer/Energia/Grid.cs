using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.Inventories;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace LandauEngineer.Energia;

/// <summary>
/// La red: un almacén de energía común a toda la partida y los traspasos por las cintas.
/// Todo lo decide el anfitrión; los invitados leen el resultado en los datos de la granja.
/// </summary>
public static class Grid
{
    public const int MaxFuel = 3000;
    private const string EnergyKey = Factory.Prefix + "Energia", CapacityKey = Factory.Prefix + "Capacidad", MovedKey = Factory.Prefix + "Traspasos";
    private const string SummaryKey = Factory.Prefix + "Resumen", FuelKey = Factory.Prefix + "Combustible";
    private const string TransitMessage = "Transito";

    private sealed record Flight(GameLocation Location, List<Vector2> Path, Vector2 SourceTile, Vector2 TargetTile, StardewValley.Object Source, StardewValley.Object Target, Item Item)
    {
        public int Ticks = Path.Count * Belts.TileTime * 60 / 1000;
    }

    private static readonly List<Flight> Flights = new();
    private static readonly Dictionary<GameLocation, List<Vector2>> BeltTiles = new();
    private static IModHelper Helper = null!;
    private static IMonitor Monitor = null!;
    private static bool Dirty = true;
    private static (int Tick, int Energy) Cache = (-1, 0);

    public static void Load(IModHelper helper, IMonitor monitor)
    {
        Helper = helper;
        Monitor = monitor;
        helper.Events.GameLoop.SaveLoaded += (_, _) => Reset();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Reset();
        helper.Events.GameLoop.DayEnding += (_, _) => Reset();
        helper.Events.GameLoop.DayStarted += (_, _) => { Reset(); if (Context.IsMainPlayer) { Write(MovedKey, 0); Measure(false); } };
        helper.Events.GameLoop.TimeChanged += (_, _) => { if (Context.IsMainPlayer) Measure(true); };
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.World.TerrainFeatureListChanged += OnTerrainChanged;
        helper.Events.World.LocationListChanged += (_, _) => Dirty = true;
        helper.Events.World.BuildingListChanged += (_, _) => Dirty = true;
        helper.Events.World.ObjectListChanged += (_, e) =>
        {
            if (Context.IsMainPlayer && e.Added.Concat(e.Removed).Any(p => Factory.Find(p.Value) != null))
                Measure(false);
        };
        helper.Events.Multiplayer.ModMessageReceived += (_, e) =>
        {
            if (e.FromModID == ModEntry.Id && e.Type == TransitMessage)
                Belts.Add(e.ReadAs<Transit>());
        };
    }

    private static void Reset()
    {
        Flights.Clear();
        BeltTiles.Clear();
        Belts.Clear();
        Dirty = true;
        Cache = (-1, 0);
    }

    /*** Energía ***/
    public static int Energy
    {
        get
        {
            // Las cintas lo consultan en cada fotograma.
            if (Cache.Tick != Game1.ticks)
                Cache = (Game1.ticks, Read(EnergyKey));
            return Cache.Energy;
        }
        private set { Write(EnergyKey, value); Cache = (-1, 0); }
    }

    public static int Capacity => Read(CapacityKey);
    public static int MovedToday => Read(MovedKey);

    /// <summary>Cuántos generadores de cada tipo hay, lo que producen ahora y el combustible que les queda.</summary>
    public static IEnumerable<(Generator Generator, int Count, int Output, int Fuel)> Summary()
    {
        if (!Game1.getFarm().modData.TryGetValue(SummaryKey, out string? raw))
            yield break;
        foreach (string[] part in raw.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(' ')))
            if (part.Length == 4 && Factory.Generators.FirstOrDefault(g => g.Id == part[0]) is { } generator)
                yield return (generator, int.Parse(part[1]), int.Parse(part[2]), int.Parse(part[3]));
    }

    private static int Read(string key) => Context.IsWorldReady && Game1.getFarm().modData.TryGetValue(key, out string? raw) && int.TryParse(raw, out int value) ? value : 0;

    private static void Write(string key, int value) => Game1.getFarm().modData[key] = value.ToString();

    public static int Fuel(StardewValley.Object motor) => motor.modData.TryGetValue(FuelKey, out string? raw) && int.TryParse(raw, out int fuel) ? fuel : 0;

    /// <summary>La energía que da cada unidad de combustible, o cero si no sirve.</summary>
    public static int FuelOf(Item? item) => item?.QualifiedItemId switch { "(O)382" => 25, "(O)787" => 300, _ => 0 };

    /// <summary>Echa al motor todo lo que quepa y devuelve cuántas unidades ha gastado.</summary>
    public static int AddFuel(StardewValley.Object motor, Item item)
    {
        int each = FuelOf(item), used = each == 0 ? 0 : Math.Min(item.Stack, (MaxFuel - Fuel(motor)) / each);
        if (used > 0)
            motor.modData[FuelKey] = (Fuel(motor) + used * each).ToString();
        return used;
    }

    /// <summary>Por qué un generador no puede funcionar donde está, o null si está bien puesto.</summary>
    public static string? PlaceProblem(Generator generator, GameLocation location, Vector2 tile) => generator.Id switch
    {
        Factory.SolarId or Factory.WindId when !location.IsOutdoors => "Aquí no funciona: tiene que estar al aire libre.",
        Factory.WheelId when !NextToWater(location, tile) => "Aquí no funciona: tiene que tocar el agua.",
        _ => null,
    };

    private static bool NextToWater(GameLocation location, Vector2 tile)
    {
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (location.isWaterTile((int)tile.X + x, (int)tile.Y + y))
                    return true;
        return false;
    }

    /// <summary>Lo que produce ahora mismo cada diez minutos.</summary>
    public static int Output(StardewValley.Object placed, Generator generator, GameLocation location, Vector2 tile)
    {
        if (generator.Id == Factory.MotorId)
            return Math.Min(5, Fuel(placed));
        if (PlaceProblem(generator, location, tile) != null)
            return 0;
        bool wet = location.IsRainingHere() || location.IsSnowingHere();
        return generator.Id switch
        {
            Factory.SolarId => Game1.timeOfDay is < 600 or >= 1900 ? 0 : wet ? 1 : 3,
            Factory.WindId => location.IsDebrisWeatherHere() || location.IsLightningHere() ? 5 : wet ? 3 : 1,
            _ => 2,
        };
    }

    /// <summary>Actualiza los datos que muestra el móvil. En un invitado no hace nada: los verá en el siguiente recuento.</summary>
    public static void Refresh()
    {
        if (Context.IsMainPlayer)
            Measure(false);
    }

    /// <summary>Recuenta los generadores y, si toca, suma lo que han producido.</summary>
    private static void Measure(bool produce)
    {
        if (!Context.IsWorldReady)
            return;
        var found = new List<(StardewValley.Object Placed, Generator Generator, int Output)>();
        Utility.ForEachLocation(location =>
        {
            foreach (var pair in location.objects.Pairs)
                if (Factory.Find(pair.Value) is { } generator)
                    found.Add((pair.Value, generator, Output(pair.Value, generator, location, pair.Key)));
            return true;
        });
        int capacity = found.Sum(f => f.Generator.Capacity), energy = Math.Min(Read(EnergyKey), capacity);
        if (produce)
        {
            energy = Math.Min(capacity, energy + found.Where(f => f.Generator.Id != Factory.MotorId).Sum(f => f.Output));
            // Los motores van los últimos y solo queman lo que falta para llenar el almacén.
            foreach (var motor in found.Where(f => f.Generator.Id == Factory.MotorId))
            {
                int burned = Math.Min(motor.Output, capacity - energy);
                if (burned <= 0)
                    continue;
                motor.Placed.modData[FuelKey] = (Fuel(motor.Placed) - burned).ToString();
                energy += burned;
            }
        }
        Write(CapacityKey, capacity);
        Energy = energy;
        Game1.getFarm().modData[SummaryKey] = string.Join("|", found.GroupBy(f => f.Generator)
            .Select(g => $"{g.Key.Id} {g.Count()} {g.Sum(f => f.Output)} {(g.Key.Id == Factory.MotorId ? g.Sum(f => Fuel(f.Placed)) : 0)}"));
    }

    /*** Traspasos ***/
    private static void OnTerrainChanged(object? sender, TerrainFeatureListChangedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;
        foreach (var pair in e.Removed)
        {
            if (pair.Value is not Flooring floor || !Belts.IsBelt(floor))
                continue;
            Dirty = true;
            // Al levantar la cinta, el filtro también se recupera.
            if (Belts.HasFilter(floor))
                Game1.createItemDebris(ItemRegistry.Create("(O)" + Factory.FilterId), pair.Key * 64f + new Vector2(32f), -1, e.Location);
        }
        if (e.Added.Any(p => p.Value is Flooring floor && Belts.IsBelt(floor)))
            Dirty = true;
    }

    private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        bool second = e.IsMultipleOf(60);
        if (second && Context.ScreenId == 0)
            Belts.Prune();
        if (!Context.IsMainPlayer || Game1.eventUp && !Context.IsMultiplayer || !Game1.shouldTimePass())
            return;

        for (int i = Flights.Count - 1; i >= 0; i--)
        {
            Flight flight = Flights[i];
            if (--flight.Ticks > 0)
                continue;
            Flights.RemoveAt(i);
            Try(() => Arrive(flight), flight.Location);
        }
        if (!second || Energy <= 0)
            return;
        if (Dirty)
            FindBelts();
        foreach ((GameLocation location, List<Vector2> tiles) in BeltTiles)
            Try(() => Depart(location, tiles), location);
    }

    /// <summary>Un fallo con el objeto de otro mod no debe repetirse en cada segundo ni parar las demás cintas.</summary>
    private static void Try(Action action, GameLocation location)
    {
        try { action(); }
        catch (Exception ex) { Monitor.LogOnce($"Una cinta ha fallado en {location.NameOrUniqueName}: {ex}", LogLevel.Error); }
    }

    private static void FindBelts()
    {
        Dirty = false;
        BeltTiles.Clear();
        Utility.ForEachLocation(location =>
        {
            List<Vector2> tiles = location.terrainFeatures.Pairs.Where(p => p.Value is Flooring floor && Belts.IsBelt(floor)).Select(p => p.Key).ToList();
            if (tiles.Count > 0)
                BeltTiles[location] = tiles;
            return true;
        });
    }

    /// <summary>Busca cintas que empiecen en un cofre o una máquina con algo que llevar.</summary>
    private static void Depart(GameLocation location, List<Vector2> tiles)
    {
        foreach (Vector2 start in tiles)
        {
            if (Energy <= Flights.Count)
                return;
            if (Belts.At(location, start) is not { } belt || location.objects.ContainsKey(start))
                continue;
            Vector2 sourceTile = start - Belts.Step(Belts.Direction(belt));
            if (!location.objects.TryGetValue(sourceTile, out var source) || Flights.Any(f => f.Location == location && f.Path[0] == start))
                continue;
            var tried = new HashSet<string>();
            foreach (Item item in Offers(source))
            {
                // Los montones iguales tienen el mismo destino: basta con probar uno.
                if (Flights.Any(f => ReferenceEquals(f.Item, item)) || !tried.Add($"{item.QualifiedItemId} {item.Quality} {item.Stack}"))
                    continue;
                if (FindRoute(location, start, item, source) is not { } route)
                    continue;
                Flights.Add(new Flight(location, route.Path, sourceTile, route.Target, source, location.objects[route.Target], item));
                Announce(location, route.Path, item);
                break;
            }
        }
    }

    private static void Announce(GameLocation location, List<Vector2> path, Item item)
    {
        var transit = new Transit { Location = location.NameOrUniqueName, Item = item.QualifiedItemId, Path = path.Select(p => p.ToPoint()).ToList() };
        Belts.Add(transit);
        long[] watching = Game1.getOnlineFarmers().Where(f => f.currentLocation == location && Helper.Multiplayer.GetConnectedPlayer(f.UniqueMultiplayerID) is { IsSplitScreen: false, HasSmapi: true })
            .Select(f => f.UniqueMultiplayerID).ToArray();
        if (watching.Length > 0)
            Helper.Multiplayer.SendMessage(transit, TransitMessage, new[] { ModEntry.Id }, watching);
    }

    /// <summary>Lo que se puede sacar de un cofre, un recolector automático o una máquina que ha terminado.</summary>
    private static IEnumerable<Item> Offers(StardewValley.Object source)
    {
        if (Store(source) is { } chest)
            return chest.GetMutex().IsLocked() ? Enumerable.Empty<Item>() : chest.Items.Where(i => i != null).ToList();
        return source.readyForHarvest.Value && source.heldObject.Value is { } product && source.GetMachineData() != null ? new[] { product } : Enumerable.Empty<Item>();
    }

    private static Chest? Store(StardewValley.Object? placed) => placed switch
    {
        Chest chest => chest.playerChest.Value && chest.SpecialChestType is Chest.SpecialChestTypes.None or Chest.SpecialChestTypes.BigChest && placed is Chest { giftbox.Value: false } ? chest : null,
        { QualifiedItemId: "(BC)165", heldObject.Value: Chest inside } => inside,
        _ => null,
    };

    /// <summary>
    /// El camino desde una cinta hasta el primer destino que acepte el objeto. En los cruces va primero
    /// a los desvíos con un filtro que lo pida, después de frente y, si no puede, a los lados.
    /// </summary>
    private static (List<Vector2> Path, Vector2 Target)? FindRoute(GameLocation location, Vector2 start, Item item, StardewValley.Object source)
    {
        if (!Belts.Allows(Belts.At(location, start)!, item))
            return null;
        var from = new Dictionary<Vector2, Vector2> { [start] = start };
        var pending = new Stack<Vector2>();
        pending.Push(start);
        while (pending.Count > 0)
        {
            Vector2 tile = pending.Pop();
            int direction = Belts.Direction(Belts.At(location, tile)!);
            Vector2 front = tile + Belts.Step(direction);
            var options = new List<(Vector2 Tile, int Rank)>();
            foreach (int way in new[] { direction, direction + 1, direction + 3 })
            {
                Vector2 next = tile + Belts.Step(way & 3);
                if (from.ContainsKey(next) || location.objects.ContainsKey(next) || Belts.At(location, next) is not { } belt || !Belts.Allows(belt, item))
                    continue;
                int nextWay = Belts.Direction(belt);
                bool joined = next == front ? nextWay != ((direction + 2) & 3) : nextWay == (way & 3);
                if (joined)
                    options.Add((next, Belts.Filter(belt).Length > 0 ? 0 : next == front ? 1 : 2));
            }
            bool arrives = location.objects.TryGetValue(front, out var target) && !ReferenceEquals(target, source) && Accepts(location, target, item, source);
            if (arrives && options.All(o => o.Rank > 0))
                return (Trace(from, start, tile), front);
            // La pila se vacía por el final: lo preferido entra el último.
            foreach (var option in options.OrderByDescending(o => o.Rank))
            {
                from[option.Tile] = tile;
                pending.Push(option.Tile);
            }
        }
        return null;
    }

    private static List<Vector2> Trace(Dictionary<Vector2, Vector2> from, Vector2 start, Vector2 end)
    {
        var path = new List<Vector2> { end };
        while (path[^1] != start)
            path.Add(from[path[^1]]);
        path.Reverse();
        return path;
    }

    private static bool Accepts(GameLocation location, StardewValley.Object target, Item item, StardewValley.Object source)
    {
        if (target is Chest)
            return Store(target) is { } chest && !chest.GetMutex().IsLocked() && HasRoom(chest, item);
        // A una máquina no se le envía nada mientras tenga otra carga de camino.
        if (Flights.Any(f => ReferenceEquals(f.Target, target)))
            return false;
        if (Factory.Find(target) != null)
            return target.ItemId == Factory.MotorId && FuelOf(item) > 0 && Fuel(target) + FuelOf(item) <= MaxFuel;
        return target.GetMachineData() != null && target.heldObject.Value == null && Load(target, item, SourceItems(source, item), true);
    }

    private static bool HasRoom(Chest chest, Item item)
    {
        List<Item> items = chest.Items.Where(i => i != null).ToList();
        return items.Count < chest.GetActualCapacity() || items.Where(i => i.canStackWith(item)).Sum(i => i.maximumStackSize() - i.Stack) >= item.Stack;
    }

    /// <summary>De dónde saca la máquina los materiales: del cofre de origen, incluido el carbón de los hornos.</summary>
    private static IInventory SourceItems(StardewValley.Object source, Item item)
    {
        if (Store(source) is { } chest)
            return chest.Items;
        var single = new Inventory();
        single.Add(item);
        return single;
    }

    /// <summary>Carga una máquina igual que la tolva del juego.</summary>
    private static bool Load(StardewValley.Object machine, Item item, IInventory materials, bool probe)
    {
        IInventory before = StardewValley.Object.autoLoadFrom;
        StardewValley.Object.autoLoadFrom = materials;
        try { return machine.performObjectDropInAction(item, probe, Game1.player); }
        finally { StardewValley.Object.autoLoadFrom = before; }
    }

    /// <summary>Hace el traspaso de golpe al terminar el trayecto. Si algo ha cambiado por el camino, el objeto se queda donde estaba.</summary>
    private static void Arrive(Flight flight)
    {
        (GameLocation location, StardewValley.Object source, StardewValley.Object target, Item item) = (flight.Location, flight.Source, flight.Target, flight.Item);
        if (Energy <= 0 || !Still(location, flight.SourceTile, source) || !Still(location, flight.TargetTile, target)
            || flight.Path.Any(t => Belts.At(location, t) == null) || !Offers(source).Any(i => ReferenceEquals(i, item)) || !Accepts(location, target, item, source))
            return;

        Chest? from = Store(source);
        if (target is Chest to)
        {
            Item moved = item;
            if (from != null)
                from.Items.Remove(item);
            else
                moved = Collect(location, source, true);
            if (to.addItem(moved) is { } left)
                Game1.createItemDebris(left, flight.TargetTile * 64f + new Vector2(32f), -1, location);
        }
        else
        {
            if (Factory.Find(target) != null)
            {
                item.Stack -= AddFuel(target, item);
                Refresh();
            }
            else if (!Load(target, item, SourceItems(source, item), false))
                return;
            if (from == null && (item.Stack <= 0 || source.heldObject.Value == null))
                Collect(location, source, false);
        }
        if (from != null)
        {
            for (int i = from.Items.Count - 1; i >= 0; i--)
                if (from.Items[i] is null or { Stack: <= 0 })
                    from.Items.RemoveAt(i);
            if (source is not Chest)
                source.showNextIndex.Value = from.Items.Count > 0;
        }
        Energy--;
        Write(MovedKey, MovedToday + 1);
    }

    private static bool Still(GameLocation location, Vector2 tile, StardewValley.Object placed) => location.objects.TryGetValue(tile, out var now) && ReferenceEquals(now, placed);

    /// <summary>Vacía una máquina y la deja como cuando recoge un jugador: lista para otra carga o ya trabajando en la siguiente.</summary>
    /// <param name="recalculate">Si el producto se decide al recogerlo, como la miel según las flores cercanas.</param>
    private static Item Collect(GameLocation location, StardewValley.Object machine, bool recalculate)
    {
        MachineData data = machine.GetMachineData();
        StardewValley.Object product = machine.heldObject.Value;
        Farmer who = Game1.player;
        MachineOutputRule? last = data.OutputRules?.FirstOrDefault(r => r.Id == machine.lastOutputRuleId.Value);
        if (recalculate && last?.RecalculateOnCollect == true)
        {
            machine.heldObject.Value = null;
            machine.OutputMachine(data, last, machine.lastInputItem.Value, who, location, false, true);
            product = machine.heldObject.Value ?? product;
        }
        machine.heldObject.Value = null;
        machine.readyForHarvest.Value = false;
        machine.showNextIndex.Value = false;
        machine.ResetParentSheetIndex();
        MachineDataUtility.UpdateStats(data.StatsToIncrementWhenHarvested, product, product.Stack);
        if (MachineDataUtility.TryGetMachineOutputRule(machine, data, MachineOutputTrigger.OutputCollected, product.getOne(), who, location, out MachineOutputRule next, out _, out _, out _))
            machine.OutputMachine(data, next, machine.lastInputItem.Value, who, location, false);
        if (machine.IsTapper() && location.terrainFeatures.TryGetValue(machine.TileLocation, out var feature) && feature is Tree tree)
            tree.UpdateTapperProduct(machine, product);
        return product;
    }
}
