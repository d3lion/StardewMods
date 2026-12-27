using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using HarmonyLib;
using LandauEngineer.Apps;
using LandauEngineer.Energia;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.Locations;

namespace LandauEngineer;

public sealed class ModEntry : Mod
{
    /// <summary>El identificador original, de cuando el mod era solo el móvil. No se cambia: las partidas guardan con él el móvil, las apps y la amistad de Elio.</summary>
    public const string Id = "d3lion.StardewMovil";
    public const string PhoneItem = Id + "_Telefono";
    public const string PhoneFlag = Id + "_TieneMovil";
    private const string TextureName = "Mods/" + Id + "/Telefono";

    private ModConfig Config = new();
    private bool NotesIconHidden;
    public static IBlocNotasApi? Notes { get; private set; }

    public static bool HasPhone => Game1.player.mailReceived.Contains(PhoneFlag);

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        Art.Load(helper);
        _ = new Taller(helper);
        Factory.Load(helper);
        Grid.Load(helper, this.Monitor);
        var harmony = new Harmony(this.ModManifest.UniqueID);
        Belts.Load(helper, harmony);
        Anfitrion.Load(helper, this.Monitor, harmony);
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += (_, _) => Notes = helper.ModRegistry.GetApi<IBlocNotasApi>("BlocNotas.StardewBlocNotas");
        helper.Events.GameLoop.SaveLoaded += (_, _) => { GameData.Clear(); this.UpdateNotesIcon(); };
        helper.Events.GameLoop.DayStarted += (_, _) => { GameData.Clear(); this.ActivatePhone(); };
        helper.Events.Player.InventoryChanged += (_, e) => { if (e.IsLocalPlayer) this.ActivatePhone(); };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Display.MenuChanged += (_, e) => { if (e.OldMenu is PhoneMenu old) old.ReleaseKeyboard(); };
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(TextureName))
        {
            e.LoadFromModFile<Texture2D>("assets/movil_objeto.png", AssetLoadPriority.Low);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[PhoneItem] = new ObjectData
            {
                Name = PhoneItem,
                DisplayName = "Teléfono móvil",
                Description = "Aparece en la esquina de la pantalla en cuanto lo guardas. Desde él se compran apps.",
                Type = "Basic",
                Price = 0,
                Texture = TextureName,
                SpriteIndex = 0,
                CanBeGivenAsGift = false,
                ExcludeFromRandomSale = true,
                ExcludeFromShippingCollection = true,
            });
        }
    }

    /// <summary>Convierte el objeto comprado en el móvil permanente del jugador.</summary>
    private void ActivatePhone()
    {
        if (!Context.IsWorldReady)
            return;
        Item? item = Game1.player.Items.FirstOrDefault(i => i?.QualifiedItemId == "(O)" + PhoneItem);
        if (item == null)
            return;
        Game1.player.removeItemFromInventory(item);
        if (!Game1.player.mailReceived.Contains(PhoneFlag))
        {
            Game1.player.mailReceived.Add(PhoneFlag);
            Game1.playSound("getNewSpecialItem");
            Game1.addHUDMessage(new HUDMessage($"¡Móvil activado! Ábrelo con {this.Config.AbrirMovil} o desde su icono.", HUDMessage.newQuest_type));
        }
        this.UpdateNotesIcon();
    }

    private void UpdateNotesIcon()
    {
        // Con el móvil, el bloc pasa a ser una app; sin él, conserva su propio icono.
        this.NotesIconHidden = HasPhone;
        Notes?.SetIconHidden(this.NotesIconHidden);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        if (Game1.activeClickableMenu is PhoneMenu phone)
        {
            if (e.Button == SButton.Escape)
            {
                this.Helper.Input.Suppress(e.Button);
                phone.Back();
            }
            return;
        }
        if (!HasPhone || !Context.IsPlayerFree || Game1.keyboardDispatcher.Subscriber != null)
            return;

        bool clicked = e.Button == SButton.MouseLeft && Game1.displayHUD && !Game1.eventUp
            && this.IconBounds().Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        if (clicked || this.Config.AbrirMovil.JustPressed())
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            Game1.activeClickableMenu = new PhoneMenu(new HomeScreen());
        }
    }

    private Rectangle IconBounds()
    {
        // En las minas y el volcán el juego dibuja el número de nivel en esa esquina.
        int shift = Game1.currentLocation is MineShaft or VolcanoDungeon ? 88 : 0;
        return new Rectangle(this.Config.IconoX, this.Config.IconoY + shift, 64, 64);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !HasPhone || Game1.activeClickableMenu != null || !Game1.displayHUD || Game1.eventUp)
            return;
        Rectangle bounds = this.IconBounds();
        bool hover = bounds.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        if (hover)
            bounds.Inflate(4, 4);
        e.SpriteBatch.Draw(Art.Phone, bounds, Color.White);
        if (hover)
        {
            StardewValley.Menus.IClickableMenu.drawHoverText(e.SpriteBatch, $"Móvil ({this.Config.AbrirMovil})", Game1.smallFont);
            Game1.mouseCursorTransparency = 1f;
        }
    }
}
