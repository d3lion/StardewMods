using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Shops;
using StardewValley.Objects;
using StardewValley.Objects.Trinkets;

namespace StardewMovil.Apps;

public enum GearKind { Ring, Boots, Trinket }

/// <summary>Un anillo, unas botas o un amuleto. <c>Effect</c> es lo que hace, en claro.</summary>
public sealed record Gear(string Id, GearKind Kind, string Name, string Effect, int Defense = 0, int Immunity = 0, string? Tip = null)
{
    public string Short => this.Kind == GearKind.Boots ? $"Defensa {this.Defense}, inmunidad {this.Immunity}" : this.Effect;
}

public static class GearData
{
    private static List<Gear>? Cache;

    // Efectos leídos del código del juego: sus descripciones no dan los números y alguna está anticuada.
    private static readonly (string Id, string Effect, string? Tip)[] Rings =
    {
        ("(O)527", "Ataque +10 %, luz e imán", "El mejor para casi todo: tres anillos en uno."),
        ("(O)888", "Luz e imán", "Como el de iridio, pero sin el ataque. Se fabrica pronto."),
        ("(O)517", "Da mucha luz", null),
        ("(O)516", "Da algo de luz", null),
        ("(O)519", "Atrae objetos de más lejos", null),
        ("(O)518", "Atrae objetos de algo más lejos", null),
        ("(O)859", "Suerte +1", "La suerte ayuda con las escaleras de la mina, el botín y los tesoros de pesca."),
        ("(O)534", "Ataque +10 %", null),
        ("(O)533", "Atacas un 10 % más rápido", null),
        ("(O)531", "Golpes críticos un 10 % más frecuentes", "Es un 10 % de la probabilidad que ya tenías: se nota sobre todo con dagas."),
        ("(O)532", "Golpes críticos un 10 % más fuertes", "Combínalo con el de acuamarina."),
        ("(O)529", "Empujas un 10 % más", null),
        ("(O)530", "Defensa +1", "Su descripción habla de precisión, pero lo que sube es la defensa."),
        ("(O)810", "Defensa +5", "El anillo que más protege."),
        ("(O)861", "Más tiempo invencible tras un golpe", "Un tercio más de tiempo sin que puedan volver a darte."),
        ("(O)863", "Te revive una vez al día", "Si caes en combate, vuelves con la mitad de la vida."),
        ("(O)524", "A veces te protege del daño", null),
        ("(O)522", "Vida +2 por monstruo derrotado", null),
        ("(O)862", "Energía +4 por monstruo derrotado", null),
        ("(O)521", "A veces da ataque al derrotar", null),
        ("(O)523", "Vas más rápido al derrotar", "Muy bueno donde hay muchos monstruos seguidos."),
        ("(O)526", "Más botín de los monstruos", null),
        ("(O)811", "Los monstruos explotan al caer", "La explosión alcanza a lo que haya alrededor."),
        ("(O)839", "Devuelve daño a quien te golpea", null),
        ("(O)520", "Las babas no te hacen daño", "Imprescindible si crías babas."),
        ("(O)525", "Efectos negativos, la mitad de tiempo", null),
        ("(O)887", "Inmunidad +4", "La inmunidad evita que te ralenticen o debiliten."),
        ("(O)860", "Más café de los monstruos", null),
    };

    private static readonly (string Id, string Effect, string? Tip)[] Trinkets =
    {
        ("(TR)FairyBox", "Un hada te cura en combate", "Es de nivel 1 a 5: cuanto más alto, más cura y más a menudo."),
        ("(TR)MagicQuiver", "Dispara flechas a los enemigos", "Según salga, dispara cada 0,6 a 2,1 segundos."),
        ("(TR)IceRod", "Congela a los enemigos", "Lanza un orbe cada 3 a 5 segundos y congela de 2 a 4."),
        ("(TR)FrogEgg", "Una rana se come a los enemigos", "No puede con los más grandes."),
        ("(TR)ParrotEgg", "Un loro encuentra monedas de oro", "Cuanto más oro hayas ganado en total, mejor puede salir."),
        ("(TR)IridiumSpur", "Velocidad tras un golpe crítico", "Dura de 5 a 10 segundos. Va muy bien con dagas."),
        ("(TR)BasiliskPaw", "Inmune a los efectos negativos", null),
        ("(TR)MagicHairDye", "Pelo de colores", "Solo cambia el aspecto."),
    };

    // Lo que sale en cajas, monstruos y cofres está en el código del juego y no en sus datos.
    private static readonly Dictionary<string, string> Finds = new()
    {
        ["(O)516"] = "Cajas y monstruos de las minas, pisos 1 a 39.", ["(O)518"] = "Cajas y monstruos de las minas, pisos 1 a 39.",
        ["(O)517"] = "Cajas y monstruos de las minas, pisos 40 a 79.", ["(O)519"] = "Cajas y monstruos de las minas, pisos 40 a 79.",
        ["(O)859"] = "Cajas y monstruos de la Caverna Calavera. También cribando con la batea.",
        ["(O)887"] = "Cajas y monstruos de las minas, desde el piso 100, y de la Caverna Calavera.",
        ["(O)527"] = "También sale en las minas en modo peligroso.",
        ["(O)861"] = "Cofres normales del volcán de la Isla Jengibre.", ["(O)862"] = "Cofres normales del volcán de la Isla Jengibre.",
        ["(O)863"] = "Cofres raros del volcán de la Isla Jengibre.", ["(O)860"] = "Cofres raros del volcán de la Isla Jengibre.",
        ["(B)854"] = "Cofres raros del volcán de la Isla Jengibre.", ["(B)855"] = "Cofres raros del volcán de la Isla Jengibre.",
        ["(B)504"] = "Cajas y monstruos de las minas, pisos 1 a 39.", ["(B)505"] = "Cajas y monstruos de las minas, pisos 1 a 39.",
        ["(B)506"] = "Cofre del piso 10 de las minas.", ["(B)509"] = "Cofre del piso 50 de las minas.",
        ["(B)510"] = "Cajas y monstruos de las minas, pisos 40 a 79.", ["(B)508"] = "Cajas y monstruos de las minas, pisos 60 a 79.",
        ["(B)511"] = "Cajas y monstruos de las minas, desde el piso 80.", ["(B)513"] = "Cajas y monstruos de las minas, desde el piso 80.",
        ["(B)512"] = "Cofre del piso 80 de las minas.", ["(B)514"] = "Cofre del piso 110 de las minas.",
        ["(B)878"] = "Cajas y monstruos de la Caverna Calavera.",
        ["(B)804"] = "Regalo de Emily en su evento de 14 corazones, si os casáis.",
    };

    private static readonly Dictionary<string, string> ShopNames = new()
    {
        ["AdventureShop"] = "Gremio de Aventureros", ["VolcanoShop"] = "Enano del volcán", ["DesertFestival_Alex"] = "Festival del desierto",
        ["Festival_StardewValleyFair_StarTokens"] = "Feria de otoño",
    };

    // Botas que están en los datos, pero el juego no las entrega nunca.
    private static readonly HashSet<string> Unobtainable = new() { "515", "806" };

    private static readonly string[] SkillIds = { "Farming", "Fishing", "Foraging", "Mining", "Combat" };

    public const string FromTrinkets = "Primero consigue la maestría de combate. Después los sueltan, muy de vez en cuando, los monstruos y las cajas.";

    public static void Clear() => Cache = null;

    public static List<Gear> All => Cache ??= Build();
    public static Gear? Find(string? id) => All.FirstOrDefault(g => g.Id == id);

    private static List<Gear> Build()
    {
        var list = new List<Gear>();
        foreach ((GearKind kind, var source) in new[] { (GearKind.Ring, Rings), (GearKind.Trinket, Trinkets) })
            foreach ((string id, string effect, string? tip) in source)
                if (ItemRegistry.Exists(id))
                    list.Add(new Gear(id, kind, ItemRegistry.GetDataOrErrorItem(id).DisplayName, effect, Tip: tip));
        foreach ((string key, string raw) in DataLoader.Boots(Game1.content))
        {
            string[] f = raw.Split('/');
            if (!Unobtainable.Contains(key) && f.Length > 4 && int.TryParse(f[3], out int defense) && int.TryParse(f[4], out int immunity))
                list.Add(new Gear("(B)" + key, GearKind.Boots, ItemRegistry.GetDataOrErrorItem("(B)" + key).DisplayName, "", defense, immunity));
        }
        return list;
    }

    /*** Lo que tiene el jugador ***/

    /// <summary>Lo que lleva puesto, con los anillos combinados por separado.</summary>
    public static List<string> Worn()
    {
        var ids = new List<string>();
        void Add(Item? item)
        {
            if (item is CombinedRing combined)
                foreach (Ring ring in combined.combinedRings)
                    Add(ring);
            else if (item != null)
                ids.Add(item.QualifiedItemId);
        }
        Add(Game1.player.leftRing.Value);
        Add(Game1.player.rightRing.Value);
        Add(Game1.player.boots.Value);
        foreach (Trinket? trinket in Game1.player.trinketItems)
            Add(trinket);
        return ids;
    }

    /*** Cómo se consigue ***/

    public static IEnumerable<(string Title, string? Sub, string? Right)> Ways(Gear gear)
    {
        foreach ((string shopId, string name) in ShopNames)
        {
            if (!DataLoader.Shops(Game1.content).TryGetValue(shopId, out ShopData? shop))
                continue;
            foreach (ShopItemData item in shop.Items ?? new())
            {
                if (item.ItemId == null || ItemRegistry.QualifyItemId(item.ItemId) != gear.Id)
                    continue;
                string[] words = (item.Condition ?? "").Split(' ');
                string? when = words.Length > 1 && words[0] == "MINE_LOWEST_LEVEL_REACHED" ? $"Al llegar al piso {words[1]} de las minas" : item.Condition?.StartsWith("SYNCED_CHOICE") == true ? "Algunos años" : null;
                string? price = item.TradeItemId != null ? null : shopId.EndsWith("StarTokens") ? $"{item.Price} fichas" : item.Price > 0 ? Text.Money(item.Price) : null;
                if (item.TradeItemId != null)
                    when = $"Por {item.TradeItemAmount} x {ItemRegistry.GetDataOrErrorItem(item.TradeItemId).DisplayName}";
                yield return (name, when, price);
            }
        }
        foreach (MonsterSlayerQuestData goal in DataLoader.MonsterSlayerQuests(Game1.content).Values.Where(g => g.RewardItemId == gear.Id))
            yield return ("Premio del gremio", $"Derrota {goal.Count}: {Text.Parse(goal.DisplayName).ToLower()}", $"{Math.Min(goal.Count, goal.Targets?.Sum(t => Game1.stats.getMonstersKilled(t)) ?? 0)} / {goal.Count}");
        if (Recipe(gear) is { } recipe)
            yield return ("Se fabrica", recipe.Skill is >= 0 and var skill ? $"{Farmer.getSkillDisplayNameFromIndex(skill)}, nivel {recipe.Level}" : null, recipe.Skill >= 0 ? $"Tienes {Game1.player.GetUnmodifiedSkillLevel(recipe.Skill)}" : null);
    }

    public static string? FindNote(Gear gear) => gear.Kind == GearKind.Trinket ? gear.Id == "(TR)MagicHairDye" ? null : FromTrinkets : Finds.GetValueOrDefault(gear.Id);

    public static (int Skill, string Level, List<(string Id, int Amount)> Materials)? Recipe(Gear gear)
    {
        foreach (string raw in DataLoader.CraftingRecipes(Game1.content).Values)
        {
            string[] f = raw.Split('/');
            if (f.Length < 5 || f[3] == "true" || "(O)" + f[2].Split(' ')[0] != gear.Id)
                continue;
            string[] parts = f[0].Split(' ', StringSplitOptions.RemoveEmptyEntries), unlock = f[4].Split(' ');
            var materials = new List<(string, int)>();
            for (int i = 0; i + 1 < parts.Length; i += 2)
                materials.Add((ItemRegistry.QualifyItemId(parts[i]) ?? parts[i], int.TryParse(parts[i + 1], out int n) ? n : 1));
            return (unlock.Length == 3 ? Array.IndexOf(SkillIds, unlock[1]) : -1, unlock.Length == 3 ? unlock[2] : "", materials);
        }
        return null;
    }
}

public static class EquipmentApp
{
    /// <summary>Un conjunto recomendado: la mejor opción de cada tipo primero, y otras más fáciles de conseguir después.</summary>
    private sealed record Goal(string Title, string Sub, string Icon, string Advice, (string Id, string Why)[] Picks, string? Food = null);

    private static readonly Goal[] Goals =
    {
        new("Minas", "Picar y bajar hasta el piso 120", "(O)382", "Lo más útil es ver bien y recoger las menas sin pararte. Las botas, las mejores que tengas.",
            new[]
            {
                ("(O)527", "Luz, imán y ataque"), ("(O)888", "Casi igual, y se fabrica antes"), ("(O)517", "Si aún no tienes los anteriores"),
                ("(B)514", "Las mejores de las minas"), ("(B)512", "Muy buenas, en el piso 80"), ("(TR)IceRod", "Congela mientras picas"),
            }, "Minas"),
        new("Caverna Calavera", "Bajar rápido a por iridio", "(O)386", "Hay que bajar deprisa y con suerte. Combina el de iridio con el de la suerte para llevar los dos en un solo hueco.",
            new[]
            {
                ("(O)527", "Luz, imán y ataque"), ("(O)859", "Más escaleras"), ("(O)523", "Corres más tras cada monstruo"), ("(O)811", "Las explosiones abren camino"),
                ("(B)855", "Las que más defensa dan"), ("(B)514", "Si aún no has ido al volcán"), ("(TR)FairyBox", "Te cura mientras bajas"),
            }, "Caverna Calavera"),
        new("Volcán", "Isla Jengibre", "(O)848", "Los enemigos pegan fuerte: prima la defensa y tener una segunda oportunidad.",
            new[]
            {
                ("(O)810", "Defensa +5"), ("(O)863", "Te levanta una vez al día"), ("(O)861", "Menos golpes seguidos"),
                ("(B)853", "Defensa e inmunidad altas"), ("(B)514", "Si aún no has ido al volcán"), ("(TR)FairyBox", "Te cura en combate"),
            }, "Aguantar golpes"),
        new("Hacer más daño", "Acabar antes con los monstruos", "(W)4", "El ataque de varios anillos se suma. Combina rubí con esmeralda, o con el de iridio, en la forja del volcán.",
            new[]
            {
                ("(O)527", "Ataque +10 %, y además luz e imán"), ("(O)534", "Ataque +10 %"), ("(O)533", "Más golpes por segundo"), ("(O)521", "A veces da más ataque"),
                ("(TR)MagicQuiver", "Dispara por su cuenta"),
            }, "Combate"),
        new("Golpes críticos", "Para dagas y armas con críticos", "(W)16", "Suma probabilidad y fuerza de crítico. Con mazas no compensa: usa los de más daño.",
            new[] { ("(O)531", "Críticos más frecuentes"), ("(O)532", "Críticos más fuertes"), ("(TR)IridiumSpur", "Corres tras cada crítico") }, "Combate"),
        new("Sobrevivir", "Si caes a menudo", "(O)773", "Mejor aguantar que pegar. Lleva comida que cure y no la guardes para el final.",
            new[]
            {
                ("(O)863", "Te levanta una vez al día"), ("(O)810", "Defensa +5"), ("(O)522", "Recuperas vida al derrotar"), ("(O)861", "Menos golpes seguidos"), ("(O)524", "Se fabrica: a veces te protege"),
                ("(B)855", "Las que más defensa dan"), ("(B)853", "Defensa e inmunidad altas"), ("(TR)FairyBox", "Te cura en combate"),
            }, "Aguantar golpes"),
        new("Conseguir más botín", "Lo que sueltan los monstruos", "(O)749", "Donde haya muchos monstruos, cada objeto de más se nota.",
            new[] { ("(O)526", "Sueltan más cosas"), ("(O)859", "La suerte también cuenta"), ("(O)527", "El imán recoge todo"), ("(TR)ParrotEgg", "Monedas de oro") }, "Suerte"),
        new("Criar o cazar babas", "Criadero y objetivo del gremio", "(O)766", "Con el anillo encantababas entras en el criadero sin que te hagan daño.",
            new[] { ("(O)520", "Las babas no te dañan"), ("(O)526", "Más botín") }),
        new("Evitar efectos negativos", "Que no te frenen ni debiliten", "(O)349", "La inmunidad de las botas y de la banda se suman. La garra los evita todos.",
            new[] { ("(TR)BasiliskPaw", "Los evita todos"), ("(O)887", "Inmunidad +4"), ("(O)525", "Duran la mitad"), ("(B)854", "Las de más inmunidad"), ("(B)513", "Buenas y fáciles de encontrar") }, "Aguantar golpes"),
        new("Pescar", "Tesoros y peces", "(O)145", "Ningún anillo sube la Pesca, pero la suerte da más cofres del tesoro. Lo que más ayuda es la comida, el cebo y el aparejo.",
            new[] { ("(O)859", "Más cofres del tesoro") }, "Pescar"),
        new("Granja, talar y recolectar", "Trabajo de cada día", "(O)24", "Ningún anillo ni botas mejora estas habilidades: usa el imán para recoger la madera y la cosecha, y luz para trabajar de noche. La comida sí ayuda.",
            new[] { ("(O)527", "Luz e imán"), ("(O)888", "Lo mismo, y se fabrica antes"), ("(O)519", "Solo imán, fácil de encontrar") }, "Cultivar"),
    };

    public static RowsScreen Create() => new("Equipo", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        var pantry = new Pantry();
        List<string> worn = GearData.Worn();
        if (screen.Query.Trim().Length > 0)
        {
            List<Gear> found = GearData.All.Where(g => screen.Matches(g.Name) || screen.Matches(g.Effect)).ToList();
            yield return Row.Header(found.Count == 0 ? "Sin resultados" : $"Resultados ({found.Count})");
            foreach (Gear gear in found)
                yield return ToRow(screen, gear, pantry, worn);
            yield break;
        }

        yield return Link(screen, "Lo que llevas puesto", worn.Count == 0 ? "No llevas nada" : "Y lo que suma todo", "(O)527", Wearing);
        yield return Row.Header("Qué ponerte para...");
        foreach (Goal goal in Goals)
            yield return Link(screen, goal.Title, goal.Sub, goal.Icon, s => GoalRows(s, goal));
        yield return Row.Header("Enciclopedia");
        yield return Link(screen, $"Anillos ({Count(GearKind.Ring)})", "Puedes llevar dos", "(O)534", s => List(s, GearKind.Ring));
        yield return Link(screen, $"Botas ({Count(GearKind.Boots)})", "Defensa e inmunidad", "(B)506", s => List(s, GearKind.Boots));
        yield return Link(screen, $"Amuletos ({Count(GearKind.Trinket)})", "Con la maestría de combate", "(TR)ParrotEgg", s => List(s, GearKind.Trinket));
        yield return Row.Header("Aprender");
        yield return Link(screen, "Guía de equipo", "Combinar anillos, forja y más", "(O)848", Guide);
    }

    private static int Count(GearKind kind) => GearData.All.Count(g => g.Kind == kind);

    private static Row Link(RowsScreen screen, string title, string sub, string icon, Func<RowsScreen, IEnumerable<Row>> build) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item(icon), Text = title, Sub = sub, OnClick = () => screen.Phone.Open(new RowsScreen(title, build)),
    };

    private static (string? Text, Color? Color) State(Gear gear, Pantry pantry, List<string> worn) =>
        worn.Contains(gear.Id) ? ("Puesto", Theme.Good) : pantry.Count(gear.Id) > 0 ? ("Lo tienes", Theme.Good) : (null, null);

    private static Row ToRow(RowsScreen screen, Gear gear, Pantry pantry, List<string> worn, string? sub = null)
    {
        (string? state, Color? color) = State(gear, pantry, worn);
        return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(gear.Id), Text = gear.Name, Sub = sub ?? gear.Short, Right = state, RightColor = color,
            OnClick = () => screen.Phone.Open(new RowsScreen(gear.Name, s => Details(s, gear))),
        };
    }

    private static IEnumerable<Row> GoalRows(RowsScreen screen, Goal goal)
    {
        var pantry = new Pantry();
        List<string> worn = GearData.Worn();
        foreach (Row row in Row.Paragraph(goal.Advice, screen.TextWidth))
            yield return row;
        foreach ((GearKind kind, string title) in new[] { (GearKind.Ring, "Anillos, de mejor a peor"), (GearKind.Boots, "Botas"), (GearKind.Trinket, "Amuleto") })
        {
            var picks = goal.Picks.Select(p => (Gear: GearData.Find(p.Id), p.Why)).Where(p => p.Gear?.Kind == kind).ToList();
            if (picks.Count == 0)
                continue;
            yield return Row.Header(kind == GearKind.Ring && picks.Count == 1 ? "Anillo" : title);
            foreach ((Gear? gear, string why) in picks)
                yield return ToRow(screen, gear!, pantry, worn, why);
        }
        if (goal.Food == null)
            yield break;
        yield return Row.Header("Y para comer");
        yield return CookingApp.GoalLink(screen, goal.Food);
    }

    private static IEnumerable<Row> List(RowsScreen screen, GearKind kind)
    {
        var pantry = new Pantry();
        List<string> worn = GearData.Worn();
        string? intro = kind switch
        {
            GearKind.Trinket => Game1.player.stats.Get("trinketSlots") > 0 ? "Ya puedes llevar un amuleto. Pónselo en su hueco, junto a las botas." : GearData.FromTrinkets,
            GearKind.Boots => "La defensa quita daño a cada golpe. La inmunidad evita que te ralenticen o debiliten. De más a menos.",
            _ => null,
        };
        if (intro != null)
            foreach (Row row in Row.Paragraph(intro, screen.TextWidth))
                yield return row;
        IEnumerable<Gear> gears = GearData.All.Where(g => g.Kind == kind);
        if (kind == GearKind.Boots)
            gears = gears.OrderByDescending(g => g.Defense + g.Immunity).ThenByDescending(g => g.Defense);
        foreach (Gear gear in gears)
            yield return ToRow(screen, gear, pantry, worn);
    }

    private static IEnumerable<Row> Wearing(RowsScreen screen)
    {
        var pantry = new Pantry();
        List<string> worn = GearData.Worn();
        if (worn.Count == 0)
            foreach (Row row in Row.Paragraph("Ahora no llevas anillos, botas ni amuletos.", screen.TextWidth))
                yield return row;
        foreach (string id in worn)
            yield return GearData.Find(id) is { } gear ? ToRow(screen, gear, pantry, worn) : new Row { Kind = RowKind.Item, Icon = Art.Item(id), Text = ItemRegistry.GetDataOrErrorItem(id).DisplayName };
        yield return Row.Header("En total, ahora mismo");
        yield return new Row { Kind = RowKind.Item, Text = "Defensa", Sub = "Con ropa y comida", Right = $"{Game1.player.buffs.Defense}" };
        yield return new Row { Kind = RowKind.Item, Text = "Inmunidad", Right = $"{Game1.player.buffs.Immunity}" };
        yield return new Row { Kind = RowKind.Item, Text = "Suerte añadida", Sub = "Sin contar la del día", Right = $"{Game1.player.LuckLevel}" };

        List<Gear> stored = GearData.All.Where(g => !worn.Contains(g.Id) && pantry.Count(g.Id) > 0).ToList();
        if (stored.Count == 0)
            yield break;
        yield return Row.Header("Tienes sin poner");
        foreach (Gear gear in stored)
            yield return ToRow(screen, gear, pantry, worn);
    }

    private static IEnumerable<Row> Details(RowsScreen screen, Gear gear)
    {
        var pantry = new Pantry();
        (string? state, Color? color) = State(gear, pantry, GearData.Worn());
        yield return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(gear.Id), Text = gear.Name, Sub = gear.Kind switch { GearKind.Ring => "Anillo", GearKind.Boots => "Botas", _ => "Amuleto" }, Right = state ?? "No lo tienes", RightColor = color ?? Theme.Warn,
        };
        yield return Row.Header("Qué hace");
        if (gear.Kind == GearKind.Boots)
        {
            yield return new Row { Kind = RowKind.Item, Text = "Defensa", Right = $"+{gear.Defense}" };
            yield return new Row { Kind = RowKind.Item, Text = "Inmunidad", Right = $"+{gear.Immunity}" };
        }
        foreach (string text in new[] { gear.Effect.Length > 0 ? gear.Effect + "." : "", gear.Tip ?? "" }.Where(t => t.Length > 0))
            foreach (Row row in Row.Bullet(text, screen.TextWidth))
                yield return row;

        yield return Row.Header("Cómo se consigue");
        foreach ((string title, string? sub, string? right) in GearData.Ways(gear))
            yield return new Row { Kind = RowKind.Item, Text = title, Sub = sub, Right = right };
        if (GearData.FindNote(gear) is { } note)
            foreach (Row row in Row.Paragraph(note, screen.TextWidth))
                yield return row;
        if (GearData.Recipe(gear) is { } recipe)
        {
            yield return Row.Header("Materiales");
            foreach ((string id, int amount) in recipe.Materials)
                yield return new Row
                {
                    Kind = RowKind.Item, Icon = Art.Item(id), Text = ItemRegistry.GetDataOrErrorItem(id).DisplayName,
                    Right = $"{pantry.Count(id)} / {amount}", RightColor = pantry.Count(id) >= amount ? Theme.Good : Theme.Bad,
                };
        }

        List<Goal> goals = Goals.Where(g => g.Picks.Any(p => p.Id == gear.Id)).ToList();
        if (goals.Count > 0)
            yield return Row.Header("Recomendado para");
        foreach (Goal goal in goals)
            yield return Link(screen, goal.Title, goal.Picks.First(p => p.Id == gear.Id).Why, goal.Icon, s => GoalRows(s, goal));
    }

    private static readonly (string Title, string[] Tips)[] Chapters =
    {
        ("Anillos", new[]
        {
            "Puedes llevar dos a la vez. Si repites el mismo, su efecto se suma casi siempre.",
            "En la forja del volcán puedes unir dos anillos distintos en uno, con 20 fragmentos de ceniza. Así llevas cuatro efectos.",
        }),
        ("Botas", new[]
        {
            "Con una máquina de coser puedes pasar los números de unas botas al aspecto de otras.",
        }),
        ("Amuletos", new[]
        {
            GearData.FromTrinkets,
            "Los números de cada amuleto salen al azar. En un yunque puedes volver a tirarlos, con 3 lingotes de iridio.",
        }),
        ("Ropa y sombreros", new[]
        {
            "Camisas, pantalones y sombreros solo cambian el aspecto: ponte los que más te gusten.",
        }),
    };

    private static IEnumerable<Row> Guide(RowsScreen screen)
    {
        foreach (var chapter in Chapters)
        {
            yield return Row.Header(chapter.Title);
            foreach (Row row in chapter.Tips.SelectMany(t => Row.Bullet(t, screen.TextWidth)))
                yield return row;
        }
    }
}
