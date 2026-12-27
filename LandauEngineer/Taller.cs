using System;
using System.Collections.Generic;
using System.Linq;
using LandauEngineer.Energia;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Characters;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Shops;
using xTile;
using xTile.Dimensions;
using xTile.Layers;
using xTile.Tiles;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace LandauEngineer;

/// <summary>Textos y rutina de Elio, editables en assets/elio.json.</summary>
public sealed class ElioData
{
    public Dictionary<string, string> Dialogos { get; set; } = new();
    public Dictionary<string, string> Horarios { get; set; } = new();
    public string Gustos { get; set; } = "";
    public string Carta { get; set; } = "";
    public string CartaEnergia { get; set; } = "";
    public Quest Encargo { get; set; } = new();
    public List<string> Mostrador { get; set; } = new();
    public string MostradorSinCobre { get; set; } = "";
    public string Cerrado { get; set; } = "";
    public Dictionary<string, string> Objetos { get; set; } = new();

    public sealed class Quest
    {
        public string Titulo { get; set; } = "";
        public string Texto { get; set; } = "";
        public string Objetivo { get; set; } = "";
        public string Respuesta { get; set; } = "";
    }
}

/// <summary>La tienda de electrónica de la montaña, su dueño y el encargo que da acceso al móvil.</summary>
public sealed class Taller
{
    public const string Location = ModEntry.Id + "_Taller";
    public const string Elio = ModEntry.Id + "_Elio";
    public const string ShopId = ModEntry.Id + "_Electronica";
    public const string QuestId = ModEntry.Id + "_Cobre";
    public const string LetterId = ModEntry.Id + "_CartaElio";
    /// <summary>Marca que deja el encargo al completarse: Elio ya vende el móvil.</summary>
    public const string ReadyFlag = ModEntry.Id + "_MovilListo";
    private const string FacadeSheet = "d3lionElectro";
    private const int PhonePrice = 2000;

    /// <summary>Casilla superior izquierda de la fachada en el mapa de la montaña.</summary>
    private static readonly Point Origin = new(42, 26);
    private static readonly Point Door = new(43, 32);
    private static readonly Point Counter = new(4, 6);
    /// <summary>Terreno que ocupa la tienda, con una franja libre delante de la puerta.</summary>
    private static readonly Rectangle Plot = new(42, 28, 6, 7);

    private readonly IModHelper Helper;
    private readonly ElioData Data;

    public Taller(IModHelper helper)
    {
        this.Helper = helper;
        this.Data = helper.ModContent.Load<ElioData>("assets/elio.json");
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.DayStarted += (_, _) => { this.ClearPlot(); this.OfferQuest(); };
        GameLocation.RegisterTileAction(ModEntry.Id + "_Mostrador", this.OnCounter);
        GameLocation.RegisterTileAction(ModEntry.Id + "_Mirar", this.OnLook);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        IAssetName name = e.NameWithoutLocale;
        if (name.IsEquivalentTo("Maps/" + Location))
            e.LoadFromModFile<Map>("assets/taller.tmx", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo("Characters/" + Elio))
            e.LoadFromModFile<Texture2D>("assets/elio.png", AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Portraits/" + Elio))
            e.LoadFromModFile<Texture2D>("assets/elio_retrato.png", AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Maps/winter_" + FacadeSheet))
            e.LoadFromModFile<Texture2D>("assets/fachada_invierno.png", AssetLoadPriority.Low);
        else if (new[] { "spring", "summer", "fall" }.Any(season => name.IsEquivalentTo($"Maps/{season}_{FacadeSheet}")))
            e.LoadFromModFile<Texture2D>("assets/fachada_primavera.png", AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Characters/Dialogue/" + Elio))
            e.LoadFrom(() => new Dictionary<string, string>(this.Data.Dialogos), AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Characters/schedules/" + Elio))
            e.LoadFrom(() => this.Data.Horarios.ToDictionary(p => p.Key, p => p.Value.Replace("{T}", Location)), AssetLoadPriority.Low);
        else if (name.IsEquivalentTo("Maps/Mountain"))
            e.Edit(asset => BuildFacade(asset.AsMap().Data));
        else if (name.IsEquivalentTo("Data/Locations"))
            e.Edit(asset => asset.AsDictionary<string, LocationData>().Data[Location] = new LocationData
            {
                DisplayName = "Electrónica de Elio",
                DefaultArrivalTile = new Point(4, 12),
                CreateOnLoad = new CreateLocationData { MapPath = "Maps/" + Location },
            });
        else if (name.IsEquivalentTo("Data/Characters"))
            e.Edit(asset => asset.AsDictionary<string, CharacterData>().Data[Elio] = CreateElio());
        else if (name.IsEquivalentTo("Data/NPCGiftTastes"))
            e.Edit(asset => asset.AsDictionary<string, string>().Data[Elio] = this.Data.Gustos);
        else if (name.IsEquivalentTo("Data/Shops"))
            e.Edit(asset => asset.AsDictionary<string, ShopData>().Data[ShopId] = this.CreateShop());
        else if (name.IsEquivalentTo("Data/Quests"))
        {
            ElioData.Quest q = this.Data.Encargo;
            e.Edit(asset => asset.AsDictionary<string, string>().Data[QuestId] =
                $"ItemDelivery/{q.Titulo}/{q.Texto}/{q.Objetivo}/{Elio} (O)334 3/-1/0/-1/false/{q.Respuesta}#$action AddMail Current {ReadyFlag} received");
        }
        else if (name.IsEquivalentTo("Data/mail"))
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[LetterId] = $"{this.Data.Carta}%item quest {QuestId} %%[#]Un taller nuevo en la montaña";
                data[Factory.LetterId] = $"{this.Data.CartaEnergia}%item id (O){Factory.BeltId} 10 %%[#]Energía para la granja";
            });
    }

    /*** Datos ***/
    private static CharacterData CreateElio() => new()
    {
        DisplayName = "Elio",
        BirthSeason = Season.Fall,
        BirthDay = 8,
        HomeRegion = "Town",
        Gender = Gender.Male,
        Age = NpcAge.Adult,
        Manner = NpcManner.Neutral,
        SocialAnxiety = NpcSocialAnxiety.Shy,
        Optimism = NpcOptimism.Negative,
        // El romance llegará con sus escenas; hasta entonces es solo amistad.
        CanBeRomanced = false,
        PerfectionScore = false,
        IntroductionsQuest = false,
        ItemDeliveryQuests = "FALSE",
        CanVisitIsland = "FALSE",
        WinterStarParticipant = "FALSE",
        FlowerDanceCanDance = false,
        Home = new() { new CharacterHomeData { Id = "Default", Location = Location, Tile = new Point(12, 6), Direction = "down" } },
        HiddenProfileEmoteStartFrame = 0,
        HiddenProfileEmoteFrameCount = 1,
    };

    private ShopData CreateShop()
    {
        ShopItemData Item(string id, int price, int stock = -1, string? condition = null) => new()
        {
            Id = id, ItemId = id, Price = price, AvailableStock = stock, Condition = condition,
        };
        string noPhone = $"!PLAYER_HAS_MAIL Current {ModEntry.PhoneFlag} Received";
        var shop = new ShopData
        {
            Owners = new()
            {
                new ShopOwnerData
                {
                    Id = "Elio",
                    Name = Elio,
                    Dialogues = new()
                    {
                        new ShopDialogueData { Id = "SinCobre", Condition = $"{noPhone}, !PLAYER_HAS_MAIL Current {ReadyFlag} Received", Dialogue = this.Data.MostradorSinCobre },
                        new ShopDialogueData { Id = "Normal", RandomDialogue = this.Data.Mostrador },
                    },
                },
            },
            Items = new()
            {
                Item("(O)" + ModEntry.PhoneItem, PhonePrice, 1, $"{noPhone}, PLAYER_HAS_MAIL Current {ReadyFlag} Received"),
                Item("(O)338", 250),
                Item("(O)787", 2500, 1),
                Item("(F)1466", 750),
                Item("(F)1468", 4500),
                Item("(F)1680", 1000),
            },
        };
        shop.Items.AddRange(Factory.ShopItems());
        return shop;
    }

    /*** Fachada ***/
    private static void BuildFacade(Map map)
    {
        var sheet = new TileSheet("z_" + FacadeSheet, map, "Maps/spring_" + FacadeSheet, new Size(12, 7), new Size(16, 16));
        map.AddTileSheet(sheet);
        Layer buildings = map.GetLayer("Buildings"), front = map.GetLayer("Front");
        var day = new List<string>();
        var night = new List<string>();
        for (int y = 0; y < 7; y++)
        {
            // Las tres filas del tejado quedan por delante: se puede pasar por detrás del edificio.
            Layer layer = y < 3 ? front : buildings;
            for (int x = 0; x < 6; x++)
            {
                int tileX = Origin.X + x, tileY = Origin.Y + y, index = y * 12 + x;
                layer.Tiles[tileX, tileY] = new StaticTile(layer, sheet, BlendMode.Alpha, index);
                day.Add($"{layer.Id} {tileX} {tileY} {index}");
                night.Add($"{layer.Id} {tileX} {tileY} {index + 6}");
            }
        }
        buildings.Tiles[Door.X, Door.Y].Properties["Action"] = $"LockedDoorWarp 4 12 {Location} 900 1900";
        // Los árboles y arbustos que el juego plantaría en el solar.
        Layer paths = map.GetLayer("Paths");
        for (int x = Plot.Left; x < Plot.Right; x++)
            for (int y = Plot.Top; y < Plot.Bottom; y++)
                paths.Tiles[x, y] = null;

        Append(map, "DayTiles", string.Join(" ", day));
        Append(map, "NightTiles", string.Join(" ", night));
        Append(map, "Light", "45 32 4");
    }

    private static void Append(Map map, string property, string value) =>
        map.Properties[property] = map.Properties.TryGetValue(property, out var old) && !string.IsNullOrWhiteSpace(old) ? $"{old} {value}" : value;

    /// <summary>En partidas ya empezadas puede haber vegetación u objetos donde ahora está la tienda.</summary>
    private void ClearPlot()
    {
        if (!Context.IsMainPlayer || Game1.getLocationFromName("Mountain") is not { } mountain)
            return;
        foreach (Vector2 tile in mountain.terrainFeatures.Keys.Where(t => Plot.Contains((int)t.X, (int)t.Y)).ToList())
            mountain.terrainFeatures.Remove(tile);
        mountain.largeTerrainFeatures.RemoveWhere(feature => Plot.Contains((int)feature.Tile.X, (int)feature.Tile.Y));
        // Los objetos pueden ser cofres del jugador: se apartan, nunca se borran.
        foreach (Vector2 tile in mountain.objects.Keys.Where(t => Plot.Contains((int)t.X, (int)t.Y)).ToList())
        {
            Vector2? free = FreeTile(mountain);
            if (free == null)
                continue;
            StardewValley.Object item = mountain.objects[tile];
            mountain.objects.Remove(tile);
            item.TileLocation = free.Value;
            mountain.objects.Add(free.Value, item);
        }
    }

    private static Vector2? FreeTile(GameLocation location)
    {
        for (int y = Plot.Bottom; y < Plot.Bottom + 3; y++)
            for (int x = Plot.Left - 6; x < Plot.Right; x++)
                if (location.CanItemBePlacedHere(new Vector2(x, y)))
                    return new Vector2(x, y);
        return null;
    }

    /*** Encargo ***/
    private void OfferQuest()
    {
        Farmer player = Game1.player;
        if (ModEntry.HasPhone && !player.hasOrWillReceiveMail(Factory.LetterId))
            player.mailbox.Add(Factory.LetterId);
        if (ModEntry.HasPhone || player.mailReceived.Contains(ReadyFlag))
            return;
        if (!player.hasOrWillReceiveMail(LetterId))
        {
            if (Game1.stats.DaysPlayed >= 2)
                player.mailbox.Add(LetterId);
        }
        else if (player.mailReceived.Contains(LetterId) && !player.hasQuest(QuestId))
            player.addQuest(QuestId);      // cerró la carta sin aceptarlo
    }

    /*** Interacciones ***/
    private bool OnCounter(GameLocation location, string[] args, Farmer who, Point tile)
    {
        NPC? elio = location.getCharacterFromName(Elio);
        if (elio == null || Math.Abs(elio.TilePoint.X - Counter.X) > 1 || elio.TilePoint.Y != Counter.Y)
        {
            Game1.drawObjectDialogue(this.Data.Cerrado);
            return true;
        }
        elio.faceDirection(2);
        return Utility.TryOpenShopMenu(ShopId, Elio);
    }

    private bool OnLook(GameLocation location, string[] args, Farmer who, Point tile)
    {
        if (args.Length > 1 && this.Data.Objetos.TryGetValue(args[1], out string? text))
            Game1.drawObjectDialogue(text);
        return true;
    }
}
