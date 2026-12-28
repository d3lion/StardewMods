using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace StardewMovil;

/// <summary>
/// En cooperativo la tienda está en el juego del anfitrión. Si el suyo no tiene el mod, entrar deja al invitado con la
/// pantalla en negro para siempre: aquí se comprueba antes de abrir la puerta.
/// </summary>
internal static class Anfitrion
{
    private static IModHelper Helper = null!;

    public static void Load(IModHelper helper, IMonitor monitor, Harmony harmony)
    {
        Helper = helper;
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (HasMod)
                return;
            const string text = "El anfitrión no tiene cargado Móvil del Valle: no podrás entrar en la tienda de Elio.";
            monitor.Log(text, LogLevel.Warn);
            Game1.chatBox?.addMessage(text, Color.Orange);
        };
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.lockedDoorWarp)), prefix: new HarmonyMethod(typeof(Anfitrion), nameof(BeforeDoor)));
    }

    /// <summary>Si el juego que lleva la partida tiene cargado el mod.</summary>
    private static bool HasMod =>
        Context.IsMainPlayer || Helper.Multiplayer.GetConnectedPlayer(Game1.MasterPlayer.UniqueMultiplayerID)?.GetMod(ModEntry.Id) != null;

    private static bool BeforeDoor(string locationName)
    {
        if (locationName != Taller.Location || HasMod)
            return true;
        Game1.drawObjectDialogue("La puerta no se abre: el anfitrión de la partida necesita tener instalado Móvil del Valle.");
        return false;
    }
}
