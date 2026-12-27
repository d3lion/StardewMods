using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.TokenizableStrings;

namespace LandauEngineer;

public static class Text
{
    public static string Clock(int time) => $"{time / 100 % 24}:{time % 100:00}";
    public static string Money(int amount) => $"{amount.ToString("N0", new System.Globalization.CultureInfo("es-ES"))} o";
    public static string Parse(string? token) => string.IsNullOrEmpty(token) ? "" : TokenParser.ParseText(token) ?? "";
    public static string Capital(this string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
    public static string SeasonName(Season season) => Capital(Utility.getSeasonNameFromNumber((int)season));

    public static string Seasons(IReadOnlyCollection<Season>? seasons) =>
        seasons == null || seasons.Count == 4 ? "Todo el año" : string.Join(", ", seasons.OrderBy(s => s).Select(SeasonName));
}
