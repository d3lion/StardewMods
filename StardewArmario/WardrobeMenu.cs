using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;

namespace StardewArmario;

/// <summary>La ventana del armario: la lista de conjuntos y lo que hay guardado dentro.</summary>
public sealed class WardrobeMenu : IClickableMenu
{
    private const int RowHeight = 116, Pad = 32, PutWidth = 140, StoredCell = 72;
    private const int AutoSnap = -99998;
    private static readonly string[] Suggestions = { "Leñador", "Recolector", "Minero", "Pescador", "Granjero", "Combate", "Fiesta" };
    private static readonly string[] GearNames = { "Sombrero", "Camisa", "Pantalón", "Botas", "Anillo", "Anillo", "Baratija" };

    private sealed class Button : ClickableComponent
    {
        public Action Click = () => { };
        public string Hover = "";
        public Action<SpriteBatch, bool> Draw = (_, _) => { };
        public Button(Rectangle area) : base(area, "") { }
    }

    private readonly Farmer Who = Game1.player;
    private readonly List<Outfit> Outfits;
    private readonly List<Item?[]> Previews = new();
    private List<Item> Stored = new();
    private bool ShowStored;
    private int Scroll;

    /// <summary>Conjunto que se borrará si se pulsa otra vez su botón.</summary>
    private Outfit? Deleting;
    private string HoverText = "";
    private Item? HoverItem;

    public WardrobeMenu()
    {
        this.Outfits = Outfit.Load(this.Who);
        this.Refresh();
        if (Game1.options.SnappyMenus)
            this.snapToDefaultClickableComponent();
    }

    private IEnumerable<Button> Buttons => this.allClickableComponents.OfType<Button>();
    private int ListTop => this.yPositionOnScreen + 88;
    private int ListHeight => this.height - 88 - 100;
    private int Columns => (this.width - Pad * 2 - 48) / StoredCell;
    private int VisibleRows => Math.Max(1, this.ListHeight / (this.ShowStored ? StoredCell : RowHeight));
    private int TotalRows => this.ShowStored ? (this.Stored.Count + this.Columns - 1) / this.Columns : this.Outfits.Count;

    /*** Colocación ***/

    private void Refresh()
    {
        this.Previews.Clear();
        this.Previews.AddRange(this.Outfits.Select(outfit => Wardrobe.Preview(this.Who, outfit)));
        this.Stored = Wardrobe.Storage(this.Who).Where(item => item != null).ToList();
        this.Layout();
    }

    private void Layout()
    {
        this.width = Math.Min(1000, Game1.uiViewport.Width - 32);
        this.height = Math.Min(88 + 100 + RowHeight * 4, Game1.uiViewport.Height - 32);
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
        this.initializeUpperRightCloseButton();
        this.Scroll = Math.Clamp(this.Scroll, 0, Math.Max(0, this.TotalRows - this.VisibleRows));

        this.allClickableComponents = new List<ClickableComponent>();
        if (this.ShowStored)
            this.LayoutStored();
        else
            this.LayoutOutfits();

        int bottom = this.yPositionOnScreen + this.height - 84;
        if (!this.ShowStored)
            this.AddText(new Rectangle(this.xPositionOnScreen + Pad, bottom, 400, 56), "Guardar lo que llevo", "Crea un conjunto con lo que llevas puesto y la barra de herramientas.", this.AddOutfit);
        this.AddText(new Rectangle(this.xPositionOnScreen + this.width - Pad - 360, bottom, 360, 56),
            this.ShowStored ? "Volver a los conjuntos" : $"Ver el interior ({this.Stored.Count})",
            this.ShowStored ? "" : "Lo que has ido dejando en el armario al cambiarte.",
            () =>
            {
                this.ShowStored = !this.ShowStored;
                this.Scroll = 0;
                this.Refresh();
            });

        int right = this.xPositionOnScreen + this.width - Pad - 36;
        if (this.Scroll > 0)
            this.AddArrow(new Rectangle(right, this.ListTop, 44, 48), new Rectangle(421, 459, 11, 12), -1);
        if (this.Scroll < this.TotalRows - this.VisibleRows)
            this.AddArrow(new Rectangle(right, this.ListTop + this.VisibleRows * (this.ShowStored ? StoredCell : RowHeight) - 52, 44, 48), new Rectangle(421, 472, 11, 12), 1);

        int id = 1000;
        foreach (ClickableComponent component in this.allClickableComponents)
        {
            component.myID = id++;
            component.upNeighborID = component.downNeighborID = component.leftNeighborID = component.rightNeighborID = AutoSnap;
        }
        this.allClickableComponents.Add(this.upperRightCloseButton);
        this.upperRightCloseButton.downNeighborID = this.upperRightCloseButton.leftNeighborID = AutoSnap;
    }

    private Rectangle RowArea(int index) =>
        new(this.xPositionOnScreen + Pad, this.ListTop + (index - this.Scroll) * RowHeight, this.width - Pad * 2 - 48, RowHeight - 6);

    private void LayoutOutfits()
    {
        for (int i = this.Scroll; i < Math.Min(this.Outfits.Count, this.Scroll + this.VisibleRows); i++)
        {
            Outfit outfit = this.Outfits[i];
            Rectangle row = this.RowArea(i);
            this.AddText(new Rectangle(row.Right - PutWidth - 16, row.Y + (row.Height - 60) / 2, PutWidth, 60), "Poner", $"Cámbiate a \"{outfit.Name}\".", () => this.Wear(outfit));

            int x = row.Right - PutWidth - 16 - 4 * 44 - 12;
            this.AddIcon(new Rectangle(x, row.Y + 10, 40, 40), 0, "Cambiar el nombre", () => this.Rename(outfit));
            this.AddIcon(new Rectangle(x + 44, row.Y + 10, 40, 40), 1, "Actualizarlo con lo que llevas ahora", () => this.Update(outfit));
            this.AddIcon(new Rectangle(x + 88, row.Y + 10, 40, 40), 3,
                outfit.WithBar ? "Cambia también la barra de herramientas.\nPulsa para cambiar solo el equipo." : "Solo cambia el equipo.\nPulsa para cambiar también la barra de herramientas.",
                () => this.ToggleBar(outfit), () => outfit.WithBar);
            this.AddIcon(new Rectangle(x + 132, row.Y + 10, 40, 40), 2,
                this.Deleting == outfit ? "Pulsa otra vez para borrarlo.\nLos objetos no se pierden." : "Borrar el conjunto", () => this.Delete(outfit), () => this.Deleting != outfit);
        }
    }

    private void LayoutStored()
    {
        for (int i = this.Scroll * this.Columns; i < Math.Min(this.Stored.Count, (this.Scroll + this.VisibleRows) * this.Columns); i++)
        {
            Item item = this.Stored[i];
            Rectangle area = new(this.xPositionOnScreen + Pad + i % this.Columns * StoredCell, this.ListTop + (i / this.Columns - this.Scroll) * StoredCell, StoredCell - 4, StoredCell - 4);
            this.Add(area, "", () => this.TakeOut(item), (b, over) =>
            {
                b.Draw(Game1.menuTexture, area, Game1.getSourceRectForStandardTileSheet(Game1.menuTexture, 10), Color.White);
                item.drawInMenu(b, new Vector2(area.X + 2, area.Y + 2), over ? 1.05f : 0.95f);
            });
        }
    }

    private void Add(Rectangle area, string hover, Action click, Action<SpriteBatch, bool> draw) =>
        this.allClickableComponents.Add(new Button(area) { Hover = hover, Click = click, Draw = draw });

    private void AddText(Rectangle area, string text, string hover, Action click) => this.Add(area, hover, click, (b, over) =>
    {
        drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), area.X, area.Y, area.Width, area.Height, over ? Color.Wheat : Color.White, 4f, false);
        Vector2 size = Game1.smallFont.MeasureString(text);
        Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2) + 2), Game1.textColor);
    });

    private void AddIcon(Rectangle area, int icon, string hover, Action click, Func<bool>? active = null) => this.Add(area, hover, click, (b, over) =>
    {
        Rectangle target = over ? new(area.X, area.Y, 40, 40) : new(area.X + 2, area.Y + 2, 36, 36);
        Color color = active == null || active() ? Color.White : icon == 2 ? Color.Red : Color.Black * 0.3f;
        b.Draw(ModEntry.Icons, target, new Rectangle(icon * 12, 0, 12, 12), color);
    });

    private void AddArrow(Rectangle area, Rectangle source, int step) =>
        this.Add(area, "", () => this.ScrollBy(step), (b, over) => b.Draw(Game1.mouseCursors, area, source, over ? Color.Wheat : Color.White));

    /*** Acciones ***/

    private void Wear(Outfit outfit)
    {
        List<string> missing = Wardrobe.Wear(this.Who, outfit, this.Outfits);
        Game1.playSound("getNewSpecialItem");
        this.exitThisMenuNoSound();
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox($"Te has puesto \"{outfit.Name}\""));
        if (missing.Count > 0)
            Game1.addHUDMessage(new HUDMessage("No encuentro: " + string.Join(", ", missing.Distinct()), HUDMessage.error_type));
    }

    private void AddOutfit()
    {
        string name = Suggestions.FirstOrDefault(text => this.Outfits.All(outfit => outfit.Name != text)) ?? $"Conjunto {this.Outfits.Count + 1}";
        this.AskName("Nombre del conjunto", name, text =>
        {
            Outfit outfit = new() { Name = text };
            Wardrobe.Capture(this.Who, outfit);
            this.Outfits.Add(outfit);
        });
    }

    private void Rename(Outfit outfit) => this.AskName("Nuevo nombre", outfit.Name, text => outfit.Name = text);

    private void AskName(string title, string name, Action<string> done)
    {
        NamingMenu menu = new(text =>
        {
            done(text.Trim().Length > 0 ? text.Trim() : name);
            Outfit.Save(this.Who, this.Outfits);
            Game1.activeClickableMenu = new WardrobeMenu();
        }, title, "");
        // Un cuadro más ancho que el del juego, y sin el dado de nombres al azar.
        menu.textBox.X -= 100;
        menu.textBox.Width += 200;
        menu.textBox.Text = name;
        menu.textBoxCC.bounds.X -= 100;
        menu.doneNamingButton.bounds.X += 100;
        menu.randomButton.visible = false;
        menu.randomButton.bounds = Rectangle.Empty;
        Game1.activeClickableMenu = menu;
    }

    private void Update(Outfit outfit)
    {
        Wardrobe.Capture(this.Who, outfit);
        this.Changed();
    }

    private void ToggleBar(Outfit outfit)
    {
        outfit.WithBar = !outfit.WithBar;
        this.Changed();
    }

    private void Delete(Outfit outfit)
    {
        if (this.Deleting != outfit)
        {
            this.Deleting = outfit;
            this.Layout();
            return;
        }
        this.Outfits.Remove(outfit);
        Game1.playSound("trashcan");
        this.Changed();
    }

    private void Changed()
    {
        Outfit.Save(this.Who, this.Outfits);
        this.Deleting = null;
        this.Refresh();
    }

    private void TakeOut(Item item)
    {
        if (!Wardrobe.TakeOut(this.Who, item))
            Game1.showRedMessage(Game1.content.LoadString("Strings\\StringsFromCSFiles:Crop.cs.588"));
        this.Refresh();
    }

    private void ScrollBy(int step)
    {
        int before = this.Scroll;
        this.Scroll += step;
        this.Layout();
        if (this.Scroll != before)
            Game1.playSound("shiny4");
    }

    /*** Entrada ***/

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.upperRightCloseButton.containsPoint(x, y))
        {
            this.exitThisMenu();
            return;
        }
        Button? button = this.Buttons.FirstOrDefault(button => button.containsPoint(x, y));
        if (button == null)
            return;
        int id = this.currentlySnappedComponent?.myID ?? -1;
        Game1.playSound("smallSelect");
        button.Click();
        if (Game1.options.SnappyMenus && Game1.activeClickableMenu == this)
        {
            this.currentlySnappedComponent = this.getComponentWithID(id) ?? this.allClickableComponents[0];
            this.snapCursorToCurrentSnappedComponent();
        }
    }

    public override void receiveScrollWheelAction(int direction) => this.ScrollBy(direction > 0 ? -1 : 1);

    public override void receiveGamePadButton(Buttons b)
    {
        if (b is Microsoft.Xna.Framework.Input.Buttons.LeftTrigger or Microsoft.Xna.Framework.Input.Buttons.RightTrigger)
            this.ScrollBy(b == Microsoft.Xna.Framework.Input.Buttons.LeftTrigger ? -1 : 1);
    }

    public override void snapToDefaultClickableComponent()
    {
        this.currentlySnappedComponent = this.allClickableComponents[0];
        this.snapCursorToCurrentSnappedComponent();
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    public override void performHoverAction(int x, int y)
    {
        this.upperRightCloseButton.tryHover(x, y, 0.5f);
        this.HoverText = "";
        this.HoverItem = null;
        Button? button = this.Buttons.FirstOrDefault(button => button.containsPoint(x, y));
        if (button != null)
        {
            this.HoverText = button.Hover;
            if (this.ShowStored)
                this.HoverItem = this.Stored.ElementAtOrDefault(this.Scroll * this.Columns + this.Buttons.ToList().IndexOf(button));
            return;
        }
        if (this.ShowStored)
            return;
        for (int i = this.Scroll; i < Math.Min(this.Outfits.Count, this.Scroll + this.VisibleRows); i++)
            for (int slot = 0; slot < Wardrobe.GearSlots + Wardrobe.BarSlots; slot++)
                if (this.CellArea(i, slot).Contains(x, y))
                {
                    ItemMark? mark = MarkAt(this.Outfits[i], slot);
                    string prefix = slot < Wardrobe.GearSlots ? GearNames[slot] + ": " : "";
                    this.HoverText = mark == null ? prefix.Length > 0 ? prefix + "nada" : ""
                        : prefix + (this.Previews[i][slot]?.DisplayName ?? Wardrobe.NameOf(mark) + "\nNo está ni en tu mochila ni en el armario.");
                    return;
                }
    }

    private static ItemMark? MarkAt(Outfit outfit, int slot) => slot < Wardrobe.GearSlots ? outfit.Gear[slot] : outfit.Bar[slot - Wardrobe.GearSlots];

    private Rectangle CellArea(int index, int slot)
    {
        Rectangle row = this.RowArea(index);
        int size = Math.Min(38, (row.Width - PutWidth - 60) / (Wardrobe.GearSlots + Wardrobe.BarSlots));
        return new Rectangle(row.X + 18 + slot * size + (slot >= Wardrobe.GearSlots ? 14 : 0), row.Y + 56, size - 2, size - 2);
    }

    /*** Dibujo ***/

    public override void draw(SpriteBatch b)
    {
        if (!Game1.options.showClearBackgrounds)
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
        string title = this.ShowStored ? "Dentro del armario" : "Armario";
        Vector2 size = Game1.dialogueFont.MeasureString(title);
        Utility.drawTextWithShadow(b, title, Game1.dialogueFont, new Vector2((int)(this.xPositionOnScreen + (this.width - size.X) / 2), this.yPositionOnScreen + 28), Game1.textColor);

        if (this.TotalRows == 0)
            this.DrawEmpty(b);
        else if (!this.ShowStored)
            for (int i = this.Scroll; i < Math.Min(this.Outfits.Count, this.Scroll + this.VisibleRows); i++)
                this.DrawRow(b, i);

        Point mouse = new(Game1.getMouseX(), Game1.getMouseY());
        foreach (Button button in this.Buttons)
            button.Draw(b, button.containsPoint(mouse.X, mouse.Y));
        this.upperRightCloseButton.draw(b);

        if (this.HoverItem != null)
            drawToolTip(b, this.HoverItem.getDescription() + "\n\nPulsa para sacarlo a la mochila.", this.HoverItem.DisplayName, this.HoverItem);
        else if (this.HoverText.Length > 0)
            drawHoverText(b, this.HoverText, Game1.smallFont);
        this.drawMouse(b);
    }

    private void DrawEmpty(SpriteBatch b)
    {
        string text = this.ShowStored
            ? "Está vacío. Aquí se guarda lo que te quitas al cambiar de conjunto."
            : "Aún no tienes conjuntos. Ponte lo que quieras llevar, ordena tu barra de herramientas y pulsa \"Guardar lo que llevo\". Puedes crear todos los que quieras.";
        text = Game1.parseText(text, Game1.smallFont, this.width - 240);
        Vector2 size = Game1.smallFont.MeasureString(text);
        Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2((int)(this.xPositionOnScreen + (this.width - size.X) / 2), (int)(this.ListTop + (this.ListHeight - size.Y) / 2)), Game1.textColor);
    }

    private void DrawRow(SpriteBatch b, int index)
    {
        Outfit outfit = this.Outfits[index];
        Rectangle row = this.RowArea(index);
        drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), row.X, row.Y, row.Width, row.Height, Color.White, 4f, false);
        string name = outfit.Name;
        while (name.Length > 1 && Game1.smallFont.MeasureString(name).X > row.Width - PutWidth - 250)
            name = name[..^1];
        Utility.drawTextWithShadow(b, name, Game1.smallFont, new Vector2(row.X + 20, row.Y + 18), Game1.textColor);

        for (int slot = 0; slot < Wardrobe.GearSlots + Wardrobe.BarSlots; slot++)
        {
            Rectangle cell = this.CellArea(index, slot);
            float alpha = slot >= Wardrobe.GearSlots && !outfit.WithBar ? 0.25f : 1f;
            b.Draw(Game1.staminaRect, cell, new Color(120, 60, 20) * 0.18f * alpha);
            if (MarkAt(outfit, slot) is not { } mark)
                continue;
            if (this.Previews[index][slot] is { } item)
            {
                item.drawInMenu(b, new Vector2(cell.Center.X - 32, cell.Center.Y - 32), cell.Width / 64f, alpha, 0.9f, StackDrawType.Hide, Color.White, false);
                continue;
            }
            ParsedItemData data = ItemRegistry.GetDataOrErrorItem(mark.Id);
            Rectangle source = data.GetSourceRect();
            float scale = Math.Min((float)cell.Width / source.Width, (float)cell.Height / source.Height);
            b.Draw(data.GetTexture(), new Vector2(cell.Center.X - source.Width * scale / 2, cell.Center.Y - source.Height * scale / 2), source, Color.White * 0.35f * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.9f);
            b.Draw(Game1.mouseCursors, new Rectangle(cell.Right - 16, cell.Bottom - 16, 16, 16), new Rectangle(337, 494, 12, 12), Color.White * alpha);
        }
    }
}
