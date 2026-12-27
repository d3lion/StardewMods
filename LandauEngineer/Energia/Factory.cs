using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.FloorsAndPaths;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

namespace LandauEngineer.Energia;

/// <param name="Id">Identificador del objeto y de su receta.</param>
/// <param name="Frame">Primer fotograma en energia.png; cada generador tiene cuatro.</param>
/// <param name="Capacity">Energía que añade al almacén común.</param>
public sealed record Generator(string Id, string Name, string Description, int Frame, int Capacity, int Price, int RecipePrice, string Ingredients);

/// <summary>Los generadores, las cintas y los filtros: datos, recetas y venta en la tienda de Elio.</summary>
public static class Factory
{
    public const string Prefix = "d3lion.LandauEngineer_";
    public const string MotorId = Prefix + "Motor", SolarId = Prefix + "Solar", WindId = Prefix + "Aerogenerador", WheelId = Prefix + "Rueda";
    public const string BeltId = Prefix + "Cinta", FilterId = Prefix + "Filtro";
    public const string LetterId = Prefix + "CartaEnergia";
    private const string MachineTexture = "Mods/d3lion.LandauEngineer/Energia";
    private const string PartTexture = "Mods/d3lion.LandauEngineer/Piezas";

    public static readonly Generator[] Generators =
    {
        new(MotorId, "Motor Landau", "Quema carbón o pilas para dar energía a las cintas. Haz clic en él con el combustible en la mano.", 0, 200, 3000, 2000, "335 5 334 5 390 25"),
        new(SolarId, "Placa solar Landau", "Da energía a las cintas de día y al aire libre. Rinde más con sol.", 4, 100, 6000, 5000, "338 10 336 3 787 1"),
        new(WindId, "Aerogenerador", "Da energía a las cintas día y noche, al aire libre. Rinde más con viento o tormenta.", 8, 100, 5000, 4000, "335 5 709 10 428 1"),
        new(WheelId, "Rueda hidráulica", "Da energía a las cintas con el flujo del agua. Colócala pegada a la orilla.", 12, 100, 4000, 3000, "709 15 335 3 334 3"),
    };

    public static Texture2D Machines { get; private set; } = null!;
    public static Texture2D Parts { get; private set; } = null!;

    public static Generator? Find(Item? item) => item is StardewValley.Object { bigCraftable.Value: true } ? Generators.FirstOrDefault(g => g.Id == item.ItemId) : null;

    public static void Load(IModHelper helper)
    {
        Machines = helper.ModContent.Load<Texture2D>("assets/energia.png");
        Parts = helper.ModContent.Load<Texture2D>("assets/piezas.png");
        helper.Events.Content.AssetRequested += OnAssetRequested;
    }

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        IAssetName name = e.NameWithoutLocale;
        if (name.IsEquivalentTo(MachineTexture))
            e.LoadFromModFile<Texture2D>("assets/energia.png", AssetLoadPriority.Low);
        else if (name.IsEquivalentTo(PartTexture))
            e.LoadFromModFile<Texture2D>("assets/piezas.png", AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Data/BigCraftables"))
            e.Edit(asset =>
            {
                IDictionary<string, BigCraftableData> data = asset.AsDictionary<string, BigCraftableData>().Data;
                foreach (Generator g in Generators)
                    data[g.Id] = new BigCraftableData { Name = g.Id, DisplayName = g.Name, Description = g.Description, Texture = MachineTexture, SpriteIndex = g.Frame };
            });
        else if (name.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                IDictionary<string, ObjectData> data = asset.AsDictionary<string, ObjectData>().Data;
                data[BeltId] = Part(BeltId, "Cinta transportadora", "Lleva objetos entre cofres y máquinas. Avanza hacia donde señala la flecha. Haz clic en ella para girarla.", 0, StardewValley.Object.furnitureCategory);
                data[FilterId] = Part(FilterId, "Filtro para cintas", "Colócalo en una cinta. Después haz clic en ella con los objetos que quieras dejar pasar.", 1, StardewValley.Object.CraftingCategory);
            });
        else if (name.IsEquivalentTo("Data/FloorsAndPaths"))
            e.Edit(asset => asset.AsDictionary<string, FloorPathData>().Data[BeltId] = new FloorPathData
            {
                Id = BeltId, ItemId = BeltId, Texture = PartTexture, Corner = Point.Zero, CornerSize = 4,
                PlacementSound = "axchop", RemovalSound = "hammer", RemovalDebrisType = 14, FootstepSound = "stoneStep",
                ConnectType = FloorPathConnectType.Default, ShadowType = FloorPathShadowType.None,
            });
        else if (name.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                foreach (Generator g in Generators)
                    data[g.Id] = $"{g.Ingredients}/Home/{g.Id}/true/null/{g.Name}";
                data[BeltId] = $"335 1 334 1 771 5/Home/{BeltId} 10/false/null/Cinta transportadora";
                data[FilterId] = $"338 1 334 1/Home/{FilterId}/false/null/Filtro para cintas";
            });
    }

    private static ObjectData Part(string id, string name, string description, int sprite, int category) => new()
    {
        Name = id, DisplayName = name, Description = description, Type = "Crafting", Category = category,
        Price = 5, Texture = PartTexture, SpriteIndex = sprite, ExcludeFromRandomSale = true, ExcludeFromShippingCollection = true,
    };

    /// <summary>Lo que vende Elio a quien ya tiene el móvil: primero los objetos y después sus planos.</summary>
    public static IEnumerable<ShopItemData> ShopItems()
    {
        string phone = $"PLAYER_HAS_MAIL Current {ModEntry.PhoneFlag} Received";
        var goods = Generators.Select(g => (Id: g.Id, Item: "(BC)" + g.Id, Price: g.Price, RecipePrice: g.RecipePrice)).ToList();
        goods.Add((BeltId, "(O)" + BeltId, 100, 1000));
        goods.Add((FilterId, "(O)" + FilterId, 400, 1000));
        foreach (var good in goods)
            yield return new ShopItemData { Id = good.Id, ItemId = good.Item, Price = good.Price, Condition = phone };
        foreach (var good in goods)
            yield return new ShopItemData
            {
                Id = good.Id + "_Receta", ItemId = good.Item, IsRecipe = true, Price = good.RecipePrice, AvailableStock = 1,
                Condition = $"{phone}, !PLAYER_HAS_CRAFTING_RECIPE Current {good.Id}",
            };
    }
}
