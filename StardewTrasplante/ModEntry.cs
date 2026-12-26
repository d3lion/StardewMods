using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.GameData.Tools;

namespace StardewTrasplante;

public sealed class ModEntry : Mod
{
    public const string Id = "d3lion.StardewTrasplante";
    public const string ToolId = Id + "_Trasplantador";
    public const string LetterId = Id + "_Carta";
    private const string TextureName = "Mods/" + Id + "/Trasplantador";

    /// <summary>Planta elegida. Sigue en su sitio hasta que se elige el destino, aunque sea en otro mapa, así que cancelar nunca la pierde.</summary>
    private sealed record Selection(GameLocation Location, Vector2 Tile, Crop Crop);

    // 16x16: # borde, h/H mango, m/M metal, t/T tierra, v/V planta, . transparente
    private static readonly string[] ToolPixels =
    {
        "............##..",
        "...........#hh#.",
        "..........#hhH#.",
        ".........#hhH#..",
        "........#hhH#...",
        ".......#hhH#....",
        "....###mhH#.....",
        "...#mmmmm#......",
        "..#mmmmmM#......",
        ".#mmmmmMM#......",
        ".#mmmmMM#..vv...",
        ".#mmmMM#.vv.vv..",
        ".#mMMM#...vVv...",
        "..####.....V....",
        ".........ttVtt..",
        "........tTTTTTt.",
    };

    private readonly PerScreen<Selection?> Selected = new();
    private ModConfig Config = new();
    private Texture2D? Texture;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.Normalize();
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += (_, _) => this.Selected.Value = null;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.Selected.ResetAllScreens();
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Player.Warped += this.OnWarped;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
    }

    /*** Objeto, tienda y carta ***/

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
        {
            e.LoadFrom(() => this.Texture is { IsDisposed: false } ? this.Texture : this.Texture = CreateTexture(), AssetLoadPriority.Low);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Tools"))
        {
            e.Edit(asset => asset.AsDictionary<string, ToolData>().Data[ToolId] = new ToolData
            {
                ClassName = "GenericTool",
                Name = ToolId,
                DisplayName = "Trasplantador",
                Description = "Mueve un cultivo a otra tierra arada o a una maceta, también en otro lugar, sin perder su crecimiento. Primero la planta, luego el destino.",
                Texture = TextureName,
                SpriteIndex = 0,
                MenuSpriteIndex = 0,
                SalePrice = this.Config.Precio,
                CanBeLostOnDeath = false,
            });
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
        {
            e.Edit(asset =>
            {
                if (asset.AsDictionary<string, ShopData>().Data.TryGetValue("SeedShop", out ShopData? shop))
                    shop.Items.Add(new ShopItemData
                    {
                        Id = ToolId,
                        ItemId = "(T)" + ToolId,
                        Price = this.Config.Precio,
                        IgnoreShopPriceModifiers = true,
                        Condition = $"PLAYER_BASE_FARMING_LEVEL Current {this.Config.NivelAgricultura}",
                    });
            });
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Mail"))
        {
            e.Edit(asset => asset.AsDictionary<string, string>().Data[LetterId] =
                "Hola, @:^Veo que la granja va en serio, así que te aviso antes que a nadie.^^"
                + "Me han llegado unos trasplantadores. Con uno puedes sacar un cultivo con su cepellón y llevarlo a otra tierra arada o a una maceta, aunque sea dentro de casa, "
                + "sin que pierda ni un día de crecimiento.^^Los tengo en la tienda.^^   -Pierre[#]Trasplantador");
        }
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (Game1.player.farmingLevel.Value >= this.Config.NivelAgricultura && !Game1.player.hasOrWillReceiveMail(LetterId))
            Game1.player.mailbox.Add(LetterId);
    }

    /*** Uso ***/

    private static bool HoldingTool => Game1.player.CurrentTool?.QualifiedItemId == "(T)" + ToolId;

    /// <summary>Si la planta elegida sigue en su sitio y el jugador sigue en condiciones de moverla.</summary>
    private bool IsValid(Selection s) =>
        HoldingTool && !Game1.eventUp && this.IsReachable(s.Location)
        && ReferenceEquals(Transplant.DirtAt(s.Location, s.Tile)?.crop, s.Crop)
        && Transplant.CheckSource(s.Location, s.Tile) == null;

    /// <summary>Si los cambios en ese mapa llegan a la partida: puede haberse demolido, y un invitado solo tiene al día los mapas activos.</summary>
    private bool IsReachable(GameLocation location) =>
        ReferenceEquals(location, Game1.currentLocation)
        || (ReferenceEquals(location, Game1.getLocationFromName(location.NameOrUniqueName))
            && (Context.IsOnHostComputer || this.Helper.Multiplayer.GetActiveLocations().Contains(location)));

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!e.IsLocalPlayer || this.Selected.Value is not { } selected || ReferenceEquals(selected.Location, e.NewLocation))
            return;
        if (this.IsValid(selected))
            Game1.addHUDMessage(new HUDMessage("Marca dónde poner la planta elegida.") { noIcon = true, timeLeft = 2500f });
        else
        {
            this.Selected.Value = null;
            Game1.showRedMessage("La planta se queda donde estaba.");
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.Selected.Value is { } selected && (!Context.IsWorldReady || !this.IsValid(selected)))
            this.Selected.Value = null;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !Context.CanPlayerMove || !HoldingTool || Game1.player.UsingTool || this.Helper.Input.IsSuppressed(e.Button))
            return;

        bool use = e.Button.IsUseToolButton();
        if (!use && !(e.Button.IsActionButton() && this.Selected.Value != null))
            return;
        // Los clics en la barra de objetos y demás paneles son del juego.
        if (e.Button is SButton.MouseLeft or SButton.MouseRight
            && Game1.onScreenMenus.Any(menu => menu.isWithinBounds(Game1.getMouseX(true), Game1.getMouseY(true))))
            return;

        this.Helper.Input.Suppress(e.Button);
        if (use)
            this.Use(e.Cursor.GrabTile);
        else
            this.Cancel();
    }

    private void Cancel()
    {
        this.Selected.Value = null;
        Game1.playSound("bigDeSelect");
    }

    private void Use(Vector2 tile)
    {
        GameLocation location = Game1.currentLocation;
        Game1.player.faceGeneralDirection(tile * 64f + new Vector2(32f));

        Selection? selected = this.Selected.Value is { } s && this.IsValid(s) ? s : null;
        if (selected != null && selected.Tile == tile && ReferenceEquals(selected.Location, location))
        {
            this.Cancel();
            return;
        }

        // Sin planta elegida, o al pulsar otra planta, se elige esa.
        if (selected == null || Transplant.DirtAt(location, tile)?.crop != null)
        {
            if (Transplant.CheckSource(location, tile) is { } sourceProblem)
            {
                Game1.showRedMessage(sourceProblem);
                return;
            }
            this.Selected.Value = new Selection(location, tile, Transplant.DirtAt(location, tile)!.crop);
            Game1.playSound("smallSelect");
            return;
        }

        if (Transplant.CheckTarget(location, tile, selected.Crop) is { } targetProblem)
        {
            Game1.showRedMessage(targetProblem);
            return;
        }
        float cost = this.EnergyCost();
        if (cost > 0f && Game1.player.Stamina <= cost)
        {
            Game1.staminaShakeTimer = 1000;
            Game1.showRedMessage("Estás demasiado cansado para trasplantar.");
            return;
        }

        Transplant.Move(selected.Location, selected.Tile, location, tile);
        this.Selected.Value = null;
        Game1.player.Stamina -= cost;
        location.playSound("dirtyHit", tile);
    }

    private float EnergyCost() => this.Config.EnergiaPorPlanta * Math.Max(0f, 1f - Game1.player.FarmingLevel * 0.05f);

    /*** Dibujo ***/

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (this.Selected.Value is not { } selected || !Context.IsPlayerFree || !this.IsValid(selected))
            return;

        GameLocation location = Game1.currentLocation;
        bool atSource = ReferenceEquals(location, selected.Location);
        if (atSource)
            DrawTile(e.SpriteBatch, selected.Tile, true);
        Vector2 tile = this.Helper.Input.GetCursorPosition().GrabTile;
        if ((atSource && tile == selected.Tile) || Transplant.DirtAt(location, tile) is not { } dirt)
            return;
        // Sobre otra planta el clic cambia la elección: no es un destino, pero tampoco un error.
        if (dirt.crop != null)
            return;
        bool allowed = Transplant.CheckTarget(location, tile, selected.Crop) == null;
        DrawTile(e.SpriteBatch, tile, allowed);
        if (allowed)
            selected.Crop.drawWithOffset(e.SpriteBatch, tile, Color.White * 0.6f, 0f, new Vector2(32f, Transplant.PotAt(location, tile) != null ? 8f : 32f));
    }

    private static void DrawTile(SpriteBatch batch, Vector2 tile, bool allowed)
    {
        batch.Draw(Game1.mouseCursors, Game1.GlobalToLocal(Game1.viewport, tile * 64f), new Rectangle(allowed ? 194 : 210, 388, 16, 16),
            Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
    }

    private static Texture2D CreateTexture()
    {
        var pixels = new Color[256];
        for (int i = 0; i < 256; i++)
        {
            pixels[i] = ToolPixels[i / 16][i % 16] switch
            {
                '#' => new Color(58, 34, 40),
                'h' => new Color(196, 122, 62),
                'H' => new Color(146, 80, 44),
                'm' => new Color(196, 204, 214),
                'M' => new Color(136, 146, 164),
                't' => new Color(132, 84, 52),
                'T' => new Color(98, 58, 40),
                'v' => new Color(104, 184, 72),
                'V' => new Color(58, 128, 56),
                _ => Color.Transparent,
            };
        }
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, 16, 16);
        texture.SetData(pixels);
        return texture;
    }
}
