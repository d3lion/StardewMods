using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;

namespace LandauEngineer.Apps;

/// <param name="Outside">Mapa exterior donde está la puerta.</param>
/// <param name="Counter">Casilla del mostrador, para saber si quien atiende está en su puesto.</param>
/// <param name="Keepers">Quién atiende; vacío si no depende de nadie.</param>
public sealed record Shop(string Name, string Outside, string Inside, Point Counter, string[] Keepers, string Icon, string? Note = null);

public static class ShopHoursApp
{
    public static readonly Shop Carpenter = new("Carpintería", "Mountain", "ScienceHouse", new(8, 19), new[] { "Robin" }, "(O)388", "Suele cerrar los martes.");

    private static readonly Shop[] Shops =
    {
        new("Tienda de Pierre", "Town", "SeedShop", new(4, 18), new[] { "Pierre" }, "(O)472", "Cierra los miércoles, salvo tras restaurar el Centro Cívico."),
        Carpenter,
        new("Electrónica de Elio", "Mountain", Taller.Location, new(4, 6), new[] { Taller.Elio }, "(F)1466", "Cierra los domingos."),
        new("Rancho de Marnie", "Forest", "AnimalShop", new(12, 15), new[] { "Marnie" }, "(O)178", "Suele cerrar lunes y martes."),
        new("Herrería", "Town", "Blacksmith", new(3, 14), new[] { "Clint" }, "(O)334"),
        new("Tienda de pesca", "Beach", "FishShop", new(5, 5), new[] { "Willy" }, "(O)145"),
        new("Salón Fruta Estelar", "Town", "Saloon", new(11, 19), new[] { "Gus" }, "(O)346"),
        new("Clínica", "Town", "Hospital", new(6, 16), new[] { "Harvey", "Maru" }, "(O)349"),
        new("Museo y biblioteca", "Town", "ArchaeologyHouse", new(3, 9), Array.Empty<string>(), "(O)102"),
        new("Gremio de aventureros", "Mountain", "AdventureGuild", new(5, 12), Array.Empty<string>(), "(W)0"),
        new("MercaJoja", "Town", "JojaMart", new(10, 25), Array.Empty<string>(), "(O)167"),
        new("Oasis", "Desert", "SandyHouse", new(2, 6), Array.Empty<string>(), "(O)90"),
    };

    public static RowsScreen Create() => new("Horarios", Build);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        if (GameLocation.AreStoresClosedForFestival())
            foreach (Row row in Row.Paragraph("Hoy hay festival: las tiendas del pueblo están cerradas.", screen.TextWidth, Theme.Bad))
                yield return row;

        foreach (Shop shop in Shops)
        {
            if (shop.Inside == "JojaMart" && (Game1.MasterPlayer.hasCompletedCommunityCenter() || Utility.HasAnyPlayerSeenEvent("191393")))
                continue;
            if (shop.Inside == "SandyHouse" && !Game1.MasterPlayer.mailReceived.Contains("ccVault") && !Game1.MasterPlayer.mailReceived.Contains("jojaVault"))
                continue;
            (string state, Color color) = State(shop);
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = Art.Item(shop.Icon),
                Text = shop.Name,
                Sub = Hours(shop) is { } h ? $"Puerta: {h}" : null,
                Right = state,
                RightColor = color,
                OnClick = () => screen.Phone.Open(new RowsScreen(shop.Name, s => Details(s, shop))),
            };
        }

        bool cart = Game1.getLocationFromName("Forest") is StardewValley.Locations.Forest forest && forest.ShouldTravelingMerchantVisitToday();
        bool cartNow = cart && Game1.timeOfDay < 2000;
        yield return new Row
        {
            Kind = RowKind.Item,
            Icon = Art.Item("(O)433"),
            Text = "Carro ambulante",
            Sub = "Viernes y domingos, hasta las 20:00",
            Right = cartNow ? "Abierto" : cart ? "Cerrado" : "Hoy no viene",
            RightColor = cartNow ? Theme.Good : Theme.Bad,
        };
    }

    public static IEnumerable<Row> Details(RowsScreen screen, Shop shop)
    {
        (string state, Color color) = State(shop);
        yield return new Row { Kind = RowKind.Item, Icon = Art.Item(shop.Icon), Text = shop.Name, Right = state, RightColor = color };
        yield return new Row { Kind = RowKind.Item, Text = "Puerta abierta", Right = Hours(shop) ?? "Siempre" };
        foreach (string keeper in shop.Keepers)
        {
            NPC? npc = Game1.getCharacterFromName(keeper);
            if (npc == null)
                continue;
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = Art.Face(npc),
                Text = $"{npc.displayName} atiende hoy",
                Sub = ShiftsToday(shop, npc),
            };
        }
        if (shop.Note != null)
            foreach (Row row in Row.Paragraph(shop.Note, screen.TextWidth))
                yield return row;
    }

    public static (string, Color) State(Shop shop)
    {
        if (IsPierreDayOff(shop) || GameLocation.AreStoresClosedForFestival() && shop.Outside != "Desert")
            return ("Cerrado", Theme.Bad);
        if (GameData.DoorHours(shop.Outside, shop.Inside) is { } hours && (Game1.timeOfDay < hours.Open || Game1.timeOfDay >= hours.Close))
            return ("Cerrado", Theme.Bad);
        if (shop.Keepers.Length == 0 || shop.Keepers.Any(k => IsServing(shop, Game1.getCharacterFromName(k))))
            return ("Abierto", Theme.Good);
        return ("Nadie atiende", Theme.Warn);
    }

    // El juego cierra la puerta de Pierre los miércoles aunque él esté dentro.
    private static bool IsPierreDayOff(Shop shop) =>
        shop.Inside == "SeedShop" && Game1.dayOfMonth % 7 == 3 && !Utility.HasAnyPlayerSeenEvent("191393");

    private static string? Hours(Shop shop) =>
        GameData.DoorHours(shop.Outside, shop.Inside) is { } h ? $"{Text.Clock(h.Open)} - {Text.Clock(h.Close)}" : null;

    private static bool Near(Shop shop, Point tile) => Math.Abs(tile.X - shop.Counter.X) + Math.Abs(tile.Y - shop.Counter.Y) <= 4;

    private static bool IsServing(Shop shop, NPC? npc) => npc?.currentLocation?.Name == shop.Inside && Near(shop, npc.TilePoint);

    /// <summary>Turnos de hoy según la rutina del personaje; incluye el camino, así que la hora de llegada es aproximada.</summary>
    public static string ShiftsToday(Shop shop, NPC npc)
    {
        if (IsPierreDayOff(shop))
            return "Hoy cierra";
        if (npc.Schedule == null || npc.Schedule.Count == 0)
            return IsServing(shop, npc) ? "Está en el mostrador" : "Hoy no tiene turno";
        var shifts = new List<string>();
        (int Open, int Close) door = GameData.DoorHours(shop.Outside, shop.Inside) ?? (600, 2600);
        void AddShift(int start, int end)
        {
            start = Math.Max(start, door.Open);
            end = Math.Min(end, door.Close);
            if (start < end)
                shifts.Add($"{Text.Clock(start)} - {Text.Clock(end)}");
        }
        int? from = null;
        foreach ((int time, var stop) in npc.Schedule.OrderBy(p => p.Key))
        {
            // Fuera del horario de la puerta nadie puede entrar a comprar.
            bool serving = stop.targetLocationName == shop.Inside && Near(shop, stop.targetTile);
            if (serving && from == null)
                from = time;
            else if (!serving && from != null)
            {
                AddShift(from.Value, time);
                from = null;
            }
        }
        if (from != null)
            AddShift(from.Value, 2600);
        return shifts.Count > 0 ? "Aprox. " + string.Join(" y ", shifts) : "Hoy no tiene turno";
    }
}
