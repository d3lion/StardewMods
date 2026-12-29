using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMovil.Apps;

/// <param name="Description">Para qué sirve, en una frase: se ve en la lista de la tienda.</param>
/// <param name="Features">Lo que se puede hacer con ella: se ve en su ficha.</param>
/// <param name="Color">Color de sus pantallas; oscuro, porque lleva texto blanco encima.</param>
public sealed record App(string Id, string Name, string Description, string[] Features, int Price, Color Color, Action<PhoneMenu> Launch)
{
    private string Flag => $"{ModEntry.Id}_App_{this.Id}";
    public bool Owned => this.Price == 0 || Game1.player.mailReceived.Contains(this.Flag);
    public Action<SpriteBatch, Rectangle> Icon => Art.App(Array.IndexOf(AppList.All, this));

    public bool Buy()
    {
        if (this.Owned || Game1.player.Money < this.Price)
            return false;
        Game1.player.Money -= this.Price;
        Game1.player.mailReceived.Add(this.Flag);
        return true;
    }

    public void Open(PhoneMenu phone)
    {
        Screen before = phone.Current;
        this.Launch(phone);
        if (phone.Current != before)
            phone.Current.Accent = this.Color;
    }
}

public static class AppList
{
    /// <summary>En el mismo orden que los iconos de arte/movil.py.</summary>
    public static readonly App[] All =
    {
        new("Tienda", "Tienda", "Compra apps nuevas para el móvil.", Array.Empty<string>(), 0, new Color(38, 92, 170), p => p.Open(StoreApp.Create())),
        new("Notas", "Notas", "Apunta lo que no quieras olvidar.", new[]
        {
            "Escribe listas, planes y recordatorios en varias páginas.",
            "Necesita el mod Bloc de Notas.",
        }, 0, new Color(172, 54, 46), OpenNotes),
        new("Calendario", "Calendario", "Cumpleaños, festivales y mercados, día a día.", new[]
        {
            "Consulta las cuatro estaciones, no solo la actual.",
            "Toca un día para ver qué se celebra.",
            "Prepara con tiempo el regalo de cada vecino.",
        }, 500, new Color(166, 88, 18), p => p.Open(new CalendarScreen())),
        new("Horarios", "Horarios", "Qué tiendas están abiertas ahora y a qué hora cierran.", new[]
        {
            "Mira quién atiende hoy y en qué turno, antes de darte el paseo.",
            "Descubre qué días suele cerrar cada tienda.",
            "Entérate de si hoy viene el carro ambulante.",
        }, 750, new Color(98, 70, 166), p => p.Open(ShopHoursApp.Create())),
        new("Carpinteria", "Carpintería", "Cuánto cuesta cada obra de Robin y qué te falta.", new[]
        {
            "Consulta el dinero, los materiales y los días de cada edificio.",
            "Compara con lo que llevas encima y lo que guardas en cofres.",
            "Apunta la lista de materiales en el Bloc de Notas.",
            "Es solo de consulta: las obras se encargan a Robin en persona.",
        }, 1000, new Color(62, 110, 48), p => p.Open(CarpenterApp.Create())),
        new("Iptv", "IPTV", "Los programas de la tele, estés donde estés.", new[]
        {
            "Mira el tiempo de mañana y tu suerte de hoy.",
            "Lunes y jueves, los consejos de Vivir de la tierra.",
            "Aprende las recetas de La Reina de la Salsa, como en la tele de casa.",
            "Totalmente legal, según quien la vende.",
        }, 1250, new Color(62, 68, 100), p => p.Open(IptvApp.Create())),
        new("Agricultura", "Agricultura", "Cultivos, flores, árboles y setas: cuándo y cómo crecen.", new[]
        {
            "Mira qué puedes plantar hoy y qué día estará listo.",
            "Descubre dónde se compra cada semilla y cuánto da.",
            "Aprende dónde crecen las plantas silvestres y las setas.",
            "Trae una guía de riego, abonos y aspersores.",
        }, 1500, new Color(122, 76, 40), p => p.Open(FarmingApp.Create())),
        new("Combate", "Combate", "Monstruos: dónde salen, cómo vencerlos y qué sueltan.", new[]
        {
            "Consulta la vida, el daño y la defensa de cada monstruo.",
            "Descubre qué objetos suelta y con qué probabilidad.",
            "Sigue los objetivos del Gremio de Aventureros y sus premios.",
            "Trae una guía de armas y consejos para bajar a las minas.",
        }, 1500, new Color(128, 40, 48), p => p.Open(CombatApp.Create())),
        new("Equipo", "Equipo", "Anillos, botas y amuletos: cuáles llevar a cada sitio.", new[]
        {
            "Descubre qué ponerte para la mina, el volcán, pescar o pelear.",
            "Mira qué hace cada pieza, con números, y cómo se consigue.",
            "Comprueba qué llevas puesto y qué tienes guardado.",
            "Trae una guía para combinar anillos y mejorar amuletos.",
        }, 1500, new Color(56, 82, 122), p => p.Open(EquipmentApp.Create())),
        new("Cocina", "Cocina", "Recetas y comidas: qué hacen y cuál comer en cada momento.", new[]
        {
            "Descubre la mejor comida para la mina, pescar, cultivar o pelear.",
            "Consulta ingredientes, efectos, vida y energía de cada plato.",
            "Mira cómo aprender cada receta y cuándo sale en la tele.",
            "Entérate de qué puedes cocinar ya con lo que tienes guardado.",
        }, 1500, new Color(30, 108, 84), p => p.Open(CookingApp.Create())),
        new("Peces", "Peces", "Dónde, a qué hora y con qué clima sale cada pez.", new[]
        {
            "Los que puedes pescar hoy salen los primeros.",
            "Mira su dificultad, su precio y si ya lo has pescado.",
            "Busca cualquier pez por su nombre.",
        }, 1500, new Color(18, 110, 136), p => p.Open(FishApp.Create())),
        new("Minerales", "Minerales", "Menas, lingotes, gemas y minerales: de dónde salen.", new[]
        {
            "Encuentra cobre, hierro, oro, iridio y carbón, y cómo fundirlos.",
            "Descubre en qué geodas o zonas de la mina aparece cada uno.",
            "Mira cuáles te faltan por donar al museo.",
            "Busca cualquier mineral por su nombre.",
        }, 1500, new Color(78, 62, 134), p => p.Open(MineralApp.Create())),
        new("Vecinos", "Vecinos", "Qué regalar a cada vecino y cuándo es su cumpleaños.", new[]
        {
            "Consulta qué le encanta, qué le gusta y qué odia.",
            "Mira vuestra amistad y los regalos de esta semana.",
            "Descubre dónde vive cada uno.",
        }, 1500, new Color(178, 56, 96), p => p.Open(VillagerApp.Create())),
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
    private const int ClockHeight = 124;
    private static readonly string[] Days = { "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado" };

    private readonly List<(App App, Rectangle Bounds)> Tiles = new();
    public bool ShowClock { get; private set; }
    private bool Compact;

    public override bool FullScreen => true;

    public override void Refresh()
    {
        this.Tiles.Clear();
        List<App> apps = AppList.All.Where(a => a.Owned).ToList();
        // En ventanas bajas no caben cinco filas: cuatro columnas y nombres más pequeños.
        this.Compact = apps.Count > 12 && this.Area.Height < 5 * 94;
        int columns = this.Compact ? 4 : 3;
        int cell = this.Area.Width / columns;
        // Con pocas apps, los iconos se ven más grandes.
        int rows = System.Math.Max(3, (apps.Count + columns - 1) / columns);
        // En ventanas bajas el reloj deja su sitio a las apps.
        this.ShowClock = this.Area.Height - ClockHeight >= rows * 120;
        int top = this.Area.Y + (this.ShowClock ? ClockHeight : 8);
        int height = Math.Min(156, (this.Area.Bottom - top) / rows);
        for (int i = 0; i < apps.Count; i++)
            this.Tiles.Add((apps[i], new Rectangle(this.Area.X + i % columns * cell, top + i / columns * height, cell, height)));
    }

    public override void Click(int x, int y)
    {
        App? app = this.Tiles.FirstOrDefault(t => t.Bounds.Contains(x, y)).App;
        if (app == null)
            return;
        Game1.playSound("smallSelect");
        app.Open(this.Phone);
    }

    public override void Draw(SpriteBatch b, Point mouse)
    {
        if (this.ShowClock)
        {
            Art.Label(b, Text.Clock(Game1.timeOfDay), Game1.dialogueFont, new Rectangle(this.Area.X, this.Area.Y + 16, this.Area.Width, 48));
            Art.Label(b, $"{Days[Game1.dayOfMonth % 7]}, {Game1.dayOfMonth} de {Text.SeasonName(Game1.season).ToLower()}", Game1.smallFont, new Rectangle(this.Area.X, this.Area.Y + 70, this.Area.Width, 34));
        }
        foreach ((App app, Rectangle bounds) in this.Tiles)
        {
            int size = bounds.Height >= 144 ? 96 : bounds.Height >= 118 ? 72 : 48;
            var icon = new Rectangle(bounds.Center.X - size / 2, bounds.Y + (bounds.Contains(mouse) ? 0 : 4), size, size);
            Art.Fill(b, new Rectangle(icon.X + 8, bounds.Y + size + 4, size - 16, 4), Color.Black * 0.3f);
            app.Icon(b, icon);
            Art.Label(b, app.Name, Game1.smallFont, new Rectangle(bounds.X, bounds.Y + size + 12, bounds.Width, this.Compact ? 26 : 32), this.Compact ? 0.78f : 1f);
        }
    }
}

public static class StoreApp
{
    public static RowsScreen Create() => new("Tienda de apps", Build);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        App[] apps = AppList.All.Where(a => a.Id != "Tienda").ToArray();
        foreach (App app in apps.Where(a => !a.Owned))
            yield return ToRow(screen, app);
        yield return Row.Header("En tu móvil");
        foreach (App app in apps.Where(a => a.Owned))
            yield return ToRow(screen, app);
    }

    private static Row ToRow(RowsScreen screen, App app) => new()
    {
        Kind = RowKind.Card,
        Icon = app.Icon,
        Text = app.Name,
        Color = app.Color,
        Right = PriceOf(app),
        RightColor = PriceColor(app),
        Lines = Row.CardLines(app.Description, screen.TextWidth),
        OnClick = () => screen.Phone.Open(new RowsScreen(app.Name, s => Detail(s, app)) { Accent = app.Color }),
    };

    private static string PriceOf(App app) => app.Price == 0 ? "Gratis" : app.Owned ? "Comprada" : Text.Money(app.Price);

    private static Color PriceColor(App app) => app.Owned ? Theme.Good : Game1.player.Money >= app.Price ? Theme.Ink : Theme.Bad;

    private static IEnumerable<Row> Detail(RowsScreen screen, App app)
    {
        yield return new Row
        {
            Kind = RowKind.Card, Icon = app.Icon, Text = app.Name,
            Right = PriceOf(app), RightColor = PriceColor(app),
            Lines = Row.CardLines(app.Description, screen.TextWidth),
        };
        if (app.Owned)
            yield return new Row { Kind = RowKind.Button, Text = "Abrir", OnClick = () => app.Open(screen.Phone) };
        else if (Game1.player.Money < app.Price)
            yield return new Row { Kind = RowKind.Button, Text = $"Te faltan {Text.Money(app.Price - Game1.player.Money)}" };
        else
            yield return new Row
            {
                Kind = RowKind.Button,
                Text = $"Comprar por {Text.Money(app.Price)}",
                OnClick = () =>
                {
                    if (app.Buy())
                        Game1.playSound("purchase");
                    screen.Refresh();
                },
            };
        yield return Row.Header("Para qué sirve");
        foreach (Row row in app.Features.SelectMany(f => Row.Bullet(f, screen.TextWidth)))
            yield return row;
    }
}