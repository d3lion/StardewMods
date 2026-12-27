using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Characters;

namespace StardewSilbido;

public sealed class ModEntry : Mod
{
    public const string SoundId = "d3lion.StardewSilbido_Silbido";

    /// <summary>Lo que dura el silbido, en milisegundos. El caballo llega al terminar.</summary>
    private const int WhistleTime = 900;

    private ModConfig Config = new();
    private bool HasSound;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += (_, _) => this.LoadSound();
        helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
    }

    private void LoadSound()
    {
        try
        {
            using FileStream file = File.OpenRead(Path.Combine(this.Helper.DirectoryPath, "assets", "silbido.wav"));
            int category = Game1.audioEngine.GetCategoryIndex("Sound");
            Game1.soundBank.AddCue(new CueDefinition(SoundId, SoundEffect.FromStream(file), category));
            this.HasSound = true;
        }
        catch (Exception ex)
        {
            // Sin tarjeta de sonido o sin el archivo, el caballo viene igual.
            this.Monitor.Log($"No se ha podido cargar el silbido: {ex.Message}", LogLevel.Warn);
        }
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!this.Config.Silbar.JustPressed() || !CanWhistle(Game1.player))
            return;
        this.Helper.Input.SuppressActiveKeybinds(this.Config.Silbar);
        this.Whistle(Game1.player);
    }

    /// <summary>Si el jugador está libre: sin menús, chat, escenas ni festivales, y sin ir ya montado.</summary>
    private static bool CanWhistle(Farmer player)
    {
        return Context.CanPlayerMove && Game1.keyboardDispatcher.Subscriber == null
            && !Game1.eventUp && !Game1.isFestival() && !Game1.fadeToBlack
            && !player.isRidingHorse() && !player.UsingTool && player.freezePause <= 0
            && !player.swimming.Value && !player.bathingClothes.Value && !player.onBridge.Value;
    }

    private void Whistle(Farmer player)
    {
        if (GetProblem(player) is { } problem)
        {
            Game1.showRedMessage(problem);
            return;
        }

        player.Halt();
        player.faceDirection(Game1.down);
        player.FarmerSprite.animateOnce(new FarmerSprite.AnimationFrame[]
        {
            new(84, 150),
            new(85, WhistleTime - 300),
            new(84, 150),
        });
        player.freezePause = WhistleTime;
        if (this.HasSound)
            Game1.playSound(SoundId);

        if (!IsHorseBeside(player))
            DelayedAction.functionAfterDelay(() => CallHorse(player), WhistleTime);
    }

    private static void CallHorse(Farmer player)
    {
        if (!Context.IsWorldReady || Game1.eventUp || player.isRidingHorse())
            return;
        if (GetProblem(player) is { } problem)
            Game1.showRedMessage(problem);
        else
            // La misma petición que la flauta para caballos. La atiende el anfitrión, aunque no tenga el mod.
            player.team.requestHorseWarpEvent.Fire(player.UniqueMultiplayerID);
    }

    /// <summary>El motivo por el que el caballo no puede venir, o null si puede.</summary>
    private static string? GetProblem(Farmer player)
    {
        Utility.HorseWarpRestrictions found = Utility.GetHorseWarpRestrictionsForFarmer(player);
        if (found.HasFlag(Utility.HorseWarpRestrictions.NoOwnedHorse))
            return "Aún no tienes caballo. Construye un establo y móntalo una vez.";
        if (found.HasFlag(Utility.HorseWarpRestrictions.Indoors))
            return "Tu caballo solo puede venir al aire libre.";
        if (found.HasFlag(Utility.HorseWarpRestrictions.InUse))
            return "Alguien va montado en tu caballo.";
        if (found.HasFlag(Utility.HorseWarpRestrictions.NoRoom))
            return "Tu caballo no cabe aquí. Busca un sitio más despejado.";
        return null;
    }

    private static bool IsHorseBeside(Farmer player)
    {
        Point tile = player.TilePoint;
        return player.currentLocation.characters.OfType<Horse>().Any(horse => horse.getOwner() == player
            && Math.Abs(horse.TilePoint.X - tile.X) <= 1 && Math.Abs(horse.TilePoint.Y - tile.Y) <= 1);
    }
}
