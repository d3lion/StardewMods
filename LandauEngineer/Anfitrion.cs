using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace LandauEngineer;

/// <summary>
/// En cooperativo la tienda y las cintas viven en el juego del anfitrión. Si el suyo no tiene el mod, pedirle la tienda
/// deja al invitado con la pantalla en negro para siempre: aquí se comprueba antes de abrir la puerta.
/// </summary>
internal static class Anfitrion
{
    private static readonly ISemanticVersion Minimum = new SemanticVersion("1.0.0");
    private static IModHelper Helper = null!;
    private static IMonitor Monitor = null!;

    public static void Load(IModHelper helper, IMonitor monitor, Harmony harmony)
    {
        Helper = helper;
        Monitor = monitor;
        helper.Events.GameLoop.SaveLoaded += (_, _) => Warn();
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.lockedDoorWarp)), prefix: new HarmonyMethod(typeof(Anfitrion), nameof(BeforeDoor)));
    }

    private static IMultiplayerPeer? Peer =>
        Context.IsMainPlayer ? null : Helper.Multiplayer.GetConnectedPlayer(Game1.MasterPlayer.UniqueMultiplayerID);

    /// <summary>Si el juego que lleva la partida tiene cargado el mod, en cualquier versión.</summary>
    private static bool HasMod => Context.IsMainPlayer || Peer?.GetMod(ModEntry.Id) != null;

    private static void Warn()
    {
        if (Context.IsMainPlayer)
            return;
        IMultiplayerPeer? host = Peer;
        IMultiplayerPeerMod? mod = host?.GetMod(ModEntry.Id);
        string mods = host is { HasSmapi: true } ? string.Join(", ", host.Mods.Select(m => $"{m.Name} {m.Version}")) : "no usa SMAPI";
        Monitor.Log($"Mods del anfitrión: {mods}.");
        if (mod != null && !mod.Version.IsOlderThan(Minimum))
            return;

        string cause = mod == null
            ? "El anfitrión no tiene cargado LandauEngineer."
            : $"El anfitrión tiene una versión antigua de LandauEngineer ({mod.Version}).";
        string effect = mod == null ? "No funcionarán la tienda de Elio, los generadores ni las cintas." : "No funcionarán los generadores ni las cintas.";
        Monitor.Log($"{cause} {effect}", LogLevel.Warn);
        Game1.chatBox?.addMessage(cause, Color.Orange);
        Game1.chatBox?.addMessage(effect, Color.Orange);
    }

    private static bool BeforeDoor(string locationName)
    {
        if (locationName != Taller.Location || HasMod)
            return true;
        Game1.drawObjectDialogue("La puerta no se abre: el anfitrión de la partida necesita tener instalado LandauEngineer.");
        return false;
    }
}
