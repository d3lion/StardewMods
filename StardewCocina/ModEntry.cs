using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Buildings;

namespace StardewCocina;

public sealed class ModEntry : Mod
{
    public const string Id = "d3lion.StardewCocina";
    public const string BuildingId = Id + "_Cocina";
    public const string FridgeName = "Nevera";
    private const string TextureName = "Mods/" + Id + "/Cocina";
    private const string CookAction = Id + "_Cocinar", FridgeAction = Id + "_AbrirNevera";

    internal static ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        Config.Normalize();
        helper.Events.Content.AssetRequested += OnAssetRequested;
        GameLocation.RegisterTileAction(CookAction, (location, _, who, tile) => Kitchen.Cook(location, who, tile));
        GameLocation.RegisterTileAction(FridgeAction, (location, _, who, tile) => Kitchen.OpenFridge(location, who, tile));

        helper.Events.GameLoop.DayStarted += (_, _) => Kitchen.Rescan();
        helper.Events.World.BuildingListChanged += (_, _) => Kitchen.Rescan();
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) => Kitchen.Rescan();
        helper.Events.GameLoop.UpdateTicked += (_, _) => Kitchen.Update();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Kitchen.Clear();
        Kitchen.Patch(new Harmony(this.ModManifest.UniqueID));
    }

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
            e.LoadFromModFile<Texture2D>("assets/cocina.png", AssetLoadPriority.Low);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Buildings"))
        {
            e.Edit(asset => asset.AsDictionary<string, BuildingData>().Data[BuildingId] = new BuildingData
            {
                Name = "Cocina exterior",
                Description = "Una cocina al aire libre de hierro, con fogones, horno de leña y su propia nevera.",
                Texture = TextureName,
                SourceRect = new Rectangle(0, 0, 80, 96),
                Size = new Point(5, 2),
                FadeWhenBehind = true,
                Builder = "Robin",
                BuildCost = Config.Precio,
                BuildDays = Config.Dias,
                BuildMaterials = new List<BuildingMaterial>
                {
                    new() { ItemId = "(O)388", Amount = 200 },
                    new() { ItemId = "(O)390", Amount = 150 },
                    new() { ItemId = "(O)335", Amount = 5 },
                },
                Chests = new List<BuildingChest> { new() { Id = FridgeName, Type = BuildingChestType.Chest } },
                DrawLayers = new List<BuildingDrawLayer>
                {
                    new() { Id = "Fuego", SourceRect = new Rectangle(80, 0, 11, 8), DrawPosition = new Vector2(27, 74), FrameCount = 4, FramesPerRow = 4, FrameDuration = 120 },
                    new() { Id = "Humo", SourceRect = new Rectangle(80, 24, 16, 24), DrawPosition = new Vector2(18, 2), FrameCount = 8, FramesPerRow = 8, FrameDuration = 160 },
                    new() { Id = "Vapor", SourceRect = new Rectangle(80, 24, 16, 24), DrawPosition = new Vector2(2, 25), FrameCount = 8, FramesPerRow = 8, FrameDuration = 210 },
                },
                DefaultAction = CookAction,
                ActionTiles = new List<BuildingActionTile>
                {
                    new() { Id = "NeveraArriba", Tile = new Point(4, 0), Action = FridgeAction },
                    new() { Id = "NeveraAbajo", Tile = new Point(4, 1), Action = FridgeAction },
                },
            });
        }
    }
}
