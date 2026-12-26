using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using StardewValley.GameData.Tools;

namespace StardewTrasplante;

public sealed class ModEntry : Mod
{
    public const string Id = "d3lion.StardewTrasplante";
    public const string ToolId = Id + "_Trasplantador";
    public const string LetterId = Id + "_Carta";
    private const string TextureName = "Mods/" + Id + "/Trasplantador";
    private const string PlantTextureName = "Mods/" + Id + "/Planta";

    // 16x16: # borde, o/h/H mango, y/Y virola, w/m/M metal, t/T tierra, L/g/G planta, . transparente
    private static readonly string[] ToolPixels =
    {
        ".............##.",
        ".###.###....#oh#",
        "#LLg#LLg#..#ohH#",
        "#LggGLgG#.#ohH#.",
        ".#GgGgG#.#ohH#..",
        "..##G##.#ohH#...",
        "...#G#.#yYH#....",
        "..##G##mYY#.....",
        ".#tttttmm##.....",
        "#mtTtTtMm#......",
        "#mmtTtMmM#......",
        "#wmmmmmM#.......",
        "#wmmmmM#........",
        "#mmmmM#.........",
        "#mMMM#..........",
        ".####...........",
    };

    // Icono de reserva de la planta arrancada: brote con su cepellón.
    private static readonly string[] PlantPixels =
    {
        "................",
        "................",
        "..####...####...",
        ".#LLgg#.#LLgg#..",
        "#LLgggG#LgggG#..",
        "#LgggGG#ggGG#...",
        ".#ggG#G#G##.....",
        "..###GgG#.......",
        "....#GgG#.......",
        "..###GgG###.....",
        ".#ttttGttTT#....",
        ".#tTttttTtT#....",
        ".#ttttTtTTT#....",
        "..#tTttTTT#.....",
        "...##TTT##......",
        ".....###........",
    };

    private ModConfig Config = new();
    private Texture2D? Texture, PlantTexture;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.Normalize();
        Plant.Patch(this.ModManifest.UniqueID, this.Monitor);
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Plant.ClearCache();
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
    }

    /*** Objeto, tienda y carta ***/

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
        {
            e.LoadFrom(() => this.Texture is { IsDisposed: false } ? this.Texture : this.Texture = CreateTexture(ToolPixels), AssetLoadPriority.Low);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo(PlantTextureName))
        {
            e.LoadFrom(() => this.PlantTexture is { IsDisposed: false } ? this.PlantTexture : this.PlantTexture = CreateTexture(PlantPixels), AssetLoadPriority.Low);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[Plant.ItemId] = new ObjectData
            {
                Name = Plant.ItemId,
                DisplayName = "Planta arrancada",
                Description = "Conserva su crecimiento, pero no crece hasta que la plantes. Ponla en tierra arada o en una maceta vacía.",
                Type = "Basic",
                Price = 0,
                Texture = PlantTextureName,
                SpriteIndex = 0,
                CanBeGivenAsGift = false,
                CanBeTrashed = false,
                ExcludeFromRandomSale = true,
                ExcludeFromShippingCollection = true,
            });
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Tools"))
        {
            e.Edit(asset => asset.AsDictionary<string, ToolData>().Data[ToolId] = new ToolData
            {
                ClassName = "GenericTool",
                Name = ToolId,
                DisplayName = "Trasplantador",
                Description = "Arranca un cultivo con su cepellón y lo guarda en tu mochila sin perder su crecimiento. Después plántalo donde quieras, como una semilla.",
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
                + "Me han llegado unos trasplantadores. Con uno puedes sacar un cultivo con su cepellón, guardarlo en la mochila y plantarlo en otra tierra arada o en una maceta, "
                + "aunque sea dentro de casa, sin que pierda ni un día de crecimiento.^^Los tengo en la tienda.^^   -Pierre[#]Trasplantador");
        }
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (Game1.player.farmingLevel.Value >= this.Config.NivelAgricultura && !Game1.player.hasOrWillReceiveMail(LetterId))
            Game1.player.mailbox.Add(LetterId);
    }

    /*** Uso ***/

    private static bool HoldingTool => Game1.player.CurrentTool?.QualifiedItemId == "(T)" + ToolId;

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !Context.CanPlayerMove || Game1.player.UsingTool || this.Helper.Input.IsSuppressed(e.Button))
            return;
        bool use = e.Button.IsUseToolButton(), action = e.Button.IsActionButton();
        Item? plant = Plant.IsPlant(Game1.player.CurrentItem) ? Game1.player.CurrentItem : null;
        if (!(use && HoldingTool) && !((use || action) && plant != null))
            return;
        // Los clics en la barra de objetos y demás paneles son del juego.
        if (e.Button is SButton.MouseLeft or SButton.MouseRight
            && Game1.onScreenMenus.Any(menu => menu.isWithinBounds(Game1.getMouseX(true), Game1.getMouseY(true))))
            return;

        Vector2 tile = e.Cursor.GrabTile;
        if (plant == null)
        {
            this.Helper.Input.Suppress(e.Button);
            this.TakeUp(tile);
            return;
        }
        // Con la planta en la mano se puede seguir abriendo puertas y cofres, hablando o cosechando.
        if (Transplant.DirtAt(Game1.currentLocation, tile) is not { } dirt || (!use && dirt.crop != null))
            return;
        this.Helper.Input.Suppress(e.Button);
        this.SetDown(tile, plant);
    }

    /// <summary>Pasa el cultivo de la casilla al inventario.</summary>
    private void TakeUp(Vector2 tile)
    {
        GameLocation location = Game1.currentLocation;
        Farmer player = Game1.player;
        player.faceGeneralDirection(tile * 64f + new Vector2(32f));
        if (Transplant.CheckSource(location, tile) is { } problem)
        {
            Game1.showRedMessage(problem);
            return;
        }
        float cost = this.EnergyCost();
        if (cost > 0f && player.Stamina <= cost)
        {
            Game1.staminaShakeTimer = 1000;
            Game1.showRedMessage("Estás demasiado cansado para trasplantar.");
            return;
        }
        // La planta solo sale de la tierra cuando ya está en el inventario: así nunca se pierde.
        Item item = Plant.FromCrop(Transplant.DirtAt(location, tile)!.crop);
        if (Plant.ToCrop(item) == null)
        {
            Game1.showRedMessage("Esta planta no se puede trasplantar.");
            return;
        }
        if (!player.couldInventoryAcceptThisItem(item) || !player.addItemToInventoryBool(item))
        {
            Game1.showRedMessage("No tienes sitio en el inventario.");
            return;
        }
        Transplant.Remove(location, tile);
        player.Stamina -= cost;
        location.playSound("dirtyHit", tile);
    }

    /// <summary>Planta en la casilla una de las plantas que se llevan en la mano.</summary>
    private void SetDown(Vector2 tile, Item item)
    {
        GameLocation location = Game1.currentLocation;
        Game1.player.faceGeneralDirection(tile * 64f + new Vector2(32f));
        if (Plant.ToCrop(item) is not { } crop)
        {
            Game1.showRedMessage("Los datos de esta planta no se pueden leer.");
            return;
        }
        if (Transplant.CheckTarget(location, tile, crop) is { } problem)
        {
            Game1.showRedMessage(problem);
            return;
        }
        Transplant.Place(location, tile, crop);
        Game1.player.reduceActiveItemByOne();
        location.playSound("dirtyHit", tile);
    }
    private float EnergyCost() => this.Config.EnergiaPorPlanta * Math.Max(0f, 1f - Game1.player.FarmingLevel * 0.05f);

    /*** Dibujo ***/

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsPlayerFree || Game1.eventUp)
            return;
        GameLocation location = Game1.currentLocation;
        Vector2 tile = this.Helper.Input.GetCursorPosition().GrabTile;
        if (HoldingTool)
        {
            if (Transplant.CheckSource(location, tile) == null)
                DrawTile(e.SpriteBatch, tile, true);
            return;
        }
        if (!Plant.IsPlant(Game1.player.CurrentItem) || Transplant.DirtAt(location, tile) == null || Plant.Peek(Game1.player.CurrentItem!) is not { } crop)
            return;
        bool allowed = Transplant.CheckTarget(location, tile, crop) == null;
        DrawTile(e.SpriteBatch, tile, allowed);
        if (allowed)
            crop.drawWithOffset(e.SpriteBatch, tile, Color.White * 0.6f, 0f, new Vector2(32f, Transplant.PotAt(location, tile) != null ? 8f : 32f));
    }
    private static void DrawTile(SpriteBatch batch, Vector2 tile, bool allowed)
    {
        batch.Draw(Game1.mouseCursors, Game1.GlobalToLocal(Game1.viewport, tile * 64f), new Rectangle(allowed ? 194 : 210, 388, 16, 16),
            Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
    }

    private static Texture2D CreateTexture(string[] rows)
    {
        var pixels = new Color[256];
        for (int i = 0; i < 256; i++)
        {
            pixels[i] = rows[i / 16][i % 16] switch
            {
                '#' => new Color(62, 30, 44),
                'o' => new Color(240, 170, 96),
                'h' => new Color(204, 120, 62),
                'H' => new Color(140, 72, 46),
                'y' => new Color(255, 216, 104),
                'Y' => new Color(214, 140, 48),
                'w' => new Color(255, 255, 255),
                'm' => new Color(194, 208, 226),
                'M' => new Color(124, 134, 170),
                't' => new Color(156, 98, 58),
                'T' => new Color(102, 58, 44),
                'L' => new Color(190, 236, 104),
                'g' => new Color(104, 192, 74),
                'G' => new Color(46, 126, 66),
                _ => Color.Transparent,
            };
        }
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, 16, 16);
        texture.SetData(pixels);
        return texture;
    }
}
