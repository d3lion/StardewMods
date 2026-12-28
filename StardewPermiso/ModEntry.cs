using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Extensions;

namespace StardewPermiso;

/// <summary>Lo que pide un invitado al anfitrión, que es quien mueve a los vecinos.</summary>
public sealed class PushRequest
{
    public string Location { get; set; } = "";
    public string Name { get; set; } = "";
    public Point Tile { get; set; }
    public int Direction { get; set; }
}

public sealed class ModEntry : Mod
{
    private const string PushMessage = "Apartar";
    private static readonly string[] Lines = { "¡Uy, perdona!", "Pasa, pasa.", "¡Ya me aparto!", "¡Perdón, no te había visto!", "Claro, adelante." };

    private ModConfig Config = new();
    private readonly StepAside Movers = new();

    /// <summary>A quién puede atravesar este jugador, y hasta cuándo. Sirve si no hay hueco para apartarse.</summary>
    private readonly Dictionary<NPC, int> Passable = new();
    private int NextPush;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.Normalize();
        helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
        helper.Events.GameLoop.UpdateTicking += (_, _) => this.UpdatePassable();
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.Movers.Update(this.Config.Segundos * 60);
        helper.Events.GameLoop.DayEnding += (_, _) => this.Movers.ReturnAll();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.Movers.Clear();
            this.Passable.Clear();
        };
        helper.Events.Multiplayer.ModMessageReceived += this.OnMessage;
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        Farmer player = Game1.player;
        if (!this.Config.PedirPaso.JustPressed() || !CanAsk(player) || Game1.ticks < this.NextPush)
            return;
        this.Helper.Input.SuppressActiveKeybinds(this.Config.PedirPaso);
        this.Ask(player);
    }

    private void Ask(Farmer player)
    {
        this.NextPush = Game1.ticks + 30;
        if (FindBlocker(player) is not { } npc)
        {
            Game1.playSound("cancel");
            return;
        }

        this.Passable[npc] = Game1.ticks + this.Config.Segundos * 60;
        Answer(npc);
        if (Context.IsMainPlayer)
            this.Movers.Push(npc, player.FacingDirection);
        else
            this.Helper.Multiplayer.SendMessage(new PushRequest
            {
                Location = player.currentLocation.NameOrUniqueName,
                Name = npc.Name,
                Tile = npc.TilePoint,
                Direction = player.FacingDirection,
            }, PushMessage, new[] { this.ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    /// <summary>Si el jugador está libre: sin menús, chat, escenas ni festivales, y sin ir montado.</summary>
    private static bool CanAsk(Farmer player) =>
        Context.CanPlayerMove && Game1.keyboardDispatcher.Subscriber == null
        && !Game1.eventUp && !Game1.isFestival() && !Game1.fadeToBlack
        && !player.isRidingHorse() && !player.UsingTool;

    /// <summary>Quien estorba: primero delante, a una o dos casillas, y si no, el más cercano de alrededor.</summary>
    private static NPC? FindBlocker(Farmer player)
    {
        Point me = player.TilePoint, step = StepAside.Steps[player.FacingDirection];
        List<NPC> people = player.currentLocation.characters.Where(CanMove).ToList();
        return people.FirstOrDefault(npc => npc.TilePoint == me + step)
            ?? people.FirstOrDefault(npc => npc.TilePoint == me + step + step)
            ?? people.Where(npc => Math.Abs(npc.TilePoint.X - me.X) <= 1 && Math.Abs(npc.TilePoint.Y - me.Y) <= 1)
                .OrderBy(npc => Vector2.Distance(npc.Position, player.Position)).FirstOrDefault();
    }

    private static bool CanMove(NPC npc) => !npc.IsInvisible && !npc.EventActor && (npc.IsVillager || npc is Pet or Child);

    private static void Answer(NPC npc)
    {
        if (npc is Pet)
        {
            npc.doEmote(20);
            return;
        }
        Game1.playSound("dwop");
        npc.showTextAboveHead(npc.isSleeping.Value ? "Zzz..." : Game1.random.ChooseFrom(Lines), duration: 2000);
    }

    /// <summary>El juego borra esta marca al chocar con alguien, así que se repite antes de cada movimiento.</summary>
    private void UpdatePassable()
    {
        foreach ((NPC npc, int until) in this.Passable.ToArray())
        {
            // Sin dejar al jugador encerrado dentro de quien estaba atravesando.
            bool active = Game1.ticks < until || (npc.currentLocation == Game1.currentLocation && npc.GetBoundingBox().Intersects(Game1.player.GetBoundingBox()));
            npc.farmerPassesThrough = active;
            if (!active)
                this.Passable.Remove(npc);
        }
    }

    private void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsMainPlayer || e.FromModID != this.ModManifest.UniqueID || e.Type != PushMessage)
            return;
        PushRequest request = e.ReadAs<PushRequest>();
        NPC? npc = Game1.getLocationFromName(request.Location)?.characters
            .Where(npc => npc.Name == request.Name && CanMove(npc))
            .OrderBy(npc => Vector2.Distance(npc.Tile, request.Tile.ToVector2())).FirstOrDefault();
        if (npc != null && request.Direction is >= 0 and < 4)
            this.Movers.Push(npc, request.Direction);
    }
}
