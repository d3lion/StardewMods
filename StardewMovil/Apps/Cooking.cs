using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using StardewValley;
using StardewValley.GameData.Buffs;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace StardewMovil.Apps;

/// <summary>Un efecto temporal ya traducido, por ejemplo "Pesca +3".</summary>
public sealed record FoodEffect(string Name, float Amount, int Seconds)
{
    public string Value => $"{(this.Amount > 0 ? "+" : "")}{this.Amount.ToString("0.#", new System.Globalization.CultureInfo("es-ES"))}";
    public string Label => this.Amount == 0 ? this.Name : $"{this.Name} {this.Value}";
}

/// <summary>Un plato o cualquier otra cosa que se coma. <c>Key</c> es el nombre interno de la receta, o null si no se cocina.</summary>
public sealed record Food(string Id, string Name, string? Key, bool Drink, int Energy, int Health, int Price, List<FoodEffect> Effects, List<(string Id, int Amount)> Ingredients, string Unlock)
{
    public bool Known => this.Key != null && Game1.player.cookingRecipes.ContainsKey(this.Key);
    public bool Cooked => Game1.player.recipesCooked.ContainsKey(this.Id["(O)".Length..]);
    public float Of(string effect) => this.Effects.Where(e => e.Name == effect).Select(e => e.Amount).FirstOrDefault();
}

/// <summary>Lo que hay en la mochila, en la nevera de casa y en los cofres, contado de una vez.</summary>
public sealed class Pantry
{
    private readonly Dictionary<string, int> Counts = new();

    public Pantry()
    {
        this.Add(Game1.player.Items);
        if (Utility.getHomeOfFarmer(Game1.player)?.GetFridge(false) is { } fridge)
            this.Add(fridge.Items);
        Utility.ForEachLocation(location =>
        {
            foreach (SObject obj in location.Objects.Values)
                if (obj is Chest { playerChest.Value: true } chest)
                    this.Add(chest.Items);
            return true;
        });
    }

    private void Add(IEnumerable<Item?> items)
    {
        foreach (Item? item in items)
        {
            if (item == null)
                continue;
            this.Counts[item.QualifiedItemId] = this.Counts.GetValueOrDefault(item.QualifiedItemId) + item.Stack;
            string category = item.Category.ToString();
            this.Counts[category] = this.Counts.GetValueOrDefault(category) + item.Stack;
        }
    }

    public int Count(string id) => this.Counts.GetValueOrDefault(id);
    public bool HasAll(Food food) => food.Ingredients.Count > 0 && food.Ingredients.All(i => this.Count(i.Id) >= i.Amount);
}

public static class FoodData
{
    public const string Farming = "Agricultura", Mining = "Minería", Fishing = "Pesca", Foraging = "Recolección", Luck = "Suerte", Speed = "Velocidad",
        Attack = "Ataque", Defense = "Defensa", Stamina = "Energía máxima", Magnet = "Imán", Immune = "Evita efectos negativos", Repel = "Ahuyenta monstruos", Dizzy = "Mareo: vas más lento";

    private static List<Food>? Cache;
    private static Dictionary<string, int>? TvCache;

    /// <summary>De dónde salen los ingredientes que no se cultivan, pescan ni compran.</summary>
    private static readonly Dictionary<string, string> Sources = new()
    {
        ["-4"] = "Vale cualquier pez", ["-5"] = "Vale cualquier huevo", ["-6"] = "Vale cualquier leche",
        ["(O)424"] = "Leche en una prensa de quesos", ["(O)306"] = "Huevo en máquina de mayonesa", ["(O)308"] = "Huevo del vacío en la máquina",
        ["(O)395"] = "5 granos de café en un barril", ["(O)724"] = "Resinador en un arce", ["(O)814"] = "La sueltan los calamares",
        ["(O)152"] = "Pescando en el mar", ["(O)153"] = "Pescando en ríos y lagos", ["(O)157"] = "Pescando en las minas",
        ["(O)372"] = "En la arena de la playa", ["(O)Moss"] = "En árboles con musgo", ["(O)78"] = "Suelo y cajas de las minas",
    };

    private static readonly Dictionary<string, string> CategoryNames = new() { ["-4"] = "Pescado", ["-5"] = "Huevo", ["-6"] = "Leche" };
    private static readonly Dictionary<string, string> CategoryIcons = new() { ["-4"] = "(O)145", ["-5"] = "(O)176", ["-6"] = "(O)184" };
    private static readonly string[] SkillIds = { "Farming", "Fishing", "Foraging", "Mining", "Combat" };

    private static readonly Dictionary<string, string> RecipeShops = new()
    {
        ["Saloon"] = "Salón de Gus", ["VolcanoShop"] = "Enano del volcán", ["ResortBar"] = "Bar de la Isla Jengibre", ["IslandTrade"] = "Mercader de la isla",
    };

    public static void Clear() => (Cache, TvCache) = (null, null);

    public static List<Food> All => Cache ??= Build();
    public static IEnumerable<Food> Dishes => All.Where(f => f.Key != null);

    /// <summary>Semana del ciclo de dos años en la que La Reina de la Salsa enseña cada receta.</summary>
    private static Dictionary<string, int> Tv
    {
        get
        {
            if (TvCache == null)
            {
                TvCache = new();
                foreach ((string week, string raw) in DataLoader.Tv_CookingChannel(Game1.content))
                    if (int.TryParse(week, out int number))
                        TvCache[raw.Split('/')[0]] = number;
            }
            return TvCache;
        }
    }

    private static List<Food> Build()
    {
        var list = new List<Food>();
        foreach ((string key, string raw) in DataLoader.CookingRecipes(Game1.content))
        {
            string[] f = raw.Split('/');
            if (f.Length < 4 || ItemRegistry.QualifyItemId(f[2].Split(' ')[0]) is not { } id || !ItemRegistry.Exists(id))
                continue;
            string[] parts = f[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var ingredients = new List<(string, int)>();
            for (int i = 0; i + 1 < parts.Length; i += 2)
                ingredients.Add((parts[i].StartsWith('-') ? parts[i] : ItemRegistry.QualifyItemId(parts[i]) ?? parts[i], int.TryParse(parts[i + 1], out int n) ? n : 1));
            if (Create(id, key, ingredients, f[3]) is { } food)
                list.Add(food);
        }
        HashSet<string> cooked = list.Select(f => f.Id).ToHashSet();
        foreach ((string key, ObjectData data) in Game1.objectData)
            if (!cooked.Contains("(O)" + key) && data.Edibility > 0 && data.Type is not ("Quest" or "Litter") && data.Category != SObject.SeedsCategory && key != "30" /* resto sin usar del juego */ && Create("(O)" + key, null, new(), "") is { } food)
                list.Add(food);
        return list.OrderBy(f => f.Name, StringComparer.CurrentCulture).ToList();
    }

    private static Food? Create(string id, string? key, List<(string, int)> ingredients, string unlock)
    {
        if (ItemRegistry.Create(id, allowNull: true) is not SObject item || !Game1.objectData.TryGetValue(item.ItemId, out ObjectData? data))
            return null;
        return new Food(id, item.DisplayName, key, data.IsDrink, item.staminaRecoveredOnConsumption(), item.healthRecoveredOnConsumption(), item.salePrice(true) / 2, EffectsOf(data), ingredients, unlock);
    }

    private static List<FoodEffect> EffectsOf(ObjectData data)
    {
        var list = new List<FoodEffect>();
        foreach (ObjectBuffData buff in data.Buffs ?? new())
        {
            // La comida mide su duración en minutos del juego: cada uno son 0,7 segundos.
            int seconds = (int)MathF.Round(buff.Duration * 0.7f);
            if (buff.BuffId != null && seconds <= 0 && DataLoader.Buffs(Game1.content).TryGetValue(buff.BuffId, out BuffData? shared))
                seconds = shared.Duration / 1000;
            void Add(string name, float amount)
            {
                if (amount != 0)
                    list.Add(new FoodEffect(name, amount, seconds));
            }
            if (buff.CustomAttributes is { } a)
            {
                Add(Farming, a.FarmingLevel);
                Add(Fishing, a.FishingLevel);
                Add(Mining, a.MiningLevel);
                Add(Foraging, a.ForagingLevel);
                Add(Luck, a.LuckLevel);
                Add(Attack, a.Attack);
                Add(Defense, a.Defense);
                Add(Speed, a.Speed);
                Add(Stamina, a.MaxStamina);
                Add(Magnet, a.MagneticRadius);
            }
            if (buff.BuffId switch { "17" => Dizzy, "23" => Repel, "28" => Immune, _ => null } is { } special)
                list.Add(new FoodEffect(special, 0, seconds));
        }
        return list;
    }

    public static string Time(int seconds) => seconds <= 0 ? "" : seconds < 60 ? $"{seconds} s" : seconds % 60 < 5 ? $"{seconds / 60} min" : $"{seconds / 60} min {seconds % 60} s";

    /*** Ingredientes ***/

    public static string IngredientName(string id) => CategoryNames.GetValueOrDefault(id) ?? ItemRegistry.GetDataOrErrorItem(id).DisplayName;
    public static string IngredientIcon(string id) => CategoryIcons.GetValueOrDefault(id) ?? id;

    /// <summary>De dónde sale un ingrediente, en pocas palabras.</summary>
    public static string SourceOf(string id)
    {
        if (Sources.TryGetValue(id, out string? source))
            return source;
        if (Dishes.Any(d => d.Id == id))
            return "También se cocina";
        if (PlantData.All.FirstOrDefault(p => p.Id == id && p.Kind != PlantKind.WildTree) is { } plant)
        {
            string kind = plant.FruitTree != null ? "Árbol frutal" : plant.Crop != null ? "Cultivo" : plant.Kind == PlantKind.Bush ? "Arbusto" : "Silvestre";
            return $"{kind}: {Text.Seasons(plant.Seasons).ToLower()}";
        }
        if (GameData.AllFish.FirstOrDefault(f => f.Id == id) is { } fish)
        {
            if (fish.IsTrap)
                return $"Nasa: {fish.TrapWater.ToLower()}";
            return fish.Places.FirstOrDefault(p => p.Gate == null) is { } place ? $"Pesca: {place.Name}{(place.Seasons is { Count: < 4 } s ? ", " + Text.Seasons(s).ToLower() : "")}" : "Pesca";
        }
        return PlantData.OffersOf(id).OrderByDescending(o => o.Shop == "Tienda de Pierre").FirstOrDefault() is { } offer ? $"{offer.Shop}{(offer.Price.Length > 0 ? ", " + offer.Price : "")}" : "";
    }

    /*** Cómo se aprende ***/

    /// <summary>Formas de aprender una receta: título, detalle y dato de la derecha.</summary>
    public static IEnumerable<(string Title, string? Sub, string? Right)> Ways(Food food)
    {
        string[] f = food.Unlock.Split(' ');
        if (f[0] == "default")
            yield return ("La sabes desde el principio", null, null);
        if (f.Length == 3 && f[0] == "f")
            yield return ($"Carta de {NPC.GetDisplayName(f[1])}", "Cuando seáis amigos", $"{f[2]} <" /* la fuente dibuja "<" como un corazón */);
        if (f.Length == 3 && f[0] == "s" && Array.IndexOf(SkillIds, f[1]) is >= 0 and var skill)
            yield return ($"{Farmer.getSkillDisplayNameFromIndex(skill)}, nivel {f[2]}", "Al subir de nivel", $"Tienes {Game1.player.GetUnmodifiedSkillLevel(skill)}");
        if (food.Id == "(O)223")
            yield return (NPC.GetDisplayName("Evelyn"), "Te la enseña en un evento, en su casa", "4 <");
        if (Tv.TryGetValue(food.Key!, out int week))
            yield return ("La Reina de la Salsa", $"En la tele: {NextAiring(week)}", null);
        foreach ((string shopId, string name) in RecipeShops)
        {
            if (!DataLoader.Shops(Game1.content).TryGetValue(shopId, out ShopData? shop))
                continue;
            foreach (ShopItemData item in shop.Items ?? new())
            {
                if (!item.IsRecipe || item.ItemId == null || ItemRegistry.QualifyItemId(item.ItemId) != food.Id)
                    continue;
                string sub = item.TradeItemId != null ? $"Por {item.TradeItemAmount} x {ItemRegistry.GetDataOrErrorItem(item.TradeItemId).DisplayName}" : food.Id == "(O)223" ? "Después de ese evento" : "Vende la receta";
                yield return (name, sub, item.TradeItemId == null && item.Price > 0 ? Text.Money(item.Price) : null);
            }
        }
    }

    /// <summary>Las recetas de la tele, empezando por la próxima.</summary>
    public static IEnumerable<(Food Food, string Date)> Upcoming()
    {
        foreach ((string key, int week) in Tv.OrderBy(p => Wait(p.Value)))
            if (Dishes.FirstOrDefault(d => d.Key == key) is { } food)
                yield return (food, NextAiring(week));
    }

    /// <summary>El ciclo de la tele dura 32 semanas: dos años.</summary>
    private const int Cycle = 224;
    private static int Wait(int week) => ((week * 7 - (int)(Game1.stats.DaysPlayed % Cycle)) % Cycle + Cycle) % Cycle;

    public static string NextAiring(int week)
    {
        int wait = Wait(week);
        if (wait == 0)
            return "hoy mismo";
        int total = Game1.dayOfMonth - 1 + wait + (int)Game1.season * 28;
        int years = total / 112;
        return $"{total % 28 + 1} de {Text.SeasonName((Season)(total / 28 % 4)).ToLower()}{(years == 0 ? "" : $", año {Game1.year + years}")}";
    }
}

public static class CookingApp
{
    /// <summary>Un objetivo: qué efectos busca, por qué y qué comidas se recomiendan.</summary>
    private sealed record Goal(string Title, string Sub, string Icon, string[] Effects, string Advice, (string Id, string Why)[] Picks);

    private static readonly Goal[] Goals =
    {
        new("Cultivar", "Regar, arar y cosechar", "(O)24", new[] { FoodData.Farming }, "Con más Agricultura gastas menos energía con la azada y la regadera, y la cosecha sale de mejor calidad. Cómela justo antes de recoger.",
            new[] { ("(O)240", "La que más Agricultura da"), ("(O)215", "Además vas más rápido"), ("(O)201", "Además da energía máxima") }),
        new("Minas", "Picar menas y bajar pisos", "(O)382", new[] { FoodData.Mining }, "Con más Minería gastas menos energía al picar y las rocas sueltan más. Lleva también algo que cure.",
            new[] { ("(O)243", "La que más da, y atrae objetos"), ("(O)231", "También te protege"), ("(O)731", "Dura casi 17 minutos") }),
        new("Caverna Calavera", "Bajar todo lo posible", "(O)386", new[] { FoodData.Luck, FoodData.Speed }, "Aquí mandan la suerte y la velocidad: con suerte aparecen más escaleras, y yendo rápido bajas más pisos. Toma una comida y una bebida, porque sus efectos se suman.",
            new[] { ("(O)226", "Suerte y velocidad a la vez"), ("(O)253", "La bebida para acompañar"), ("(O)204", "La receta con más suerte"), ("(O)279", "Lo sube todo, pero es rarísimo") }),
        new("Combate", "Pegar más fuerte", "(W)4", new[] { FoodData.Attack }, "El ataque suma daño a cada golpe. Se nota más con armas rápidas.",
            new[] { ("(O)244", "La receta con más ataque"), ("(O)205", "Algo menos, pero dura más") }),
        new("Aguantar golpes", "Volcán y enemigos duros", "(O)773", new[] { FoodData.Defense, FoodData.Immune }, "Cada punto de defensa quita más o menos uno de daño a cada golpe. Contra enemigos que te ralentizan o debilitan, evita los efectos negativos.",
            new[] { ("(O)231", "Mucha defensa y algo de Minería"), ("(O)905", "La misma defensa"), ("(O)236", "Añade suerte y dura más"), ("(O)921", "Evita los efectos negativos") }),
        new("Pescar", "Peces difíciles y legendarios", "(O)698", new[] { FoodData.Fishing }, "Cada nivel de Pesca agranda la barra verde. Cómela antes de ir a por un pez difícil.",
            new[] { ("(O)265", "La que más da, pero dura poco"), ("(O)730", "Dura casi 17 minutos"), ("(O)728", "Igual de larga") }),
        new("Talar y recolectar", "Madera, bayas y setas", "(O)388", new[] { FoodData.Foraging }, "Con más Recolección gastas menos energía con el hacha y lo que recoges sale de mejor calidad.",
            new[] { ("(O)907", "La que más da"), ("(O)241", "Muy buena y más barata"), ("(O)211", "La más fácil, y dura mucho") }),
        new("Suerte", "Botín, escaleras y cofres", "(O)74", new[] { FoodData.Luck }, "La suerte de la comida se suma a la del día. Mira la tele antes: ayuda, pero no arregla del todo un día malo.",
            new[] { ("(O)204", "La receta con más suerte"), ("(O)236", "Buena y sencilla"), ("(O)903", "Es bebida: súmala a una comida") }),
        new("Ir más rápido", "Recados y viajes largos", "(O)395", new[] { FoodData.Speed }, "El café es lo más práctico: se hace con granos y se suma a la velocidad de una comida.",
            new[] { ("(O)395", "Barato y fácil de hacer"), ("(O)253", "Tres cafés en uno: dura el triple"), ("(O)732", "Casi 17 minutos de velocidad") }),
        new("Más energía máxima", "Días de mucho trabajo", "(O)434", new[] { FoodData.Stamina }, "Sube el tope de energía mientras dura.",
            new[] { ("(O)201", "Añade Agricultura"), ("(O)730", "Añade Pesca y dura muchísimo"), ("(O)614", "Es bebida: súmala a una comida") }),
    };

    public static RowsScreen Create() => new("Cocina", Build, searchable: true);

    private static IEnumerable<Row> Build(RowsScreen screen)
    {
        var pantry = new Pantry();
        if (screen.Query.Trim().Length > 0)
        {
            List<Food> found = FoodData.All.Where(f => screen.Matches(f.Name) || f.Ingredients.Any(i => screen.Matches(FoodData.IngredientName(i.Id))) || f.Effects.Any(e => screen.Matches(e.Name)))
                .OrderByDescending(f => screen.Matches(f.Name)).ThenByDescending(f => f.Key != null).ToList();
            yield return Row.Header(found.Count == 0 ? "Sin resultados" : $"Resultados ({found.Count})");
            foreach (Food food in found)
                yield return ToRow(screen, food, pantry);
            yield break;
        }

        yield return Row.Header("Qué comer para...");
        foreach (Goal goal in Goals)
            yield return Link(screen, goal.Title, goal.Sub, goal.Icon, null, s => GoalRows(s, goal));
        yield return Link(screen, "Curarte", "Lo que más vida y energía da", "(O)349", null, Healing);

        yield return Row.Header("Recetas");
        List<Food> dishes = FoodData.Dishes.ToList();
        yield return Link(screen, "Puedes cocinar ya", "Las sabes y tienes todo", "(O)194", dishes.Count(d => d.Known && pantry.HasAll(d)).ToString(), Ready);
        yield return Link(screen, "Todas las recetas", "Las que sabes y las que no", "(O)206", $"{dishes.Count(d => d.Known)} / {dishes.Count}", AllDishes);
        yield return Link(screen, "Próximas en la tele", "La Reina de la Salsa", "(O)211", null, OnTv);
        yield return Link(screen, "Sin cocinar", "Fruta, bebidas, quesos y más", "(O)613", null, Raw);
        yield return Row.Header("Aprender");
        yield return Link(screen, "Guía de cocina", "Efectos, bebidas y nevera", "(O)246", null, Guide);
    }

    private static Row Link(RowsScreen screen, string title, string sub, string icon, string? right, Func<RowsScreen, IEnumerable<Row>> build) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item(icon), Text = title, Sub = sub, Right = right,
        OnClick = () => screen.Phone.Open(new RowsScreen(title, build)),
    };

    /// <summary>Enlace a las comidas de un objetivo, para la app de equipo.</summary>
    public static Row GoalLink(RowsScreen screen, string title)
    {
        Goal goal = Goals.First(g => g.Title == title);
        string picks = string.Join(", ", goal.Picks.Take(2).Select(p => ItemRegistry.GetDataOrErrorItem(p.Id).DisplayName));
        return Link(screen, picks, "Ver las mejores comidas", goal.Picks[0].Id, null, s => GoalRows(s, goal));
    }

    private static Action Open(RowsScreen screen, Food food) => () => screen.Phone.Open(new RowsScreen(food.Name, s => Details(s, food)));

    private static string? State(Food food) => food.Key == null ? null : food.Known ? "La sabes" : "Falta";
    private static string Heals(Food food) => $"Energía {food.Energy}, vida {food.Health}";

    private static Row Plain(RowsScreen screen, Food food, string sub) => new()
    {
        Kind = RowKind.Item, Icon = Art.Item(food.Id), Text = food.Name, Sub = sub,
        Right = State(food), RightColor = food.Known ? Theme.Good : Theme.Warn, OnClick = Open(screen, food),
    };

    private static Row ToRow(RowsScreen screen, Food food, Pantry pantry)
    {
        bool ready = food.Known && pantry.HasAll(food);
        return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(food.Id), Text = food.Name,
            Sub = food.Effects.Count > 0 ? string.Join(", ", food.Effects.Select(e => e.Label)) : Heals(food),
            Right = ready ? "Lista" : State(food), RightColor = ready ? Theme.Good : food.Known ? null : Theme.Warn, OnClick = Open(screen, food),
        };
    }

    /*** Listas ***/

    private static IEnumerable<Row> GoalRows(RowsScreen screen, Goal goal)
    {
        foreach (Row row in Row.Paragraph(goal.Advice, screen.TextWidth))
            yield return row;
        yield return Row.Header("Las recomendadas");
        foreach ((string id, string why) in goal.Picks)
            if (FoodData.All.FirstOrDefault(f => f.Id == id) is { } food)
                yield return Plain(screen, food, why);
        foreach (string effect in goal.Effects)
        {
            yield return Row.Header(goal.Effects.Length > 1 ? $"Todas: {effect.ToLower()}" : "Todas, de más a menos");
            foreach ((Food food, FoodEffect main) in FoodData.All.SelectMany(f => f.Effects.Where(e => e.Name == effect && e.Amount >= 0).Select(e => (f, e))).OrderByDescending(p => p.e.Amount).ThenByDescending(p => p.e.Seconds))
                yield return new Row
                {
                    Kind = RowKind.Item, Icon = Art.Item(food.Id), Text = food.Name, Sub = $"{FoodData.Time(main.Seconds)}{(food.Drink ? ", bebida" : "")}",
                    Right = main.Amount > 0 ? main.Value : null, RightColor = Theme.Good, OnClick = Open(screen, food),
                };
        }
    }

    private static IEnumerable<Row> Healing(RowsScreen screen)
    {
        foreach (Row row in Row.Paragraph("Casi todo lo que da energía cura también algo de vida. De oro o de iridio, la fruta y la verdura llenan más.", screen.TextWidth))
            yield return row;
        yield return Row.Header("Sin cocinar");
        foreach (Food food in FoodData.All.Where(f => f.Key == null).OrderByDescending(f => f.Health).ThenByDescending(f => f.Energy).Take(12))
            yield return Plain(screen, food, Heals(food));
        yield return Row.Header("Platos");
        foreach (Food food in FoodData.Dishes.OrderByDescending(f => f.Health).Take(20))
            yield return Plain(screen, food, Heals(food));
    }

    private static IEnumerable<Row> Ready(RowsScreen screen)
    {
        var pantry = new Pantry();
        List<Food> ready = FoodData.Dishes.Where(d => d.Known && pantry.HasAll(d)).ToList();
        string text = ready.Count == 0 ? "Ahora no tienes todos los ingredientes de ninguna receta que sepas."
            : "Cuenta tu mochila, la nevera y los cofres. Para cocinar, lleva los ingredientes en la mochila o déjalos en la nevera.";
        foreach (Row row in Row.Paragraph(text, screen.TextWidth))
            yield return row;
        foreach (Food food in ready)
            yield return ToRow(screen, food, pantry);
    }

    private static IEnumerable<Row> AllDishes(RowsScreen screen)
    {
        var pantry = new Pantry();
        foreach (var group in FoodData.Dishes.GroupBy(d => !d.Known ? 0 : d.Cooked ? 2 : 1).OrderBy(g => g.Key))
        {
            yield return Row.Header($"{group.Key switch { 0 => "Te faltan", 1 => "Aún sin cocinar", _ => "Ya cocinadas" }} ({group.Count()})");
            foreach (Food food in group)
                yield return ToRow(screen, food, pantry);
        }
    }

    private static IEnumerable<Row> OnTv(RowsScreen screen)
    {
        foreach (Row row in Row.Paragraph("Cada domingo toca una receta, y los miércoles repiten una anterior. Mira el programa en la tele o en la app IPTV para aprenderla.", screen.TextWidth))
            yield return row;
        foreach ((Food food, string date) in FoodData.Upcoming())
            yield return Plain(screen, food, date.Capital());
    }

    private static IEnumerable<Row> Raw(RowsScreen screen)
    {
        List<Food> raw = FoodData.All.Where(f => f.Key == null).ToList();
        yield return Row.Header("Con efectos");
        foreach (Food food in raw.Where(f => f.Effects.Count > 0))
            yield return Plain(screen, food, string.Join(", ", food.Effects.Select(e => e.Label)));
        yield return Row.Header("Solo alimentan");
        foreach (Food food in raw.Where(f => f.Effects.Count == 0).OrderByDescending(f => f.Energy))
            yield return Plain(screen, food, Heals(food));
    }

    /*** Ficha ***/

    private static Row Fact(string text, string? right, string? sub = null, Microsoft.Xna.Framework.Color? color = null) => new() { Kind = RowKind.Item, Text = text, Sub = sub, Right = right, RightColor = color };

    private static IEnumerable<Row> Details(RowsScreen screen, Food food)
    {
        var pantry = new Pantry();
        yield return new Row
        {
            Kind = RowKind.Item, Icon = Art.Item(food.Id), Text = food.Name, Sub = food.Key == null ? null : food.Cooked ? "Ya la has cocinado" : "Aún no la has cocinado",
            Right = State(food), RightColor = food.Known ? Theme.Good : Theme.Warn,
        };
        foreach (Row row in Row.Paragraph(ItemRegistry.GetDataOrErrorItem(food.Id).Description, screen.TextWidth))
            yield return row;

        yield return Row.Header("Qué hace");
        yield return Fact("Energía", $"+{food.Energy}");
        yield return Fact("Vida", $"+{food.Health}");
        foreach (FoodEffect effect in food.Effects)
            yield return Fact(effect.Name, effect.Amount == 0 ? null : effect.Value, effect.Seconds > 0 ? $"Dura {FoodData.Time(effect.Seconds)}" : null, Theme.Good);
        if (food.Effects.Any(e => e.Amount != 0))
            foreach (Row row in Row.Paragraph(food.Drink ? "Es una bebida: su efecto se suma al de una comida." : "Se suma al efecto de una bebida, pero sustituye al de otra comida.", screen.TextWidth))
                yield return row;
        if (food.Price > 0)
            yield return Fact("Se vende por", Text.Money(food.Price));

        if (food.Key != null)
        {
            yield return Row.Header("Ingredientes");
            foreach ((string id, int amount) in food.Ingredients)
            {
                int have = pantry.Count(id);
                Food? dish = FoodData.Dishes.FirstOrDefault(d => d.Id == id);
                string source = FoodData.SourceOf(id);
                yield return new Row
                {
                    Kind = RowKind.Item, Icon = Art.Item(FoodData.IngredientIcon(id)), Text = FoodData.IngredientName(id), Sub = source.Length > 0 ? source : null,
                    Right = $"{have} / {amount}", RightColor = have >= amount ? Theme.Good : Theme.Bad, OnClick = dish != null ? Open(screen, dish) : null,
                };
            }
            if (ModEntry.Notes != null)
                yield return new Row { Kind = RowKind.Button, Text = "Apuntar en el bloc", OnClick = () => Game1.playSound(ModEntry.Notes.AddPage(AsNote(food)) ? "newRecipe" : "cancel") };

            yield return Row.Header(food.Known ? "De dónde sale la receta" : "Cómo aprenderla");
            foreach ((string title, string? sub, string? right) in FoodData.Ways(food))
                yield return Fact(title, right, sub, right?.EndsWith('<') == true ? Theme.Bad : null);
        }
        else if (FoodData.SourceOf(food.Id) is { Length: > 0 } source)
        {
            yield return Row.Header("Cómo se consigue");
            foreach (Row row in Row.Paragraph(source, screen.TextWidth))
                yield return row;
        }

        List<Food> uses = FoodData.Dishes.Where(d => d.Ingredients.Any(i => i.Id == food.Id)).ToList();
        if (uses.Count > 0)
        {
            yield return Row.Header("Sirve para cocinar");
            foreach (Food use in uses)
                yield return ToRow(screen, use, pantry);
        }

        Item gift = ItemRegistry.Create(food.Id);
        List<NPC> fans = food.Key == null ? new() : GameData.KnownVillagers().Where(n => n.getGiftTasteForThisItem(gift) == NPC.gift_taste_love).ToList();
        if (fans.Count > 0)
        {
            yield return Row.Header("Le encanta a");
            foreach (NPC npc in fans)
                yield return new Row { Kind = RowKind.Item, Icon = Art.Face(npc), Text = npc.displayName };
        }
    }

    private static string AsNote(Food food)
    {
        var text = new StringBuilder($"{food.Name}\n");
        foreach ((string id, int amount) in food.Ingredients)
            text.Append($"- {amount} x {FoodData.IngredientName(id)}\n");
        return text.ToString();
    }

    private static readonly (string Title, string[] Tips)[] Chapters =
    {
        ("Para empezar", new[]
        {
            "La cocina llega con la primera ampliación de la casa, que hace Robin.",
            "Se cocina con lo que lleves en la mochila y lo que haya en la nevera.",
        }),
        ("Los efectos", new[]
        {
            "Puedes tener a la vez el efecto de una comida y el de una bebida. Toma una de cada.",
            "Si comes otro plato con efecto, sustituye al anterior.",
            "Las duraciones son en minutos reales, no del juego.",
        }),
        ("Consejos", new[]
        {
            "Usar ingredientes de oro o iridio no mejora el plato: gasta los normales.",
            "Los platos sin efecto son buenos para curarte sin perder el que llevas.",
            "Cocinar todas las recetas cuenta para la perfección.",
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
