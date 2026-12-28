using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.Objects;

namespace StardewArmario;

public sealed class ModEntry : Mod
{
    public const string Id = "d3lion.StardewArmario";
    public const string FurnitureId = Id + "_Armario";
    public const string LetterId = Id + "_Carta";
    private const string TextureName = "Mods/" + Id + "/Armario";

    private ModConfig Config = new();

    internal static Texture2D Icons { get; private set; } = null!;
    internal static IMonitor Log { get; private set; } = null!;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.Normalize();
        Log = this.Monitor;
        Icons = helper.ModContent.Load<Texture2D>("assets/iconos.png");
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;

        new Harmony(this.ModManifest.UniqueID).Patch(
            AccessTools.Method(typeof(Furniture), nameof(Furniture.checkForAction)),
            prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeCheckForAction)));
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
            e.LoadFromModFile<Texture2D>("assets/armario.png", AssetLoadPriority.Low);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Furniture"))
        {
            // nombre/tipo/tamaño/base/giros/precio/dónde (2: dentro y fuera)/nombre visible/dibujo/textura/fuera de tiendas al azar
            e.Edit(asset => asset.AsDictionary<string, string>().Data[FurnitureId] =
                $"{FurnitureId}/other/2 3/2 1/1/{this.Config.Precio}/2/Armario de Robin/0/{TextureName.Replace('/', '\\')}/true");
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/mail"))
        {
            e.Edit(asset => asset.AsDictionary<string, string>().Data[LetterId] =
                "¡Hola, @!^Me sobraba madera buena del taller y te he hecho un armario. Colócalo donde quieras.^^Guarda en él conjuntos con nombre, como \"Leñador\" o \"Recolector\", y te cambiarás de ropa y de herramientas en un momento.^   -Robin"
                + $"%item furniture {FurnitureId} %%[#]Un armario de Robin");
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
        {
            e.Edit(asset =>
            {
                if (asset.AsDictionary<string, ShopData>().Data.TryGetValue("Carpenter", out ShopData? shop))
                    shop.Items.Add(new ShopItemData
                    {
                        Id = FurnitureId,
                        ItemId = "(F)" + FurnitureId,
                        Price = this.Config.Precio,
                        Condition = $"PLAYER_HAS_MAIL Current {LetterId} Received",
                    });
            });
        }
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        Farmer who = Game1.player;
        if (who.getFriendshipHeartLevelForNPC("Robin") >= this.Config.Corazones && !who.hasOrWillReceiveMail(LetterId))
            Game1.mailbox.Add(LetterId);
    }

    private static bool BeforeCheckForAction(Furniture __instance, Farmer __0, bool __1, ref bool __result)
    {
        if (__instance.ItemId != FurnitureId)
            return true;
        __result = true;
        if (!__1 && __0.IsLocalPlayer && Game1.activeClickableMenu == null)
        {
            Game1.playSound("doorCreak");
            Game1.activeClickableMenu = new WardrobeMenu();
        }
        return false;
    }
}
