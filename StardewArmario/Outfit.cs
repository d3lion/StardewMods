using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StardewValley;

namespace StardewArmario;

/// <summary>Cómo reconocer un objeto guardado en un conjunto.</summary>
public sealed class ItemMark
{
    /// <summary>Etiqueta puesta al objeto. Los que se apilan no llevan: se reconocen por tipo y calidad.</summary>
    public string? Key { get; set; }
    public string Id { get; set; } = "";
    public int Quality { get; set; }

    /// <summary>Clase de herramienta, para reconocerla después de mejorarla.</summary>
    public string? Tool { get; set; }
}

/// <summary>Un conjunto con nombre.</summary>
public sealed class Outfit
{
    public string Name { get; set; } = "";

    /// <summary>Si también cambia la barra de herramientas.</summary>
    public bool WithBar { get; set; } = true;
    public ItemMark?[] Gear { get; set; } = new ItemMark?[Wardrobe.GearSlots];
    public ItemMark?[] Bar { get; set; } = new ItemMark?[Wardrobe.BarSlots];

    private const string DataKey = ModEntry.Id + "/Conjuntos";

    public static List<Outfit> Load(Farmer who)
    {
        if (!who.modData.TryGetValue(DataKey, out string? json))
            return new();
        try
        {
            List<Outfit> outfits = JsonSerializer.Deserialize<List<Outfit>>(json) ?? new();
            foreach (Outfit outfit in outfits)
            {
                outfit.Gear = Resize(outfit.Gear, Wardrobe.GearSlots);
                outfit.Bar = Resize(outfit.Bar, Wardrobe.BarSlots);
            }
            return outfits;
        }
        catch (JsonException e)
        {
            // Se aparta una copia para no perderla al guardar encima.
            who.modData[DataKey + "Dañados"] = json;
            ModEntry.Log.Log($"No se han podido leer los conjuntos: {e.Message}", StardewModdingAPI.LogLevel.Error);
            return new();
        }
    }

    public static void Save(Farmer who, List<Outfit> outfits) => who.modData[DataKey] = JsonSerializer.Serialize(outfits);

    private static ItemMark?[] Resize(ItemMark?[]? marks, int size) =>
        (marks ?? Array.Empty<ItemMark?>()).Concat(Enumerable.Repeat<ItemMark?>(null, size)).Take(size).ToArray();
}
