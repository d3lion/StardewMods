using System;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using StardewValley.Mods;
using StardewValley.Network.NetEvents;
using SObject = StardewValley.Object;

namespace StardewAscensor;

public sealed class ModEntry : Mod
{
    public const string ItemId = "d3lion.StardewAscensor_Ascensor", TextureName = "Mods/d3lion.StardewAscensor/Ascensor", CaveName = "SkullCave";

    /// <summary>El juego numera los niveles de la caverna a partir del 120: el 1 es el 121.</summary>
    public const int FirstLevel = 120, Step = 5;

    /// <summary>Marca que guarda el anfitrión cuando el ascensor funciona. Vale para toda la partida.</summary>
    private const string InstalledFlag = "d3lion.StardewAscensor_Instalado";
    private const string ActionName = "d3lion.StardewAscensor", LightId = "d3lion.StardewAscensor_Luz";

    /// <summary>El encargo del Sr. Qi que pide llegar al nivel 100: con el ascensor se cumpliría solo.</summary>
    private const string QiOrder = "QiChallenge10";

    /// <summary>La casilla de la pared del fondo en la que está el ascensor.</summary>
    private static readonly Point Tile = new(8, 4);

    private static ModConfig Config = new();

    public static bool IsInstalled => Context.IsWorldReady && Game1.MasterPlayer.mailReceived.Contains(InstalledFlag);

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        Config.Normalize();

        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Display.RenderingStep += (_, e) => Draw(e);
        helper.Events.GameLoop.UpdateTicked += (_, _) => UpdateLight();
        GameLocation.RegisterTileAction(ActionName, (_, _, _, _) => Use());

        Harmony harmony = new(this.ModManifest.UniqueID);
        harmony.Patch(AccessTools.Method(typeof(SObject), nameof(SObject.actionWhenPurchased)), prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforePurchase)));
        harmony.Patch(AccessTools.Method(typeof(Item), nameof(Item.CanBuyItem)), postfix: new HarmonyMethod(typeof(ModEntry), nameof(AfterCanBuy)));
    }

    // --- El ascensor ---

    /// <summary>Cuántas paradas hay: una cada cinco niveles alcanzados.</summary>
    private static int CountStops()
    {
        int deepest = Game1.player.deepestMineLevel;
        if (Config.ParadasCompartidas)
            deepest = Math.Max(deepest, Math.Max(Game1.netWorldState.Value.LowestMineLevel, Game1.getAllFarmers().Max(farmer => farmer.deepestMineLevel)));
        return Math.Max(0, deepest - FirstLevel) / Step;
    }

    private static bool Use()
    {
        int stops = CountStops();
        if (!IsInstalled)
            Game1.drawObjectDialogue("Un ascensor viejo, atascado y clavado con tablones. Quizá Robin sepa arreglarlo.");
        else if (!Game1.player.hasSkullKey)
            Game1.drawObjectDialogue("El panel pide la Llave de la calavera.");
        else if (Game1.player.team.SpecialOrderActive(QiOrder))
            Game1.drawObjectDialogue("No hay corriente. Una nota dice: «Mi encargo se hace a pie. Sr. Qi».");
        else if (stops == 0)
            Game1.drawObjectDialogue($"El ascensor funciona, pero aún no tiene paradas. Baja por la puerta hasta el nivel {Step} para abrir la primera.");
        else
            Game1.activeClickableMenu = new ElevatorMenu(stops);
        return true;
    }

    private static void Draw(RenderingStepEventArgs e)
    {
        if (e.Step != RenderSteps.World_Sorted || Game1.currentLocation?.Name != CaveName)
            return;
        Vector2 position = new(Tile.X * 64 - 16, (Tile.Y + 1) * 64 - 48 * 4);
        e.SpriteBatch.Draw(Game1.content.Load<Texture2D>(TextureName), Game1.GlobalToLocal(Game1.viewport, position), new Rectangle(IsInstalled ? 24 : 0, 0, 24, 48),
            Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, Tile.Y * 64 / 10000f);
    }

    /// <summary>La lámpara se enciende cuando funciona. El juego borra las luces al cambiar de sitio.</summary>
    private static void UpdateLight()
    {
        if (Context.IsWorldReady && Game1.currentLocation?.Name == CaveName && IsInstalled && !Game1.currentLightSources.ContainsKey(LightId))
            Game1.currentLightSources.Add(LightId, new LightSource(LightId, LightSource.sconceLight, new Vector2(Tile.X * 64 + 32, (Tile.Y - 1) * 64 - 16), 1.5f, LightSource.LightContext.None, 0L, CaveName));
    }

    // --- La venta ---

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
            e.LoadFromModFile<Texture2D>("assets/ascensor.png", AssetLoadPriority.Low);
        else if (e.NameWithoutLocale.IsEquivalentTo("Maps/SkullCave"))
            e.Edit(asset =>
            {
                if (asset.AsMap().Data.GetLayer("Buildings")?.Tiles[Tile.X, Tile.Y] is { } tile)
                    tile.Properties["Action"] = ActionName;
            }, AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[ItemId] = new ObjectData
            {
                Name = ItemId,
                DisplayName = "Ascensor de la caverna",
                Description = "Robin arregla el ascensor de la Caverna Calavera. Para cada 5 niveles, hasta donde hayáis llegado.",
                Type = "Basic",
                Texture = TextureName,
                SpriteIndex = 3,
                ExcludeFromRandomSale = true,
                ExcludeFromShippingCollection = true,
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
            e.Edit(asset =>
            {
                if (!asset.AsDictionary<string, ShopData>().Data.TryGetValue("Carpenter", out ShopData? shop))
                    return;
                ShopItemData item = new()
                {
                    Id = ItemId,
                    ItemId = "(O)" + ItemId,
                    Price = Config.Precio,
                    AvailableStock = 1,
                    AvailableStockLimit = LimitedStockMode.Global,
                    Condition = $"PLAYER_HAS_MAIL Any HasUnlockedSkullDoor Received, !PLAYER_HAS_MAIL Host {InstalledFlag} Received",
                };
                if (Config.LingotesDeIridio > 0)
                {
                    item.TradeItemId = "(O)337";
                    item.TradeItemAmount = Config.LingotesDeIridio;
                }
                shop.Items.Add(item);
            });
    }

    /// <summary>No ocupa hueco en la mochila, y no se cobra si otro jugador lo acaba de comprar.</summary>
    private static void AfterCanBuy(Item __instance, ref bool __result)
    {
        if (__instance.ItemId == ItemId)
            __result = !IsInstalled;
    }

    /// <summary>Al pagarlo no se entrega nada: queda arreglado.</summary>
    private static bool BeforePurchase(SObject __instance, ref bool __result)
    {
        if (__instance.ItemId != ItemId)
            return true;
        Game1.player.team.RequestSetMail(PlayerActionTarget.Host, InstalledFlag, MailType.Received, true, null);
        Game1.playSound("newArtifact");
        Game1.exitActiveMenu();
        const string text = "¡Hecho! El ascensor de la Caverna Calavera vuelve a funcionar.#$b#Para cada cinco niveles, pero solo hasta donde ya hayáis llegado a pie. ¡Tened cuidado ahí abajo!$h";
        if (Game1.getCharacterFromName("Robin") is { } robin)
            Game1.DrawDialogue(new Dialogue(robin, null, text));
        __result = true;
        return false;
    }
}