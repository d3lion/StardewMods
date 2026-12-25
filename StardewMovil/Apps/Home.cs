using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMovil.Apps;

public sealed record App(string Id, string Name, string Description, int Price, Color Color, Action<SpriteBatch, Rectangle> Icon, Action<PhoneMenu> Launch)
{
    private string Flag => $"{ModEntry.Id}_App_{this.Id}";
    public bool Owned => this.Price == 0 || Game1.player.mailReceived.Contains(this.Flag);

    public bool Buy()
    {
        if (this.Owned || Game1.player.Money < this.Price)
            return false;
        Game1.player.Money -= this.Price;
        Game1.player.mailReceived.Add(this.Flag);
        return true;
    }
}

public static class AppList
{
    public static readonly App[] All =
    {
        new("Tienda", "Tienda", "Compra apps nuevas.", 0, new Color(60, 120, 200), Art.Item("(O)434"), p => p.Open(StoreApp.Create())),
        new("Notas", "Notas", "Tu bloc de notas.", 0, new Color(200, 70, 50), Art.Item("(O)79"), OpenNotes),
        new("Calendario", "Calendario", "Cumpleaños, festivales y mercados de cada estación.", 500, new Color(214, 120, 40), Art.Calendar, p => p.Open(new CalendarScreen())),
        new("Horarios", "Horarios", "Qué tiendas abren hoy y quién atiende ahora.", 750, new Color(120, 90, 180), Art.Clock, p => p.Open(ShopHoursApp.Create())),
        new("Carpinteria", "Carpintería", "Precios y materiales de las obras de Robin.", 1000, new Color(150, 96, 52), Art.Item("(O)388"), p => p.Open(CarpenterApp.Create())),
        new("Iptv", "IPTV", "La tele de hoy en cualquier lugar: el tiempo, la pitonisa y más canales. Totalmente legal, según quien la vende.", 1250, new Color(52, 52, 60), Art.Item("(F)1466"), p => p.Open(IptvApp.Create())),
        new("Peces", "Peces", "Dónde, cuándo y con qué clima sale cada pez.", 1500, new Color(40, 130, 180), Art.Item("(O)145"), p => p.Open(FishApp.Create())),
        new("Minerales", "Minerales", "Origen, precio y donaciones al museo.", 1500, new Color(110, 80, 160), Art.Item("(O)66"), p => p.Open(MineralApp.Create())),
        new("Vecinos", "Vecinos", "Cumpleaños, amistad y regalos favoritos.", 1500, new Color(196, 72, 110), Art.Item("(O)458"), p => p.Open(VillagerApp.Create())),
    };

    private static void OpenNotes(PhoneMenu phone)
    {
        if (ModEntry.Notes != null)
        {
            ModEntry.Notes.Open();
            return;
        }
        phone.Open(new RowsScreen("Notas", s => Row.Paragraph("Para usar esta app instala el mod Bloc de Notas 1.1 o posterior.", s.TextWidth)));
    }
}

public sealed class HomeScreen : Screen
{
    private const int Columns = 3;
    private readonly List<(App App, Rectangle Bounds)> Tiles = new();

    public HomeScreen() => this.Title = "Móvil del Valle";

    public override void Refresh()
    {
        this.Tiles.Clear();
        int cell = this.Area.Width / Columns;
        int index = 0;
        foreach (App app in AppList.All.Where(a => a.Owned))
        {
            this.Tiles.Add((app, new Rectangle(this.Area.X + index % Columns * cell, this.Area.Y + 16 + index / Columns * 148, cell, 140)));
            index++;
        }
    }

    public override void Click(int x, int y)
    {
        App? app = this.Tiles.FirstOrDefault(t => t.Bounds.Contains(x, y)).App;
        if (app == null)
            return;
        Game1.playSound("smallSelect");
        app.Launch(this.Phone);
    }

    public override void Draw(SpriteBatch b, Point mouse)
    {
        foreach ((App app, Rectangle bounds) in this.Tiles)
        {
            var icon = new Rectangle(bounds.Center.X - 44, bounds.Y + 6, 88, 88);
            if (bounds.Contains(mouse))
                icon.Inflate(4, 4);
            Art.Rounded(b, icon, app.Color);
            icon.Inflate(-12, -12);
            app.Icon(b, icon);
            Art.Centered(b, app.Name, Game1.smallFont, new Rectangle(bounds.X, bounds.Y + 100, bounds.Width, 32), Theme.Ink);
        }
    }
}

public static class StoreApp
{
    public static RowsScreen Create() => new("Tienda de apps", screen => Build(screen));

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        foreach (App app in AppList.All.Where(a => a.Price > 0))
        {
            yield return new Row
            {
                Kind = RowKind.Item,
                Icon = app.Icon,
                Text = app.Name,
                Right = app.Owned ? "Comprada" : Text.Money(app.Price),
                RightColor = app.Owned ? Theme.Good : Game1.player.Money >= app.Price ? Theme.Ink : Theme.Bad,
                OnClick = () => screen.Phone.Open(Detail(app)),
            };
        }
    }

    private static RowsScreen Detail(App app) => new(app.Name, screen =>
    {
        var rows = new List<Row> { new() { Kind = RowKind.Item, Icon = app.Icon, Text = app.Name, Sub = Text.Money(app.Price) } };
        rows.AddRange(Row.Paragraph(app.Description, screen.TextWidth));
        if (app.Owned)
            rows.Add(new Row { Kind = RowKind.Button, Text = "Abrir", OnClick = () => app.Launch(screen.Phone) });
        else if (Game1.player.Money < app.Price)
            rows.Add(new Row { Kind = RowKind.Button, Text = "Te falta dinero" });
        else
            rows.Add(new Row
            {
                Kind = RowKind.Button,
                Text = $"Comprar por {Text.Money(app.Price)}",
                OnClick = () =>
                {
                    if (app.Buy())
                        Game1.playSound("purchase");
                    screen.Refresh();
                },
            });
        return rows;
    });
}
