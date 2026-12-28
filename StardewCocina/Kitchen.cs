using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Inventories;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Network;
using StardewValley.Objects;

namespace StardewCocina;

/// <summary>Cocinar, abrir la nevera y repartirlas entre varios jugadores.</summary>
public static class Kitchen
{
    private const string LightPrefix = ModEntry.Id + "_Luz_";
    private static readonly List<(GameLocation Location, Chest Fridge)> Kitchens = new();

    /// <summary>Neveras de las casas. El juego solo atiende sus bloqueos si hay alguien dentro.</summary>
    private static readonly Dictionary<NetMutex, GameLocation> HomeFridges = new();

    /// <summary>Lo que este jugador tiene reservado mientras el menú está abierto.</summary>
    private static readonly List<NetMutex> Held = new();
    private static readonly AccessTools.FieldRef<NetMutex, NetLong> Owner = AccessTools.FieldRefAccess<NetMutex, NetLong>("owner");

    public static void Patch(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(NetMutex), nameof(NetMutex.Update), new[] { typeof(FarmerCollection) }),
            prefix: new HarmonyMethod(typeof(Kitchen), nameof(BeforeMutexUpdate)));
        harmony.Patch(AccessTools.Method(typeof(Building), nameof(Building.BeforeDemolish)),
            prefix: new HarmonyMethod(typeof(Kitchen), nameof(BeforeDemolish)));
    }

    /*** Acciones ***/

    private static Chest? FridgeAt(GameLocation location, Point tile)
    {
        Building? building = location.getBuildingAt(new Vector2(tile.X, tile.Y));
        Chest? fridge = building?.buildingType.Value == ModEntry.BuildingId ? building.GetBuildingChest(ModEntry.FridgeName) : null;
        if (fridge != null)
            Rescan();
        return fridge;
    }

    public static bool OpenFridge(GameLocation location, Farmer who, Point tile)
    {
        if (!who.IsLocalPlayer || FridgeAt(location, tile) is not { } fridge)
            return false;
        Reserve(new List<Chest> { fridge }, () =>
        {
            Game1.playSound("doorCreak");
            // Como nevera, el menú no ofrece cambiarle el color.
            fridge.fridge.Value = true;
            fridge.ShowMenu();
        });
        return true;
    }

    public static bool Cook(GameLocation location, Farmer who, Point tile)
    {
        if (!who.IsLocalPlayer || FridgeAt(location, tile) is not { } fridge)
            return false;
        List<Chest> fridges = new() { fridge };
        fridges.AddRange(location.objects.Values.OfType<Chest>().Where(chest => chest.fridge.Value));
        if (ModEntry.Config.UsarNeveraDeCasa && Utility.getHomeOfFarmer(who)?.GetFridge(true) is { } home)
            fridges.Add(home);
        Reserve(fridges, () =>
        {
            int width = 800 + IClickableMenu.borderWidth * 2, height = 600 + IClickableMenu.borderWidth * 2;
            Vector2 corner = Utility.getTopLeftPositionForCenteringOnScreen(width, height);
            Game1.activeClickableMenu = new CraftingPage((int)corner.X, (int)corner.Y, width, height, true, true,
                fridges.Select(chest => (IInventory)chest.Items).ToList());
        });
        return true;
    }

    private static void Reserve(List<Chest> chests, Action ready)
    {
        List<NetMutex> mutexes = chests.Select(chest => chest.GetMutex()).Distinct().ToList();
        _ = new MultipleMutexRequest(mutexes, _ =>
        {
            Held.AddRange(mutexes);
            // Entre pedirlo y conseguirlo pudo abrirse otra cosa: entonces Update lo suelta al cerrarla.
            if (Game1.activeClickableMenu == null && !Game1.eventUp)
                ready();
        }, _ => Game1.showRedMessage(Game1.content.LoadString("Strings\\UI:Kitchen_InUse")));
    }

    /*** Bloqueos ***/

    public static void Clear()
    {
        Kitchens.Clear();
        HomeFridges.Clear();
        Held.Clear();
    }

    /// <summary>Vuelve a buscar las cocinas de la granja y, si hay alguna, las neveras de las casas.</summary>
    public static void Rescan()
    {
        Kitchens.Clear();
        HomeFridges.Clear();
        if (!Context.IsWorldReady)
            return;
        foreach (string id in Game1.currentLightSources.Keys.Where(id => id.StartsWith(LightPrefix)).ToList())
            Game1.currentLightSources.Remove(id);
        Utility.ForEachBuilding(building =>
        {
            if (building.buildingType.Value == ModEntry.BuildingId && building.GetParentLocation() is { } location && building.GetBuildingChest(ModEntry.FridgeName) is { } fridge)
            {
                Kitchens.Add((location, fridge));
                if (location == Game1.currentLocation && building.daysOfConstructionLeft.Value <= 0)
                    AddLights(building);
            }
            return true;
        });
        if (Kitchens.Count == 0)
            return;
        foreach (Farmer farmer in Game1.getAllFarmers())
            if (Utility.getHomeOfFarmer(farmer) is FarmHouse home)
                HomeFridges[home.fridge.Value.GetMutex()] = home;
    }

    /// <summary>De noche alumbran el fuego del horno y los dos farolillos.</summary>
    private static void AddLights(Building building)
    {
        Vector2 corner = new(building.tileX.Value * 64, (building.tileY.Value + building.tilesHigh.Value) * 64 - 96 * 4);
        foreach ((int x, int y, float radius) in new[] { (15, 82, 1.5f), (27, 41, 1f), (61, 41, 1f) })
        {
            string id = $"{LightPrefix}{building.id.Value}_{x}";
            Game1.currentLightSources[id] = new LightSource(id, LightSource.lantern, corner + new Vector2(x, y) * 4, radius, new Color(0, 60, 130));
        }
    }

    /// <summary>El juego no atiende los bloqueos de los cofres de edificios ni los de una casa vacía: se hace aquí.</summary>
    public static void Update()
    {
        if (!Context.IsWorldReady)
            return;
        foreach ((GameLocation location, Chest fridge) in Kitchens)
            fridge.GetMutex().Update(location);
        foreach ((NetMutex mutex, GameLocation home) in HomeFridges)
            if (home != Game1.currentLocation)
                mutex.Update(home);

        if (Held.Count > 0 && Game1.activeClickableMenu == null)
        {
            foreach (NetMutex mutex in Held)
                if (mutex.IsLockHeld())
                    mutex.ReleaseLock();
            Held.Clear();
        }
    }

    /// <summary>El anfitrión suelta una nevera si quien la usa no está en la casa; quien cocina fuera sí puede tenerla.</summary>
    private static void BeforeMutexUpdate(NetMutex __instance, ref FarmerCollection __0)
    {
        if (!Context.IsMainPlayer || HomeFridges.Count == 0 || !HomeFridges.ContainsKey(__instance))
            return;
        long owner = Owner(__instance).Value;
        // Sin dueño también: puede concederse en esta misma llamada, y el juego la soltaría al momento.
        if (owner == NetMutex.NoOwner || Game1.getOnlineFarmers().Any(farmer => farmer.UniqueMultiplayerID == owner && Kitchens.Any(kitchen => kitchen.Location == farmer.currentLocation)))
            __0 = Game1.getOnlineFarmers();
    }

    /*** Demoler ***/

    private static void BeforeDemolish(Building __instance)
    {
        if (__instance.buildingType.Value != ModEntry.BuildingId || __instance.GetBuildingChest(ModEntry.FridgeName) is not { } fridge)
            return;
        List<Item> items = fridge.Items.Where(item => item != null).ToList();
        if (items.Count == 0)
            return;
        fridge.Items.Clear();
        foreach (Item item in items)
            Game1.player.team.returnedDonations.Add(item);
        Game1.player.team.newLostAndFoundItems.Value = true;
        Game1.showGlobalMessage("Lo que había en la nevera está en los objetos perdidos, en casa del alcalde.");
    }
}
