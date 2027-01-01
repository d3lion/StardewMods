using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using StardewValley.Network.NetEvents;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace StardewRiego;

public sealed class ModEntry : Mod
{
    public const string ItemId = "d3lion.StardewRiego_Riego", TextureName = "Mods/d3lion.StardewRiego/Riego", GreenhouseName = "Greenhouse";

    /// <summary>Marca que guarda el anfitrión cuando el riego está instalado. Vale para toda la partida.</summary>
    private const string InstalledFlag = "d3lion.StardewRiego_Instalado";

    private static ModConfig Config = new();
    private Pipes Pipes = null!;

    /// <summary>Si el anfitrión ya ha regado por primera vez tras la compra.</summary>
    private bool WasInstalled;

    public static bool IsInstalled => Context.IsWorldReady && Game1.MasterPlayer.mailReceived.Contains(InstalledFlag);

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        Config.Normalize();
        this.Pipes = new Pipes(Config.MostrarTuberias, Config.OpacidadTuberias);

        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.GameLoop.DayStarted += (_, _) => this.WaterAll();
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) => this.CheckInstalled();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.WasInstalled = false;
            this.Pipes.Reset();
        };
        // Lo que se labra o se coloca durante el día se riega al momento.
        helper.Events.World.TerrainFeatureListChanged += (_, e) =>
        {
            if (CanWater(e.Location))
                foreach (HoeDirt dirt in e.Added.Select(pair => pair.Value).OfType<HoeDirt>())
                    Water(dirt);
        };
        helper.Events.World.ObjectListChanged += (_, e) =>
        {
            if (CanWater(e.Location))
                foreach (IndoorPot pot in e.Added.Select(pair => pair.Value).OfType<IndoorPot>())
                    pot.Water();
        };
        helper.Events.Player.Warped += (_, e) =>
        {
            if (e.IsLocalPlayer)
                this.Pipes.Enter(e.NewLocation);
        };
        helper.Events.Display.RenderedStep += (_, e) => this.Pipes.Draw(e);

        Harmony harmony = new(this.ModManifest.UniqueID);
        harmony.Patch(AccessTools.Method(typeof(SObject), nameof(SObject.actionWhenPurchased)), prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforePurchase)));
        harmony.Patch(AccessTools.Method(typeof(Item), nameof(Item.CanBuyItem)), postfix: new HarmonyMethod(typeof(ModEntry), nameof(AfterCanBuy)));
    }

    // --- La venta ---

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
            e.LoadFromModFile<Texture2D>("assets/riego.png", AssetLoadPriority.Low);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[ItemId] = new ObjectData
            {
                Name = ItemId,
                DisplayName = "Riego de techo",
                Description = "Regaderas de iridio en el techo del invernadero. Robin las instala una vez y riegan solas todas las parcelas.",
                Type = "Basic",
                Texture = TextureName,
                SpriteIndex = 4,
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
                    Condition = $"PLAYER_HAS_MAIL Host ccPantry Received, !PLAYER_HAS_MAIL Host {InstalledFlag} Received",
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
        if (__instance.QualifiedItemId == "(O)" + ItemId)
            __result = !IsInstalled;
    }

    /// <summary>En lugar de dar un objeto, deja el riego instalado.</summary>
    private static bool BeforePurchase(SObject __instance, ref bool __result)
    {
        if (__instance.ItemId != ItemId)
            return true;
        Game1.player.team.RequestSetMail(PlayerActionTarget.Host, InstalledFlag, MailType.Received, true, null);
        Game1.playSound("newArtifact");
        Game1.exitActiveMenu();
        const string text = "¡Hecho! Ya tienes las regaderas de iridio en el techo del invernadero.#$b#A partir de ahora, olvídate de regar allí dentro.$h";
        if (Game1.getCharacterFromName("Robin") is { } robin)
            Game1.DrawDialogue(new Dialogue(robin, null, text));
        __result = true;
        return false;
    }

    // --- El riego. Solo lo hace el anfitrión: a los demás les llega la tierra ya mojada ---

    private static bool CanWater(GameLocation location) => Context.IsMainPlayer && location.Name == GreenhouseName && IsInstalled;

    private void CheckInstalled()
    {
        if (Context.IsMainPlayer && IsInstalled && !this.WasInstalled)
            this.WaterAll();
    }

    private void WaterAll()
    {
        if (Game1.getLocationFromName(GreenhouseName) is not { } greenhouse || !CanWater(greenhouse))
            return;
        this.WasInstalled = true;
        foreach (HoeDirt dirt in greenhouse.terrainFeatures.Values.OfType<HoeDirt>())
            Water(dirt);
        foreach (IndoorPot pot in greenhouse.objects.Values.OfType<IndoorPot>())
            pot.Water();
    }

    private static void Water(HoeDirt dirt)
    {
        if (dirt.state.Value == HoeDirt.dry)
            dirt.state.Value = HoeDirt.watered;
    }
}
