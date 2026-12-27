using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;

namespace BiggerBackpack;

/// <summary>La venta de la mochila en el estante de Pierre, donde el juego vende las suyas.</summary>
internal static class Shop
{
    private const string Name = "Mochila gigante";

    /// <summary>El número con el que el juego identifica las mochilas entre los objetos especiales.</summary>
    private const int BackpackItem = 99;

    public static void Patch(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.performAction), new[] { typeof(string[]), typeof(Farmer), typeof(xTile.Dimensions.Location) }),
            prefix: new HarmonyMethod(typeof(Shop), nameof(BeforeAction)));
        harmony.Patch(AccessTools.Method(typeof(SeedShop), nameof(SeedShop.draw), new[] { typeof(SpriteBatch) }),
            transpiler: new HarmonyMethod(typeof(Shop), nameof(AddToShelf)));
        harmony.Patch(AccessTools.Method(typeof(SpecialItem), nameof(SpecialItem.getTemporarySpriteForHoldingUp)),
            postfix: new HarmonyMethod(typeof(Shop), nameof(AfterHoldingSprite)));
        harmony.Patch(AccessTools.Method(typeof(SpecialItem), nameof(SpecialItem.checkForSpecialItemHoldUpMeessage)),
            postfix: new HarmonyMethod(typeof(Shop), nameof(AfterHoldingMessage)));
    }

    /// <summary>Si le toca comprar esta mochila: ya tiene la última del juego y aún no la nuestra.</summary>
    private static bool IsForSale(Farmer who)
    {
        return who.MaxItems is >= ModEntry.VanillaSlots and < ModEntry.BigSlots;
    }

    private static bool BeforeAction(GameLocation __instance, string[] action, Farmer who, ref bool __result)
    {
        if (action.Length == 0 || action[0] != "BuyBackpack" || !who.IsLocalPlayer || !IsForSale(who))
            return true;

        string price = ModEntry.Config.Precio.ToString("N0", CultureInfo.GetCultureInfo("es-ES"));
        __instance.createQuestionDialogue(
            $"{Name}: {ModEntry.BigSlots - who.MaxItems} huecos más para llevar tus cosas.",
            new[] { new Response("Comprar", $"Comprar ({price} de oro)"), new Response("No", "No, gracias") },
            (_, answer) =>
            {
                if (answer == "Comprar")
                    Buy(Game1.player);
            });
        __result = true;
        return false;
    }

    private static void Buy(Farmer player)
    {
        if (!IsForSale(player))
            return;
        if (player.Money < ModEntry.Config.Precio)
        {
            Game1.drawObjectDialogue(Game1.content.LoadString("Strings\\UI:NotEnoughMoney2"));
            return;
        }

        player.Money -= ModEntry.Config.Precio;
        player.increaseBackpackSize(ModEntry.BigSlots - player.MaxItems);
        player.holdUpItemThenMessage(new SpecialItem(BackpackItem, Name));
    }

    /// <summary>
    /// Con la mochila de 36 huecos el juego ya no dibuja ninguna y tapa el cartel. Antes de eso, dibuja la nuestra si está a la venta.
    /// </summary>
    private static IEnumerable<CodeInstruction> AddToShelf(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        List<CodeInstruction> code = instructions.ToList();
        int cover = code.FindIndex(line => line.LoadsConstant(452));
        while (cover >= 0 && !code[cover].IsLdarg(1))
            cover--;
        if (cover < 0)
            return code;

        Label skip = generator.DefineLabel();
        CodeInstruction first = new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(code[cover]);
        code[cover].labels.Add(skip);
        code.InsertRange(cover, new[]
        {
            first,
            CodeInstruction.Call(typeof(Shop), nameof(DrawOnShelf)),
            new CodeInstruction(OpCodes.Brfalse, skip),
            new CodeInstruction(OpCodes.Ret)
        });
        return code;
    }

    private static bool DrawOnShelf(SpriteBatch b)
    {
        if (!IsForSale(Game1.player))
            return false;
        b.Draw(Game1.content.Load<Texture2D>(ModEntry.TextureName), Game1.GlobalToLocal(new Vector2(456f, 1088f)), null, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.1232f);
        return true;
    }

    private static bool IsOurs(SpecialItem item)
    {
        return item.which.Value == BackpackItem && Game1.player.MaxItems >= ModEntry.BigSlots;
    }

    private static void AfterHoldingMessage(SpecialItem __instance, ref string __result)
    {
        if (IsOurs(__instance))
            __result = $"¡Has conseguido la mochila gigante! Ahora tienes {Game1.player.MaxItems} huecos.";
    }

    private static void AfterHoldingSprite(SpecialItem __instance, Vector2 position, ref TemporaryAnimatedSprite __result)
    {
        if (IsOurs(__instance))
            __result = new TemporaryAnimatedSprite(ModEntry.TextureName, new Rectangle(0, 0, 12, 14), position + new Vector2(8f, 0f), false, 0f, Color.White) { scale = 4f, layerDepth = 1f };
    }
}
