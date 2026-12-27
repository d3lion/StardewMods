using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData;
using StardewValley.Tools;

namespace LandauEngineer.Apps;

public enum MonsterZone { Mines, Skull, Dangerous, Volcano, Farm, Other }

/// <summary>Lo que el juego tiene en su código y no en sus datos: dónde sale cada monstruo, cómo se dibuja y cómo vencerlo.</summary>
public sealed record MonsterGuide(MonsterZone Zone, string Place, string Tip, int Width = 16, int Height = 24)
{
    /// <summary>Nombre propio, para los pocos que el juego deja sin traducir.</summary>
    public string? Name { get; init; }
    public string? Texture { get; init; }
    /// <summary>Dibujo de la hoja que mejor lo muestra, si no es el primero.</summary>
    public Point Frame { get; init; }
    /// <summary>Hace daño, pero no se puede derrotar.</summary>
    public bool Trap { get; init; }
    /// <summary>Las babas están dibujadas en gris y el juego les pone el color.</summary>
    public Color? Tint { get; init; }
    public (string Id, double Chance)[] Extra { get; init; } = Array.Empty<(string, double)>();
}

public sealed record MonsterInfo(string Id, string Name, int Health, int Damage, int Defense, int Experience, bool Flies, List<(string Id, double Chance)> Drops, MonsterGuide Guide)
{
    public int Killed => Game1.stats.getMonstersKilled(this.Id);
}

public static class MonsterData
{
    private static List<MonsterInfo>? Cache;

    // En los datos, pero no se pelean: animales, proyectiles y restos sin usar.
    private static readonly HashSet<string> Skipped = new() { "Fireball", "Crow", "Frog", "Cat", "Shadow Guy", "Skeleton Warrior" };

    private const string Slime = "Salta para embestirte: apártate cuando se encoja y golpéala al caer.";

    private static readonly Dictionary<string, MonsterGuide> Guides = new()
    {
        ["Green Slime"] = new(MonsterZone.Mines, "Minas, pisos 1 a 29. También en el Bosque secreto.", Slime) { Tint = new Color(90, 210, 70) },
        ["Bug"] = new(MonsterZone.Mines, "Minas, pisos 1 a 29, y Caverna Calavera.", "Va y viene en línea recta: espérala a un lado. Los blindados de la Caverna Calavera solo se dañan con un arma encantada contra bichos.", 16, 16),
        ["Duggy"] = new(MonsterZone.Mines, "Minas, pisos 6 a 29, donde hay tierra.", "Sale del suelo bajo tus pies. Quédate en la piedra y golpéalo cuando asome.") { Frame = new Point(0, 1) },
        ["Rock Crab"] = new(MonsterZone.Mines, "Minas, pisos 1 a 29.", "Parece una piedra. Rompe su caparazón con el pico o con una bomba."),
        ["Grub"] = new(MonsterZone.Mines, "Minas, pisos 15 a 29.", "Acaba con ella pronto: si escapa, se envuelve y sale una mosca."),
        ["Fly"] = new(MonsterZone.Mines, "Minas, pisos 15 a 29.", "Vuela rápido hacia ti. Mejor un arma veloz."),
        ["Bat"] = new(MonsterZone.Mines, "Minas, pisos 31 a 39.", "Ataca y se aleja: golpéalo cuando vuelva."),
        ["Stone Golem"] = new(MonsterZone.Mines, "Minas, pisos 31 a 39.", "Está quieto como una roca hasta que te acercas. Es lento."),
        ["Dust Spirit"] = new(MonsterZone.Mines, "Minas, pisos 40 a 79.", "Débil, pero viene en grupo. Es una de las mejores formas de reunir carbón."),
        ["Frost Jelly"] = new(MonsterZone.Mines, "Minas, pisos 40 a 79.", Slime) { Texture = "Green Slime", Tint = new Color(90, 170, 255) },
        ["Frost Bat"] = new(MonsterZone.Mines, "Minas, pisos 40 a 79.", "Ataca y se aleja: golpéalo cuando vuelva."),
        ["Ghost"] = new(MonsterZone.Mines, "Minas, pisos 51 a 79.", "Atraviesa las paredes y sale despedido con cada golpe. Pega y espera."),
        ["Skeleton"] = new(MonsterZone.Mines, "Minas, pisos 70 a 79.", "Lanza huesos de lejos. Acércate en diagonal y no le des respiro.", 16, 32) { Extra = new[] { ("(W)5", 0.04) } },
        ["Sludge"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119, y Caverna Calavera.", Slime) { Texture = "Green Slime", Tint = new Color(235, 70, 60) },
        ["Lava Bat"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119.", "Ataca y se aleja: golpéalo cuando vuelva."),
        ["Lava Crab"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119.", "Parece una piedra. Rompe su caparazón con el pico o con una bomba."),
        ["Metal Head"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119.", "Tiene mucha defensa: usa tu arma más fuerte. Cada 100 derrotados suelta un casco.", 16, 16),
        ["Shadow Brute"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119.", "Te persigue sin parar y pega fuerte. Bloquea con la espada y contraataca.", 16, 32),
        ["Shadow Shaman"] = new(MonsterZone.Mines, "Minas, pisos 80 a 119.", "Lanza maldiciones que te quitan defensa y cura a otros. Ve primero a por él."),
        ["Squid Kid"] = new(MonsterZone.Mines, "Minas, pisos 90 a 119.", "Dispara bolas de fuego, pero cae de un golpe. Acércate esquivando.", 16, 16),

        ["Big Slime"] = new(MonsterZone.Skull, "Caverna Calavera y pisos de las minas infestados de babas.", "Al derrotarla puede dividirse en babas pequeñas.", 32, 32) { Tint = new Color(150, 120, 240) },
        ["Mummy"] = new(MonsterZone.Skull, "Caverna Calavera.", "Al caer se levanta de nuevo. Remátala en el suelo con una bomba, o usa un arma con el encantamiento Cruzado.", 16, 32),
        ["Serpent"] = new(MonsterZone.Skull, "Caverna Calavera.", "Vuela rápido y atraviesa las paredes. Espera quieto y golpea cuando llegue.", 32, 32),
        ["Carbon Ghost"] = new(MonsterZone.Skull, "Caverna Calavera, en los pisos con momias.", "Atraviesa las paredes y sale despedido con cada golpe. Pega y espera."),
        ["Pepper Rex"] = new(MonsterZone.Skull, "Caverna Calavera, en los pisos prehistóricos.", "Echa fuego hacia donde mira. Rodéalo y ataca por la espalda.", 32, 32) { Extra = new[] { ("(O)107", 0.1), ("(O)580", 0.3), ("(O)583", 0.3), ("(O)584", 0.3) } },
        ["Iridium Crab"] = new(MonsterZone.Skull, "Caverna Calavera, a partir del piso 26.", "Parece una piedra. Rompe su caparazón con el pico o con una bomba."),
        ["Iridium Bat"] = new(MonsterZone.Skull, "Caverna Calavera, a partir del piso 51.", "Aguanta mucho y pega fuerte, pero es una gran fuente de iridio."),

        ["Blue Squid"] = new(MonsterZone.Dangerous, "Minas peligrosas, en los primeros pisos.", "Flota y dispara. Acércate entre disparo y disparo.", 24, 24),
        ["Spider"] = new(MonsterZone.Dangerous, "Minas peligrosas, pisos 50 a 69.", "Salta de un lado a otro: golpéala justo cuando aterriza.", 32, 32),
        ["Putrid Ghost"] = new(MonsterZone.Dangerous, "Minas peligrosas, pisos 51 a 79.", "Te da náuseas y no podrás comer. El jengibre las quita."),
        ["Skeleton Mage"] = new(MonsterZone.Dangerous, "Minas peligrosas, pisos 70 a 79.", "Lanza hechizos de hielo. No te quedes en su línea de tiro.", 16, 32),
        ["Shadow Sniper"] = new(MonsterZone.Dangerous, "Minas peligrosas, pisos 80 a 119.", "Dispara desde muy lejos. Ponte tras un muro y acércate.", 32, 32),
        ["Royal Serpent"] = new(MonsterZone.Dangerous, "Caverna Calavera en modo peligroso.", "Cuanto más larga, más aguanta: golpea la cabeza.", 32, 32),

        ["Tiger Slime"] = new(MonsterZone.Volcano, "Selva y volcán de la Isla Jengibre.", Slime),
        ["Magma Sprite"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Vuela y te embiste. Golpéalo cuando se acerque.", 16, 16),
        ["Magma Sparker"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Vuela y te embiste. Golpéalo cuando se acerque.", 16, 16),
        ["Magma Duggy"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre, donde hay tierra.", "Sale del suelo bajo tus pies. Quédate en la piedra y golpéalo cuando asome.") { Frame = new Point(0, 1) },
        ["Hot Head"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Cuando le queda poca vida se enciende y explota: aléjate.", 16, 16),
        ["Lava Lurk"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre, dentro de la lava.", "Asoma, dispara y se esconde. Golpéalo desde la orilla o usa el tirachinas.", 16, 16) { Frame = new Point(1, 1) },
        ["False Magma Cap"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Parece una seta magmática. Acércate con el arma lista."),
        ["Dwarvish Sentry"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Flota despacio hacia ti y aguanta mucho.", 16, 16),
        ["Spiker"] = new(MonsterZone.Volcano, "Volcán de la Isla Jengibre.", "Es una trampa: sale disparada en línea recta cuando pasas por delante. No se puede destruir: esquívala.", 16, 16) { Trap = true },

        ["Wilderness Golem"] = new(MonsterZone.Farm, "La granja salvaje, de noche.", "Se vuelve más fuerte cuanto mayor es tu nivel de combate."),
        ["Iridium Golem"] = new(MonsterZone.Farm, "La granja salvaje, de noche, con nivel alto de combate.", "Se vuelve más fuerte cuanto mayor es tu nivel de combate.") { Name = "Gólem de iridio", Extra = new[] { ("(O)386", 0.5) } },
        ["Truffle Crab"] = new(MonsterZone.Farm, "Tu granja: a veces, un cerdo lo desentierra en lugar de una trufa.", "Parece una trufa hasta que te acercas.") { Name = "Cangrejo de trufa" },
    };

    public static readonly (MonsterZone Zone, string Title)[] Zones =
    {
        (MonsterZone.Mines, "Minas"), (MonsterZone.Skull, "Caverna Calavera"), (MonsterZone.Volcano, "Isla Jengibre"),
        (MonsterZone.Dangerous, "Minas peligrosas"), (MonsterZone.Farm, "Granja"), (MonsterZone.Other, "Otros"),
    };

    public static void Clear() => Cache = null;

    public static List<MonsterInfo> All => Cache ??= Build();

    public static MonsterInfo? Find(string id) => All.FirstOrDefault(m => m.Id == id);

    private static List<MonsterInfo> Build()
    {
        var list = new List<MonsterInfo>();
        foreach ((string id, string raw) in DataLoader.Monsters(Game1.content))
        {
            string[] f = raw.Split('/');
            if (Skipped.Contains(id) || f.Length < 15)
                continue;
            MonsterGuide guide = Guides.GetValueOrDefault(id) ?? new(MonsterZone.Other, "", "");
            list.Add(new MonsterInfo(id, guide.Name ?? f[14], Number(f[0]), Number(f[1]), Number(f[7]), Number(f[13]), f[4] == "true", guide.Trap ? new() : Drops(f[6], guide.Extra), guide));
        }
        // Dentro de cada zona, en el orden en que te los encuentras.
        List<string> order = Guides.Keys.ToList();
        return list.OrderBy(m => order.IndexOf(m.Id) is var i && i < 0 ? int.MaxValue : i).ToList();
    }

    private static int Number(string text) => int.TryParse(text, out int n) ? n : 0;

    /// <summary>Une las repeticiones de un mismo objeto en una sola probabilidad: la de que caiga al menos uno.</summary>
    private static List<(string, double)> Drops(string raw, (string Id, double Chance)[] extra)
    {
        var none = new Dictionary<string, double>();
        void Add(string id, double chance) => none[id] = none.GetValueOrDefault(id, 1) * (1 - Math.Min(1, chance));
        string[] f = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i + 1 < f.Length; i += 2)
        {
            // Los números negativos son restos sueltos: 4 es carbón y 6, mena de oro.
            string? id = f[i] switch { "-4" => "(O)382", "-6" => "(O)384", _ => ItemRegistry.QualifyItemId(f[i]) };
            if (id != null && ItemRegistry.Exists(id) && double.TryParse(f[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double chance) && chance > 0.00001)
                Add(id, chance);
        }
        foreach ((string id, double chance) in extra)
            Add(id, chance);
        return none.Select(p => (p.Key, 1 - p.Value)).OrderByDescending(p => p.Item2).ToList();
    }

    public static string ChanceText(double chance) => chance >= 0.995 ? "Siempre" : chance < 0.01 ? "Muy raro" : $"{chance * 100:0} %";

    public static Action<SpriteBatch, Rectangle>? Portrait(MonsterInfo monster)
    {
        string path = "Characters\\Monsters\\" + (monster.Guide.Texture ?? monster.Id);
        if (!Game1.content.DoesAssetExist<Texture2D>(path))
            return null;
        return (b, area) =>
        {
            var source = new Rectangle(monster.Guide.Frame.X * monster.Guide.Width, monster.Guide.Frame.Y * monster.Guide.Height, monster.Guide.Width, monster.Guide.Height);
            float scale = Math.Min((float)area.Width / source.Width, (float)area.Height / source.Height);
            // A escala entera los píxeles quedan iguales.
            scale = scale >= 1 ? MathF.Floor(scale) : scale;
            int w = (int)(source.Width * scale), h = (int)(source.Height * scale);
            b.Draw(Game1.content.Load<Texture2D>(path), new Rectangle(area.Center.X - w / 2, area.Center.Y - h / 2, w, h), source, monster.Guide.Tint ?? Color.White);
        };
    }
}

public static class CombatApp
{
    public static RowsScreen Create() => new("Combate", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        List<MonsterInfo> found = MonsterData.All.Where(m => screen.Matches(m.Name)).ToList();
        if (screen.Query.Trim().Length == 0)
        {
            yield return Link(screen, "Objetivos del gremio", "Cuántos llevas y qué te dan", "(W)4", Goals);
            yield return Link(screen, "Guía de combate", "Lo básico para volver vivo", "(O)773", Guide);
        }
        else if (found.Count == 0)
            yield return Row.Header("Sin resultados");
        foreach ((MonsterZone zone, string title) in MonsterData.Zones)
        {
            List<MonsterInfo> here = found.Where(m => m.Guide.Zone == zone).ToList();
            if (here.Count == 0)
                continue;
            yield return Row.Header($"{title} ({here.Count})");
            foreach (MonsterInfo monster in here)
                yield return ToRow(screen, monster);
        }
    }

    private static Row Link(RowsScreen screen, string title, string sub, string icon, Func<RowsScreen, IEnumerable<Row>> build) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item(icon), Text = title, Sub = sub, OnClick = () => screen.Phone.Open(new RowsScreen(title, build)),
    };

    public static Row ToRow(RowsScreen screen, MonsterInfo monster, string? right = null) => new()
    {
        Kind = RowKind.Item,
        Icon = MonsterData.Portrait(monster),
        Text = monster.Name,
        Sub = monster.Guide.Trap ? $"Trampa, daño {monster.Damage}" : $"Vida {monster.Health}, daño {monster.Damage}",
        Right = right ?? (monster.Killed > 0 ? $"x{monster.Killed}" : null),
        OnClick = () => screen.Phone.Open(new RowsScreen(monster.Name, s => Details(s, monster))),
    };

    private static Row Fact(string text, string right, string? sub = null) => new() { Kind = RowKind.Item, Text = text, Sub = sub, Right = right };

    private static IEnumerable<Row> Details(RowsScreen screen, MonsterInfo monster)
    {
        if (MonsterData.Portrait(monster) is { } portrait)
            yield return new Row { Kind = RowKind.Picture, PictureHeight = 144, Icon = (b, r) => portrait(b, new Rectangle(r.X, r.Y + 8, r.Width, 132)) };
        if (!monster.Guide.Trap)
            yield return Fact("Derrotados", $"{monster.Killed}");

        if (monster.Guide.Place.Length > 0)
        {
            yield return Row.Header("Dónde sale");
            foreach (Row row in Row.Paragraph(monster.Guide.Place, screen.TextWidth))
                yield return row;
        }
        if (monster.Guide.Tip.Length > 0)
        {
            yield return Row.Header("Cómo vencerlo");
            foreach (Row row in Row.Paragraph(monster.Guide.Tip, screen.TextWidth))
                yield return row;
        }

        yield return Row.Header("Sus datos");
        if (monster.Guide.Trap)
        {
            yield return Fact("Daño", $"{monster.Damage}");
            yield break;
        }
        MeleeWeapon? weapon = Game1.player.Items.OfType<MeleeWeapon>().Where(w => !w.isScythe()).OrderByDescending(w => w.minDamage.Value + w.maxDamage.Value).FirstOrDefault();
        string? hits = null;
        if (weapon != null)
        {
            double average = Math.Max(1, (weapon.minDamage.Value + weapon.maxDamage.Value) / 2.0 - monster.Defense);
            int count = (int)Math.Ceiling(monster.Health / average);
            hits = count == 1 ? "Con tu arma, 1 golpe" : $"Con tu arma, unos {count} golpes";
        }
        yield return Fact("Vida", $"{monster.Health}", hits);
        int defense = Game1.player.buffs.Defense;
        yield return Fact("Daño", $"{monster.Damage}", defense > 0 ? $"Con tu defensa, unos {Math.Max(1, monster.Damage - defense)}" : null);
        yield return Fact("Defensa", $"{monster.Defense}");
        yield return Fact("Experiencia", $"{monster.Experience}");
        yield return Fact("Vuela", monster.Flies ? "Sí" : "No");

        if (monster.Drops.Count > 0)
        {
            yield return Row.Header("Qué suelta");
            foreach ((string id, double chance) in monster.Drops)
                yield return new Row { Kind = RowKind.Item, Icon = Art.Item(id), Text = ItemRegistry.GetDataOrErrorItem(id).DisplayName, Right = MonsterData.ChanceText(chance) };
        }

        foreach (MonsterSlayerQuestData goal in DataLoader.MonsterSlayerQuests(Game1.content).Values.Where(g => g.Targets?.Contains(monster.Id) == true))
        {
            yield return Row.Header("Objetivo del gremio");
            yield return GoalRow(screen, goal);
        }
    }

    private static IEnumerable<Row> Goals(RowsScreen screen)
    {
        foreach (Row row in Row.Paragraph("Derrota monstruos y recoge el premio en el Gremio de Aventureros. Vale cualquiera de su familia.", screen.TextWidth))
            yield return row;
        foreach (MonsterSlayerQuestData goal in DataLoader.MonsterSlayerQuests(Game1.content).Values)
            yield return GoalRow(screen, goal);
    }

    private static Row GoalRow(RowsScreen screen, MonsterSlayerQuestData goal)
    {
        int killed = goal.Targets?.Sum(t => Game1.stats.getMonstersKilled(t)) ?? 0;
        bool done = killed >= goal.Count;
        string name = Text.Parse(goal.DisplayName);
        string? reward = goal.RewardItemId != null && ItemRegistry.Exists(goal.RewardItemId) ? goal.RewardItemId : null;
        return new Row
        {
            Kind = RowKind.Item,
            Icon = reward != null ? Art.Item(reward) : null,
            Text = name,
            Sub = reward != null ? ItemRegistry.GetDataOrErrorItem(reward).DisplayName : "Premio especial",
            Right = done ? "Completado" : $"{killed} / {goal.Count}",
            RightColor = done ? Theme.Good : null,
            OnClick = () => screen.Phone.Open(new RowsScreen(name, s => (goal.Targets ?? new()).Select(MonsterData.Find).OfType<MonsterInfo>().Select(m => ToRow(s, m)))),
        };
    }

    private static readonly (string Title, string[] Tips, (string Id, string Text)[] Items)[] Chapters =
    {
        ("Antes de bajar", new[]
        {
            "Lleva comida: recupera vida y energía.",
            "Mira tu suerte en la tele: con buena suerte salen más escaleras.",
            "Guarda en un cofre lo que no quieras perder si caes.",
        }, Array.Empty<(string, string)>()),
        ("Las armas", new[]
        {
            "Espada: equilibrada. Con el botón de acción, bloquea.",
            "Maza: lenta y potente. Con el botón de acción, golpea el suelo.",
            "Daga: corta y rápida. Con el botón de acción, da varias puñaladas.",
        }, new[] { ("(W)0", "La primera espada"), ("(W)4", "La mejor antes del volcán") }),
        ("Llévate siempre", Array.Empty<string>(), new[]
        {
            ("(O)773", "Recupera mucha vida"), ("(O)287", "Rompe rocas y remata momias"), ("(O)688", "Te lleva a casa al momento"), ("(BC)71", "Baja un piso sin buscar"),
        }),
        ("Subir de nivel", new[]
        {
            "Cada monstruo da experiencia de combate.",
            "Al subir ganas vida, recetas y, en los niveles 5 y 10, una profesión.",
        }, Array.Empty<(string, string)>()),
    };

    private static IEnumerable<Row> Guide(RowsScreen screen)
    {
        foreach (var chapter in Chapters)
        {
            yield return Row.Header(chapter.Title);
            foreach (Row row in chapter.Tips.SelectMany(t => Row.Bullet(t, screen.TextWidth)))
                yield return row;
            foreach ((string id, string text) in chapter.Items)
                yield return new Row { Kind = RowKind.Item, Icon = Art.Item(id), Text = ItemRegistry.GetDataOrErrorItem(id).DisplayName, Sub = text };
        }
    }
}