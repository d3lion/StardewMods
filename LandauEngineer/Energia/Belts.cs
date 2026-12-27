using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;

namespace LandauEngineer.Energia;

/// <summary>Un objeto que viaja por las cintas. Es solo el dibujo: el traspaso real lo hace <see cref="Grid"/> al llegar.</summary>
public sealed class Transit
{
    public string Location { get; set; } = "";
    public string Item { get; set; } = "";
    public List<Point> Path { get; set; } = new();
    internal double Start;
}

/// <summary>Las cintas: colocarlas, girarlas, filtrarlas y dibujarlas.</summary>
public static class Belts
{
    public const int MaxFilter = 6;
    /// <summary>Lo que tarda un objeto en cruzar una casilla, en milisegundos.</summary>
    public const int TileTime = 200;
    private const string DirKey = Factory.Prefix + "Direccion", FilterKey = Factory.Prefix + "Filtro";
    private static readonly Vector2[] Steps = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };
    private static readonly List<Transit> Moving = new();
    private static IModHelper Helper = null!;

    // La última cinta puesta por este jugador: si la siguiente está al lado, las dos se encaminan solas.
    private static (string Location, Vector2 Tile, double Time)? Last;
    private static double Now => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    public static void Load(IModHelper helper, Harmony harmony)
    {
        Helper = helper;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Display.RenderedHud += OnRenderedHud;
        harmony.Patch(AccessTools.Method(typeof(Flooring), nameof(Flooring.draw), new[] { typeof(SpriteBatch) }), prefix: new HarmonyMethod(typeof(Belts), nameof(BeforeDrawFloor)));
        harmony.Patch(AccessTools.Method(typeof(StardewValley.Object), nameof(StardewValley.Object.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }), prefix: new HarmonyMethod(typeof(Belts), nameof(BeforeDrawObject)));
        harmony.Patch(AccessTools.Method(typeof(StardewValley.Object), nameof(StardewValley.Object.placementAction)), postfix: new HarmonyMethod(typeof(Belts), nameof(AfterPlace)));
    }

    /*** Datos de cada cinta ***/
    public static Flooring? At(GameLocation location, Vector2 tile) =>
        location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) && feature is Flooring floor && IsBelt(floor) ? floor : null;

    public static bool IsBelt(Flooring floor) => floor.whichFloor.Value == Factory.BeltId;
    public static Vector2 Step(int direction) => Steps[direction];
    public static int Direction(Flooring belt) => belt.modData.TryGetValue(DirKey, out string? raw) && int.TryParse(raw, out int d) ? d & 3 : 2;
    public static void SetDirection(Flooring belt, int direction) => belt.modData[DirKey] = (direction & 3).ToString();
    public static bool HasFilter(Flooring belt) => belt.modData.ContainsKey(FilterKey);
    public static void SetFilter(Flooring belt, IEnumerable<string> items) => belt.modData[FilterKey] = string.Join(",", items);
    public static string[] Filter(Flooring belt) => belt.modData.TryGetValue(FilterKey, out string? raw) ? raw.Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();

    /// <summary>Si la cinta deja pasar el objeto. Un filtro sin configurar lo deja pasar todo.</summary>
    public static bool Allows(Flooring belt, Item item) => Filter(belt) is var filter && (filter.Length == 0 || filter.Contains(item.QualifiedItemId));

    /*** Colocar ***/
    private static void AfterPlace(StardewValley.Object __instance, GameLocation location, int x, int y, Farmer who, bool __result)
    {
        if (!__result || who == null)
            return;
        var tile = new Vector2(x / 64, y / 64);
        if (__instance.QualifiedItemId == "(O)" + Factory.BeltId && At(location, tile) is { } belt)
        {
            int direction = who.FacingDirection;
            if (Last is { } last && last.Location == location.NameOrUniqueName && Now - last.Time < 5000
                && Array.IndexOf(Steps, tile - last.Tile) is >= 0 and var way)
            {
                direction = way;
                if (At(location, last.Tile) is { } before)
                    SetDirection(before, way);
            }
            SetDirection(belt, direction);
            Last = (location.NameOrUniqueName, tile, Now);
        }
        else if (Factory.Find(__instance) is { } generator && location.objects.TryGetValue(tile, out var placed) && Grid.PlaceProblem(generator, location, tile) is { } problem)
            Game1.addHUDMessage(new HUDMessage(problem, HUDMessage.error_type));
    }


    /*** Usar ***/
    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.CanPlayerMove || !e.Button.IsActionButton() || Game1.keyboardDispatcher.Subscriber != null)
            return;
        Farmer player = Game1.player;
        GameLocation location = player.currentLocation;
        Vector2 tile = e.Cursor.GrabTile;
        if (player.isRidingHorse() || !Utility.tileWithinRadiusOfPlayer((int)tile.X, (int)tile.Y, 1, player))
            return;

        if (location.objects.TryGetValue(tile, out var placed))
        {
            if (Factory.Find(placed) is not { } generator)
                return;
            Helper.Input.Suppress(e.Button);
            UseGenerator(player, placed, generator, tile);
        }
        else if (At(location, tile) is { } belt)
        {
            Helper.Input.Suppress(e.Button);
            UseBelt(player, belt);
        }
    }

    private static void UseGenerator(Farmer player, StardewValley.Object placed, Generator generator, Vector2 tile)
    {
        if (generator.Id == Factory.MotorId && player.CurrentItem is { } held && Grid.FuelOf(held) > 0)
        {
            int used = Grid.AddFuel(placed, held);
            if (used == 0)
            {
                Game1.showRedMessage("El depósito del motor está lleno.");
                return;
            }
            held.Stack -= used;
            if (held.Stack <= 0)
                player.removeItemFromInventory(held);
            placed.Location.playSound("Ship", tile);
            Grid.Refresh();
        }
        string text = Grid.PlaceProblem(generator, placed.Location, tile) ?? $"Produce {Grid.Output(placed, generator, placed.Location, tile)} cada 10 minutos.";
        if (generator.Id == Factory.MotorId)
            text = $"Combustible: {Grid.Fuel(placed)}. " + (Grid.Fuel(placed) == 0 ? "Ponle carbón o pilas." : "Quema solo cuando hace falta.");
        Show($"{generator.Name}: {text} Energía: {Grid.Energy}/{Grid.Capacity}");
    }

    private static void UseBelt(Farmer player, Flooring belt)
    {
        Item? held = player.CurrentItem;
        if (held?.QualifiedItemId == "(O)" + Factory.FilterId)
        {
            if (HasFilter(belt))
            {
                Game1.showRedMessage("Esta cinta ya tiene filtro.");
                return;
            }
            SetFilter(belt, Array.Empty<string>());
            player.reduceActiveItemByOne();
            Game1.playSound("axchop");
            Show("Filtro colocado. Haz clic en la cinta con lo que quieras dejar pasar.");
        }
        else if (HasFilter(belt) && held is StardewValley.Object && held.QualifiedItemId != "(O)" + Factory.BeltId)
        {
            List<string> filter = Filter(belt).ToList();
            if (filter.Remove(held.QualifiedItemId))
                Show($"El filtro ya no incluye: {held.DisplayName}.");
            else if (filter.Count >= MaxFilter)
            {
                Game1.showRedMessage($"En un filtro caben {MaxFilter} objetos distintos.");
                return;
            }
            else
            {
                filter.Add(held.QualifiedItemId);
                Show($"El filtro deja pasar: {held.DisplayName}.");
            }
            SetFilter(belt, filter);
            Game1.playSound("smallSelect");
        }
        else
        {
            SetDirection(belt, Direction(belt) + 1);
            Last = null;
            Game1.playSound("drumkit6");
        }
    }

    private static void Show(string text)
    {
        Game1.hudMessages.RemoveAll(m => m.noIcon);
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(text));
    }

    /*** Objetos en camino ***/
    public static void Add(Transit transit)
    {
        transit.Start = Now;
        Moving.Add(transit);
    }

    public static void Clear() => Moving.Clear();

    public static int MovingCount => Moving.Count;

    /// <summary>Retira los que ya han llegado. Se llama una vez por segundo.</summary>
    public static void Prune() => Moving.RemoveAll(m => Now - m.Start > m.Path.Count * TileTime || Now < m.Start);

    /*** Dibujo ***/
    private static bool BeforeDrawFloor(Flooring __instance, SpriteBatch spriteBatch)
    {
        if (!IsBelt(__instance) || __instance.Location is not { } location)
            return true;
        Vector2 tile = __instance.Tile;
        Vector2 center = Game1.GlobalToLocal(Game1.viewport, tile * 64f + new Vector2(32f));
        int direction = Direction(__instance);
        int frame = Grid.Energy > 0 ? (int)(Now / 100 % 4) : 0;
        spriteBatch.Draw(Factory.Parts, center, new Rectangle(frame * 16, 16, 16, 16), Color.White, direction * MathHelper.PiOver2, new Vector2(8f), 4f, SpriteEffects.None, 1E-09f);
        if (HasFilter(__instance))
        {
            spriteBatch.Draw(Factory.Parts, center, new Rectangle(32, 0, 16, 16), Color.White, 0f, new Vector2(8f), 4f, SpriteEffects.None, 2E-09f);
            if (Filter(__instance) is { Length: > 0 } filter)
                DrawItem(spriteBatch, filter[(int)(Now / 1200) % filter.Length], center, 1.5f, 3E-09f);
        }
        var here = new Point((int)tile.X, (int)tile.Y);
        foreach (Transit transit in Moving)
        {
            double progress = (Now - transit.Start) / TileTime;
            int index = (int)progress;
            if (progress < 0 || index >= transit.Path.Count || transit.Path[index] != here || transit.Location != location.NameOrUniqueName)
                continue;
            Point next = index + 1 < transit.Path.Count ? transit.Path[index + 1] : here + Step(direction).ToPoint();
            Vector2 offset = new Vector2(next.X - here.X, next.Y - here.Y) * (float)(progress - index) * 64f;
            DrawItem(spriteBatch, transit.Item, center + offset - new Vector2(0, 4), 2.5f, 4E-09f);
        }
        return false;
    }

    private static void DrawItem(SpriteBatch b, string id, Vector2 center, float scale, float depth)
    {
        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(id);
        Rectangle source = data.GetSourceRect();
        b.Draw(data.GetTexture(), center, source, Color.White, 0f, source.Size.ToVector2() / 2f, scale * 16f / Math.Max(source.Width, source.Height), SpriteEffects.None, depth);
    }

    private static bool BeforeDrawObject(StardewValley.Object __instance, SpriteBatch spriteBatch, int x, int y, float alpha)
    {
        if (Factory.Find(__instance) is not { } generator || __instance.isTemporarilyInvisible)
            return true;
        int output = __instance.Location is { } location ? Grid.Output(__instance, generator, location, new Vector2(x, y)) : 0;
        int speed = output >= 5 ? 80 : 160;
        int frame = output > 0 ? (int)(Now / speed % 4) : 0;
        // El motor sin combustible tiene su propio dibujo, con el hogar apagado.
        var source = generator.Id == Factory.MotorId && output == 0 ? new Rectangle(0, 128, 16, 32) : new Rectangle(frame * 16, generator.Frame / 4 * 32, 16, 32);
        Vector2 position = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64f, y * 64f - 64f));
        if (__instance.shakeTimer > 0)
            position.X += Game1.random.Next(-1, 2);
        float depth = Math.Max(0f, ((y + 1) * 64f - 24f) / 10000f) + x * 1E-05f;
        spriteBatch.Draw(Factory.Machines, position, source, Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, depth);
        return false;
    }

    /// <summary>Al señalar una cinta con filtro, dice qué deja pasar.</summary>
    private static void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsPlayerFree || !Game1.displayHUD || At(Game1.currentLocation, Helper.Input.GetCursorPosition().Tile) is not { } belt || !HasFilter(belt))
            return;
        string[] filter = Filter(belt);
        string text = filter.Length == 0 ? "Filtro sin configurar:\nlo deja pasar todo" : "Deja pasar:\n" + string.Join("\n", filter.Select(id => "- " + ItemRegistry.GetDataOrErrorItem(id).DisplayName));
        IClickableMenu.drawHoverText(e.SpriteBatch, text, Game1.smallFont);
    }
}
