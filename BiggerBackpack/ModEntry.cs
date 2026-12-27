using System;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace BiggerBackpack;

public sealed class ModEntry : Mod
{
    /// <summary>Huecos de la mochila más grande del juego y de la nuestra.</summary>
    public const int VanillaSlots = 36, BigSlots = 48;

    public const string TextureName = "Mods/d3lion.BiggerBackpack/Mochila";

    /// <summary>Otro mod que también amplía la mochila y cambia los mismos menús.</summary>
    private const string OtherMod = "spacechase0.BiggerBackpack";

    internal static ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        if (helper.ModRegistry.IsLoaded(OtherMod))
        {
            this.Monitor.Log("Ya tienes otro mod que amplía la mochila. Este no hará nada para que no choquen: quédate solo con uno.", LogLevel.Error);
            return;
        }

        Config = helper.ReadConfig<ModConfig>();
        Config.Precio = Math.Max(0, Config.Precio);
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;

        Harmony harmony = new(this.ModManifest.UniqueID);
        Shop.Patch(harmony);
        Menus.Patch(harmony);
    }

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
            e.LoadFromModFile<Texture2D>("assets/mochila.png", AssetLoadPriority.Low);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (SlotWindow.TryClick(e.Button))
            this.Helper.Input.Suppress(e.Button);
    }
}
