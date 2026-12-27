using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace BiggerBackpack;

/// <summary>
/// Muestra 36 huecos seguidos de la mochila en los menús donde no caben los 48, con un botón para ver los demás.
/// Es la propia mochila vista desde otro punto, no una copia: coger y soltar funciona igual.
/// </summary>
internal sealed class SlotWindow : IList<Item?>
{
    private const int Shown = ModEntry.VanillaSlots, ButtonSize = 48;

    private readonly IList<Item?> Items;
    private bool AtEnd;

    private SlotWindow(IList<Item?> items)
    {
        this.Items = items;
    }

    private int Start => this.AtEnd ? Math.Max(0, this.Items.Count - Shown) : 0;

    public int Count => Math.Min(Shown, this.Items.Count);
    public bool IsReadOnly => false;

    public Item? this[int index]
    {
        get => this.Items[this.Start + index];
        set => this.Items[this.Start + index] = value;
    }

    public static void Attach(InventoryMenu? menu)
    {
        if (menu != null && Game1.player.MaxItems > Shown && menu.capacity == Shown && ReferenceEquals(menu.actualInventory, Game1.player.Items))
            menu.actualInventory = new SlotWindow(Game1.player.Items);
    }

    /// <summary>Cambia de huecos si se ha pulsado el botón, o la palanca izquierda en el mando.</summary>
    public static bool TryClick(SButton button)
    {
        InventoryMenu? menu = Game1.activeClickableMenu switch
        {
            JunimoNoteMenu { specificBundlePage: true } note => note.inventory,
            ShopMenu shop => shop.inventory,
            _ => null
        };
        if (menu?.actualInventory is not SlotWindow window)
            return false;
        bool clicked = button is SButton.MouseLeft or SButton.ControllerA && GetButton(menu).Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        if (!clicked && button != SButton.LeftStick)
            return false;
        window.AtEnd = !window.AtEnd;
        Game1.playSound("shwip");
        return true;
    }

    public static void DrawButton(InventoryMenu __instance, SpriteBatch b)
    {
        if (__instance.actualInventory is not SlotWindow window)
            return;
        Rectangle area = GetButton(__instance);
        float scale = area.Contains(Game1.getMouseX(true), Game1.getMouseY(true)) ? 4.4f : 4f;
        Rectangle arrow = new(421, window.AtEnd ? 459 : 472, 11, 12);
        b.Draw(Game1.mouseCursors, area.Center.ToVector2(), arrow, Color.White, 0f, new Vector2(5.5f, 6f), scale, SpriteEffects.None, 0.9f);
    }

    /// <summary>A la izquierda de los huecos, abajo.</summary>
    private static Rectangle GetButton(InventoryMenu menu)
    {
        Rectangle first = menu.inventory[0].bounds, last = menu.inventory[^1].bounds;
        return new Rectangle(first.X - ButtonSize - 16, last.Bottom - ButtonSize, ButtonSize, ButtonSize);
    }

    public int IndexOf(Item? item)
    {
        for (int i = 0; i < this.Count; i++)
        {
            if (this[i] == item)
                return i;
        }
        return -1;
    }

    public bool Contains(Item? item) => this.IndexOf(item) >= 0;

    public void CopyTo(Item?[] array, int arrayIndex)
    {
        foreach (Item? item in this)
            array[arrayIndex++] = item;
    }

    public IEnumerator<Item?> GetEnumerator() => this.Items.Skip(this.Start).Take(this.Count).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

    // Los menús solo cambian el contenido de cada hueco: el número de huecos no varía.
    public void Add(Item? item) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public void Insert(int index, Item? item) => throw new NotSupportedException();
    public bool Remove(Item? item) => throw new NotSupportedException();
    public void RemoveAt(int index) => throw new NotSupportedException();
}
