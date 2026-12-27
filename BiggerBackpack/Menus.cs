using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace BiggerBackpack;

/// <summary>Hace sitio para la cuarta fila en los menús que muestran la mochila.</summary>
internal static class Menus
{
    /// <summary>Lo que ocupa una fila.</summary>
    private const int RowHeight = 64;

    /// <summary>Alto que necesita la tienda con cuatro filas. En pantallas más bajas se queda con tres y se desplaza.</summary>
    private const int TallShop = 820;

    /// <summary>Se está creando un menú donde la cuarta fila no cabe.</summary>
    private static bool KeepThreeRows;

    public static void Patch(Harmony harmony)
    {
        static HarmonyMethod Use(string name) => new(typeof(Menus), name);
        static System.Reflection.ConstructorInfo Constructor(Type type) => AccessTools.GetDeclaredConstructors(type, false).Single();
        Type[] draw = { typeof(SpriteBatch) }, resized = { typeof(Rectangle), typeof(Rectangle) };

        harmony.Patch(Constructor(typeof(InventoryMenu)), prefix: Use(nameof(BeforeInventory)));
        harmony.Patch(AccessTools.Method(typeof(InventoryMenu), nameof(InventoryMenu.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(int) }),
            postfix: new HarmonyMethod(typeof(SlotWindow), nameof(SlotWindow.DrawButton)));

        harmony.Patch(Constructor(typeof(MenuWithInventory)), postfix: Use(nameof(AfterMenuWithInventory)));
        harmony.Patch(AccessTools.Method(typeof(ItemGrabMenu), nameof(ItemGrabMenu.initializeShippingBin)), postfix: Use(nameof(AfterShippingBin)));
        harmony.Patch(Constructor(typeof(CraftingPage)), postfix: Use(nameof(AfterCraftingPage)));

        harmony.Patch(Constructor(typeof(InventoryPage)), postfix: Use(nameof(AfterInventoryPage)));
        harmony.Patch(AccessTools.Method(typeof(InventoryPage), nameof(InventoryPage.draw), draw), prefix: Use(nameof(BeforeInventoryPageDraw)), finalizer: Use(nameof(AfterInventoryPageDraw)));

        foreach (var method in new[] { AccessTools.Method(typeof(ShopMenu), "Initialize"), AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.gameWindowSizeChanged), resized) })
            harmony.Patch(method, prefix: Use(nameof(BeforeShop)), postfix: Use(nameof(AfterShop)), finalizer: Use(nameof(FinishShop)));
        harmony.Patch(AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.draw), draw), transpiler: Use(nameof(GrowShopBox)));

        foreach (var constructor in AccessTools.GetDeclaredConstructors(typeof(JunimoNoteMenu), false))
            harmony.Patch(constructor, postfix: Use(nameof(AfterJunimoNote)));
        harmony.Patch(AccessTools.Method(typeof(JunimoNoteMenu), nameof(JunimoNoteMenu.setUpMenu)), postfix: Use(nameof(AfterJunimoNote)));
        harmony.Patch(AccessTools.Method(typeof(JunimoNoteMenu), nameof(JunimoNoteMenu.gameWindowSizeChanged), resized), postfix: Use(nameof(AfterJunimoNote)));
    }

    private static bool HasBigBackpack => Game1.player.MaxItems >= ModEntry.BigSlots;

    /// <summary>Lo que ha crecido un menú: una fila si su inventario tiene cuatro, o nada.</summary>
    private static int Extra(InventoryMenu? inventory)
    {
        return inventory is { rows: 4, capacity: ModEntry.BigSlots } ? RowHeight : 0;
    }

    /// <summary>Todos los menús piden la mochila igual: 3 filas y capacidad por defecto. Los cofres pasan su propia lista de objetos.</summary>
    private static void BeforeInventory(IList<Item>? actualInventory, ref int capacity, ref int rows, int horizontalGap)
    {
        if (!HasBigBackpack || (actualInventory != null && !ReferenceEquals(actualInventory, Game1.player.Items)))
            return;
        if (capacity == -1 && rows == 3 && !KeepThreeRows)
        {
            capacity = ModEntry.BigSlots;
            rows = 4;
        }
        else if (capacity == ModEntry.BigSlots && rows == 6 && horizontalGap == 8)
            capacity = ModEntry.VanillaSlots;      // los lotes del centro cívico al cambiar el tamaño de la ventana: su dibujo es de 6 x 6
    }

    private static void AfterMenuWithInventory(MenuWithInventory __instance)
    {
        __instance.height += Extra(__instance.inventory);
    }

    private static void AfterShippingBin(ItemGrabMenu __instance)
    {
        // Se coloca a media altura del menú: se deja donde estaba para que no baje hasta la mochila.
        __instance.lastShippedHolder.bounds.Y -= Extra(__instance.inventory) / 2;
    }

    private static void AfterCraftingPage(CraftingPage __instance)
    {
        __instance.height += Extra(__instance.inventory);
    }

    // --- Página de inventario: el equipo, el retrato y los textos van debajo de la mochila ---

    private static void AfterInventoryPage(InventoryPage __instance)
    {
        int extra = Extra(__instance.inventory);
        if (extra == 0)
            return;
        __instance.height += extra;
        __instance.portrait.bounds.Y += extra;
        __instance.trashCan.bounds.Y += extra;
        foreach (ClickableComponent icon in __instance.equipmentIcons)
            icon.bounds.Y += extra;
    }

    /// <summary>Todo lo que se dibuja a partir de la posición del menú queda por debajo de la mochila, así que basta con bajarla mientras se dibuja.</summary>
    private static void BeforeInventoryPageDraw(InventoryPage __instance, out int __state)
    {
        __state = Extra(__instance.inventory);
        __instance.yPositionOnScreen += __state;
    }

    private static void AfterInventoryPageDraw(InventoryPage __instance, int __state)
    {
        __instance.yPositionOnScreen -= __state;
    }

    // --- Tiendas ---

    private static void BeforeShop()
    {
        KeepThreeRows = Game1.uiViewport.Height < TallShop;
    }

    private static void AfterShop(ShopMenu __instance)
    {
        if (KeepThreeRows)
            SlotWindow.Attach(__instance.inventory);
    }

    private static void FinishShop()
    {
        KeepThreeRows = false;
    }

    /// <summary>El recuadro de la mochila mide lo que la ventana menos 448: se le suma la fila nueva.</summary>
    private static IEnumerable<CodeInstruction> GrowShopBox(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction line in instructions)
        {
            yield return line;
            if (line.LoadsConstant(448))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(Menus), nameof(ShopBoxOffset));
            }
        }
    }

    private static int ShopBoxOffset(int offset, ShopMenu menu)
    {
        return offset - Extra(menu.inventory);
    }

    // --- Lotes del centro cívico ---

    private static void AfterJunimoNote(JunimoNoteMenu __instance)
    {
        SlotWindow.Attach(__instance.inventory);
    }
}
